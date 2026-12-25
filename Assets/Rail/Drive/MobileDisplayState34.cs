namespace RailSim
{
    public enum DisplayRequestStatus34 { Unavailable, Pending, WindowMode, WindowRate, NoSameSizeMode, Background, Error }
    // Immutable snapshot: window preference/readback, observed Android mode and app-visible Hz
    // are intentionally separate. None is a measured rendered FPS or proof of a panel unlock.
    public sealed class MobileDisplayState34
    {
        public readonly int Target, Sdk, DisplayId, ModeId, WindowModeId, ChosenModeId, ThermalStatus;
        public readonly double ActiveHz, ModeHz, ChosenHz, WindowRate, BestKnownHz;
        public readonly string SupportedModes, Detail;
        public readonly bool? PowerSave;
        public readonly DisplayRequestStatus34 Status;
        public MobileDisplayState34(int target,DisplayRequestStatus34 status,int sdk=0,int displayId=-1,int modeId=0,
            double activeHz=0,double modeHz=0,int chosenModeId=0,double chosenHz=0,int windowModeId=0,double windowRate=0,
            double bestKnownHz=0,string modes="",bool? powerSave=null,int thermal=-1,string detail="")
        {Target=target;Status=status;Sdk=sdk;DisplayId=displayId;ModeId=modeId;ActiveHz=activeHz;ModeHz=modeHz;
            ChosenModeId=chosenModeId;ChosenHz=chosenHz;WindowModeId=windowModeId;WindowRate=windowRate;
            BestKnownHz=bestKnownHz;SupportedModes=modes;PowerSave=powerSave;ThermalStatus=thermal;Detail=detail;}
    }
}
