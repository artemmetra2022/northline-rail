using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    // One captured region per finger. The view and both controllers can move independently.
    public abstract class TouchCanvas : MonoBehaviour
    {
        sealed class Region
        {
            public RectTransform Target;
            public Action<Vector2> Drag;
            public Action Tap, Hold, Release;
            public float PressedAt;
            public int? Owner;
        }

        readonly List<Region> controls = new List<Region>();
        readonly List<RectTransform> blockers = new List<RectTransform>();
        readonly Dictionary<int, Region> active = new Dictionary<int, Region>();
        readonly Dictionary<int, Vector2> looking = new Dictionary<int, Vector2>();
        Canvas canvas;
        RectTransform root;
        Rect screenArea;
        Sprite curved;
        Sprite circle;
        Sprite fade;
        Font display;
        protected float Width { get; private set; }
        protected float Height { get; private set; }
        protected abstract void Draw(RectTransform page);
        protected abstract void Pan(Vector2 delta);
        protected virtual bool PairEnabled39=>false;
        protected virtual void Pair39(Vector2 delta,float spread){}
        int pairA39=-1,pairB39=-1;Vector2 pairMid39;float pairGap39;
        void EndPair39(){pairA39=pairB39=-1;}
        void SamplePair39(){
            if(!PairEnabled39||looking.Count!=2){EndPair39();return;}
            var e=looking.GetEnumerator();e.MoveNext();int a=e.Current.Key;Vector2 p=e.Current.Value;
            e.MoveNext();int b=e.Current.Key;Vector2 q=e.Current.Value;
            if(a>b){int swap=a;a=b;b=swap;}
            var mid=(p+q)*.5f;float gap=(p-q).magnitude;
            if(a==pairA39&&b==pairB39)Pair39((mid-pairMid39)/canvas.scaleFactor,(gap-pairGap39)/canvas.scaleFactor);
            pairA39=a;pairB39=b;pairMid39=mid;pairGap39=gap;
        }
        protected virtual bool WorldPointer(int id,Vector2 point,TouchPhase phase,float scale) => false;
        protected virtual void CancelWorldInputs() { }

        protected void Setup()
        {
            canvas = new GameObject("Interface", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            display = Resources.Load<Font>("Russo");
            curved = Shape(12);
            circle = Shape(32);
            fade = Shape(0);
            Rebuild();
        }

        static Sprite Shape(int radius)
        {
            int side = radius == 0 ? 128 : 64;
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var colors = new Color[side * side];
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                var d = new Vector2(Mathf.Max(0, Mathf.Abs(x + .5f - 32) + radius - 32),
                                    Mathf.Max(0, Mathf.Abs(y + .5f - 32) + radius - 32));
                float a = radius == 0 ? 1f - Mathf.SmoothStep(0, 1, (x - 37f) / 90)
                                      : Mathf.Clamp01(radius + .5f - d.magnitude);
                colors[y * side + x] = new Color(1, 1, 1, a);
            }
            texture.SetPixels(colors);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, side, side), Vector2.one * .5f,
                100, 0, SpriteMeshType.FullRect, Vector4.one * (radius == 12 ? 13 : 0));
        }

        protected virtual Vector2 ReferenceSize(Rect safeArea) => new Vector2(1180,720);

        public void Rebuild()
        {
            ClearTouches();
            cameraList=null;
            controls.Clear();
            blockers.Clear();
            if (root)
            {
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
            }
            screenArea = Screen.safeArea;
            var reference = ReferenceSize(screenArea);
            float scale = Mathf.Min(screenArea.height / reference.y, screenArea.width / reference.x);
            canvas.scaleFactor = Mathf.Max(.1f, scale);
            Width = screenArea.width / canvas.scaleFactor;
            Height = screenArea.height / canvas.scaleFactor;
            root = RectAt((RectTransform)canvas.transform, "Safe area", screenArea.x / canvas.scaleFactor,
                (Screen.height - screenArea.yMax) / canvas.scaleFactor, Width, Height);
            Draw(root);
        }

        static RectTransform RectAt(RectTransform parent, string title, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        protected enum ShapeType { Rounded, Plain, Circle, Fade }

        protected Image Box(RectTransform parent, float x, float y, float w, float h,
                            Color color, ShapeType kind = ShapeType.Rounded)
        {
            var image = RectAt(parent, "Panel", x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            switch (kind)
            {
                case ShapeType.Rounded:
                    image.sprite = curved;
                    image.type = Image.Type.Sliced;
                    break;
                case ShapeType.Circle: image.sprite = circle; break;
                case ShapeType.Fade: image.sprite = fade; break;
            }
            return image;
        }

        protected Text Label(RectTransform parent, string value, float x, float y, float w, float h,
                             int size, Color ink, bool heavy = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = RectAt(parent, value, x, y, w, h).gameObject.AddComponent<Text>();
            t.raycastTarget = false;
            t.font = heavy ? display : Art.Font;
            t.fontSize = size;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = value;
            t.color = ink;
            return t;
        }

        protected void Button(RectTransform target, Action tapped)
        {
            controls.Add(new Region { Target = target, Tap = tapped });
        }

        RectTransform cameraList;
        int firstCameraButton;

        protected void CameraHold(Text label,int count,Func<int> current,Func<int,string> name,
            Func<int,bool> available,Action<int> select)
        {
            var button=controls.FindLast(control=>control.Target==label.transform.parent);
            button.Hold=()=>
            {
                CloseCameraList();
                firstCameraButton=controls.Count;
                var panel=Box(root,Width-386,96,368,16+50*((count+1)/2),new Color32(9,22,31,246)).rectTransform;
                cameraList=panel;
                int slot=0;
                for(int i=0;i<count;i++)
                {
                    int index=i;
                    string title=name(index);
                    if(title==null)continue;
                    bool enabled=available(index), selected=current()==index;
                    var bg=selected?new Color32(95,235,206,255):new Color32(42,63,76,255);
                    var fg=selected?Color.black:enabled?Color.white:Color.gray;
                    var row=Box(panel,8+178*(slot%2),8+50*(slot/2),174,44,bg).rectTransform;
                    Label(row,title,0,0,174,44,17,fg,true,TextAnchor.MiddleCenter);
                    Button(row,()=>
                    {
                        if(!enabled)return;
                        CloseCameraList();
                        select(index);
                    });
                    slot++;
                }
            };
        }

        void CloseCameraList()
        {
            if(!cameraList)return;
            cameraList.gameObject.SetActive(false);
            Destroy(cameraList.gameObject);
            cameraList=null;
            controls.RemoveRange(firstCameraButton,controls.Count-firstCameraButton);
        }

        protected void Drag(RectTransform target, Action<Vector2> moved)
        {
            controls.Add(new Region { Target = target, Drag = moved });
        }

        protected void Continuous(RectTransform pad,Action<Vector2> move,Action stop)
        {
            controls.Add(new Region{Target=pad,Drag=move,Release=stop});
        }

        protected void OpaqueHUD(RectTransform target) => blockers.Add(target);
        bool ObscuresCab(Vector2 point)
        {
            foreach(var r in blockers)
                if(r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r,point)) return true;
            return false;
        }
        protected float CanvasUnit30()=>canvas.scaleFactor;
        protected Vector2 GuideCanvasPoint30(Vector2 p)
        {return new Vector2((p.x-screenArea.xMin)/canvas.scaleFactor,(screenArea.yMax-p.y)/canvas.scaleFactor);}
        protected bool GuideWorldUncovered30(Vector2 p)
        {
            if(ObscuresCab(p))return false;
            foreach(var region in controls)if(region.Target.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(region.Target,p))return false;
            return true;
        }

        public void CancelCaptures()
        {
            CloseCameraList();
            ClearTouches();
        }

        public void ReadInput()
        {
            if (Screen.safeArea != screenArea) Rebuild();
            // Recover continuous controls if the OS drops an Ended event.
            foreach(var region in controls){
                if(region.Release==null||!region.Owner.HasValue)continue;
                int id=region.Owner.Value;
                bool live=id<0&&Input.GetMouseButton(0);
                for(int i=0;!live&&i<Input.touchCount;i++)live=Input.GetTouch(i).fingerId==id;
                if(!live){region.Release();region.Owner=null;active.Remove(id);}
            }
            if(PairEnabled39 && looking.Count>0){
                // Mobile OS may drop a finger during interruption without sending Ended.
                bool stale;do{stale=false;int missing=-1;foreach(var f in looking){
                    if(f.Key<0)continue;bool live=false;for(int j=0;j<Input.touchCount;j++)if(Input.GetTouch(j).fingerId==f.Key){live=true;break;}
                    if(!live){missing=f.Key;break;}
                }if(missing>=0){looking.Remove(missing);EndPair39();stale=true;}}while(stale);
            }
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    Pointer(t.fingerId, t.position, t.phase);
                }
                SamplePair39();
            }
            else if (Input.GetMouseButtonDown(0)) Pointer(-1, Input.mousePosition, TouchPhase.Began);
            else if (Input.GetMouseButtonUp(0)) Pointer(-1, Input.mousePosition, TouchPhase.Ended);
            else if (Input.GetMouseButton(0)) Pointer(-1, Input.mousePosition, TouchPhase.Moved);
        }

        void ClearTouches()
        {
            foreach (var activeControl in active.Values){activeControl.Owner=null;activeControl.Release?.Invoke();}
            CancelWorldInputs();
            active.Clear();
            looking.Clear();EndPair39();zoomFinger69=int.MinValue;last69=-10;
        }

        // Only taps left unclaimed by HUD widgets and 3D controls reach this gesture.
        int zoomFinger69=int.MinValue;
        Vector2 start69,prior69;
        float began69,last69=-10,blend69;
        bool zoom69;
        internal void CabLens69(Camera eye,bool cab){
            if(!cab){
                last69=-10;zoom69=false;blend69=0;zoomFinger69=int.MinValue;return;
            }
            blend69=Mathf.MoveTowards(blend69,zoom69?1:0,Time.unscaledDeltaTime*3.6f);
            if(blend69>0)eye.fieldOfView*=Mathf.Lerp(1,.54f,Mathf.SmoothStep(0,1,blend69));
        }
        void Pointer(int id, Vector2 point, TouchPhase phase)
        {
            if (phase == TouchPhase.Began)
            {
                if(Input.touchCount>1||looking.Count!=0||active.Count!=0){zoomFinger69=int.MinValue;last69=-10;}
                if(cameraList && !RectTransformUtility.RectangleContainsScreenPoint(cameraList,point))
                    CloseCameraList();
                int first=cameraList?firstCameraButton:0;
                for (int i = controls.Count - 1; i >= first; i--)
                {
                    var region = controls[i];
                    if (!region.Target.gameObject.activeInHierarchy ||
                        !RectTransformUtility.RectangleContainsScreenPoint(region.Target, point)) continue;
                    last69=-10;zoomFinger69=int.MinValue;
                    if (region.Owner.HasValue) return;
                    region.Owner = id;
                    region.PressedAt = Time.unscaledTime;
                    active[id] = region;
                    break;
                }
                if (!active.ContainsKey(id))
                {
                    if(cameraList)return;
                    bool blocked=ObscuresCab(point);if(blocked&&PairEnabled39)return;
                    if (!blocked && WorldPointer(id,point,phase,canvas.scaleFactor)) return;
                    if(!blocked&&Input.touchCount<=1&&looking.Count==0&&active.Count==0){
                        zoomFinger69=id;start69=point;began69=Time.unscaledTime;
                    }
                    looking[id] = point;
                }
            }

            bool release = phase == TouchPhase.Ended || phase == TouchPhase.Canceled;
            if (active.TryGetValue(id, out Region hit))
            {
                if(hit.Hold!=null && phase!=TouchPhase.Canceled &&
                    Time.unscaledTime-hit.PressedAt>=.45f &&
                    hit.Target.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(hit.Target,point))
                {
                    hit.Owner=null;
                    active.Remove(id);
                    hit.Hold();
                    return;
                }
                if (release)
                {
                    if (phase==TouchPhase.Ended && hit.Drag!=null && hit.Target.gameObject.activeInHierarchy)
                    {
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(hit.Target,point,null,out Vector2 endPoint);
                        hit.Drag(new Vector2(endPoint.x,-endPoint.y));
                    }
                    hit.Release?.Invoke();hit.Owner = null;
                    active.Remove(id);
                    if (phase == TouchPhase.Ended && hit.Target.gameObject.activeInHierarchy &&
                        RectTransformUtility.RectangleContainsScreenPoint(hit.Target, point)) hit.Tap?.Invoke();
                }
                else if (hit.Drag != null && phase != TouchPhase.Stationary && hit.Target.gameObject.activeInHierarchy)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(hit.Target, point, null, out Vector2 p);
                    hit.Drag(new Vector2(p.x, -p.y));
                }
            }
            else if (phase!=TouchPhase.Began && WorldPointer(id,point,phase,canvas.scaleFactor)) return;
            else if (looking.TryGetValue(id, out Vector2 prior))
            {
                if(id==zoomFinger69){
                    float now=Time.unscaledTime;
                    if(phase==TouchPhase.Canceled||now-began69>.26f||
                       (point-start69).magnitude>Mathf.Max(9,Screen.height*.018f)){
                        zoomFinger69=int.MinValue;last69=-10;
                    }else if(release){
                        zoomFinger69=int.MinValue;
                        if(now-last69<.34f&&(point-prior69).magnitude<Screen.height*.072f){
                            zoom69=!zoom69;last69=-10;
                        }else{last69=now;prior69=point;}
                    }
                }
                if (release) looking.Remove(id);
                else
                {
                    if(!PairEnabled39||looking.Count==1&&pairA39<0)Pan((point-prior)/canvas.scaleFactor);
                    looking[id] = point;
                }
            }
        }

        void OnDestroy()
        {
            foreach (var sprite in new[] { curved, circle, fade })
            {
                if (!sprite) continue;
                Destroy(sprite.texture);
                Destroy(sprite);
            }
        }
    }
}
