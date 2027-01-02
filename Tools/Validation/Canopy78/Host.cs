// Managed geometry adapter. Native drawing, shaders and resource I/O are not timed.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace UnityEngine.Rendering {
    public enum MeshUpdateFlags { DontRecalculateBounds }
    public struct SubMeshDescriptor {
        public int indexStart,indexCount,firstVertex,vertexCount; public Bounds bounds;
        public SubMeshDescriptor(int start,int count){this=default;indexStart=start;indexCount=count;}
    }
    public enum IndexFormat { UInt16,UInt32 }
    public enum ShadowCastingMode { Off,On,ShadowsOnly }
    public enum LightProbeUsage { Off }
    public enum CullMode { Off }
}
namespace UnityEngine {
    internal static partial class Mathf {
        public static int Abs(int a)=>Math.Abs(a);
        public static float Atan2(float a,float b)=>MathF.Atan2(a,b);
        public static float SmoothStep(float a,float b,float t){t=Clamp01(t);return a+(b-a)*t*t*(3-2*t);}
        public static float MoveTowards(float a,float b,float t)=>Math.Abs(a-b)<=t?b:a+Math.Sign(b-a)*t;
    }
    public partial struct Bounds {
        public void Expand(float s)=>size+=Vector3.one*s;
        public float SqrDistance(Vector3 p){
            var v=p-center;var e=extents;
            return new Vector3(Math.Max(0,Math.Abs(v.x)-e.x),Math.Max(0,Math.Abs(v.y)-e.y),Math.Max(0,Math.Abs(v.z)-e.z)).sqrMagnitude;
        }
    }
    public partial struct Quaternion {public bool Equals(Quaternion other)=>q==other.q;}
    public partial struct Vector3 {
        public bool Equals(Vector3 other)=>Net==other.Net;
        public static Vector3 left=>-right;
        public static Vector3 Max(Vector3 a,Vector3 b)=>new Vector3(Math.Max(a.x,b.x),Math.Max(a.y,b.y),Math.Max(a.z,b.z));
        public static Vector3 Min(Vector3 a,Vector3 b)=>new Vector3(Math.Min(a.x,b.x),Math.Min(a.y,b.y),Math.Min(a.z,b.z));
    }
    public partial struct Matrix4x4 {
        public Matrix4x4 inverse=>throw new NotSupportedException();
        public Matrix4x4 transpose=>throw new NotSupportedException();
        public Vector3 MultiplyVector(Vector3 v)=>throw new NotSupportedException();
        public static Matrix4x4 Translate(Vector3 p)=>TRS(p,Quaternion.identity,Vector3.one);
    }
    public struct CombineInstance {public Mesh mesh; public Matrix4x4 transform;}
    public struct Plane {
        public Vector3 normal; public float d;
        public float GetDistanceToPoint(Vector3 p)=>Vector3.Dot(normal,p)+d;
    }
    public class Camera:Object {
        public static Camera main=new Camera();
        public static int allCamerasCount=1;
        public bool stereoEnabled,isActiveAndEnabled=true;
        public int cullingMask=-1;
        public Vector3 pos,forward;
    }
    public static class GeometryUtility {
        public static void CalculateFrustumPlanes(Camera camera,Plane[] planes){
            var a=camera.forward;var b=Vector3.Cross(a,Vector3.up).normalized;
            for(int i=0;i<6;i++){
                var n=i==0?a:i==1?-a:(a*(i<4?.98f:.54f)+(i<4?b:Vector3.up)*(i%2==0?1:-1)).normalized;
                planes[i]=new Plane{normal=n,d=-Vector3.Dot(n,camera.pos)+(i==1?1430:0)};
            }
        }
        public static bool TestPlanesAABB(Plane[] planes,Bounds box){
            foreach(var p in planes){
                var n=p.normal;var e=box.extents;
                if(p.GetDistanceToPoint(box.center)+Math.Abs(e.x*n.x)+Math.Abs(e.y*n.y)+Math.Abs(e.z*n.z)<0)return false;
            }
            return true;
        }
    }
    public struct Color { public static Color white=>default; }
    public class UnityException:Exception{}
    public static class Debug {
        public static void LogWarning(object s){if(!Graphics.fail&&!s.ToString().StartsWith("Flora74 "))throw new Exception(s.ToString());}
        public static void Log(object s){}
    }
    public static class Time {
        public static double realtimeSinceStartupAsDouble=>unscaledTime;
        public static float unscaledTime,unscaledDeltaTime=1f/120;
        public static int frameCount;
    }
    public static class Application {public static bool isEditor=>true;}
    public class Object {
        public bool dead;
        public string name;
        public static implicit operator bool(Object v)=>v!=null&&!v.dead;
        public static void Destroy(Object v){if(v)v.dead=true;}
        public static GameObject Instantiate(GameObject source,Transform parent,bool world){
            var g=new GameObject(source.name);g.transform.SetParent(parent,false);return g;
        }
    }
    public class ScriptableObject:Object {}
    public class Component:Object {
        public GameObject gameObject;
        public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:Component,new()=>gameObject.GetComponent<T>();
    }
    public class Transform:Component {
        public Transform parent;
        public Vector3 localScale=Vector3.one,position,localPosition;
        public Quaternion localRotation,rotation;
        public Transform Find(string n){
            var t=new GameObject(n).transform;t.SetParent(this,false);return t;
        }
        public void SetParent(Transform p,bool world){parent=p;}
        public void SetPositionAndRotation(Vector3 p,Quaternion q){Meter.poses++;position=p;rotation=q;}
    }
    public class GameObject:Object {
        public Transform transform;
        public bool activeSelf=true;
        public bool activeInHierarchy=>activeSelf && !dead && (!transform.parent||transform.parent.gameObject.activeInHierarchy);
        public int layer;
        MeshFilter filter;MeshRenderer renderer;
        public GameObject(string title,params Type[] types){
            name=title;transform=new Transform{gameObject=this};
            foreach(var type in types)if(type==typeof(MeshFilter))AddComponent<MeshFilter>();else AddComponent<MeshRenderer>();
        }
        public void SetActive(bool a){activeSelf=a;}
        public T GetComponent<T>()where T:Component,new()=>typeof(T)==typeof(MeshFilter)?filter as T:renderer as T;
        public T AddComponent<T>()where T:Component,new(){
            var c=new T{gameObject=this};
            if(c is MeshFilter f)filter=f;else if(c is MeshRenderer r)renderer=r;
            return c;
        }
        public T[] GetComponentsInChildren<T>(bool inactive)where T:Component,new()=>
            new T[]{new MeshFilter{sharedMesh=new Mesh{bounds=new Bounds(Vector3.zero,new Vector3(8,3,11))}} as T};
    }
    public class MeshFilter:Component {
        Mesh current;
        public Mesh sharedMesh {get{Meter.reads++;return current;}set{current=value;}}
        public Mesh peek=>current;
    }
    public class MeshRenderer:Component {
        public bool allowOcclusionWhenDynamic,enabled=true,isVisible=true;
        public Material sharedMaterial;public Material[] sharedMaterials;
        public Rendering.LightProbeUsage lightProbeUsage;public Rendering.ShadowCastingMode shadowCastingMode;
    }
    public class Mesh:Object {
        public Rendering.IndexFormat indexFormat;
        public int[] triangles;
        public Vector2[] uv;
        public Vector3[] normals,vertices;
        public Color32[] colors32;
        public Bounds bounds;public bool isReadable=true;
        public void RecalculateBounds(){
            bounds=new Bounds(vertices[0],Vector3.zero);foreach(var p in vertices)bounds.Encapsulate(p);
        }
        public void Clear(){uv2=null;uv=null;axes=null;signature=0;faceCount=0;}
        // The CPU stand-in only checks LOD and transforms, not native baking.
        public void CombineMeshes(CombineInstance[] a,bool b,bool c){vertices=new[]{Vector3.zero};}
        public uint GetIndexCount(int a)=>(uint)triangles.Length;
        public int firstVertex,vertexCount,indexCount;
        public void UploadMeshData(bool drop){isReadable=!drop;}
        public void SetSubMesh(int slot,Rendering.SubMeshDescriptor d,Rendering.MeshUpdateFlags flags){
            if(!isReadable)throw new InvalidOperationException("unreadable");
            if(slot!=0||d.indexStart%18!=0||d.indexCount<=0||d.indexCount%18!=0||
               d.indexStart+d.indexCount>indexCount||d.firstVertex!=d.indexStart/6*4||
               d.vertexCount!=d.indexCount/6*4||!d.bounds.size.Equals(bounds.size)||
               !d.bounds.center.Equals(bounds.center))throw new Exception("invalid stand window");
            firstVertex=d.firstVertex;vertexCount=d.vertexCount;
        }
        public void MarkDynamic(){}
        public void SetNormals(List<Vector3> t){if(Meter.check)normals=t.ToArray();}
        public void SetColors(List<Color32> t){if(Meter.check)colors32=t.ToArray();}
        Vector3[] axes;Vector2[] uv2;
        public int faceCount;
        public ulong signature;
        public void SetVertices(List<Vector3> t){
            Meter.vertices+=t.Count;Meter.bytes+=12*t.Count;
            if(Meter.check)vertices=t.ToArray();
        }
        public void SetUVs(int c,List<Vector2> t){
            Meter.bytes+=8*t.Count;
            if(Meter.check){if(c==0)uv=t.ToArray();else uv2=t.ToArray();}
        }
        public void SetUVs(int c,List<Vector3> t){
            Meter.bytes+=12*t.Count;
            if(Meter.check)axes=t.ToArray();
        }
        public void SetTriangles(List<int> t,int slot,bool calc=true){
            indexCount=t.Count;
            Meter.bytes+=t.Count*(indexFormat==Rendering.IndexFormat.UInt16?2:4);
            if(!Meter.check)return;
            if(uv==null){
                foreach(int i in t){
                    signature=Meter.Add(signature,vertices[i]);
                    signature=Meter.Add(signature,normals[i]);
                    var c=colors32[i];
                    signature=(signature^(uint)(c.r|(c.g<<8)|(c.b<<16)|(c.a<<24)))*1099511628211;
                }
                return;
            }
            faceCount=t.Count/3;
            if(calc){
                var lo=vertices[0];var hi=vertices[0];
                foreach(var v in vertices){lo=Vector3.Min(lo,v);hi=Vector3.Max(hi,v);}
                bounds=new Bounds((lo+hi)*.5f,hi-lo);
            }
            // Sum complete triangle signatures to allow different mesh bins
            // while comparing every drawn vertex and every shader input.
            ulong h=1;int k=0;signature=0;
            foreach(int i in t){
                h=Meter.Add(h,vertices[i]);
                if(axes!=null)h=Meter.Add(h,axes[i]);
                var u=uv[i];
                if(uv2==null&&axes==null){
                    h=Meter.Add(h,u.x==-4?0:Math.Abs(u.x));h=Meter.Add(h,u.x<0?1f:0f);h=Meter.Add(h,u.y);
                }else{
                    h=Meter.Add(h,u.x);h=Meter.Add(h,u.y);
                    if(uv2!=null)h=Meter.Add(h,uv2[i].y);
                }
                if(++k==3){signature+=h;h=1;k=0;}
            }
        }
    }
    public class Material:Object {
        public Texture2D mainTexture;
        public bool enableInstancing;
        public Material(){}
        public Material(Shader s){}
        public Material(Material m){}
        public void SetFloat(string n,float v){}
        public void EnableKeyword(string n){}
        public bool IsKeywordEnabled(string n)=>true;
        public void SetTexture(string n,Texture2D t){mainTexture=t;}
        public Texture2D GetTexture(string n)=>mainTexture;
        public void SetVectorArray(string n,Vector4[] a){}
        public void SetVector(string n,Vector4 a){if(n=="_NLTreeLod74")Meter.near=a.x;}
    }
    public class Shader:Object {
        public bool isSupported=true;
        public static int PropertyToID(string n)=>n.GetHashCode();
        public static void SetGlobalVector(string n,Vector4 v){}
        public static void SetGlobalVector(int n,Vector4 v){}
        public static void SetGlobalFloat(string n,float v){}
    }
    public class TextAsset:Object {public byte[] bytes;}
    public class Texture2D:Object {public int width,height;}
    public static class Resources {
        public static string Directory;
        public static T Load<T>(string key)where T:Object{
            if(typeof(T)==typeof(Material))return new Material() as T;
            if(typeof(T)==typeof(GameObject))return new GameObject(key) as T;
            if(typeof(T)==typeof(Shader))return new Shader() as T;
            if(typeof(T)==typeof(Texture2D))return new Texture2D{width=4096,height=2048} as T;
            if(typeof(T)==typeof(TextAsset)){
                var path=key.StartsWith("WagonMobile/")?Path.Combine(Directory,"../../Resources"):Directory;
                return new TextAsset{bytes=File.ReadAllBytes(Path.Combine(path,key+".bytes"))} as T;
            }
            if(typeof(T)==typeof(RailSim.StockModel)){
                var stock=new RailSim.StockModel{Parts=new RailSim.StockModel.Part[8]};
                int i=0;
                foreach(string n in new[]{"Body","Front","Rear","Axle0","Axle1","Axle2","Axle3","Coal"})
                    stock.Parts[i++]=new RailSim.StockModel.Part{Mesh=new Mesh{name=n},Materials=new[]{"Passenger"}};
                return stock as T;
            }
            throw new NotSupportedException(key);
        }
        public static void UnloadAsset(Object o){}
    }
    public static class Graphics {
        public static bool fail;
        public static void RenderMeshInstanced(RenderParams rp,Mesh mesh,int sub,List<Matrix4x4> batch){
            if(fail)throw new InvalidOperationException();
            if(batch.Count>511)throw new Exception("batch overflow");
            Meter.submitted+=batch.Count;
            if(Meter.check)foreach(var m in batch){
                ulong h=(ulong)mesh.name[16]+((ulong)mesh.name[mesh.name.Length-1]<<8)+((ulong)rp.shadowCastingMode<<16);
                h=Meter.Add(h,new Vector3(m.m03,m.m13,m.m23));
                h=Meter.Add(h,new Vector3(m.m00,m.m10,m.m20));
                h=Meter.Add(h,new Vector3(m.m01,m.m11,m.m21));
                h=Meter.Add(h,new Vector3(m.m02,m.m12,m.m22));
                h=Meter.Add(h,new Vector3(m.m30,m.m31,m.m32));h=Meter.Add(h,m.m33);
                Meter.draws+=h;
            }
        }
    }
    public static class Meter {
        public static bool check;
        public static float near;
        public static long vertices,bytes,poses,submitted,reads;
        public static ulong draws;
        public static ulong Add(ulong h,float v)=>(h^(uint)BitConverter.SingleToInt32Bits(v))*1099511628211;
        public static ulong Add(ulong h,Vector3 p)=>Add(Add(Add(h,p.x),p.y),p.z);
    }
}
namespace RailSim {
    internal partial class RailWorld {internal const float Side37=-4.64f;}
    internal static class Art {internal static Material Surface(string name,Color tint,float m,float s)=>new Material();}
    internal static class RollingStock {
        internal static Quaternion WheelSpin(float metres,float r)=>Quaternion.Euler(57.29578f*metres/r,0,0);
    }
}
