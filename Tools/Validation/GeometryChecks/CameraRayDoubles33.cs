// Offline geometry adapter ONLY. Unity runtime uses its native Ray and Camera.ScreenPointToRay.
using System;
namespace UnityEngine
{
    public struct Ray
    {
        public Vector3 origin,direction;
        public Ray(Vector3 o,Vector3 d){origin=o;direction=d.normalized;}
    }
    public static class CameraRayDoubles33
    {
        public static Ray ScreenPointToRay(this Camera camera,Vector3 screen)
        {
            float focal=camera.pixelHeight*.5f/(float)Math.Tan(camera.fieldOfView*Math.PI/360f);
            var view=new Vector3((screen.x-Screen.width*.5f)/focal,(screen.y-Screen.height*.5f)/focal,1f);
            return new Ray(camera.transform.TransformPoint(view*camera.nearClipPlane),camera.transform.rotation*view);
        }
    }
}
