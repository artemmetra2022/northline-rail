// Compile AndroidBuild.Build, the real preparation guard, Need, Map35 and
// ValidateTrack71 verbatim. Substitute Unity APIs and unrelated asset checks.
using System;
using System.IO;
using UnityEngine;
namespace RailSim.Editor {
 internal static partial class AndroidBuild {
  static void PrepareRendering(){}
  static void ValidateAssets()=>ValidateTrack71();
  static class Application {
   public static bool isBatchMode=>false;
   public static string dataPath=>Path.GetFullPath("Assets");
  }
  static class Debug {public static void Log(string message){}}
  static class AssetDatabase {
   public static T LoadAssetAtPath<T>(string path) where T:UnityEngine.Object=>Resources.FileAsset<T>(path);
  }
  enum NamedBuildTarget {Android}
  enum ScriptingImplementation {Unset,IL2CPP}
  enum AndroidArchitecture {Unset,ARM64}
  enum AndroidSdkVersions {Unset,AndroidApiLevelAuto}
  enum UIOrientation {Unset,AutoRotation}
  enum BuildTarget {Unset,Android}
  enum BuildOptions {None}
  enum BuildResult {Succeeded,Failed}
  class BuildFailedException:Exception {public BuildFailedException(string reason):base(reason){}}
  class BuildPlayerOptions {public string[] scenes;public string locationPathName;public BuildTarget target;public BuildOptions options;}
  static class EditorUserBuildSettings {public static bool buildAppBundle=true;}
  static class PlayerSettings {
   public static string id,productName="Existing label";
   public static ScriptingImplementation backend;
   public static string GetApplicationIdentifier(NamedBuildTarget t)=>id;
   public static void SetApplicationIdentifier(NamedBuildTarget t,string name){id=name;}
   public static void SetScriptingBackend(NamedBuildTarget t,ScriptingImplementation s){backend=s;}
   public static UIOrientation defaultInterfaceOrientation;
   public static bool allowedAutorotateToLandscapeLeft,allowedAutorotateToLandscapeRight,allowedAutorotateToPortrait,allowedAutorotateToPortraitUpsideDown;
   public static class Android {
    public static bool useCustomKeystore=true,optimizedFramePacing=true;
    public static AndroidSdkVersions targetSdkVersion;
    public static AndroidArchitecture targetArchitectures;
   }
  }
  class BuildReport {
   public (BuildResult result,int totalErrors,int totalSize) summary=(BuildResult.Succeeded,0,1);
  }
  const string Normal="com.northline.rail", Preview="com.northline.rail.studio79";
  static bool preview,captured;
  static int fault;
  static class BuildPipeline {
   public static BuildReport BuildPlayer(BuildPlayerOptions opt){
    if(captured||!PreparedForBuild||opt.scenes.Length!=1||opt.scenes[0]!="Assets/Scenes/North.unity"||
       opt.target!=BuildTarget.Android||opt.locationPathName!="build/Android/Northline.apk"||
       EditorUserBuildSettings.buildAppBundle||PlayerSettings.backend!=ScriptingImplementation.IL2CPP||
       PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64||PlayerSettings.Android.useCustomKeystore||
       PlayerSettings.id!=(preview?Preview:Normal)||
       PlayerSettings.productName!=(preview?"Северная линия":"Existing label"))
        throw new Exception("invalid Android identity or player configuration");
    captured=true;
    if(fault==1)throw new IOException("injected pipeline failure");
    var report=new BuildReport();
    if(fault==2)report.summary=(BuildResult.Failed,1,0);
    return report;
   }
  }
  static void Attempt(bool fresh,string rejection=null,int failure=0){
   preview=fresh;captured=false;fault=failure;
   string original=PlayerSettings.id=fresh?"org.example.previous":Normal;
   try{
    Build();
    if(rejection!=null||failure!=0)throw new Exception("build should have been rejected "+rejection);
   }catch(IOException e)when(failure==1&&e.Message=="injected pipeline failure"){
   }catch(BuildFailedException e)when(rejection!=null&&e.Message.Contains(rejection)||
       failure==2&&e.Message.Contains("Android build failed")){
   }
   if(captured!=(rejection==null)||PreparedForBuild||PlayerSettings.productName!="Existing label"||PlayerSettings.id!=original)
    throw new Exception("Android settings not restored or build gate bypassed");
  }
  internal static void Gate(string mode){
   string reason=mode switch{
    "mixed"=>"Mixed railway assets",
    "wrong-version" or "wrong-count"=>"Incorrect track resource version",
    "truncated"=>"Invalid track packet",
    "bad-size"=>"Invalid fleet atlas dimensions",
    "resources"=>null,
    _=>"Missing or incorrectly imported"
   };
   Attempt(false,reason);
   Console.WriteLine(mode+" PASS: production Track71 build gate");
  }
  public static void Verify(){
   // run.py gives each invocation a disposable copy of the real assets.
   if(!File.Exists(".disposable-forest-fixture"))throw new Exception("use Forest70/run.py");
   // A shadow marker inside Assets must never opt in.
   File.WriteAllText("Assets/.fresh12-preview","decoy");
   string[] names={".fresh12-preview",".forest70-preview",World+"Forest70/Oak.bytes",World+"Forest70/Fir.bytes"};
   for(int state=0;state<16;state++){
    for(int i=0;i<names.Length;i++){
     if((state&(1<<i))!=0)File.WriteAllText(names[i],"test");
     else File.Delete(names[i]);
    }
    Attempt((state&1)!=0,(state&12)!=0?"Mixed railway assets":null);
   }
   foreach(var name in names)File.Delete(name);
   File.Delete("Assets/.fresh12-preview");
   for(int i=0;i<2;i++){
    if(i==1)File.WriteAllText(".fresh12-preview","test");
    Attempt(i==1,null,1);
    Attempt(i==1,null,2);
   }
   File.Delete(".fresh12-preview");
   PlayerSettings.Android.optimizedFramePacing=false;
   Attempt(false,"Frame Pacing");
   PlayerSettings.Android.optimizedFramePacing=true;
   Console.WriteLine("PASS 16 identity/legacy-file combinations, 4 injected pipeline failures and Swappy disabled");
  }
 }
}
