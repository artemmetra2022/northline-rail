using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static RailSim.SceneryMesh;

namespace RailSim
{
    public sealed class RailWorld : MonoBehaviour
    {
        readonly List<(GameObject group, float centre, float range)> areas =
            new List<(GameObject, float, float)>();
        readonly List<(MeshRenderer green, MeshRenderer warning)> controlled =
            new List<(MeshRenderer, MeshRenderer)>();
        readonly List<Mesh> meshes = new List<Mesh>();
        RailRoute route;
        Material corridor, lettering, green, yellow, red;
        Texture2D grain;
        float lastView = float.NegativeInfinity;
        bool lastUltra, lastRed;

        public void Initialize(RailRoute alignment)
        {
            route = alignment;
            grain = CreateSurfaceGrain();
            corridor = new Material(Resources.Load<Shader>("Corridor"));
            corridor.SetTexture("_Grain",grain);
            lettering = new Material(Resources.Load<Shader>("StationType"));
            UpdateFont(Art.Font);
            Font.textureRebuilt += UpdateFont;
            green = Art.Glow("Clear", new Color(.035f,1,.48f),3);
            yellow = Art.Glow("Caution", new Color(1,.58f,.01f),3);
            red = Art.Glow("Stop", new Color(1,.025f,.008f),3);

            var m = new SceneryMesh(meshes);
            for (int d = -350; d < 3650; d += 100)
            {
                var part = Area("Line " + d, d+50, 50);
                Countryside.Section(m,route,d);
                m.Flush(part,"Land and forest",corridor);
                TrackWorks.Line(m,route,d);
                m.Flush(part,"Permanent way",corridor);
                TrackWorks.CloseDetails(m,route,d);
                Countryside.Verge(m,route,d);
                var detail = m.Flush(part,"Clips and grasses",corridor,false);
                areas.Add((detail.gameObject,d+50,-1));
            }
            Station(m,0,"СОСНОВАЯ");
            Station(m,Line.Terminus,"ОЗЁРНАЯ");
            Signal(m,Line.Departure,green);
            Signal(m,Line.Distant,yellow);
            Signal(m,Line.Signal,red);
            Signal(m,Line.Exit,red);
            foreach (int d in new[] { 28,360,2220,2650 })
                Board(m,d,Line.Limit(d).ToString(),false);
            Board(m,Line.Terminus+Line.LocoLength/2,"ОП",true);
            UpdateView(0,true,false);
        }

        Transform Area(string title, float centre, float extent)
        {
            var root = new GameObject(title);
            root.transform.SetParent(transform,false);
            areas.Add((root,centre,extent));
            return root.transform;
        }

        public void UpdateView(float metres, bool ultra, bool redSignal)
        {
            bool initial = float.IsNegativeInfinity(lastView);
            if (initial || lastRed != redSignal)
            {
                foreach (var lights in controlled)
                {
                    lights.green.enabled = !redSignal;
                    lights.warning.enabled = redSignal;
                }
                lastRed = redSignal;
            }
            if (Mathf.Abs(lastView - metres) < 10 && ultra == lastUltra) return;
            lastView = metres;
            lastUltra = ultra;
            foreach (var area in areas)
            {
                float radius = area.range < 0 ? (ultra ? 240 : 135) : area.range + (ultra ? 1300 : 730);
                bool visible = Mathf.Abs(metres - area.centre) <= radius;
                if (area.group.activeSelf != visible) area.group.SetActive(visible);
            }
        }

        void Station(SceneryMesh m, int stop, string title)
        {
            var root = Area(title,stop-62,82);
            PassengerStation.Build(m,route.At(stop),stop != 0);
            m.Flush(root,title,corridor);
            for (int d = -126; d <= 14; d += 70)
                Label(root,route.At(stop+d),5.4f,3.46f,-.09f,title,.091f,Color.white);
        }

        void Board(SceneryMesh m, int d, string text, bool stopping)
        {
            var root = Area(text,d,0);
            var pose = route.At(d);
            m.Frame(pose);
            m.Box(2.93f,.74f,0,.1f,3.14f,.1f,Paint(0x73767B,Steel));
            m.Box(2.93f,2.4f,0,1.02f,.87f,.11f,Paint(stopping ? 0xECEADE : 0x2B333A));
            m.Box(2.93f,2.4f,-.059f,.92f,.77f,.02f,Paint(stopping ? 0x153768 : 0xFCDA43));
            m.Flush(root,"Marker",corridor);
            Label(root,pose,2.93f,2.4f,-.083f,text,.065f,stopping ? Color.white : Color.black);
        }

