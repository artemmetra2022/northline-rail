using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace RailSim
{
    internal static class WorldVariantChecks
    {
        static IEnumerable<GameObject> Tree(Transform node)
        {
            if(node.gameObject!=null)yield return node.gameObject;
            foreach(var child in node.children)foreach(var o in Tree(child))yield return o;
        }
        static void Check(bool b,string msg){if(!b)throw new InvalidOperationException(msg);}
        internal static List<ulong> Sum(IEnumerable<Mesh> meshes)
        {
            var hashes=new List<ulong>();
            foreach(var m in meshes)for(int i=0;i<m.triangles.Length;i+=3)
            {
                ulong a=14695981039346656037ul;
                void Mix(uint u){unchecked{a^=u;a*=1099511628211ul;}}
                for(int j=0;j<3;j++)
                {
                    int k=m.triangles[i+j];var v=m.positions[k];var n=m.normals[k];var c=m.colors[k];
                    Mix(unchecked((uint)BitConverter.SingleToInt32Bits(v.x)));Mix(unchecked((uint)BitConverter.SingleToInt32Bits(v.y)));Mix(unchecked((uint)BitConverter.SingleToInt32Bits(v.z)));
                    Mix(unchecked((uint)BitConverter.SingleToInt32Bits(n.x)));Mix(unchecked((uint)BitConverter.SingleToInt32Bits(n.y)));Mix(unchecked((uint)BitConverter.SingleToInt32Bits(n.z)));
                    Mix((uint)(c.r|(c.g<<8)|(c.b<<16)|(c.a<<24)));
                }
                hashes.Add(a);
            }
            hashes.Sort();return hashes;
        }
        internal static (List<Mesh> meshes,List<TextMesh> labels) Run(RailRoute route,string coastalDump=null,string meetDump=null)
        {
            int compared=0,removed=0;
            foreach(int d in new[]{1250,1350,1450})foreach(bool verge in new[]{false,true})
            {
                var old=new List<Mesh>();var mixed=new List<Mesh>();var a=new SceneryMesh(old);var b=new SceneryMesh(mixed);var r=new SceneryMesh(mixed,1400);
                if(verge){Countryside.Verge(a,route,d);Countryside.Verge(b,route,d,r);}
                else{Countryside.Section(a,route,d);Countryside.Section(b,route,d,r);}
                var parent=new Transform();a.Flush(parent,"Whole",new Material());b.Flush(parent,"Base",new Material());
                bool reserve=r.HasGeometry;if(reserve)r.Flush(parent,"Reserve",new Material());else Check(d==1250,"unexpected empty original clearing");
                var full=Sum(old);Check(full.SequenceEqual(Sum(mixed)),"variant partition changed original geometry");
                compared+=full.Count;if(reserve)removed+=mixed[1].triangles.Length/3;
            }
            var go=new GameObject("Test world");var world=go.AddComponent<RailWorld>();world.Initialize(route);
            var test39=new GameObject("Range isolated").AddComponent<RailWorld>();test39.Initialize(route);RangeProof39.Test(test39,route);
            var all=Tree(go.transform).ToArray();
            var variant=all.Single(o=>o.name=="Local 703 halt");
            var markers=all.Where(o=>o.name=="Local route marker").ToArray();
            var restore=all.Where(o=>o.name.StartsWith("Optional ")).ToArray();
            var expected=new[]{1250,1350,1450};
            var bindings=restore.Select(o=>{var t=o.transform.parent;while(t!=null&&!t.gameObject.name.StartsWith("Line "))t=t.parent;return t==null?-1:int.Parse(t.gameObject.name.Substring(5));}).ToArray();
            Console.WriteLine("Forest platform foliage partitions: "+string.Join(",",bindings));
            Check(markers.Length==3 && expected.All(d=>bindings.Contains(d)) && bindings.All(d=>expected.Contains(d)) && (world.ReplacementForest?restore.Length==3:restore.Length>=4&&restore.Length<=6),"visibility binding counts");
            foreach(var preset in new[]{true,false})foreach(var service in new[]{JourneyId.Clear,JourneyId.Local703,JourneyId.SignalHold,JourneyId.Local703})
            {
                bool local=service==JourneyId.Local703;
                world.SelectService(service);world.UpdateView(ServicePlan.Halt,preset,false);
                Check(variant.activeInHierarchy==local && markers.All(o=>o.activeSelf==local) && restore.All(o=>o.activeSelf!=local),"wrong route objects at station");
                world.UpdateView(0,preset,false);Check(!variant.activeInHierarchy,"far station should be culled at origin");
            }
            var trip=new Trip(JourneyId.Local703);var state=trip.Snapshot();state.Position=ServicePlan.Halt;state.Elapsed=104;
            Check(Trip.TryRestore(state,out trip),"cannot create station test");world.SelectService(trip.Journey);
            world.UpdateView(ServicePlan.Halt,true,false);world.PassengerBoard(trip,trip.Position);
            var board=all.Select(o=>o.GetComponent<TextMesh>()).SingleOrDefault(t=>t && t.text=="ОТПР.  +02:09");
            Check(board!=null,"missing timetable board");trip.OpenDoors();trip.Step();world.PassengerBoard(trip,trip.Position);
            Check(board.text.StartsWith("ПОСАДКА"),"platform status did not change");
            while(!trip.CanCloseDoors)trip.Step();world.PassengerBoard(trip,trip.Position);Check(board.text=="К ОТПРАВЛЕНИЮ","no departure authority indication");
            trip.CloseDoors();world.PassengerBoard(trip,trip.Position);Check(board.text=="ДВЕРИ ЗАКРЫВАЮТСЯ","no closure indication");
            while(trip.State==RunState.Boarding)trip.Step();world.PassengerBoard(trip,trip.Position);Check(board.text=="РЕЙС ОТПРАВЛЕН","missing departed status");
            // Export an actually generated subset, with a neutral preview implementation of terrain noise.
            world.SelectService(JourneyId.Local703);world.UpdateView(ServicePlan.Halt,true,false);
            var preview=new List<Mesh>();var labels=new List<TextMesh>();
            foreach(var child in go.transform.children)
            {
                string name=child.gameObject.name;
                bool chosen=(name.StartsWith("Line ") && int.TryParse(name.Substring(5),out int start) && start>=1250&&start<=1650)
                    || name==ServicePlan.HaltName || name=="ОП" || name=="50" || name=="100";
                if(!chosen)continue;
                foreach(var obj in Tree(child))
                {
                    if(!obj.activeInHierarchy)continue;
                    var mesh=obj.GetComponent<MeshFilter>();if(mesh!=null && mesh.sharedMesh!=null)preview.Add(mesh.sharedMesh);
                    var label=obj.GetComponent<TextMesh>();if(label!=null)labels.Add(label);
                }
            }
            Console.WriteLine($"PASS: {compared} landscape/grass triangles compared before vs after partition; {removed} reserved triangles excluded on local services (legacy/№703 comparison). Four route selections × two quality profiles, near/far culling and live board phases passed.");
            CapeWorldChecks.Run(world,go,route,coastalDump);
            MeetSceneChecks.Run(world,go,route,meetDump);
            // Exercise the actual world presentation entry, not a separately constructed crew.
            var crew=all.Where(o=>o.name=="Worker - brushing verge"||o.name=="Worker - inspection sheet").ToArray();
            Check(crew.Length==2,"missing integrated fixed two-actor pool");
            foreach(JourneyId id in Enum.GetValues(typeof(JourneyId))){
                world.SelectService(id);world.UpdateView(320,true,false);
                var driver=route.At(315).Position+Vector3.up*3.59f;world.UpdateEnvironment(320,driver,true,0,.05f);
                Check(crew.All(o=>o.activeInHierarchy&&o.GetComponent<MeshFilter>().sharedMesh!=null),"crew not visible on route "+id);
                var posed=crew.Select(o=>o.GetComponent<MeshFilter>().sharedMesh).ToArray();
                world.UpdateEnvironment(320,driver,true,0,0);Check(crew.Select(o=>o.GetComponent<MeshFilter>().sharedMesh).SequenceEqual(posed),"worker animation advanced during pause");
                world.UpdateEnvironment(320,driver+Vector3.right*240,true,0,.1f);Check(crew.All(o=>!o.activeInHierarchy),"unculled crew "+id);
            }
            world.SelectService(JourneyId.Clear);
            Console.WriteLine("PASS actual RailWorld SelectService / UpdateView / UpdateEnvironment: five journeys, two real posed actors visible by S320, same pause poses, true far cull.");

            return(preview,labels);
        }
    }
}
