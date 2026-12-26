using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    // Tests built physical rig and its live readouts with the same geometry
    // adapter as CabWipeChecks. Not a rasterization or native Unity frame.
    internal static class InstrumentsProof30
    {
        static void Q(bool ok,string reason)
        {if(!ok)throw new InvalidOperationException("Instruments 0.3.0: "+reason);}
        static T Field<T>(DriverCab cab,string name)
            =>(T)typeof(DriverCab).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(cab);
        static void Show(DriverCab cab,Trip trip,bool night=false)
        {
            trip.NextTarget(out float range,out int upcoming);
            cab.SetInstruments(trip.Kmh,trip.Power,trip.Brake,trip.Direction,trip.Limit,
                trip.Emergency,trip.ToGoal,trip.NextAspect,trip.Cylinder,trip.Doors,night,range,upcoming);
        }

        public static void Run()
        {
            var cab=new GameObject("Instrument fixture").AddComponent<DriverCab>();
            cab.Initialize();
            var trip=new Trip(JourneyId.Local703);
            Show(cab,trip);
            Q(Field<Text>(cab,"limit").text=="60"&&Field<Text>(cab,"target30").text=="50"&&
                Field<Text>(cab,"remaining").text==ServicePlan.Approach+" м","actual local target wasn't displayed");
            trip.OpenDoors();
            Show(cab,trip);
            Q(Field<Text>(cab,"doors30").text=="ОТКРЫТИЕ"&&Field<Text>(cab,"commandGauge30").text=="100%"&&
              Field<Text>(cab,"cylinderGauge30").text=="0%","command/actual cylinder/door states confused");
            for(int i=0;i<80;i++)trip.Step();
            Show(cab,trip);
            Q(Field<Text>(cab,"doors30").text=="ОТКРЫТЫ"&&
              Field<Text>(cab,"cylinderGauge30").text==Mathf.RoundToInt(trip.Cylinder*100)+"%",
                "cylinder fill lag or door phase not represented");
            for(int i=0;i<300;i++)trip.Step();
            trip.CloseDoors();Show(cab,trip);
            Q(Field<Text>(cab,"doors30").text=="ЗАКРЫТИЕ","closing actual phase lost");
            for(int i=0;i<90;i++)trip.Step();
            Show(cab,trip);
            Q(Field<Text>(cab,"doors30").text=="ЗАКРЫТЫ","door lock was not restored");

            var labels=Field<Text[]>(cab,"tape30");
            cab.SetInstruments(75.5f,.64f,0f,1,60,false,110f,Aspect.Caution,.22f,DoorPhase.Locked,false,240f,40);
            Q(Field<Text>(cab,"traction").text=="64%"&&Field<Text>(cab,"speed").text=="76"&&
                Field<Text>(cab,"target30").text=="40"&&Field<Text>(cab,"remaining").text=="240 м",
                "speed/command/look-ahead readouts mismatch");
            Q(Field<Transform>(cab,"cautionLamp").gameObject.activeSelf&&
                !Field<Transform>(cab,"goLamp").gameObject.activeSelf&&
                !Field<Transform>(cab,"stopLamp").gameObject.activeSelf,"signal exclusivity");
            var dayColor=Field<Text>(cab,"speed").color;
            cab.SetInstruments(75.5f,.64f,0f,1,60,false,110f,Aspect.Caution,.22f,DoorPhase.Locked,true,240f,40);
            Q(Field<Text>(cab,"speed").color.r<dayColor.r,"night dimming did not affect warning display");
            int checkedTicks=0;
            for(float kmh=0;kmh<=200;kmh+=.5f)
            {
                cab.SetInstruments(kmh,0,1,-1,60,true,100,Aspect.Stop,.23f,DoorPhase.Locked,false,100f,0);
                foreach(var label in labels)
                {
                    if(!label.gameObject.activeSelf)continue;
                    float y=label.rectTransform.localPosition.y/3200f;
                    int tick=int.Parse(label.text.Split(' ')[0]);
                    Q(y>=-.02701f&&y<=.06201f&&tick>=0&&tick<=200,"tape escaped aperture or range");
                    Q(Math.Abs(y-(.017f+(tick-kmh)*.00235f))<.00001f,"scroll mapping mismatch");
                    checkedTicks++;
                }
            }
            Q(Field<Text>(cab,"reverser").text=="ЭКСТРЕННО"&&
              Field<Text>(cab,"commandGauge30").text=="100%"&&Field<Text>(cab,"cylinderGauge30").text=="23%"&&
              Field<Text>(cab,"target30").text=="СТОП"&&Field<Transform>(cab,"stopLamp").gameObject.activeSelf,
              "emergency command, actuator lag or zero target collapsed");
            Q(checkedTicks>1000,"moving tape contained too few ticks");
            Console.WriteLine("PASS: actual Cab instruments; "+checkedTicks+
                " tape ticks stayed inside aperture at half-km/h increments, Trip target/door/actuator, signal exclusivity and dimming verified (headless adapter).");
        }
    }
}
