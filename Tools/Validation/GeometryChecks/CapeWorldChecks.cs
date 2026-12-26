using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace RailSim
{
    internal static class CapeWorldChecks
    {
        static void Test(bool ok,string s){if(!ok)throw new InvalidOperationException("Cape geometry: "+s);}
        static IEnumerable<GameObject> Tree(Transform n)
        {if(n.gameObject!=null)yield return n.gameObject;foreach(var c in n.children)foreach(var o in Tree(c))yield return o;}
        static bool Lens(GameObject root,int at,int index)
        {
            var parent=Tree(root.transform).Single(o=>o.name=="Signal "+at);
            var lenses=Tree(parent.transform).Where(o=>o.name=="Lens").Select(o=>o.GetComponent<MeshRenderer>()).ToArray();
            if(lenses.Length==4){
                var aspect=at==CapePlan.Exit?Aspect.Stop:index==0?Aspect.Clear:(at==CapePlan.Distant||at==Line.Distant)?Aspect.Caution:Aspect.Stop;
                Test(lenses.Count(v=>v.enabled)==1,"one active four-lens aspect "+at);
                return lenses.Single(v=>v.sharedMaterial.name=="Signal optic "+aspect).enabled&&parent.activeInHierarchy;
            }
            Test(lenses.Length==(at==CapePlan.Exit?1:2),"lens count "+at);
            return lenses[index].enabled && parent.activeInHierarchy;
        }
        static void MeasureRails(RailRoute route,GameObject part,int start,ref int rays,ref float worst)
        {
            var mesh=Tree(part.transform).Single(o=>o.name=="Permanent way").GetComponent<MeshFilter>().sharedMesh;
            for(int i=0;i<50;i++)
            {
                int first=i*15*4; // 3 ballast ribbons, then 6 left + 6 right head/web/foot ribbons
                var left=mesh.positions[first+6*4+3];var right=mesh.positions[first+12*4];
                var f=route.At(start+i*2);var axis=f.Rotation*Vector3.right;float gauge=Vector3.Dot(right-left,axis);
                worst=Math.Max(worst,Math.Abs(gauge-1.520f));
                Test(Math.Abs(Vector3.Dot((left+right)*.5f-f.Position,f.Rotation*Vector3.up))<.003f,"rail at wrong elevation");rays++;
            }
        }
        internal static void Run(RailWorld world,GameObject root,RailRoute route,string dump)
        {
            Test(!Tree(root.transform).Any(o=>o.name=="Coastal extension 705"),"legacy built extended world");
            world.SelectService(JourneyId.Clear);world.UpdateView(3050,true,false);
            var portal=Tree(root.transform).Single(o=>o.name=="Legacy end portal");
            Test(portal.activeInHierarchy && Lens(root,Line.Exit,1)&&!Lens(root,Line.Exit,0),"old fixed stop signal/portal");
            world.SelectService(JourneyId.Coast705);world.UpdateView(0,true,false);
            var extension=Tree(root.transform).Single(o=>o.name=="Coastal extension 705");
            Test(extension.activeSelf && !Tree(extension.transform).Any(o=>o.name.StartsWith("Line ")),"eager extended track");
            // Cold resume directly at the far terminal: sections under the nose
            // and all four coaches appear in this very call, even on Standard.
            world.UpdateView(CapePlan.End,false,false);
            var first=Tree(extension.transform).Where(o=>o.name.StartsWith("Line ")).ToArray();
            Test(first.Length<=4 && first.Any(o=>o.name=="Line 5250" && o.activeInHierarchy) &&
                 first.Any(o=>o.name=="Line 5350" && o.activeInHierarchy),"cold resume lacks track under consist");
            world.UpdateView(ServicePlan.Halt,true,false);
            Test(Tree(root.transform).Select(o=>o.GetComponent<TextMesh>()).Any(t=>t && t.gameObject.activeInHierarchy &&
                t.text=="№ 705  ·  СЕВЕРНЫЙ МЫС" && Math.Abs(t.characterSize-.0375f)<.00001f),"long service heading");
            world.UpdateView(3050,true,true);
            Test(!portal.activeSelf && Lens(root,Line.Exit,0)&&!Lens(root,Line.Exit,1),"3050 closed on long route");
            world.UpdateView(3800,true,true);
            Test(Lens(root,CapePlan.Distant,1)&&Lens(root,CapePlan.Signal,1)&&!Lens(root,CapePlan.Signal,0),"red authority not visible");
            world.UpdateView(3800,true,false);Test(Lens(root,CapePlan.Distant,0)&&Lens(root,CapePlan.Signal,0),"green not visible");
            for(int metres=2420;metres<=CapePlan.End+35;metres+=23)world.UpdateView(metres,true,false);
            var extras=Tree(extension.transform).Where(o=>o.name.StartsWith("Line ")).ToDictionary(o=>int.Parse(o.name.Substring(5)));
            Test(extras.Count==24 && extras.Keys.Min()==3650 && extras.Keys.Max()==5950,"incomplete extension");
            float worst=0;int count=0;
            foreach(var pair in extras)
            {
                var chunk=pair.Value;bool track=Tree(chunk.transform).Any(o=>o.name=="Permanent way");
                Test(track==(pair.Key<CapePlan.Exit),"track passes buffer or missing");
                if(track)MeasureRails(route,chunk,pair.Key,ref count,ref worst);
            }
            Test(worst<.0005f && count==900,"rail-gauge continuity: "+worst+" n="+count);
            float length=0,gradePeak=0,minStep=2,maxStep=0;
            for(int s=3000;s<CapePlan.End;s++)
            {
                var a=route.At(s).Position;var b=route.At(s+1).Position;float step=(float)Math.Sqrt((a-b).sqrMagnitude);
                minStep=Math.Min(step,minStep);maxStep=Math.Max(step,maxStep);length+=step;gradePeak=Math.Max(gradePeak,Math.Abs(b.y-a.y));
            }
            Test(Math.Abs(length-2400)<.1f && minStep>.9995f && maxStep<1.0005f && gradePeak>.005 && gradePeak<.0061,"alignment integration");
            var terminal=Tree(extension.transform).Single(o=>o.name==CapePlan.Name);
            world.UpdateView(CapePlan.End,false,false);Test(terminal.activeInHierarchy && Lens(root,CapePlan.Exit,0),"no fixed terminal stop");
            var unique=Tree(extension.transform).Where(o=>o.name=="Line 4850").Count();Test(unique==1,"duplicate streamed chunk");
            foreach(var s in new[]{JourneyId.Clear,JourneyId.SignalHold,JourneyId.Local703})
            {world.SelectService(s);world.UpdateView(3050,true,false);Test(!extension.activeSelf&&portal.activeInHierarchy&&Lens(root,Line.Exit,1),"old world changed after long trip "+s);}
            world.SelectService(JourneyId.Coast705);world.UpdateView(CapePlan.End,true,false);
            var art39=Tree(extension.transform).Count(o=>o.GetComponent<LODGroup>()!=null);Test(art39==2,"Cape extinguisher and supplied first-car board");
            var ren=Tree(extension.transform).Select(o=>o.GetComponent<MeshFilter>()).Where(f=>f!=null).Count();
            var back39=Tree(extension.transform).Where(o=>o.name.StartsWith("Обратный сигнал ")).ToArray();
            Test(back39.Length==3&&new[]{MeetPlan.LowClear,CapePlan.Distant,CapePlan.Signal}.All(m=>back39.Count(o=>o.name=="Обратный сигнал "+m)==1),"three distinct return masts");
            int backwards=0;foreach(var o in back39){var num=Tree(o.transform).Count(child=>child.GetComponent<MeshFilter>()!=null);Test(num==(world.HasStation37?10:4),"return head has wrong mesh count: "+o.name+" "+num);backwards+=num;}
            Test(ren==backwards+(2*art39-1)+24*2+18+1+4+(world.HasStation37?30:8)+Tree(extension.transform).Count(o=>o.name.StartsWith("Passing reserve ")||o.name=="Scanned tide shelves and glacial boulders") && !portal.activeSelf,"reselected coast mesh count "+ren);
            if(dump!=null)
            {
                var meshes=new List<Mesh>();var labels=new List<TextMesh>();
                foreach(var child in extension.transform.children)
                {
                    string n=child.gameObject.name;
                    bool chosen=(n.StartsWith("Line ") && int.TryParse(n.Substring(5),out int start) && start>=5150&&start<=5550) || n==CapePlan.Name || n=="ОП" || n=="Signal "+CapePlan.Exit;
                    if(!chosen)continue;
                    foreach(var o in Tree(child))
                    {
                        if(!o.activeInHierarchy)continue;
                        var m=o.GetComponent<MeshFilter>();var r=o.GetComponent<MeshRenderer>();
                        if(m!=null && r!=null && r.enabled)meshes.Add(m.sharedMesh);
                        var t=o.GetComponent<TextMesh>();if(t!=null)labels.Add(t);
                    }
                }
                HaltChecks.Dump(dump,meshes,labels,route,5150);
            }
            Console.WriteLine($"PASS: full 2.4 km extension integrated {length:F3} m; {count} new physical rail-gauge samples, worst {worst*1000:F3} mm; 24 streamed terrain chunks, 18 new way chunks, final buffer and route-specific portal/signals.");
        }
    }
}
