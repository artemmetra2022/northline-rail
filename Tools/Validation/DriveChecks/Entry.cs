internal static class Entry { public static void Main(string[] args){if(args.Length==2&&args[0]=="--profile"){RailSim.TraceBench.Run(args[1]);return;}RailSim.DriveChecks.Run();} }
