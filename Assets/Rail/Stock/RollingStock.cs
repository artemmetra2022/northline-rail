using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim
{
    public sealed class RollingStock : MonoBehaviour
    {
        public const float LocoLength = Line.LocoLength;
        private const float CoachPitch = 27.1f;
        private const int CoachCount = 4;
        public const float TrainLength = LocoLength + CoachPitch * CoachCount;

        private const string ModelPath = "RollingStock/";
        private readonly Dictionary<string, Material> finishes = new Dictionary<string, Material>();
        private readonly Vehicle[] vehicles = new Vehicle[CoachCount + 1];
        private RailRoute route;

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
        }

        public void Initialize(RailRoute track)
        {
            route = track;
            CreateFinishes();
            vehicles[0] = CreateVehicle(Resources.Load<StockModel>(ModelPath + "EP20"), 0);
            var coach = Resources.Load<StockModel>(ModelPath + "Coach");
            for (int i = 1; i < vehicles.Length; i++)
                vehicles[i] = CreateVehicle(coach, i);
        }

        public void ShowLoco(bool visible)
        {
            vehicles[0].Root.gameObject.SetActive(visible);
        }

        public void Place(float metres)
        {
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
                float turn = metres / vehicle.WheelRadius * Mathf.Rad2Deg;
                Quaternion spin = Quaternion.AngleAxis(turn, Vector3.right);
                for (int i = 0; i < vehicle.Bogies.Length; i++)
                {
                    TrackPose pivot = i == 0 ? front : i == vehicle.Bogies.Length - 1 ? rear : route.At(centre);
                    vehicle.Bogies[i].SetPositionAndRotation(pivot.Position, pivot.Rotation);
                    vehicle.Axles[i * 2].localRotation = spin;
                    vehicle.Axles[i * 2 + 1].localRotation = spin;
                }
            }
        }

        private Vehicle CreateVehicle(StockModel model, int index)
        {
            bool loco = index == 0;
            Transform root = new GameObject(loco ? "ЭП20-029" : $"Вагон {index}").transform;
            root.SetParent(transform, false);
            var nodes = new Dictionary<string, Transform>();
            foreach (var part in model.Parts)
            {
                string key = part.Mesh.name;
                var node = new GameObject(key);
                node.transform.SetParent(root, false);
                node.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
                var materials = new Material[part.Materials.Length];
                for (int slot = 0; slot < materials.Length; slot++)
                    materials[slot] = finishes[part.Materials[slot]];
                node.AddComponent<MeshRenderer>().sharedMaterials = materials;
                nodes.Add(key, node.transform);
            }

            var vehicle = new Vehicle
            {
                Root = root,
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
            return vehicle;
        }

        private void CreateFinishes()
        {
            var coach = Art.Surface("Вагон", Color.white, 1f, 1f);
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
            finishes.Add("Enamel", enamel);
            finishes.Add("Steel", steel);
            finishes.Add("Lamp", Art.Glow("Фары", new Color(1f, .91f, .7f), 3f));
            finishes.Add("RubyLight", Art.Glow("Габариты", new Color(.92f, .04f, .01f)));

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
