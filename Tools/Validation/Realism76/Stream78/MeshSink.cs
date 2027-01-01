using System;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine.Rendering {
    enum ShadowCastingMode { Off, On }
    enum IndexFormat { UInt16, UInt32 }
}
namespace UnityEngine {
    struct Matrix4x4 {
        public Matrix4x4 inverse=>throw new NotSupportedException();
        public Matrix4x4 transpose=>throw new NotSupportedException();
        public Vector3 MultiplyPoint3x4(Vector3 a)=>throw new NotSupportedException();
        public Vector3 MultiplyVector(Vector3 a)=>throw new NotSupportedException();
    }
    struct Bounds { public Bounds(Vector3 c,Vector3 size){} }
    struct Vector2 {public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}}
    struct Color {
        public float a;public static Color white=>new Color{a=1};
        public static implicit operator Color(Color32 v)=>new Color{a=v.a/255f};
        public Color linear=>this;
        public static Color operator*(Color c,float x)=>c;
    }
    enum TextAnchor { MiddleCenter }
    class Object {
        public static implicit operator bool(Object o)=>o!=null;
        public static void Destroy(Object o){}
        public string name;
    }
    sealed class GameObject:Object {
        readonly Dictionary<Type,Component> all=new Dictionary<Type,Component>();
        public Transform transform;
        public static int Count;
        public bool activeSelf=true;
        public GameObject(string name,params Type[] types){
            Count++;this.name=name;transform=AddComponent<Transform>();
            foreach(Type t in types)Add(t);
        }
        public void SetActive(bool on)=>activeSelf=on;
        Component Add(Type t){
            var c=all[t]=(Component)Activator.CreateInstance(t);c.gameObject=this;
            if(t==typeof(TextMesh))Add(typeof(MeshRenderer));
            return c;
        }
        public T AddComponent<T>() where T:Component=>(T)Add(typeof(T));
        public T GetComponent<T>() where T:Component=>(T)all[typeof(T)];
    }
    class Component:Object {
        public GameObject gameObject;
        public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();
    }
    sealed class Transform:Component {
        public Transform parent;
        public Vector3 position,localScale;public Quaternion rotation;
        public void SetParent(Transform p,bool keep){parent=p;}
        public void SetPositionAndRotation(Vector3 p,Quaternion q){position=p;rotation=q;}
    }
    sealed class TextMesh:Component {
        public string font,text;public TextAnchor anchor;public Color color;
        public float characterSize;public int fontSize;
    }
    sealed class Shader:Object {
        public bool isSupported=>true;
        public static Shader Find(string key)=>new Shader();
    }
    sealed class Texture2D:Object {}
    static class Debug { public static void LogWarning(string v)=>throw new Exception(v); }
    static class Resources { public static T Load<T>(string id) where T:new()=>new T(); }
    sealed class Material:Object {
        public static int Count;
        public Shader shader;public Color color;
        public Material(Shader shader){this.shader=shader;Count++;}
        public void SetColor(string key,Color c){color=c;}
        public void SetTexture(string key,Texture2D t){}
        public void EnableKeyword(string key){}
    }
    sealed class Mesh:Object {
        public Rendering.IndexFormat indexFormat;public Bounds bounds;
        public Vector3[] vertices;public Vector2[] uv;public int[] triangles;
        public bool sealedBuffer;
        public static int Count,Peak,Total;
        int nNormal,nColor;
        public void SetVertices(List<Vector3> v){vertices=v.ToArray();}
        public void SetNormals(List<Vector3> n){nNormal=n.Count;}
        public void SetColors(List<Color32> c){nColor=c.Count;}
        public void SetTriangles(List<int> ids,int sub){triangles=ids.ToArray();}
        public void UploadMeshData(bool drop){
            int n=vertices.Length;
            if(!drop||sealedBuffer||n==0||n>65535||nNormal!=n||nColor!=n||triangles.Length%3!=0)
                throw new Exception("invalid mesh lifecycle: "+name);
            foreach(int k in triangles)if(k<0||k>=n)throw new Exception("index");
            foreach(var v in vertices)if(!float.IsFinite(v.sqrMagnitude))throw new Exception("position");
            sealedBuffer=true;Count++;Total+=n;Peak=Math.Max(Peak,n);
        }
    }
    class MeshFilter:Component { public Mesh sharedMesh; }
    class MeshRenderer:Component {
        public Material sharedMaterial;public bool enabled=true,receiveShadows=true;
        public Rendering.ShadowCastingMode shadowCastingMode;
    }
}
namespace RailSim {
    static class Art {public const string Font="adapter";}
    sealed class SosnovayaPack37 {
        public Material[] lensOn,lensOff;
        public MeshRenderer[] Place(Transform t,TrackPose a,bool b)=>throw new NotSupportedException();
    }
    public sealed partial class RailWorld {
        readonly RailRoute route=new RailRoute{Terrain45=true};
        readonly Transform transform=new GameObject("root").transform;
        readonly Material corridor=new Material(new Shader()),lettering=new Material(new Shader());
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly SignalOptics34.Palette signalPalette;
        float CameraFocus39=float.NaN;
        bool coast=true;
        RailWorld(){signalPalette=new SignalOptics34.Palette(corridor);}
        static void Need(bool ok,string what){if(!ok)throw new Exception(what);}
        void Show(float centre,float focus,int pressure=0,bool ultra=true){
            CameraFocus39=focus;
            Stream78(centre,ultra);
            Move78(centre,SortTrack78.Pose(route,focus,7).Position,ultra,pressure,.02f);
            if(!awake78)return;
            foreach(var g in groups78)if(g.ready){
                var mesh=g.filter.sharedMesh;
                Need(mesh&&mesh.sealedBuffer&&g.visible==g.filter.gameObject.activeSelf,"mesh/visibility");
                Need(mesh==(g.close?g.near:g.far),"assigned mesh LOD");
            }
        }
        void Run(){
            var r=FleetDrive35.Marshall78();
            var q=Sorting78=r.Sort78;
            Need(q.Command(SortCmd78.Push),"dispatch");
            Show(r.Position,r.Position);
            Need(aspects78[0].enabled&&aspects78[0].sharedMaterial==signalPalette.For((Aspect)3),"cold M1 white");
            Need(switches78[1].gameObject.activeSelf,"blade M1");
            for(int j=0;j<20000&&q.Travel!=0;j++){
                r.Step(true,true);
                if(j%20==0)Show(r.Position,r.Position);
            }
            Show(r.Position,r.Position);
            Need(!q.Green&&aspects78[2].enabled&&aspects78[2].sharedMaterial==signalPalette.For(Aspect.Stop),"approach P2");
            Need(boards78[2].activeSelf&&boards78[2].name=="П2","board");
            for(int i=0;i<200&&!q.AtMark;i++)r.Step(true,true);
            Need(q.Command(SortCmd78.Work)&&q.Command(SortCmd78.Pull),"withdraw");
            Show(r.Position,r.Position);
            Need(aspects78[2].sharedMaterial==signalPalette.For((Aspect)3),"partial white");
            for(int i=1;i<=14;i++)if(i!=2)Need(aspects78[i].sharedMaterial==signalPalette.For(Aspect.Stop),"other protected");
            Sorting78=null;
            for(int pass=0;pass<5;pass++)for(int j=0;j<=480;j++){
                float s=pass%2==0?3000+5*j:5400-5*j;
                Show(s,s,0,true);
                Show(s,4180,2,false);
            }
            Need(groups78.Count==39&&built78==39,"stream count");
            foreach(var g in groups78)Need(g.detailed&&g.ready,"warm");
            int uploaded=Mesh.Count,objects=GameObject.Count,materials=Material.Count;
            for(int j=0;j<12;j++){
                coast=false;Show(3400,3400);Need(!works78.gameObject.activeSelf,"exit");
                coast=true;Show(3400,4180);Need(works78.gameObject.activeSelf,"return");
                Show(6100,6100);Show(8100,8100);Need(!awake78,"distance");
                Show(4180,4180);
            }
            Need(Mesh.Count==uploaded&&objects==GameObject.Count&&materials==Material.Count,"warm duplicate");
            Console.WriteLine($"PASS real SortStream78 + SortFabric78, 39 LOD groups, {meshes.Count} uploaded meshes, {Mesh.Total} vertices, peak {Mesh.Peak}; 12 exits/returns without new game objects/materials/meshes");
            Console.WriteLine("PASS cold M1, P2 stop, white withdrawal, 13 adjacent red, distant camera/LOD, bidirectional warm-up");
        }
        static void Main(){new RailWorld().Run();}
    }
}
