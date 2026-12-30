using UnityEngine;
namespace RailSim {
    public sealed partial class RailAudio {
        // Ilyon: engine and bogie sets. NMarky: low horn and high whistle.
        // All 32 source names map to these 16 recordings.
        internal static readonly string[] Files60={"common","idle_2","idle_5","idle_1_event","up_1_2","down_2_1",
                    "track_1","track_2","track_3","track_4","track_5","track_6","track_7","track_8","horn","whistle"};
        sealed class Bank60 {
            internal readonly AudioClip[] clips=new AudioClip[16];
            readonly AudioSource[] layers=new AudioSource[14];
            bool seeded,driving;
            float lastIdle;
            internal bool ready;
            internal Bank60(Transform parent){
                for(int i=0;i<Files60.Length;i++){
                    clips[i]=Resources.Load<AudioClip>("VL10/Audio/"+Files60[i]);
                    if(!clips[i]){Debug.LogWarning("ВЛ10: отсутствует "+Files60[i]);return;}
                }
                var root=new GameObject("ВЛ10 • Ilyon / NMarky");
                root.transform.SetParent(parent,false);
                for(int i=0;i<layers.Length;i++){
                    var a=layers[i]=root.AddComponent<AudioSource>();
                    a.playOnAwake=false;a.volume=0;a.spatialBlend=0;a.dopplerLevel=0;
                    a.loop=i<3||i>=6;a.clip=clips[i];
                }
                ready=true;
            }
            internal void Stop(){
                if(!ready)return;
                foreach(var a in layers){a.Stop();a.volume=0;}
                seeded=false;
            }
            void Fade(int i,float gain,float pitch,float pan,float dt){
                var a=layers[i];
                if(gain<=.001f&&!a.isPlaying)return;
                a.volume=Mathf.MoveTowards(a.volume,gain,dt*1.25f);
                a.pitch=pitch;a.panStereo=pan;
                if(a.volume>.001f){if(!a.isPlaying)a.Play();}else if(gain<=.001f)a.Stop();
            }
            internal void Mix(TrainSound39 s,Levels39 l,float dt){
                float power=Mathf.Clamp01(s.Power),speed=Mathf.Abs(s.Kmh);
                bool on=s.LiveA||s.LiveB,loaded=on&&power>.01f;
                float idle=s.Elapsed%(13434448f/44100f);
                if(seeded&&on&&loaded!=driving){
                    layers[4].Stop();layers[5].Stop();
                    layers[loaded?4:5].Play();
                }
                if(seeded&&on&&!loaded&&lastIdle<140&&idle>=140&&idle<141)layers[3].Play();
                lastIdle=idle;seeded=true;driving=loaded;
                for(int i=3;i<=5;i++){
                    var a=layers[i];
                    if(!on||i==3&&loaded){if(a.isPlaying)a.Stop();continue;}
                    a.panStereo=l.EnginePan;a.volume=l.Horn*(i==3?.22f:.30f);
                }
                float torque=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.72f,power));
                float transition=layers[4].isPlaying||layers[5].isPlaying?.45f:1;
                float gain=l.Motor*transition;
                Fade(0,loaded?gain*.62f:0,.90f+.28f*Mathf.Clamp01(speed/100),l.EnginePan,dt);
                Fade(1,gain*(1-torque)*.88f,1,l.EnginePan,dt);
                Fade(2,gain*torque*.88f,1,l.EnginePan,dt);
                // The pack has ordered tracks but no speed thresholds. Blend adjacent recordings.
                float band=Mathf.Clamp(speed/14,0,7);
                for(int i=0;i<8;i++){
                    float weight=Mathf.Max(0,1-Mathf.Abs(band-i));
                    Fade(i+6,l.Roll*Mathf.Sqrt(weight)*(i==0?.58f:.94f),
                        1+.09f*Mathf.Clamp(band-i,-1,1),l.BodyPan,dt);
                }
            }
        }
        Bank60 bank60;
        bool active60;
        internal void Select60(bool vl10,bool ermak=false){
            if(ermak&&ermakBank==null)ermakBank=new Bank62(transform);
            if(vl10&&bank60==null)bank60=new Bank60(transform);
            bool enabled60=vl10&&bank60.ready;
            if(enabled60==active60&&active62==ermak)return;
            if(playing39)Stop39();
            active60=enabled60;active62=ermak;
        }
        partial void Stop60(){bank60?.Stop();ermakBank?.Stop();}
        partial void Signal60(bool whistle,ref AudioClip clip,ref float duration){
            if(active62){clip=ermakBank.Signal(whistle);duration=clip.length;return;}
            if(!active60)return;
            clip=bank60.clips[whistle?15:14];duration=clip.length;
        }
        partial void Mix60(TrainSound39 s,Levels39 l,float dt,ref bool replaced){
            if(active62){
                replaced=true;ermakBank.Mix(s,l,dt);
                Layer39(R39,Foley39.Roll,l.Roll*.67f,l.RollPitch,l.BodyPan,dt);
                return;
            }
            if(!active60)return;
            replaced=true;bank60.Mix(s,l,dt);
        }
    }

#if UNITY_EDITOR
    public sealed class Vl10ClipCheck60 : UnityEditor.Build.IPreprocessBuildWithReport {
        public int callbackOrder=>0;
        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report){
            var ermak=UnityEditor.AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Rail/Resources/Ermak/Audio"});
            if(ermak.Length!=39)throw new UnityEditor.Build.BuildFailedException("Incomplete 2ES5K bank "+ermak.Length);
            foreach(var id in ermak){
                var part=UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(UnityEditor.AssetDatabase.GUIDToAssetPath(id));
                if(!part||part.samples==0)throw new UnityEditor.Build.BuildFailedException("2ES5K audio: "+id);
            }
            int maps=0;
            foreach(string path in System.IO.Directory.GetFiles("Assets/Rail/Resources/Ermak","t*.*")){
                if(!path.EndsWith(".jpg")&&!path.EndsWith(".png"))continue;
                if(!UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path))
                    throw new UnityEditor.Build.BuildFailedException("2ES5K texture: "+path);
                maps++;
            }
            if(maps!=129||!UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Rail/Resources/Ermak/stock.bytes"))
                throw new UnityEditor.Build.BuildFailedException("Incomplete 2ES5K model");
            Debug.Log("2ES5K-165: verified 39 imported clips, 129 textures and stock");
            foreach(var name in RailAudio.Files60){
                string path="Assets/Rail/Resources/VL10/Audio/"+name+".ogg";
                var clip=UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if(!clip||clip.samples<=0||clip.channels<=0)
                    throw new UnityEditor.Build.BuildFailedException("VL10 audio import failed: "+path);
            }
            Debug.Log("VL10-1773: verified "+RailAudio.Files60.Length+" imported clips (Ilyon / NMarky)");
        }
    }
#endif
}
