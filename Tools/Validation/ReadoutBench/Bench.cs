// Real DriverUI.UpdateReadouts, with test-only UI and time adapters.
// CPU and GC metrics are for this managed code path, not an Android/Unity Player.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal static class BenchEntry
    {
        public static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
            bool compare=args[0]=="compare";
            // One warmup run before measurements.
            NorthLine.BenchOne(60,JourneyId.Clear,false,false,0);
            for(int repeat=0;repeat<(compare?1:3);repeat++)
                foreach(int rate in new[]{30,60,120})
                {
                    for(int j=0;j<5;j++)NorthLine.BenchOne(rate,(JourneyId)j,false,compare,repeat+1);
                    NorthLine.BenchOne(rate,JourneyId.Clear,true,compare,repeat+1);
                }
        }
        internal static void Require(bool good,string why){if(!good)throw new InvalidOperationException(why);}
    }

    public sealed partial class DriverUI
    {
        void HashGraphics(BinaryWriter w,Graphic x)
        {
            w.Write((bool)x);
            if(!x)return;
            w.Write(x.gameObject.activeInHierarchy);w.Write(x.color.r);w.Write(x.color.g);w.Write(x.color.b);w.Write(x.color.a);
        }
        void HashRect(BinaryWriter w,RectTransform x)
        {
            w.Write((bool)x);
            if(!x)return;
            w.Write(x.gameObject.activeInHierarchy);
            w.Write(x.sizeDelta.x);w.Write(x.sizeDelta.y);w.Write(x.anchoredPosition.x);w.Write(x.anchoredPosition.y);
        }
        internal void HashReadouts(IncrementalHash sha,MemoryStream buf,BinaryWriter w)
        {
            buf.Position=0;buf.SetLength(0);
            foreach(var t in Labels){w.Write(t.text??"");HashGraphics(w,t);}
            HashGraphics(w,lamp);HashGraphics(w,middleTick);HashGraphics(w,lakeTick);HashGraphics(w,doorSurface);
            HashRect(w,bar);HashRect(w,powerHandle);HashRect(w,brakeHandle);HashRect(w,open);HashRect(w,serviceView);HashRect(w,cue);
            w.Flush();sha.AppendData(buf.GetBuffer(),0,(int)buf.Length);
        }
    }

    public sealed partial class NorthLine
    {
        static void BenchPilot(Trip t,int step)
        {
            if(t.CanCloseDoors){t.CloseDoors();return;}
            if((t.CanServeGoal || !t.OriginServed && t.Elapsed<.04f) && t.CanOpenDoors){t.OpenDoors();return;}
            if(t.State!=RunState.Driving || step%10!=0)return;
            t.NextTarget(out float range,out int limit);
            double k=Math.Max(0,limit-3)/3.6;
            double v=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);
            float e=(float)v-t.Speed;
            t.SetBrake(v==0?.8f:Math.Max(0f,-e*.75f));t.SetPower(Math.Max(0,e*.7f));
        }

        static Trip Fixture(int i)
        {
            // Use valid snapshots spanning typical and midpoint values; no
            // randomized seed or impossible simultaneous traction and braking.
            var t=new Trip(false);var s=t.Snapshot();
            float frac=(i%21-10)*.00001f;
            int k=(i/21)%16;
            float[] positions={0,1.5f,359.5f,360,360.5f,999.5f,1500.5f,1999.994f,1999.995f,2000f,2000.005f,2991.5f,2999.95f,3000,3000.05f,3001.5f};
            s.Position=positions[k]+frac;s.Elapsed=22+i/20f;
            s.Direction=(i%5==1?-1:1);
            s.Speed=(i%7==0?0:((i%200)*.5f+frac)/3.6f)*s.Direction;s.Peak=Math.Abs(s.Speed)*3.6f;
            s.Power=i%3==0?(i%100+.5f)*.01f:0;
            s.Brake=s.Power==0?(i%100+.5f)*.01f:0;
            if(i%11==0){s.Emergency=true;s.Emergencies=1;s.Brake=1;s.Power=0;}
            BenchEntry.Require(Trip.TryRestore(s,out t),"bad stress fixture "+i);
            return t;
        }

        internal static void BenchOne(int rate,JourneyId j,bool stress,bool compare,int repeat)
        {
            var n=new NorthLine{Page=ScreenMode.Running,Run=new Trip(j),Ultra=true,FrameCap=rate};
            var hud=new DriverUI();n.ui.Changed=hud.Rebuild;
            UnityEngine.Time.unscaledTime=0;
            hud.Initialize(n);
            int steps=0,frames=0,updates=0,acc=0;
            long time=0,allocated=0,assignments=0,activation=0;
            long before=0,stamp=0;
            using(var sha=IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            using(var bytes=new MemoryStream(8192))
            using(var writer=new BinaryWriter(bytes))
            {
                CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
                // Warm the actual method and its formatting / property paths.
                for(int i=0;i<60;i++){UnityEngine.Time.unscaledTime=i*.07f;hud.UpdateReadouts();}
                UnityEngine.Time.unscaledTime=5;
                bool paused=false;
                while((stress?frames<rate*200:(!n.Run.Finished && steps<60000)))
                {
                    if(stress)
                    {
                        n.Run=Fixture(frames);
                        if(frames%400==0)
                        {
                            n.CabFocus=!n.CabFocus;
                            n.ToggleDoorCamera();
                            n.ToggleHeadlamps();n.ToggleWeatherWipers();
                            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(frames%800==0?"ru-RU":"en-US");
                            hud.Rebuild();
                        }
                    }
                    else
                    {
                        if(!paused)acc+=50;
                        while(!paused&&acc>=rate&&!n.Run.Finished)
                        {
                            BenchPilot(n.Run,steps);n.Run.Step();steps++;acc-=rate;
                        }
                        if(n.Run.Finished)break;
                        if(frames==100*rate || frames==160*rate)
                        {
                            // Restore real Trip snapshot while paused; render
                            // hierarchy is refreshed exactly as in the game.
                            var snap=n.Run.Snapshot();n.Page=ScreenMode.Paused;hud.Rebuild();
                            BenchEntry.Require(Trip.TryRestore(snap,out var trip),"pause/restore "+j);
                            n.Run=trip;paused=true;
                        }
                        if(paused && (frames==102*rate || frames==162*rate))
                        {n.Page=ScreenMode.Running;hud.Rebuild();paused=false;}
                        if(frames% (13*rate)==0 && !paused)
                        {n.CabFocus=!n.CabFocus;n.ToggleDoorCamera();n.ToggleHeadlamps();n.ToggleWeatherWipers();hud.RefreshDrivingView();}
                    }
                    UnityEngine.Time.unscaledTime+=1f/rate;
                    long a=ReadoutCounters.Text,b=ReadoutCounters.Active;
                    before=GC.GetAllocatedBytesForCurrentThread();stamp=Stopwatch.GetTimestamp();
                    hud.UpdateReadouts();
                    time+=Stopwatch.GetTimestamp()-stamp;allocated+=GC.GetAllocatedBytesForCurrentThread()-before;
                    assignments+=ReadoutCounters.Text-a;activation+=ReadoutCounters.Active-b;
                    if(n.Page==ScreenMode.Running)updates++;
                    if(compare)hud.HashReadouts(sha,bytes,writer);
                    frames++;
                }
                if(!stress)BenchEntry.Require(n.Run.State==RunState.Complete,"incomplete benchmark route "+j+" @"+n.Run.Elapsed+" state="+n.Run.State);
                string hash=compare?Convert.ToHexString(sha.GetHashAndReset()):"-";
                if(repeat>0)Console.WriteLine(string.Join(",",stress?"stress":j.ToString(),rate,repeat,frames,updates,allocated,assignments,activation,
                    (time*1e3/Stopwatch.Frequency).ToString("F6",CultureInfo.InvariantCulture),hash));
            }
        }
    }
}
