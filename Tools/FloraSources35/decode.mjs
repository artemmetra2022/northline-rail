import fs from 'node:fs';
import {pathToFileURL} from 'node:url';
import path from 'node:path';
const {MeshoptDecoder}=await import(pathToFileURL(path.resolve(process.env.MESHOPT_DECODER)).href);
await MeshoptDecoder.ready;
const b=fs.readFileSync(process.argv[2]), n=b.readUInt32LE(12);
const j=JSON.parse(b.subarray(20,20+n)), src=b.subarray(28+n), dst=Buffer.alloc(j.buffers[1].byteLength);
for(const v of j.bufferViews) {
 const e=v.extensions?.EXT_meshopt_compression;
 if(!e) continue;
 MeshoptDecoder.decodeGltfBuffer(dst.subarray(v.byteOffset||0,(v.byteOffset||0)+v.byteLength),e.count,e.byteStride,src.subarray(e.byteOffset||0,(e.byteOffset||0)+e.byteLength),e.mode,e.filter);
}
process.stdout.write(dst);
