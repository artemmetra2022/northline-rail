// Narrow independent .NET test double. No Unity Editor or player is executed.
// Native import, shader compilation, asset serialization and build stripping are NOT simulated.
using System;
using System.Collections.Generic;
using System.IO;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public static void DestroyImmediate(Object o){}
        public static implicit operator bool(Object o)=>o!=null;
        public static bool operator !(Object o)=>o==null;
    }
    public class ScriptableObject:Object
    {
        public static T CreateInstance<T>() where T:ScriptableObject,new()=>new T();
    }
    public struct Vector2 {public float x,y;public Vector2(float a,float b){x=a;y=b;}}
    public struct Vector3 {public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;} public static Vector3 zero=>new Vector3(); public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}
    public static class Mathf{public static float Max(float a,float b)=>Math.Max(a,b);}
    public sealed class Mesh:Object
    {
        public Rendering.IndexFormat indexFormat;
        public Vector3[] vertices,normals;
        public Vector2[] uv;
        int[][] slots;
        public int vertexCount=>vertices?.Length??0;
        public int subMeshCount{get=>slots?.Length??0;set=>slots=new int[value][];}
        public bool BoundsCalculated {get;private set;}
        public bool TangentsCalculated {get;private set;}
        public int[] Indices(int s)=>slots[s];
        public int[] GetTriangles(int s)=>(int[])slots[s].Clone();
        public void SetVertices(List<Vector3> v)=>vertices=v.ToArray();
        public void SetNormals(List<Vector3> v)=>normals=v.ToArray();
        public void SetUVs(int channel,List<Vector2> v){if(channel!=0)throw new ArgumentException();uv=v.ToArray();}
        public void SetTriangles(List<int> a,int slot,bool bounds)=>SetTriangles(a.ToArray(),slot,bounds);
        public uint GetIndexCount(int index)=>(uint)(slots[index]?.Length??0);
        public void SetTriangles(int[] a,int slot,bool bounds)
        {
            if(a.Length%3!=0)throw new ArgumentException("Non-triangle index count");
            foreach(int i in a)if(i<0||i>=vertexCount)throw new ArgumentOutOfRangeException(nameof(a),"Index outside mesh vertices");
            if(indexFormat==Rendering.IndexFormat.UInt16 && vertexCount>65535)throw new InvalidOperationException("16-bit index format exceeded");
            slots[slot]=(int[])a.Clone();
            if(bounds)RecalculateBounds();
        }
        public void RecalculateTangents()
        {
            if(vertices==null||normals?.Length!=vertices.Length||uv?.Length!=vertices.Length)throw new InvalidDataException("Tangent inputs inconsistent");
            TangentsCalculated=true;
        }
        public void RecalculateBounds()
        {
            if(vertices==null||normals?.Length!=vertexCount||uv?.Length!=vertexCount)throw new InvalidDataException("Vertex channels inconsistent");
            foreach(var p in vertices)if(!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z))throw new InvalidDataException("Nonfinite vertex");
            foreach(var p in normals)if(!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z))throw new InvalidDataException("Nonfinite normal");
            foreach(var p in uv)if(!float.IsFinite(p.x)||!float.IsFinite(p.y))throw new InvalidDataException("Nonfinite uv");
            BoundsCalculated=true;
        }
        public void ClearSlotForAudit(int slot){slots[slot]=Array.Empty<int>();}
    }
    public class Shader:Object {public static Shader Find(string name)=>new Shader{name=name};}
    public class Texture2D:Object {public int width,height;}
    public class TextAsset:Object {public byte[] bytes;}
    public class Font:Object {public bool dynamic;}
    public class Material:Object
    {
        public Shader shader;public bool enableInstancing;
        public readonly HashSet<string> Keywords=new HashSet<string>();
        readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,float> values=new Dictionary<string,float>();
        public Material(Shader s){shader=s??throw new ArgumentNullException(nameof(s));}
        public void SetTexture(string n,Texture2D t){textures[n]=t;}
        public Texture2D GetTexture(string n)=>textures.TryGetValue(n,out var t)?t:null;
        public void SetFloat(string n,float f){values[n]=f;}
        public float GetFloat(string n)=>values.TryGetValue(n,out float f)?f:0;
        public void EnableKeyword(string n){Keywords.Add(n);}
    }
    public static class Application {public static bool isBatchMode=true;}
    public static class QualitySettings {public static Rendering.Universal.UniversalRenderPipelineAsset renderPipeline;}
    public static class Debug {public static void Log(object o)=>Console.WriteLine(o);}
    public enum UIOrientation{AutoRotation}
}
namespace UnityEngine.Rendering
{
    public enum IndexFormat{UInt16,UInt32}
    public static class GraphicsSettings {public static Universal.UniversalRenderPipelineAsset defaultRenderPipeline;}
}
namespace UnityEngine.Rendering.Universal
{
    public sealed class UniversalRendererData:UnityEngine.ScriptableObject{public PostProcessData postProcessData;}
    public sealed class PostProcessData:UnityEngine.ScriptableObject{}
    public sealed class UniversalRenderPipelineAsset:UnityEngine.ScriptableObject
    {
        public UniversalRendererData Renderer;
        public bool supportsHDR,Soft;
        public int shadowCascadeCount,mainLightShadowmapResolution,msaaSampleCount;
        public float shadowDistance;
        public static UniversalRenderPipelineAsset Create(UniversalRendererData r)=>new UniversalRenderPipelineAsset{Renderer=r};
    }
}
namespace UnityEditor.AssetImporters
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ScriptedImporterAttribute:Attribute {public ScriptedImporterAttribute(int n,string ext){}}
    public abstract class ScriptedImporter {public abstract void OnImportAsset(AssetImportContext context);}
    public sealed class AssetImportContext
    {
        public string assetPath;
        public readonly Dictionary<string,UnityEngine.Object> Subassets=new Dictionary<string,UnityEngine.Object>();
        public UnityEngine.Object Main {get;private set;}
        public void AddObjectToAsset(string id,UnityEngine.Object item)
        {
            if(item==null||string.IsNullOrEmpty(id))throw new ArgumentException("Invalid imported object");
            Subassets.Add(id,item);
        }
        public void SetMainObject(UnityEngine.Object item)
        {
            if(!Subassets.ContainsValue(item))throw new ArgumentException("Main not registered");
            Main=item;
        }
    }
}
namespace UnityEditor
{
    using UnityEngine;
    using UnityEngine.Rendering.Universal;
    [AttributeUsage(AttributeTargets.Method)] public sealed class InitializeOnLoadMethodAttribute:Attribute{}
    [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItemAttribute:Attribute{public MenuItemAttribute(string s){}}
    public static class EditorApplication {public static Action delayCall;}
    public static class AssetDatabase
    {
        public static readonly Dictionary<string,UnityEngine.Object> Assets=new Dictionary<string,UnityEngine.Object>();
        public static readonly HashSet<string> Folders=new HashSet<string>{"Assets"};
        public static readonly HashSet<string> Reads=new HashSet<string>();
        public static int Saves,Creates;
        public static T LoadAssetAtPath<T>(string path) where T:UnityEngine.Object
        {
            Reads.Add(path);return Assets.TryGetValue(path,out var a)?a as T:null;
        }
        public static bool IsValidFolder(string path)=>Folders.Contains(path);
        public static string CreateFolder(string parent,string child)
        {
            if(!Folders.Contains(parent))throw new ArgumentException("Missing parent");
            string path=parent+"/"+child;Folders.Add(path);return path;
        }
        public static void CreateAsset(UnityEngine.Object a,string path){if(a==null||!Folders.Contains(path.Substring(0,path.LastIndexOf('/'))))throw new ArgumentException(path);Assets.Add(path,a);Creates++;}
        public static void SaveAssets(){Saves++;}
    }
    public static class EditorUtility
    {
        public static readonly List<UnityEngine.Object> Dirtied=new List<UnityEngine.Object>();
        public static void SetDirty(UnityEngine.Object o){Dirtied.Add(o);}
    }
    public sealed class SerializedProperty
    {
        readonly UniversalRenderPipelineAsset pipeline;
        public SerializedProperty(UniversalRenderPipelineAsset p){pipeline=p;}
        public bool boolValue{get=>pipeline.Soft;set=>pipeline.Soft=value;}
    }
    public sealed class SerializedObject
    {
        readonly UniversalRenderPipelineAsset pipeline;
        public static bool HasSoftField=true;
        public SerializedObject(UnityEngine.Object obj){pipeline=(UniversalRenderPipelineAsset)obj;}
        public SerializedProperty FindProperty(string name)=>name=="m_SoftShadowsSupported"&&HasSoftField?new SerializedProperty(pipeline):null;
        public void ApplyModifiedPropertiesWithoutUndo(){}
    }
    public static class PlayerSettings
    {
        public static void SetApplicationIdentifier(Build.NamedBuildTarget t,string s)=>throw new NotSupportedException("No player build");
        public static void SetScriptingBackend(Build.NamedBuildTarget t,ScriptingImplementation i)=>throw new NotSupportedException("No player build");
        public static class Android {public static bool optimizedFramePacing=true;public static AndroidArchitecture targetArchitectures;public static AndroidSdkVersions targetSdkVersion;public static bool useCustomKeystore;}
        public static UIOrientation defaultInterfaceOrientation;
        public static bool allowedAutorotateToLandscapeLeft,allowedAutorotateToLandscapeRight,allowedAutorotateToPortrait,allowedAutorotateToPortraitUpsideDown;
    }
    public enum ScriptingImplementation{IL2CPP}
    public enum AndroidArchitecture{ARM64}
    public enum AndroidSdkVersions{AndroidApiLevelAuto}
    public static class EditorUserBuildSettings{public static bool buildAppBundle;}
    public enum BuildTarget{Android,StandaloneWindows}
    public enum BuildOptions{None}
    public struct BuildPlayerOptions{public string[] scenes;public string locationPathName;public BuildTarget target;public BuildOptions options;}
    public static class BuildPipeline{public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions o)=>throw new NotSupportedException("No player build");}
}
namespace UnityEditor.Build
{
    public sealed class BuildFailedException:Exception{public BuildFailedException(string why):base(why){}}
    public struct NamedBuildTarget{public static NamedBuildTarget Android=>default;}
    public interface IPreprocessBuildWithReport{int callbackOrder{get;}void OnPreprocessBuild(Reporting.BuildReport report);}
}
namespace UnityEditor.Build.Reporting
{
    public sealed class BuildReport{public BuildSummary summary;}
    public struct BuildSummary{public UnityEditor.BuildTarget platform;public BuildResult result;public int totalErrors;public ulong totalSize;}
    public enum BuildResult{Succeeded,Failed}
}
