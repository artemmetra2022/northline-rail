using UnityEngine;

namespace RailSim
{
    public sealed partial class DriverCab
    {
        const float Centre = -.75f;

        void BuildShell()
        {
            var shell = new CabGeometry(owned);
            shell.Plate(liner, new Vector3(Centre, .515f, 0f), new Vector3(3.1f, .15f, 2.4f));
            shell.Plate(gasket, new Vector3(Centre, -1.53f, 0f), new Vector3(3.1f, .1f, 2.75f));
            shell.Plate(liner, new Vector3(Centre, -.55f, -1.15f), new Vector3(3.1f, 2.15f, .08f));
            shell.Plate(graphite, new Vector3(Centre, .412f, .986f), new Vector3(2.94f, .104f, .185f), .02f, .007f);
            shell.Plate(console, new Vector3(Centre, -.332f, 1.218f), new Vector3(2.98f, .205f, .124f), .028f, .009f);
            shell.Plate(gasket, new Vector3(Centre, -.232f, 1.233f), new Vector3(2.94f, .037f, .090f));
            shell.Plate(gasket, new Vector3(Centre, .068f, 1.121f), new Vector3(.039f, .68f, .052f),
                .007f, .002f, Quaternion.Euler(-19f, 0f, 0f));

            for (int side = -1; side <= 1; side += 2)
            {
                float x = Centre + 1.51f * side;
                var slope = Quaternion.Euler(-19f, 0f, 0f);
                shell.Plate(liner, new Vector3(x, -.895f, .033f), new Vector3(.098f, 1.275f, 2.4f));
                shell.Plate(graphite, new Vector3(x, -.265f, .10f), new Vector3(.160f, .062f, 2.23f), .01f);
                shell.Plate(liner, new Vector3(x, .41f, -.02f), new Vector3(.132f, .135f, 2.20f));
                shell.Plate(liner, new Vector3(x, 0f, -.70f), new Vector3(.112f, .82f, .9f));
                shell.Plate(gasket, new Vector3(x, .05f, -.244f), new Vector3(.125f, .68f, .035f));
                shell.Plate(liner, new Vector3(x - side * .06f, .078f, 1.094f),
                    new Vector3(.17f, .86f, .204f), .04f, .012f, slope);
                shell.Plate(gasket, new Vector3(x - side * .146f, .070f, 1.135f),
                    new Vector3(.038f, .68f, .080f), .01f, .003f, slope);
                shell.Plate(gasket, new Vector3(x - side * .03f, .074f, .99f),
                    new Vector3(.095f, .734f, .05f), .018f, .006f, slope);
                float windowX = Centre + .666f * side;
                shell.Rod(gasket, new Vector3(windowX - .631f, .343f, .941f),
                    new Vector3(windowX + .631f, .343f, .941f), .025f);
                shell.Plate(graphite, new Vector3(windowX, .307f, .947f),
                    new Vector3(1.235f, .064f, .009f), .008f);
                shell.Plate(aluminium, new Vector3(windowX, .275f, .947f),
                    new Vector3(1.238f, .005f, .010f));
                shell.Plate(gasket, new Vector3(windowX, .272f, .937f),
                    new Vector3(.09f, .018f, .024f), .008f, .004f);
                BuildWiper(shell, windowX, side);
            }

            shell.Plate(console, new Vector3(Centre, -1.04f, 1.02f), new Vector3(2.98f, 1.06f, .69f), .035f, .012f);
            shell.Plate(console, new Vector3(Centre, -.623f, .785f), new Vector3(2.955f, .123f, .878f), .037f, .015f);
            shell.Plate(gasket, new Vector3(Centre, -.591f, .372f), new Vector3(2.925f, .074f, .094f), .026f, .015f);
            shell.Plate(graphite, new Vector3(Centre, -.357f, 1.118f), new Vector3(2.89f, .187f, .27f));
            for (int i = 0; i < 9; ++i)
            {
                float x = (i - 4f) * .056f;
                shell.Plate(gasket, new Vector3(x, -.551f, .735f), new Vector3(.047f, .025f, .046f), .004f);
                shell.Plate(i == 0 ? vermilion : graphite, new Vector3(x, -.534f, .735f),
                    new Vector3(.038f, .027f, .041f), .004f, .002f, Quaternion.Euler(-13f, 0f, 0f));
                shell.Plate(i == 0 ? red : ivory, new Vector3(x, -.520f, .731f), new Vector3(.018f, .002f, .004f));
            }
            BuildLeverBase(shell, -.408f);
            BuildLeverBase(shell, .408f);
            shell.Build(transform, "Cab shell", Vector3.zero);
        }

