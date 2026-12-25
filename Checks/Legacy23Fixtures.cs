using System;
namespace RailSim {
 internal static class Legacy23Fixtures
 {
  // Synthetic immutable v3 captures produced by the actual released 0.2.3 writer.
  // Never "refresh" them by using the new codec in old mode.
  static readonly string[] files={ "TkxSUwMAAAAHAAAAAAAAAAsAAAAAAAAAAACzpp6h2ggBAIi7RAAAAAABAAAAAAAAgD/Y3Z0+AAAAAAAAAAAAAAAAAAAAJQAAAAED0XrVQgAAAAAAAJ5CAwAA+0IzMxNBAQF4AABmZiY/AQIAAADUQgAAAAAAAIA+QsUTow==", "TkxSUwMAAAAHAAAAAAAAAAwAAAAAAAAAAACzpp6h2ggAFsvJRFYWVUEBzcxMPwAAAAAAAAAAAAAAAAAAAAAAAAAsAQAAAAAAAAAAVgoTQwAAAAAAAJ5CAAAAYMFmZsY/AQB4AQFmZiY/AQIBAADUQjsEAUMAAIA+NbQIyw==" };
  internal static void Verify()
  {
   for(int i=0;i<2;i++)
   {
    var bytes=Convert.FromBase64String(files[i]);
    if(RunCodec.Decode(bytes,7,11+i,out var r,out var v)!=DecodeStatus.Good || v!=3 ||
       !Trip.TryRestore(r.Trip,out var t) || t.Journey!=JourneyId.Local703 || t.Coastal || !t.Local || t.EndMark!=3000 ||
       (i==0 && (t.Doors!=DoorPhase.Opening||t.Snapshot().DoorTicks!=37||t.MidServed)) ||
       (i==1 && (!t.MidServed||t.Speed<=0||t.Goal!=PlatformStop.Ozyornaya)) ||
       r.View.FrameCap!=120 || r.View.WasPaused!=true || r.View.Wipers!=(i==1))throw new InvalidOperationException("0.2.3 binary capture "+i);
    var next=RunCodec.Encode(r,7,21+i);if(RunCodec.Decode(next,7,21+i,out var rr,out var v3)!=DecodeStatus.Good||v3!=RunCodec.Current||
       !r.Trip.Equals(rr.Trip)||!r.View.Equals(rr.View))throw new InvalidOperationException("0.2.3 migration mismatch");
   }
   Console.WriteLine("PASS: 2 golden binary captures from released 0.2.3 (№703 opening at the halt, then on its second leg), exact v3 -> current migration; original 3 km terminal.");
  }
 }
}
