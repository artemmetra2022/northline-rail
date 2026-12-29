using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim
{
    // All dimensions below in millimetres. One desk follows the active section.
    internal sealed class Vl85Desk54
    {
        static readonly Vector3 Centre=new Vector3(.431f,1.284f,.698f);
        static readonly Quaternion Tilt=Quaternion.Euler(6,-19,0);
        static Vector3 Face(float x,float y,float z)=>Centre+Tilt*new Vector3(x,y,z)*.001f;
        internal static Vector3 RB=>Face(69,-91,-20);
        readonly List<Mesh> owned=new List<Mesh>();
        readonly Material metal=new Material(Resources.Load<Shader>("Corridor"));
        readonly Material print=new Material(Resources.Load<Shader>("StationType"));
        readonly Material light=new Material(Resources.Load<Shader>("StationType"));
        readonly Mesh ink=new Mesh(),led=new Mesh();
        readonly List<Vector3> points=new List<Vector3>();
        readonly List<int> indices=new List<int>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color> colors=new List<Color>();
        readonly List<(string text,Vector3 centre,Quaternion rot,float size,Color color)> labels=
            new List<(string,Vector3,Quaternion,float,Color)>();
        static readonly Color Ivory=new Color(.8f,.78f,.63f),Black=new Color(.015f,.014f,.012f);
        static readonly Color Green=new Color(.09f,1,.28f),Amber=new Color(1,.52f,.025f),Red=new Color(1,.045f,.012f);
        bool dirty=true;
        static Color32 Paint(int rgb)=>SceneryMesh.Paint(rgb,SceneryMesh.Steel);
        const int Iron=0x343e42,Seal=0x15191a,Nickel=0x9ca5a1;
        internal Vl85Desk54(Transform parent)
        {
            var body=new SceneryMesh(owned,5000);
            body.Frame(new TrackPose(Centre,Tilt));
            void Box(float x,float y,float z,float w,float h,float d,int rgb)=>
                body.Box(x*.001f,y*.001f,z*.001f,w*.001f,h*.001f,d*.001f,Paint(rgb));
            void Mark(string text,float x,float y,float height,float z=-6)=>
                labels.Add((text,Face(x,y,z),Tilt,height,Ivory));
            // Die-cast case, folded visor, rubber gasket, mounting ears and feet.
            Box(0,0,45,218,254,86,Iron);
            Box(0,0,0,214,250,6,Seal);
            Box(0,0,-3,207,244,4,0x293133);
            Box(0,124,-13,218,6,32,Iron);
            Box(0,22,-5,166,158,1,0x0d1516);
            for(int side=-1;side<=1;side+=2){
                Box(side*106,91,-10,5,64,23,Iron);
                Box(side*80,-133,48,9,37,48,Iron);

                for(int j=-1;j<=1;j++){
                    Box(side*96,j*112,-6,7,7,3,Nickel);
                    Box(side*96,j*112,-8,5,1,1,Seal);
                }
                for(int j=0;j<9;j++)Box(side*109,75-j*10,50,2,4,48,Seal);
            }
            Mark("БИЛ-У",-51,111,12);Mark("КЛУБ-У",49,111,10);
            Mark("КМ/Ч",9,12,7);Mark("ЦЕЛЬ",-50,-29,7);Mark("ДО ЦЕЛИ   М",36,-29,7);
            Mark("ЭПК",-68,-77,8);Mark("РБ",69,-64,9);
            Box(69,-91,-9,45,32,8,Seal);Box(69,-91,-16,38,25,7,0xb6492f);
            for(int i=0;i<5;i++)Box(55+7*i,-91,-20,2,18,1,0xe68355);
            Mark("П",-69,-105,9);Mark("М",-46,-105,9);Mark("А",-23,-105,9);
            Mark("РЕЖИМ",-45,-91,7);
            // Speed scale 0..160, aligned to the two moving LED markers.
            for(int i=0;i<=8;i++){
                var v=Arc(i*10);
                Mark((i*20).ToString(),9+v.x*49,42+v.y*49,6);
            }
            string[] codes={"Б","З","Ж","КЖ","К"};
            for(int i=0;i<5;i++)Mark(codes[i],-71,84-19*i,8);
            Dials(body);
            body.Flush(parent,"ВЛ85 • арматура и БИЛ-У",metal,false);
            Attach(parent,"Гравировка",ink,print);
            Attach(parent,"КЛУБ-У • индикация",led,light);
            Font.textureRebuilt+=Invalidate;
            Lettering();
            BuildLights();
        }

        void Dials(SceneryMesh body)
        {
            body.Frame(new TrackPose(Vector3.zero,Quaternion.identity));
            body.Box(.431f,1.138f,.747f,.216f,.014f,.132f,Paint(Seal));
            string[] titles={"КВ","А","А","ПОЗ","ТЦ","ГР","ТМ","УР","КМ/Ч"};
            int[] top={30,600,1200,33,10,16,10,10,150};
            for(int i=0;i<9;i++){
                var pivot=CabCatalogue38.Pivot("Gauge"+i);
                bool square=i<4,speed=i==8;
                float angle=square?64.17f:130.06f;
                int steps=square?3:speed?5:4;
                float r=square?42:speed?48:29;
                void Dial(string s,float x,float y,float size)=>
                    labels.Add((s,pivot+new Vector3(x,y,1.65f)*.001f,Quaternion.identity,size,Black));
                for(int n=0;n<=steps;n++){
                    float a=Mathf.Deg2Rad*Mathf.Lerp(-angle,angle,(float)n/steps);
                    Dial((top[i]*n/(float)steps).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture),
                         Mathf.Sin(a)*r,Mathf.Cos(a)*r,speed?9:square?7:6);
                }
                Dial(titles[i],0,square?17:-14,8);
            }
            body.Frame(new TrackPose(Vector3.zero,Quaternion.identity));
            string[] annunciators={"ТП I","ТП II","ТЯГА","ТЦ","ЭПК","ЭКСТР"};
            for(int i=0;i<6;i++){
                var p=new Vector3(.3042f+.054f*i,1.079f,.728f);
                body.Box(p.x,p.y,p.z,.042f,.012f,.006f,Paint(Seal));
                labels.Add((annunciators[i],p-Vector3.forward*.0035f,Quaternion.identity,8,Ivory));
            }
            // Captive screws between the gauge bezels.
            for(int i=0;i<3;i++)for(int j=0;j<3;j++){
                float x=.8f+.17f*i,y=.891f+j*.106f;
                body.Box(x,y,.734f,.009f,.009f,.012f,Paint(Nickel));
                body.Box(x,y,.7275f,.006f,.0015f,.001f,Paint(Seal));
            }
            // Engraved strips on the horizontal switch bank.
            string[] keys={"PantoB","PantoA","Wiper","Light","Horn"};
            string[] names={"ТП II","ТП I","ЩЁТКИ","ФАРЫ","ТИФОН"};
            for(int i=0;i<keys.Length;i++){
                var p=CabCatalogue38.Pivot(keys[i]);
                var q=new Vector3(p.x,.855f,p.z-.032f);
                body.Box(q.x,q.y,q.z,.042f,.004f,.014f,Paint(Seal));
                labels.Add((names[i],q+Vector3.up*.0025f,Quaternion.Euler(90,0,0),7,Ivory));
            }
        }

        void Attach(Transform parent,string name,Mesh mesh,Material mat)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;owned.Add(mesh);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
        {
            int k=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            for(int i=0;i<4;i++)colors.Add(color);
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);
            indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }
        void Finish(Mesh mesh)
        {
            mesh.Clear();mesh.SetVertices(points);mesh.SetColors(colors);
            if(uv.Count>0)mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            points.Clear();colors.Clear();uv.Clear();indices.Clear();
        }
        void Invalidate(Font font){if(font==Art.Font)dirty=true;}
        void Lettering()
        {
            const int size=40;
            var font=Art.Font;
            font.RequestCharactersInTexture("0123456789. -IАБВГДЕЁЖЗИКЛМНОПРСТУФЦЧЩЫЬЭЯ",size);
            print.mainTexture=font.material.mainTexture;
            foreach(var l in labels){
                float scale=l.size*.001f/size;
                int width=0;
                foreach(char ch in l.text)if(font.GetCharacterInfo(ch,out var glyph,size))width+=glyph.advance;
                float x=-width*.5f;
                foreach(char ch in l.text){
                    if(!font.GetCharacterInfo(ch,out var g,size))continue;
                    Vector3 At(float u,float v)=>l.centre+l.rot*new Vector3(x+u,v-size*.35f,0)*scale;
                    Quad(At(g.minX,g.minY),At(g.minX,g.maxY),At(g.maxX,g.maxY),At(g.maxX,g.minY),l.color);
                    uv.Add(g.uvBottomLeft);uv.Add(g.uvTopLeft);uv.Add(g.uvTopRight);uv.Add(g.uvBottomRight);
                    x+=g.advance;
                }
            }
            Finish(ink);dirty=false;
        }

        static Vector2 Arc(int n)
        {
            float a=(n-40)*3.25f*Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a),Mathf.Cos(a));
        }
        static readonly int[] masks={63,6,91,79,102,109,125,7,127,111};
        static readonly Color Off=new Color(.009f,.016f,.015f);
        Color[] pixels;
        int actual,limit,target,distance,scale,signals,warning,mode,bank;
        void BuildLights()
        {
            int Tile(float x,float y,float w,float h){
                int first=points.Count;
                Quad(Face(x-w/2,y-h/2,-7),Face(x-w/2,y+h/2,-7),
                     Face(x+w/2,y+h/2,-7),Face(x+w/2,y-h/2,-7),Off);
                return first;
            }
            int Digits(float cx,float y,int count,float s){
                int first=points.Count;
                for(int i=0;i<count;i++){
                    float x=cx+(i-(count-1)*.5f)*14*s;
                    Tile(x,y+9*s,8*s,2*s);
                    Tile(x+5*s,y+4.5f*s,2*s,7*s);Tile(x+5*s,y-4.5f*s,2*s,7*s);
                    Tile(x,y-9*s,8*s,2*s);
                    Tile(x-5*s,y-4.5f*s,2*s,7*s);Tile(x-5*s,y+4.5f*s,2*s,7*s);
                    Tile(x,y,8*s,2*s);
                }
                return first;
            }
            actual=Digits(9,56,3,1.35f);limit=Digits(9,29,3,1);
            target=Digits(-50,-45,3,.8f);distance=Digits(36,-45,5,.8f);
            scale=points.Count;
            for(int i=0;i<=80;i++){
                var v=Arc(i);
                Tile(9+v.x*40,42+v.y*40,i%5==0?2:1.35f,i%5==0?2:1.35f);
            }
            signals=points.Count;
            for(int i=0;i<5;i++)Tile(-54,84-i*19,14,10);
            warning=Tile(69,-78,29,4);
            Tile(-46,-77,17,7);
            mode=points.Count;
            for(int i=0;i<3;i++)Tile(-59+i*23,-105,6,6);
            bank=points.Count;
            for(int i=0;i<6;i++){
                var centre=new Vector3(.3042f+.054f*i,1.1063f,.7255f);
                Vector3 Edge(int n)=>centre+.0105f*new Vector3(Mathf.Sin(n*Mathf.PI/6),Mathf.Cos(n*Mathf.PI/6),0);
                for(int j=0;j<12;j+=2)Quad(centre,Edge(j),Edge(j+1),Edge(j+2),Off);
            }
            pixels=colors.ToArray();
            Finish(led);
        }
        bool changed;
        void Set(int index,Color value)
        {
            if(pixels[index]==value)return;
            changed=true;
            for(int i=0;i<4;i++)pixels[index+i]=value;
        }
        void Number(int first,int count,int value,Color color)
        {
            for(int i=count-1;i>=0;i--){
                int mask=value<0?64:masks[value%10];
                for(int j=0;j<7;j++)Set(first+4*(7*i+j),(mask&(1<<j))!=0?color:Off);
                if(value>=0)value/=10;
            }
        }
        internal void Refresh(Klub53 k,FleetDrive35 run)
        {
            if(dirty)Lettering();
            void Lamp(int i,bool lit,Color color){
                for(int j=0;j<6;j++)Set(bank+24*i+4*j,lit?color:new Color(.055f,.008f,.004f));
            }
            Lamp(0,run.ContactA,Green);Lamp(1,run.ContactB,Green);
            Lamp(2,run.EffectiveTraction>0,Green);
            Lamp(3,Mathf.Max(run.BrakeCylinder,run.AuxCylinder38)>.05f,Amber);
            Lamp(4,k.Holding,Red);Lamp(5,run.Emergency,Red);
            bool on=k.Active;
            Number(actual,3,k.Actual,!on?Off:k.Exceed?Red:Green);
            Number(limit,3,k.Allowed,on?Red:Off);
            Number(target,3,k.Target,on?Amber:Off);
            Number(distance,5,k.Remaining>99999?-1:k.Remaining,on?Green:Off);
            int lamp=!k.HasSignal?0:k.Code==Aspect.Clear?1:k.Code==Aspect.Caution?2:k.Holding?4:3;
            for(int i=0;i<5;i++)Set(signals+4*i,!on||lamp!=i?Off:i==0?Ivory:i==1?Green:i==2?Amber:Red);
            for(int i=0;i<=80;i++){
                Color c=i==k.Allowed/2?Red:i<=k.Actual/2?Green:i%5==0?Ivory*.32f:Off;
                Set(scale+4*i,on?c:Off);
            }
            Set(warning,on&&k.Prompt>0&&k.Prompt%40<20?Amber:Off);
            Set(warning+4,!on?Off:k.Holding?Red:k.Exceed?Amber:Green);
            for(int i=0;i<3;i++)Set(mode+4*i,on&&i==(k.Auto?2:k.Shunt?1:0)?Green:Off);
            if(changed){led.colors=pixels;changed=false;}
        }
        internal void Dispose()
        {
            Font.textureRebuilt-=Invalidate;
            foreach(var mesh in owned)Object.Destroy(mesh);
            Object.Destroy(metal);Object.Destroy(print);Object.Destroy(light);
        }
    }
}
