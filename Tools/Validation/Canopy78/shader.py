"""Probe compact and prefab layouts via glslang + SPIR-V, not a Unity import."""
import ast, itertools, re, subprocess, tempfile
from pathlib import Path
here=Path(__file__).resolve().parent
path=here.parents[2]/'Assets/GrassPack'
shim=next(ast.literal_eval(s.value) for s in ast.parse((here.parent/'render29/compile.py').read_text()).body
          if isinstance(s,ast.Assign) and getattr(s.targets[0],'id',None)=='shim')
shim+="""
float4x4 GetObjectToWorldMatrix(){return objectToWorld;}
Light GetMainLight(){Light l;l.direction=sunDir;l.color=sunTint;l.shadowAttenuation=1;return l;}
float MainLightRealtimeShadow(float4 param){return GetMainLight(param).shadowAttenuation;}
"""
body=(path/'GrassWindURP.shader').read_text().split('HLSLPROGRAM')[1].split('ENDHLSL')[0]
assert '#pragma multi_compile_local _ NL_FIELD78' in body
body=body.replace('#include "GrassWind.hlsl"',(path/'GrassWind.hlsl').read_text())
body=re.sub(r'^\s*#(?:pragma|include)[^\n]*','',body,flags=re.M)
with tempfile.TemporaryDirectory() as work:
    src=Path(work)/'Grass.hlsl'
    src.write_text(shim+body)
    sp=Path(work)/'Grass.spv'
    for mode,shadow,stage in itertools.product(('', 'NL_FIELD78'),
            ('','_MAIN_LIGHT_SHADOWS','_MAIN_LIGHT_SHADOWS_CASCADE'),('vert','frag')):
        defs=['-D'+flag+'=1' for flag in [mode,shadow] if flag]
        subprocess.run(['glslangValidator','-D','-V','--target-env','vulkan1.1','--auto-map-bindings',
                        '--auto-map-locations','-S',stage,'-e',stage,*defs,'-o',sp,src],check=True)
        subprocess.run(['spirv-val','--target-env','vulkan1.1',sp],check=True)
print('PASS: 2 vertex layouts × 3 shadow settings × 2 stages, URP adapter')
