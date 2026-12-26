using System;using System.Linq;using System.IO;using System.Collections.Generic;using System.Reflection;using UnityEngine;using UnityEngine.UI;
namespace RailSim{
 // Rendering/sound/stock boundary only. The real cab and its indicator state and journey execute.
 internal static class Extinguisher39{internal static Transform Put(Transform p,Vector3 v,Quaternion q,float height=.64f)=>p;}
 public sealed partial class NorthLine{internal void CabWhistle39(){}}
 internal sealed partial class FleetHost35{internal void CabWhistle39(){}}
 internal static partial class ProofR4{
 static IEnumerable<Text> Texts39(DriverCab c)=>Tree(c.transform).Select(t=>t.GetComponent<Text>()).Where(t=>t!=null);
 static Text Field39<T>(T o,string name)=>(Text)typeof(T).GetField(name,flags).GetValue(o);
 static int Lit39(FleetHost35 h){
     var nodes=Tree(h.RigProof.CabTransform38).Where(t=>t.name.StartsWith("Lamp",StringComparison.Ordinal)).ToArray();
     Q(nodes.Length==5,"actual 5 optical meshes");var live=nodes.Where(t=>{var b=t.GetComponent<MeshRenderer>().block;
       var em=b.colorProps["_EmissionColor"];return em.r+em.g+em.b>.01f;}).ToArray();
     Q(live.Length==1,"one emitted lens");return int.Parse(live[0].name.Substring(4));
 }
 static int Expected39(Aspect x)=>x==Aspect.Clear?0:x==Aspect.Caution?1:3;
 static string CabinDirection39(DriverCab c)=>Texts39(c).Select(t=>t.text).First(s=>s=="РЕВЕРС +"||s=="РЕВЕРС −");
 static int[] direct39=new int[5],back39=new int[5];
 static int returns39,modernRanges39,legacyPanel39,restrict39,opp39,exact3300;
 static void RunCab39(string work,bool freight,bool modern){
     PlayerPrefs.SetInt(DriverCab.Cab39ChoiceKey,modern?1:0);Application.persistentDataPath=work;Directory.CreateDirectory(work);
     var cab=new GameObject("cab").AddComponent<DriverCab>();cab.Initialize();
     var cam=new GameObject("cam").AddComponent<Camera>();cam.pixelHeight=Screen.height;
     var host=new GameObject("depot").AddComponent<FleetHost35>();var owner=new NorthLine{cab=cab,eye=cam};
     host.Bind(owner,new RailRoute(),new RailWorld(),new GameObject("EP20").AddComponent<RollingStock>(),cab,cam,new GameObject("audio").AddComponent<RailAudio>());host.OpenHub();
     var p=host.CanvasProof;Tap(p,"Наблюдать",freight?0:1);var r=host.Run;
     for(int leg=0;leg<2;leg++){
       int sign=leg==0?1:-1;Q(r.Direction==sign&&r.CabSign39==sign,"route position vs active cab");
       if(freight){
         r.SetObserver39(false);foreach(int local in new[]{-1,0,1}){r.SetReverser(sign*local);host.PresentProof();
           int live=Lit39(host);Q(live==(local<0?4:Expected39(host.NextSignalR4(out _))),"cab-relative departure white; cab II is not a permanent white flag");opp39++;}
         r.SetObserver39(true);
       }
       int ticks=0,checks=0;
       while(!r.Finished&&ticks++<150000){
         host.FixedProof();if(r.Finished)break;if(ticks%97!=0&&!(leg==1&&!freight&&!modern&&Math.Abs(r.Position-3300)<.3f))continue;host.PresentProof();p.Refresh();checks++;
         if(!freight){
           int localMeters=Mathf.RoundToInt(Mathf.Max(0,(r.Target-r.Position)*sign));
           if(modern){var expected="ЦЕЛЬ   "+localMeters+" м";Q(Texts39(cab).Count(t=>t.text==expected)==1,"actual new cab missing station distance "+expected+" at "+r.Position);modernRanges39++;}
           else{
             Q(CabinDirection39(cab)==(r.Direction*sign>0?"РЕВЕРС +":"РЕВЕРС −"),"legacy fleet key");legacyPanel39++;
             host.NextTargetR4(out float range,out int limit);
             Q(Field39(cab,"remaining").text==Mathf.RoundToInt(range)+" м","old cab distance label");
             Q(Field39(cab,"target30").text==(limit==0?"СТОП":limit.ToString()),"old cab target label");
             if(leg==1&&r.Direction==-1){
               float nearest=r.Position-r.Target;int wanted=0;
               for(int i=1;i<CapePlan.Mark.Length;i++){
                 float mark=CapePlan.Mark[i],d=r.Position-mark;if(d<=0||d>=nearest)continue;int enter=CapePlan.Limit(mark-.1f),leave=CapePlan.Limit(mark+.1f);
                 if(enter<leave){nearest=d;wanted=enter;}
               }
               Q(Math.Abs(range-Math.Max(0,nearest))<.002&&limit==wanted,"return upcoming target under decreasing chainage");
               if(wanted>0)restrict39++;if(Math.Abs(r.Position-3300)<.3f){Q(limit==40&&Math.Abs(range-140)<.3f,"A: 3300 -> 3160, 40 in 140m, not next 3000 stop");exact3300++;}
             }
           }
         }else{
           float pos=r.Position;float nose=sign>0?FleetProfile36.Front(true,pos):FleetProfile36.Tail(true,pos);
           int m=GameBlock39.Next(nose,sign,true);
           var real=m==int.MinValue?Aspect.Stop:GameBlock39.Head(m,sign,true,Aspect.Clear,FleetProfile36.Tail(true,pos),FleetProfile36.Front(true,pos),false,false,0,0);
           Q(host.NextSignalR4(out _)==real,"source aspect disagreed with physical block");
           int travel=r.Stopped?r.Direction:Math.Sign(r.Speed);
           int expected=sign*travel<0?4:Expected39(real);
           Q(Lit39(host)==expected,"actual VL85 lamp vs next block/cab-local movement");(leg==0?direct39:back39)[expected]++;
         }
       }
       Q(r.Complete&&checks>100,"completed leg samples");if(leg==0){Tap(p,"Сменить кабину");Q(r.Return39&&host.Page==FleetPage35.Driving,"terminal turnaround");returns39++;}
     }
 }
 static int Legacy39(){
    int tested=0;PlayerPrefs.SetInt(DriverCab.Cab39ChoiceKey,0);
    foreach(var id in Enum.GetValues(typeof(JourneyId)).Cast<JourneyId>()){
       var t=new Trip(id);t.SetObserver39(true);var cab=new GameObject("legacy").AddComponent<DriverCab>();cab.Initialize();
       for(int leg=0;leg<2;leg++){
         for(int tick=0;!t.Finished&&tick<130000;tick++){
           t.Step();if(t.Finished||tick%137!=0)continue;cab.AdvancePanel(t,Trip.StepSeconds);Q(CabinDirection39(cab)==(t.LocalGear39>0?"РЕВЕРС +":"РЕВЕРС −"),"legacy physical direction caption "+id);tested++;
           if(t.ToGoal>500){Q(t.ToGoal*(t.Return39?-1:1)==CapePlan.MarkOf(t.Goal)-t.Position,"signed legacy mark");}
         }Q(t.State==RunState.Complete,"legacy route complete");if(leg==0)Q(t.Turn39(),"legacy turn");
       }
    }return tested;
 }
 public static void Main(string[] args){
  proofOut=args[0];Screen.width=2750;Screen.height=1260;Screen.safeArea=new Rect(89,40,2611,1220);
  RunCab39(Path.Combine(args[1],"legacy"),false,false);RunCab39(Path.Combine(args[1],"modern"),false,true);RunCab39(Path.Combine(args[1],"freight"),true,false);
  int oldTicks=Legacy39();Q(back39[0]>0&&back39[3]>0&&direct39[0]>0&&direct39[3]>0&&restrict39>0&&exact3300>0,"return coverage");
  Console.WriteLine("PASS actual signed cab displays: "+assertions+" assertions; "+returns39+" depot turns; modern EP20 target text "+modernRanges39+", old fleet panel "+legacyPanel39+", return restriction samples "+restrict39+", exact 3300/3160 counterexample "+exact3300+", five legacy forward/return key legends "+oldTicks+". Actual VL85 emission samples G/Y/R/W outbound "+direct39[0]+"/"+direct39[1]+"/"+direct39[3]+"/"+direct39[4]+", return "+back39[0]+"/"+back39[1]+"/"+back39[3]+"/"+back39[4]+", reverse/neutral/forward overrides "+opp39+". Renderer/input doubles, not Android display.");
 }
 }}
