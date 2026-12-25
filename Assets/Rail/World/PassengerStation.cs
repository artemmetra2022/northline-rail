using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    internal static class PassengerStation
    {
        static readonly Color32 Ivory = Paint(0xEFE8D8,Stone);
        static readonly Color32 Iron = Paint(0x42545D,Steel);
        static readonly Color32 Roof = Paint(0x775044,Steel);
        static readonly Color32 Navy = Paint(0x16385A);
        static readonly Color32 GlassBlue = Paint(0x2F4856,Window);
        static readonly Color32 Yellow = Paint(0xFAC636);

        internal static void Build(SceneryMesh m, TrackPose pose, bool terminus)
        {
            m.Frame(pose);
            m.Box(5.98f,.15f,-62.5f,8,1.8f,161,Paint(0x90918E,Stone));
            m.Box(2.07f,.93f,-62.5f,.28f,.24f,161,Ivory);
            m.Box(2.73f,1.057f,-62.5f,.18f,.014f,161,Yellow);
            for (int z = -142; z < 18; z += 2)
            {
                m.Box(2.08f,1.058f,z,.3f,.016f,.9f,Paint(0xCF392A));
                m.Box(6.42f,1.055f,z,7,.01f,.025f,Paint(0x54504A));
            }
            for (int z = -136; z <= 14; z += 15)
            {
                m.Box(8,3.98f,z,.14f,5.9f,.14f,Iron);
                m.Box(7.4f,6.93f,z,1.32f,.11f,.11f,Iron);
                m.Box(6.92f,6.82f,z,.57f,.14f,.38f,Paint(0xEFE8D8,Fixture));
                m.Box(6.5f,1.5f,z+3,.52f,.12f,2.4f,Paint(0xA36A3B));
                m.Box(6.75f,1.84f,z+3,.1f,.43f,2.4f,Paint(0x91542E));
                for (int side = -1; side <= 1; side += 2)
                    m.Box(6.5f,1.27f,z+3+side*.96f,.45f,.45f,.09f,Iron);
            }
            for (int z = -126; z <= 14; z += 70)
            {
                m.Box(5.4f,3.42f,z,4.2f,.87f,.1f,Ivory);
                m.Box(5.4f,3.42f,z,4.14f,.8f,.14f,Navy);
                m.Box(5.4f,3.07f,z,4.14f,.07f,.15f,Yellow);
                for (int side = -1; side <= 1; side += 2)
                    m.Box(5.4f+side*1.72f,2.05f,z,.085f,2,.085f,Iron);
            }
            // A steel canopy with diagonal braces over the waiting area.
            m.Box(5.16f,5.56f,-73,5.35f,.2f,58,Iron);
            m.Box(2.52f,5.56f,-73,.12f,.29f,58,Ivory);
            for (int z = -101; z <= -45; z += 7)
            {
                m.Box(5.36f,3.26f,z,.17f,4.45f,.17f,Iron);
                m.Box(5.2f,5.32f,z,5.2f,.18f,.14f,Ivory);
                m.Beam(m.Point(5.36f,4.1f,z),m.Point(3.35f,5.34f,z),.11f,.13f,Iron);
                m.Beam(m.Point(5.36f,4.1f,z),m.Point(7.14f,5.34f,z),.11f,.13f,Iron);
            }
            var plaster = Paint(terminus ? 0xA0B7BC : 0xE2B876,Stone);
            m.Box(15.7f,3.53f,-66,12,8.6f,48,plaster);
            m.Box(15.7f,4.34f,-66,12.42f,.27f,48.5f,Ivory);
            m.Box(15.7f,7.88f,-66,12.9f,.25f,48.7f,Ivory);
            m.Face(m.Point(9.1f,8,-91),m.Point(9.1f,8,-41),m.Point(15.7f,11,-41),m.Point(15.7f,11,-91),Roof);
            m.Face(m.Point(15.7f,11,-91),m.Point(15.7f,11,-41),m.Point(22.3f,8,-41),m.Point(22.3f,8,-91),Roof);
            m.Triangle(m.Point(9.25f,8,-90),m.Point(15.7f,11,-90),m.Point(22.15f,8,-90),plaster);
            m.Triangle(m.Point(22.15f,8,-42),m.Point(15.7f,11,-42),m.Point(9.25f,8,-42),plaster);
            for (int i = -5; i <= 5; i++)
            {
                float z = -66 + 4*i;
                for (int row = 0; row < 2; row++)
                {
                    float y = 2.85f + row*3.23f;
                    bool entrance = row == 0 && Mathf.Abs(i) < 2;
                    if (entrance) y -= .43f;
                    m.Box(9.62f,y,z,.24f,entrance ? 2.82f : 2.19f,1.96f,Ivory);
                    m.Box(9.47f,y,z,.12f,entrance ? 2.75f : 1.94f,1.62f,GlassBlue);
                    m.Box(9.38f,y,z,.08f,entrance ? 2.75f : 1.94f,.075f,Ivory);
                    m.Box(9.38f,y+.4f,z,.08f,.075f,1.62f,Ivory);
                }
            }
        }
    }
}
