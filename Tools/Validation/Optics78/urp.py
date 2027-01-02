"""Compile the project's actual HLSL includes with Unity Graphics' URP 17.3.0
headers using DXC and run spirv-val. No shim, no Unity importer. Supply a
local Graphics source tree with Packages/ at its root, not Library/PackageCache.
"""
import argparse,json,re,subprocess
from pathlib import Path
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('project',type=Path)
p.add_argument('graphics',type=Path)
p.add_argument('output',type=Path)
args=p.parse_args()
out=args.output.resolve()
out.mkdir(parents=True,exist_ok=True)
includes=args.graphics.resolve()
root=args.project.resolve()/'Assets/Rail'
package=json.loads((includes/'Packages/com.unity.render-pipelines.universal/package.json').read_text())
assert package['version']=='17.3.0'
programs=['World/Resources/Corridor.shader','Resources/Afternoon.shader','Resources/EdMetal.shader',
          'Resources/EdGlass.shader','Resources/VL10/Finish.shader','World/Resources/Forest70/ForestSurface.shader',
          'World/Resources/Flora29/Veg.shader','World/Resources/Flora29/Timber81.shader']
# Representative shipping options; the exhaustive shadow × desk matrix is
# independently run through glslang with the external renderer's adapter.
def options(src):
    yield 'plain',[]
    inst=['INSTANCING_ON'] if 'multi_compile_instancing' in src else []
    if '_MAIN_LIGHT_SHADOWS' in src:
        yield 'hard',['_MAIN_LIGHT_SHADOWS','FOG_LINEAR',*inst]
        soft=['_SHADOWS_SOFT_MEDIUM'] if '_SHADOWS_SOFT_MEDIUM' in src else ['_SHADOWS_SOFT'] if '_SHADOWS_SOFT' in src else []
        yield 'soft',['_MAIN_LIGHT_SHADOWS_CASCADE',*soft,'FOG_LINEAR',*inst]
        if '_SHADOWS_SOFT_LOW' in src:
            yield 'low',['_MAIN_LIGHT_SHADOWS_CASCADE','_SHADOWS_SOFT_LOW','FOG_LINEAR']
        if 'NL_STAND74' in src:
            yield 'stand',['_MAIN_LIGHT_SHADOWS_CASCADE',*soft,'FOG_LINEAR','NL_STAND74']
    elif inst:yield 'instanced',inst
    if 'NL_DESK_SOLID' in src:
        for option in ('NL_DESK_SOLID','NL_DESK_CUTOUT'):
            yield option,[option,'FOG_LINEAR','_MAIN_LIGHT_SHADOWS_CASCADE',*soft]
summary={}
for path in programs:
    f=root/path
    text=f.read_text()
    shared='\n'.join(re.findall('HLSLINCLUDE(.*?)ENDHLSL',text,re.S))
    for k,src in enumerate(re.findall('HLSLPROGRAM(.*?)ENDHLSL',text,re.S)):
        entrypoints=re.findall(r'#pragma\s+(vertex|fragment)\s+(\w+)',src)
        assert len(entrypoints)==2
        name=f.stem+('Shadow' if k else '')
        h=out/(name+'.hlsl')
        h.write_text(re.sub(r'^\s*#pragma[^\n]*','',shared+'\n'+src,flags=re.M))
        target=re.search(r'#pragma target ([\d.]+)',src)
        target=int(float(target[1])*10) if target else 25
        summary[name]={}
        for option,variant in options(src):
            for typ,entry in entrypoints:
                stage='vs' if typ=='vertex' else 'ps'
                sp=out/(name+'.'+option+'.'+stage+'.spv')
                keywords=['UNITY_COMPILER_DXC','SHADER_API_VULKAN','SHADER_API_MOBILE','UNITY_COMPILER_HLSL',
                          'SHADER_STAGE_'+typ.upper(),*variant]
                # URP's instancing header expands a built-in array macro before
                # token pasting. Use FXC-compatible expansion in unmodified files.
                cmd=['dxc','-HV','2018','-flegacy-macro-expansion','-spirv','-fspv-target-env=vulkan1.1','-T',stage+'_6_0','-E',entry,
                     '-I',includes,'-I',f.parent,'-DUNITY_VERSION=600030',f'-DSHADER_TARGET={target}',
                     *['-D'+s+'=1' for s in keywords],'-Fo',sp,h]
                r=subprocess.run(cmd,capture_output=True,text=True)
                diagnostics=r.stdout+r.stderr
                sp.with_suffix('.log').write_text(diagnostics)
                # Retain all precision warnings in logs; no suppressions. Treat
                # overflow in authored code / other warning classes as failures.
                unexpected=[s for s in diagnostics.splitlines() if 'warning:' in s and
                            '[-Wconversion]' not in s and '/Packages/' not in s.replace('\\','/')]
                if r.returncode or unexpected:
                    errors=[s for s in diagnostics.splitlines() if 'error:' in s]
                    raise RuntimeError(f'{sp.name}: {unexpected} {errors}\n{diagnostics[-1150:]}')
                subprocess.run(['spirv-val','--target-env','vulkan1.1',sp],check=True)
                summary[name][option+'.'+stage]=sp.stat().st_size
        print(f'{name}: {len(summary[name])} stages',flush=True)
(out/'sizes.json').write_text(json.dumps(summary,indent=2))
print(f"PASS: {sum(len(s) for s in summary.values())} DXC stages with URP {package['version']} headers; Vulkan 1.1 SPIR-V validated.")
