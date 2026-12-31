using UnityEngine;
namespace RailSim
{
    public sealed partial class DriverCab
    {
        internal int DeskCount=>NewCab39?12:2+deskKeys.Count;
        // CabControls.BuildDeskKey: a .052m high, .015m thick Plate with
        // .008m corners and .002m bevel. The main front face is at -.0075m.
        const float KeyFaceZ=-.0075f;
        const float KeyHalfHeight=.026f;
        const float KeyCorner=.008f;
        const float KeyBevel=.002f;

        internal bool ProjectDeskTarget(int slot,Camera eye,float scale,out CabControl kind,out DeskPatch30 patch)
        {
            if(NewCab39&&ep39!=null)return ep39.Project(slot,eye,scale,out kind,out patch);
            kind=CabControl.None;patch=default;
            if(slot<0||slot>=DeskCount||eye==null||!(scale>0))return false;
            Transform frame;Vector3 local;float w,h;
            if(slot==0){kind=CabControl.Power;frame=throttle;local=DeskMechanics30.PowerGripLocal;w=.145f;h=.094f;}
            else if(slot==1){kind=CabControl.Brake;frame=brakeHandle;local=DeskMechanics30.BrakeGripLocal;w=.153f;h=.086f;}
            else {var key=deskKeys[slot-2];kind=key.Kind;frame=key.Cap;local=new Vector3(0,0,KeyFaceZ);w=key.Width;h=2*KeyHalfHeight;}
            if(frame==null || !frame.gameObject.activeInHierarchy)return false;
            var world=frame.TransformPoint(local);
            if(slot>=2 && !(frame.InverseTransformPoint(eye.transform.position).z<KeyFaceZ))return false;
            Vector3 p=eye.WorldToScreenPoint(world);var safe=Screen.safeArea;
            if(p.z<=eye.nearClipPlane||p.x<safe.xMin||p.y<safe.yMin||p.x>safe.xMax||p.y>safe.yMax)return false;
            Vector3 a=eye.WorldToScreenPoint(frame.TransformPoint(local-Vector3.right*(w*.5f)));
            Vector3 b=eye.WorldToScreenPoint(frame.TransformPoint(local+Vector3.right*(w*.5f)));
            Vector3 c=eye.WorldToScreenPoint(frame.TransformPoint(local-Vector3.up*(h*.5f)));
            Vector3 d=eye.WorldToScreenPoint(frame.TransformPoint(local+Vector3.up*(h*.5f)));
            if(a.z<=eye.nearClipPlane||b.z<=eye.nearClipPlane||c.z<=eye.nearClipPlane||d.z<=eye.nearClipPlane)return false;
            return DeskPatch30.Create(p.x,p.y,(b.x-a.x)*.5f,(b.y-a.y)*.5f,(d.x-c.x)*.5f,(d.y-c.y)*.5f,scale,out patch);
        }

        static bool InsideDeskSafeArea(Vector2 point)
        {
            var safe=Screen.safeArea;
            return point.x>=safe.xMin&&point.x<=safe.xMax&&point.y>=safe.yMin&&point.y<=safe.yMax;
        }
        // The chamfered front plane is a convex, rounded rectangle polygon;
        // CabGeometry.Plate subdivides each quarter circle with 3 equal edges.
        // Test the three exact chord half-spaces after reflecting into quadrant I.
        static bool OnKeyFace(Vector3 p,float width)
        {
            const float epsilon=.000001f;
            const float r=KeyCorner-KeyBevel;
            float x=Mathf.Abs(p.x),y=Mathf.Abs(p.y);
            if(x>width*.5f-KeyBevel+epsilon||y>KeyHalfHeight-KeyBevel+epsilon)return false;
            x-=width*.5f-KeyCorner;y-=KeyHalfHeight-KeyCorner;
            const float c=.965925826f,s=.258819045f,k=.707106781f;
            float edge=r*c+epsilon;
            return x*c+y*s<=edge&&(x+y)*k<=edge&&x*s+y*c<=edge;
        }

