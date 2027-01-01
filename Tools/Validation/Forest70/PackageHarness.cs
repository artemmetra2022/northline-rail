// Disk-backed adapters for typed Unity loads. Header and import settings only:
// this test does not decode pixels, import a Unity player or exercise its GPU.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine {
 public class Object {
  public static implicit operator bool(Object obj)=>obj!=null;
 }
 public class TextAsset:Object {public byte[] bytes;}
 public class Shader:Object {}
 public struct Vector2 { public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;} }
 public struct Vector3 { public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;} }
 public struct Vector4 { public float x,y,z,w;public Vector4(float x,float y,float z,float w){this.x=x;this.y=y;this.z=z;this.w=w;} }
 public class Texture2D:Object {
  public int width,height;
  public bool linear;
  static int Big(byte[] b,int at)=>b[at]<<24|b[at+1]<<16|b[at+2]<<8|b[at+3];
  public Texture2D(string file){
   var meta=File.ReadAllText(file+".meta");
   if(!meta.Contains("enableMipMap: 1")||!meta.Contains("sRGBTexture: "))throw new Exception("import "+file);
   linear=meta.Contains("sRGBTexture: 0");
   using var f=File.OpenRead(file);
   var header=new byte[24];
   if(f.Length<1024||f.Read(header,0,24)!=24)throw new Exception("truncated texture "+file);
   if(file.EndsWith(".png")){
    if(header[0]!=137||header[1]!=80||header[2]!=78||header[3]!=71)throw new Exception(file);
    width=Big(header,16);height=Big(header,20);
   }else if(header[0]!=255||header[1]!=216)throw new Exception(file);
  }
 }
 public static class Application {public static string dataPath;}
 public static class Resources {
  public static int unloads;
  static readonly Dictionary<string,Object> cache=new Dictionary<string,Object>();
  public static T FileAsset<T>(string file) where T:Object {
   if(!File.Exists(file))return null;
   if(!cache.TryGetValue(file,out var obj)){
    if(file.EndsWith(".bytes"))obj=new TextAsset{bytes=File.ReadAllBytes(file)};
    else if(file.EndsWith(".shader"))obj=new Shader();
    else obj=new Texture2D(file);
    cache.Add(file,obj);
   }
   return obj as T;
  }
  public static void UnloadAsset(Object obj){
   if(!(obj is TextAsset))throw new Exception("unexpected unload");
   unloads++;
  }
  public static T Load<T>(string path) where T:Object {
   string file="Assets/Rail/World/Resources/"+path;
   if(typeof(T)==typeof(Texture2D))return FileAsset<T>(file+".png")??FileAsset<T>(file+".jpg");
   return FileAsset<T>(file+(typeof(T)==typeof(Shader)?".shader":".bytes"));
  }
 }
}
namespace RailSim {
 public sealed partial class RailWorld {
  internal static void VerifyPacket(string station,HashSet<string> materials){
   byte[] data=ForestData70.Geometry(station);
   // Decode70 and Batch70 are the real worker-side loader, not a second parser.
   var batches=Decode70(data);
   if(batches.Length!=(station=="Oak"?13:12))throw new Exception("batch count "+station);
   int copies=0;
   foreach(var b in batches){
    if(b.indices.Length==0||b.indices.Length%3!=0)throw new Exception("triangle count");
    foreach(int i in b.indices)if(i<0||i>=b.positions.Length)throw new Exception("invalid triangle");
    if(b.texture!="")materials.Add(b.texture);
    if(b.copies.Length==0)continue;
    if(b.texture!="RailBed"||b.tangents.Length!=b.positions.Length)throw new Exception("rail finish");
    copies+=b.copies.Length;
   }
   if(copies!=(station=="Oak"?22:27))throw new Exception("rail placements "+station);
  }
 }
 internal static class PackageChecks {
  internal static bool Setup(string mode,string path){
   Application.dataPath=mode=="duplicate"?Path.GetFullPath("legacy.zip"):path;
   Editor.AndroidBuild.Gate(mode);
   // Available checks presence; packet version, mixed overlays and texture
   // integrity are separately enforced by the production build gate above.
   if(mode!="resources"&&mode!="partial"&&mode!="noShader"&&mode!="missing"&&mode!="duplicate")return false;
   bool available=ForestData70.Available;
   if(available!=(mode=="resources"))throw new Exception("wrong menu mode: "+mode);
   var h=new FleetHost35();h.ui.CheckMenu(available);
   if(!available){
    for(int e=1;e<=2;e++){
     h.Depart45(new Consist41(Ed301.Short),0,true,false,true,false,e);
     if(h.Run!=null)throw new Exception("unguarded departure "+e);
    }
    new FleetHost35().ui.Start(Ed301.Short,3,1,false,true);
   }else{
    var keys=new HashSet<string>{"RailSlope","RailFinish"};
    RailWorld.VerifyPacket("Oak",keys);
    RailWorld.VerifyPacket("Fir",keys);
    if(Resources.unloads!=2||keys.Count!=16)throw new Exception("geometry lifetime or texture set");
    foreach(string key in keys){
     var t=ForestData70.Texture(key);
     if(!t||t!=ForestData70.Texture(key)||t.linear!=(key=="RailSlope"||key=="RailFinish"))
       throw new Exception("missing, unshared or incorrect type: "+key);
    }
    new FleetHost35().ui.Start(Ed301.Short,3,2,false,true);
    new FleetHost35().ui.Start(Ed301.Short,4,3,true,false);
    Console.WriteLine("PASS production NL71 decode: Oak 13, Fir 12 groups, 49 rail copies, 16 shared textures");
   }
   Console.WriteLine(mode+" PASS: depot gate, "+(available?38:16)+" menu combinations per train");
   return available;
  }
 }
}
