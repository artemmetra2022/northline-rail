using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    public sealed partial class RailWorld
    {
        // A new street and platform elevation around the roof of the original
        // surveyed building. Lengths below are in metres in its tangent frame.
        System.Collections.Generic.IEnumerable<int> Hall49(SceneryMesh m,Transform group,TrackPose station){
            m.Frame(station);
            var brick=Paint(0xAE5B40,42);var darkBrick=Paint(0x884530,42);
            var limestone=Paint(0xE2D6B9,Stone);var granite=Paint(0x756F68,43);
            var slate=Paint(0x3D535D,Steel);var iron=Paint(0x233A3D,Steel);
            var brass=Paint(0xC6944C,Steel);var enamel=Paint(0x15344A,Steel);
            var oak=Paint(0x754533);var wood=Paint(0xA56C44);
            var light=Paint(0xFFE6A5,Fixture);
            void Sign(float x,float y,float z,float width,float height,string name){
                m.Box(x,y,z,.105f,height,width,enamel);
                for(int side=-1;side<=1;side+=2)
                    m.Box(x-.06f,y+side*(height*.5f-.045f),z,.016f,.023f,width-.09f,brass);
                var pose=new TrackPose(m.Point(x-.069f,y,z),station.Rotation*Quaternion.Euler(0,90,0));
                FitBoard39(Label(group,pose,0,0,0,name,.17f,Color.white),width-.24f,height*.68f);
            }
            void Opening49(float x,float y,float z,int key,bool door){
                float w=door?2.08f:1.55f,h=door?2.67f:1.85f;
                var pane=Paint(key%3==0?0x3B515A:0x516671,key%4==0?Glass:SceneryMesh.Window);
                var trim=door?oak:limestone;
                m.Box(x-.04f,y,z,.1f,h+.24f,w+.28f,iron);
                m.Box(x-.105f,y,z,.045f,h,w,pane);
                for(int edge=-1;edge<=1;edge+=2){
                    float post=z+edge*(w*.5f+.045f);
                    m.Box(x-.165f,y,post,.25f,h+.19f,.13f,trim);
                    m.Box(x-.18f,y+h*.5f+.1f,post,.32f,.21f,.24f,limestone);
                    m.Box(x-.152f,y,z+edge*w*.25f,.044f,h,.04f,iron);
                    if(door){
                        m.Box(x-.176f,y-h*.34f,z+edge*w*.25f,.11f,h*.32f,w*.48f,oak);
                        m.Box(x-.235f,y-h*.34f,z+edge*w*.25f,.027f,h*.22f,w*.37f,wood);
                        m.Box(x-.263f,y-.22f,z+edge*.146f,.044f,.53f,.046f,brass);
                    }
                }
                m.Box(x-.16f,y,z,.108f,h,.085f,trim);
                m.Box(x-.16f,y+h*.22f,z,.105f,.082f,w,trim);
                m.Box(x-.165f,y+h*.5f+.122f,z,.34f,.177f,w+.47f,limestone);
                if(!door)m.Box(x-.164f,y-h*.5f-.075f,z,.41f,.151f,w+.48f,limestone);
                for(int j=-3;j<=3;j++)
                    m.Box(x-.175f,y+h*.5f+.288f,z+j*.216f,.203f,.149f,.202f,j==0?limestone:darkBrick);
            }
            // The photograph includes the roof, chimneys and dormers. Close its
            // open rear edge and provide a solid plinth under both elevations.
            m.Box(16.05f,4.27f,0,15.5f,6.52f,60.8f,brick);
            m.Box(16.05f,1.35f,0,15.82f,.66f,61.03f,granite);
            m.Box(16.05f,7.53f,0,16.33f,.33f,61.46f,limestone);
            m.Box(16.05f,7.76f,0,16.62f,.16f,61.72f,slate);
            m.Box(16.05f,4.86f,0,15.94f,.165f,61.12f,limestone);
            // The city wing has a separate longitudinal roof behind the old hips.
            var ridge=m.Point(19.52f,10.05f);
            for(int side=-1;side<=1;side+=2){
                var edge=m.Point(19.52f+side*4.77f,7.88f);
                m.Beam(ridge,edge,61.86f,.17f,slate);
                for(int seam=-42;seam<=42;seam++){
                    var shift=m.Point(0,.09f,seam*.73f)-station.Position;
                    m.Beam(ridge+shift,edge+shift,.035f,.055f,iron);
                }
                var corner=m.Point(19.52f-side*4.69f,7.78f,side*30.4f);
                var other=m.Point(19.52f+side*4.69f,7.78f,side*30.4f);
                m.Triangle(corner,other,m.Point(19.52f,10.05f,side*30.4f),brick);
                for(int i=-3;i<=3;i++)
                    m.Box(19.52f,8.75f+i*.091f,side*30.44f,1.34f,.055f,.13f,iron);
                float chimney=side*18.6f;
                m.Box(21.3f,9.78f,chimney,.81f,2.1f,1.46f,brick);
                m.Box(21.3f,10.83f,chimney,.98f,.17f,1.61f,limestone);
                for(int vent=-1;vent<=1;vent++)
                    m.Box(21.3f,10.93f,chimney+vent*.44f,.56f,.038f,.36f,iron);
            }
            m.Box(19.52f,10.12f,0,.26f,.17f,61.96f,iron);
            m.Flush(group,"Каменка • основание и крыша",corridor);
            yield return 4;
            for(int j=-9;j<=9;j++){
                float z=j*3.2f;
                bool entrance=j==0||j==5||j==-5;
                Opening49(8.3f,entrance?2.39f:2.79f,z,j,entrance);
                if(Mathf.Abs(j)>1)Opening49(8.3f,6.095f,z,j+1,false);
                if(entrance)Sign(7.85f,4.27f,z,2.77f,.56f,j==0?"ЗАЛ ОЖИДАНИЯ":j<0?"КАССЫ":"ВЫХОД В ГОРОД");
                if(j%2==0){
                    m.Box(7.84f,4.08f,z+1.35f,.48f,.075f,.076f,iron);
                    m.Box(7.63f,3.83f,z+1.35f,.25f,.41f,.25f,light);
                    m.Box(7.63f,3.59f,z+1.35f,.32f,.081f,.32f,iron);
                }
            }
            for(int j=0;j<=19;j++){
                float z=-30.4f+j*3.2f;
                m.Box(8.21f,4.26f,z,.37f,6.43f,.39f,darkBrick);
                for(int k=0;k<4;k++)
                    m.Box(8.17f,1.82f+.179f*k,z,.43f,.154f,.51f,limestone);
                m.Box(8.11f,7.26f,z,.55f,.29f,.64f,limestone);
            }
            m.Flush(group,"Каменка • фасад со стороны платформы",corridor);
            yield return 4;
            // The city side and end elevations face away from the train.
            for(int side=-1;side<=1;side+=2){
                m.Frame(new TrackPose(station.Position,station.Rotation*Quaternion.Euler(0,90*side,0)));
                for(int j=-2;j<=2;j++){
                    float z=side*16.05f+j*2.83f;
                    Opening49(-30.4f,2.78f,z,j,false);
                    Opening49(-30.4f,6.08f,z,j+1,false);
                }
            }
            m.Frame(new TrackPose(station.Position,station.Rotation*Quaternion.Euler(0,180,0)));
            for(int j=-9;j<=9;j++){
                Opening49(-23.8f,j==0?2.39f:2.78f,j*3.2f,j,j==0);
                Opening49(-23.8f,6.09f,j*3.2f,j+2,false);
            }
            m.Flush(group,"Каменка • фасад со стороны города",corridor);
            yield return 4;
            m.Frame(station);
            // Standing seams, fascia, cast columns, braces and rainwater pipes.
            m.Beam(m.Point(4.86f,4.69f),m.Point(8.4f,5.08f),62,.16f,slate);
            m.Box(4.81f,4.62f,0,.19f,.27f,62.15f,iron);
            m.Box(4.71f,4.66f,0,.043f,.083f,62.12f,brass);
            for(int i=-47;i<=47;i++){
                float z=i*.652f;
                m.Beam(m.Point(4.86f,4.79f,z),m.Point(8.4f,5.18f,z),.039f,.056f,iron);
            }
            for(int j=-5;j<=5;j++){
                float z=j*6.08f;
                if(j==0)continue;
                m.Box(5.23f,2.83f,z,.159f,3.56f,.159f,iron);
                m.Box(5.23f,1.36f,z,.35f,.61f,.35f,slate);
                for(float h=1.69f;h<4.46f;h+=1.35f)m.Box(5.23f,h,z,.232f,.09f,.232f,brass);
                for(int side=-1;side<=1;side+=2)
                    m.Beam(m.Point(5.23f,3.68f,z),m.Point(5.23f,4.51f,z+side*1.04f),.083f,.083f,iron);
                m.Beam(m.Point(5.23f,3.56f,z),m.Point(6.48f,4.72f,z),.112f,.12f,iron);
                m.Beam(m.Point(4.88f,4.54f,z),m.Point(8.29f,4.93f,z),.155f,.18f,iron);
                m.Box(6.5f,4.54f,z,.59f,.094f,1.3f,light);
                if(j%2!=0){
                    m.Box(5.02f,2.88f,z,.088f,3.62f,.088f,slate);
                    m.Beam(m.Point(5.02f,1.35f,z),m.Point(4.8f,1.18f,z),.105f,.105f,slate);
                }
            }
            // Central projecting bay, gable, clock and coping stones.
            m.Box(9.78f,6.72f,0,5.05f,3.85f,9.52f,brick);
            for(int i=0;i<24;i++){
                float z=i*.2f+.1f,h=3.56f-i*.145f;
                for(int side=-1;side<=1;side+=2)
                    m.Box(9.78f,8.62f+h*.5f,side*z,5.05f,h,.201f,darkBrick);
            }
            for(int side=-1;side<=1;side+=2){
                m.Box(7.14f,6.84f,side*4.62f,.41f,3.65f,.51f,limestone);
                m.Beam(m.Point(7.03f,8.51f,side*5.09f),m.Point(7.03f,12.32f),.54f,.31f,limestone);
                m.Beam(m.Point(9.56f,8.67f,side*5.16f),m.Point(9.56f,12.48f),5.95f,.19f,slate);
                Opening49(7.25f,6.76f,side*3.32f,4+side,false);
            }
            Sign(6.99f,5.83f,0,5.25f,1.11f,"КАМЕНКА");
            Vector3 Dial(float angle,float r,float x)=>m.Point(x,8.76f+r*Mathf.Cos(angle),-r*Mathf.Sin(angle));
            for(int k=0;k<60;k++){
                float a=k*Mathf.PI/30,b=(k+1)*Mathf.PI/30;
                m.Triangle(m.Point(7.08f,8.76f),Dial(a,1.28f,7.08f),Dial(b,1.28f,7.08f),Paint(0xFCEDD1,SceneryMesh.Window));
                m.Beam(Dial(a,1.28f,7.03f),Dial(b,1.28f,7.03f),.145f,.14f,iron);
                m.Beam(Dial(a,1.14f,7.02f),Dial(a,k%5==0?.93f:1.04f,7.02f),.049f,.052f,iron);
            }
            m.Beam(Dial(0,0,6.97f),Dial(-1.01f,.75f,6.97f),.107f,.109f,iron);
            m.Beam(Dial(0,0,6.93f),Dial(1.05f,1,6.93f),.064f,.067f,iron);
            m.Box(6.86f,8.76f,0,.12f,.18f,.18f,brass);
            for(int j=-2;j<=2;j++){
                float z=j*10.4f+3.2f;
                if(j==1)continue;
                for(int i=0;i<5;i++)m.Box(6.92f+i*.109f,1.54f,z,.092f,.074f,2.24f,wood);
                for(int i=0;i<4;i++)m.Box(7.42f,1.69f+i*.122f,z,.071f,.098f,2.24f,wood);
                foreach(float end in new[]{-.89f,.89f}){
                    m.Box(7.18f,1.29f,z+end,.39f,.48f,.091f,iron);
                    m.Box(7.42f,1.75f,z+end,.067f,.89f,.092f,iron);
                }
            }
            m.Flush(group,"Каменка • кирпичный вокзал, перронная галерея и часы",corridor);
        }
    }
}
