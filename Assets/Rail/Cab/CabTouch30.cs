using UnityEngine;
namespace RailSim
{
    public sealed partial class DriverCab
    {
        internal int DeskCount=>2+deskKeys.Count;
        internal bool ProjectDeskTarget(int slot,Camera eye,float scale,out CabControl kind,out DeskPatch30 patch)
        {
            kind=CabControl.None;patch=default;
            if(slot<0||slot>=DeskCount||eye==null||scale<=0)return false;
            Transform frame;Vector3 local;float w,h;
            if(slot==0){kind=CabControl.Power;frame=throttle;local=DeskMechanics30.PowerGripLocal;w=.145f;h=.094f;}
            else if(slot==1){kind=CabControl.Brake;frame=brakeHandle;local=DeskMechanics30.BrakeGripLocal;w=.153f;h=.086f;}
            else {var key=deskKeys[slot-2];kind=key.Kind;frame=key.Cap;local=Vector3.back*.008f;w=key.Width;h=.055f;}
            if(frame==null || !frame.gameObject.activeInHierarchy)return false;
            var world=frame.TransformPoint(local);
            if(slot>=2 && Vector3.Dot(frame.rotation*Vector3.back,eye.transform.position-world)<=0)return false;
            Vector3 p=eye.WorldToScreenPoint(world);var safe=Screen.safeArea;
            if(p.z<=eye.nearClipPlane||p.x<safe.xMin||p.y<safe.yMin||p.x>safe.xMax||p.y>safe.yMax)return false;
            Vector3 a=eye.WorldToScreenPoint(frame.TransformPoint(local-Vector3.right*(w*.5f)));
            Vector3 b=eye.WorldToScreenPoint(frame.TransformPoint(local+Vector3.right*(w*.5f)));
            Vector3 c=eye.WorldToScreenPoint(frame.TransformPoint(local-Vector3.up*(h*.5f)));
            Vector3 d=eye.WorldToScreenPoint(frame.TransformPoint(local+Vector3.up*(h*.5f)));
            if(a.z<=eye.nearClipPlane||b.z<=eye.nearClipPlane||c.z<=eye.nearClipPlane||d.z<=eye.nearClipPlane)return false;
            return DeskPatch30.Create(p.x,p.y,(b.x-a.x)*.5f,(b.y-a.y)*.5f,(d.x-c.x)*.5f,(d.y-c.y)*.5f,scale,out patch);
        }
        CabControl Pick(Camera eye,Vector2 point,float scale)
        {
            var safe=Screen.safeArea;
            if(point.x<safe.xMin||point.y<safe.yMin||point.x>safe.xMax||point.y>safe.yMax)return CabControl.None;
            CabControl best=CabControl.None;float least=1.00021f;
            for(int i=0;i<DeskCount;i++)if(ProjectDeskTarget(i,eye,scale,out var kind,out var patch))
            {
                float cost=patch.Cost(point.x,point.y);if(cost<least){least=cost;best=kind;}
            }
            return best;
        }
    }
}
