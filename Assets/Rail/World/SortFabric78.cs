using UnityEngine;
using static RailSim.SceneryMesh;
namespace RailSim {
    // Geometry is generated in the same local frame as the through road.
    // All surfaces share Corridor; no per-wagon materials or scene lights.
    internal static class SortFabric78 {
        static readonly Color32 steel=Paint(0x556061,Steel),dark=Paint(0x313A40,Steel),
            rust=Paint(0x775C48,TrackFinish71.Upright),stone=Paint(0xACA99D,Stone),
            lamp=Paint(0xFFF0C0,Fixture),cream=Paint(0xECE2D3,Steel),glass=Paint(0x385661,Glass),
            orange=Paint(0xD38736,Steel),green=Paint(0x135851,Steel),blue=Paint(0x256783,Steel),
            bed=Paint(0x7F7871,TrackFinish71.Bed),tie=Paint(0xB0ACA0,TrackFinish71.Tie),
            crown=Paint(0xC0C6C9,TrackFinish71.Crown);
        static Vector3 V(TrackPose p,float x,float y)=>p.Position+p.Rotation*new Vector3(x,y,0);
        static float Edge(int s)=>SortPlan78.X(s,14)-Mathf.Lerp(10,23,Mathf.Clamp01((1000-Mathf.Abs(s-4180))/125f));
        static TrackPose Path(RailRoute line,int s,int lane){
            var f=line.At(s);
            return new TrackPose(V(f,SortPlan78.X(s,lane),0),f.Rotation);
        }
        static void Strip(SceneryMesh m,TrackPose a,TrackPose b,float x,float z,float h,Color32 color){
            m.Face(V(a,x,h),V(b,x,h),V(b,z,h),V(a,z,h),color);
        }
        internal static void Tracks(SceneryMesh m,RailRoute line,int start,bool close){
            var soil=Paint(0x726F65,Gravel);
            // Four-metre chords along constant-radius stretches. The fan
            // heads and ramps stay on the 2 m grid to keep the blade mouths.
            int step=!close?5:start>=4080&&start<=4180?4:
                start>=3380&&start<3480||start>=4880&&start<4980?4:2;
            for(int s=start;s<start+100;s+=step){
                var a=line.At(s);var b=line.At(s+step);
                m.Face(V(a,Edge(s),-.57f),V(b,Edge(s+step),-.57f),V(b,-2.16f,-.57f),V(a,-2.16f,-.57f),soil);
                if(s>=3480&&s<4880)
                    Strip(m,a,b,-8.49f,-5.23f,-.54f,Paint(0x8F8B7C,Stone));
            }
            // Road 14 is the continuous diagonal spine. Only append each
            // diverging road after its toe; no coincident duplicate branches.
            for(int lane=14;lane>=1;lane--){
                int left=lane==14?start:Mathf.Max(start,SortPlan78.Point(lane));
                int right=lane==14?start+100:Mathf.Min(start+100,8360-SortPlan78.Point(lane));
                if(left>=right)continue;
                float Gap(float s)=>lane==14?-SortPlan78.X(s,lane):SortPlan78.X(s,lane)-SortPlan78.X(s,lane+1);
                var a=Path(line,left,lane);
                for(int s=left;s<right;s+=step){
                    var b=Path(line,s+step,lane);float delta=Gap(s+step*.5f);
                    if(delta>.016f){
                        float half=Mathf.Clamp(delta-1.54f,-1.57f,1.62f);
                        float lo=lane==14?-1.61f:-half,hi=lane==14?half:1.61f;
                        if(hi-lo>.03f)Strip(m,a,b,lo,hi,-.263f,bed);
                        // Sloped shoulders outside the shared ballast.
                        if(delta>4.35f){
                            m.Face(V(a,-2.24f,-.575f),V(b,-2.24f,-.575f),V(b,-1.61f,-.263f),V(a,-1.61f,-.263f),bed);
                            m.Face(V(a,1.61f,-.263f),V(b,1.61f,-.263f),V(b,2.24f,-.575f),V(a,2.24f,-.575f),bed);
                        }
                        for(int side=-1;side<=1;side+=2){
                            float x=.798f*side,w=close?.038f:.058f;
                            Strip(m,a,b,x-w,x+w,0,crown);
                            if(!close)continue;
                            // No undercutting support bars along the blade.
                            float u=x-.019f,v=x+.019f;
                            m.Face(V(a,u,-.169f),V(b,u,-.169f),V(b,u,0),V(a,u,0),rust);
                            m.Face(V(a,v,0),V(b,v,0),V(b,v,-.169f),V(a,v,-.169f),rust);
                            Strip(m,a,b,x-.076f,x+.076f,-.16f,rust);
                        }
                        if(close&&Mathf.Abs(delta-1.596f)<.36f){
                            float x=lane==14?-.669f:.669f;
                            Strip(m,a,b,x-.026f,x+.026f,-.006f,crown);
                        }
                        if(close&&delta<.6f){
                            // Blade tapers into the stock rail, not a second
                            // full-width disconnected line at the common toe.
                            float sign=lane==14?-1:1;
                            float x=sign*(.75f-Mathf.Min(.08f,delta*.24f));
                            Strip(m,a,b,x-.014f,x+.014f,-.004f,steel);
                        }
                    }
                    a=b;
                }
                if(!close)continue;
                for(int i=0;i<175;i++){
                    float s=start+(i+.5f)*(4f/7);
                    if(s<left||s>=right)continue;
                    float gap=Gap(s);if(gap<.18f)continue;
                    float width=Mathf.Min(gap,2.71f);
                    float x=(lane==14?-1:1)*(2.71f-width)*.5f;
                    // All tie tops in a tile are submitted in a single mesh.
                    var f=SortTrack78.Pose(line,s,lane);
                    var p=V(f,x,-.174f);var dx=f.Rotation*(Vector3.right*(width*.5f));var dz=f.Rotation*(Vector3.forward*.117f);
                    m.Face(p-dx-dz,p-dx+dz,p+dx+dz,p+dx-dz,tie);
                }
            }
        }
        static readonly int[] colours={0x835B49,0x365C5C,0x875B43,0x966048,0x35635D,0x6E7975,0x507271,0x8F593E};
        internal static void Car(SceneryMesh m,char code,int index,bool close){
            float l=FleetProfile36.CarPitch(code)-.96f;
            var paint=Paint(colours[(index*5+(int)code)%8],Steel);
            m.Box(0,.90f,0,2.73f,.39f,l+.30f,dark);
            for(int sign=-1;sign<=1;sign+=2){
                float z=sign*(l*.5f-1.94f);
                m.Box(0,.47f,z,2.03f,.76f,2.47f,dark);
                if(close){
                    m.Box(0,.98f,sign*(l*.5f+.24f),.34f,.29f,.49f,steel);
                    for(int side=-1;side<=1;side+=2){
                        m.Box(side*1.02f,.55f,z,.21f,.33f,2.55f,steel);
                        for(int axle=-1;axle<=1;axle+=2){
                            float at=z+axle*.921f;
                            var o=m.Point(side*.81f,.45f,at);
                            for(int k=0;k<8;k++){
                                float a=k*.78539816f,b=a+.78539816f;
                                m.Triangle(o,m.Point(side*.815f,.45f+.451f*Mathf.Cos(a),at+.451f*Mathf.Sin(a)),
                                    m.Point(side*.815f,.45f+.451f*Mathf.Cos(b),at+.451f*Mathf.Sin(b)),Paint(0x242727,Steel));
                            }
                            m.Box(side*1.12f,.45f,at,.16f,.28f,.32f,dark);
                        }
                    }
                }
            }
            if(code=='T'){
                int n=close?14:8;
                var tank=Paint(index%3==0?0xB8C1B8:0xD2CCB8,Steel);
                Vector3 Ring(int i,float z,float radius=1.42f){
                    float t=6.2831853f*i/n;
                    return m.Point(radius*Mathf.Cos(t),2.54f+radius*Mathf.Sin(t),z);
                }
                for(int i=0;i<n;i++){
                    float h=l*.5f-.22f;
                    m.Face(Ring(i,-h),Ring(i+1,-h),Ring(i+1,h),Ring(i,h),tank);
                    m.Triangle(Ring(i,h),Ring(i+1,h),m.Point(0,2.54f,h+.29f),tank);
                    m.Triangle(Ring(i+1,-h),Ring(i,-h),m.Point(0,2.54f,-h-.29f),tank);
                    if(close)for(int j=-1;j<=1;j+=2){
                        float z=j*(h-1.34f);
                        m.Face(Ring(i,z-.11f,1.447f),Ring(i+1,z-.11f,1.447f),Ring(i+1,z+.11f,1.447f),Ring(i,z+.11f,1.447f),green);
                    }
                }
                m.Box(0,4.05f,0,.87f,.25f,1.25f,green);
                if(close){
                    m.Box(0,4.21f,0,.63f,.09f,.63f,steel);
                    for(int sign=-1;sign<=1;sign+=2){
                        m.Box(1.46f,2.52f,sign*.27f,.042f,2.97f,.04f,steel);
                        m.Box(sign*1.44f,2.49f,2.5f,.024f,.42f,.71f,orange);
                    }
                    for(int k=0;k<8;k++)m.Box(1.465f,1.27f+k*.38f,0,.039f,.037f,.50f,steel);
                }
            }else{
                bool bulk=code=='C';
                float top=bulk?3.17f:code=='B'?4.38f:4.1f;
                m.Box(0,(top+1)*.5f,0,2.90f,top-1,l,paint);
                m.Box(0,top+.04f,0,bulk?2.73f:2.95f,.10f,l-.12f,bulk?Paint(0x323536):steel);
                if(close){
                    if(bulk)m.Box(0,top+.16f,0,2.1f,.18f,l-1.54f,Paint(0x292D2F));
                    for(int side=-1;side<=1;side+=2){
                        int count=bulk?10:8;
                        for(int j=0;j<=count;j++)
                            m.Box(1.48f*side,(top+1.1f)*.5f,l*(j/(float)count-.5f),.09f,top-.98f,.105f,paint);
                        if(code=='B'){
                            m.Box(1.54f*side,2.55f,0,.055f,2.87f,3.02f,paint);
                            m.Box(1.58f*side,2.1f,-1.26f,.038f,.69f,.08f,cream);
                        }
                        m.Box(1.51f*side,top-.30f,l*.36f,.039f,.24f,1.01f,cream);
                        m.Box(1.51f*side,1.19f,0,.048f,.12f,l,steel);
                    }
                    if(code=='P')for(int j=-2;j<=2;j++)m.Box(0,top+.15f,j*2.31f,1.0f,.16f,1.22f,paint);
                }
            }
        }
        internal static void Stack(SceneryMesh m,RailRoute line,int lane,int first,int count,bool close){
            int n=SortPlan78.Stored(lane);
            float arc=SortPlan78.Arc(lane,4180);
            for(int i=0;i<n;i++)arc-=FleetProfile36.CarPitch(SortPlan78.Kind(lane,i))*.5f;
            for(int i=0;i<first+count;i++){
                char kind=SortPlan78.Kind(lane,i);float len=FleetProfile36.CarPitch(kind);
                if(i>=first){
                    m.Frame(SortTrack78.Pose(line,SortPlan78.Chain(lane,arc+len*.5f),lane));
                    Car(m,kind,lane*7+i,close);
                }
                arc+=len;
            }
        }
        internal static void Engine(SceneryMesh m){
            m.Box(0,.59f,0,2.07f,.93f,12.4f,dark);
            m.Box(0,1.29f,0,3.01f,.60f,15.65f,blue);
            m.Box(0,2.46f,0,1.97f,1.92f,14.92f,green);
            m.Box(0,2.96f,-4.76f,3f,2.98f,3.6f,green);
            m.Box(0,3.65f,-4.76f,3.04f,1.02f,3.64f,glass);
            m.Box(0,4.35f,-4.76f,3.22f,.19f,3.82f,cream);
            for(int j=-1;j<=1;j+=2){
                m.Box(0,1.07f,7.79f*j,2.98f,.41f,.10f,orange);
                m.Box(0,3.31f,7.5f*j,.49f,.23f,.13f,lamp);
                m.Box(j*1.006f,2.32f,0,.04f,.18f,14.97f,orange);
                m.Box(j*1.016f,2.84f,5.44f,.035f,.86f,3.15f,dark);
                m.Box(j*1.41f,2.40f,0,.05f,.05f,14.72f,cream);
                for(int i=0;i<10;i++)m.Box(j*1.42f,2.0f,i*1.60f-7.2f,.044f,.87f,.044f,cream);
            }
        }
        internal static void Tower(SceneryMesh m){
            // Switch tower, service stairs, glazed control floor and antenna.
            m.Box(0,.17f,0,8.6f,1.51f,20,stone);
            m.Box(0,4.7f,0,7.8f,8.13f,18.6f,Paint(0x9B614B,Stone));
            for(int i=-3;i<=3;i++)for(int j=0;j<2;j++){
                m.Box(3.96f,2.48f+j*3.49f,i*2.39f,.17f,1.65f,1.42f,cream);
                m.Box(4.06f,2.48f+j*3.49f,i*2.39f,.09f,1.47f,1.24f,j==1&&i%3==0?Paint(0xAC8A6B,Window):glass);
            }
            m.Box(0,8.80f,0,9.88f,.55f,20.50f,green);
            m.Box(0,10.38f,0,9.56f,2.68f,20.18f,Paint(0x578087,Window));
            m.Box(0,11.89f,0,10.21f,.50f,20.94f,cream);
            for(int i=-5;i<=5;i++)m.Box(4.84f,10.39f,i*1.97f,.19f,2.55f,.19f,green);
            for(int i=0;i<16;i++)m.Box(4.46f,.08f+i*.21f,-13.4f+i*.33f,1.06f,.25f,.35f,stone);
            m.Box(0,15.9f,-4,.15f,7.85f,.15f,steel);
            for(int i=0;i<5;i++)m.Box(0,17.9f+i*.35f,-4,1.9f-.24f*i,.044f,.044f,cream);
            m.Box(0,19.92f,-4,.25f,.24f,.25f,Paint(0xE77549,Fixture));
            m.Box(5.02f,8.46f,0,.24f,1.43f,18,green);
        }
        internal static void HighLight(SceneryMesh m){
            m.Box(0,-.21f,0,1.55f,1.06f,1.55f,stone);
            m.Box(0,9.22f,0,.39f,18.50f,.38f,steel);
            m.Box(0,18.36f,0,4.06f,.29f,2.17f,dark);
            for(int k=-1;k<=1;k++){
                m.Box(k*1.22f,18.84f,0,1.06f,.73f,1.14f,steel);
                for(int side=-1;side<=1;side+=2)
                    m.Box(k*1.22f,18.85f,side*.59f,.87f,.55f,.055f,lamp);
            }
            for(int j=0;j<6;j++)m.Box(0,16.18f+j*.35f,0,.43f,.085f,.42f,j%2==0?orange:cream);
        }
        internal static void Buildings(SceneryMesh m,RailRoute line,int start){
            if(start<=4180&&start+100>4180){
                m.Frame(PathOffset(line,4180,-97));Tower(m);
            }
            // Loading sheds, container stacks, portal cranes, pipe bridges.
            if(start>=3980&&start<=4280){
                int c=start+50;
                m.Frame(PathOffset(line,c,-100));
                m.Box(0,2.2f,0,12.52f,5.6f,42,Paint(0x78827D,Steel));
                m.Box(0,5.13f,0,13.15f,.4f,43.5f,green);
                for(int j=-2;j<=2;j++){
                    m.Box(6.36f,1.79f,j*7.78f,.16f,4.34f,5.13f,dark);
                    m.Box(6.5f,4.28f,j*7.78f,.34f,.21f,1.21f,lamp);
                }
                m.Frame(PathOffset(line,c+30,-98));
                for(int j=-1;j<=1;j++)for(int k=0;k<2;k++){
                    m.Box(0,.77f+k*2.59f,j*2.69f,12.18f,2.51f,2.44f,j==0?blue:k==0?orange:green);
                    for(int u=-2;u<=2;u++)
                        m.Box(6.12f,.82f+k*2.59f,j*2.69f+u*.46f,.044f,2.28f,.064f,steel);
                }
                m.Frame(PathOffset(line,c-29,-94.3f));
                for(int j=-1;j<=1;j+=2){
                    m.Box(5*j,5.46f,0,.35f,12.08f,.31f,orange);
                    m.Box(0,11.5f,j*.89f,19,.58f,.39f,orange);
                }
                m.Box(6.45f,10.86f,0,1.65f,.87f,1.83f,steel);
            }
            if(start>=3480&&start<=4780){
                int d=start+20;
                m.Frame(PathOffset(line,d,-7.22f));HighLight(m);
                m.Frame(PathOffset(line,d+50,SortPlan78.X(d+50,14)-4.1f));HighLight(m);
            }
            // Low point drives below the rail; mount on the outside of the fan.
            for(int j=1;j<=13;j++)for(int e=0;e<2;e++){
                int s=SortPlan78.Point(j);if(e!=0)s=8360-s;
                if(s<start||s>=start+100)continue;
                m.Frame(PathOffset(line,s,SortPlan78.X(s,j)-2.56f));
                m.Box(0,-.18f,0,.48f,.20f,.92f,steel);
                m.Box(0,-.06f,0,.46f,.036f,.86f,cream);
            }
        }
        internal static TrackPose PathOffset(RailRoute line,float s,float x){
            var a=line.At(s);
            return new TrackPose(V(a,x,0),a.Rotation);
        }
    }
}