        void BuildWiper(CabGeometry shell, float x, int side)
        {
            var pivot = new Vector3(x + side * .46f, -.228f, 1.236f);
            var joint = new Vector3(x, -.174f, 1.210f);
            shell.Disc(graphite, pivot, .029f, .060f);
            shell.Disc(aluminium, pivot + Vector3.back * .031f, .011f, .007f);
            shell.Rod(gasket, pivot, joint, .008f);
            shell.Rod(graphite, pivot + Vector3.up * .016f, joint + Vector3.up * .009f, .004f);
            shell.Plate(gasket, joint, new Vector3(.078f, .023f, .023f), .005f);
            shell.Plate(gasket, joint + Vector3.up * .014f, new Vector3(.89f, .010f, .014f), .004f);
        }

        void BuildLeverBase(CabGeometry shell, float x)
        {
            shell.Plate(graphite, new Vector3(x, -.559f, .565f), new Vector3(.175f, .052f, .29f), .014f, .005f);
            shell.Plate(gasket, new Vector3(x, -.532f, .565f), new Vector3(.045f, .005f, .241f));
            for (int i = -4; i <= 4; ++i)
            {
                shell.Plate(aluminium, new Vector3(x + .049f, -.532f, .565f + i * .027f),
                    new Vector3(i == 0 ? .032f : .017f, .003f, .004f));
            }
        }

        Transform BuildLever(float x, Material grip)
        {
            var lever = new CabGeometry(owned);
            lever.Rod(aluminium, Vector3.zero, .139f * Vector3.up, .014f);
            lever.Rod(gasket, Vector3.up * .001f, Vector3.up * .052f, .023f);
            lever.Plate(grip, new Vector3(0f, .139f, 0f), new Vector3(.122f, .056f, .069f), .021f, .012f);
            lever.Plate(aluminium, new Vector3(0f, .139f, -.034f), new Vector3(.074f, .012f, .004f), .005f);
            return lever.Build(transform, "Controller", new Vector3(x, -.538f, .565f));
        }

        void BuildDesk(CabGeometry panel)
        {
            panel.Plate(console, new Vector3(Centre, 0f, .075f), new Vector3(2.93f, .351f, .13f), .028f, .008f);
            panel.Plate(graphite, new Vector3(Centre, .157f, .055f), new Vector3(2.94f, .049f, .187f), .015f, .010f);
            panel.Plate(aluminium, new Vector3(Centre, .145f, -.039f), new Vector3(2.87f, .003f, .002f));
            panel.Plate(graphite, new Vector3(.432f, 0f, .003f), new Vector3(.405f, .258f, .022f), .013f, .005f);
            for (int i = 0; i < 6; ++i)
            {
                float x = .27f + i * .065f;
                panel.Plate(gasket, new Vector3(x, -.109f, -.010f), new Vector3(.046f, .023f, .012f), .004f, .002f);
                panel.Plate(i == 0 ? green : aluminium, new Vector3(x, -.109f, -.016f), new Vector3(.026f, .007f, .003f));
            }
            foreach (float x in new[] { -.647f, -.215f, .215f, .647f })
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var screw = new Vector3(x, .116f * side, .008f);
                    panel.Disc(aluminium, screw, .006f, .005f, .001f);
                    panel.Plate(gasket, screw + Vector3.back * .0028f, new Vector3(.008f, .0015f, .0008f),
                        orientation: Quaternion.Euler(0f, 0f, 35f * side));
                }
            }
            panel.Plate(gasket, new Vector3(-.821f, .082f, .002f), new Vector3(.275f, .075f, .019f), .007f, .002f);
            Label("ЭП20-029", new Vector3(-.821f, .082f, -.009f), .038f, .25f, Ice);
            for (int i = 0; i < 6; ++i)
            {
                panel.Plate(graphite, new Vector3(-.821f, .009f - i * .021f, -.001f),
                    new Vector3(.262f, .013f, .023f), .004f, .002f);
            }
            for (int i = 0; i < 3; ++i)
            {
                float x = -1.22f - i * .354f;
                panel.Plate(graphite, new Vector3(x, 0f, .002f), new Vector3(.326f, .249f, .026f), .014f, .006f);
                panel.Plate(gasket, new Vector3(x, .012f, -.012f), new Vector3(.29f, .181f, .008f), .008f);
                for (int button = -2; button <= 2; ++button)
                {
                    panel.Plate(console, new Vector3(x + button * .055f, -.10f, -.017f),
                        new Vector3(.036f, .019f, .018f), .003f, .001f);
                }
            }
        }
    }
}
