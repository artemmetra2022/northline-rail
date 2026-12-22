using System.Collections.Generic;
using UnityEngine;

namespace RailSim
{
    public static class Art
    {
        static readonly List<Material> Owned = new List<Material>();
        static readonly int Metallic = Shader.PropertyToID("_Metallic");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static Font font;
        public static Font Font => font ? font : font = Resources.Load<Font>("PTS");

        public static Material Surface(string name, Color color, float metallic = 0f, float smoothness = .28f)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            mat.SetFloat(Metallic, metallic);
            mat.SetFloat(Smoothness, smoothness);
            Owned.Add(mat);
            return mat;
        }

        public static Material Glow(string name, Color color, float strength = 1.5f)
        {
            var mat = Surface(name, Color.black, 0, .08f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor(Emission, color.linear * strength);
            return mat;
        }

        public static void Dispose()
        {
            foreach (var m in Owned) Object.Destroy(m);
            Owned.Clear();
        }
    }
}
