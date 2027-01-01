// AndroidBuild.Build() is compiled into this harness verbatim by run.py.
// Capture the identity at its BuildPlayer call; no APK is created.
using System;
using System.IO;
namespace RailSim.Editor {
 internal static partial class AndroidBuild {
  const string World="Assets/Rail/World/Resources/";
  static bool PreparedForBuild;
  static void ValidateAndroidPacing34(){}
  static void PrepareRendering(){}
  static void ValidateAssets(){}
  static class Application { public static bool isBatchMode=>false; }
  static class Debug {public static void Log(string message){}}
  enum NamedBuildTarget {Android}
  enum ScriptingImplementation {IL2CPP}
  enum AndroidArchitecture {ARM64}
  enum AndroidSdkVersions {AndroidApiLevelAuto}
  enum UIOrientation {AutoRotation}
  enum BuildTarget {Android}
  enum BuildOptions {None}
  enum BuildResult {Succeeded}
  class BuildFailedException:Exception {public BuildFailedException(string reason):base(reason){}}
  class BuildPlayerOptions {public string[] scenes;public string locationPathName;public BuildTarget target;public BuildOptions options;}
  static class EditorUserBuildSettings {public static bool buildAppBundle;}
  static class PlayerSettings {
   public static string id,productName="Existing label";
   public static void SetApplicationIdentifier(NamedBuildTarget t,string name){id=name;}
   public static void SetScriptingBackend(NamedBuildTarget t,ScriptingImplementation s){}
   public static UIOrientation defaultInterfaceOrientation;
   public static bool allowedAutorotateToLandscapeLeft,allowedAutorotateToLandscapeRight,allowedAutorotateToPortrait,allowedAutorotateToPortraitUpsideDown;
   public static class Android {public static bool useCustomKeystore;public static AndroidSdkVersions targetSdkVersion;public static AndroidArchitecture targetArchitectures;}
  }
  class BuildReport {
   public (BuildResult result,int totalErrors,int totalSize) summary=(BuildResult.Succeeded,0,1);
  }
  static bool preview,captured;
  static class BuildPipeline {
   public static BuildReport BuildPlayer(BuildPlayerOptions opt){
    if(!PreparedForBuild||opt.scenes.Length!=1||opt.scenes[0]!="Assets/Scenes/North.unity"||
       PlayerSettings.id!=(preview?"com.northline.rail.forest70":"com.northline.rail")||
       PlayerSettings.productName!=(preview?"Северная линия · 2 станции":"Existing label"))
        throw new Exception("invalid Android identity");
    captured=true;
    return new BuildReport();
   }
  }
  public static void Verify(){
   // This process runs only in the test's disposable empty directory.
   string original=Directory.GetCurrentDirectory();
   for(int state=0;state<8;state++){
    Directory.SetCurrentDirectory(Directory.CreateDirectory(Path.Combine(original,"case-"+Guid.NewGuid().ToString("N"))).FullName);
    Directory.CreateDirectory(World+"Forest70/");
    string[] names={".forest70-preview",World+"Forest70/Oak.bytes",World+"Forest70/Fir.bytes"};
    for(int i=0;i<3;i++){
     if((state&(1<<i))!=0)File.WriteAllText(names[i],"test");
    }
    preview=state==1;
    captured=false;
    try{Build();}finally{Directory.SetCurrentDirectory(original);}
    if(!captured||PreparedForBuild||PlayerSettings.productName!="Existing label"||PlayerSettings.id!="com.northline.rail")
     throw new Exception("Android settings not restored");
   }
   Console.WriteLine("PASS 8 build identity combinations (BuildPlayer stub)");
  }
 }
}