        // Local cap plane intersection: do not normalize the transformed
        // direction, so the resulting parameter remains world ray distance.
        // A ray starts at the camera near plane; reject reverse, parallel,
        // zero-distance and back-face hits. No Physics/meshes/managed allocations.
        bool KeyPlaneHit(int slot,Camera eye,Ray ray,out Vector3 local,out float distance)
        {
            local=default;distance=0;
            if(slot<2||slot>=DeskCount)return false;
            var cap=deskKeys[slot-2].Cap;
            if(cap==null||!cap.gameObject.activeInHierarchy)return false;
            var start=cap.InverseTransformPoint(ray.origin);
            var direction=cap.InverseTransformPoint(ray.origin+ray.direction)-start;
            if(!(direction.z>0.000001f))return false;
            float t=(KeyFaceZ-start.z)/direction.z;
            if(!(t>0)||float.IsInfinity(t))return false;
            var hit=ray.origin+t*ray.direction;
            if(!(eye.WorldToScreenPoint(hit).z>eye.nearClipPlane))return false;
            local=start+t*direction;distance=t;
            return true;
        }

        // Exact hit independent of the accessibility patch (e.g. a partly
        // clipped cap whose centre is outside the safe area). The returned
        // world point is on the physical main cap face, not the label/overlay.
        internal bool RayDeskKey(int slot,Camera eye,Vector2 point,out Vector3 hit,out float distance)
        {
            if(NewCab39&&ep39!=null)return ep39.PhysicalHit(slot,eye,point,out hit,out distance);
            hit=default;distance=0;
            if(eye==null||!InsideDeskSafeArea(point))return false;
            Ray ray=eye.ScreenPointToRay(new Vector3(point.x,point.y,0));
            if(!KeyPlaneHit(slot,eye,ray,out var local,out float d)||!OnKeyFace(local,deskKeys[slot-2].Width))return false;
            hit=ray.origin+d*ray.direction;distance=d;return true;
        }

        internal int FocusPoint69(Camera eye,Vector2 point,float scale,out Vector3 aim,out bool low){
            aim=default;low=false;
            var picked=Pick(eye,point,scale);
            if(picked==CabControl.None){
                if(NewCab39&&ep39!=null&&ep39.Display69(eye,point,out aim))return DeskCount;
                return -1;
            }
            for(int i=0;i<DeskCount;i++){
                if(!ProjectDeskTarget(i,eye,scale,out var kind,out _)||kind!=picked)continue;
                low=NewCab39||i<2;
                if(NewCab39&&ep39!=null)aim=ep39.Grip69(i);
                else if(i==0)aim=throttle.TransformPoint(DeskMechanics30.PowerGripLocal);
                else if(i==1)aim=brakeHandle.TransformPoint(DeskMechanics30.BrakeGripLocal);
                else aim=deskKeys[i-2].Cap.TransformPoint(new Vector3(0,0,KeyFaceZ));
                return i;
            }
            return -1;
        }

        CabControl Pick(Camera eye,Vector2 point,float scale)
        {
            if(eye==null||!(scale>0)||!InsideDeskSafeArea(point))return CabControl.None;
            if(NewCab39&&ep39!=null)return ep39.Pick(eye,point,scale);
            Ray ray=eye.ScreenPointToRay(new Vector3(point.x,point.y,0));
            CabControl best=CabControl.None,physical=CabControl.None;
            float least=1.00021f,closest=float.MaxValue;
            for(int i=0;i<DeskCount;i++)
            {
                if(i>=2)
                {
                    if(!KeyPlaneHit(i,eye,ray,out var local,out float distance))continue;
                    if(distance<closest&&OnKeyFace(local,deskKeys[i-2].Width))
                    {closest=distance;physical=deskKeys[i-2].Kind;}
                }
                if(ProjectDeskTarget(i,eye,scale,out var kind,out var patch))
                {
                    float cost=patch.Cost(point.x,point.y);
                    if(cost<least){least=cost;best=kind;}
                }
            }
            // Preserve a lever winning the existing nearest projected
            // selection. Otherwise prioritize a real cap over a neighbouring
            // expanded patch; ties in projected space keep original order.
            if(best==CabControl.Power||best==CabControl.Brake)return best;
            return physical!=CabControl.None?physical:best;
        }
    }
}
