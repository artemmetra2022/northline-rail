using UnityEngine;
namespace RailSim {
    internal sealed partial class Vl10Rig58 {
        internal bool Window76(bool rear){
            int i=rear?1:0;
            if(run.Chs)return openCh[i*2]||openCh[i*2+1];
            return sections[i].open[0]||sections[i].open[1];
        }
    }
    // Synthetic air, axle/gear transients and traction noise; no external
    // recordings. Four mono voices per run. Each waveform built only once.
    internal sealed class CabFeel76 {
        internal static AudioClip Link77=>clips[4];
        internal static AudioClip ReadyLink78(){
            if(!clips[4])clips[4]=Build(4);
            return clips[4];
        }
        const int Rate=22050;
        static readonly AudioClip[] clips=new AudioClip[6];
        readonly AudioSource motor,wind,other,events;
        int calls,knocks;
        float position,opening,impact,nextKnock;
        Transform last;
        SideVent72[] vents;
        static AudioClip Build(int k){
            int n=k<3?Rate:k==5?4851:7056;
            var y=new float[n];
            uint seed=(uint)(31021+k);
            float low=0,bass=0;
            for(int i=0;i<n;i++){
                seed=unchecked(1664525u*seed+1013904223u);
                float t=i/(float)Rate,noise=(seed>>8)/8388608f-1;
                low+=.18f*(noise-low);bass+=.043f*(noise-bass);
                float x=Mathf.PI*2*t,v;
                if(k==0)v=.33f*Mathf.Sin(81*x)+.21f*Mathf.Sin(162*x)+.15f*Mathf.Sin(326*x+.19f*Mathf.Sin(14*x))+.23f*low;
                else if(k==1)v=1.6f*bass+.48f*low+.034f*noise;
                else if(k==2)v=(1.7f*bass+.45f*low)*(.76f+.24f*Mathf.Sin(15*x))+.11f*Mathf.Sin(54*x);
                else if(k==3)v=(.56f*noise+.35f*Mathf.Sin(730*x))*Mathf.Exp(-100*t)+.51f*Mathf.Sin(123*x)*Mathf.Exp(-24*t);
                else if(k==4)v=.62f*Mathf.Sin(70*x)*Mathf.Exp(-16*t)+.68f*low*Mathf.Exp(-35*t);
                else v=.63f*(low-bass)*Mathf.Exp(-15*t)+.094f*Mathf.Sin(1040*x)*Mathf.Exp(-26*t);
                float fade=k<3?Mathf.Min(1,Mathf.Min(i,n-i)/88f):Mathf.Min(1,(n-i)/80f);
                y[i]=Mathf.Clamp(v,-.95f,.95f)*fade;
            }
            var c=AudioClip.Create("Северная линия • механика "+k,n,1,Rate,false);
            c.SetData(y,0);return c;
        }
        static AudioSource Voice(Transform parent,int clip){
            var a=parent.gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false;a.spatialBlend=0;a.volume=clip<0?1:0;
            if(clip>=0){a.loop=true;a.clip=clips[clip];}
            return a;
        }
        internal CabFeel76(Transform parent,FleetDrive35 r){
            for(int i=0;i<clips.Length;i++)if(!clips[i])clips[i]=Build(i);
            motor=Voice(parent,0);wind=Voice(parent,1);other=Voice(parent,2);events=Voice(parent,-1);
            position=r.Position;
        }
        static void Set(AudioSource a,float target,float pitch,float dt){
            a.pitch=pitch;
            a.volume=Mathf.MoveTowards(a.volume,target,dt*1.45f);
            if(a.volume>.001f){if(!a.isPlaying)a.Play();}
            else if(a.isPlaying)a.Stop();
        }
        internal void Silence(){
            if(motor)motor.Stop();
            if(wind)wind.Stop();
            if(other)other.Stop();
            if(events)events.Stop();
        }
        internal void Mix(FleetDrive35 r,Transform frame,Vl10Rig58 twin,bool back,float s,bool sound,
                          Camera eye,bool focus,float motion){
            float dt=Mathf.Min(.08f,Time.deltaTime);
            float offset=r.Formation.LeadLength*.5f-2.3f;
            if(back)offset=-offset+2.56f;
            bool hit=Feedback76.Strike(position,s,r.Diverging,r.ExtensionStops,offset);
            bool knock=r.Line76.Knocks!=knocks;
            bool call=r.Calls76!=calls;
            position=s;calls=r.Calls76;knocks=r.Line76.Knocks;
            if(!frame){if(last)Silence();last=null;return;}
            if(frame!=last){
                last=frame;
                vents=frame.GetComponentsInChildren<SideVent72>(true);
            }
            bool open=twin!=null&&!r.Ermak&&twin.Window76(back);
            foreach(var v in vents)if(v&&v.gameObject.activeInHierarchy&&v.OpenMask!=0)open=true;
            opening=Mathf.MoveTowards(opening,open?1:0,dt*2);
            float load=(r.Ed?r.EdDemand:r.EffectiveTraction)*r.Grip78.PullRatio;
            float speed=Mathf.Clamp01(r.Kmh/96);
            float pass=Feedback76.Passing(r,s);
            impact=Mathf.Max(impact-dt*4.7f,r.Line76.Impact);
            if(hit)impact=Mathf.Max(impact,.36f+.43f*speed);
            if(sound){
                float spin=Mathf.Min(1,r.Grip78.Spin*.5f);
                float nozzle=r.EdSand>0?.065f:r.Grip78.AutoSand?.035f:0;
                Set(motor,(r.Diesel?.065f:.115f)*load,.68f+speed*1.72f+.18f*load+.28f*spin,dt);
                Set(wind,Feedback76.Wind(r.Kmh,opening)+nozzle,.72f+.46f*speed,dt);
                Set(other,Feedback76.Bypass(pass,opening),.85f+.40f*speed+.09f*pass,dt);
                if(hit)events.PlayOneShot(clips[3],.17f+.21f*speed+.08f*opening);
                // A single slack wave may compress fourteen joints in under
                // half a second: do not spawn fourteen coincident voices.
                if(knock&&r.Elapsed>=nextKnock){
                    events.PlayOneShot(clips[4],.068f+.21f*impact);
                    nextKnock=r.Elapsed+.32f;
                }
                if(call)events.PlayOneShot(clips[5],.47f);
            }else Silence();
            if(motion<=0)return;
            float gain=(focus?.14f:1)*motion*RideMotion48.CabGain78;
            float phase=r.Elapsed*62;
            float kick=gain*impact*Mathf.Sin(.65f*phase);
            var t=eye.transform;
            t.position+=t.rotation*new Vector3(0,gain*.0011f*load*Mathf.Sin(phase),.012f*kick);
            t.rotation*=Quaternion.Euler(.084f*kick,.017f*gain*pass*Mathf.Sin(phase),.026f*kick);
        }
    }
}
