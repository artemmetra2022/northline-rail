using System;
namespace RailSim {
 internal static class Legacy26Fixtures
 {
  // Synthetic immutable v6 captures produced by the actual released 0.2.6 writer.
  // Never "refresh" them by using the new codec in old mode.
  static readonly string[] files={ "TkxSUwYAAAAHAAAAAAAAAAsAAAAAAAAAAACzpp6h2ggAf+/7PqeVTT8BzcxMPwAAAAAAAAAAAAAAAAAAAAAAAAAsAQAAAAAAAAAAx8wMQAAAAACwBjlAAwAA+0IzMxNBAQF4AABmZiY/AQMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAHKAACAPwAAgD8AAAAAAACAPwAAgD+3HvVA4NYjPwH///////////////////////////////////////////////8aGhsbGxsbGxscHBwcHBwcHBwcHB0dHR3/////////FBQUFBQVFRUVFxcXFxcYGBgYGBgZGRkZGf////////8ODw8QEBERERISEhMTExMUFBQUFBUVFRUV//////8HCQoKCwwMDQ0ODg8PDxAQEBERERESEhISExT/////AAACAwUGBwcJCgoLDAwMDQ0ODg4PDw8QEBAQ//////8AAAAAAAABAwQFBgcHCQkKCgsLDAwNDQ0NDg///////////wAAAAAAAAABAgMEBQYGBwkJCgoKCwsM/////////////////wAAAAAAAAABAgMEBQUGBgcHCQr//////////////////////wAAAAAAAAABAgMDBAUG/////////////////////////////wAAAAAAAAABAv///////////////////////////////////wAAAAD///////////8hOy+S", "TkxSUwYAAAAHAAAAAAAAAAwAAAAAAAAAAACzpp6h2ggAALB5RQAAAIABAAAAAM3MDD/NzAw/AAAAAAAAAa0AAAAAAAAAAAAAAAAAozqpQwAAAAAAAJxCAAAAYMFmZsY/AQB4AQFmZiY/AQMBAADQQh8FAUMAAAAAAQAAdEOPAoNDAAAAAAAFXI9CPwAAAAAAAIA/AAAAAAAAAAAAAAAAAAAAAABydlId" };
  internal static void Verify()
  {
   for(int i=0;i<2;i++)
   {
    var bytes=Convert.FromBase64String(files[i]);
    if(RunCodec.Decode(bytes,7,11+i,out var r,out var v)!=DecodeStatus.Good || v!=6 ||
       !Trip.TryRestore(r.Trip,out var t) || t.Journey!=JourneyId.Coast705 || t.EndMark!=5400 || (i==0?(r.View.Weather.Glass==null||r.View.Weather.Choice.Sky!=WeatherKind.Rain||!r.View.Weather.Choice.CabOn):r.View.Weather.Choice.Hour!=DayPart.Dusk) || !r.Trip.Traffic.Equals(default(MeetState)) ||
       (i==0 && (!t.OriginServed||t.Speed<=0||t.MidServed)) ||
       (i==1 && (!t.LakeServed||t.Snapshot().HeldTicks!=173||!t.Red)) ||
       r.View.FrameCap!=120 || r.View.WasPaused!=true || r.View.Wipers!=(i==1))throw new InvalidOperationException("0.2.6 binary capture "+i);
    var next=RunCodec.Encode(r,7,21+i);if(RunCodec.Decode(next,7,21+i,out var rr,out var v3)!=DecodeStatus.Good||v3!=RunCodec.Current||
       !r.Trip.Equals(rr.Trip)||!r.View.Equals(rr.View))throw new InvalidOperationException("0.2.6 migration mismatch");
   }
   Console.WriteLine("PASS: 2 golden binary captures from released 0.2.6: №705 rainy night with real partially wiped glass and cloudy dusk at 173/400 red ticks. Same weather, no opposing train, precise v6 -> current migration.");
  }
 }
}
