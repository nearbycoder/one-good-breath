using UnityEngine;

namespace OGB
{
    /// <summary>The assets that have to be in every build. Editor/Setup.cs fills it in; it lives in Resources so nothing is stripped.</summary>
    public class Refs : ScriptableObject
    {
        public Shader World, Sky, Water, Shafts; public Texture2DArray Albedo, Normal; public Texture2D Noise, Caustic, EnvStudio, EnvNight;
        static Refs it; public static Refs I { get { if (!it) it = Resources.Load<Refs>("Refs"); return it; } }
    }
}
