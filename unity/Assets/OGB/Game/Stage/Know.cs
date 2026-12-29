using System.Collections.Generic;
using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The few things the stage wants to know about the game, asked in one place. Everything else on the stage only looks here.</summary>
    public static class StageKnow
    {
        static readonly int GlowId = Shader.PropertyToID("_Glow"), TintId = Shader.PropertyToID("_Tint"); static MaterialPropertyBlock block; static readonly List<Renderer> rs = new();
        /// <summary>How hard air is moving, 0..1. What the pipe is doing. What is on the end of it.</summary>
        public static float Blow, Angle, Pump, Sing; public static Kind Kind; public static Shape Shape; public static Phase Phase; public static FinaleState Finale => G.R?.Finale; /// <summary>The end: every place is shown fully lit.</summary>
        public static bool Bright;
        public static readonly string[] People = { "wick", "juno", "twins", "vicar", "ines", "osei" };
        public static bool Hired(int i) => G.R != null && i >= 0 && i < 6 && G.R.People[i] != null && G.R.People[i].Hired;
        public static int Level(string id) => G.R?.Level(id) ?? 0;
        public static float Light(Place p) => Bright ? 1 : G.R != null ? (float)G.R.LightOf(p) : 0;
        public static int Max(string id) => Data.Def(id)?.Max ?? 1;
        /// <summary>Nothing left to take off this peg.</summary>
        public static bool Closed(string id) => Level(id) >= Max(id);
        /// <summary>One look per frame at the rules.</summary>
        public static void Frame(float dt)
        {
            var b = G.R?.Blob; if (b == null) return; Blow = StageKit.Toward(Blow, b.Phase is Phase.Blowing or Phase.Finale ? b.Blow : 0, 8, dt); Angle = b.Angle; Kind = G.R.Finale.On && !G.R.Finale.Done ? Kind.Moon : b.Kind; Shape = b.Shape; Sing = b.Sing; Phase = b.Phase;
        }
        /// <summary>A different game: read everything again.</summary>
        public static void Read() { Bright = false; Blow = 0; if (G.R != null) { Kind = G.R.Kind; Shape = G.R.Shape; } }
        /// <summary>How brightly one object's own lamps and windows burn, whatever the rest of the place is doing.</summary>
        public static void SetLit(GameObject g, float v) { block ??= new(); g.GetComponentsInChildren(true, rs); foreach (var r in rs) { r.GetPropertyBlock(block); block.SetFloat(GlowId, v); r.SetPropertyBlock(block); } }
        public static void SetTint(GameObject g, Color c, float a) { block ??= new(); c.a = a; g.GetComponentsInChildren(true, rs); foreach (var r in rs) { r.GetPropertyBlock(block); block.SetColor(TintId, c); r.SetPropertyBlock(block); } }
    }
}
