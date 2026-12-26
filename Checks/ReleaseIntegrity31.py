#!/usr/bin/env python3
"""Read-only structural preflight on Unity source; this does not deserialize a Unity asset or execute the Editor."""
import argparse,pathlib,re,json,struct,hashlib,collections
P=argparse.ArgumentParser();P.add_argument('project',type=pathlib.Path,nargs='?',default=pathlib.Path(__file__).resolve().parents[1]);P.add_argument('--json',type=pathlib.Path);a=P.parse_args();p=a.project.resolve()
asset=p/'Assets';files=sorted(x for x in asset.rglob('*') if x.is_file());byGuid={};lower=set();byKey={};shaders=[];references=[];d={}
for x in files:
 name=x.relative_to(p).as_posix()
 assert name.lower() not in lower,('case collision',name)
 lower.add(name.lower())
 if x.suffix=='.meta':
  target=x.with_suffix('');
  if target.suffix=='.cs':assert 'MonoImporter:' in x.read_text(),x
  assert target.exists(),('orphan meta',x)
  v=re.findall(r'^guid: ([0-9a-f]{32})$',x.read_text(),re.M);assert len(v)==1 and v[0] not in byGuid,x;byGuid[v[0]]=target
 else:
  assert (x.parent/(x.name+'.meta')).exists(),('missing meta',x)
  parts=x.relative_to(asset).parts
  if 'Resources' in parts:
   key=pathlib.PurePosixPath(*parts[parts.index('Resources')+1:]).with_suffix('').as_posix().lower()
   assert key not in byKey,('ambiguous resource',key);byKey[key]=x
  if x.suffix=='.shader':shaders.append(x)
for f in asset.rglob('*'):
 if f.is_dir():assert (f.parent/(f.name+'.meta')).exists(),('missing folder meta',f)
scene=asset/'Scenes/North.unity';s=scene.read_text();ids=re.findall(r'^--- !u!\d+ &(-?\d+)',s,re.M);assert len(ids)==len(set(ids))
for line in s.splitlines():
 for ref in re.findall(r'fileID: (-?\d+)',line):
  if 'guid:' not in line:assert ref=='0' or ref in ids,('dangling scene reference',ref)
scriptGuid=re.search(r'm_Script: \{fileID: 11500000, guid: (\w+), type: 3\}',s)[1]
assert byGuid[scriptGuid]==asset/'Rail/NorthLine.cs' and 'public sealed partial class NorthLine : MonoBehaviour' in byGuid[scriptGuid].read_text()
assert 'm_Enabled: 1' in s and 'm_IsActive: 1' in s
bs=(p/'ProjectSettings/EditorBuildSettings.asset').read_text();g=re.search(r'path: Assets/Scenes/North.unity\s+guid: (\w+)',bs)[1];assert byGuid[g]==scene and 'enabled: 1' in bs
imp=asset/'Rail/Stock/Editor/StockImporter.cs'
for x in asset.rglob('*.railmesh'):
 rg=re.search(r'script: .*?guid: (\w+)',(x.parent/(x.name+'.meta')).read_text())[1];assert byGuid[rg]==imp
stockdir=asset/'Rail/Stock/Resources';meshes={v.relative_to(stockdir).as_posix() for v in stockdir.rglob('*.railmesh')}
families=['RollingStock/EP20','RollingStock/Coach','RollingStock/Tank35','RollingStock/Gondola35','Double35/DoubleDeck','Vl85Private35/VL85']
complete=(asset/'Rail/Resources/PrivateFleet035Ready.txt').is_file()
def triplet(k):return {k+s+'.railmesh' for s in ('','Mid','Far')}
assert meshes <= set.union(*(triplet(k) for k in families)),('unknown geometry',meshes)
for index,k in enumerate(families):
 batch=triplet(k)
 assert (not complete and index>=2 and not batch&meshes) or batch<=meshes,('partial/missing geometry',k)
assert (not complete or len(meshes)==18)
assert bool(triplet(families[2])&meshes)==bool(triplet(families[3])&meshes)==(stockdir/'RollingStock/Freight35Ready.bytes').is_file()

