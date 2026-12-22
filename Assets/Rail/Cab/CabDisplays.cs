using UnityEngine;

namespace RailSim
{
    public sealed partial class DriverCab
    {
        void BuildMonitor(CabGeometry panel, float x)
        {
            panel.Plate(gasket, new Vector3(x, 0f, .001f), new Vector3(.405f, .258f, .027f), .015f, .004f);
            panel.Plate(graphite, new Vector3(x, .014f, -.013f), new Vector3(.389f, .208f, .006f), .009f, .002f);
            panel.Plate(glass, new Vector3(x, .014f, -.017f), new Vector3(.378f, .196f, .004f), .005f);
            for (int i = 0; i < 10; ++i)
            {
                float key = x + (i - 4.5f) * .037f;
                panel.Plate(graphite, new Vector3(key, -.108f, -.016f), new Vector3(.030f, .021f, .009f), .003f, .0015f);
                panel.Plate(i == 0 ? cyan : aluminium, new Vector3(key, -.108f, -.021f),
                    new Vector3(.010f, .002f, .001f));
            }
        }

        void BuildSpeedDisplay(CabGeometry panel)
        {
            BuildMonitor(panel, 0f);
            var origin = new Vector3(-.092f, .014f, -.020f);
            for (int i = 0; i <= 40; ++i)
            {
                bool major = i % 4 == 0;
                var orientation = DialAngle(i / 40f);
                panel.Plate(major ? ivory : divisions,
                    origin + orientation * Vector3.up * (major ? .079f : .082f),
                    new Vector3(major ? .0032f : .002f, major ? .012f : .006f, .001f),
                    orientation: orientation);
            }
            var marker = new CabGeometry(owned);
            marker.Plate(honey, Vector3.up * .079f, new Vector3(.005f, .019f, .001f));
            speedMark = marker.Build(fascia, "Speed index", origin + Vector3.back * .002f);
            speed = Label("0", new Vector3(-.092f, .024f, -.022f), .059f, .12f, Ice);
            Label("км/ч", new Vector3(-.092f, -.014f, -.022f), .016f, .07f, Ice);
            reverser = Label("НЕЙТРАЛЬ", new Vector3(-.092f, -.051f, -.022f), .016f, .15f, Aqua);

            var restriction = new Vector3(.048f, .059f, -.020f);
            panel.Disc(red, restriction, .039f, .001f);
            panel.Disc(ivory, restriction + Vector3.back * .0014f, .033f, .001f);
            limit = Label("60", restriction + Vector3.back * .003f, .030f, .07f, Ink);
            Label("СИГНАЛ", new Vector3(.138f, .089f, -.022f), .013f, .085f, Ice);
            var lampPosition = new Vector3(.138f, .050f, -.021f);
            panel.Disc(divisions, lampPosition, .027f, .002f);
            var stop = new CabGeometry(owned);
            stop.Disc(red, Vector3.zero, .021f, .003f);
            stopLamp = stop.Build(fascia, "Stop aspect", lampPosition + Vector3.back * .002f);
            var caution = new CabGeometry(owned);
            caution.Disc(honey, Vector3.zero, .021f, .003f);
            cautionLamp = caution.Build(fascia, "Caution aspect", lampPosition + Vector3.back * .002f);
            var clear = new CabGeometry(owned);
            clear.Disc(green, Vector3.zero, .021f, .003f);
            goLamp = clear.Build(fascia, "Clear aspect", lampPosition + Vector3.back * .002f);

            panel.Plate(divisions, new Vector3(.093f, .010f, -.020f), new Vector3(.165f, .0018f, .001f));
            Label("ДО ЦЕЛИ", new Vector3(.094f, -.010f, -.022f), .015f, .16f, Aqua);
            remaining = Label("0 м", new Vector3(.094f, -.046f, -.022f), .035f, .17f, Ice);
        }

        void BuildEffortDisplay(CabGeometry panel)
        {
            BuildMonitor(panel, -.43f);
            traction = Label("0 %", new Vector3(-.354f, .080f, -.022f), .028f, .15f, Aqua, TextAnchor.MiddleRight);
            braking = Label("0 %", new Vector3(-.354f, -.011f, -.022f), .028f, .15f, Amber, TextAnchor.MiddleRight);
            Label("ТЯГА", new Vector3(-.506f, .080f, -.022f), .021f, .15f, Ice, TextAnchor.MiddleLeft);
            Label("ТОРМОЗ", new Vector3(-.506f, -.011f, -.022f), .021f, .15f, Ice, TextAnchor.MiddleLeft);
            tractionBar = BuildBar(panel, .045f, cyan);
            brakeBar = BuildBar(panel, -.046f, honey);
        }

        Transform BuildBar(CabGeometry panel, float y, Material colour)
        {
            const float length = .304f;
            var background = new Vector3(-.430f, y, -.020f);
            var start = background - Vector3.right * (length / 2f);
            panel.Plate(divisions, background, new Vector3(length, .020f, .001f));
            for (int i = 0; i <= 10; ++i)
            {
                panel.Plate(ivory, start + new Vector3(i * length / 10f, -.016f, 0f),
                    new Vector3(.0015f, i % 5 == 0 ? .008f : .004f, .001f));
            }
            var fill = new CabGeometry(owned);
            fill.Plate(colour, Vector3.right * (length / 2f), new Vector3(length, .020f, .001f));
            return fill.Build(fascia, "Command level", start + Vector3.back * .0015f);
        }

        Transform BuildManometer(CabGeometry panel, float x, string caption)
        {
            Label(caption, new Vector3(x, .108f, -.013f), .015f, .19f, Ice);
            var centre = new Vector3(x, .001f, -.024f);
            panel.Disc(gasket, centre + Vector3.forward * .022f, .092f, .031f, .004f);
            panel.Disc(aluminium, centre + Vector3.forward * .006f, .084f, .007f, .002f);
            panel.Disc(graphite, centre + Vector3.forward * .003f, .080f, .004f);
            panel.Disc(ivory, centre, .076f, .003f);
            for (int i = 0; i <= 30; ++i)
            {
                var rotation = DialAngle(i / 30f);
                bool major = i % 5 == 0;
                float markRadius = major ? .065f : .068f;
                var radial = rotation * Vector3.up;
                panel.Plate(gasket, centre + radial * markRadius + Vector3.back * .003f,
                    new Vector3(major ? .0025f : .0013f, major ? .012f : .006f, .001f), orientation: rotation);
                if (major)
                {
                    Label((i / 5).ToString(), centre + radial * .049f + Vector3.back * .003f,
                        .017f, .021f, Ink);
                }
            }
            Label("бар", centre + new Vector3(0f, -.040f, -.003f), .015f, .06f, Ink);
            panel.Disc(aluminium, centre + Vector3.back * .010f, .011f, .006f, .001f);
            panel.Disc(graphite, centre + Vector3.back * .013f, .007f, .003f);
            var needle = new CabGeometry(owned);
            needle.Plate(vermilion, Vector3.up * .022f, new Vector3(.004f, .085f, .002f), .0015f);
            return needle.Build(fascia, caption, centre + Vector3.back * .006f);
        }
    }
}
