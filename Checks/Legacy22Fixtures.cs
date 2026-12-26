using System;
namespace RailSim {
 internal static class Legacy22Fixtures
 {
  // Synthetic immutable v2 captures produced by the actual released 0.2.2 writer.
  // Never "refresh" them by writing the v3 codec in v2 mode.
  static readonly string[] files={ "TkxSUwIAAAAHAAAAAAAAAAsAAAAAAAAAAACzpp6h2ggA2X50QsnY/UABAAAAAK5H4T6YmRk+AAAAAAAAAAAAAAAAAAAAAAAAAAAAyVxvQQAAAADugOVBAwAA+0IzMxNBAQF4AABmZiY/AVYf+nI=", "TkxSUwIAAAAHAAAAAAAAAAwAAAAAAAAAAACzpp6h2ggAAGDvRAAAAAABAAAAAAAAAD8AAAA/AAAAAAABAa0AAAAAAAAAAAAAAAAAOeu6QgAAAAAAAKRCAAAAYMFmZsY/AQB4AQFmZiY/Acp2qUY=" };
  internal static void Verify()
  {
   for(int i=0;i<2;i++)
   {
    var bytes=Convert.FromBase64String(files[i]);
    if(RunCodec.Decode(bytes,7,11+i,out var r,out var v)!=DecodeStatus.Good || v!=2 ||
       !Trip.TryRestore(r.Trip,out var t) || t.Journey!=(i==0?JourneyId.Clear:JourneyId.SignalHold) || t.Local || t.MidServed ||
       (i==1 && t.Snapshot().HeldTicks!=173) || (i==0 && (t.Speed<=0||t.Brake!=.44f)) ||
       r.View.FrameCap!=120 || r.View.WasPaused!=true || r.View.Wipers!=(i==1))throw new InvalidOperationException("0.2.2 binary capture "+i);
    var next=RunCodec.Encode(r,7,21+i);if(RunCodec.Decode(next,7,21+i,out var rr,out var v3)!=DecodeStatus.Good||v3!=RunCodec.Current||
       !r.Trip.Equals(rr.Trip)||!r.View.Equals(rr.View))throw new InvalidOperationException("0.2.2 migration mismatch");
   }
   Console.WriteLine("PASS: 2 golden binary captures from released 0.2.2 (moving and 173/400 signal hold ticks), exact v2 -> current migration.");
  }
 }
}
