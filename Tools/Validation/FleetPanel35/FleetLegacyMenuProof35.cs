// Extra managed test linked to the ACTUAL DriverUI + FleetMenuEntry35 partial and
// the pre-existing legacy presentation boundary (CanvasDoubles + NorthLine).
using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace RailSim
{
    public sealed partial class NorthLine
    {
        int fleetEntries;
        public void OpenFleet35(){fleetEntries++;}
        static (float x,float y,float w,float h) Bounds35(RectTransform r)
        {
            float x=0,y=0,w=r.sizeDelta.x,h=r.sizeDelta.y;
            for(var p=r;p!=null;p=p.parent){x+=p.anchoredPosition.x;y-=p.anchoredPosition.y;}
            return(x,y,w,h);
        }
        internal static void FleetLegacyTest35(string folder)
        {
            var sizes=new[]{(2750,1260,0,0,0,0),(2750,1260,89,50,0,40),(1920,1080,75,0,0,32),(2340,1080,48,48,0,0),(1600,900,0,0,0,0),(1280,960,0,0,0,0),(1280,1024,0,0,0,0),(1280,800,0,0,0,16),(1180,720,0,0,0,0),(1024,768,0,0,0,0),(800,480,0,0,0,0),(800,480,43,22,12,16)};
            float smallest=float.PositiveInfinity;int cells=0;
            foreach(bool withSave in new[]{false,true})
            {
                string dir=Path.Combine(folder,withSave?"resume":"empty");Directory.CreateDirectory(dir);PlayerPrefs.D.Clear();
                var n=Boot(dir);if(withSave){n.StartTrip(false);n.Run.SetPower(.4f);Move(n.Run,132);n.Page=ScreenMode.Paused;n.SaveNow();n.SimulateMenu();}
                Assert(n.CanResume==withSave,"legacy slot fixture");
                var h=new DriverUI();n.ui.Changed=h.Rebuild;h.Initialize(n);
                foreach(var (w,he,l,r,t,b) in sizes)
                {
                    float scale=Math.Min((he-t-b)/720f,(w-l-r)/1180f);float dw=(w-l-r)/scale,dh=(he-t-b)/scale;
                    h.Layout31(dw,dh);
                    var label=h.Labels.Single(q=>q.text=="Депо   /   Новые составы");var key=label.transform.parent;var g=Bounds35(key);
                    Assert(h.ActionRects.Contains(key),"fleet button registered");
                    Assert(g.x>=0&&g.y>=0&&g.x+g.w<=dw+.001f&&g.y+g.h<=dh+.001f,"fleet button fully on safe screen");
                    float span=Math.Min(g.w,g.h)*scale;smallest=Math.Min(smallest,span);Assert(span>=44-.01f,"fleet button physical span below 44 px "+span);
                    foreach(var rr in h.ActionRects.Where(rr=>rr!=key))
                    {var z=Bounds35(rr);Assert(Math.Min(g.x+g.w,z.x+z.w)-Math.Max(g.x,z.x)<=.01f||Math.Min(g.y+g.h,z.y+z.h)-Math.Max(g.y,z.y)<=.01f,"fleet button overlaps legacy action");}
                    var before=n.vault.Read();int old=n.fleetEntries;
                    h.TapPoint31(g.x+g.w*.5f,g.y+g.h*.5f);
                    Assert(n.fleetEntries==old+1&&n.Page==ScreenMode.Menu,"registered action dispatch");
                    var after=n.vault.Read();Assert(before.Epoch==after.Epoch&&before.HighWater==after.HighWater&&n.CanResume==withSave,"legacy checkpoint not overwritten");
                    cells++;
                }
            }
            Console.WriteLine($"PASS {cells} legacy DriverUI Depot targets (12 layouts x empty/saved), actual partial FleetMenuEntry35 + CanvasDoubles coordinate dispatch; min {smallest:F2}px; {tests} checks, old save unchanged. No native Unity.");
        }
    }
    internal static class FleetLegacyMenuProof35
    {public static int Main(string[] args){NorthLine.FleetLegacyTest35(args[0]);return 0;}}
}
