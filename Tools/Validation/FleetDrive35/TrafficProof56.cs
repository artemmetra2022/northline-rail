using System;
using System.IO;
using RailSim;
using Dispatch = RailSim.TrafficDispatch56;
using Leg = RailSim.TrafficDispatch56.Leg;
using Phase = RailSim.TrafficDispatch56.Phase;
using Service = RailSim.TrafficDispatch56.Service;

static class TrafficProof56
{
    static void Check(bool value, string problem)
    {
        if (!value) throw new InvalidOperationException(problem);
    }

    static Dispatch Corridor()
    {
        // IDs 1 and 4 are shared turnouts. IDs 2 and 3 are the two
        // physically independent tracks between the fouling points.
        var east = new[] { new Leg(0, 0, 300), new Leg(1, 300, 340),
            new Leg(2, 340, 660, true, 75), new Leg(4, 660, 700), new Leg(5, 700, 1000),
            new Leg(7, 1000, 1250, true) };
        var west = new[] { new Leg(5, 1000, 700), new Leg(4, 700, 660),
            new Leg(3, 660, 340, true, 25), new Leg(1, 340, 300), new Leg(0, 300, 0),
            new Leg(6, 0, -250, true) };
        return new Dispatch(8, new Service(50, 120, 360, false, east),
            new Service(60, 175, 280, true, west),
            new Service(300, 140, 290, true, east),
            new Service(450, 105, 350, false, west));
    }

