// Test only: overlay hierarchy and screen-to-control geometry. No rendering.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UnityEngine
{
    internal static partial class Mathf
    {
        public static float SmoothStep(float a,float b,float x)=>Lerp(a,b,Clamp01(x)*Clamp01(x)*(3-2*Clamp01(x)));
    }
    public partial struct Color
    {
        public static Color gray=>new Color(.5f,.5f,.5f);
        public static Color clear=>new Color();
    }
    public static partial class Application {public static string persistentDataPath;}
    public static partial class Debug { public static void LogException(Exception e)=>throw e; }
    public partial class MonoBehaviour
    {
        public bool enabled=true;
        public bool isActiveAndEnabled=>enabled && gameObject.activeInHierarchy;
    }
    public partial class Texture2D
    {
        public Texture2D(int width,int height,TextureFormat format,bool mip):this(width,height,format,mip,false){}
        public void SetPixels(Color[] c){}
    }
    public partial class Material { public void SetVectorArray(string k,Vector4[] a){} }
    public partial struct Matrix4x4
    {
        // Needed only for module normals; this proof inspects positions, not shading.
        public Matrix4x4 inverse=>this;
        public Matrix4x4 transpose=>this;
        public Vector3 MultiplyVector(Vector3 p)=>MultiplyPoint3x4(p)-MultiplyPoint3x4(Vector3.zero);
    }
    public partial struct Vector2
    {
        public static Vector2 operator *(float f,Vector2 a)=>a*f;
        public static Vector2 operator /(Vector2 a,float f)=>a*(1/f);
        public static Vector2 operator +(Vector2 a,Vector2 b)=>new Vector2(a.x+b.x,a.y+b.y);
        public static Vector2 operator -(Vector2 a,Vector2 b)=>new Vector2(a.x-b.x,a.y-b.y);
        public static Vector2 operator -(Vector2 a)=>a*(-1);
        public static float Dot(Vector2 a,Vector2 b)=>a.x*b.x+a.y*b.y;
        public static Vector2 Min(Vector2 a,Vector2 b)=>new Vector2(Math.Min(a.x,b.x),Math.Min(a.y,b.y));
        public static Vector2 Max(Vector2 a,Vector2 b)=>new Vector2(Math.Max(a.x,b.x),Math.Max(a.y,b.y));
        public float sqrMagnitude=>x*x+y*y;
        public float magnitude=>Mathf.Sqrt(sqrMagnitude);
        public Vector2 normalized=>magnitude<=1e-5f?zero:this/magnitude;
    }
    public partial struct Vector3
    {
        public static Vector3 ProjectOnPlane(Vector3 v,Vector3 n)=>v-Dot(v,n)*n;
        public static implicit operator Vector3(Vector2 v)=>new Vector3(v.x,v.y,0);
        public static implicit operator Vector2(Vector3 v)=>new Vector2(v.x,v.y);
    }
    public struct Rect
    {
        public float x,y,width,height;
        public Rect(float x,float y,float w,float h){this.x=x;this.y=y;width=w;height=h;}
        public float xMin=>x; public float yMax=>y+height;
        public Vector2 position=>new Vector2(x,y);
        public Vector2 size=>new Vector2(width,height);
        public bool Contains(Vector2 p)=>p.x>=x && p.x<x+width && p.y>=y && p.y<yMax;
        public bool Overlaps(Rect r)=>x<r.x+r.width-.5 && x+width>r.x+.5 && y<r.yMax-.5 && yMax>r.y+.5;
        public static bool operator ==(Rect a,Rect b)=>a.Equals(b);
        public static bool operator !=(Rect a,Rect b)=>!a.Equals(b);
        public override bool Equals(object b)=>b is Rect r && r.x==x && r.y==y && r.width==width && r.height==height;
        public override int GetHashCode()=>x.GetHashCode();
    }
    public partial class RectTransform {public Vector2 anchorMin,anchorMax,pivot,anchoredPosition;}
    public class CanvasRenderer:Component{}
    public enum RenderMode {ScreenSpaceOverlay}
    public class Canvas:Component
    {
        public RenderMode renderMode; public int sortingOrder; public float scaleFactor=1;
    }
    public enum SpriteMeshType {FullRect}
    public class Sprite:UnityEngine.Object
    {
        public Texture2D texture;
        public static Sprite Create(Texture2D t,Rect r,Vector2 p,int u,int b,SpriteMeshType k,Vector4 border)=>new Sprite{texture=t};
    }
    public enum HorizontalWrapMode {Overflow,Wrap}
    public enum VerticalWrapMode {Overflow,Truncate}
    public static class RectTransformUtility
    {
        public static Rect ScreenRect(RectTransform target)
        {
            float x=0,y=0,scale=1;
            var chain=new Stack<RectTransform>();
            for (var t=target;t!=null;t=t.parent as RectTransform) chain.Push(t);
            foreach(var t in chain)
            {
                var canvas=t.GetComponent<Canvas>();
                if (canvas) scale=canvas.scaleFactor;
                x+=scale*t.anchoredPosition.x;
                y+=scale*t.anchoredPosition.y;
                scale*=t.localScale.x;
            }
            float h=target.sizeDelta.y*scale;
            return new Rect(x,Screen.height+y-h,target.sizeDelta.x*scale,h);
        }
        public static bool RectangleContainsScreenPoint(RectTransform t,Vector2 p)=>ScreenRect(t).Contains(p);
        public static bool ScreenPointToLocalPointInRectangle(RectTransform t,Vector2 p,Camera c,out Vector2 local)
        {
            var r=ScreenRect(t);
            local=(p-new Vector2(r.x,r.yMax))*(t.sizeDelta.x/r.width);
            return true;
        }
    }
    public enum TouchPhase {Began,Moved,Stationary,Ended,Canceled}
    public enum KeyCode {Escape,C,H,Space,Return,R,G,W,S,A,D}
    public struct Touch {public int fingerId; public Vector2 position; public TouchPhase phase;}
    public static class Input
    {
        public static int touchCount=>touches.Length;
        public static Touch[] touches=Array.Empty<Touch>();
        public static Touch GetTouch(int i)=>touches[i];
        public static Vector2 mousePosition,mouseScrollDelta;
        public static bool down,up;
        public static bool GetMouseButtonDown(int i)=>down;
        public static bool GetMouseButtonUp(int i)=>up;
        public static bool GetMouseButton(int i)=>down;
        public static string inputString="";
        public static KeyCode? key;
        public static bool GetKeyDown(KeyCode k)=>key==k;
        public static bool GetKey(KeyCode k)=>key==k;
    }
    public static class Screen {public static int height; public static Rect safeArea;}
    public class UnityException:Exception {}
    public static class Time
    {
        public static float unscaledTime,time,fixedTime;
        public static float unscaledDeltaTime=.02f,deltaTime=.02f,fixedDeltaTime=.02f;
        public static double realtimeSinceStartupAsDouble=>unscaledTime;
    }
    public partial class Camera:Component
    {
        public int cullingMask=-1;
        public float nearClipPlane,fieldOfView;
        public Ray ScreenPointToRay(Vector2 p)=>default;
    }
    public struct Ray {public Vector3 direction;}
}

