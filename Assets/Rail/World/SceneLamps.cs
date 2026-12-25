using UnityEngine;
namespace RailSim
{
    internal sealed class SceneLamps
    {
        readonly Vector4[] pools=new Vector4[3];readonly float[] distances=new float[3];
        Vector3 last=new Vector3(99999,0,0);JourneyId previous=(JourneyId)255;bool lastOn;
        internal static int Count(PlatformStop station)=>station==PlatformStop.ForestHalt||station==PlatformStop.Cape?4:station==PlatformStop.None?0:11;
        internal static Vector3 Lamp(PlatformStop station,int index)
        {
            if(station==PlatformStop.ForestHalt)return new Vector3(5.51f,4.644f,index==0?-129:index==1?-62:index==2?-36:10);
            if(station==PlatformStop.Cape)return new Vector3(6.68f,5.62f,index==0?-138:index==1?-87:index==2?-42:15);
            return new Vector3(6.92f,6.82f,-136+15*index);
        }
        internal void Apply(RailRoute rail,Trip trip,float metres,Vector3 eye,WeatherFrame frame)
        {
            var p=rail.At(metres+10.55f);var origin=p.Position+p.Rotation*new Vector3(0,3.8f,0);var dir=(p.Rotation*new Vector3(0,-.041f,1)).normalized;
            Shader.SetGlobalVector("_NLHeadOrigin",new Vector4(origin.x,origin.y,origin.z,0));Shader.SetGlobalVector("_NLHeadDir",new Vector4(dir.x,dir.y,dir.z,0));
            bool on=frame.Darkness>0.001f; // actual switch power is supplied separately; positions are valid also on a bright day
            if(previous==trip.Journey && (eye-last).sqrMagnitude<9 && on==lastOn)return;previous=trip.Journey;last=eye;lastOn=on;
            for(int i=0;i<3;i++){distances[i]=float.MaxValue;pools[i]=new Vector4(0,-9999,0,1);}
            var station=PassengerFlow.Nearest(trip,metres);int mark=CapePlan.MarkOf(station);
            for(int i=0;i<Count(station);i++)
            {
                var off=Lamp(station,i);var p0=rail.At(mark+off.z);var v=p0.Position+p0.Rotation*new Vector3(off.x,off.y,0);
                float d=(v-eye).sqrMagnitude;for(int k=0;k<3;k++)if(d<distances[k])
                {
                    for(int j=2;j>k;j--){distances[j]=distances[j-1];pools[j]=pools[j-1];}
                    distances[k]=d;pools[k]=new Vector4(v.x,v.y,v.z,1f/(15f*15f));break;
                }
            }
            Shader.SetGlobalVector("_NLStationLamp0",pools[0]);Shader.SetGlobalVector("_NLStationLamp1",pools[1]);Shader.SetGlobalVector("_NLStationLamp2",pools[2]);
        }
    }
}
