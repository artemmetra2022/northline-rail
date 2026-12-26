using UnityEngine;

namespace RailSim
{
    // Reuse a short strip around the current camera, including free and trackside views.
    internal sealed class GrassVerge
    {
        const int Radius = 9;
        const int Slots = 2 * Radius + 1;
        readonly Transform[] patches = new Transform[Slots * 2];
        readonly GameObject[] clumps = new GameObject[Slots * 2];
        readonly RailRoute route;
        int previous = int.MinValue;
        JourneyId service;

        internal GrassVerge(RailRoute alignment, Transform parent, Material terrain)
        {
            route = alignment;
            var ground = Resources.Load<Material>("GrassPack/Ground");
            var prefab = Resources.Load<GameObject>("GrassPack/Verge");
            if (!prefab || !ground)
                throw new System.InvalidOperationException("GrassPack: run Northline/Prepare rendering");
            terrain.SetTexture("_GrassGround", ground.GetTexture("_BaseMap"));
            for (int i = 0; i < patches.Length; i++)
            {
                var patch = Object.Instantiate(prefab, parent, false);
                patch.SetActive(false);
                patches[i] = patch.transform;
                clumps[i] = patch.transform.Find("Close grass").gameObject;
            }
        }

        static bool Clear(int d, int side, JourneyId journey)
        {
            if (d < -305 || d >= (CapePlan.Coastal(journey) ? 5940 : 3500)) return false;
            if (d < 155 || Mathf.Abs(d-Crossing38.Site)<18) return false;
            if ((d>2740 && d<3160) || (d>5180 && d<5470)) return false;
            if (side < 0) return d<540 || d>1010;
            if (d>=ServicePlan.DeckStart-18 && d<=ServicePlan.DeckEnd+18) return false;
            return journey!=JourneyId.Meet707 || d<MeetPlan.LowJoin-35 || d>MeetPlan.HighJoin+35;
        }

        internal void Update(float focus, Vector3 eye, JourneyId journey, bool ultra, int pressure)
        {
            int centre = Mathf.FloorToInt(focus / 10f);
            if (previous != centre || service != journey)
            {
                for (int row=centre-Radius; row<=centre+Radius; row++)
                {
                    if (service==journey && previous!=int.MinValue && Mathf.Abs(row-previous)<=Radius)
                        continue;
                    int first = ((row % Slots + Slots) % Slots) * 2;
                    int d = row*10 + 5;
                    for (int j=0; j<2; j++)
                    {
                        int side = j==0 ? -1 : 1;
                        var patch = patches[first+j];
                        bool visible = Clear(d,side,journey);
                        patch.gameObject.SetActive(visible);
                        if (!visible) continue;
                        var pos = Countryside.Surface(route,side*8.05f,d);
                        var rotation = route.At(d).Rotation;
                        if ((row+j)%2==0) rotation *= Quaternion.Euler(0,180,0);
                        patch.SetPositionAndRotation(pos-Vector3.up*.025f,rotation);
                    }
                }
                previous=centre;
                service=journey;
            }
            float distance = ultra ? 50f : 10f;
            if (ultra && pressure == 1) distance = 32f;
            if (pressure >= 2) distance = 0f;
            for (int i=0; i<patches.Length; i++)
            {
                bool near = patches[i].gameObject.activeSelf &&
                    (patches[i].position-eye).sqrMagnitude < distance*distance;
                if (clumps[i].activeSelf!=near) clumps[i].SetActive(near);
            }
        }
    }
}
