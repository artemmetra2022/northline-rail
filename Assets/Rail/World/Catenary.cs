using System.IO;
using UnityEngine;

namespace RailSim
{
    // Geometry from the simulator modules, combined into the existing visibility chunks.
    internal static class Catenary
    {
        sealed class Module
        {
            readonly Vector3[] points, normals;
            readonly Color32[] colours;
            readonly int[] indices;

            internal Module(BinaryReader input, bool stationHangers=false)
            {
                int count=input.ReadInt32();
                indices=new int[input.ReadInt32()];
                points=new Vector3[count];
                normals=new Vector3[count];
                colours=new Color32[count];
                for(int i=0;i<count;i++)
                {
                    var p=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                    // Move the inner two suspension points from ±2.95 m to ±2.32 m.
                    if(stationHangers)p.x-=Mathf.Sign(p.x)*.63f;
                    points[i]=p;
                    normals[i]=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                    colours[i]=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),input.ReadByte());
                }
                for(int i=0;i<indices.Length;i++)indices[i]=input.ReadUInt16();
            }

            // Extract one independent suspension from the station pair once.
            internal Module(Module pair)
            {
                var map=new int[pair.points.Length];
                int count=0;
                for(int i=0;i<map.Length;i++)map[i]=pair.points[i].x>0 ? count++ : -1;
                points=new Vector3[count];
                normals=new Vector3[count];
                colours=new Color32[count];
                for(int i=0;i<map.Length;i++)
                {
                    int j=map[i];
                    if(j<0)continue;
                    points[j]=pair.points[i]-Vector3.right*2.32f;
                    normals[j]=pair.normals[i];
                    colours[j]=pair.colours[i];
                }
                var triangles=new System.Collections.Generic.List<int>();
                for(int i=0;i<pair.indices.Length;i+=3)
                {
                    if(map[pair.indices[i]]<0)continue;
                    for(int j=0;j<3;j++)triangles.Add(map[pair.indices[i+j]]);
                }
                indices=triangles.ToArray();
            }

            internal void MarkWire()
            {
                for(int i=0;i<colours.Length;i++)colours[i].a=149;
            }

