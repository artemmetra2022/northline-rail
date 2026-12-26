#!/usr/bin/env python3
"""Check BOTH project editor scripts without executing Unity or invoking Build(). Requires local official .NET8 SDK, engine-ref kit, Editor DLL directory and pinned URP source; never bundle the DLLs."""
import argparse,pathlib,re,subprocess,tempfile,hashlib
P=argparse.ArgumentParser()
for v in ('project','sdk','kit','editor-root','urp'):P.add_argument('--'+v,type=pathlib.Path,required=True)
a=P.parse_args();root=a.project.resolve();sdk=a.sdk.resolve();kit=a.kit.resolve();ed=a.editor_root.resolve();urp=a.urp.resolve()
base=urp/'Runtime/Data/UniversalRenderPipelineAsset.cs';renderer=urp/'Runtime/UniversalRendererData.cs'
for path,expressions in [(base,[r'public static UniversalRenderPipelineAsset Create\(ScriptableRendererData rendererData = null\)',r'\[SerializeField\] bool m_SoftShadowsSupported',r'public bool supportsHDR',r'public int msaaSampleCount',r'public int mainLightShadowmapResolution',r'public int shadowCascadeCount',r'public float shadowDistance',r'public float renderScale']),(renderer,[r'public (sealed )?(partial )?class UniversalRendererData\s*:\s*ScriptableRendererData',r'public PostProcessData postProcessData'])]:
 text=path.read_text()
 for x in expressions:assert re.search(x,text),x
 print('Pinned declaration source:',path.name,hashlib.sha256(path.read_bytes()).hexdigest())
read=lambda folder: sorted(folder.rglob('*.dll'))
editors=sorted(p for p in ed.rglob('UnityEditor*.dll') if p.is_file());assert len(editors)>=30 and any(p.name=='UnityEditor.CoreModule.dll' for p in editors)
source=sorted((root/'Assets/Rail').rglob('*.cs'));source=[p for p in source if 'Editor' not in p.parts]
scripts=sorted(p for p in (root/'Assets').rglob('*.cs') if 'Editor' in p.parts);assert {"AndroidBuild.cs","StockImporter.cs","CollectorMask35.cs","CollectorSplit35.cs","FleetBuild35.cs"}.issubset({x.name for x in scripts})
stockRefs=read(kit/'managed');assert len(stockRefs)>=70
refs=[*sorted(sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll')),*stockRefs,(kit/'UnityEngine.UI.dll')]
csc=next(sdk.glob('sdk/8.*/Roslyn/bincore/csc.dll'))
cmd=[str(sdk/'dotnet'),str(csc),'-nologo','-nostdlib+','-target:library','-langversion:9','-warn:4','-warnaserror+','-deterministic+','-optimize+','-define:UNITY_EDITOR,UNITY_EDITOR_LINUX,UNITY_ANDROID,UNITY_6000_3_OR_NEWER']
with tempfile.TemporaryDirectory(prefix='nl-editor31-') as tmp:
 t=pathlib.Path(tmp);snippet=(kit/'UrpCompileAdapter.cs').read_text();insert='''public abstract class ScriptableRendererData : ScriptableObject {}
    public sealed class PostProcessData : ScriptableObject {}
    public class UniversalRendererData : ScriptableRendererData {public PostProcessData postProcessData;}
    public abstract class UniversalRenderPipelineAsset : RenderPipelineAsset
    {
        public static UniversalRenderPipelineAsset Create(ScriptableRendererData rendererData=null) => throw new System.NotSupportedException();
        public bool supportsHDR {get;set;}'''
 pinned='public abstract class UniversalRenderPipelineAsset : RenderPipelineAsset\n    {';assert pinned in snippet
 (t/'Adapter.cs').write_text(snippet.replace(pinned,insert));assembly=t/'Assembly-CSharp.dll'
 subprocess.run([*cmd,'-out:'+str(assembly),*['-r:'+str(p) for p in refs],*map(str,source),str(t/'Adapter.cs')],check=True)
 subprocess.run([*cmd,'-out:'+str(t/'Assembly-CSharp-Editor.dll'),*['-r:'+str(p) for p in [*refs,*editors,assembly]],*map(str,scripts)],check=True)
 print(f'PASS: {len(source)} runtime scripts in separate assembly + {len(scripts)} editor scripts (AndroidBuild, StockImporter, CollectorMask35, CollectorSplit35); {len(stockRefs)} original engine DLLs, {len(editors)} original editor DLLs and source-built official UGUI; 0 warnings/errors. CoreRP+URP declarations only; no Editor import, build, shader stripping execution or Android.')

