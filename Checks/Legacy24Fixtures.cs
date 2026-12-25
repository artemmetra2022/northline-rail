using System;
namespace RailSim {
 internal static class Legacy24Fixtures
 {
  // Synthetic immutable v4 captures produced by the actual released 0.2.4 writer.
  // Never "refresh" them by using the new codec in old mode.
  static readonly string[] files={ "TkxSUwQAAAAHAAAAAAAAAAsAAAAAAAAAAACzpp6h2ggAf+/7PqeVTT8BzcxMPwAAAAAAAAAAAAAAAAAAAAAAAAAsAQAAAAAAAAAAx8wMQAAAAACwBjlAAwAA+0IzMxNBAQF4AABmZiY/AQMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAPcJvhY=", "TkxSUwQAAAAHAAAAAAAAAAwAAAAAAAAAAACzpp6h2ggAALB5RQAAAIABAAAAAM3MDD/NzAw/AAAAAAAAAa0AAAAAAAAAAAAAAAAAozqpQwAAAAAAAJxCAAAAYMFmZsY/AQB4AQFmZiY/AQMBAADQQh8FAUMAAAAAAQAAdEOPAoNDAAAAAMxHH/Q=" };
  internal static void Verify()
  {
   for(int i=0;i<2;i++)
   {
    var bytes=Convert.FromBase64String(files[i]);
    if(RunCodec.Decode(bytes,7,11+i,out var r,out var v)!=DecodeStatus.Good || v!=4 ||
       !Trip.TryRestore(r.Trip,out var t) || t.Journey!=JourneyId.Coast705 || t.EndMark!=5400 ||
       (i==0 && (!t.OriginServed||t.Speed<=0||t.MidServed)) ||
       (i==1 && (!t.LakeServed||t.Snapshot().HeldTicks!=173||!t.Red)) ||
       r.View.FrameCap!=120 || r.View.WasPaused!=true || r.View.Wipers!=(i==1))throw new InvalidOperationException("0.2.4 binary capture "+i);
    var next=RunCodec.Encode(r,7,21+i);if(RunCodec.Decode(next,7,21+i,out var rr,out var v3)!=DecodeStatus.Good||v3!=RunCodec.Current||
       !r.Trip.Equals(rr.Trip)||!r.View.Equals(rr.View))throw new InvalidOperationException("0.2.4 migration mismatch");
   }
   Console.WriteLine("PASS: 2 golden binary captures from released 0.2.4, №705 after actual optional boarding and at 173/400 coastal red ticks, exact recovered v4 -> current migration.");
  }
 }
}
