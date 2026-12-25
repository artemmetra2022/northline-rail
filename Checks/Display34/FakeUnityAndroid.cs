using System;
using System.Collections.Generic;
using RailSim;
namespace UnityEngine
{
    // Test double for JNI calls, not the Android SDK or device. Queue mirrors asynchronous
    // runOnUiThread; throws if window operations execute outside the simulated UI thread.
    public delegate void AndroidJavaRunnable();
    public static class Application {public static int targetFrameRate;}
    public static class Time {public static double realtimeSinceStartupAsDouble;}
    public static class FakeDevice
    {
        public static readonly Queue<AndroidJavaRunnable> Queue=new Queue<AndroidJavaRunnable>();
        public static bool Ui, PowerSave, Attached=true;
        public static int Sdk=35, DisplayId=0, WindowIdentity=101, ModeId, Rotation, Thermal=3, WindowMode, Sets;
        public static float ActiveHz, WindowRate;
        public static DisplayMode34[] Modes;
        public static DisplayMode34 Current;
        public static void Flush(){Ui=true;try{while(Queue.Count>0)Queue.Dequeue()();}finally{Ui=false;}}
        public static void CheckUi(){if(!Ui)throw new Exception("Window operation outside UI thread");}
    }
    public class AndroidJavaObject:IDisposable
    {
        readonly string kind;
        readonly DisplayMode34 mode;
        public AndroidJavaObject(string kind,DisplayMode34 mode=default){this.kind=kind;this.mode=mode;}
        public T Call<T>(string method,params object[] args)
        {
            FakeDevice.CheckUi();object value=method switch {
                "getWindow"=>new AndroidJavaObject("window"),"getDecorView"=>new AndroidJavaObject("decor"),
                "getAttributes"=>new AndroidJavaObject("attrs"),"getDisplay"=>FakeDevice.Attached?new AndroidJavaObject("display"):null,
                "getDisplayId"=>FakeDevice.DisplayId,"getRotation"=>FakeDevice.Rotation,"getMode"=>new AndroidJavaObject("mode",FakeDevice.Current),
                "getModeId"=>mode.Id,"getPhysicalWidth"=>mode.Width,"getPhysicalHeight"=>mode.Height,
                "getRefreshRate"=>kind=="mode"?(float)mode.Hz:FakeDevice.ActiveHz,
                "getSupportedModes"=>Array.ConvertAll(FakeDevice.Modes,m=>new AndroidJavaObject("mode",m)),
                "getSystemService"=>new AndroidJavaObject("power"),"isPowerSaveMode"=>FakeDevice.PowerSave,
                "getCurrentThermalStatus"=>FakeDevice.Thermal,_=>throw new NotSupportedException(method)};
            return (T)value;
        }
        public void Call(string method,params object[] args)
        {
            if(method=="runOnUiThread"){FakeDevice.Queue.Enqueue((AndroidJavaRunnable)args[0]);return;}
            FakeDevice.CheckUi();if(method=="setAttributes"){FakeDevice.Sets++;return;}throw new NotSupportedException(method);
        }
        public T Get<T>(string field)
        {
            FakeDevice.CheckUi();object value=field=="preferredDisplayModeId"?(object)FakeDevice.WindowMode:
                field=="preferredRefreshRate"?(object)FakeDevice.WindowRate:throw new NotSupportedException(field);
            return (T)value;
        }
        public void Set<T>(string field,T val)
        {
            FakeDevice.CheckUi();if(field=="preferredDisplayModeId")FakeDevice.WindowMode=(int)(object)val;
            else if(field=="preferredRefreshRate")FakeDevice.WindowRate=(float)(object)val;else throw new NotSupportedException(field);
        }
        public void Dispose(){}
    }
    public sealed class AndroidJavaClass:AndroidJavaObject
    {
        public AndroidJavaClass(string name):base(name){}
        public T GetStatic<T>(string name){object val=name=="SDK_INT"?(object)FakeDevice.Sdk:name=="currentActivity"?new AndroidJavaObject("activity"):throw new NotSupportedException(name);return(T)val;}
        public T CallStatic<T>(string name,params object[] args){FakeDevice.CheckUi();return (T)(object)FakeDevice.WindowIdentity;}
    }
}
