using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    internal sealed class StationWalker37:IDisposable
    {
        readonly Transform point;readonly MeshFilter mf;readonly MeshRenderer mr;readonly PassengerAssets skin;readonly SosnovayaPack37 station;readonly TrackPose root;
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();int last=-1,previousLod=-1;readonly float offset;
        static readonly int Fade=Shader.PropertyToID("_Fade"),Blend=Shader.PropertyToID("_Blend"),Gait=Shader.PropertyToID("_Gait");
        internal StationWalker37(Transform parent,PassengerAssets actor,SosnovayaPack37 pack,TrackPose basis,float start){
            skin=actor;station=pack;root=basis;offset=start;
            var go=new GameObject("Пассажир перехода · Сосновая",typeof(MeshFilter),typeof(MeshRenderer));point=go.transform;point.SetParent(parent,false);mf=go.GetComponent<MeshFilter>();mr=go.GetComponent<MeshRenderer>();mr.sharedMaterial=skin.Skin;mr.shadowCastingMode=ShadowCastingMode.Off;
        }
        internal void Present(float elapsed,Vector3 eye,bool high){
            float len=station.TrailMetres[station.TrailMetres.Length-1],s=Mathf.Repeat(elapsed*1.03f+offset,2*len+8);bool back=s>len+4;
            float at=back?Mathf.Clamp(2*len+4-s,0,len):Mathf.Clamp(s,0,len);
            var p=station.TrailPoint(at,out var dir);if(back)dir=-dir;
            dir.y=0;var forward=(root.Rotation*dir).normalized;var pos=root.Position+root.Rotation*p;
            // Keep two walkers on opposite sides of the 2.4m wide span, without walking off a tread.
            pos+=Vector3.Cross(Vector3.up,forward)*.19f;float d=(pos-eye).magnitude;
            bool on=d<(high?170:105);if(point.gameObject.activeSelf!=on)point.gameObject.SetActive(on);if(!on)return;
            point.SetPositionAndRotation(pos,Quaternion.LookRotation(forward,Vector3.up));int lod=d>(high?38:25)?1:0;bool moving=at>.002f&&at<len-.002f;
            int n=moving?skin.Walk[lod]:skin.Idle[lod];float time=Mathf.Repeat(elapsed*(moving?1.12f:.21f)+offset*.041f,1f)*n;int frame=Mathf.Clamp((int)time,0,n-1);
            skin.Pose39(block,time-frame,moving,moving?.96f:1,lod);block.SetFloat(Fade,1);block.SetFloat(Gait,moving?.96f:1);block.SetFloat(Blend,time-frame);mr.SetPropertyBlock(block);if(moving)frame+=skin.Idle[lod];
            if(frame!=last||lod!=previousLod){mf.sharedMesh=skin.Clips[lod][frame];last=frame;previousLod=lod;}
        }
        public void Dispose(){if(point)UnityEngine.Object.Destroy(point.gameObject);}
    }
    public sealed partial class RailWorld{
        StationWalker37[] pedestrians37;
        internal void StationCrowd37(PassengerAssets[] skins){
            if(pack37==null||pedestrians37!=null||skins==null||skins.Length<2)return;
            pedestrians37=new[]{new StationWalker37(stationParent37,skins[0],pack37,route.At(0),0),new StationWalker37(stationParent37,skins[1],pack37,route.At(0),34)};
        }
        internal void StationTime37(float elapsed,Vector3 eye,bool high){yardHead37?.TickYard39(elapsed);if(pedestrians37!=null)foreach(var a in pedestrians37)a.Present(elapsed,eye,high);}
    }
}