    static byte[] Save(Dispatch d)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        d.Write(writer);
        return stream.ToArray();
    }

    static bool Load(Dispatch d, byte[] data)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        return d.Read(reader);
    }

    static void CyclicWait()
    {
        var d = new Dispatch(4,
            new Service(1, 80, 350, false, new Leg(0, 0, 200, true), new Leg(1, 200, 400, true),
                new Leg(2, 400, 600, true)),
            new Service(1, 80, 350, true, new Leg(1, 400, 200, true), new Leg(0, 200, 0, true),
                new Leg(3, 0, -200, true)));
        d.Step();
        Check(d.Train(0).Phase == Phase.Running && d.Train(1).Phase == Phase.Waiting,
            "conflicting admission would create circular wait");
        for (int i = 0; i < 14000; i++) d.Step();
        Check(d.Train(0).Phase == Phase.Exited && d.Train(1).Phase == Phase.Exited,
            "cyclic routes never cleared");
    }

    internal static void FleetCorridor(string dir)
    {
        foreach (bool ed in new[]{false,true})
        {
            var plan = ed ? new Consist41(Ed301.Short) : null;
            var run = ed ? FleetDrive35.FromConsist(plan) : new FleetDrive35(FleetJourney35.Passenger);
            run.EnableCorridorTraffic();
            run.SetObserver39(true);
            var journal = ed ? new FleetSave35(Path.Combine(dir,"traffic-ed"),plan) :
                new FleetSave35(Path.Combine(dir,"traffic-passenger"));
            bool met=false, following=false, saved=false, waitedOnSiding=false, clearedTail=false;
            for (int tick=0; tick<54000 && !run.Finished; tick++)
            {
                var old = run.CorridorTraffic;
                run.Step(true,true);
                var ai = run.CorridorTraffic;
                for (int i=0; i<ai.Count; i++)
                {
                    var state=ai.Train(i);
                    if (state.Phase == Phase.Waiting || state.Phase == Phase.Exited) continue;
                    float nose=ai.Chain(i), tail=ai.Chain(i,ai.Length(i));
                    float from=Math.Max(run.Tail,Math.Min(nose,tail)), to=Math.Min(run.Front,Math.Max(nose,tail));
                    bool side=CorridorTraffic56.West(i)&&from>=MeetPlan.LowClear&&to<=MeetPlan.HighClear;
                    Check(from>=to||side,"player and AI overlap on the same track, tick "+tick);
                    met|=side&&from<to;
                    following|=!CorridorTraffic56.West(i)&&nose<run.Tail;
                    waitedOnSiding|=CorridorTraffic56.West(i)&&state.Phase==Phase.Holding&&nose==MeetPlan.LowClear;
                    if (CorridorTraffic56.West(i)&&nose<MeetPlan.HighClear&&tail>MeetPlan.HighClear)
                        Check(CorridorTraffic56.SidingPoints(ai,false)>0,"eastern turnout moved before the tail cleared");
                    clearedTail|=CorridorTraffic56.West(i)&&tail<MeetPlan.HighClear&&CorridorTraffic56.SidingPoints(ai,false)==0;
                }
                if (tick==10500)
                {
                    Check(journal.Save(run), "write traffic in regular fleet journal");
                    Check(journal.TryLoad(run.Kind,out var reloaded), "read traffic from fleet journal");
                    Check(Convert.ToBase64String(Save(old))==Convert.ToBase64String(Save(reloaded.CorridorTraffic)),
                        "journal lost traffic state");
                    run=reloaded;
                    saved=true;
                }
            }
            Check(run.Complete&&saved&&met&&following&&waitedOnSiding&&clearedTail,"fleet corridor not complete: "+run.Position+" / "+met+" / "+following);
            if(!ed)
            {
                Check(run.Turn39()&&run.CorridorTraffic.Tick==0,"return timetable did not reset");
                for(int tick=0;tick<54000&&!run.Finished;tick++)
                {
                    run.Step(true,true);
                    if(tick==12000)
                    {
                        Check(journal.Save(run)&&journal.TryLoad(run.Kind,out _),"return timetable not journal-compatible");
                    }
                }
                Check(run.Complete,"ordinary return journey stalled");
            }
            Console.WriteLine($"PASS fleet corridor {run.Formation?.Engine ?? "ЭП20"}: meet, follower, journal, no shared-track overlap; end {run.Position:F2} m; siding wait and tail release proved");
        }
        foreach (string code in new[]{"ECCCCCC","VCTCTCTCTCTCT","M","KAUBUPNFUTCGUBP","LAUBUPNFUTCGUBP"})
        foreach (bool branch in new[]{false,true})
            foreach (bool back in new[]{false,true})
            foreach (int origin in new[]{0,1,2,3})
            {
                var network=FleetDrive35.NetworkRun(new Consist41(code),origin,branch,back,true);
                network.EnableCorridorTraffic();
                Check(network.CorridorTraffic!=null,"network dispatch disabled");
                for (int tick=0; tick<100000&&!network.Finished; tick++)
                {
                    float before=network.SpeedKmh;
                    network.Step(true,true);
                    if(network.Position>3000&&network.Position<6100&&!network.Finished)
                        Check(before-network.SpeedKmh<.5f,"abrupt stop at turnout");
                }
                Check(network.Complete,$"network run stalled at {network.Position:F2}, {code}, origin {origin}, branch {branch}, return {back}");
            }
        Console.WriteLine("PASS traffic on 80 north-junction runs: electric passenger, electric freight and diesel; both routes, directions and all origins");
        var dispatch=CorridorTraffic56.Create();
        bool stop=false, threw=false, heldAtEntry=false;
        for (int i=0; i<55000; i++)
        {
            dispatch.Step();
            float blades=CorridorTraffic56.SidingPoints(dispatch,false);
            if (blades>0&&blades<1)
            {
                threw=true;
                var lead=dispatch.Train(0);
                heldAtEntry|=lead.Phase==Phase.Aligning&&lead.Nose==0&&lead.Speed==0;
                var restored=CorridorTraffic56.Create();
                Check(Load(restored,Save(dispatch))&&CorridorTraffic56.SidingPoints(restored,false)==blades,
                    "turnout phase not restored");
            }
            for (int j=2;j<dispatch.Count;j++)
                stop|=dispatch.Train(j).Dwell>0&&Math.Abs(dispatch.Chain(j)-3000)<.01f;
        }
        Check(stop&&threw&&heldAtEntry,"scheduled stop or turnout confirmation missing");
        for (int i=0;i<dispatch.Count;i++) Check(dispatch.Train(i).Phase==Phase.Exited,"corridor AI never exited");
        dispatch=CorridorTraffic56.Create();
        var watch=System.Diagnostics.Stopwatch.StartNew();
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<55000;i++)dispatch.Step();
        long allocations=GC.GetAllocatedBytesForCurrentThread()-bytes;
        watch.Stop();
        Check(allocations==0,"traffic simulation allocated during fixed-step updates");
        Console.WriteLine($"PASS fixed-step traffic CPU: 55,000 ticks, {watch.Elapsed.TotalMilliseconds:F1} ms on Linux, 0 managed bytes");
    }

    internal static void Run()
    {
        CyclicWait();
        var d = Corridor();
        d.SetPlayer(0, true);
        Check(d.Signal(0, 1) == Aspect.Stop, "player occupies entry block");
        for (int i = 0; i < 70; i++) d.Step();
        Check(d.Train(0).Phase == Phase.Waiting && d.Train(1).Phase == Phase.Running,
            "interlocking keeps one departure at red");
        Check(d.Owner(1) == Dispatch.Unoccupied, "refused route did not reserve partial turnout");
        d.SetPlayer(0, false);
        Check(d.Signal(0, 4) == Aspect.Caution, "next block reserved");
        bool passing = false, tailLock = false, waited = false;
        var restored = Corridor();
        for (int i = 70; i < 25000; i++)
        {
            d.Step();
            var east = d.Train(0);
            var west = d.Train(1);
            if (d.Owner(2) == 0 && d.Owner(3) == 1) passing = true;
            if (east.Nose > 340000 && east.Nose < 460000 && east.Through == 2)
            {
                Check(d.Owner(1) == 0, "turnout unlocked before the tail cleared");
                tailLock = true;
            }
            if (i > 300 && d.Train(2).Phase == Phase.Waiting) waited = true;
            if (i == 1400)
            {
                var snap = Save(d);
                Check(Load(restored, snap), "restore reservations in motion");
                Check(!Load(restored, new byte[] {1, 2, 3}), "truncated save accepted");
                Check(Convert.ToBase64String(Save(restored)) == Convert.ToBase64String(snap),
                    "failed load mutated state");
            }
            else if (i > 1400)
            {
                restored.Step();
                for (int j = 0; j < d.Count; j++)
                    Check(restored.Train(j).Equals(d.Train(j)), "traffic diverged after restore");
                for (int j = 0; j < 8; j++)
                    Check(restored.Owner(j) == d.Owner(j), "restored block owner diverged");
            }
            if (west.Phase == Phase.Holding && west.Dwell > 0)
                Check(west.Speed == 0, "moved during schedule dwell");
        }
        Check(passing && tailLock && waited, "missing meet, tail protection or following departure wait");
        for (int i = 0; i < d.Count; i++) Check(d.Train(i).Phase == Phase.Exited, "traffic deadlock");
        Check(d.Chain(0) == 1250 && d.Chain(1) == -250, "wrong end of track");
        Console.WriteLine("PASS traffic dispatcher: four services, shared turnouts, dwell, deterministic save/load and circular-wait prevention");
    }
}