            internal void Place(SceneryMesh mesh,Matrix4x4 transform,float spanDelta=0) =>
                mesh.AppendModule(points,normals,colours,indices,transform,spanDelta);
        }

        static readonly Module Pole, Plus, Minus, Span, Portal, Hangers, Drop;
        static Catenary()
        {
            var asset=Resources.Load<TextAsset>("Catenary");
            if(!asset)throw new InvalidDataException("Missing Catenary.bytes");
            using var input=new BinaryReader(new MemoryStream(asset.bytes,false));
            if(input.ReadUInt32()!=0x31544143)throw new InvalidDataException("Invalid catenary format");
            Pole=new Module(input);
            Plus=new Module(input);
            Minus=new Module(input);
            Span=new Module(input);
            // Reserve a steel finish for the suspension wires only, never rail heads.
            Span.MarkWire();
            Portal=new Module(input);
            Hangers=new Module(input,true);
            Drop=new Module(Hangers);
        }

        internal static float Stagger(int d) => d%100==0 ? .21f : -.21f;

        internal static void Wires(SceneryMesh mesh,Vector3 start,Vector3 end)
        {
            // The collector uses the same straight chord and 11 mm contact radius.
            Vector3 chord=end-start;
            var rotation=Quaternion.LookRotation(chord,Vector3.up);
            Span.Place(mesh,Matrix4x4.TRS(start,rotation,new Vector3(1,1,chord.magnitude/50f)));
        }

        internal static void Support(SceneryMesh mesh,TrackPose frame,float post,float contact)
        {
            // Rotate the complete assembly on the left side to preserve triangle winding.
            bool left=post<0;
            var rotation=left ? frame.Rotation*Quaternion.Euler(0,180,0) : frame.Rotation;
            var axis=rotation*Vector3.right;
            float distance=Mathf.Abs(post);
            float target=left ? -contact : contact;
            float source=target>=0 ? .30f : -.30f;
            if(mesh.lowWire61){
                mesh.Frame(frame);
                var steel=SceneryMesh.Paint(0x696C69,SceneryMesh.Steel);
                mesh.Box(post,3.8f,0,.25f,8.9f,.25f,SceneryMesh.Paint(0x858681,SceneryMesh.Stone));
                mesh.Box((post+contact)*.5f,7.37f,0,Mathf.Abs(post-contact)+.22f,.095f,.095f,steel);
                mesh.Box(contact,6.74f,0,.055f,1.28f,.055f,steel);
                return;
            }
            Pole.Place(mesh,Matrix4x4.TRS(frame.Position+axis*(distance-3.5f),rotation,Vector3.one));
            // Fit only the arm between the anchor and the wire, leaving the mast at its true width.
            float scale=(distance-target)/(3.5f-source);
            var origin=frame.Position+axis*(distance-3.5f*scale);
            (target>=0 ? Plus : Minus).Place(mesh,Matrix4x4.TRS(origin,rotation,new Vector3(scale,1,1)));
            mesh.Frame(frame);
            mesh.Box(post,-.76f,0,.68f,.54f,.68f,SceneryMesh.Paint(0x747470,SceneryMesh.Stone));
        }

        internal static void Twin(SceneryMesh mesh,TrackPose frame,float left,float right,
            Vector3 first,Vector3 second)
        {
            mesh.Frame(frame);
            var axis=frame.Rotation*Vector3.right;
            var up=frame.Rotation*Vector3.up;
            var centre=mesh.Point((left+right)*.5f,0);
            Portal.Place(mesh,Matrix4x4.TRS(centre,frame.Rotation,Vector3.one),(right-left)*.5f-12.4f);
            var concrete=SceneryMesh.Paint(0x747470,SceneryMesh.Stone);
            mesh.Box(left,-.72f,0,.72f,.72f,.72f,concrete);
            mesh.Box(right,-.72f,0,.72f,.72f,.72f,concrete);

            void Hang(Vector3 contact,bool flip)
            {
                var origin=contact-up*PantographGeometry35.WireHeight;
                var rotation=flip ? frame.Rotation*Quaternion.Euler(0,180,0) : frame.Rotation;
                Drop.Place(mesh,Matrix4x4.TRS(origin,rotation,Vector3.one));
                // Equal chainages on curved tracks can be offset along the track.
                var top=origin+up*7.77f;
                var anchor=mesh.Point(Vector3.Dot(contact-frame.Position,axis),7.77f);
                if((top-anchor).sqrMagnitude>.0001f)
                {
                    var steel=SceneryMesh.Paint(0x899397,SceneryMesh.Steel);
                    mesh.Beam(anchor,top,.12f,.13f,steel);
                    var arm=axis*(flip ? 1.30f : -1.30f);
                    mesh.Beam(anchor+arm,top+arm,.12f,.13f,steel);
                }
            }
            float gap=Vector3.Dot(second-first,axis);
            // Turn arms outwards near the switch and share one at the common toe.
            bool flip=(gap>0) != (Mathf.Abs(gap)<2.9f);
            Hang(first,flip);
            if((second-first).sqrMagnitude>.25f*.25f)Hang(second,!flip);
        }

        internal static Vector3 OakWire76(RailRoute route,int d){
            var p=route.At(d);
            return p.Position+p.Rotation*new Vector3(Dispatch76.Lateral(d)+Stagger(d),PantographGeometry35.WireHeight,0);
        }
        internal static bool LoopPost(int d)=>d>MeetPlan.LowJoin&&d<MeetPlan.HighJoin;

        internal static void Main(SceneryMesh mesh, RailRoute route,int d)
        {
            const float height=PantographGeometry35.WireHeight;
            var a=route.At(d);
            var b=route.At(d+50);
            float x=Stagger(d);
            if(d>=-300 && d<=100)
            {
                var right=a.Rotation*Vector3.right;
                Portal.Place(mesh,Matrix4x4.TRS(a.Position-right*2.75f,a.Rotation,Vector3.one));
                Hangers.Place(mesh,Matrix4x4.TRS(a.Position+right*(RailWorld.Side37*.5f+x),a.Rotation,Vector3.one));
                mesh.Frame(a);
                foreach(float post in new[]{-15.15f,9.65f})
                    mesh.Box(post,-.72f,0,.72f,.72f,.72f,SceneryMesh.Paint(0x747470,SceneryMesh.Stone));
            }
            else if(route.Branch45&&d>=9500&&d<=10100){
                Vector3 Contact(int at,int road){
                    var f=route.At(at);
                    return f.Position+f.Rotation*new Vector3(FirYard77.Wire(at,road),height,0);
                }
                var second=Contact(d,2);
                var third=Contact(d,3);
                if(d>=9850){
                    // End the portal between I and II, not in the passenger
                    // platform or the station clock. Cantilever over I only.
                    Twin(mesh,a,-13.52f,-2.65f,second,third);
                    mesh.Frame(a);
                    var steel=SceneryMesh.Paint(0x899397,SceneryMesh.Steel);
                    mesh.Box(-.52f,7.77f,0,4.48f,.15f,.15f,steel);
                    mesh.Beam(mesh.Point(-2.65f,6.67f),mesh.Point(-1.1f,7.77f),.085f,.085f,steel);
                    Drop.Place(mesh,Matrix4x4.TRS(Contact(d,1)-a.Rotation*Vector3.up*height,a.Rotation,Vector3.one));
                }else{
                    Twin(mesh,a,-13.52f,3.55f,Contact(d,1),second);
                    if(d>=9650&&(third-second).sqrMagnitude>.0625f)
                        Drop.Place(mesh,Matrix4x4.TRS(third-a.Rotation*Vector3.up*height,
                            a.Rotation*Quaternion.Euler(0,180,0),Vector3.one));
                }
                if(d<10100)Wires(mesh,second,Contact(d+50,2));
                if(d>=9650&&d<10100)Wires(mesh,third,Contact(d+50,3));
            }
            else if(route.Branch45&&d>=8500&&d<=9100){
                // Portal posts clear of the centreline and both running tracks.
                var second=OakWire76(route,d);
                Twin(mesh,a,-8.75f,3.45f,a.Position+a.Rotation*new Vector3(x,height,0),second);
                if(d<9100)Wires(mesh,second,OakWire76(route,d+50));
            }
            else if(route.Branch45&&Tunnel49.Inside(d))Tunnel49.Support(mesh,a,x);
            else if(!LoopPost(d)){
                // Outer right on the approaches, middle of the 5.30 m gap
                // at each station. No pole in a platform or a siding throat.
                float post=d<Junction45.ExtensionStart?-3.45f:Junction45.NearSite(d,0)?-2.65f:3.45f;
                if(d>=SortPlan78.West&&d<=3300||d>=5050&&d<=SortPlan78.East)post=3.45f;
                Support(mesh,a,post,x);
            }
            Wires(mesh,a.Position+a.Rotation*new Vector3(x,height,0),
                b.Position+b.Rotation*new Vector3(-x,height,0));
        }
    }
}
