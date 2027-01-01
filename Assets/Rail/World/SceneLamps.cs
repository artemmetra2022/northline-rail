using UnityEngine;
namespace RailSim
{
    // Origins use the outer face of the actual donor top-lens group.
    // EP20: Body Lamp/RubyLight. VL85: WhiteLampA/B in independent articulated section space.
    // Not the camera, reverser lever, or guessed length of the consist.
    internal readonly struct HeadlightFrame39
    {
        internal readonly Vector3 Origin,Direction;
        // The beam remains a unit vector. Its spare w coordinate carries the
        // length of the *one body* behind this particular lens, never a consist.
        internal readonly float Footprint78;
        internal HeadlightFrame39(Vector3 origin,Vector3 direction,float footprint=0){
            Origin=origin;Direction=direction;Footprint78=footprint;
        }
        internal static HeadlightFrame39 FromBody(Vector3 centre,Quaternion rotation,bool rear,bool vl85){
            float sign=rear?-1f:1f;
            Vector3 lens=vl85?new Vector3(sign*.011734f,4.19147f,sign*10.03879f):new Vector3(0,4.41350f,sign*10.23394f);
            return new HeadlightFrame39(centre+rotation*lens,(rotation*new Vector3(0,-.041f,sign)).normalized,
                                        2*Mathf.Abs(lens.z));
        }
        internal static HeadlightFrame39 FromBody(Transform body,bool rear,bool vl85)
            =>FromBody(body.position,body.rotation,rear,vl85);
        // Fallback when no live body is available (off-engine tests); use the real two-bogie chord.
        internal static HeadlightFrame39 Ep20Chord(RailRoute rail,float centre,bool rear){
            var a=rail.At(centre-6.765f);var b=rail.At(centre+6.765f);
            return FromBody((a.Position+b.Position)*.5f,Quaternion.LookRotation(b.Position-a.Position,a.Rotation*Vector3.up+b.Rotation*Vector3.up),rear,false);
        }
    }
    internal sealed class SceneLamps
    {
        readonly Vector4[] pools=new Vector4[3];readonly float[] distances=new float[3];
        Vector3 last=new Vector3(99999,0,0);PlatformStop previous=(PlatformStop)255;bool lastOn;
        internal static int Count(PlatformStop station)=>station==PlatformStop.ForestHalt||station==PlatformStop.Cape?4:station==PlatformStop.None?0:11;
        internal static Vector3 Lamp(PlatformStop station,int index)
        {
            if(station==PlatformStop.ForestHalt)return new Vector3(5.51f,4.644f,index==0?-129:index==1?-62:index==2?-36:10);
            if(station==PlatformStop.Cape)return new Vector3(6.68f,5.62f,index==0?-138:index==1?-87:index==2?-42:15);
            return new Vector3(6.92f,6.82f,-136+15*index);
        }
        // Match the warm fixture rows in the two imported models. Reuse the
        // existing three nearest shader lights instead of adding real-time lights.
        static readonly float[] oak70={-92,-69,-43,-8,-2,2,8,36,60,91};
        static readonly float[] fir70={-148,-130,-113,-96,-79,-62,-45,-29,-13,-7,-3,1,4,7,10,20,30,48,65,82,99,116,133,150};
        internal void Apply(RailRoute rail,PlatformStop station,Vector3 eye,WeatherFrame frame,HeadlightFrame39 beam)
        {
            var origin=beam.Origin;var dir=beam.Direction;
            Shader.SetGlobalVector("_NLHeadOrigin",new Vector4(origin.x,origin.y,origin.z,0));
            Shader.SetGlobalVector("_NLHeadDir",new Vector4(dir.x,dir.y,dir.z,beam.Footprint78));
            bool on=frame.Darkness>0.001f; // actual switch power is supplied separately; positions are valid also on a bright day
            if(previous==station && (eye-last).sqrMagnitude<9 && on==lastOn)return;previous=station;last=eye;lastOn=on;
            for(int i=0;i<3;i++){distances[i]=float.MaxValue;pools[i]=new Vector4(0,-9999,0,1);}
            int mark=CapePlan.MarkOf(station);
            float[] row=null;
            if(rail.Branch45&&rail.WireEnd45>Junction45.Olkhovo){
                if((eye-rail.At(Junction45.OakCentre).Position).sqrMagnitude<180*180){
                    row=oak70;mark=Junction45.OakCentre;
                }else if((eye-rail.At(Junction45.FirCentre).Position).sqrMagnitude<230*230){
                    row=fir70;mark=Junction45.FirCentre;
                }
            }
            for(int i=0;i<(row==null?Count(station):row.Length);i++)
            {
                Vector3 off;
                if(row==null)off=Lamp(station,i);
                else{
                    bool canopy=Mathf.Abs(row[i])<=10;
                    off=new Vector3(row==oak70?7.3f:5.5f,canopy?4.45f:6.1f,row[i]);
                }
                var p0=rail.At(mark+deckShift+off.z);var v=p0.Position+p0.Rotation*new Vector3(off.x,off.y,0);
                float d=(v-eye).sqrMagnitude;for(int k=0;k<3;k++)if(d<distances[k])
                {
                    for(int j=2;j>k;j--){distances[j]=distances[j-1];pools[j]=pools[j-1];}
                    distances[k]=d;pools[k]=new Vector4(v.x,v.y,v.z,1f/(15f*15f));break;
                }
            }
            Shader.SetGlobalVector("_NLStationLamp0",pools[0]);Shader.SetGlobalVector("_NLStationLamp1",pools[1]);Shader.SetGlobalVector("_NLStationLamp2",pools[2]);
        }

        // Custom maps reuse the standard town platform at different metre
        // marks. Invalidate the rain shelter and light caches together.
        RailRoute deckRoute;
        int deckShift;
        internal bool AlignDeck(RailRoute route,int shift)
        {
            if (route==deckRoute && shift==deckShift) return false;
            deckRoute=route; deckShift=shift;
            previous=(PlatformStop)255;
            return true;
        }
    }
}
