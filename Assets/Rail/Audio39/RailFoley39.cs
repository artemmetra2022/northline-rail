using UnityEngine;
namespace RailSim {
    internal static class RailSoundLevel39 {
        static int value;
        internal static int Percent {get{if(value==0)value=25*Mathf.Clamp(PlayerPrefs.GetInt("Northline.Audio39.Level",4),1,4);return value;}}
        internal static string Label=>Percent+"%";
        internal static void Next(){value=25*(Percent/25%4+1);PlayerPrefs.SetInt("Northline.Audio39.Level",value/25);PlayerPrefs.Save();}
    }
    public sealed partial class RailAudio {
        static readonly string[] ids39={"horn_ep","horn_vl","whistle","drive_ep","drive_vl","roll","pipe_vent","pipe_charge","compressor","wind","rain","joint","joint_b","door_open","door_close","collector_up","collector_down","emergency"};
        // Seven potential loop voices, a horn and four independent transient lanes. Never stack PlayOneShot.
        const int M39=0,R39=1,V39=2,Q39=3,C39=4,W39=5,A39=6,H39=7,J39=8,D39=9,P39=10,E39=11;
        AudioClip[] clips39;AudioSource[] src39;AudioLowPassFilter motorFilter39,hornFilter39;
        readonly RailMixCore39 mix39=new RailMixCore39();
        bool ready39,playing39,freight39,hold39,cancel39;
        float tapUntil39,clock39,lastTap39=-3,attack39;
        int hornId39;
        partial void Init39(ref bool taken){
            if(ready39){taken=true;return;}clips39=new AudioClip[ids39.Length];
            for(int i=0;i<clips39.Length;i++){
                clips39[i]=Resources.Load<AudioClip>("RailFoley39/"+ids39[i]);
                if(!clips39[i]){Debug.LogWarning("Rail Foley: absent resource "+ids39[i]+"; using legacy rail audio");return;}
            }
            src39=new AudioSource[12];for(int i=0;i<src39.Length;i++){
                var child=new GameObject("Rail sound "+i);child.transform.SetParent(transform,false);
                var a=child.AddComponent<AudioSource>();src39[i]=a;
                a.playOnAwake=false;a.loop=i<=H39;a.priority=i==H39?32:i>=D39?54:i==R39?104:96;
                a.spatialBlend=0; a.dopplerLevel=0; a.volume=0;
                if(i==M39||i==H39){var lp=child.AddComponent<AudioLowPassFilter>();lp.lowpassResonanceQ=1;
                    if(i==M39)motorFilter39=lp;else hornFilter39=lp;}
            }
            ready39=true;taken=true;
        }
        partial void Reset39(ref bool taken){
            if(!ready39)return;taken=true;Stop39();
        }
        partial void Joint62(ref AudioClip clip);
        partial void Stop60();
        partial void Signal60(bool whistle,ref AudioClip clip,ref float duration);
        partial void Mix60(TrainSound39 s,Levels39 l,float dt,ref bool replaced);
        void Stop39(){
            Stop60();
            for(int i=0;i<src39.Length;i++){var a=src39[i];a.Stop();a.volume=0;}
            hold39=playing39=cancel39=false;tapUntil39=clock39=attack39=0;lastTap39=-3;mix39.Reset();
        }
        // kind 0=HUD/key tap, 1=desk hold begin, 2=end gently, 3=cancel immediately.
        partial void Horn39(int kind,ref bool taken){
            if(!ready39)return;taken=true;if(!playing39)return;
            if(kind==2||kind==3){if(!hold39)return;hold39=false;tapUntil39=0;
                if(kind==3){src39[H39].Stop();src39[H39].volume=0;attack39=0;cancel39=true;}return;}
            if(hold39)return;
            if(kind==1){hold39=true;lastTap39=-3;StartHorn39(false);return;}
            bool shortWhistle=clock39-lastTap39<.34f;lastTap39=clock39;
            StartHorn39(shortWhistle);
        }
        internal void Whistle39(){if(ready39&&playing39&&!hold39)StartHorn39(true);}
        void StartHorn39(bool whistle){
            cancel39=false;int id=(int)(whistle?Foley39.Whistle:freight39?Foley39.HornVL:Foley39.HornEP);
            // Change the selected reed before playing. Press-and-hold never seeks or restarts a loop.
            var a=src39[H39];if(a.isPlaying&&id!=hornId39)a.Stop();
            var clip=clips39[id];float duration=whistle?.36f:.55f;
            Signal60(whistle,ref clip,ref duration);
            a.loop=hold39||clip==clips39[id];
            if(!a.isPlaying){a.clip=clip;a.volume=0;attack39=0;a.Play();}
            hornId39=id;tapUntil39=clock39+duration;
        }
        void Layer39(int lane,Foley39 sample,float gain,float pitch,float pan,float dt){
            var a=src39[lane];
            if(gain<=0 && a.volume==0 && !a.isPlaying)return;
            var c=clips39[(int)sample];
            if(a.clip!=c){a.Stop();a.clip=c;a.volume=0;}a.pitch=pitch;a.panStereo=pan;
            float target=Mathf.Clamp01(gain);
            float k=1-Mathf.Exp(-dt*(target>a.volume?14:11));a.volume+=k*(target-a.volume);
            if(a.volume>.001f){if(!a.isPlaying)a.Play();}else if(target<=.001f&&a.isPlaying){a.Stop();a.volume=0;}
        }
        void Hit39(int lane,Foley39 s,float gain,float pan,float pitch=1){
            var a=src39[lane];if(gain<.004f)return;a.Stop();var clip=clips39[(int)s];if(lane==J39)Joint62(ref clip);a.clip=clip;a.panStereo=pan;a.volume=Mathf.Clamp01(gain);a.pitch=pitch;a.Play();
        }
        internal bool Play39(TrainSound39 s,Heard39 h,bool live){
            if(!ready39)return false;
            if(!live){if(playing39)Stop39();return true;}
            float dt=Mathf.Clamp(Time.unscaledDeltaTime,0,.15f);
            playing39=true;clock39+=dt;freight39=s.Freight;
            var l=mix39.Tick(s,h,true,dt,RailSoundLevel39.Percent*.01f);
            if(Input.GetKeyDown(KeyCode.N))Whistle39();
            bool replaced=false;Mix60(s,l,dt,ref replaced);
            if(!replaced){
                Layer39(M39,s.Freight?Foley39.DriveVL:Foley39.DriveEP,l.Motor,l.MotorPitch,l.EnginePan,dt);
                Layer39(R39,Foley39.Roll,l.Roll,l.RollPitch,l.BodyPan,dt);
            }
            Layer39(V39,Foley39.Vent,l.Vent,1,l.EnginePan,dt);Layer39(Q39,Foley39.Charge,l.Charge,1,l.EnginePan,dt);
            Layer39(C39,Foley39.Compressor,l.Compressor,s.Freight?.91f:1.04f,l.EnginePan,dt);
            Layer39(W39,Foley39.Wind,l.Wind,1,0,dt);
            Layer39(A39,Foley39.Rain,l.Rain,1,0,dt);
            motorFilter39.cutoffFrequency=l.MotorHz;hornFilter39.cutoffFrequency=l.HornHz;
            var v=src39[H39];
            if(v.isPlaying){
                float target=!cancel39&&(hold39||clock39<tapUntil39)?1:0;
                attack39=Mathf.MoveTowards(attack39,target,dt*(target>0?13:10.5f));
                v.volume=l.Horn*attack39*(hornId39==(int)Foley39.Whistle?.74f:1);v.panStereo=l.EnginePan;
                if(target==0&&attack39==0)v.Stop();
            }
            var e=l.Hits;
            if((e&Trans39.JointA)!=0)Hit39(J39,Foley39.JointA,l.Joint,l.BodyPan);
            else if((e&Trans39.JointB)!=0)Hit39(J39,Foley39.JointB,l.Joint*.87f,l.BodyPan);
            if((e&Trans39.Open)!=0)Hit39(D39,Foley39.DoorOpen,l.Door,l.DoorPan,1);
            else if((e&Trans39.Close)!=0)Hit39(D39,Foley39.DoorClose,l.Door,l.DoorPan,1);
            if((e&Trans39.Up)!=0)Hit39(P39,Foley39.CollectorUp,l.Collector,l.EnginePan);
            else if((e&Trans39.Down)!=0)Hit39(P39,Foley39.CollectorDown,l.Collector,l.EnginePan);
            if((e&Trans39.Dump)!=0)Hit39(E39,Foley39.Emergency,l.Dump,l.EnginePan);
            // Even active one-shots follow camera moves and mix-level changes through their tail.
            if(src39[J39].isPlaying){src39[J39].volume=l.Joint*.91f;src39[J39].panStereo=l.BodyPan;}
            if(src39[D39].isPlaying){src39[D39].volume=l.Door;src39[D39].panStereo=l.DoorPan;}
            if(src39[P39].isPlaying){src39[P39].volume=l.Collector;src39[P39].panStereo=l.EnginePan;}
            if(src39[E39].isPlaying){src39[E39].volume=l.Dump;src39[E39].panStereo=l.EnginePan;}
            return true;
        }
    }
}
