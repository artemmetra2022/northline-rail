using System;
namespace RailSim
{
 internal static class AutostopAcceptance34
 {
  internal static void Run(){
   int completed=0;
   foreach(JourneyId j in Enum.GetValues(typeof(JourneyId))){
    var t=new Trip(j);t.SetBrake(0);t.SetPower(1);int k=0;
    while(k++<31000&&!t.Finished)t.Step();
    if(!t.Finished||t.Emergency||t.Speed<1f||t.Power!=1||t.Brake!=0||t.State==RunState.Complete)throw new InvalidOperationException("Scored service clamped state or hung "+j);
    Console.WriteLine("PASS rated violation without forced brake: "+j+" "+t.State+", "+t.Kmh.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+" km/h, throttle 1, brake 0; result, not an active frozen train.");
    completed++;
   }
   if(completed!=5)throw new InvalidOperationException("Expected five scored service IDs.");
  }
 }
}