        void Label(Transform root, TrackPose pose, float x, float y, float z, string title, float size, Color ink)
        {
            var label = new GameObject(title);
            label.transform.SetParent(root,false);
            label.transform.SetPositionAndRotation(pose.Position + pose.Rotation * new Vector3(x,y,z),pose.Rotation);
            var type = label.AddComponent<TextMesh>();
            type.font = Art.Font;
            type.anchor = TextAnchor.MiddleCenter;
            type.fontSize = 64;
            type.characterSize = size;
            type.color = ink;
            type.text = title;
            var renderer = label.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = lettering;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        void UpdateFont(Font font)
        {
            if (font == Art.Font) lettering.mainTexture = font.material.mainTexture;
        }

        void Signal(SceneryMesh m, int d, Material restrictive)
        {
            var root = Area("Signal " + d,d,0);
            m.Frame(route.At(d));
            var charcoal = Paint(0x232527);
            m.Box(3.2f,.02f,0,.53f,1.56f,.59f,Paint(0x838579));
            m.Box(3.2f,2.48f,0,.22f,5.5f,.22f,Paint(0xD6D5CD));
            m.Box(3.2f,4.91f,-.15f,.69f,1.79f,.25f,charcoal);
            for (int i = 0; i < 3; i++)
                m.Box(3.2f,4.59f+i*.54f,-.39f,.48f,.05f,.37f,charcoal);
            m.Flush(root,"Mast",corridor);
            bool fixedAspect = d == Line.Departure || d == Line.Exit;
            if (fixedAspect)
            {
                Lens(m,root,restrictive == green ? 5.45f : 4.37f,restrictive);
                return;
            }
            var clear = Lens(m,root,5.45f,green);
            var warning = Lens(m,root,restrictive == red ? 4.37f : 4.91f,restrictive);
            controlled.Add((clear,warning));
        }

        MeshRenderer Lens(SceneryMesh m, Transform root, float y, Material glass)
        {
            Vector3 centre = m.Point(3.2f,y,-.29f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12;
                float b = (i+1) * Mathf.PI / 12;
                m.Triangle(centre, m.Point(3.2f + Mathf.Sin(a)*.194f,y + Mathf.Cos(a)*.194f,-.29f),
                    m.Point(3.2f + Mathf.Sin(b)*.194f,y + Mathf.Cos(b)*.194f,-.29f), Paint(0xFFFFFF));
            }
            return m.Flush(root,"Lens",glass,false);
        }

        // RGB stores fine grit, larger patches and the bevelled edges of individual ballast stones.
        static Texture2D CreateSurfaceGrain()
        {
            const int size = 256, cells = 32;
            var tile = new Texture2D(size,size,TextureFormat.RGBA32,true,true)
            {
                name = "Ballast and grit", anisoLevel = 4, filterMode = FilterMode.Trilinear
            };
            var random = new System.Random(178);
            var seeds = new Vector2[cells*cells];
            var tones = new byte[seeds.Length];
            for (int i = 0; i < seeds.Length; i++)
            {
                seeds[i] = new Vector2((float)random.NextDouble(),(float)random.NextDouble());
                tones[i] = (byte)random.Next(84,242);
            }
            var pixels = new Color32[size*size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 pixel = new Vector2(x,y) * (cells / (float)size);
                int winner = 0;
                float closest = 8, second = 8;
                for (int row = (int)pixel.y-1; row <= (int)pixel.y+1; row++)
                for (int col = (int)pixel.x-1; col <= (int)pixel.x+1; col++)
                {
                    int i = ((row + cells) % cells) * cells + (col + cells) % cells;
                    float distance = (seeds[i] + new Vector2(col,row) - pixel).sqrMagnitude;
                    if (distance < closest)
                    {
                        second = closest;
                        closest = distance;
                        winner = i;
                    }
                    else if (distance < second) second = distance;
                }
                byte bevel = (byte)(tones[winner] * Mathf.Clamp01((second - closest) * 11));
                pixels[y*size+x] = new Color32((byte)random.Next(256),tones[winner],bevel,255);
            }
            tile.SetPixels32(pixels);
            tile.Apply(true,true);
            return tile;
        }

        void OnDestroy()
        {
            Font.textureRebuilt -= UpdateFont;
            foreach (Mesh mesh in meshes)
                Destroy(mesh);
            Destroy(grain);
            Destroy(corridor);
            Destroy(lettering);
        }
    }
}