packDir=asset/'Rail/World/Resources/Sosnovaya37'
worldgeo={f.name for f in (asset/'Rail/World').rglob('*.railmesh')}
assert (not packDir.exists() and not worldgeo) or (worldgeo=={a+b+'.railmesh' for a in ('Station','Signal') for b in ('','Mid','Far')}|{'Walk.railmesh'} and all((packDir/f).exists() for f in ('Palette.png','Paving.png','Signs.png','SignalSkin37.png','SignalNormal37.png','BridgeWalk.bytes')))
packages=json.loads((p/'Packages/manifest.json').read_text())['dependencies'];assert packages['com.unity.render-pipelines.universal']=='17.3.0' and packages['com.unity.ugui']=='2.0.0'
for x in shaders+list(asset.rglob('*.hlsl')):
 for inc in re.findall(r'^\s*#include\s+"([^"]+)"',x.read_text(),re.M):
  if inc.startswith('Packages/'):assert inc.startswith(('Packages/com.unity.render-pipelines.universal/','Packages/com.unity.render-pipelines.core/')),inc
  else:assert (x.parent/inc).is_file(),(x,inc)
  references.append(inc)
# Resolve direct Resources.Load literal keys including type; dynamic stock/people/shore have dedicated tests.
for x in asset.rglob('*.cs'):
 if 'Editor' in x.parts:continue
 for typ,key in re.findall(r'Resources\.Load<(\w+)>\(\s*"([^"]+)"\s*\)',x.read_text()):
  if key.lower() not in byKey and not complete and key=='RollingStock/Freight35Ready':continue
  assert key.lower() in byKey,(x,key)
  actual=byKey[key.lower()];assert actual.suffix in {'Shader':('.shader',),'Font':('.ttf',),'Texture2D':('.png',),'TextAsset':('.bytes',)}.get(typ,(actual.suffix,)),(x,key,typ);d[key]=typ
settings=(p/'ProjectSettings/ProjectSettings.asset').read_text();build=(asset/'Editor/AndroidBuild.cs').read_text();v=(p/'ProjectSettings/ProjectVersion.txt').read_text()
assert '6000.3.15f1 (c1aa84e375f6)' in v
for expr in ['bundleVersion: 0.3.7','AndroidBundleVersionCode: 19','AndroidMinSdkVersion: 26','AndroidTargetArchitectures: 2','enableFrameTimingStats: 1','androidUseSwappy: 1','scriptingBackend:\n    Android: 1','Android: com.northline.rail']:assert expr in settings
for expr in ['NorthlineFloraInstancing.mat','seed.enableInstancing = true','ValidateWorldAssets();','BuildPipeline.BuildPlayer','Assets/Scenes/North.unity','AndroidBuild.PrepareRendering();','AndroidBuild.ValidateAssets();','useCustomKeystore = false']:assert expr in build
assert 'Time.fixedDeltaTime = Trip.StepSeconds' in (asset/'Rail/NorthLine.cs').read_text()
assert '#pragma multi_compile_instancing' in (asset/'Rail/World/Resources/Flora29/Veg.shader').read_text()
assert not any(f.suffix.lower() in ('.mp3','.wav','.aiff','.ogg','.aab','.apk','.dll','.pfx','.keystore','.jks') for f in p.rglob('*') if f.is_file())
result={'asset_files_including_meta':len(files),'unique_unity_guids':len(byGuid),'scene_yaml_objects':len(ids),'scene_main_script':str(byGuid[scriptGuid].relative_to(p)),'stock_importer_bindings':len(meshes),'complete_private_fleet':complete,'resource_keys':len(byKey),'literal_resource_keys':dict(sorted(d.items())),'shaders':len(shaders),'shader_include_uses':len(references),'project':'Unity 6000.3.15f1 / URP 17.3.0 / UGUI 2.0.0','package':'com.northline.rail / 0.3.7 / 19 / min26 / ARM64 IL2CPP','runtime_csharp':len([f for f in asset.rglob('*.cs') if 'Editor' not in f.parts]),'editor_csharp':len([f for f in asset.rglob('*.cs') if 'Editor' in f.parts]),'physics_hz':50,'scope':'static Unity source/serialization preflight, not a Unity import or player build'}
if a.json:a.json.write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n')
print(json.dumps(result,ensure_ascii=False))

