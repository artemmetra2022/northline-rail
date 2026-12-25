using UnityEngine;
using UnityEngine.UI;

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

        // Original EP20-inspired dual monitor arrangement. The information layout
        // is the simulator's own, not a reconstruction of БЛОК/МСУД.
        void BuildSpeedDisplay(CabGeometry panel)
        {
            BuildMonitor(panel, 0f);
            InitInstrumentPalette30();
            Title30("СКОРОСТЬ", -.074f, .097f, .178f);
            Title30("ЛИМИТ", .111f, .097f, .132f);
            Rule30(panel, -.002f, .079f, .350f);
            // Tape travels behind a fixed index. Only ticks entirely within
            // the aperture are displayed, so no UI masking pass is needed.
            panel.Plate(tapeBack30,new Vector3(-.147f,.017f,-.020f),
                new Vector3(.067f,.116f,.001f),.003f);
            panel.Plate(tapeRule30,new Vector3(-.118f,.017f,-.0215f),
                new Vector3(.0018f,.106f,.001f));
            for(int i=0;i<tape30.Length;i++)
                tape30[i]=Display30("",-.143f,.017f,.018f,.056f,Ice);
            var cursor=new CabGeometry(owned);
            cursor.Plate(tapeAmber30,Vector3.zero,new Vector3(.013f,.004f,.001f));
            speedMark=cursor.Build(fascia,"Tape limit index",new Vector3(-.116f,.017f,-.025f));
            panel.Plate(tapeWhite30,new Vector3(-.113f,.017f,-.025f),new Vector3(.014f,.004f,.002f));
            speed=Display30("0",-.049f,.035f,.055f,.125f,Ice);
            Display30("км/ч",-.049f,-.004f,.017f,.106f,muted30);
            reverser=Display30("ВПЕРЁД",-.049f,-.032f,.018f,.131f,Aqua);

            panel.Plate(tapeRule30,new Vector3(.022f,.016f,-.021f),
                new Vector3(.0018f,.116f,.001f));
            panel.Plate(tapeBack30,new Vector3(.109f,.043f,-.020f),
                new Vector3(.137f,.063f,.001f),.006f);
            panel.Plate(tapeAmber30,new Vector3(.109f,.071f,-.022f),
                new Vector3(.126f,.003f,.001f));
            limit=Display30("60",.109f,.044f,.050f,.130f,Amber);

            var lampPosition=new Vector3(.056f,-.014f,-.022f);
            panel.Disc(tapeRule30,lampPosition,.014f,.002f);
            stopLamp=Lamp30(tapeRed30,"Stop aspect",lampPosition);
            cautionLamp=Lamp30(tapeAmber30,"Caution aspect",lampPosition);
            goLamp=Lamp30(tapeGreen30,"Clear aspect",lampPosition);
            aspect30=Display30("ХОД",.120f,-.014f,.023f,.100f,good30);
            Display30("СИГНАЛ",.120f,-.037f,.013f,.104f,muted30);

            Rule30(panel,-.002f,-.048f,.350f);
            targetTitle30=Display30("ДО ЦЕЛИ",-.172f,-.065f,.017f,.131f,muted30,TextAnchor.MiddleLeft);
            target30=Display30("—",-.040f,-.065f,.022f,.070f,Amber);
            remaining=Display30("0 м",.175f,-.065f,.025f,.177f,Ice,TextAnchor.MiddleRight);
        }

        void BuildEffortDisplay(CabGeometry panel)
        {
            BuildMonitor(panel,-.43f);
            Title30("ТЯГА / ТОРМОЗ",-.430f,.097f,.290f);
            Rule30(panel,-.430f,.079f,.350f);
            Display30("ТЯГА · КОМ.",-.599f,.061f,.019f,.220f,Ice,TextAnchor.MiddleLeft);
            traction=Display30("0%",-.261f,.061f,.027f,.100f,Aqua,TextAnchor.MiddleRight);
            tractionBar=BuildBar30(panel,.036f,tapeAqua30);
            Display30("ТОРМОЗ · КОМ.",-.599f,.013f,.019f,.232f,Ice,TextAnchor.MiddleLeft);
            braking=Display30("0%",-.261f,.013f,.027f,.100f,Amber,TextAnchor.MiddleRight);
            brakeBar=BuildBar30(panel,-.012f,tapeAmber30);
            Rule30(panel,-.430f,-.028f,.350f);
            Display30("ДВЕРИ",-.599f,-.054f,.020f,.100f,muted30,TextAnchor.MiddleLeft);
            doors30=Display30("ЗАКРЫТЫ",-.261f,-.054f,.026f,.220f,good30,TextAnchor.MiddleRight);
        }

        Transform BuildBar30(CabGeometry panel,float y,Material colour)
        {
            const float length=.340f;
            var centre=new Vector3(-.430f,y,-.021f);
            var start=centre-Vector3.right*(length*.5f);
            panel.Plate(tapeRule30,centre,new Vector3(length,.013f,.001f),.002f);
            for(int i=0;i<=10;i++)
                panel.Plate(tapeBack30,start+new Vector3(i*length/10f,0f,-.0012f),
                    new Vector3(.0016f,.013f,.001f));
            var fill=new CabGeometry(owned);
            fill.Plate(colour,Vector3.right*(length*.5f),new Vector3(length,.010f,.001f));
            return fill.Build(fascia,"Command level",start+Vector3.back*.0028f);
        }

        Transform Lamp30(Material material,string title,Vector3 spot)
        {
            var lamp=new CabGeometry(owned);
            lamp.Disc(material,Vector3.zero,.0105f,.002f);
            return lamp.Build(fascia,title,spot+Vector3.back*.003f);
        }

        // Relative command and actuator response, not measured pressures.
        // Keep the familiar camera-visible round faces above the door keys.
        Transform BuildManometer(CabGeometry panel,float x,string caption)
        {
            Display30(caption,x,.108f,.020f,.190f,Ice);
            var centre=new Vector3(x,.008f,-.024f);
            panel.Disc(gasket,centre+Vector3.forward*.022f,.092f,.031f,.004f);
            panel.Disc(aluminium,centre+Vector3.forward*.006f,.084f,.007f,.002f);
            panel.Disc(graphite,centre+Vector3.forward*.003f,.080f,.004f);
            panel.Disc(tapeBack30,centre,.076f,.003f);
            for(int i=0;i<=20;i++)
            {
                var rotation=DialAngle(i/20f);
                bool major=i%5==0;
                var radial=rotation*Vector3.up;
                panel.Plate(major?tapeWhite30:tapeRule30,centre+radial*(major?.064f:.067f)+Vector3.back*.003f,
                    new Vector3(major?.0025f:.0015f,major?.012f:.006f,.001f),orientation:rotation);
                if(major)
                {
                    Vector3 pos=centre+radial*.047f+Vector3.back*.006f;
                    Display30((i*5).ToString(),pos.x,pos.y,.016f,.040f,Ice,depth:pos.z);
                }
            }
            Text value=Display30("0%",x,-.041f,.024f,.102f,Amber,depth:-.033f);
            if(x<.43f)commandGauge30=value;else cylinderGauge30=value;
            panel.Disc(aluminium,centre+Vector3.back*.010f,.011f,.006f,.001f);
            panel.Disc(graphite,centre+Vector3.back*.013f,.006f,.003f);
            var needle=new CabGeometry(owned);
            needle.Plate(tapeAmber30,Vector3.up*.030f,new Vector3(.0035f,.071f,.0025f),.001f);
            return needle.Build(fascia,caption,centre+Vector3.back*.007f);
        }
    }
}
