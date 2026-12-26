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

    public sealed class RailRoute
    {
        // Integrate unit tangents at 1 m intervals so vehicle offsets use physical chainage.
        const int Origin = 600;
        readonly TrackPose[] poses = new TrackPose[6901];

        public RailRoute()
        {
            Vector3 point = Vector3.back * Origin;
            for (int i = 0; i < poses.Length; i++)
            {
                float s = i - Origin;
                poses[i] = new TrackPose(point, Orientation(s));
                point += Orientation(s + .5f) * Vector3.forward;
            }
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
            float sample = Mathf.Clamp(metres + Origin, 0, poses.Length - 1);
            int i = Mathf.Min((int)sample, poses.Length - 2);
            TrackPose a = poses[i], b = poses[i + 1];
            return new TrackPose(Vector3.Lerp(a.Position, b.Position, sample - i),
                Quaternion.Lerp(a.Rotation, b.Rotation, sample - i));
        }
    }
}
