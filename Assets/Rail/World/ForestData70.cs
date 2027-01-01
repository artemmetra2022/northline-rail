using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using UnityEngine;

namespace RailSim
{
    // Two mutually exclusive backends: Unity Resources or one read-only record
    // inside this application's own standalone Android package. No downloads,
    // writable storage, directory enumeration outside the APK, or native plugins.
    internal static class ForestData70
    {
        internal const string Path70="Forest70/";
        const string Record="assets/forest70.pak";
        const int Bytes=5948545;
        const string Digest="59959B4FF6D241BC79D6BDBD7C05753A633C40698447F2C1BA93D0C5CEC08392";

        // Exact format v1: fixed boundaries, no filenames or offsets from input.
        static readonly string[] names={
            "Fir","Fir0","Fir1","Fir2","Fir3","Fir4","Fir5",
            "Oak","Oak0","Oak1","Oak2","Oak3","Oak4","Oak5","Oak6",
            "Railway_Albedo","Railway_Metal_Roughness","Railway_Normals"
        };
        static readonly int[] lengths={
            250653,25213,209751,24301,32868,24069,17773,
            357116,56479,41999,195522,46124,33530,69501,91838,
            2093356,661410,1717042
        };
        static bool checked70,ready;
        static byte[] packed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){
            checked70=ready=false;
            packed=null;
        }

        internal static bool Available{
            get{
                if(checked70)return ready;
                checked70=true;
                try{
                    if(!Resources.Load<Shader>(Path70+"ForestSurface"))return false;
                    if(HasResources())return ready=true;
#if UNITY_ANDROID && !UNITY_EDITOR
                    // For a single APK build, dataPath is the installed package
                    // file itself, not the jar: URL returned by streamingAssetsPath.
                    packed=ReadPackage(Application.dataPath);
                    ready=packed!=null;
#endif
                }catch(Exception ex){
                    // Optional assets must never prevent travel on the original line.
                    Debug.LogWarning("Forest70 unavailable: "+ex.GetType().Name);
                }
                return ready;
            }
        }
        static bool HasResources(){
            // Missing models short-circuit before touching any textures.
            if(!Resources.Load<TextAsset>(Path70+"Oak")||!Resources.Load<TextAsset>(Path70+"Fir"))return false;
            foreach(string key in names)
                if(key!="Oak"&&key!="Fir"&&!Resources.Load<Texture2D>(Path70+key))return false;
            return true;
        }

        static byte[] ReadPackage(string path){
            using var file=File.OpenRead(path);
            using var zip=new ZipArchive(file,ZipArchiveMode.Read);
            ZipArchiveEntry match=null;
            foreach(var e in zip.Entries){
                if(e.FullName!=Record)continue;
                if(match!=null||e.Length!=Bytes||e.CompressedLength!=Bytes)return null;
                match=e;
            }
            if(match==null)return null;
            using var stream=match.Open();
            var bytes=new byte[Bytes];
            for(int pos=0;pos<Bytes;){
                int got=stream.Read(bytes,pos,Bytes-pos);
                if(got==0)return null;
                pos+=got;
            }
            if(stream.ReadByte()!=-1)return null;
            // Explicit managed implementation: no string-based crypto factory
            // or reflection for the AOT linker. Android verifies the APK itself.
            using var sha=new SHA256Managed();
            string hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
            return hash==Digest?bytes:null;
        }
        static byte[] Section(string key){
            int offset=0;
            for(int i=0;i<names.Length;i++){
                if(names[i]==key){
                    var bytes=new byte[lengths[i]];
                    Buffer.BlockCopy(packed,offset,bytes,0,bytes.Length);
                    return bytes;
                }
                offset+=lengths[i];
            }
            throw new InvalidDataException("Unknown Forest70 resource: "+key);
        }
        internal static byte[] Geometry(string key){
            if(packed!=null)return Section(key);
            var asset=Resources.Load<TextAsset>(Path70+key);
            var bytes=asset.bytes;
            Resources.UnloadAsset(asset);
            return bytes;
        }
        // Unity objects are created on the main thread. The world owns only
        // runtime textures; Unity retains ownership of imported Resources.
        internal static Texture2D Texture(string key,Dictionary<string,Texture2D> owned){
            if(packed==null)return Resources.Load<Texture2D>(Path70+key);
            if(owned.TryGetValue(key,out var texture))return texture;
            bool linear=key=="Railway_Normals"||key=="Railway_Metal_Roughness";
            texture=new Texture2D(2,2,TextureFormat.RGBA32,true,linear);
            if(!ImageConversion.LoadImage(texture,Section(key),true)){
                UnityEngine.Object.Destroy(texture);
                throw new InvalidDataException("Invalid Forest70 image: "+key);
            }
            texture.name=key;
            texture.wrapMode=TextureWrapMode.Repeat;
            texture.filterMode=FilterMode.Trilinear;
            texture.anisoLevel=4;
            owned.Add(key,texture);
            return texture;
        }
    }
}
