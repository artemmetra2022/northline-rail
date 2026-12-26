from pathlib import Path
import json, hashlib, subprocess, concurrent.futures
root=Path(__file__).parent/'source'
assets=('boulder_01','rock_07','coast_rocks_05')
tasks=[]
for asset in assets:
    data=json.loads((root/(asset+'.files.json')).read_text())['gltf']['1k']['gltf']
    entries={asset+'_1k.gltf':data}
    entries.update({name:entry for name,entry in data['include'].items() if name.endswith('.bin') or '_diff_' in name})
    for name,entry in entries.items():
        dest=root/asset/name
        dest.parent.mkdir(parents=True,exist_ok=True)
        tasks.append((dest,entry))
def download(task):
    dest,entry=task
    if not dest.exists() or hashlib.md5(dest.read_bytes()).hexdigest()!=entry['md5']:
        subprocess.run(['curl','-fsSL','--retry','3','--max-time','180',entry['url'],'-o',str(dest)],check=True)
    data=dest.read_bytes()
    assert hashlib.md5(data).hexdigest()==entry['md5'],dest
    print(dest.relative_to(root),len(data),hashlib.sha256(data).hexdigest(),flush=True)
with concurrent.futures.ThreadPoolExecutor(5) as pool:list(pool.map(download,tasks))
