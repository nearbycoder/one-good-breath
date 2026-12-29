using System;
using System.Collections.Generic;

// The shared vocabulary. Rules/ never touches Unity. Everything on screen is a reading of these types.
namespace OGB.Rules
{
    public enum Colour { Clear, Amber, Sea, Cobalt, Ruby, Vaseline, Moon }
    public enum Shape { Free, Block, Jacks, Paddle, Optic, LongDrop, Twin }
    public enum Skin { Plain, Cane, Murrine, Leaf, Thread, Crackle }
    public enum Place { Bench, Square, Harbour, Observatory, Crater }
    public enum Kind { Marble, Bead, Bauble, Bottle, Lantern, Bell, Float, Lens, Cloche, Dome, Moonlet, Moon }
    public enum Section { Hands, Fire, Breath, Colour, People }
    public enum Phase { Gathering, Ready, Blowing, LettingGo, Finale, Done }

    /// <summary>A finished piece. Small enough to save by the dozen, complete enough to draw again exactly as it was made.</summary>
    [Serializable]
    public sealed class Piece
    {
        public int Id; public Kind Kind; public Shape Shape; public Skin Skin; public Colour Colour; public Place Place;
        public uint Seed;
        /// <summary>Outline from the pipe end (0) to the far end (N-1): outer radius and distance along the axis, both in blob units.</summary>
        public float[] R = new float[Blob.N], Y = new float[Blob.N];
        /// <summary>Wall thickness along the outline, blob units. Thin glass is paler and rings higher.</summary>
        public float[] W = new float[Blob.N];
        /// <summary>How far the axis has slumped sideways at each ring, blob units, in the glass's own frame.</summary>
        public float[] SX = new float[Blob.N], SY = new float[Blob.N];
        /// <summary>All 0..1 except Size (1 = the usual size for the kind), Twist (whole turns) and Tall (height / width).</summary>
        public float Size, Even, Thin, Daring, Twist, Tall, Slump;
        public bool Burst, Perfect; public int Chain;
        public int Style; public double Value;
        /// <summary>0 = the player, 1.. = apprentice.</summary>
        public int By;
        /// <summary>Second colour swirled in, or null. Hot = mean temperature when it left the pipe (crackle pays for it). Twin = it has two bubbles.</summary>
        public Colour? Mix; public float Hot; public bool Twin;
    }

    /// <summary>The living gather on the end of the pipe. Rings run from the pipe (0) to the tip (N-1).
    /// One blob unit is the radius a well-blown piece of the current kind should reach. The view multiplies by Stage.Unit.</summary>
    public sealed class Blob
    {
        public const int N = 28;
        public float[] R = new float[N], Y = new float[N], W = new float[N];
        /// <summary>Temperature per ring: 1 = straight from the furnace (white-orange), .5 = glowing orange and soft, .25 = dull red and stiff, 0 = clear and set.</summary>
        public float[] T = new float[N];
        /// <summary>Slump of the axis per ring in WORLD axes: X = sideways, Y = up (so it goes negative as it sags).</summary>
        public float[] SX = new float[N], SY = new float[N];
        public float Angle, Spin;          // the pipe: radians, radians per second
        public float Air, Glass, Heat;     // volumes in cubic blob units, mean temperature
        public float Even, Thin, Twist, Tall;
        /// <summary>0 at rest, 1 = the exact moment to let go, above 1 = living dangerously, SingBurst = gone.</summary>
        public float Sing; public float SingLow = .86f, SingHigh = 1.08f, SingBurst = 1.35f;
        public float Life, Blow; public Phase Phase; public int Breath;   // seconds since the gather, 0..1 how hard air is moving now, which breath of the piece
        public Kind Kind; public Shape Shape; public Skin Skin; public Colour Colour; public Colour? Mix; public uint Seed;
    }

    public enum EvType
    {
        Gathered,        // a new gather is on the pipe
        BlowStart, BlowStop,
        Sing,            // Sing crossed SingLow: the ringing note starts
        LetGo,           // P left the pipe. N = its value. A = 1 if perfect
        Burst,           // P went too far and became confetti. Still worth something
        Paid,            // N glints arrived (apprentices are merged: A = who, B = how many pieces)
        NewStyle,        // A = style index, first time ever
        OrderFilled,     // A = order slot, N = bonus, Text = who asked
        OrderNew,        // A = order slot
        Bought,          // Text = upgrade id, A = new level
        Hung,            // P was hung at place A, hook B
        Light,           // A = place, N = 0..1 the new light level (sent on whole percents)
        CanOpen, PlaceOpened, // A = place
        PersonMade,      // apprentice A finished P
        TripBack,        // A = route
        Remelted,        // N = hearts gained
        CanRemelt,
        Letter,          // Text = key into Words.Letters
        FinaleBegin, FinaleBeat, FinaleReady, FinaleLetGo, Credits, // FinaleBeat: A = beat number
        AwayBack
    }
    public struct Ev { public EvType Type; public int A, B; public double N; public Piece P; public string Text; }

    public sealed class UpgradeDef
    {
        public string Id, Name, Line, Does;         // Line = the voice, Does = plain words for what changes
        public Section Section; public int Max = 1; public double Cost, Growth = 1; public Place From;
        public string Needs;                        // another upgrade id, or null
        public string Rival;                        // either/or partner: owning one closes the other until it is refunded (free)
        public bool Verb;                           // changes how the game is played
        public Colour? Sand; public double SandCost; // some also cost sand
    }

    public sealed class Order { public string Who, Text; public Kind? Kind; public Colour? Colour; public Shape? Shape; public Skin? Skin; public string Want; public double Mult; public bool Even, Thin, Slumped, Burst, Tall; }
    public sealed class Person { public string Name, Trade; public bool Hired; public Piece Copy; public float Skill, Progress, Seconds; public int Made; }
    public sealed class Trip { public int Route; public double Left, Total; public bool Out, Back; public string[] Finds; }
    public sealed class RouteDef { public string Name, Line; public double Seconds; public Colour Sand; public double Amount; public Place From; }
    public sealed class AwayReport { public double Seconds, Counted, Glints; public int Pieces; public string[] Choices; public List<Piece> Best = new(); }
    public sealed class FinaleState { public bool On, Ready, LetGo, Done; public float Progress; public int Beat; public float Hold; }
    public sealed class StyleDef { public string Name, Line; public bool Secret; }
}
