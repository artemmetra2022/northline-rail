using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static RailSim.SceneryMesh;
namespace RailSim {
    // No colliders on the hardware: the crossing is scenery driven by the actual game trains, not a brake trigger.
    internal sealed class CrossVisual38:IDisposable {
        const string Dir="Pereezd38/";readonly Material[] mat=new Material[13];Material lensOn,lensOff;
        Transform group,armA,armB,carA,carB;readonly MeshRenderer[] lights=new MeshRenderer[4];int lastLights=-10,lod=-1;
        StockModel near,far;MeshFilter[] filters; RailRoute route; TrackPose pose;
        Crossing38 last;int lastGate=-1;
        internal static CrossVisual38 Create(RailRoute r,Transform owner,Material terrain,List<Mesh> meshes){
            var n=Resources.Load<StockModel>(Dir+"Near");var f=Resources.Load<StockModel>(Dir+"Far");if(!n||!f)return null;
            var w=new CrossVisual38{near=n,far=f,route=r,pose=r.At(Crossing38.Site)};w.Build(owner,terrain,meshes);return w;
        }
        void Build(Transform owner,Material terrain,List<Mesh> meshes){
            group=new GameObject("Переезд • 0 км +175 м").transform;group.SetParent(owner,false);group.SetPositionAndRotation(pose.Position,pose.Rotation);
            for(int i=0;i<mat.Length;i++){
                var c=CrossData38.Swatches[i];mat[i]=Art.Surface("Pereezd-1520 • "+i,new Color(c.x,c.y,c.z),CrossData38.Metal[i],c.w);mat[i].enableInstancing=true;
                if(i==3||i==7||i==8){var tex=Resources.Load<Texture2D>(Dir+"Map"+i);if(tex)mat[i].SetTexture("_BaseMap",tex);}
            }
            lensOff=Art.Surface("Тёмная красная линза",new Color(.25f,.022f,.012f),0,.84f);
            lensOn=Art.Surface("Мигающий красный",new Color(1,.08f,.013f),0,.83f);lensOn.EnableKeyword("_EMISSION");lensOn.SetColor("_EmissionColor",new Color(3.2f,.013f,.004f));
            filters=new MeshFilter[near.Parts.Length];
            for(int i=0;i<filters.Length;i++){
                var p=near.Parts[i];string k=p.Mesh.name;var go=new GameObject(k,typeof(MeshFilter),typeof(MeshRenderer));var tr=go.transform;tr.SetParent(group,false);tr.localPosition=new Vector3(0,-.0075f,0);var ren=go.GetComponent<MeshRenderer>();filters[i]=go.GetComponent<MeshFilter>();filters[i].sharedMesh=p.Mesh;
                if(k=="ArmA"){armA=tr;tr.localPosition+=CrossData38.PivotA;}if(k=="ArmB"){armB=tr;tr.localPosition+=CrossData38.PivotB;}
                // The deck lies on the road. Only the masts and arms need silhouettes.
                if(k=="Deck"||k.StartsWith("Left",StringComparison.Ordinal)||k.StartsWith("Right",StringComparison.Ordinal))
                    ren.shadowCastingMode=ShadowCastingMode.Off;
                ren.lightProbeUsage=LightProbeUsage.Off;
                ren.reflectionProbeUsage=ReflectionProbeUsage.Off;
                var slots=new Material[p.Materials.Length];for(int j=0;j<slots.Length;j++)slots[j]=mat[int.Parse(p.Materials[j].Substring(1),System.Globalization.CultureInfo.InvariantCulture)];ren.sharedMaterials=slots;
                int lamp=k=="LeftA"?0:k=="RightA"?1:k=="LeftB"?2:k=="RightB"?3:-1;if(lamp>=0){lights[lamp]=ren;ren.sharedMaterial=lensOff;}
            }
            var m=new SceneryMesh(meshes,2000);m.Frame(new TrackPose(Vector3.zero,Quaternion.identity));
            // An embankment carries the original modular deck/approaches to grade rather than leaving a 70 cm floating slab.
            // Keep the central 4.36 m to TrackWorks ballast and donor deck; no additional railhead, sleeper or ballast skin.
            var soil=Paint(0x7E766B,Stone);var shoulder=Paint(0x999181,Gravel);var asphalt=Paint(0x535760,Stone);var white=Paint(0xECE2CC,Matte);
            for(int side=-1;side<=1;side+=2){
                for(float ax=2.18f;ax<90f;){float nx=Mathf.Min(90f,ax<12?Mathf.Min(12f,ax+2):ax+2);
                    float a=side*ax,b=side*nx;if(a>b){float v=a;a=b;b=v;}
                    float ya=Height(a),yb=Height(b),cover=(ax<12?.016f:0);float shoulderDrop=ax<12?.023f:.27f;
                    Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
                    for(int zside=-1;zside<=1;zside+=2){
                        float z=3.55f*zside,edge=4.8f*zside,oo=6.4f*zside;
                        float ha=Ground(a,oo)-.09f,hb=Ground(b,oo)-.09f;
                        Action<Vector3,Vector3,Vector3,Vector3,Color32> quad=(v0,v1,v2,v3,c)=>{if(zside==1)m.Face(v0,v1,v2,v3,c);else m.Face(v3,v2,v1,v0,c);};
                        quad(V(a,ya-cover,z),V(a,ya-shoulderDrop,edge),V(b,yb-shoulderDrop,edge),V(b,yb-cover,z),shoulder);
                        quad(V(a,ya-shoulderDrop,edge),V(a,ha,oo),V(b,hb,oo),V(b,yb-shoulderDrop,edge),soil);
                    }
                    float yy=ax<12?.015f:0;m.Face(V(a,ya-yy,-3.55f),V(a,ya-yy,3.55f),V(b,yb-yy,3.55f),V(b,yb-yy,-3.55f),ax<12?soil:asphalt);
                    if(ax>=12){foreach(float z in new[]{-3.23f,0f,3.23f}){if(z==0&&((int)ax/4)%2==1)continue;m.Face(V(a,ya+.003f,z-.052f),V(a,ya+.003f,z+.052f),V(b,yb+.003f,z+.052f),V(b,yb+.003f,z-.052f),white);}}
                    ax=nx;
                }
            }
            // The source fence feet extend to -0.46 m; native verge is at -0.72 m.
            // Two narrow embedded gravel strips hold each longitudinal row clear of the trackbed.
            foreach(int xsign in new[]{-1,1})foreach(int zsign in new[]{-1,1}){
                m.Box(3f*xsign,-.59f,7.15f*zsign,.58f,.33f,5.4f,shoulder);
            }
            m.Flush(group,"Подходы и откосы",terrain,false);carA=Car(m,terrain,0xBD5551);carB=Car(m,terrain,0x557A8F);Present(default);
        }
        float Ground(float x,float z){var p=Countryside.Surface(route,x,Crossing38.Site+z);return (Quaternion.Inverse(pose.Rotation)*(p-pose.Position)).y;}
        float Height(float x){float u=Mathf.Clamp01((Mathf.Abs(x)-12)/17),w=u*u*(3-2*u);
            float ground=Mathf.Max(Ground(x,-3.6f),Ground(x,3.6f))+.11f;return Mathf.Lerp(-.0085f,ground,w);}
        Transform Car(SceneryMesh m,Material terrain,int color){
            var body=Paint(color,Steel);var glass=Paint(0x445C69,Glass);var tyre=Paint(0x252A2D);var ring=Paint(0x929DA3,Steel);
            m.Box(0,.63f,0,4.08f,.54f,1.67f,body);m.Box(0,.39f,0,3.04f,.22f,1.45f,tyre);
            Vector3 a=new Vector3(-1.28f,.90f,-.79f),b=new Vector3(-.72f,1.43f,-.62f),c=new Vector3(.68f,1.43f,-.62f),d=new Vector3(1.11f,.90f,-.79f);
            Vector3 mirror(Vector3 v)=>new Vector3(v.x,v.y,-v.z);
            m.Face(a,b,c,d,glass);m.Face(mirror(d),mirror(c),mirror(b),mirror(a),glass);m.Face(b,mirror(b),mirror(c),c,body);m.Face(a,mirror(a),mirror(b),b,glass);m.Face(d,c,mirror(c),mirror(d),glass);
            m.Box(0,1.15f,0,.13f,.46f,1.40f,body);
            for(int s=-1;s<=1;s+=2){m.Box(2.045f,.67f,s*.58f,.012f,.16f,.30f,Paint(0xF5E9BA,Fixture));m.Box(-2.045f,.68f,s*.61f,.014f,.13f,.23f,Paint(0xA72D2C));}
            foreach(float x in new[]{-1.30f,1.28f})foreach(int s in new[]{-1,1}){
                const int N=12;float o=s*.872f,k=s*.69f;
                for(int n=0;n<N;n++){float a0=n*Mathf.PI*2/N,a1=(n+1)*Mathf.PI*2/N;
                    Vector3 p(float angle,float z,float r)=>new Vector3(x+r*Mathf.Cos(angle),.33f+r*Mathf.Sin(angle),z);
                    var p0=p(a0,o,.33f);var p1=p(a1,o,.33f);if(s==1){m.Triangle(new Vector3(x,.33f,o),p0,p1,tyre);m.Triangle(new Vector3(x,.33f,o+.001f),p(a0,o+.001f,.17f),p(a1,o+.001f,.17f),ring);m.Face(p0,p(a0,k,.33f),p(a1,k,.33f),p1,tyre);}else{m.Triangle(new Vector3(x,.33f,o),p1,p0,tyre);m.Triangle(new Vector3(x,.33f,o-.001f),p(a1,o-.001f,.17f),p(a0,o-.001f,.17f),ring);m.Face(p1,p(a1,k,.33f),p(a0,k,.33f),p0,tyre);}
                }
            }return m.Flush(group,"Легковой автомобиль",terrain).transform;
        }
        float cleared40=-1;
        internal void Present(Crossing38 r,float cleared=-1){cleared40=cleared;last=r;if(group.gameObject.activeSelf)Draw();}
        void Draw(){
            float phase=last.Raised;int gate=last.Started?last.Gate:Crossing38.Travel;if(gate!=lastGate){
                lastGate=gate;float u=phase*(CrossData38.Curve.Length-1);int i=Mathf.Min(CrossData38.Curve.Length-2,(int)u);float angle=Mathf.Lerp(CrossData38.Curve[i],CrossData38.Curve[i+1],u-i);
                armA.localRotation=Quaternion.Euler(angle,0,0);armB.localRotation=Quaternion.Euler(-angle,0,0);
            }
            int state=last.Lit?last.LeftLit?1:2:0;if(state!=lastLights){lastLights=state;for(int i=0;i<4;i++)lights[i].sharedMaterial=state==1+(i%2)?lensOn:lensOff;}
            float a=cleared40>=0?Mathf.SmoothStep(0,22,cleared40):last.Started?last.PosA:-46;
            float b=last.Started?last.PosB:-68;
            if(a!=lastA){PoseCar(carA,a,1);lastA=a;}
            if(b!=lastB){PoseCar(carB,b,-1);lastB=b;}
        }
        float lastA=float.NaN,lastB=float.NaN;
        float[] hCache=new float[185];bool sampled;
        void PoseCar(Transform car,float travel,int dir){
            if(!sampled){for(int i=0;i<hCache.Length;i++)hCache[i]=Height(i-92);sampled=true;}
            float x=dir*travel;float k=x+92;int j=Mathf.Clamp((int)k,1,182);float y=Mathf.Lerp(hCache[j],hCache[j+1],k-j);
            car.localPosition=new Vector3(x,y+.005f,-dir*1.72f);float pitch=(float)Math.Atan2(hCache[j+1]-hCache[j-1],2)*Mathf.Rad2Deg;
            car.localRotation=Quaternion.Euler(0,dir>0?0:180,dir*pitch);
            bool show=Mathf.Abs(x)<80;if(car.gameObject.activeSelf!=show)car.gameObject.SetActive(show);
        }
        internal void Update(Vector3 eye,bool high,int pressure){
            float d=(eye-pose.Position).magnitude;bool show=d<(pressure>=2?430:high?850:625);
            if(group.gameObject.activeSelf!=show){group.gameObject.SetActive(show);if(show)Draw();}if(!show)return;
            // Keep the full-detail hardware close to the camera. Hysteresis prevents
            // mesh changes on successive frames near a threshold.
            float nearRange=high?43:32;
            int k=d<(lod==0?nearRange+9:nearRange)&&pressure<2?0:1;
            if(k==lod)return;lod=k;
            for(int i=0;i<filters.Length;i++){
                var filter=filters[i];
                bool detailed=k==0&&near.Parts[i].Mesh.name!="Deck";
                filter.sharedMesh=(detailed?near:far).Parts[i].Mesh;
            }
        }
        public void Dispose(){foreach(var m in mat)if(m)UnityEngine.Object.Destroy(m);if(lensOn)UnityEngine.Object.Destroy(lensOn);if(lensOff)UnityEngine.Object.Destroy(lensOff);if(group)UnityEngine.Object.Destroy(group.gameObject);}
    }
}
