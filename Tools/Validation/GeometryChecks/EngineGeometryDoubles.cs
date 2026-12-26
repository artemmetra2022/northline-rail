// Only for the offline geometry harness outside Assets. No Unity rendering or physics is claimed.
using System;
using System.Collections.Generic;
using Q=System.Numerics.Quaternion;
using V=System.Numerics.Vector3;

namespace UnityEngine
{
    internal static class PlayerPrefs{internal static readonly Dictionary<string,int> data39=new Dictionary<string,int>();public static int GetInt(string key,int fallback)=>data39.TryGetValue(key,out var v)?v:fallback;public static void SetInt(string key,int value)=>data39[key]=value;public static void Save(){}}
    internal static class Mathf
    {
        public const float PI=(float)Math.PI,Rad2Deg=180f/PI,Deg2Rad=PI/180f;
        public static float Repeat(float a,float b)=>a-(float)Math.Floor(a/b)*b;public static float Floor(float v)=>(float)Math.Floor(v);
        public static float Abs(float v)=>Math.Abs(v);
        public static float Clamp01(float v)=>Math.Max(0,Math.Min(1,v));
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
        public static float Pow(float a,float b)=>(float)Math.Pow(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static int CeilToInt(float v)=>(int)Math.Ceiling(v);
        // Same deterministic height field for both variant paths. Not Unity native PerlinNoise.
        public static float PerlinNoise(float x,float y)=>(float)(.5+.22*Math.Sin(x*2.7+y*.8)+.20*Math.Sin(x*.79-y*1.89));
        public static float Sin(float v)=>(float)Math.Sin(v);
        public static float Cos(float v)=>(float)Math.Cos(v);
        public static float Asin(float v)=>(float)Math.Asin(v);
        public static float Sqrt(float v)=>(float)Math.Sqrt(v);
        public static int FloorToInt(float x)=>(int)Math.Floor(x);
        public static int Clamp(int x,int a,int b)=>Math.Max(a,Math.Min(b,x));
        public static float Clamp(float v,float a,float b)=>Math.Max(a,Math.Min(b,v));
        public static float Min(float a,float b)=>Math.Min(a,b);public static float Max(float a,float b)=>Math.Max(a,b);public static int RoundToInt(float v)=>(int)Math.Round(v);public static float Tan(float a)=>(float)Math.Tan(a);
        public static int Min(int a,int b)=>Math.Min(a,b);
    }
    public struct Vector4 {public float x,y,z,w;public Vector4(float x,float y,float z,float w){this.x=x;this.y=y;this.z=z;this.w=w;}
        public static Vector4 zero=>new Vector4();public static implicit operator Vector4(Vector3 v)=>new Vector4(v.x,v.y,v.z,0);}
    public struct Vector2 {public static Vector2 zero=>new Vector2(0,0);public static Vector2 up=>new Vector2(0,1);public static Vector2 one=>new Vector2(1,1);public static Vector2 right=>new Vector2(1,0);public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public static Vector2 operator *(Vector2 v,float f)=>new Vector2(v.x*f,v.y*f);}
    public struct Bounds
    {
        public Vector3 center,size;public Vector3 extents=>size*.5f;public Bounds(Vector3 c,Vector3 s){center=c;size=s;}
        public void Expand(Vector3 amount){size+=amount;}
        public void Encapsulate(Vector3 point)
        {
            var a=center-size*.5f;var b=center+size*.5f;
            a=new Vector3(Math.Min(a.x,point.x),Math.Min(a.y,point.y),Math.Min(a.z,point.z));
            b=new Vector3(Math.Max(b.x,point.x),Math.Max(b.y,point.y),Math.Max(b.z,point.z));
            center=(a+b)*.5f;size=b-a;
        }
    }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        internal V Net=>new V(x,y,z);
        internal Vector3(V v){x=v.X;y=v.Y;z=v.Z;}
        public static Vector3 one=>new Vector3(1,1,1);
        public static Vector3 zero=>new Vector3();
        public static Vector3 right=>new Vector3(1,0,0);
        public static Vector3 up=>new Vector3(0,1,0);
        public static Vector3 down=>new Vector3(0,-1,0);
        public static Vector3 forward=>new Vector3(0,0,1);
        public static Vector3 back=>new Vector3(0,0,-1);
        public float sqrMagnitude=>x*x+y*y+z*z;
        public float magnitude=>(float)Math.Sqrt(sqrMagnitude);
        public Vector3 normalized=>magnitude>1e-5f?this*(1f/magnitude):zero;
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        public static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(V.Cross(a.Net,b.Net));
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*Mathf.Clamp(t,0,1);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator -(Vector3 a)=>a*(-1);
        public static Vector3 operator *(Vector3 a,float b)=>new Vector3(a.x*b,a.y*b,a.z*b);
        public static Vector3 operator *(float s,Vector3 a)=>a*s;
        public static Vector3 operator /(Vector3 a,float s)=>a*(1f/s);
    }
    public struct Quaternion
    {
        Q q;Quaternion(Q q){this.q=q;}
        public static Quaternion identity=>new Quaternion(Q.Identity);public static Quaternion Inverse(Quaternion v)=>new Quaternion(Q.Inverse(v.q));
        public static Quaternion AngleAxis(float a,Vector3 n)=>new Quaternion(Q.CreateFromAxisAngle(n.normalized.Net,a*Mathf.Deg2Rad));
        public static Quaternion FromToRotation(Vector3 a,Vector3 b){a=a.normalized;b=b.normalized;float d=Vector3.Dot(a,b);if(d>.999999f)return identity;if(d<-.999999f)return AngleAxis(180f,Math.Abs(a.x)<.8f?Vector3.Cross(a,Vector3.right):Vector3.Cross(a,Vector3.up));var v=Vector3.Cross(a,b);return new Quaternion(Q.Normalize(new Q(v.Net,1+d)));}
        public static Quaternion Euler(float pitch,float yaw,float roll)=>new Quaternion(Q.CreateFromYawPitchRoll(yaw*Mathf.Deg2Rad,pitch*Mathf.Deg2Rad,roll*Mathf.Deg2Rad));
        public static Quaternion LookRotation(Vector3 f)=>LookRotation(f,Vector3.up);
        public static Quaternion LookRotation(Vector3 f,Vector3 up){f=f.normalized;var x=Vector3.Cross(up,f).normalized;var y=Vector3.Cross(f,x);
        return new Quaternion(Q.CreateFromRotationMatrix(new System.Numerics.Matrix4x4(x.x,x.y,x.z,0,y.x,y.y,y.z,0,f.x,f.y,f.z,0,0,0,0,1))); }
        public static Quaternion operator *(Quaternion a,Quaternion b)=>new Quaternion(Q.Multiply(a.q,b.q));
        public static Quaternion Lerp(Quaternion a,Quaternion b,float t)=>new Quaternion(Q.Normalize(Q.Lerp(a.q,b.q,Mathf.Clamp(t,0,1))));
        public static Vector3 operator *(Quaternion q,Vector3 v)=>new Vector3(V.Transform(v.Net,q.q));
    }
    public struct Color32{public byte r,g,b,a;public Color32(byte r,byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;}}
    public class Object
    {
        public static implicit operator bool(Object value)=>!ReferenceEquals(value,null);
        public static void Destroy(Object item){} public static T Instantiate<T>(T old) where T:Object,new()=>new T();
    }
    public class ScriptableObject:Object{} public static class Application{public static bool isEditor=>true;}
    public class Component:Object
    {
        public GameObject gameObject {get;internal set;}
        public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:Component,new()=>gameObject.GetComponent<T>();
    }
    public class MonoBehaviour:Component{}
    public class Transform:Component
    {
        public Transform parent {get;private set;}public readonly List<Transform> children=new List<Transform>();
        public Vector3 localPosition,localScale=Vector3.one;public Quaternion localRotation=Quaternion.identity;
        public Vector3 position{get=>parent==null?localPosition:parent.TransformPoint(localPosition);set=>localPosition=parent==null?value:parent.InverseTransformPoint(value);}
        public Quaternion rotation{get=>parent==null?localRotation:parent.rotation*localRotation;set=>localRotation=parent==null?value:Quaternion.Inverse(parent.rotation)*value;}
        public string name=>gameObject.name;public Vector3 right=>rotation*Vector3.right;public Vector3 up=>rotation*Vector3.up;public int childCount=>children.Count;public Transform GetChild(int n)=>children[n];public Vector3 forward=>rotation*Vector3.forward;
        public Vector3 TransformPoint(Vector3 v){v=localPosition+localRotation*new Vector3(v.x*localScale.x,v.y*localScale.y,v.z*localScale.z);return parent==null?v:parent.TransformPoint(v);}
        public Vector3 InverseTransformPoint(Vector3 v){if(parent!=null)v=parent.InverseTransformPoint(v);v=Quaternion.Inverse(localRotation)*(v-localPosition);return new Vector3(v.x/localScale.x,v.y/localScale.y,v.z/localScale.z);}
        public void SetParent(Transform p,bool world){var pos=position;var rot=rotation;if(parent!=null)parent.children.Remove(this);parent=p;if(parent!=null)parent.children.Add(this);if(world){position=pos;rotation=rot;}}
        public void SetPositionAndRotation(Vector3 p,Quaternion q){position=p;rotation=q;}
    }
    public class RectTransform:Transform{public Vector2 sizeDelta;}
    public struct Color
    {
        public float r,g,b,a;public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}
        public static implicit operator Color(Color32 c)=>new Color(c.r/255f,c.g/255f,c.b/255f,c.a/255f);
        public static Color operator *(Color a,Color b)=>new Color(a.r*b.r,a.g*b.g,a.b*b.b,a.a*b.a);
        public Color gamma=>new Color((float)Math.Pow(r,1/2.2),(float)Math.Pow(g,1/2.2),(float)Math.Pow(b,1/2.2),a);public Color linear=>new Color((float)Math.Pow(r,2.2),(float)Math.Pow(g,2.2),(float)Math.Pow(b,2.2),a);
        public override bool Equals(object o)=>o is Color c && r==c.r&&g==c.g&&b==c.b&&a==c.a;public override int GetHashCode()=>r.GetHashCode()^g.GetHashCode();
        public static bool operator !=(Color a,Color b)=>!a.Equals(b);public static bool operator ==(Color a,Color b)=>a.Equals(b);
        public static Color operator *(Color c,float f)=>new Color(c.r*f,c.g*f,c.b*f,c.a*f);
        public static Color operator +(Color a,Color b)=>new Color(a.r+b.r,a.g+b.g,a.b+b.b,a.a+b.a);
        public static Color Lerp(Color a,Color b,float t)=>a*(1-t)+b*t;
        public static Color white=>new Color(1,1,1);public static Color black=>new Color(0,0,0);
    }
    public enum TextAnchor{MiddleCenter,MiddleRight,MiddleLeft}
    public static class Debug{public static void LogWarning(object message){Console.WriteLine("Unity warning (adapter): "+message);}}
    public class Shader:Object{public static readonly HashSet<string> Missing=new HashSet<string>();public static readonly Dictionary<string,float> GlobalFloats39=new Dictionary<string,float>();public static void SetGlobalFloat(string key,float value){GlobalFloats39[key]=value;}public static Shader Find(string name)=>Missing.Contains(name)?null:new Shader{name=name};public string name;public bool isSupported=true;public static int PropertyToID(string s)=>s.GetHashCode();public static readonly Dictionary<string,Vector4> G=new Dictionary<string,Vector4>();public static void SetGlobalVector(string s,Vector4 v){G[s]=v;}}
    public enum TextureFormat{RGBA32} public enum TextureWrapMode{Clamp} public enum FilterMode{Bilinear}
    public class Texture2D:Object{public string name;public TextureWrapMode wrapMode;public FilterMode filterMode;public int width,height,updates;public Color32[] pixels;
        public Texture2D(){}public Texture2D(int w,int h,TextureFormat f,bool mip,bool linear){width=w;height=h;}
        public void SetPixels32(Color32[] v){pixels=(Color32[])v.Clone();}public void Apply(bool a,bool b){updates++;}}
    public class TextAsset:Object{public byte[] bytes;}
    public class Resources{public static readonly HashSet<string> MissingShaders=new HashSet<string>();public static string Directory;public static T Load<T>(string key)where T:Object,new()
        {if(typeof(T)==typeof(RailSim.StockModel))return RailSim.StockFixture.Load(Directory,key) as T;
        if(typeof(T)==typeof(Shader))return MissingShaders.Contains(key)?null:new Shader{name=key} as T;
        if(typeof(T)==typeof(Texture2D)&&key.StartsWith("Sosnovaya37/")&&!System.IO.File.Exists(System.IO.Path.Combine(Directory,key+".png")))return null;
        if(typeof(T)==typeof(Texture2D))return new Texture2D{name=key,width=key=="Flora29/Atlas"?4096:1024,height=key=="Flora29/Atlas"?2048:1024} as T;
        if(typeof(T)==typeof(TextAsset))return new TextAsset{bytes=System.IO.File.ReadAllBytes(System.IO.Path.Combine(Directory,key+".bytes"))} as T;return new T();}}
    public class MaterialPropertyBlock{public readonly Dictionary<string,Color> colors39=new Dictionary<string,Color>();public void SetColor(string k,Color c){colors39[k]=c;}public void Clear(){colors39.Clear();vectors39.Clear();values.Clear();}public readonly Dictionary<string,Vector4> vectors39=new Dictionary<string,Vector4>();public void SetVector(string key,Vector4 value){vectors39[key]=value;}public readonly Dictionary<int,float> values=new Dictionary<int,float>();public void SetFloat(int id,float value){values[id]=value;}}
    public class Font:Object
    {
        public static event Action<Font> textureRebuilt {add{} remove{}}
        public Material material=new Material();
    }
    public class TextMesh:Component {public Font font;public TextAnchor anchor;public int fontSize;public float characterSize;public Color color;public string text;}
    public class Material:Object
    {
        public string name;public readonly Dictionary<string,Vector4> vec=new Dictionary<string,Vector4>();public readonly Dictionary<string,Texture2D> tex=new Dictionary<string,Texture2D>();public void SetVector(string n,Vector4 v){vec[n]=v;}public Color color=Color.white,emission=Color.black;public readonly Dictionary<string,float> numbers=new Dictionary<string,float>();public void SetFloat(string k,float v){numbers[k]=v;}public void SetColor(int k,Color c){if(k==Shader.PropertyToID("_EmissionColor"))emission=c;}
        public int renderQueue;public void SetOverrideTag(string k,string v){}public void SetShaderPassEnabled(string k,bool v){}public void EnableKeyword(string s){}public void SetColor(string k,Color c){if(k=="_EmissionColor")emission=c;}public bool enableInstancing;public Shader shader;public Material(){}public Material(Shader s){shader=s;}
        public Texture2D mainTexture;public void SetTexture(string key,Texture2D t){mainTexture=t;tex[key]=t;}
    }
    public class Mesh:Object
    {
        public string sourceKey;public bool isReadable=true;public void MarkDynamic(){} public Color32[] colors32{get=>colors;set=>colors=value;} public Vector3[] vertices {get=>positions;set=>positions=value;}public Vector2[] uv,uv2;public Bounds bounds;public Vector3[] delta,rest;
        public int[] GetTriangles(int slot)=>submeshes[slot];public void SetUVs(int channel,List<Vector2> a){if(channel==0)uv=a.ToArray();}public void SetUVs(int ix,List<Vector3> t){if(ix==1)delta=t.ToArray();else rest=t.ToArray();}public void RecalculateNormals(){normals=new Vector3[positions.Length];for(int i=0;i<triangles.Length;i+=3){int a=triangles[i],b=triangles[i+1],c=triangles[i+2];var n=Vector3.Cross(positions[b]-positions[a],positions[c]-positions[a]);normals[a]+=n;normals[b]+=n;normals[c]+=n;}for(int i=0;i<normals.Length;i++)normals[i]=normals[i].normalized;}public void RecalculateBounds(){if(positions==null||positions.Length==0)return;bounds=new Bounds(positions[0],Vector3.zero);foreach(var p in positions)bounds.Encapsulate(p);}
        public uint GetIndexCount(int submesh)=>(uint)(submeshes.Count>submesh?submeshes[submesh].Length:triangles.Length);
        public string name;public Rendering.IndexFormat indexFormat {get;set;}
        public Vector3[] positions=Array.Empty<Vector3>(),normals=Array.Empty<Vector3>();public int[] triangles=Array.Empty<int>();public Color32[] colors=Array.Empty<Color32>();
        public void SetVertices(List<Vector3> t){positions=t.ToArray();}public void SetNormals(List<Vector3> t){normals=t.ToArray();}
        public void SetColors(List<Color32> t){colors=t.ToArray();}public int subMeshCount;public readonly List<int[]> submeshes=new List<int[]>();public void SetTriangles(List<int> t,int slot,bool bounds=true){while(submeshes.Count<=slot)submeshes.Add(Array.Empty<int>());submeshes[slot]=t.ToArray();subMeshCount=submeshes.Count;if(submeshes.Count==1)triangles=submeshes[0];else{var all=new List<int>();foreach(var a in submeshes)all.AddRange(a);triangles=all.ToArray();}}
        public void UploadMeshData(bool drop){}
    }
    public class MeshFilter:Component{public Mesh sharedMesh {get;set;}}
    public class MeshCollider:Component{public Mesh sharedMesh;}
    public class BoxCollider:Component{public Vector3 center,size;}
    public class Renderer:Component {}
    public struct LOD{public float screenRelativeTransitionHeight;public Renderer[] renderers;public LOD(float r,Renderer[] v){screenRelativeTransitionHeight=r;renderers=v;}}
    public class LODGroup:Component{public LOD[] lods;public void SetLODs(LOD[] l){lods=l;}public void RecalculateBounds(){}}
    public class MeshRenderer:Renderer{public Rendering.LightProbeUsage lightProbeUsage;public Bounds localBounds{get;set;}public bool enabled=true,receiveShadows=true;public MaterialPropertyBlock block;public void SetPropertyBlock(MaterialPropertyBlock p){block=p;}public Material[] sharedMaterials;public Material sharedMaterial {get=>sharedMaterials!=null&&sharedMaterials.Length!=0?sharedMaterials[0]:null;set{if(sharedMaterials==null||sharedMaterials.Length==0)sharedMaterials=new Material[1];sharedMaterials[0]=value;}}public Rendering.ShadowCastingMode shadowCastingMode {get;set;}}
    public class GameObject:Object
    {
        public int layer;
        public Transform transform;public string name;public bool activeSelf=true;
        readonly Dictionary<Type,Component> components=new Dictionary<Type,Component>();
        public GameObject(string title,params Type[] types){name=title;transform=Array.IndexOf(types,typeof(RectTransform))>=0?(Transform)new RectTransform():new Transform();transform.gameObject=this;components[transform.GetType()]=transform;foreach(Type t in types) Add(t);}
        Component Add(Type t)
        {
            if(components.TryGetValue(t,out var existing))return existing;
            var c=(Component)Activator.CreateInstance(t);c.gameObject=this;components[t]=c;
            if(t==typeof(TextMesh))Add(typeof(MeshRenderer));return c;
        }
        public bool activeInHierarchy=>activeSelf && (transform.parent==null || transform.parent.gameObject.activeInHierarchy);
        public void SetActive(bool active){activeSelf=active;}
        public T AddComponent<T>()where T:Component,new()=>(T)Add(typeof(T));
        public T GetComponent<T>()where T:Component,new()=>components.TryGetValue(typeof(T),out var c)?(T)c:null;
    }
}
namespace UnityEngine.Rendering{public enum CullMode{Off}public enum BlendMode{SrcAlpha,OneMinusSrcAlpha}public enum RenderQueue{Transparent}public enum IndexFormat {UInt16,UInt32} public enum ShadowCastingMode {Off,On}}
namespace RailSim{
    public static class Art
    {
        public static UnityEngine.Material Surface(string name,UnityEngine.Color tint,float m=0,float s=.28f){var mat=new UnityEngine.Material{name=name,color=tint};mat.numbers["_Metallic"]=m;mat.numbers["_Smoothness"]=s;return mat;}
        public static UnityEngine.Font Font {get;}=new UnityEngine.Font();
        public static UnityEngine.Material Glow(string n,UnityEngine.Color c,float strength=1.5f){var mat=new UnityEngine.Material{name=n,color=c,emission=c.linear*strength};mat.numbers["_QA_Glow"]=1;return mat;}
    }
}

