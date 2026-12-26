using System;
using UnityEngine;

namespace RailSim
{
    public sealed class StockModel : ScriptableObject
    {
        [Serializable]
        public struct Part
        {
            public Mesh Mesh;
            public string[] Materials;
        }

        public Part[] Parts;
        public Mesh PlayerCollectorBody,PlayerCollectorHead,TrafficCollectorRaised;
    }
}
