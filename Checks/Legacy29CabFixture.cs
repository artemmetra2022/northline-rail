using System;
namespace RailSim{
 internal static class Legacy29CabFixture
 {
  // Produced by the unmodified RELEASED 0.2.9 C# writer. No re-encoding in an "old mode".
  const string Data="TkxSUwcAAAAdAAAAAAAAAB4AAAAAAAAAAAAAAAAAAAABAAAAAAAAAAABAAAAAAAAgD9wd7c+AAAAAAAAAAAAAAAAAAAAKwAAAAEBAAAAAAAAAAAAAAAAAAAAGsIAAPhAAQB4AQE93mA+AQQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACKAACAPwAAgD8AAAAAAACAPwAAgD+tHmVAQNWjPgHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcEKCgoKCwsLCwsLCwsMDAwMDAwMDAwMDAzBwcHBwcHBAwMFBQUFBgYGBgcHBwcHCAgICAgICAgJCcHBwcHBwcEAAAAAAAABAQECAgIDAwMDAwUFBQUFBgYGwcHBwcEsJwAAAAAAAAAAAAAAAAAAAAABAQEBAgICAgPBwcHBMCwqKikpKCcnJyYAAAAAAAAAAAAAAAAAAAAAwcHBwcE0MjEwLy4sKysqKikpKCgnJycmJgAAAAAAAADBwcHBwcHBOTY0MzIxMC8uLCwrKyoqKSkpKCgoJycnwcHBwcHBwcHBwcE9ODY0MzIxMDAvLi4sLCsrKioqKSnBwcHBwcHBwcHBwcHBwcE7ODY1MzIyMTAwLy4uLiwswcHBwcHBwcHBwcHBwcHBwcHBwcE5NzY1NDMyMTEwMMHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwTw5NzY1NDPBwcHBwcHBwcEAAAAAAAAAgB2NtEAAAAAAAAAAAAAAAAAAAAAAAADzkqyO";
  internal static void Verify()
  {var bytes=Convert.FromBase64String(Data);
   if(RunCodec.Decode(bytes,29,30,out var r,out var v)!=DecodeStatus.Good||v!=7||!Trip.TryRestore(r.Trip,out var t)||t.Journey!=JourneyId.Meet707||
    t.Doors!=DoorPhase.Opening||!r.View.CabFocus||r.View.ViewIndex!=0||r.View.Yaw!=-38.5f||r.View.Pitch!=7.75f||r.View.FrameCap!=120||!r.View.Ultra||
    !r.View.Wipers||r.View.Weather.Choice.Hour!=DayPart.Night||r.View.Weather.Glass==null||Convert.ToBase64String(RunCodec.Encode(r,29,30,7))!=Data)
    throw new InvalidOperationException("Prior 0.2.9 saved working cab or door/wiper state lost");
   Console.WriteLine("PASS: actual 0.2.9 v7 cab-focus checkpoint, exact original yaw/pitch, partial door, rainy night wiper, target cap and dispatch; byte-identical read/write.");
  }
 }
}
