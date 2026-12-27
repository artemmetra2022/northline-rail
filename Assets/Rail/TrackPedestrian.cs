using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    public sealed partial class NorthLine
    {
        const string PeopleKey="Northline.Events.TrackPeople";
        bool? peopleEnabled;
        internal bool PeopleEnabled => peopleEnabled ?? (peopleEnabled=PlayerPrefs.GetInt(PeopleKey,1)!=0).Value;
        internal void TogglePeople()
        {
            peopleEnabled=!PeopleEnabled;
            PlayerPrefs.SetInt(PeopleKey,PeopleEnabled?1:0);
            PlayerPrefs.Save();
            eventRun=null;ClearWalker();
        }

        readonly System.Random peopleRandom=new System.Random();
        object eventRun;
        int direction,site,appearance;
        float offset,delay,phase,gap,clearTime,pace;
        bool warned,escaping,braking,entering;
        GameObject walker;
        MaterialPropertyBlock pose;
        PassengerAssets skin;
        internal string PeopleNotice {get;private set;}="";
        internal void ClearWalker()
        {
            if(walker)walker.SetActive(false);
            site=0;PeopleNotice="";
        }
        internal void SignalWalker()
        {
            if(site!=0 && gap<=450)warned=true;
        }

        // Choose one open stretch per leg, away from platforms, the crossing and the siding.
        internal bool StepWalker(object run,int sign,float nose,float kmh,bool coast,bool observer)
        {
            if(eventRun!=run || direction!=sign)
            {
                ClearWalker();eventRun=run;direction=sign;
                if(PeopleEnabled && !observer)PlanWalker(nose,coast);
            }
            if(!PeopleEnabled || observer){ClearWalker();eventRun=null;return false;}
            if(site==0)return false;
            gap=(site-nose)*direction;
            if(gap < -100 || gap>450 && walker && walker.activeSelf){ClearWalker();return false;}
            if(gap>450)return false;
            const float dt=.02f;
            float speed=kmh/3.6f;
            bool danger=entering || offset<2.6f;
            if(danger && !warned && gap<Mathf.Max(28f,speed*5.5f))
            {
                // A missed warning triggers a protective stop and an evasive run.
                braking=true; escaping=true; delay=0;
            }
            if(danger && gap<speed*2.7f+6){braking=true;escaping=true;delay=0;}
            bool moving=false;
            if(warned || escaping)
            {
                entering=false;
                delay-=dt;
                if(delay<=0 && offset<4.8f)
                {
                    float step=Mathf.Min(4.8f-offset,(escaping?4.6f:pace)*dt);
                    offset+=step;phase+=step/1.26f;moving=true;
                }
            }
            else if(entering)
            {
                float step=Mathf.Min(offset,2.25f*dt);
                offset-=step;phase+=step/1.26f;moving=true;
                if(offset<=0)entering=false;
            }
            else phase+=dt*.22f;
            if(!entering && offset>=2.6f)clearTime+=dt;
            string msg=clearTime>2.5f?"":clearTime>0?"Путь свободен":
                braking?"Человек на пути! Экстренное торможение":
                warned?"Сигнал подан. Следи за путём":"Человек на пути! Подай тифон";
            if(msg.Length>0 && clearTime==0)msg+="  ·  "+Mathf.Max(0,Mathf.RoundToInt(gap))+" м";
            PeopleNotice=msg;
            DrawWalker(moving);
            return braking && danger;
        }
        void PlanWalker(float nose,bool coast)
        {
            // Reservoir sampling avoids a fixed location and never spawns under a restored train.
            int count=0;
            for(int s=425;s<=(coast?5025:2525);s+=100)
            {
                if((s-nose)*direction<460 || (s>=1250&&s<=1650) ||
                   (s>=2600&&s<=4550))continue;
                if(peopleRandom.Next(++count)==0)site=s;
            }
            appearance=peopleRandom.Next(20);
            offset=4.8f;entering=true;phase=clearTime=0;
            delay=.35f+.8f*(float)peopleRandom.NextDouble();
            pace=1.8f+.9f*(float)peopleRandom.NextDouble();
            warned=escaping=braking=false;gap=9999;
        }
        MeshRenderer personRenderer;
        MeshFilter personMesh;
        void DrawWalker(bool moving)
        {
            if(!walker)
            {
                walker=new GameObject("Пешеход на пути",typeof(MeshFilter),typeof(MeshRenderer));
                walker.transform.SetParent(transform,false);
                personRenderer=walker.GetComponent<MeshRenderer>();
                personMesh=walker.GetComponent<MeshFilter>();
                pose=new MaterialPropertyBlock();
            }
            var frame=route.At(site);
            float x=-offset;
            var point=frame.Position+frame.Rotation*Vector3.right*x;
            point=Vector3.Lerp(point,Countryside.Surface(route,x,site),Mathf.SmoothStep(0,1,(offset-.8f)/2.3f));
            walker.transform.SetPositionAndRotation(point,frame.Rotation*Quaternion.Euler(0,entering?90:offset>0?-90:direction>0?180:0,0));
            skin=crowd.FleetSkins35()[appearance];
            int lod=Mathf.Abs(gap)<65?0:1;
            var mesh=skin.Clips[lod][moving?1:0];
            if(personMesh.sharedMesh!=mesh){personMesh.sharedMesh=mesh;personRenderer.sharedMaterial=skin.Skin;}
            float f=Mathf.Repeat(phase,1);
            skin.Pose39(pose,f,moving,1,lod);
            pose.SetFloat("_Fade",1);pose.SetFloat("_Blend",f);pose.SetFloat("_Gait",1);
            personRenderer.SetPropertyBlock(pose);
            if(!walker.activeSelf)walker.SetActive(true);
        }
    }

    public abstract partial class DriveCanvas
    {
        Text hazardText;
        GameObject hazardPanel;
        protected void PeopleBanner(RectTransform page)
        {
            var box=Box(page,Width*.5f-275,Height-165,550,54,new Color32(137,35,27,246)).rectTransform;
            hazardPanel=box.gameObject;
            hazardText=Label(box,"",4,0,542,54,19,Frost,true,Center);
            hazardPanel.SetActive(false);
        }
        protected void LateUpdate()
        {
            if(!hazardPanel || !game)return;
            string message=game.PeopleNotice;
            if(hazardPanel.activeSelf!=(message.Length>0))hazardPanel.SetActive(message.Length>0);
            if(hazardText.text!=message)hazardText.text=message;
        }
    }
}
