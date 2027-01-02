using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static RailSim.SceneryMesh;
using Object=UnityEngine.Object;

namespace RailSim
{
    // Borrow materials only. The stock world's lists of areas, signals,
    // stations, service switches, meshes and native textures stay untouched.
    public sealed partial class RailWorld
    {
        internal Material StudioSurface=>corridor;
        internal SignalOptics34.Palette StudioLenses=>signalPalette;
        internal void StudioSign(Transform group,TrackPose pose,float x,float y,float z,string text,
            float width,Color ink)
        {
            var type=Label(group,pose,x,y,z,text,.09f,ink);
            FitBoard39(type,width,.62f);
        }
    }

    internal sealed class StudioWorld : IDisposable, IMeadow79
    {
        sealed class Strip
        {
            internal Transform Root;
            internal readonly List<Mesh> Owned=new List<Mesh>();
            internal readonly List<Plant> Trees=new List<Plant>();
            internal MeshRenderer Detail,Canopy81;
            internal int Start;
            internal readonly Vector3[] Grid=new Vector3[11*Lanes.Length];
            internal readonly bool[] Water=new bool[10];
            internal readonly bool[] Deck=new bool[10];
        }
        readonly struct Plant
        {
            internal readonly int Id;
            internal readonly Matrix4x4 Matrix;
            internal readonly Vector3 Base;
            internal Plant(int id,Vector3 position,float height,float yaw)
            {
                Id=id; Base=position;
                Matrix=Matrix4x4.TRS(position,Quaternion.Euler(0,yaw,0),Vector3.one*height);
            }
        }
        readonly RailWorld source;
        readonly Material surface;
        readonly Transform root;
        readonly List<Mesh> owned=new List<Mesh>();
        readonly List<(Transform root,float centre)> groups=new List<(Transform,float)>();
        readonly List<SignalOptics34> heads=new List<SignalOptics34>();
        readonly HashSet<int> west79=new HashSet<int>();
        SosnovayaPack37 pack79;
        StudioRun session79;
        OpposingStock traffic79;
        PointBlades east79,low79;
        Func<float,TrackPose> westPath79;
        readonly List<Strip> strips=new List<Strip>();
        readonly List<Matrix4x4>[] batches=new List<Matrix4x4>[5];
        readonly RailRoute rail;
        readonly StudioLine line;
        readonly SceneryMesh build;
        readonly List<Mesh> scratch=new List<Mesh>();
        readonly SceneryMesh chunk;
        VegAsset flora;
        GrassVerge grass79;
        readonly RearWindow61 rear79=new RearWindow61();
        int end79;
        int IMeadow79.End79=>end79;
        bool IMeadow79.Platform79(int row)
        {
            int local=row-session79.NearestDeck(row+75);
            return local>=-225&&local<=25;
        }
        // Sample the exact two triangles rendered below. Never consult a
        // fixed station, switch, tunnel, lake or terrain grid on another map.
        bool IMeadow79.Ground79(float d,float x,bool tile,out Vector3 point)
        {
            point=default;
            if(d< -350||d>=end79||x< -320||x>320)return false;
            var strip=strips[(int)((d+400)*.01f)];
            if(!strip.Root)return false;
            float cell=(d-strip.Start)*.1f;
            int k=Math.Min(9,(int)cell);
            if(x>22&&x<170&&strip.Water[k])return false;
            if(strip.Deck[k]&&x>0&&x<22)return false;
            if(session79.TrackII79!=null&&x>0&&x<13&&
                d>=session79.Shift79+MeetPlan.LowJoin-20&&d<session79.Shift79+MeetPlan.HighJoin+20)return false;
            if(Mathf.Abs(x)<26){
                int i=line.SectionAt(d);
                var part=line.Sections[i];
                if(part.Object!=StudioObject.None&&Mathf.Abs(d-line.Start(i)-part.Site)<(tile?14:7)&&
                    (part.Object==StudioObject.Bridge||Mathf.Abs(x-part.Side*13)<(tile?10:5)))return false;
            }
            int j=0;
            while(x>Lanes[j+1])j++;
            float u=(x-Lanes[j])/(Lanes[j+1]-Lanes[j]),v=cell-k;
            int a=k*Lanes.Length+j,b=a+Lanes.Length;
            var g=strip.Grid;
            point=u<=v?g[a]*(1-v)+g[b]*(v-u)+g[b+1]*u:
                g[a]*(1-u)+g[b+1]*v+g[a+1]*(u-v);
            return true;
        }
        internal StudioWorld(RailWorld source,StudioLine map,RailRoute route)
        {
            this.source=source;
            surface=source.StudioSurface; rail=route; line=map;
            root=new GameObject("Испытательный путь · "+line.Title).transform;
            build=new SceneryMesh(owned,14000);
            chunk=new SceneryMesh(scratch,30000);
        }
        Transform Group(string title,int s)
        {
            var tr=new GameObject(title).transform;
            tr.SetParent(root,false); groups.Add((tr,s));
            return tr;
        }
        internal void Construct(StudioRun run,RollingStock sourceStock)
        {
            session79=run;
            end79=line.Length+350;
            grass79=new GrassVerge(rail,root,surface,this);
            pack79=SosnovayaPack37.Open();
            if(pack79==null)throw new InvalidOperationException("Не найден комплект светофоров. Правки на месте.");
            if(run.TrackII79!=null)Loop79(run,sourceStock);
            // The retained tree layer is independent of the instancing backend.
            try { flora=new VegAsset(); }
            catch(Exception e) { Debug.LogWarning("Растительность карты: "+e.Message); }
            if (flora!=null)
                for(int tree=0;tree<5;tree++)
                    batches[tree]=new List<Matrix4x4>(256);

            Station(0,line.Origin);
            int start=0;
            for (int i=0;i<line.Count;i++)
            {
                var s=line.Sections[i];
                Marker(start+28,s.Speed.ToString(),false);
                Marker(start+s.Metres-28,s.Speed.ToString(),false,true);
                if (s.Object!=StudioObject.None) Structure(start+s.Site,s);
                start+=s.Metres;
                if (s.Station!="") Station(start,s.Station);
            }
            foreach(var head in run.Blocks79) Signal(head);
            for (int i=-400;i<line.Length+400;i+=100)
                strips.Add(new Strip{Start=i});
            foreach (int d in new[]{-310,line.Length+310})
            {
                var pose=rail.At(d);
                var frame=d<0?new TrackPose(pose.Position,pose.Rotation*Quaternion.Euler(0,180,0)):pose;
                build.Frame(frame);
                Countryside.Portal(build);
                build.Flush(Group("Портал",d),"Граница",surface);
            }
        }
        void Station(int s,string name)
        {
            var group=Group(name,s-84);
            PassengerStation.Build(build,rail.At(s),s==line.Length);
            build.Flush(group,name,surface);
            for (int z=-126;z<=14;z+=70)
                source.StudioSign(group,rail.At(s+z),5.4f,3.46f,-.09f,name.ToUpperInvariant(),3.96f,Color.white);
            if (s!=0) Marker(s+Line.LocoLength/2,"ОП",true);
            if (s!=line.Length) Marker(s-Line.LocoLength/2,"ОП",true,true);
        }
        void Marker(int s,string text,bool op,bool west=false)
        {
            var group=Group(text,s); var pose=rail.At(s);
            if(west)pose=new TrackPose(pose.Position,pose.Rotation*Quaternion.Euler(0,180,0));
            build.Frame(pose);
            float bottom=op&&!west?1.06f:-.77f;
            build.Box(2.93f,(bottom+2.42f)*.5f,0,.1f,2.42f-bottom,.1f,Paint(0x73767B,Steel));
            build.Box(2.93f,2.4f,0,1.08f,.87f,.11f,Paint(op?0xECEADE:0x2B333A));
            build.Box(2.93f,2.4f,-.059f,.98f,.77f,.02f,Paint(op?0x153768:0xFCDA43));
            build.Flush(group,"Путевой знак",surface);
            source.StudioSign(group,pose,2.93f,2.4f,-.083f,text,.88f,op?Color.white:Color.black);
        }
        void Signal(StudioHead79 rule)
        {
            var group=Group("Светофор "+rule.Name,rule.At);
            var pose=rule.Side?PassingAlignment.At(session79.TrackII79,rule.At-session79.Shift79):rail.At(rule.At);
            if(rule.Direction<0){
                west79.Add(rule.At);
                pose=new TrackPose(pose.Position,pose.Rotation*Quaternion.Euler(0,180,0));
            }
            var head=SignalOptics34.Build(build,group,pose,surface,source.StudioLenses,
                owned,5.45f,4.25f,true,null,pack79);
            SignalFoundation37.Install(owned,group,surface,rail,rule.At,pose,false,true);
            build.Frame(pose);
            build.Box(SignalOptics34.X,3.54f,-.176f,.74f,.43f,.066f,Paint(0x151F24,Steel));
            build.Flush(group,"Табличка",surface);
            source.StudioSign(group,pose,SignalOptics34.X,3.54f,-.215f,rule.Name,.66f,Color.white);
            head.Set(Aspect.Stop);
            heads.Add(head);
        }
        void Loop79(StudioRun run,RollingStock sourceStock)
        {
            int shift=run.Shift79;
            var path=run.TrackII79;
            for(int d=MeetPlan.LowJoin;d<MeetPlan.HighJoin;d+=100){
                PassingWay.Section(build,path,d,Math.Min(d+100,MeetPlan.HighJoin));
                build.Flush(Group("Разъезд",d+shift+50),"Путь II",surface);
            }
            foreach(float f in new[]{PassingAlignment.LowFrog,PassingAlignment.HighFrog}){
                PassingWay.Crossing(build,path,f);
                build.Flush(Group("Крестовина",(int)f+shift),"Контррельсы",surface);
            }
            low79=new PointBlades(Group("Стрелка № 1",shift+MeetPlan.LowJoin),path,false,surface,owned);
            east79=new PointBlades(Group("Стрелка № 2",shift+MeetPlan.HighJoin),path,true,surface,owned);
            foreach(int d in new[]{MeetPlan.LowJoin+24,MeetPlan.HighJoin-24}){
                PassingWay.Cabinet(build,path,d);
                build.Flush(Group("Стрелочный пост",d+shift),"Шкаф",surface);
            }
            westPath79=s=>run.West79(-s);
            traffic79=new OpposingStock(root,path,sourceStock);
            traffic79.Prepare();
        }
        void Structure(int s,StudioSection part)
        {
            var p=rail.At(s);
            build.Frame(new TrackPose(p.Position,Quaternion.LookRotation(Vector3.ProjectOnPlane(
                p.Rotation*Vector3.forward,Vector3.up))));
            float x=part.Side*13;
            var steel=Paint(0x52636c,Steel);
            var stone=Paint(0x98968D,Stone);
            var trim=Paint(0xE2DAD0,Stone);
            if (part.Object==StudioObject.Bridge)
            {
                // All supports are beyond the contact mast and the dynamic
                // envelope. Deck underside is higher than the 8.25 m pole.
                build.Box(0,10.06f,0,52,.84f,9.5f,stone);
                var paving=Paint(0x56595E,Stone);
                build.Box(0,10.52f,0,52,.09f,8,paving);
                for(int x0=-24;x0<26;x0+=6) build.Box(x0,10.58f,0,3,.04f,.12f,trim);
                for (int side=-1;side<=1;side+=2)
                {
                    build.Box(19*side,4.39f,0,14,10.5f,10,stone);
                    build.Box(0,10.64f,side*4.28f,52,.37f,.46f,trim);
                    build.Box(0,11.38f,side*4.28f,52,.12f,.1f,steel);
                    for (int i=-25;i<=25;i+=2) build.Box(i,11.05f,side*4.28f,.09f,.76f,.09f,steel);
                    for (int z=-3;z<=3;z+=6) build.Box(side*8,4.4f,z,1.25f,10.5f,1.6f,stone);
                    build.Box(0,9.54f,side*3.1f,50,.44f,.56f,steel);
                    // Continue the road into the hills, or across the lake on
                    // piers. Keep the 26 m centre span clear of the wire.
                    float fall=side>0 && part.Land==StudioLand.Lake?.025f:.06f;
                    Vector3 End(float d,float y,float z)=>build.Point(side*(26+d),y-fall*d,z);
                    build.Beam(End(0,10.06f,0),End(160,10.06f,0),9.5f,.84f,stone);
                    build.Beam(End(0,10.52f,0),End(160,10.52f,0),8,.09f,paving);
                    for (int z=-1;z<=1;z+=2)
                    {
                        build.Beam(End(0,10.64f,z*4.28f),End(160,10.64f,z*4.28f),.46f,.37f,trim);
                        build.Beam(End(0,11.38f,z*4.28f),End(160,11.38f,z*4.28f),.1f,.12f,steel);
                        for (int d=2;d<160;d+=4)
                            build.Box(side*(26+d),11.05f-fall*d,z*4.28f,.09f,.76f,.09f,steel);
                        for (int d=20;d<160;d+=20)
                            build.Box(side*(26+d),2.3f-fall*d*.5f,z*3,1.4f,14.8f-fall*d,1.6f,stone);
                    }
                    for (int d=2;d<160;d+=6)
                        build.Beam(End(d-1.5f,10.58f,0),End(d+1.5f,10.58f,0),.12f,.04f,trim);
                }
            }
            else if (part.Object==StudioObject.WaterTower)
            {
                build.Box(x,4,0,4.4f,10,4.4f,Paint(0xA17053,Stone));
                build.Box(x,10.6f,0,6.6f,5.1f,6.6f,Paint(0x994735,Stone));
                for (int j=0;j<5;j++) build.Box(x,13.2f+j*.52f,0,7.3f-j*1.41f,.59f,7.3f-j*1.41f,steel);
                for (int y=0;y<3;y++)
                {
                    build.Box(x,8.36f+2.3f*y,0,6.83f,.22f,6.83f,trim);
                    build.Box(x-part.Side*2.22f,1.65f+y*2.38f,0,.12f,1.51f,.82f,Paint(0x355064,Window));
                }
            }
            else
            {
                build.Box(x,1,0,8,4.2f,11,Paint(0xd0a76e,Stone));
                for(int side=-1;side<=1;side+=2)
                {
                    build.Face(build.Point(x+4.55f*side,3,-6*side),build.Point(x,5.6f,-6*side),
                        build.Point(x,5.6f,6*side),build.Point(x+4.55f*side,3,6*side),steel);
                    build.Triangle(build.Point(x-4*side,3,5.5f*side),build.Point(x+4*side,3,5.5f*side),
                        build.Point(x,5.6f,5.5f*side),Paint(0xBB8648,Stone));
                }
                build.Box(x,5.3f,3,.6f,2.2f,.64f,Paint(0x9F4F39,Stone));
                for(int z=-4;z<=4;z+=4)
                {
                    build.Box(x-part.Side*4.03f,1.21f,z,.18f,1.82f,1.66f,trim);
                    build.Box(x-part.Side*4.13f,1.21f,z,.04f,1.62f,1.46f,Paint(0x344653,Window));
                    build.Box(x-part.Side*4.17f,1.21f,z,.04f,1.68f,.08f,trim);
                }
            }
            build.Flush(Group("Местность",s),"Объект пути",surface);
        }

