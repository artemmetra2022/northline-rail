// Signatures only for the runtime-side preflight in Vl10Audio60.cs.
// Do not pass when using real UnityEditor assemblies. No Editor code execution.
namespace UnityEditor{
 public static class AssetDatabase{
  public static T LoadAssetAtPath<T>(string path) where T:UnityEngine.Object =>throw new System.NotSupportedException();
  public static string GUIDToAssetPath(string id)=>throw new System.NotSupportedException();
  public static string[] FindAssets(string filter,string[] folders)=>throw new System.NotSupportedException();
 }
}
namespace UnityEditor.Build{
 public interface IPreprocessBuildWithReport{int callbackOrder{get;}void OnPreprocessBuild(Reporting.BuildReport report);}
 public class BuildFailedException:System.Exception{public BuildFailedException(string why):base(why){}}
}
namespace UnityEditor.Build.Reporting{public class BuildReport{}}