namespace UnityEngine.UI
{
    public class RectMask2D:Component{}
    public class Graphic:Component
    {
        public RectTransform rectTransform=>(RectTransform)transform;
        public bool raycastTarget; public Color color;
    }
    public class MaskableGraphic:Graphic
    {
        public void SetVerticesDirty(){}
        protected virtual void OnPopulateMesh(VertexHelper mesh){}
        public VertexHelper BuildMesh(){var mesh=new VertexHelper();OnPopulateMesh(mesh);return mesh;}
        public int Vertices()=>BuildMesh().currentVertCount;
    }
    public class VertexHelper
    {
        public int currentVertCount;
        public readonly List<float[]> Points=new List<float[]>();
        public readonly List<int[]> Faces=new List<int[]>();
        public void Clear(){currentVertCount=0; Points.Clear(); Faces.Clear();}
        public void AddVert(Vector3 point,Color32 ink,Vector2 uv)
        {
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y)) throw new Exception("plan vertex");
            Points.Add(new float[]{point.x,point.y,ink.r,ink.g,ink.b}); currentVertCount++;
        }
        public void AddTriangle(int a,int b,int c)
        {
            if(a<0||b<0||c<0||a>=currentVertCount||b>=currentVertCount||c>=currentVertCount)
                throw new Exception("bad UI mesh");
            Faces.Add(new int[]{a,b,c});
        }
    }
    public class Image:Graphic
    {
        public enum Type {Sliced}
        public Type type; public Sprite sprite;
    }
    public class Text:Graphic
    {
        public string text;
        public Font font;
        public int fontSize,resizeTextMaxSize,resizeTextMinSize;
        public bool resizeTextForBestFit,supportRichText;
        public TextAnchor alignment;
        public HorizontalWrapMode horizontalOverflow;
        public VerticalWrapMode verticalOverflow;
    }
}
namespace UnityEngine
{
    internal static partial class Mathf
    {
        public static float Sign(float x)=>x<0?-1:1;
        public static float MoveTowards(float a,float b,float delta)=>a+Clamp(b-a,-delta,delta);
    }
    public partial struct Vector4
    {
        public static Vector4 one=>new Vector4(1,1,1,1);
        public static Vector4 operator *(Vector4 v,float x)=>new Vector4(v.x*x,v.y*x,v.z*x,v.w*x);
    }
    public partial struct Quaternion
    {
        public static Quaternion Slerp(Quaternion a,Quaternion b,float t)=>Lerp(a,b,t);
    }
    public static class TransformHelp
    {
        public static Vector3 InverseTransformDirection(this Transform t,Vector3 v)=>Quaternion.Inverse(t.rotation)*v;
    }
}
