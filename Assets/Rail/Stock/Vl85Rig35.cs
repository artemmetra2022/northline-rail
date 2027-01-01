using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim {
 // Private optional CC BY-NC-SA donor art is separate. Original game implementation; not a real locomotive trainer.
 internal sealed class Vl85Rig35 : IDisposable {
 const string Path="Vl85Private35/";
 internal const float HalfSections=11.3662f,TruckSpan=6.75748f,WheelSpan=1.454425f,TreadRadius=.625f,ShoeZ=7.1797f,Folded=4.8721f,OverallLength=44.8732f;
 internal const float WireHeight=6.10f,ActiveStripLowX=-.690f,ActiveStripHighX=.595f;
 internal float Length=>OverallLength;
 static StockModel[] shared;static Texture2D texture;static Material painted,glass,rods;
 readonly Transform root;readonly Section[] sections=new Section[2];readonly Dictionary<string,Part> parts=new Dictionary<string,Part>();
 readonly Material[] white=new Material[2],red=new Material[2];
 internal Vector3 PointA{get;private set;}internal Vector3 PointB{get;private set;}
 internal bool EastSiding;
 RailRoute wireRoute;bool westbound,disposed;float minWire=-350f,maxWire=5450f;
 int selectedCab=-1;bool lightsSet,lastOn,lastReverse;Vl85Cab38 cab38; internal Transform CabTransform38=>cab38?.Root; internal Vector3 CabAnchor38(string role,Vector3 offset)=>cab38.WorldAnchor38(role,offset);
 internal Transform Body=>sections[0].Body;internal Transform RearBody=>sections[1].Body;
 internal Transform CabEye=>sections[0].Eye;internal Transform RearEye=>sections[1].Eye;
 internal Transform Root=>root;internal bool ContactA{get;private set;}internal bool ContactB{get;private set;}
 internal float ContactTopA{get;private set;}internal float ContactTopB{get;private set;}
 internal static bool Available=>Resources.Load<StockModel>(Path+"VL85")&&Resources.Load<StockModel>(Path+"VL85Mid")&&Resources.Load<StockModel>(Path+"VL85Far")&&Resources.Load<Texture2D>(Path+"VL85Atlas");
 sealed class Part {internal Transform Node;internal MeshFilter Filter;internal MeshRenderer Renderer;internal Mesh[] Levels;int detail=-1;internal void Detail(int lod){if(lod==detail)return;detail=lod;Filter.sharedMesh=Levels[lod];}}
 sealed class Section {internal Transform Body,Eye;internal Part Hull,Shoe,Base,White,Red;internal readonly Part[] Trucks=new Part[3],Wheels=new Part[6];internal Vl85PantographLinks35 Lift;internal int Level=-1;}
 static Transform Child(Transform p,string name){var n=new GameObject(name).transform;n.SetParent(p,false);return n;}
 internal static Material SideGlass38=>glass;
 static void Load(){
  if(shared!=null&&shared[0]&&painted&&glass&&rods&&texture)return;
  if(!Available)throw new InvalidOperationException("Private VL85 resources are not installed.");
  shared=new StockModel[3];var suffix=new[]{"","Mid","Far"};for(int i=0;i<3;i++)shared[i]=Resources.Load<StockModel>(Path+"VL85"+suffix[i]);texture=Resources.Load<Texture2D>(Path+"VL85Atlas");
  painted=Art.Surface("ВЛ85 · матовая окраска",Color.white,0f,.26f);painted.SetTexture("_BaseMap",texture);painted.SetFloat("_Cull",(float)CullMode.Off);painted.enableInstancing=true;
  glass=Art.Surface("ВЛ85 · остекление",new Color(.25f,.40f,.44f,.24f),0f,.30f);glass.SetFloat("_Surface",1f);glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);glass.SetFloat("_ZWrite",0f);glass.SetFloat("_Cull",(float)CullMode.Off);glass.SetOverrideTag("RenderType","Transparent");glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.renderQueue=(int)RenderQueue.Transparent;glass.SetShaderPassEnabled("ShadowCaster",false);
  rods=Art.Surface("ВЛ85 · игровая рама токоприёмника",new Color(.29f,.30f,.29f),0f,.35f);
 }
 static StockModel.Part Find(StockModel model,string name){foreach(var p in model.Parts)if(p.Mesh&&p.Mesh.name==name)return p;throw new InvalidOperationException("Missing VL85 LOD part: "+name);}
 static Material LampMaterial(string name){var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,color=Color.white};m.SetTexture("_BaseMap",texture);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.30f);m.SetFloat("_Cull",(float)CullMode.Off);m.EnableKeyword("_EMISSION");return m;}
 internal Vl85Rig35(Transform parent){
  Load();root=Child(parent,"ВЛ85-079 · две секции");
  foreach(var p in shared[0].Parts){
   if(!p.Mesh||parts.ContainsKey(p.Mesh.name))throw new InvalidOperationException("Invalid private VL85 mesh table");
   var n=Child(root,p.Mesh.name);var filter=n.gameObject.AddComponent<MeshFilter>();var rd=n.gameObject.AddComponent<MeshRenderer>();var ms=new Material[p.Materials.Length];
   for(int k=0;k<ms.Length;k++)ms[k]=p.Materials[k]=="Glass"?glass:p.Materials[k]=="Painted"?painted:throw new InvalidOperationException("Unknown VL85 material");
   rd.sharedMaterials=ms;var q=new Part{Node=n,Filter=filter,Renderer=rd,Levels=new Mesh[3]};
   for(int i=0;i<3;i++){var pp=Find(shared[i],p.Mesh.name);if(pp.Materials.Length!=p.Materials.Length)throw new InvalidOperationException("VL85 LOD material count");for(int k=0;k<ms.Length;k++)if(pp.Materials[k]!=p.Materials[k])throw new InvalidOperationException("VL85 LOD material order");q.Levels[i]=pp.Mesh;if(!Application.isEditor&&pp.Mesh.isReadable)pp.Mesh.UploadMeshData(true);}
   q.Detail(2);parts.Add(p.Mesh.name,q);
  }
  if(parts.Count!=28)throw new InvalidOperationException("VL85 expected 28 pivoted imported meshes");
  for(int i=0;i<2;i++){
   string tag=i==0?"A":"B";var s=sections[i]=new Section();s.Hull=parts["Body"+tag];s.Body=s.Hull.Node;
   s.Base=parts["PantBase"+tag];s.Base.Node.SetParent(s.Body,false);s.Shoe=parts["Shoe"+tag];s.Shoe.Node.SetParent(s.Body,false);
   s.White=parts["WhiteLamp"+tag];s.White.Node.SetParent(s.Body,false);s.White.Renderer.sharedMaterial=white[i]=LampMaterial("ВЛ85 передние линзы "+tag);
   s.Red=parts["RedLamp"+tag];s.Red.Node.SetParent(s.Body,false);s.Red.Renderer.sharedMaterial=red[i]=LampMaterial("ВЛ85 красные линзы "+tag);
   s.Lift=new Vl85PantographLinks35(s.Body,rods,i!=0);
   s.Eye=Child(s.Body,i==0?"Передняя водительская камера":"Задняя водительская камера");float sign=i==0?1f:-1f;
   s.Eye.localPosition=new Vector3(.80f*sign,3.415f,9.37f*sign);s.Eye.localRotation=Quaternion.Euler(0,i==0?0:180,0);
   for(int k=0;k<3;k++){var tb=s.Trucks[k]=parts["Bogie"+tag+k];for(int a=0;a<2;a++){var ax=s.Wheels[2*k+a]=parts["Axle"+tag+k+"_"+a];ax.Node.SetParent(tb.Node,false);ax.Node.localPosition=new Vector3(0,TreadRadius,a==0?WheelSpan:-WheelSpan);}}
  }
  Headlights(false,false);
 }
 internal void Headlights(bool on,bool backwards){
  if(lightsSet&&on==lastOn&&backwards==lastReverse)return;lightsSet=true;lastOn=on;lastReverse=backwards;
  int leading=backwards?1:0;for(int i=0;i<2;i++){white[i].SetColor("_EmissionColor",on&&leading==i?new Color(2.4f,1.9f,1.34f,1):Color.black);red[i].SetColor("_EmissionColor",on&&leading!=i?new Color(1.7f,.055f,.025f,1):Color.black);}
 }
 internal void SetWireLimits(float min,float max){if(float.IsNaN(min)||float.IsNaN(max)||float.IsInfinity(min)||float.IsInfinity(max)||max<min)throw new ArgumentOutOfRangeException(nameof(max));minWire=min;maxWire=max;}
 internal void SetWireRoute(RailRoute main,bool west){wireRoute=main;westbound=west;}
 readonly struct Pose{internal readonly Vector3 Centre;internal readonly Quaternion Rotation;internal Pose(Vector3 c,Quaternion r){Centre=c;Rotation=r;}internal Vector3 Local(Vector3 p)=>Quaternion.Inverse(Rotation)*(p-Centre);internal void Apply(Transform t)=>t.SetPositionAndRotation(Centre,Rotation);}
 static Pose Chord(Func<float,TrackPose> track,float centre,float half){TrackPose a=track(centre-half), b=track(centre+half);Vector3 axis=b.Position-a.Position,up=(a.Rotation*Vector3.up)+(b.Rotation*Vector3.up);return new Pose((a.Position+b.Position)*.5f,axis.sqrMagnitude<.0000001f?track(centre).Rotation:Quaternion.LookRotation(axis,up));}
 static float SectionChain(float centre,bool rear)=>centre+(rear?-HalfSections:HalfSections);
 static Pose SectionPose(Func<float,TrackPose> track,float centre,bool rear)=>Chord(track,SectionChain(centre,rear),TruckSpan);
 readonly struct SampleResult{internal readonly float Top,WireBelow,X;internal readonly bool Contact,Present;internal SampleResult(float top,float y,float x,bool c,bool p){Top=top;WireBelow=y;X=x;Contact=c;Present=p;}}
 struct Candidate{internal bool Found;internal float X,Y,Bias;}
 static Vector3 WireEnd(TrackPose frame,float stagger)=>frame.Position+frame.Rotation*new Vector3(stagger,WireHeight,0);
 static void AddSpan(Pose body,float shoe,Vector3 p,Vector3 q,float halfThickness,ref Candidate sample){var axis=q-p;if(axis.sqrMagnitude<.00001f)return;var side=Vector3.Cross(Vector3.up,axis);if(side.sqrMagnitude<.00000001f)return;Vector3 down=-Vector3.Cross(axis,side.normalized).normalized*halfThickness;p=body.Local(p+down);q=body.Local(q+down);float den=q.z-p.z;if(Mathf.Abs(den)<.00001f)return;float t=(shoe-p.z)/den;if(t<-.0002f||t>1.0002f)return;var point=Vector3.Lerp(p,q,Mathf.Clamp01(t));float score=Mathf.Abs(point.x);if(!sample.Found||score<sample.Bias){sample.Found=true;sample.X=point.x;sample.Y=point.y;sample.Bias=score;}}
 SampleResult Sample(Pose body,Func<float,TrackPose> track,float section,bool rear,float command){
  float shoe=rear?-ShoeZ:ShoeZ,logical=section+shoe;
  if(float.IsNaN(command)||float.IsInfinity(command)||float.IsNaN(logical)||float.IsInfinity(logical))return new SampleResult(Folded,0,0,false,false);
  float approximate=westbound&&wireRoute!=null?MeetPlan.Chain(-logical):logical;var result=new Candidate();
  if(approximate>=minWire-1f&&approximate<=maxWire+1f){
   int span=Mathf.FloorToInt(approximate/50f)*50;
   for(int d=span-50;d<=span+50;d+=50){if(d<minWire||d+50>maxWire)continue;float x=d%100==0?.21f:-.21f;TrackPose p=wireRoute!=null?wireRoute.At(d):track(d),q=wireRoute!=null?wireRoute.At(d+50):track(d+50);AddSpan(body,shoe,WireEnd(p,x),WireEnd(q,-x),.011f,ref result);}
   if(wireRoute!=null&&wireRoute.Branch45&&approximate>8445&&approximate<9155)
    for(int d=span-50;d<=span+50;d+=50)if(d>=8500&&d<9100)
     AddSpan(body,shoe,Catenary.OakWire76(wireRoute,d),Catenary.OakWire76(wireRoute,d+50),.011f,ref result);
   if((westbound||EastSiding)&&wireRoute!=null&&approximate>MeetPlan.LowJoin-55&&approximate<MeetPlan.HighJoin+55){
    int siding=MeetPlan.LowJoin+Mathf.FloorToInt((approximate-MeetPlan.LowJoin)/50f)*50;
    for(int d=siding-50;d<=siding+50;d+=50){if(d<MeetPlan.LowJoin||d>=MeetPlan.HighJoin)continue;int e=Math.Min(MeetPlan.HighJoin,d+50);if(d<minWire||e>maxWire)continue;AddSpan(body,shoe,PassingWay.Contact(wireRoute,d),PassingWay.Contact(wireRoute,e),.010f,ref result);}
   }
  }
  float sx=rear?-result.X:result.X;bool reachable=result.Found&&sx>=ActiveStripLowX&&sx<=ActiveStripHighX&&result.Y>=5.88f&&result.Y<=6.24f;
  float full=reachable?result.Y:6.089f,top=Mathf.Lerp(Folded,full,Mathf.Clamp01(command));
  return new SampleResult(top,result.Y,result.X,reachable&&Mathf.Abs(top-result.Y)<=.015f,result.Found);
 }
 internal bool FeedContact(bool rear,Func<float,TrackPose> track,float centre,float commandedTravel){if(disposed||track==null||float.IsNaN(centre)||float.IsInfinity(centre))return false;return Sample(SectionPose(track,centre,rear),track,SectionChain(centre,rear),rear,commandedTravel).Contact;}
 internal void Present(Func<float,TrackPose> track,float centre,float rollMetres,Vector3 eye,bool ultra,float pantoA,float pantoB){
  if(disposed)return;
  for(int i=0;i<2;i++){bool rear=i==1;var s=sections[i];float along=SectionChain(centre,rear);var pose=SectionPose(track,centre,rear);pose.Apply(s.Body);
   bool animate61=selectedCab!=i&&(pose.Centre-eye).sqrMagnitude<10000;var spin=animate61?RollingStock.WheelSpin(rollMetres,TreadRadius):Quaternion.identity;
   for(int k=0;k<3;k++){float d=k==0?TruckSpan:k==1?(rear?-.006975f:.006975f):-TruckSpan;Chord(track,along+d,WheelSpan).Apply(s.Trucks[k].Node);if(!animate61)continue;s.Wheels[2*k].Node.localRotation=spin;s.Wheels[2*k+1].Node.localRotation=spin;}
   var sample=Sample(pose,track,along,rear,rear?pantoB:pantoA);s.Shoe.Node.localPosition=new Vector3(0,sample.Top,rear?-ShoeZ:ShoeZ);s.Lift.SetHeight(sample.Top);
   Vector3 point=pose.Centre+pose.Rotation*new Vector3(sample.X,sample.WireBelow,rear?-ShoeZ:ShoeZ);
   if(rear)PointB=point;else PointA=point;
   if(rear){ContactB=sample.Contact;ContactTopB=sample.Top;}else{ContactA=sample.Contact;ContactTopA=sample.Top;}
   var dp=pose.Local(eye);var edge=new Vector3(Mathf.Max(0,Mathf.Abs(dp.x)-1.75f),Mathf.Max(0,Mathf.Abs(dp.y-3f)-3.4f),Mathf.Max(0,Mathf.Abs(dp.z)-12.8f));SetLevel(s,selectedCab==i?0:VisualPlan.StockDetail(edge.magnitude,s.Level,ultra,0));
  }
  
 }
 static void ApplyLevel(Part part,int lod,ShadowCastingMode shadows){
  part.Detail(lod);part.Renderer.shadowCastingMode=shadows;
 }
 static void SetLevel(Section s,int lod){
  if(lod==s.Level)return;
  s.Level=lod;
  var sh=lod<2?ShadowCastingMode.On:ShadowCastingMode.Off;
  ApplyLevel(s.Hull,lod,sh);ApplyLevel(s.Base,lod,sh);ApplyLevel(s.Shoe,lod,sh);
  ApplyLevel(s.White,lod,sh);ApplyLevel(s.Red,lod,sh);
  foreach(var p in s.Trucks)ApplyLevel(p,lod,sh);
  foreach(var p in s.Wheels)ApplyLevel(p,lod,lod==0?sh:ShadowCastingMode.Off);
 }
 internal void ShowCab38(bool show,bool rear,bool ultra,FleetDrive35 run,bool lamp,bool headlights,bool sweep,Aspect aspect,float dt,float rain39,bool snow39,Klub53 safety){
  int target=show?(rear?1:0):-1;
  if(target!=selectedCab){
    if(selectedCab>=0)sections[selectedCab].Hull.Renderer.enabled=true;
    selectedCab=target;
    if(target>=0){
      var s=sections[target];
      if(cab38==null)cab38=new Vl85Cab38(s.Body,rear,ultra);else cab38.Mount(s.Body,rear);
      s.Hull.Renderer.enabled=false;cab38.Visible(true);
    }else if(cab38!=null)cab38.Visible(false);
  }
  if(target>=0)cab38?.Film39(dt,rain39,snow39,sweep);
  if(target>=0){cab38.Detail(ultra);cab38.Values(run,lamp,headlights,sweep,aspect,rear,dt,safety);}
 }
 public void Dispose(){if(disposed)return;disposed=true;cab38?.Dispose();foreach(var s in sections){s.Lift?.Dispose();}foreach(var m in white)if(m)UnityEngine.Object.Destroy(m);foreach(var m in red)if(m)UnityEngine.Object.Destroy(m);if(root)UnityEngine.Object.Destroy(root.gameObject);}
 }
}
