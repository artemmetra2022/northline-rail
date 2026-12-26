using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace RailSim
{
    internal static class VisualProfileProof
    {
        static int tests;
        static void Q(bool ok,string reason){tests++;if(!ok)throw new InvalidOperationException("Visual profiles: "+reason);}
        static bool Near(float a,float b,float tolerance=.03f)=>Math.Abs(a-b)<tolerance;
        static int LegacyOpposing(float d,int previous,bool ultra)
        {
            if(ultra&&d<(previous==0?47:38))return 0;
            return d<(previous==1?(ultra?165:112):(ultra?145:95))?1:2;
        }
        static readonly Dictionary<string,int> meshTriangles=new Dictionary<string,int>();
        static void LoadCounts(string project)
        {
            foreach(var path in Directory.GetFiles(Path.Combine(project,"Assets/Rail/Stock/Resources/RollingStock"),"*.railmesh"))
            {
                string key=Path.GetFileNameWithoutExtension(path);
                using(var r=new BinaryReader(new GZipStream(File.OpenRead(path),CompressionMode.Decompress)))
                {
                    int parts=r.ReadInt32();
                    for(int i=0;i<parts;i++)
                    {
                        string part=r.ReadString();int vertices=r.ReadInt32();Q(r.ReadBytes(vertices*32).Length==vertices*32,"asset vertices");
                        int slots=r.ReadInt32(),triangles=0;
                        for(int j=0;j<slots;j++){r.ReadString();int count=r.ReadInt32();Q(count%3==0&&r.ReadBytes(count*4).Length==count*4,"asset indices");triangles+=count/3;}
                        meshTriangles.Add(key+"|"+part,triangles);
                    }
                }
            }
        }
        static int MeshBudget(Transform parent)
        {
            int sum=0;
            foreach(var t in MeetSceneChecks.Tree(parent))
            {
                if(!t.gameObject.activeInHierarchy)continue;
                var r=t.gameObject.GetComponent<MeshRenderer>();var f=t.gameObject.GetComponent<MeshFilter>();
                if(r==null||!r.enabled||f==null||f.sharedMesh==null)continue;
                var m=f.sharedMesh;
                sum+=m.sourceKey==null||m.sourceKey.StartsWith("Environment39/",StringComparison.Ordinal)?m.triangles.Length/3:meshTriangles[m.sourceKey+"|"+m.name];
            }
            return sum;
        }
        static Trip AtOrigin()
        {
            var t=new Trip(JourneyId.Meet707);Q(t.CanOpenDoors,"origin doors");t.OpenDoors();for(int i=0;i<120;i++)t.Step();
            Q(t.State==RunState.Boarding&&t.Doors==DoorPhase.Exchange,"actual moving boarding fixture");return t;
        }
        static void Policy()
        {
            foreach(bool quality in new[]{false,true})for(int d=0;d<=1600;d++)for(int previous=-1;previous<3;previous++)
            {
                float metres=d*.25f;
                Q(VisualPlan.StockDetail(metres,previous,quality,0)==RenderBudget.Detail(metres,previous,quality),"fixed stock differs");
                Q(VisualPlan.PassengerDetail(metres,previous,quality,0)==PassengerFlow.Detail(metres,previous,quality),"fixed passenger differs");
                Q(VisualPlan.OpposingDetail(metres,previous,quality,0)==LegacyOpposing(metres,previous,quality),"fixed traffic differs");
                for(int p=0;p<=2;p++)
                {
                    if(metres<=15)
                    {
                        Q(VisualPlan.StockDetail(metres,previous,quality,p)==0,"near player's carriage changed");
                        Q(VisualPlan.PassengerDetail(metres,previous,quality,p)==0,"near passenger changed");
                        Q(VisualPlan.OpposingDetail(metres,previous,quality,p)==(quality?0:1),"near opposite changed");
                    }
                    Q(VisualPlan.StockDetail(metres,previous,quality,p)>=VisualPlan.StockDetail(metres,previous,quality,0),"pressure increased stock budget");
                    Q(VisualPlan.PassengerDetail(metres,previous,quality,p)>=VisualPlan.PassengerDetail(metres,previous,quality,0),"pressure increased crowd budget");
                    Q(VisualPlan.OpposingDetail(metres,previous,quality,p)>=VisualPlan.OpposingDetail(metres,previous,quality,0),"pressure increased traffic budget");
                }
            }
            foreach(int rate in new[]{30,60,120})
            {
                var blend=new PressureBlend();Q(blend.Update(0,true,0)==0,"default blend");
                float last=0;
                for(int i=1;i<=rate*3;i++){float next=blend.Update(2,true,i/(float)rate);Q(next>=last&&next-last<1.002f/rate,"non-continuous pressure");last=next;}
                Q(last==2,"full pressure not reached");last=blend.Update(0,true,10000);Q(last>=1.9f,"suspension advanced pressure");
                for(int i=1;i<=rate*3;i++)last=blend.Update(0,true,10000+i/(float)rate);
                Q(last==0,"restoration did not finish");
            }
        }
        static void RainIdContract(string project)
        {
            // Shader hash seed and fade both use the same one-based ID.
            string hlsl=File.ReadAllText(Path.Combine(project,"Assets/Rail/World/Resources/FieldRain.shader"));
            hlsl=System.Text.RegularExpressions.Regex.Replace(hlsl,@"\s+","");
            Q(hlsl.Contains("floatid=x.id.x+1;")&&hlsl.Contains("saturate(_NLRainBudget.x-id)"),"production HLSL fade ID convention");
            foreach(int count in new[]{48,64,88,136,192})
            {
                Mesh mesh=WeatherEffects.RainMesh(count);
                Q(mesh.uv2.Length==4*count&&mesh.triangles.Length==6*count,"rain mesh dimensions");
                for(int i=0;i<mesh.uv2.Length;i++)
                {
                    Q(mesh.uv2[i].x==i/4,"stable zero-based UV ID in every pooled mesh");
                    Q(VisualPlan.RainAlpha(mesh.uv2[i].x+1,VisualPlan.RainCutoff(count))==1,"last retained streak must stay fully visible");
                }
                UnityEngine.Object.Destroy(mesh);
                if(count==192)continue;
                const float epsilon=.00390625f;
                float lo=VisualPlan.RainCutoff(count-epsilon),at=VisualPlan.RainCutoff(count),hi=VisualPlan.RainCutoff(count+epsilon);
                Q(VisualPlan.RainMeshSize(count-epsilon)==count&&VisualPlan.RainMeshSize(count)==count&&VisualPlan.RainMeshSize(count+epsilon)>count,"mesh boundary selection");
                Q(Near(VisualPlan.RainAlpha(count,lo),1-epsilon,.000001f)&&VisualPlan.RainAlpha(count,at)==1&&VisualPlan.RainAlpha(count,hi)==1,"retained streak opacity continuous");
                Q(VisualPlan.RainAlpha(count+1,lo)==0&&VisualPlan.RainAlpha(count+1,at)==0&&Near(VisualPlan.RainAlpha(count+1,hi),epsilon,.000001f),"first removed or acquired raw ID fades from zero");
            }
            // Every eighth of an ID throughout the production density range:
            // floor(count) fully visible, one fractional next ID, all others zero.
            for(int step=48*8;step<=192*8;step++)
            {
                float count=step/8f;int full=(int)count;
                for(int id=1;id<=192;id++)
                {
                    float wanted=id<=full?1:id==full+1?count-full:0;
                    float actual=VisualPlan.RainAlpha(id,VisualPlan.RainCutoff(count));
                    Q(actual==wanted,"fractional ID alpha");
                    if(id>VisualPlan.RainMeshSize(count))Q(actual==0,"mesh omitted visible streak");
                }
            }
        }
        static void RainShadow(RailRoute rail,bool ultra,int rate)
        {
            var daytime=new GameObject("Budget light").AddComponent<Daylight>();
            var camera=new GameObject("Budget camera").AddComponent<Camera>();daytime.Initialize(camera);
            var p=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            var root=new GameObject("Budget rain");var cab=new GameObject("Budget windshield");
            var fx=new WeatherEffects(root.transform,cab.transform,rail);var rain=root.transform.children.Single().gameObject.GetComponent<MeshFilter>();
            var atmosphere=new Atmosphere();atmosphere.Set(new WeatherChoice{Sky=WeatherKind.Rain,Hour=DayPart.Night},true);
            atmosphere.Step(3,3,0,false);int rev=atmosphere.Glass.Revision;
            var trip=new Trip(JourneyId.Meet707);var eye=rail.At(0).Position+new Vector3(3,3,0);float clock=400;
            void Frame(int pressure,float delta)
            {
                clock+=delta;Time.unscaledTime=clock;
                daytime.Weather(atmosphere.Frame,atmosphere.Choice,1000);
                fx.Present(atmosphere,trip,0,eye,ultra,true,clock,pressure);
            }
            Time.unscaledTime=clock;daytime.Apply(ultra);Frame(0,0);
            Q(rain.sharedMesh.triangles.Length/2/3==(ultra?192:88),"fixed precipitation");
            Q(p.renderScale==(ultra?1f:.76f)&&p.msaaSampleCount==(ultra?4:2)&&p.mainLightShadowmapResolution==(ultra?2048:1024)&&p.shadowCascadeCount==(ultra?2:1)&&camera.farClipPlane==(ultra?1430:810)&&camera.allowHDR==ultra&&camera.GetUniversalAdditionalCameraData().renderPostProcessing==ultra,"fixed pipeline changed");
            Q(p.shadowDistance==(ultra?155:68),"fixed shadows changed");
            foreach(int target in new[]{1,2,0})
            {
                daytime.Apply(ultra,target);
                float from=Shader.G["_NLRainBudget"].x,shadow=p.shadowDistance;
                for(int i=0;i<rate*4;i++)
                {
                    Frame(target,1f/rate);float next=Shader.G["_NLRainBudget"].x;
                    Q(Math.Abs(next-from)<=96.1f/rate&&Math.Abs(p.shadowDistance-shadow)<=48.1f/rate,"frame discontinuity");
                    Q(rain.sharedMesh.triangles.Length/6==VisualPlan.RainMeshSize(next-1),"removed visible rain streak");
                    for(int id=1;id<=192;id++){float a=VisualPlan.RainAlpha(id,next);Q(a>=0&&a<=1,"rain alpha range");if(id>rain.sharedMesh.triangles.Length/6)Q(a==0,"missing visible ID");}
                    from=next;shadow=p.shadowDistance;
                }
                int streaks=VisualPlan.RainStreaks(ultra,target);
                Q(rain.sharedMesh.triangles.Length/6==streaks&&Near(Shader.G["_NLRainBudget"].x,streaks+1),"density target not reached");
                Q(Near(p.shadowDistance,VisualPlan.ShadowDistance(ultra,target)),"shadow target not reached");
                Q(p.renderScale==(ultra?1f:.76f)&&p.msaaSampleCount==(ultra?4:2)&&p.mainLightShadowmapResolution==(ultra?2048:1024)&&p.shadowCascadeCount==(ultra?2:1),"adaptive recreated target settings");
            }
            Q(atmosphere.Glass.Revision==rev,"renderer changed glass simulation");
            fx.Dispose();
        }
        static int[] Collect(RailRoute rail,bool ultra,int pressure)
        {
            var stock=new GameObject("Budget player").AddComponent<RollingStock>();stock.Initialize(rail);
            var root=new GameObject("Budget passengers");var people=root.AddComponent<PlatformPassengers>();people.Initialize(rail,stock);
            var oppositionRoot=new GameObject("Budget traffic");var traffic=new OpposingStock(oppositionRoot.transform,rail,stock);
            var trip=AtOrigin();var snapshot=trip.Snapshot();stock.Place(trip.Position);
            int stockTotal=0,peopleTotal=0,opposingTotal=0;
            foreach(float distance in new[]{0,20,28,36,47,63,78,95,118,145,185})
            {
                var eye=rail.At(-52).Position+new Vector3(distance,2.1f,0);
                Time.unscaledTime+=.02f;stock.UpdateDetail(eye,ultra,pressure);people.Present(trip,trip.Position,trip.DoorTravel,0,eye,ultra,0,pressure);
                stockTotal+=MeshBudget(stock.transform);peopleTotal+=MeshBudget(root.transform);
                var head=PassingAlignment.West(rail,trip.Traffic.Arc);
                traffic.Present(trip,trip.Traffic.Arc,head.Position+Vector3.right*distance,ultra,pressure);
                opposingTotal+=MeshBudget(oppositionRoot.transform);
                Q(MeetSceneChecks.Tree(oppositionRoot.transform).Count(n=>n.gameObject.name.StartsWith("Coupling ")&&n.gameObject.activeInHierarchy)==2,"traffic coupling hidden");
            }
            Q(snapshot.Equals(trip.Snapshot()),"visual pressure modified run");
            people.OnDestroy();traffic.Dispose();
            return new[]{stockTotal,peopleTotal,opposingTotal};
        }
        static void BoardingParity(RailRoute rail,bool ultra)
        {
            var stock=new GameObject("Boarding comparison").AddComponent<RollingStock>();stock.Initialize(rail);
            var roots=new GameObject[3];var pools=new PlatformPassengers[3];Transform[][] actors=new Transform[3][];
            for(int p=0;p<3;p++){roots[p]=new GameObject("Profile "+p);pools[p]=roots[p].AddComponent<PlatformPassengers>();pools[p].Initialize(rail,stock);actors[p]=roots[p].transform.children.Where(a=>a.gameObject.name.StartsWith("Passenger ")&&!a.gameObject.name.Contains("contact")).ToArray();}
            var t=new Trip(JourneyId.Meet707);t.OpenDoors();
            for(int k=0;k<550;k++)
            {
                if(t.CanCloseDoors)t.CloseDoors();t.Step();stock.Place(t.Position);Time.unscaledTime+=.02f;
                var eye=rail.At(-50).Position+new Vector3(3+(k%200)*.60f,2.1f,0);
                for(int p=0;p<3;p++)pools[p].Present(t,t.Position,t.DoorTravel,0,eye,ultra,0,p);
                for(int j=0;j<8;j++)for(int p=1;p<3;p++)
                {
                    var a=actors[0][j];var b=actors[p][j];Q(a.gameObject.activeSelf==b.gameObject.activeSelf,"pressure hid moving actor");
                    if(!a.gameObject.activeSelf)continue;
                    Q((a.position-b.position).magnitude<.0001f,"pressure altered boarding path");
                    var y=a.gameObject.GetComponent<MeshRenderer>().block;var z=b.gameObject.GetComponent<MeshRenderer>().block;
                    Q(y.values[Shader.PropertyToID("_Fade")]==z.values[Shader.PropertyToID("_Fade")],"pressure altered passenger opacity");
                }
            }
            foreach(var pool in pools)pool.OnDestroy();
        }
        internal static void Run(RailRoute rail,string project)
        {
            Policy();RainIdContract(project);LoadCounts(project);
            Resources.Directory=Path.Combine(project,"Assets/Rail/World/Resources");
            foreach(bool ultra in new[]{false,true})
            {
                foreach(int rate in new[]{30,60,120})RainShadow(rail,ultra,rate);
                BoardingParity(rail,ultra);
                int[] baseline=null,prev=null;
                for(int pressure=0;pressure<=2;pressure++)
                {
                    var sums=Collect(rail,ultra,pressure);
                    if(pressure==0)baseline=sums;
                    else for(int i=0;i<3;i++)Q(sums[i]<=prev[i],"render mesh sum increased");
                    prev=sums;
                    Console.WriteLine($"PROFILE,{(ultra?"Ultra":"Standard")},{pressure},{sums[0]},{sums[1]},{sums[2]},{VisualPlan.RainStreaks(ultra,pressure)},{VisualPlan.ShadowDistance(ultra,pressure)}");
                }
                Q(prev[0]<baseline[0]&&prev[1]<baseline[1]&&prev[2]<baseline[2],"stress sample didn't reduce submitted stock, crowd or traffic meshes");
            }
            Console.WriteLine($"PASS: {tests} visual-budget assertions; fixed-profile legacy parity, bounded fades and shadow transitions at 30/60/120 synthetic frame increments, identical passenger visibility/paths; actual mesh index counts from production source assets (11 camera samples; not GPU triangle/FPS measurement).");
        }
    }
}

