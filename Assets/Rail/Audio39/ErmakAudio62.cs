using UnityEngine;
namespace RailSim {
    public sealed partial class RailAudio {
        Bank62 ermakBank;
        bool active62;
        sealed class Bank62 {
            const string A="Section-A_",B="Section-B_",E="Engine_";
            readonly AudioSource[] channels=new AudioSource[11];
            readonly System.Collections.Generic.Dictionary<string,AudioClip> clips=new System.Collections.Generic.Dictionary<string,AudioClip>();
            readonly AudioClip[] joints=new AudioClip[10];
            bool seeded,contactA,contactB,compressor,loaded;
            int edge,step;
            public AudioClip Signal(bool shortSignal)=>clips[shortSignal?"Horn_idle_1":"Horn_horn"];
            public Bank62(Transform parent){
                foreach(var clip in Resources.LoadAll<AudioClip>("Ermak/Audio"))clips[clip.name]=clip;
                for(int i=0;i<10;i++)joints[i]=clips[A+"stuk_"+(i+1)];
                var root=new GameObject("2ЭС5К-165 • ILIOS");root.transform.SetParent(parent,false);
                for(int i=0;i<channels.Length;i++){
                    var a=channels[i]=root.AddComponent<AudioSource>();
                    a.playOnAwake=false;a.loop=i<5;a.volume=0;a.spatialBlend=0;a.dopplerLevel=0;
                }
            }
            public void Stop(){foreach(var a in channels)a.Stop();seeded=false;}
            void Loop(int i,string key,float level,float pan,float pitch,float dt){
                var a=channels[i];
                if(level<=0 && a.volume==0 && !a.isPlaying)return;
                var clip=clips[key];
                if(a.clip!=clip){a.Stop();a.volume=0;a.clip=clip;}
                a.panStereo=pan;a.pitch=pitch;
                a.volume=Mathf.MoveTowards(a.volume,level,dt*1.25f);
                if(a.volume>.001f){if(!a.isPlaying)a.Play();}else if(a.isPlaying)a.Stop();
            }
            void Shot(int i,string key){
                var a=channels[i];a.Stop();a.clip=clips[key];a.Play();
            }
            public AudioClip Joint()=>joints[edge++%10];
            public void Mix(TrainSound39 s,Levels39 l,float dt){
                bool live=s.LiveA||s.LiveB,drive=live&&s.Power>.01f;
                int notch=Mathf.RoundToInt(s.Power*7);
                if(seeded){
                    if(contactA!=s.LiveA){
                        Shot(5,s.LiveA?A+"engine_start":A+"engine_stop");
                        Shot(6,s.LiveA?A+"ventilator_start":A+"ventilator_stop");
                    }
                    if(contactB!=s.LiveB){
                        Shot(7,s.LiveB?B+"engine_start":B+"engine_stop");
                        Shot(8,s.LiveB?B+"ventilator_start":B+"ventilator_stop");
                    }
                    if(live!=(contactA||contactB))Shot(9,live?E+"start":E+"stop");
                    else if(loaded!=drive)Shot(9,drive?E+"up_1_2":E+"down_2_1");
                    else if(drive&&notch!=step)Shot(9,E+"down_3_2");
                    if(!compressor&&l.Compressor>0)Shot(10,A+"compressor_start");
                }
                seeded=true;contactA=s.LiveA;contactB=s.LiveB;compressor=l.Compressor>0;loaded=drive;step=notch;
                float mix=Mathf.Clamp01(s.Power*2),speed=Mathf.Clamp01(s.Kmh/90);
                Loop(0,E+"idle_1",l.Motor*(1-mix),l.EnginePan,.94f+.12f*speed,dt);
                Loop(1,E+"idle_2",l.Motor*mix,l.EnginePan,1+.12f*speed,dt);
                Loop(2,A+"ventilator_loop",live?.16f*l.Horn:0,l.EnginePan,1,dt);
                Loop(3,A+"trans",live?l.Motor*.65f:0,l.EnginePan,1,dt);
                Loop(4,A+"epk_loop",s.Emergency?.42f*l.Horn:0,l.EnginePan,1,dt);
                for(int i=5;i<=10;i++)if(channels[i].isPlaying){
                    channels[i].volume=.39f*l.Horn;channels[i].panStereo=l.EnginePan;
                }
            }
        }
        partial void Joint62(ref AudioClip clip){
            if(active62)clip=ermakBank.Joint();
        }
    }
}