        static readonly float[] Lanes={-460,-260,-160,-100,-60,-34,-23,-10,-4,4,10,23,31,43,60,92,120,143,169,215,320,460};
        static float Rise(float x,float s,bool lake,float shore)
        {
            float radius=Mathf.Abs(x);
            if (radius<=23) return -.72f;
            float relief=Mathf.Clamp01((radius-23)/225);
            float high=relief*(22+95*Mathf.PerlinNoise(70+x*.008f,125+s*.005f));
            if (lake && x>23 && x<169)
            {
                float edge=Mathf.Clamp01((x-28-7*Mathf.Sin(s*.04f))/10)*Mathf.Clamp01((165-x)/21);
                return Mathf.Lerp(-.72f+high,-3.9f,shore*edge);
            }
            return -.72f+high;
        }
        void Build(Strip strip)
        {
            int at=strip.Start;
            var rootPart=new GameObject("ПК "+at).transform;
            rootPart.SetParent(root,false);
            strip.Root=rootPart;
            bool passing=session79.TrackII79!=null;
            int local79=at-session79.Shift79;
            if(passing&&PassingAlignment.HasFrog(local79))
                TrackWorks.Line(chunk,session79.TrackII79,local79,true,false);
            else TrackWorks.Line(chunk,rail,at,false,false);
            for (int s=at;s<at+100;s+=50)
            {
                var a=rail.At(s); var b=rail.At(s+50);
                float x=Catenary.Stagger(s);
                if(!passing||!Catenary.LoopPost(s-session79.Shift79))
                    Catenary.Support(chunk,a,west79.Contains(s)?-6.1f:-3.45f,x);
                Catenary.Wires(chunk,a.Position+a.Rotation*new Vector3(x,PantographGeometry35.WireHeight,0),
                    b.Position+b.Rotation*new Vector3(-x,PantographGeometry35.WireHeight,0));
            }
            chunk.Flush(rootPart,"Путь и контактная сеть",surface);
            var random=new System.Random(at+17923);
            for(int d=at;d<at+100;d+=10)
            {
                int i=line.SectionAt(d);
                var part=line.Sections[i];
                int local=d-line.Start(i);
                bool lake=part.Land==StudioLand.Lake;
                float Shore(int u)=>Mathf.Clamp01((u-40)/40f)*Mathf.Clamp01((part.Metres-u-200)/48f);
                float shore=Shore(local), next=Shore(local+10);
                var a=rail.At(d); var b=rail.At(d+10);
                var r=a.Rotation*Vector3.right; var q=b.Rotation*Vector3.right;
                Vector3 A(float x)=>a.Position+r*x+Vector3.up*Rise(x,d,lake,shore);
                Vector3 B(float x)=>b.Position+q*x+Vector3.up*Rise(x,d+10,lake,next);
                int row=(d-at)/10;
                strip.Water[row]=lake&&(shore>0||next>0);
                int deck=d-session79.NearestDeck(d);
                strip.Deck[row]=deck>=-200&&deck<30;
                for(int j=0;j<Lanes.Length;j++){
                    if(row==0)strip.Grid[j]=A(Lanes[j]);
                    strip.Grid[(row+1)*Lanes.Length+j]=B(Lanes[j]);
                }
                for (int lane=0;lane<Lanes.Length-1;lane++)
                {
                    float x=Lanes[lane], y=Lanes[lane+1];
                    float dist=Mathf.Abs(x+y)*.5f;
                    int tint=dist<6?0x958565:dist>147?0x4c6050:part.Land==StudioLand.Meadow?0x8B965E:0x687D4E;
                    int lo=row*Lanes.Length+lane,hi=lo+Lanes.Length;
                    chunk.Face(strip.Grid[lo],strip.Grid[hi],strip.Grid[hi+1],strip.Grid[lo+1],Paint(tint,65));
                }
                if (lake && (shore>0 || next>0))
                    chunk.Face(a.Position+r*22-Vector3.up*1.65f,b.Position+q*22-Vector3.up*1.65f,
                        b.Position+q*170-Vector3.up*1.65f,a.Position+r*170-Vector3.up*1.65f,Paint(0x2D7288,Water));
                int trees=part.Land==StudioLand.Meadow?3:12;
                for (int k=0;k<trees;k++)
                {
                    float x=random.Next(2)==0?-1:1;
                    x*=random.Next(10,k<4?30:148);
                    if (x>0 && lake && (shore>0 || next>0) && x>22) continue;
                    if(passing&&x>0&&x<18&&local79+d-at>=MeetPlan.LowJoin-30&&local79+d-at<=MeetPlan.HighJoin+30)continue;
                    bool platform=local<28 || local>part.Metres-208;
                    if (x>0 && x<29 && platform) continue;
                    if (part.Object!=StudioObject.None && Mathf.Abs(local-part.Site)<22 &&
                        (part.Object==StudioObject.Bridge || Mathf.Abs(x)<32)) continue;
                    // Plant into the actual triangular surface of the lane.
                    int j=0;
                    while (x>Lanes[j+1]) j++;
                    float left=Lanes[j], right=Lanes[j+1];
                    float u=(x-left)/(right-left), v=(float)random.NextDouble();
                    Vector3 pos=u<=v?A(left)*(1-v)+B(left)*(v-u)+B(right)*u:
                        A(left)*(1-u)+B(right)*v+A(right)*(u-v);
                    pos-=Vector3.up*.23f;
                    float h=random.Next(7,18);
                    if (flora!=null)
                    {
                        int species=part.Land==StudioLand.Birch?random.Next(3,5):random.Next(0,3);
                        strip.Trees.Add(new Plant(species,pos,h,random.Next(360)));
                    }
                    else SimplePine(pos,h);
                }
            }
            chunk.Flush(rootPart,"Рельеф",surface,false);
            strip.Owned.AddRange(scratch); scratch.Clear();
            if(flora!=null&&strip.Trees.Count>0)Layer81(strip);
        }
        int warmIndex;
        int First79(int offset)=>session79.Vehicle79.Return39?strips.Count-1-offset:offset;
        internal void Rewind()
        {
            warmIndex=0;
            foreach (var strip in strips)
                if (strip.Root && Mathf.Abs(strip.Start-session79.Vehicle79.Position)>1300) Release(strip);
        }
        // Bound initial UI-thread work to one 100 m section per frame.
        // Leave the short station/marker list resident, never all close clips.
        internal float Prepare(bool high)
        {
            int required=Math.Min(strips.Count,high?20:14);
            if (warmIndex<required)
            {
                var strip=strips[First79(warmIndex++)];
                if (!strip.Root) Build(strip);
                Detail(strip,high && Mathf.Abs(strip.Start+50-session79.Vehicle79.Position)<135);
            }
            return Mathf.Clamp01(warmIndex/(float)required);
        }
        void SimplePine(Vector3 point,float h)
        {
            chunk.Beam(point,point+Vector3.up*h*.55f,.34f,.34f,Paint(0x5C4E3A));
            for(int k=0;k<7;k++)
            {
                Vector3 Ring(int n)=>point+new Vector3(Mathf.Cos(n*2*Mathf.PI/7)*.18f,.22f,Mathf.Sin(n*2*Mathf.PI/7)*.18f)*h;
                chunk.Triangle(Ring(k),point+Vector3.up*h,Ring(k+1),Paint(0x335342));
            }
        }
        void Detail(Strip strip,bool wanted)
        {
            if (wanted && !strip.Detail)
            {
                TrackWorks.CloseDetails(chunk,rail,strip.Start);
                strip.Detail=chunk.Flush(strip.Root,"Скрепления",surface,false);
                scratch.Clear();
            }
            else if (!wanted && strip.Detail)
            {
                Object.Destroy(strip.Detail.GetComponent<MeshFilter>().sharedMesh);
                Object.Destroy(strip.Detail.gameObject); strip.Detail=null;
            }
        }
        void Release(Strip strip)
        {
            Detail(strip,false);
            if (strip.Root) Object.Destroy(strip.Root.gameObject);
            strip.Root=null; strip.Canopy81=null; strip.Trees.Clear();
            foreach (var mesh in strip.Owned) Object.Destroy(mesh);
            strip.Owned.Clear();
        }
        readonly List<Vector3> roots81=new List<Vector3>(),axes81=new List<Vector3>();
        readonly List<Vector2> ids81=new List<Vector2>();
        readonly List<int> faces81=new List<int>();
        void Layer81(Strip strip)
        {
            roots81.Clear();axes81.Clear();ids81.Clear();faces81.Clear();
            var box=new Bounds(strip.Trees[0].Base,Vector3.zero);
            foreach(var tree in strip.Trees){
                var m=tree.Matrix;
                var axis=new Vector3(m.m00,m.m20,m.m11);
                VegAsset.Layers81(roots81,axes81,ids81,faces81,tree.Base,axis,tree.Id,strip.Start);
                box.Encapsulate(tree.Base+new Vector3(-1,-.1f,-1)*m.m11);
                box.Encapsulate(tree.Base+new Vector3(1,1.1f,1)*m.m11);
            }
            var mesh=new Mesh{name="Кроны • карта"};
            strip.Owned.Add(mesh);
            mesh.SetVertices(roots81);mesh.SetUVs(0,ids81);mesh.SetUVs(1,axes81);
            mesh.SetTriangles(faces81,0,false);mesh.bounds=box;mesh.UploadMeshData(true);
            var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(strip.Root,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=strip.Canopy81=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=flora.Available81?flora.Crown81:flora.Cards;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.enabled=false;
        }
        bool newTrees81;
        int cooldown81;
        void Forest81(Vector3 eye,bool high)
        {
            newTrees81=flora.Available81;
            var material=newTrees81?flora.Crown81:flora.Cards;
            bool detail=SystemInfo.supportsInstancing&&cooldown81==0&&effect79!=2;
            if(cooldown81>0)cooldown81--;
            float near=high?70:40;
            if(newTrees81)flora.Frame81(eye,near,195,1e12f,Vector4.zero,detail);
            try{
                if(detail){
                    var wood=newTrees81?flora.Timber81:flora.Material;
                    if(!wood.enableInstancing)wood.enableInstancing=true;
                    foreach(var strip in strips){
                        if(!strip.Root||!strip.Root.gameObject.activeSelf)continue;
                        foreach(var tree in strip.Trees){
                            if((tree.Base-eye).sqrMagnitude>=near*near)continue;
                            var batch=batches[tree.Id];
                            batch.Add(tree.Matrix);
                            if(batch.Count>=256)Flush(tree.Id);
                        }
                    }
                    for(int species=0;species<5;species++)Flush(species);
                }
            }catch(Exception e)when(e is InvalidOperationException||e is ArgumentException||e is UnityException){
                foreach(var pending in batches)pending.Clear();
                detail=false;cooldown81=120;
                if(newTrees81)flora.Frame81(eye,near,195,1e12f,Vector4.zero,false);
                Debug.LogWarning("Лес на карте • резерв: "+e.Message);
            }
            // No stock route rear cut or range settings on the user's own
            // line. The strip visibility window remains the sole range limit.
            if(!newTrees81){
                material.SetVector("_NLTreeEye74",new Vector4(eye.x,eye.y,eye.z,1e12f));
                material.SetVector("_NLTreeRear74",Vector4.zero);
                material.SetVector("_NLTreeLod74",new Vector4(detail?near*near:0,38000,0,0));
            }
            foreach(var strip in strips)if(strip.Canopy81&&strip.Root.gameObject.activeSelf){
                if(strip.Canopy81.sharedMaterial!=material)strip.Canopy81.sharedMaterial=material;
                strip.Canopy81.enabled=effect79!=2;
            }
        }
        void Flush(int species)
        {
            var batch=batches[species];
            if (batch.Count==0) return;
            var rp=new RenderParams(newTrees81?flora.Timber81:flora.Material){
                shadowCastingMode=ShadowCastingMode.On,
                receiveShadows=true, lightProbeUsage=LightProbeUsage.Off
            };
            Graphics.RenderMeshInstanced(rp,newTrees81?flora.Models81[species]:flora.Meshes[species,0],0,batch);
            batch.Clear();
        }
        internal void Present(StudioRun run,float position,Vector3 eye,bool high,float blend,int pressure)
        {
            double start=NorthLine.Clock57;
            int far=high?1430:810;
            foreach (var g in groups)
            {
                bool on=Mathf.Abs(g.centre-position)<far+150;
                if (g.root.gameObject.activeSelf!=on) g.root.gameObject.SetActive(on);
            }
            pack79.Update(eye,high,pressure);
            for(int i=0;i<heads.Count;i++){
                var h=run.Blocks79[i];
                heads[i].Animate39(run.Authority79(h),run.Blink79(h),run.Vehicle79.Elapsed);
            }
            NorthLine.world57+=NorthLine.Clock57-start;
            start=NorthLine.Clock57;
            if(traffic79!=null){
                var state=run.Traffic79;
                low79.Set(1-state.WestThrow/(float)MeetPlan.ThrowTicks);
                east79.Set(state.EastThrow/(float)MeetPlan.ThrowTicks);
                if(state.Exited)traffic79.Hide();
                else traffic79.Present(westPath79,-Mathf.Lerp(run.Previous79,state.Arc,blend),eye,high,pressure,true);
            }
            NorthLine.traffic57+=NorthLine.Clock57-start;
            start=NorthLine.Clock57;
            foreach (var strip in strips)
            {
                float delta=strip.Start+50-position;
                if (Mathf.Abs(delta)>far+250) { if (strip.Root) Release(strip); continue; }
                bool resident=Mathf.Abs(delta)<=far+150;
                if (strip.Root && strip.Root.gameObject.activeSelf!=resident) strip.Root.gameObject.SetActive(resident);
                if (!resident) continue;
                if (!strip.Root) Build(strip);
                bool details=high && Mathf.Abs(delta)<(strip.Detail?165:135);
                Detail(strip,details);
            }
            NorthLine.world57+=NorthLine.Clock57-start;
            start=NorthLine.Clock57;
            if(flora!=null)Forest81(eye,high);
            NorthLine.trees57=NorthLine.Clock57-start;
            start=NorthLine.Clock57;
            if(effect79!=1)grass79.Update(rear79,position,eye,JourneyId.Clear,high,pressure);
            NorthLine.grass57=NorthLine.Clock57-start;
        }
        int effect79;
        internal void Probe79(int effect){
            effect79=effect;
            grass79?.Probe57(effect!=1);
        }
        public void Dispose()
        {
            if (root) root.gameObject.SetActive(false);
            foreach (var strip in strips) Release(strip);
            foreach (var mesh in scratch) Object.Destroy(mesh);
            foreach (var mesh in owned) Object.Destroy(mesh);
            traffic79?.Dispose();pack79?.Dispose();grass79?.Dispose();
            flora?.Dispose();
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
