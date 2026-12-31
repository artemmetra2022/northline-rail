using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim
{
    public sealed partial class RollingStock : MonoBehaviour
    {
        public const float LocoLength = Line.LocoLength;
        private const float CoachPitch = 27.1f;
        internal const int CoachCount = 4;
        public const float TrainLength = LocoLength + CoachPitch * CoachCount;

        private const string ModelPath = "RollingStock/";
        private readonly Dictionary<string, Material> finishes = new Dictionary<string, Material>();
        private Vehicle[] vehicles = new Vehicle[CoachCount + 1];
        private RailRoute route;
        internal TrainWind GrassWind { get; private set; }
        Ep20Collector35 collector35;float collectorTravel35=1f;JourneyId collectorJourney35;
        public void SetPantograph(float travel){if(!float.IsNaN(lastMetres))Place(lastMetres,travel,collectorJourney35);else collectorTravel35=Mathf.Clamp01(travel);}
        void OnDestroy()=>collector35?.Dispose();
        PressureBlend detailPressure;
        float lastMetres = float.NaN, lastDoors = float.NaN;
        Material platformLamp,frontLamps,rearLamps39,locoPaint,locoSteel;bool rearLast39;float lastWet=-1;bool lampSet,headState;
        int lampState=-1;
        static readonly int LampEmission=Shader.PropertyToID("_EmissionColor");
        internal float CoachCentre48(float s,int i)=>s-vehicles[i].DistanceBehind;
        internal Transform CoachBody(int i)=>vehicles[i].Body;
        Material trafficFace;
        internal Material TrafficFinish(string key,bool locus)
        {
            if(locus && key=="Lamp"){if(!trafficFace)trafficFace=Art.Glow("Фары встречного №706",new Color(1f,.88f,.66f),3f);return trafficFace;}
            return finishes[key];
        }
        public Transform FirstCoach => vehicles[1].Body;

        sealed class DetailPart
        {
            public MeshFilter Filter;
            public Mesh Near, Mid, Far;
        }

        private sealed class Vehicle
        {
            public Transform Root;
            public Transform Body;
            public Transform[] Bogies;
            public Transform[] Axles;
            public float DistanceBehind;
            public float HalfBase;
            public float AxleOffset;
            public float WheelRadius;
            public DetailPart[] Parts;
            public float HalfLength;
            public int Detail = -1;
            public bool spin61=true;
            public Transform[] Leaf;
        }

        public void Initialize(RailRoute track)
        {
            route = track;
            CreateFinishes();
            vehicles[0] = CreateVehicle(LoadLevels("EP20"), 0);
            GrassWind = vehicles[0].Body.gameObject.AddComponent<TrainWind>();
            var coach = LoadLevels("Coach");
            for (int i = 1; i < vehicles.Length; i++)
                vehicles[i] = CreateVehicle(coach, i);
        }

        // Reuse the loaded player's finishes and meshes without creating a cab or four coaches.
        Material coldLamps;
        internal RollingStock HauledEngine(Transform parent)
        {
            var root=new GameObject("ЭП20 • перегонка");
            root.transform.SetParent(parent,false);
            var engine=root.AddComponent<RollingStock>();
            engine.route=route;
            foreach(var pair in finishes)engine.finishes.Add(pair.Key,pair.Value);
            if(!coldLamps)coldLamps=Art.Surface("ЭП20 • выключенные фары",new Color(.21f,.23f,.23f));
            engine.frontLamps=engine.rearLamps39=coldLamps;
            engine.vehicles=new Vehicle[1];
            engine.vehicles[0]=engine.CreateVehicle(LoadLevels("EP20"),0);
            return engine;
        }

        private static StockModel[] LoadLevels(string key)
        {
            var result = new StockModel[3];
            string[] suffixes = { "", "Mid", "Far" };
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = Resources.Load<StockModel>(ModelPath + key + suffixes[i]);
                if (!result[i]) throw new System.InvalidOperationException("Missing rolling stock level: " + key + suffixes[i]);
                // None of the running gear deforms mesh vertices. Keep the shared GPU mesh;
                // release readable CPU copies in players only (editor tooling still reads them).
                if(key=="EP20"&&(!result[i].PlayerCollectorBody||!result[i].PlayerCollectorHead||!result[i].TrafficCollectorRaised))
                    throw new System.InvalidOperationException("EP20 collector import incomplete: "+key+suffixes[i]);
                if (!Application.isEditor){
                    foreach (var part in result[i].Parts)if (part.Mesh.isReadable) part.Mesh.UploadMeshData(true);
                    if(key=="EP20"){
                        var head=result[i].PlayerCollectorHead;var traffic=result[i].TrafficCollectorRaised;
                        if(head.isReadable)head.UploadMeshData(true);if(i>0&&traffic.isReadable)traffic.UploadMeshData(true);
                    }
                }
            }
            return result;
        }

        Vector3 detailEye;
        float detailPosition, detailTime, detailLoad;
        bool detailReady, detailUltra, detailPending;
        int detailGroup;
        public void UpdateDetail(Vector3 eye, bool ultra,int pressure=0)
        {
            float activePressure=detailPressure.Update(pressure,ultra,Time.unscaledTime);
            // Four interleaved groups, 15 Hz each. Never defer a camera jump or profile change.
            float now=Time.unscaledTime;
            bool all=!detailReady || ultra!=detailUltra || activePressure!=detailLoad ||
                (detailEye-eye).sqrMagnitude>9f || Mathf.Abs(lastMetres-detailPosition)>3f;
            bool still=(detailEye-eye).sqrMagnitude==0 && lastMetres==detailPosition;
            if(!all && (now<detailTime || still && !detailPending))return;
            if(still)all=true;
            detailPending=!all;
            if(all){
                detailGroup=0;
                detailTime=now+1f/60f;
            }else{
                detailTime=Mathf.Max(now,detailTime+1f/60f);
            }
            detailReady=true;detailUltra=ultra;detailLoad=activePressure;
            detailEye=eye;detailPosition=lastMetres;
            int first=all?0:detailGroup;
            if(!all)detailGroup=(detailGroup+1)&3;
            for(int i=first;i<vehicles.Length;i+=(all?1:4))
            {
                var v=vehicles[i];
                if (!v.Root.gameObject.activeSelf) continue;
                // Body-space OBB avoids switching the end of a long coach right beside the camera.
                Vector3 p = v.Body.InverseTransformPoint(eye);
                var edge = new Vector3(Mathf.Max(0, Mathf.Abs(p.x) - 2f),
                    Mathf.Max(0, Mathf.Abs(p.y - 3f) - 3.2f),
                    Mathf.Max(0, Mathf.Abs(p.z) - v.HalfLength));
                v.spin61=edge.sqrMagnitude<10000;
                int next = VisualPlan.StockDetail(edge.magnitude, v.Detail, ultra,activePressure);
                if (next == v.Detail) continue;
                foreach (DetailPart part in v.Parts)
                    part.Filter.sharedMesh = next == 0 ? part.Near : next == 1 ? part.Mid : part.Far;
                v.Detail = next;if(v==vehicles[0])collector35?.SetDetail(next);
            }
        }

        public void WeatherLights(bool headlights,float wet,bool rear=false)
        {
            if(!lampSet || headlights!=headState || rearLast39!=rear)
            {
                lampSet=true;headState=headlights;rearLast39=rear;var tone=new Color(1f,.91f,.7f);
                var driving=rear?rearLamps39:frontLamps;var tail=rear?frontLamps:rearLamps39;
                driving.SetColor(LampEmission,headlights?tone.linear*3f:Color.black);driving.color=headlights?tone:new Color(.21f,.23f,.23f);
                // As before, the non-driving end remains a red marker independent of the projector switch.
                var red=new Color(.92f,.04f,.01f);tail.SetColor(LampEmission,red.linear*1.5f);tail.color=red;
            }
            if(Mathf.Abs(wet-lastWet)>.014f){lastWet=wet;locoPaint.SetFloat("_Smoothness",.54f+.28f*wet);locoSteel.SetFloat("_Smoothness",.60f+.17f*wet);}
        }

        public void SetDoorLights(DoorPhase phase)
        {
            int state=phase==DoorPhase.Locked ? 0 : (phase==DoorPhase.Opening || phase==DoorPhase.Closing) ? 2 : 1;
            if(state==lampState) return;
            lampState=state;
            // One material shared across the four coaches. No strobe and no new lights/renderers.
            platformLamp.SetColor(LampEmission,new Color(.98f,.15f,.08f).linear*(state==2 ? 2.45f : state==1 ? 1.35f : .012f));
        }

        public void SetDoors(float global)
        {
            if (global == lastDoors) return;
            lastDoors = global;
            for (int i=1; i<vehicles.Length; i++)
            {
                // Both playable platforms are to the right in coach-local orientation.
                // Left leaves remain flush; jambs, steps and grab rails never move.
                for (int end=0; end<2; end++)
                {
                    bool rear=end==1;
                    DoorMotion.Travel(global,i,rear,out float outwards,out float slide);
                    vehicles[i].Leaf[end].localPosition = new Vector3(outwards,0,rear ? slide : -slide);
                }
            }
        }

        public void ShowLoco(bool visible)
        {
            var root=vehicles[0].Root.gameObject;
            if(root.activeSelf==visible)return;
            root.SetActive(visible);
            detailReady=false;
        }

        public void Place(float metres)=>Place(metres,collectorTravel35,collectorJourney35);
        public void Place(float metres,float travel,JourneyId journey)
        {
            float v=Mathf.Clamp01(travel);bool changed=v!=collectorTravel35||journey!=collectorJourney35;
            collectorTravel35=v;collectorJourney35=journey;
            if (metres == lastMetres){if(changed)collector35?.Present(route,metres,v,journey);return;}
            lastMetres = metres;
            foreach (var vehicle in vehicles)
            {
                float centre = metres - vehicle.DistanceBehind;
                TrackPose front = route.At(centre + vehicle.HalfBase);
                TrackPose rear = route.At(centre - vehicle.HalfBase);
                Vector3 up = front.Rotation * Vector3.up + rear.Rotation * Vector3.up;
                vehicle.Body.SetPositionAndRotation((front.Position + rear.Position) * .5f,
                    Quaternion.LookRotation(front.Position - rear.Position, up));

                // Keep the frame on the chord while each bogie follows its own tangent.
                // Distance drives rotation so pausing and reversing are frame-rate independent.
                bool animate61=vehicle.spin61&&vehicle.Root.gameObject.activeInHierarchy;
                Quaternion spin = animate61?WheelSpin(metres, vehicle.WheelRadius):Quaternion.identity;
                for (int i = 0; i < vehicle.Bogies.Length; i++)
                {
                    TrackPose pivot = i == 0 ? front : i == vehicle.Bogies.Length - 1 ? rear : route.At(centre);
                    vehicle.Bogies[i].SetPositionAndRotation(pivot.Position, pivot.Rotation);
                    if(!animate61)continue;
                    vehicle.Axles[i * 2].localRotation = spin;
                    vehicle.Axles[i * 2 + 1].localRotation = spin;
                }
            }
            collector35?.Present(route,metres,collectorTravel35,collectorJourney35);
        }

        // Geometry is centred about the transverse X axis; .625/.46 are tread
        // radii at the rail head, NOT the larger .652/.490 flange radii.
        // Positive forward displacement requires positive X spin.
        internal static Quaternion WheelSpin(float forwardMetres,float radius)
        {
            double circumference=2.0*System.Math.PI*radius;
            return Quaternion.AngleAxis((float)((forwardMetres%circumference)/circumference*360.0),Vector3.right);
        }

        private Vehicle CreateVehicle(StockModel[] levels, int index)
        {
            bool loco = index == 0;
            Transform root = new GameObject(loco ? "ЭП20-029" : $"Вагон {index}").transform;
            root.SetParent(transform, false);
            var nodes = new Dictionary<string, Transform>();
            var lodParts = new DetailPart[levels[0].Parts.Length];
            for (int i = 0; i < lodParts.Length; i++)
            {
                var part = levels[0].Parts[i];
                string key = part.Mesh.name;
                var node = new GameObject(key);
                node.transform.SetParent(root, false);
                var filter = node.AddComponent<MeshFilter>();
                filter.sharedMesh = part.Mesh;
                lodParts[i] = new DetailPart { Filter = filter, Near = part.Mesh,
                    Mid = levels[1].Parts[i].Mesh, Far = levels[2].Parts[i].Mesh };
                var materials = new Material[part.Materials.Length];
                for (int slot = 0; slot < materials.Length; slot++)
                    materials[slot] = loco && part.Materials[slot]=="Lamp"?frontLamps:loco && part.Materials[slot]=="RubyLight"?rearLamps39:finishes[part.Materials[slot]];
                node.AddComponent<MeshRenderer>().sharedMaterials = materials;
                if(loco&&key=="Body")collector35=new Ep20Collector35(node.transform,levels,materials);
                nodes.Add(key, node.transform);
            }

            var vehicle = new Vehicle
            {
                Root = root,
                Parts = lodParts, HalfLength = loco ? 11.28f : 13.5f,
                Body = nodes["Body"],
                Bogies = loco ? new[] { nodes["Front"], nodes["Centre"], nodes["Rear"] }
                              : new[] { nodes["Front"], nodes["Rear"] },
                Axles = new Transform[loco ? 6 : 4],
                DistanceBehind = loco ? 0f : LocoLength * .5f + CoachPitch * (index - .5f),
                HalfBase = loco ? 6.765f : 9.5f,
                AxleOffset = loco ? 1.45f : 1.25f,
                WheelRadius = loco ? .625f : .46f
            };
            for (int i = 0; i < vehicle.Axles.Length; i++)
            {
                Transform axle = nodes["Axle" + i];
                vehicle.Axles[i] = axle;
                axle.SetParent(vehicle.Bogies[i / 2], false);
                float forward = i % 2 == 0 ? vehicle.AxleOffset : -vehicle.AxleOffset;
                axle.localPosition = new Vector3(0, vehicle.WheelRadius, forward);
            }
            if (!loco)
            {
                vehicle.Leaf = new[] {nodes["DoorRF"],nodes["DoorRR"],nodes["DoorLF"],nodes["DoorLR"]};
                foreach (var leaf in vehicle.Leaf) leaf.SetParent(vehicle.Body,false);
            }
            return vehicle;
        }

        private void CreateFinishes()
        {
            // Original tevy v1 passenger-coach_body0.metallicFactor = 0. URP's
            // map-enabled Lit pass reads R directly, so the map is authored with R=0
            // as well. The scalar protects the no-map variant; A retains smoothness.
            var coach = Art.Surface("Вагон", Color.white, 0f, 1f);
            coach.SetTexture("_BaseMap", Resources.Load<Texture2D>(ModelPath + "body_color"));
            coach.SetTexture("_BumpMap", Resources.Load<Texture2D>(ModelPath + "nrm0"));
            coach.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>(ModelPath + "rough0"));
            coach.EnableKeyword("_NORMALMAP");
            coach.EnableKeyword("_METALLICSPECGLOSSMAP");
            coach.SetFloat("_Cull", (float)CullMode.Off);
            finishes.Add("Passenger", coach);

            var palette = Resources.Load<Texture2D>(ModelPath + "Enamel");
            var enamel = Art.Surface("ЭП20 • эмаль", Color.white, .16f, .54f);
            var steel = Art.Surface("ЭП20 • металл", Color.white, .67f, .6f);
            foreach (var material in new[] { enamel, steel })
            {
                material.SetTexture("_BaseMap", palette);
                material.SetFloat("_Cull", (float)CullMode.Off);
            }
            locoPaint=enamel;locoSteel=steel;
            finishes.Add("Enamel", enamel);
            finishes.Add("Steel", steel);
            rearLamps39=Art.Glow("Задние линзы ЭП20",new Color(.92f,.04f,.01f));
            frontLamps=Art.Glow("Фары ЭП20",new Color(1f,.91f,.7f),3f);
            finishes.Add("Lamp", Art.Glow("Фары", new Color(1f, .91f, .7f), 3f));
            finishes.Add("RubyLight", Art.Glow("Габариты", new Color(.92f, .04f, .01f)));
            platformLamp=Art.Surface("Контроль дверей · платформа",new Color(.27f,.045f,.035f),.05f,.52f);
            platformLamp.EnableKeyword("_EMISSION");
            finishes.Add("DoorLensR",platformLamp);
            finishes.Add("DoorLensL",Art.Surface("Контроль дверей · закрыто",new Color(.27f,.045f,.035f),.05f,.52f));
            SetDoorLights(DoorPhase.Locked);

            var glass = Art.Surface("Стекло", new Color(.13f, .23f, .29f, .62f), .22f, .96f);
            glass.SetFloat("_Surface", 1f);
            glass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0f);
            glass.SetFloat("_Cull", (float)CullMode.Off);
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)RenderQueue.Transparent;
            glass.SetShaderPassEnabled("ShadowCaster", false);
            finishes.Add("Glass", glass);
        }
    }
}
