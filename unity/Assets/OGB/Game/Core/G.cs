using System;
using System.Collections.Generic;
using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>Everything the parts of the game know about each other. Each interface is owned by one folder.</summary>
    public static class G
    {
        public static GameRules R; public static Prefs Prefs; public static Inp In;
        public static IGfx Gfx; public static IStage Stage; public static IGlass Glass; public static ISound Sound; public static IUi Ui; public static IFx Fx;
        /// <summary>Seconds of presentation time (stops when the tab is hidden).</summary>
        public static float Now; public static bool Autopilot; public static float Speed = 1;
        /// <summary>0..1 camera and world shake request; squared, clamped and scaled by the setting. Only Stage reads it.</summary>
        public static float Trauma; public static void Shake(float a) => Trauma = Mathf.Clamp01(Mathf.Max(Trauma, a));
        /// <summary>Freezes only the glass and its sparks for a moment. Glass and Fx read it.</summary>
        public static float HitStop;
        public static bool Calm => Prefs != null && Prefs.ReducedMotion;
    }

    public interface IModule { void Init(); void On(in Ev e); void Frame(float dt); }

    public enum View { Work, Wall, Shelf, Door, Window, Pot, Away }   // Work = the glass. Wall = tools. Shelf = colours and styles. Door = people, trips, orders. Window = look at the lit place. Pot = re-melting.

    /// <summary>The places, the cameras, the hooks. Folder Game/Stage.</summary>
    public interface IStage : IModule
    {
        Camera Cam { get; }
        /// <summary>The end of the pipe. The glass grows along its +Y. World up is up.</summary>
        Transform Lip { get; }
        /// <summary>Metres per blob unit for the kind being blown now.</summary>
        float Unit { get; }
        Place Shown { get; } View View { get; }
        void Go(Place p, bool instant); void Look(View v, int section = 0);
        /// <summary>Where a finished piece lands before it is hung or sold, and the hook a hung piece ends on.</summary>
        Vector3 Tray { get; } Transform Hook(Place p, int index); int HookCount(Place p);
        /// <summary>World position of an upgrade's object on the wall, for its chalk tag. False when it is not on screen.</summary>
        bool Peg(string upgradeId, out Vector3 world); void Highlight(string upgradeId);
        /// <summary>0..1 how lit the shown place looks right now (eased).</summary>
        float Lit { get; }
    }

    /// <summary>Hot glass, finished glass, and the light they throw. Folder Game/Glass.</summary>
    public interface IGlass : IModule
    {
        /// <summary>Builds a finished piece as an object whose origin is its hanging point. metres = size of one blob unit.</summary>
        GameObject Build(Piece p, Transform parent, float metres, bool lit);
        Vector3 HotCentre { get; } float HotRadius { get; } Color HotColour { get; }
    }

    /// <summary>Pipeline, sky, fog, reflections, quality, the twelve techniques. Folder Game/Gfx.</summary>
    public interface IGfx : IModule
    {
        int Tier { get; } void SetTier(int t);                              // 0 Low .. 3 Ultra
        bool Tech(int n); void SetTech(int n, bool on);                     // 1..12, the Graphics lab
        string TechName(int n);
        void Mood(Place p, float lit, bool instant);
        /// <summary>A lamp the world shader knows about (up to 32, nearest win). Returns a handle; colour is linear HDR.</summary>
        int AddLamp(Vector3 pos, Color colour, float radius); void SetLamp(int id, Vector3 pos, Color colour, float radius); void RemoveLamp(int id);
        /// <summary>The light pattern thrown by the glass in hand: centre, radius, colour, strength 0..1, seed.</summary>
        void SetCaustic(Vector3 from, float radius, Color colour, float strength, float spin);
        /// <summary>The shared world material for models (one shader, layers picked per vertex).</summary>
        Material World { get; } GameObject Model(string name, Transform parent = null);
        void Water(bool on, float y, Bounds area);                          // planar reflection plane
        Texture2D Capture(int w, int h);
    }

    public interface ISound : IModule { void Play(string name, float vol = 1, float pitch = 1, Vector3? at = null); void Unlock(); void Volumes(float master, float music, float sfx); }
    public interface IUi : IModule { bool Blocks(Vector2 screen); bool ModalOpen { get; } void Toast(string text); void Pop(Vector3 world, string text, float size, Color c); void Command(string name); }
    /// <summary>Sparks, steam, dust, embers, shards, confetti. Folder Game/Fx (owned with Glass).</summary>
    public interface IFx : IModule { void Burst(string kind, Vector3 at, Color c, float size, int count); }
}
