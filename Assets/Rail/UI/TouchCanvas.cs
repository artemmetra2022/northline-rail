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
            if(last69>=0&&!second69&&Time.unscaledTime-last69>.29f)FlushTap69();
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
            looking.Clear();EndPair39();ResetLens69();frame69=null;
        }

        // Store the target in the moving cab's frame, not at a fixed world position.
        Transform frame69;
        DriverCab passenger69;
        FleetHost35 fleet69;
        Camera eye69;
        Vector3 aim69,from69;
        Quaternion rotation69;
        bool rear69,zoom69,low69,second69,captured69;
        int zoomFinger69=int.MinValue,pendingSlot69=-1,pendingId69;
        Vector2 start69,prior69;
        float began69,last69=-10,blend69;
        void ResetLens69(){
            zoomFinger69=int.MinValue;last69=-10;pendingSlot69=-1;
            second69=zoom69=captured69=false;blend69=0;
        }
        internal void CabLens69(Camera eye,Transform frame,DriverCab passenger,FleetHost35 fleet,bool rear){
            if(!frame||frame!=frame69||rear!=rear69||passenger69!=passenger)ResetLens69();
            frame69=frame;eye69=eye;passenger69=passenger;fleet69=fleet;rear69=rear;
            if(!frame)return;
            blend69=Mathf.MoveTowards(blend69,zoom69?1:0,Time.unscaledDeltaTime*3.8f);
            if(blend69<=0)return;
            float blend=Mathf.SmoothStep(0,1,blend69);
            eye.nearClipPlane=Mathf.Lerp(eye.nearClipPlane,.044f,blend);
            eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,low69?42f:46f,blend);
            var t=eye.transform;
            t.SetPositionAndRotation(Vector3.Lerp(t.position,frame.TransformPoint(from69),blend),
                Quaternion.Slerp(t.rotation,frame.rotation*rotation69,blend));
        }
        int Pick69(Vector2 p,out Vector3 hit,out bool low){
            if(fleet69&&(fleet69.Run==null||fleet69.Run.Ed)){hit=default;low=false;return -1;}
            if(passenger69)return passenger69.FocusPoint69(eye69,p,canvas.scaleFactor,out hit,out low);
            return fleet69.FocusPoint69(p,out hit,out low);
        }
        void ToggleLens69(Vector2 p){
            if(zoom69){zoom69=false;return;}
            var ray=eye69.ScreenPointToRay(p);
            var origin=frame69.InverseTransformPoint(eye69.transform.position);
            var dir=frame69.InverseTransformDirection(ray.direction);
            Vector3 forward=rear69?Vector3.back:Vector3.forward;
            int slot=Pick69(p,out var hit,out low69);
            if(slot>=0)aim69=frame69.InverseTransformPoint(hit);
            else{
                // Unlabelled gauges: intersect the sloping desk or its upright fascia.
                float forwardDot=Vector3.Dot(dir,forward);
                float depth=Mathf.Min(.98f/Mathf.Max(.1f,forwardDot),.54f/Mathf.Max(.1f,-dir.y));
                low69=dir.y<-.52f;
                aim69=origin+dir*Mathf.Min(depth,1.35f);
                if(forwardDot<.45f||dir.y>-.16f){
                    // Side windows and distant views have no panel to move through.
                    from69=origin;rotation69=Quaternion.LookRotation(dir,Vector3.up);
                    zoom69=true;return;
                }
            }
            // Same two viewing angles and lens settings as the ED4M desk.
            from69=aim69+Vector3.up*(low69?.405f:.151f)-forward*(low69?.235f:.353f);
            rotation69=Quaternion.LookRotation(aim69+Vector3.up*.034f-from69,Vector3.up);
            zoom69=true;
        }
        // Only a short press on a physical control needs to wait for the second tap.
        // Confirm that the same control is still under the finger before dispatch.
        void FlushTap69(){
            int slot=pendingSlot69;
            pendingSlot69=-1;last69=-10;
            if(slot<0||!frame69||Pick69(prior69,out _,out _)!=slot)return;
            if(WorldPointer(pendingId69,prior69,TouchPhase.Began,canvas.scaleFactor))
                WorldPointer(pendingId69,prior69,TouchPhase.Ended,canvas.scaleFactor);
        }
        bool Tap69(int id,Vector2 point,TouchPhase phase){
            if(id!=zoomFinger69||phase==TouchPhase.Began)return false;
            float now=Time.unscaledTime;
            if(phase==TouchPhase.Canceled||now-began69>=(captured69?.17f:.29f)||
               (point-start69).magnitude>Mathf.Max(6,Screen.height*.012f)){
                zoomFinger69=int.MinValue;second69=false;last69=-10;pendingSlot69=-1;
                return false;
            }
            if(phase!=TouchPhase.Ended)return true;
            zoomFinger69=int.MinValue;
            looking.Remove(id);
            // Only completed taps reach the sash. A swipe across the glass still pans.
            if(!captured69&&(fleet69?fleet69.VentTap58(start69):
                passenger69&&SideVent72.Tap(passenger69.transform,eye69.ScreenPointToRay(start69),out _))){
                second69=false;pendingSlot69=-1;last69=-10;return true;
            }
            if(captured69)WorldPointer(id,point,TouchPhase.Canceled,canvas.scaleFactor);
            if(second69){
                second69=false;pendingSlot69=-1;last69=-10;
                ToggleLens69(start69);
            }else{
                prior69=start69;last69=now;pendingId69=id;
                pendingSlot69=captured69?Pick69(start69,out _,out _):-1;
            }
            return true;
        }
        void Pointer(int id, Vector2 point, TouchPhase phase)
        {
            if (phase == TouchPhase.Began)
            {
                bool single=Input.touchCount<=1&&looking.Count==0&&active.Count==0&&zoomFinger69==int.MinValue;
                if(!single){zoomFinger69=int.MinValue;second69=false;pendingSlot69=-1;last69=-10;}
                if(cameraList && !RectTransformUtility.RectangleContainsScreenPoint(cameraList,point))
                    CloseCameraList();
                int first=cameraList?firstCameraButton:0;
                for (int i = controls.Count - 1; i >= first; i--)
                {
                    var region = controls[i];
                    if (!region.Target.gameObject.activeInHierarchy ||
                        !RectTransformUtility.RectangleContainsScreenPoint(region.Target, point)) continue;
                    last69=-10;pendingSlot69=-1;zoomFinger69=int.MinValue;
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
                    bool observe=frame69&&!blocked&&single;
                    if(observe){
                        second69=Time.unscaledTime-last69<=.29f&&(point-prior69).magnitude<Screen.height*.069f;
                        if(!second69&&last69>=0)FlushTap69();
                    }
                    bool caught=!blocked&&WorldPointer(id,point,phase,canvas.scaleFactor);
                    // The ED4M has its own panel zones and deferred key handler.
                    if(caught&&fleet69&&fleet69.Run!=null&&fleet69.Run.Ed){
                        second69=false;last69=-10;return;
                    }
                    if(observe&&frame69){
                        zoomFinger69=id;start69=point;began69=Time.unscaledTime;captured69=caught;
                    }
                    if(caught)return;
                    looking[id] = point;
                }
            }

            if(Tap69(id,point,phase))return;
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
                if (release) looking.Remove(id);
                else
                {
                    if(!zoom69&&(!PairEnabled39||looking.Count==1&&pairA39<0))Pan((point-prior)/canvas.scaleFactor);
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
