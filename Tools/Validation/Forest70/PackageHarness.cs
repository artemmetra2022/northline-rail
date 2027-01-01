// Headless test doubles only. They do not emulate Unity's image decoder/GPU.
using System;
using System.Collections.Generic;
using RailSim;
namespace UnityEngine {
 public class Object {
  public static implicit operator bool(Object obj)=>obj!=null;
  public static void Destroy(Object obj){}
 }
 public class TextAsset:Object {public byte[] bytes=new byte[]{1};}
 public class Shader:Object {}
 public enum RuntimeInitializeLoadType {SubsystemRegistration}
 public class RuntimeInitializeOnLoadMethodAttribute:Attribute {
  public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType value){}
 }
 public static class Application {public static string dataPath;}
 public static class Debug {public static void LogWarning(string warning){}}
 public static class Resources {
  public static string mode;
  public static void UnloadAsset(Object obj){}
  public static T Load<T>(string path) where T:Object,new(){
   if(path=="Forest70/ForestSurface")return mode=="noShader"?null:new T();
   if(mode=="resources"||mode=="partial"&&path!="Forest70/Fir1")return new T();
   return null;
  }
 }
 public enum TextureFormat {RGBA32}
 public enum TextureWrapMode {Repeat}
 public enum FilterMode {Trilinear}
 public class Texture2D:Object {
  public string name;public bool linear,mip;
  public TextureWrapMode wrapMode;public FilterMode filterMode;public int anisoLevel;
  public Texture2D(){}
  public Texture2D(int x,int y,TextureFormat f,bool chain,bool raw){linear=raw;mip=chain;}
 }
 public static class ImageConversion {
  public static int uploads;
  public static bool LoadImage(Texture2D texture,byte[] data,bool discard){
   uploads++;
   return discard && texture.mip && data.Length>1000 &&
          (data[0]==137&&data[1]==80 || data[0]==255&&data[1]==216);
  }
 }
}
namespace RailSim {
 internal static class PackageChecks {
  internal static bool Setup(string mode,string path){
   UnityEngine.Application.dataPath=path;
   UnityEngine.Resources.mode=mode;
   bool expected=mode=="pack"||mode=="resources";
   bool available=ForestData70.Available;
   if(available!=expected)throw new Exception("wrong menu mode: "+mode+" "+path);
   var h=new FleetHost35(); h.ui.CheckMenu(available);
   if(!available){
    h.Depart45(new Consist41(Ed301.Short),0,true,false,true,false,1);
    if(h.Run!=null)throw new Exception("unguarded departure");
   }
   if(mode=="pack"){
    foreach(var station in new[]{"Oak","Fir"}){
     using var bytes=new System.IO.MemoryStream(ForestData70.Geometry(station));
     using var unzip=new System.IO.Compression.GZipStream(bytes,System.IO.Compression.CompressionMode.Decompress);
     using var reader=new System.IO.BinaryReader(unzip);
     if(reader.ReadUInt32()!=0x30374c4e||reader.ReadByte()!=(station=="Oak"?13:12))throw new Exception("geometry");
     unzip.CopyTo(System.IO.Stream.Null);
    }
    var textures=new Dictionary<string,UnityEngine.Texture2D>();
    for(int i=0;i<2;i++)foreach(string key in new[]{"Fir0","Fir1","Fir2","Fir3","Fir4","Fir5",
      "Oak0","Oak1","Oak2","Oak3","Oak4","Oak5","Oak6","Railway_Albedo","Railway_Normals","Railway_Metal_Roughness"}){
      var t=ForestData70.Texture(key,textures);
      if(t.linear!=(key=="Railway_Normals"||key=="Railway_Metal_Roughness"))throw new Exception("color space");
    }
    if(UnityEngine.ImageConversion.uploads!=16||textures.Count!=16)throw new Exception("texture sharing");
   }
   if(mode=="resources"&&ForestData70.Geometry("Oak").Length!=1)throw new Exception("Resources must win");
   Console.WriteLine(mode+" PASS: "+(available?38:16)+" menu combinations per train");
   return available;
  }
 }
}
