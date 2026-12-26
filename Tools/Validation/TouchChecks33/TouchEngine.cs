using System;
namespace UnityEngine
{
    // Axis-aligned, top-left anchored overlay rectangles only (the TouchCanvas contract).
    // No raycast or input logic beyond returning supplied engine events.
    public struct Rect
    {
        public float x,y,width,height;
        public float xMin=>x;public float yMin=>y;public float xMax=>x+width;public float yMax=>y+height;
        public Rect(float x,float y,float w,float h){this.x=x;this.y=y;width=w;height=h;}
        public override bool Equals(object o)=>o is Rect r&&x==r.x&&y==r.y&&width==r.width&&height==r.height;
        public override int GetHashCode()=>HashCode.Combine(x,y,width,height);
        public static bool operator ==(Rect a,Rect b)=>a.Equals(b);
        public static bool operator !=(Rect a,Rect b)=>!a.Equals(b);
    }
    public enum SpriteMeshType{FullRect}
    public class Sprite:Object
    {
        public Texture2D texture;
        public static Sprite Create(Texture2D t,Rect r,Vector2 p,float a,uint b,SpriteMeshType m,Vector4 border)=>new Sprite{texture=t};
    }
    public struct Touch{public int fingerId;public Vector2 position;public TouchPhase phase;}
    public static class Input
    {
        public static Touch[] Frame=Array.Empty<Touch>();
        public static int touchCount=>Frame.Length;
        public static Touch GetTouch(int i)=>Frame[i];
        public static Vector2 mousePosition;
        public static bool MouseDown,MouseUp,MouseHeld;
        public static bool GetMouseButtonDown(int i)=>MouseDown;
        public static bool GetMouseButtonUp(int i)=>MouseUp;
        public static bool GetMouseButton(int i)=>MouseHeld;
    }
    public static class RectTransformUtility
    {
        public static Vector2 ScreenPoint(RectTransform r,Vector2 local)
        {
            float x=local.x,y=local.y;Canvas c=null;
            for(var p=(Transform)r;p!=null;p=p.parent)
            {
                if(p.GetComponent<Canvas>() is Canvas canvas){c=canvas;break;}
                var rect=(RectTransform)p;
                if(rect.pivot.x!=0||rect.pivot.y!=1||rect.anchorMin.x!=0||rect.anchorMin.y!=1||rect.anchorMax.x!=0||rect.anchorMax.y!=1)
                    throw new InvalidOperationException("Unsupported overlay anchoring");
                x+=rect.anchoredPosition.x;y+=rect.anchoredPosition.y;
            }
            if(c==null||c.renderMode!=RenderMode.ScreenSpaceOverlay)throw new InvalidOperationException("Expected overlay canvas");
            return new Vector2(x*c.scaleFactor,Screen.height+y*c.scaleFactor);
        }
        public static bool ScreenPointToLocalPointInRectangle(RectTransform r,Vector2 p,Camera camera,out Vector2 local)
        {
            var origin=ScreenPoint(r,new Vector2());var one=ScreenPoint(r,new Vector2(1,0));float scale=one.x-origin.x;
            local=(p-origin)/scale;return true;
        }
        public static bool RectangleContainsScreenPoint(RectTransform r,Vector2 p)
        {ScreenPointToLocalPointInRectangle(r,p,null,out var q);return q.x>=0&&q.x<=r.sizeDelta.x&&q.y<=0&&q.y>=-r.sizeDelta.y;}
    }
}
namespace UnityEngine.UI
{
    public class Image:UnityEngine.Component
    {
        public UnityEngine.RectTransform rectTransform=>(UnityEngine.RectTransform)transform;
        public bool raycastTarget;public UnityEngine.Color color;public UnityEngine.Sprite sprite;
        public enum Type{Sliced}public Type type;
    }
}
