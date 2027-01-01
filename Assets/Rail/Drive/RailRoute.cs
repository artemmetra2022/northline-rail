using UnityEngine;

namespace RailSim
{
    public readonly struct TrackPose
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;

        public TrackPose(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }
    }

    public sealed partial class RailRoute
    {
        // Integrate unit tangents at 1 m intervals so vehicle offsets use physical chainage.
        const int Origin = 600;
        internal bool Branch45,Yard45,Terrain45;
        internal float WireEnd45=PantographGeometry35.CoastWireEnd;
        // The poses table is read-only. Yard/branch offsets and wire limits are
        // per route and are applied only in At. Do not integrate another 11k
        // tangents when streaming the first tunnel stand or switching services.
        readonly TrackPose[] poses;
        static readonly TrackPose[] standard=BuildStandard();
        public RailRoute(){poses=standard;}

        static TrackPose[] BuildStandard()
        {
            var poses=new TrackPose[Junction45.LandEnd+Origin+101];
            Vector3 point = Vector3.back * Origin;
            for (int i = 0; i < poses.Length; i++)
            {
                float s = i - Origin;
                poses[i] = new TrackPose(point, Orientation(s));
                point += Orientation(s + .5f) * Vector3.forward;
            }
            return poses;
        }

        static Quaternion Orientation(float s)
        {
            float heading = Bend(s, 210, 1150) * 23 - Bend(s, 1510, 1120) * 21;
            if(s>3650)heading+=Bend(s,3670,1430)*19;
            float pitch = -Mathf.Asin(Line.Grade(s)) * Mathf.Rad2Deg;
            return Quaternion.Euler(pitch, heading, 0);
        }

        static float Bend(float s, float start, float length)
        {
            if (s <= start || s >= start + length) return 0;
            float phase = Mathf.PI * (s - start) / length;
            float sine = Mathf.Sin(phase);
            return sine * sine;
        }

        public TrackPose At(float metres)
        {
            if(metres< -Origin){
                var start=poses[0];
                return new TrackPose(start.Position+start.Rotation*Vector3.forward*(metres+Origin),start.Rotation);
            }
            float sample = Mathf.Clamp(metres + Origin, 0, poses.Length - 1);
            int i = Mathf.Min((int)sample, poses.Length - 2);
            TrackPose a = poses[i], b = poses[i + 1];
            var point=Vector3.Lerp(a.Position,b.Position,sample-i);
            if(metres>Junction45.Toe){
                if(Terrain45)return new TrackPose(point+Vector3.forward*Junction45.Loss(metres),Quaternion.identity);
                Junction45.Offset(metres,out float x,out float dz,out float yaw,Yard45,Branch45);
                return new TrackPose(point+new Vector3(x,0,dz),Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0));
            }
            return new TrackPose(point,
                Quaternion.Lerp(a.Rotation, b.Rotation, sample - i));
        }
    }
}
