// Offline authoring only: node unpack.cjs <source.glb> <output dir> <tool dir>.
// The tool dir supplies official meshoptimizer 0.22.0 and three 0.181.0's
// Basis Universal JS/WASM transcoder, as documented alongside this file.
const fs=require('fs'),p=require('path');const [src,out,dep]=process.argv.slice(2);
const md=require(p.resolve(dep,'meshopt_decoder.cjs'));const basis=require(p.resolve(dep,'basis_transcoder.cjs'));
(async()=>{
 await md.ready;const b=fs.readFileSync(src);if(b.toString('ascii',0,4)!=='glTF')throw Error('Not GLB');
 const jslen=b.readUInt32LE(12);const gl=JSON.parse(b.subarray(20,20+jslen));const bin=b.subarray(28+jslen);
 const packed=[];let n=0;
 for(const v of gl.bufferViews){
  let bytes;const e=v.extensions?.EXT_meshopt_compression;
  if(e){bytes=new Uint8Array(v.byteLength);md.decodeGltfBuffer(bytes,e.count,e.byteStride,bin.subarray(e.byteOffset||0,(e.byteOffset||0)+e.byteLength),e.mode,e.filter||'NONE');}
  else bytes=bin.subarray(v.byteOffset||0,(v.byteOffset||0)+v.byteLength);
  v.byteOffset=n;v.buffer=0;delete v.extensions;packed.push(Buffer.from(bytes));n+=bytes.length;
 }
 const whole=Buffer.concat(packed),B=await basis({wasmBinary:fs.readFileSync(p.resolve(dep,'basis_transcoder.wasm'))});B.initializeBasis();
 const tex=gl.materials[0].pbrMetallicRoughness.baseColorTexture.index;
 const im=gl.images[gl.textures[tex].extensions.KHR_texture_basisu.source],v=gl.bufferViews[im.bufferView];
 const k=new B.KTX2File(new Uint8Array(whole.subarray(v.byteOffset,v.byteOffset+v.byteLength)));
 if(!k.isValid()||!k.startTranscoding())throw Error('Bad KTX2');const w=k.getWidth(),h=k.getHeight();
 const rgba=new Uint8Array(k.getImageTranscodedSizeInBytes(0,0,0,13));if(!k.transcodeImage(rgba,0,0,0,13,0,-1,-1))throw Error('Texture failed');
 k.close();k.delete();fs.mkdirSync(out,{recursive:true});
 gl.buffers=[{byteLength:n}];gl.extras={textureWidth:w,textureHeight:h};
 fs.writeFileSync(p.join(out,'data.bin'),whole);fs.writeFileSync(p.join(out,'data.json'),JSON.stringify(gl));fs.writeFileSync(p.join(out,'albedo.rgba'),rgba);
 console.log(p.basename(src),w+'x'+h,gl.animations.map(a=>a.name).join('/'),n+' geometry+texture bytes unpacked');
})().catch(e=>{console.error(e);process.exit(1)});
