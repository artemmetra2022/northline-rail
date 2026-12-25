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

            // The desk is a separate, moulded assembly below the glazing.
            BuildDeskBody30(shell);
            BuildLeverBase(shell, -.408f);
            BuildLeverBase(shell, .408f);
            shell.Plate(cabBulb,new Vector3(Centre,.426f,-.21f),new Vector3(.41f,.022f,.26f),.015f);
            shell.Build(transform, "Cab shell", Vector3.zero);
        }

        void BuildWiper(CabGeometry shell, float x, int side)
        {
            var origin=new Vector3(x,-.228f,1.236f);var plane=Quaternion.Euler(-GlassKinematics.Tilt,0,0);
            var pivot=new Vector3(side*GlassKinematics.Pivot,0,0);var joint=new Vector3(0,GlassKinematics.JointY,0);
            shell.Disc(graphite,origin+plane*pivot,.029f,.060f);
            shell.Disc(aluminium,origin+plane*pivot+Vector3.back*.031f,.011f,.007f);
            // The pivots, moving blades and analytic clearing mask all inhabit
            // this same raked pane, rather than a vertical screen-space plane.
            var mount=new GameObject("Wiper linkage plane").transform;mount.SetParent(transform,false);
            mount.localPosition=origin;mount.localRotation=plane;
            var arm=new CabGeometry(owned);arm.Rod(gasket,Vector3.zero,joint-pivot,.008f);
            arm.Rod(graphite,Vector3.up*.016f,joint-pivot+Vector3.up*.009f,.004f);
            int i=side<0?0:1;wiperArms[i]=arm.Build(mount,"Wiper arm",pivot);
            var head=new CabGeometry(owned);head.Plate(gasket,Vector3.zero,new Vector3(.078f,.023f,.023f),.005f);
            head.Plate(gasket,Vector3.up*GlassKinematics.BladeY,new Vector3(GlassKinematics.HalfBlade*2,.010f,.014f),.004f);
            wiperBlades[i]=head.Build(wiperArms[i],"Wiper blade",joint-pivot);
        }

        void BuildDesk(CabGeometry panel)
        {
            // Independently moulded instrument surround and assistant's wing.
            panel.Plate(console, new Vector3(-.005f, 0f, .063f), new Vector3(1.43f, .345f, .135f), .032f, .012f);
            panel.Plate(graphite, new Vector3(-.005f, .154f, .034f), new Vector3(1.435f, .044f, .17f), .014f, .008f);
            panel.Plate(console, new Vector3(-1.48f, -.009f, .080f), new Vector3(1.48f, .317f, .119f), .029f, .012f);
            panel.Plate(graphite, new Vector3(-1.48f, .144f, .055f), new Vector3(1.47f, .037f, .146f), .012f, .007f);
            panel.Plate(graphite, new Vector3(.432f, 0f, .003f), new Vector3(.405f, .258f, .022f), .013f, .005f);
            BuildDeskKey(CabControl.DoorOpen,  .299f, -.119f, .153f, "ОТКР.");
            BuildDeskKey(CabControl.DoorClose, .550f, -.119f, .153f, "ЗАКР.");
            BuildDoorProofLamp(panel);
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
            panel.Plate(graphite, new Vector3(-.923f, -.017f, .002f), new Vector3(.43f, .266f, .021f), .015f, .006f);
            BuildDeskKey(CabControl.Direction, -.80f, .068f, .19f, "РЕВЕРС");
            BuildDeskKey(CabControl.Emergency, -1.04f, .068f, .19f, "ЭКСТР.");
            BuildDeskKey(CabControl.Horn, -.80f, -.034f, .19f, "ГУДОК");
            BuildDeskKey(CabControl.Wipers, -.80f, -.109f, .19f, "ЩЁТКИ");
            BuildDeskKey(CabControl.Headlamps,-1.04f,-.034f,.19f,"ФАРЫ");
            BuildDeskKey(CabControl.CabLamp,-1.04f,-.109f,.19f,"СВЕТ");
            for (int i = 0; i < 2; ++i)
            {
                float x = -1.42f - i * .435f;
                panel.Plate(graphite, new Vector3(x, 0f, .002f), new Vector3(.388f, .249f, .026f), .014f, .006f);
                panel.Plate(gasket, new Vector3(x, .012f, -.012f), new Vector3(.352f, .181f, .008f), .008f);
                // Blank removable cover rather than dummy unimplemented keys.
                panel.Plate(console, new Vector3(x, -.003f, -.018f), new Vector3(.347f, .205f, .010f), .012f, .004f);
                foreach (float dx in new[] { -.151f, .151f })
                    foreach (float dy in new[] { -.082f, .082f })
                        panel.Disc(aluminium, new Vector3(x + dx, dy, -.025f), .005f, .003f);
                if(i==0)
                {
                    panel.Plate(graphite, new Vector3(x, .054f, -.027f), new Vector3(.265f, .067f, .012f), .008f, .003f);
                    Label("ЭП20-029", new Vector3(x, .054f, -.035f), .028f, .24f, Ice);
                    // Reuse the formerly blank removable cover, below the existing ID plate.
                    // Keep cap and label ahead of that cover even at full 7 mm depression.
                    BuildDeskKey(CabControl.Pantograph,x,-.045f,.252f,"ПАНТОГРАФ",-.043f);
                }
            }
        }
    }
}
