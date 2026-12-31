using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using UnityEngine;
namespace RailSim
{
    public sealed class MobileDisplay : IDisposable
    {
        int target=60;
        int batteryTenths=-1000;
        internal int BatteryTenths=>Volatile.Read(ref batteryTenths);
        bool foreground=true,disposed;
        MobileDisplayState34 state=new MobileDisplayState34(60,DisplayRequestStatus34.Unavailable);
        public MobileDisplayState34 State=>Volatile.Read(ref state);
        public void Apply(int cap,int unityFps=0)
        {
            if(disposed)return;
            target=RenderBudget.ValidRate(cap);Application.targetFrameRate=unityFps>0?unityFps:target;

#if UNITY_ANDROID && !UNITY_EDITOR
            nextPoll=0;
            Invalidate(foreground?DisplayRequestStatus34.Pending:DisplayRequestStatus34.Background);
            Dispatch();
#else
            Volatile.Write(ref state,new MobileDisplayState34(target,DisplayRequestStatus34.Unavailable));
#endif
        }
        public void SetForeground(bool visible)
        {
            if(disposed||visible==foreground)return;
            foreground=visible;
#if UNITY_ANDROID && !UNITY_EDITOR
            nextPoll=0;
            Invalidate(visible?DisplayRequestStatus34.Pending:DisplayRequestStatus34.Background);
            Dispatch();
#endif
        }
        public void Poll()
        {
            if(disposed||!foreground)return;
#if UNITY_ANDROID && !UNITY_EDITOR
            // No JNI traffic every frame. Window or mode changes are detected without fighting
            // the scheduler; focus/resume and a changed physical display invalidate the vote.
            double now=Time.realtimeSinceStartupAsDouble;
            if(now<nextPoll)return;
            nextPoll=now+2;
            Dispatch();
#endif
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;foreground=false;
#if UNITY_ANDROID && !UNITY_EDITOR
            Invalidate(DisplayRequestStatus34.Background);Dispatch();
#endif
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        // State below is read/written exclusively on the Android UI thread except epoch
        // and the lifecycle flags, protected by gate. The callback never calls Unity APIs.
        double nextPoll;
        long nextBattery;
        // Read the sticky intent on the existing UI callback. No persistent receiver.
        void SampleBattery(AndroidJavaObject activity){
            long now=System.Diagnostics.Stopwatch.GetTimestamp();
            if(now<nextBattery)return;
            nextBattery=now+8L*System.Diagnostics.Stopwatch.Frequency;
            int value=-1000;
            try{
                using(var filter=new AndroidJavaObject("android.content.IntentFilter","android.intent.action.BATTERY_CHANGED"))
                using(var intent=activity.Call<AndroidJavaObject>("registerReceiver",new object[]{null,filter})){
                    if(intent!=null)value=intent.Call<int>("getIntExtra","temperature",-1000);
                }
            }catch(Exception){ /* Optional on vendor builds. */ }
            Volatile.Write(ref batteryTenths,value>=-400&&value<=1000?value:-1000);
        }
        readonly object gate=new object();
        int epoch,queued;
        int appliedEpoch=-1,appliedDisplay=-1,appliedWidth,appliedHeight,appliedWindow,appliedRotation=-1,attempts;
        int ownWindow,ownMode,previousMode;float ownRate,previousRate;
        bool ownsPreference;
        void Invalidate(DisplayRequestStatus34 status)
        {
            lock(gate){epoch++;Volatile.Write(ref state,new MobileDisplayState34(target,status));}
        }
        static AndroidJavaObject Activity()
        {
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                return player.GetStatic<AndroidJavaObject>("currentActivity");
        }
        void Dispatch()
        {
            // Coalesce all outstanding requests. A queued task snapshots the most recent
            // foreground/cap/epoch, so a stale 120 Hz task cannot overwrite a newer 30 Hz one.
            lock(gate){if(queued!=0)return;queued=1;}
            try
            {
                using(var activity=Activity())
                {
                    if(activity==null)throw new InvalidOperationException("Activity unavailable");
                    activity.Call("runOnUiThread",new AndroidJavaRunnable(OnUiThread));
                }
            }
            catch(Exception e)
            {
                lock(gate){queued=0;Volatile.Write(ref state,new MobileDisplayState34(target,DisplayRequestStatus34.Error,detail:e.GetType().Name));}
            }
        }
        void OnUiThread()
        {
            int version,cap;bool visible;
            lock(gate){version=epoch;cap=target;visible=foreground&&!disposed;}
            MobileDisplayState34 snapshot;
            try {snapshot=Inspect(version,cap,visible);}
            catch(Exception e){snapshot=new MobileDisplayState34(cap,DisplayRequestStatus34.Error,detail:e.GetType().Name);}
            bool newer;
            lock(gate)
            {
                newer=version!=epoch;queued=0;
                if(!newer)Volatile.Write(ref state,snapshot);
            }
            if(newer)Dispatch();
        }
        static DisplayMode34 Mode(AndroidJavaObject value)=>value==null?default:new DisplayMode34(value.Call<int>("getModeId"),
            value.Call<int>("getPhysicalWidth"),value.Call<int>("getPhysicalHeight"),value.Call<float>("getRefreshRate"));
        static bool Near(float a,float b)=>Math.Abs(a-b)<.1f;
        static int WindowIdentity(AndroidJavaObject window)
        {using(var system=new AndroidJavaClass("java.lang.System"))return system.CallStatic<int>("identityHashCode",window);}
        void Release(AndroidJavaObject window,AndroidJavaObject attrs,int identity)
        {
            // Restore only the exact attributes we own; do not overwrite a newer Unity/OS vote.
            if(ownsPreference&&ownWindow==identity&&attrs.Get<int>("preferredDisplayModeId")==ownMode&&
                Near(attrs.Get<float>("preferredRefreshRate"),ownRate))
            {
                attrs.Set("preferredDisplayModeId",previousMode);attrs.Set("preferredRefreshRate",previousRate);
                window.Call("setAttributes",attrs);
            }
            ownsPreference=false;
        }
        MobileDisplayState34 Inspect(int version,int cap,bool visible)
        {
            int sdk;using(var build=new AndroidJavaClass("android.os.Build$VERSION"))sdk=build.GetStatic<int>("SDK_INT");
            using(var activity=Activity())
            {
                if(activity==null)return new MobileDisplayState34(cap,DisplayRequestStatus34.Pending,sdk,detail:"Activity unavailable");
                using(var window=activity.Call<AndroidJavaObject>("getWindow"))
                using(var decor=window.Call<AndroidJavaObject>("getDecorView"))
                using(var attrs=window.Call<AndroidJavaObject>("getAttributes"))
                {
                    int identity=WindowIdentity(window);
                    if(visible)SampleBattery(activity);else {nextBattery=0;Volatile.Write(ref batteryTenths,-1000);Release(window,attrs,identity);appliedEpoch=-1;return new MobileDisplayState34(cap,DisplayRequestStatus34.Background,sdk);}
                    using(var display=decor.Call<AndroidJavaObject>("getDisplay"))
                    {
                        if(display==null)return new MobileDisplayState34(cap,DisplayRequestStatus34.Pending,sdk,detail:"Window not attached");
                        int id=display.Call<int>("getDisplayId"),rotation=display.Call<int>("getRotation");
                        DisplayMode34 current;using(var active=display.Call<AndroidJavaObject>("getMode"))current=Mode(active);
                        float activeHz=display.Call<float>("getRefreshRate");
                        var supported=new List<DisplayMode34>();
                        var nativeModes=display.Call<AndroidJavaObject[]>("getSupportedModes");
                        if(nativeModes!=null)try{foreach(var m in nativeModes)supported.Add(Mode(m));}
                        finally{foreach(var m in nativeModes)m?.Dispose();}
                        var choice=DisplayModePolicy34.Choose(cap,sdk,current,supported);
                        int oldMode=attrs.Get<int>("preferredDisplayModeId");float oldRate=attrs.Get<float>("preferredRefreshRate");
                        bool newScope=appliedEpoch!=version||id!=appliedDisplay||current.Width!=appliedWidth||
                            current.Height!=appliedHeight||identity!=appliedWindow||rotation!=appliedRotation;
                        if(newScope){attempts=0;appliedEpoch=version;appliedDisplay=id;appliedWidth=current.Width;
                            appliedHeight=current.Height;appliedWindow=identity;appliedRotation=rotation;}
                        bool hasVote=choice.ModeId>0||choice.HintHz>0;
                        var status=choice.ModeId>0?DisplayRequestStatus34.WindowMode:choice.HintHz>0?
                            DisplayRequestStatus34.WindowRate:DisplayRequestStatus34.NoSameSizeMode;
                        // One initial vote and at most one bounded rewrite if another window
                        // owner changed our attributes; never retry just because Hz is lower.
                        if(hasVote&&(oldMode!=choice.ModeId||!Near(oldRate,(float)choice.HintHz))&&attempts<2)
                        {
                            lock(gate)
                            {
                                if(version==epoch&&foreground&&!disposed)
                                {
                                    if(!ownsPreference||ownWindow!=identity||oldMode!=ownMode||!Near(oldRate,ownRate))
                                    {previousMode=oldMode;previousRate=oldRate;}
                                    attrs.Set("preferredDisplayModeId",choice.ModeId);attrs.Set("preferredRefreshRate",(float)choice.HintHz);
                                    window.Call("setAttributes",attrs);attempts++;
                                    ownsPreference=true;ownWindow=identity;ownMode=choice.ModeId;ownRate=(float)choice.HintHz;
                                }
                            }
                        }
                        else if(!hasVote&&ownsPreference)Release(window,attrs,identity);
                        int windowMode;float windowRate;
                        using(var readback=window.Call<AndroidJavaObject>("getAttributes"))
                        {windowMode=readback.Get<int>("preferredDisplayModeId");windowRate=readback.Get<float>("preferredRefreshRate");}
                        bool? power=null;int thermal=-1;
                        try{using(var pm=activity.Call<AndroidJavaObject>("getSystemService","power"))if(pm!=null)
                        {power=pm.Call<bool>("isPowerSaveMode");if(sdk>=29)thermal=pm.Call<int>("getCurrentThermalStatus");}}catch(Exception){/* Optional diagnostics only. */}
                        var modes=new StringBuilder();
                        foreach(var m in supported)if(m.Valid)
                        {if(modes.Length>0)modes.Append(", ");modes.Append(m.Hz.ToString("0.##",CultureInfo.InvariantCulture));
                            if(!m.SameSize(current))modes.Append("* ").Append(m.Width).Append('x').Append(m.Height);}
                        double chosen=choice.ModeId>0?choice.BestKnownHz:choice.HintHz;
                        string detail=hasVote&&(windowMode!=choice.ModeId||!Near(windowRate,(float)choice.HintHz))?
                            "Window preference differs (Unity/Android)":"";
                        return new MobileDisplayState34(cap,status,sdk,id,current.Id,activeHz,current.Hz,choice.ModeId,chosen,
                            windowMode,windowRate,choice.BestKnownHz,modes.ToString(),power,thermal,detail);
                    }
                }
            }
        }
#endif
    }
}
