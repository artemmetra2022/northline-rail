// Executes the *actual* Editor guard/importer on the checked-out bytes with the project's narrow AssetDatabase adapter.
// The adapter's BuildPipeline.BuildPlayer always throws; no Unity Player/APK is built here.
using System;using System.IO;using System.Linq;using System.Text;
using RailSim;using RailSim.Editor;using UnityEditor;using UnityEditor.AssetImporters;using UnityEditor.Build;using UnityEditor.Build.Reporting;
using UnityEngine;using UnityEngine.Rendering.Universal;
internal static class CheckoutProof37{
 const string Marker="Assets/Rail/Resources/PrivateFleet035Ready.txt";
 static int I32(byte[]b,int a)=>(b[a]<<24)|(b[a+1]<<16)|(b[a+2]<<8)|b[a+3];
 static void Test(bool ok,string s){if(!ok)throw new Exception(s);}
 static void Register(){
     foreach(var file in Directory.EnumerateFiles("Assets/Rail","*",SearchOption.AllDirectories)){
         var p=file.Replace('\\','/');var e=Path.GetExtension(p);UnityEngine.Object asset=null;
         if(e==".railmesh"){var ctx=new AssetImportContext{assetPath=p};new StockImporter().OnImportAsset(ctx);asset=ctx.Main;}
         else if(e==".txt"||e==".bytes")asset=new TextAsset{bytes=File.ReadAllBytes(p)};
         else if(e==".shader")asset=new Shader{name=p};else if(e==".ttf")asset=new Font{dynamic=true};
         else if(e==".png"){using var s=File.OpenRead(p);var b=new byte[24];Test(s.Read(b,0,24)==24,"truncated png "+p);asset=new Texture2D{width=I32(b,16),height=I32(b,20)};}
         if(asset!=null)AssetDatabase.Assets.Add(p,asset);
     }
     AssetDatabase.Assets["Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"]=new PostProcessData();
 }
 static void Guard()=>new NorthlineBuildGuard().OnPreprocessBuild(new BuildReport{summary=new BuildSummary{platform=BuildTarget.Android}});
 static void Reject(byte[] bytes,string label){
     AssetDatabase.Assets[Marker]=new TextAsset{bytes=bytes};
     try{Guard();}catch(BuildFailedException e){Test(e.Message=="Invalid PrivateFleet035Ready marker","wrong deny: "+e.Message);Console.WriteLine("Rejected "+label+" with actual production BuildFailedException: "+e.Message);return;}
     throw new Exception("Accepted invalid marker "+label);
 }
 static void Main(string[] args){
     Directory.SetCurrentDirectory(args[0]);Register();byte[] exact=File.ReadAllBytes(Marker);Guard();
     Test(AssetDatabase.Reads.Contains(Marker),"marker branch skipped");
     Test(AssetDatabase.Reads.Contains("Assets/Rail/World/Resources/Sosnovaya37/Signal.railmesh"),"station preflight skipped");
     Console.WriteLine("PASS actual NorthlineBuildGuard.OnPreprocessBuild(Android) -> PrepareRendering -> ValidateAssets -> ValidateAdditionalFleet35 / ValidateSosnovaya37; genuine importer used. No player built.");
     Reject(File.ReadAllBytes(args[1]),"actual baseline Windows-style CRLF checkout");var broken=(byte[])exact.Clone();broken[0]=(byte)'X';Reject(broken,"wrong ASCII signature");
     AssetDatabase.Assets[Marker]=new TextAsset{bytes=exact};Guard();Console.WriteLine("PASS restored canonical checkout");}
}
