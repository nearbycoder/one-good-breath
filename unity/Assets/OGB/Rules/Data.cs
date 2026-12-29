using System; using System.Collections.Generic;
namespace OGB.Rules
{
    /// <summary>One size of glass: which place it is made in, how long a breath it wants and what a plain one is worth.</summary>
    public sealed class KindDef { public string Name, Many; public Place Place; public float Breath; public double Base; }

    /// <summary>Every table of the game: kinds, the tool wall, routes, places, orders. Numbers are tuned by tests/bot.</summary>
    public static class Data
    {
        const Section H = Section.Hands, F = Section.Fire, B = Section.Breath, C = Section.Colour, P = Section.People;
        const Place Be = Place.Bench, Sq = Place.Square, Ha = Place.Harbour, Ob = Place.Observatory, Cr = Place.Crater;

        public static readonly KindDef[] Kinds =
        {
            K("Marble", "marbles", Be, 2.1f, 1), K("Bead", "beads", Be, 2.3f, 3), K("Bauble", "baubles", Be, 2.6f, 9), K("Bottle", "bottles", Be, 3.0f, 26),
            K("Lantern", "lanterns", Sq, 3.3f, 110), K("Bell", "bells", Sq, 3.7f, 380),
            K("Float", "floats", Ha, 4.0f, 2000), K("Lens", "lenses", Ha, 4.4f, 8000),
            K("Cloche", "cloches", Ob, 4.9f, 50000), K("Dome", "domes", Ob, 5.8f, 220000),
            K("Moonlet", "moonlets", Cr, 5.8f, 1500000), K("Moon", "moons", Cr, 6.4f, 7000000),
        };
        static KindDef K(string n, string m, Place p, float s, double b) => new() { Name = n, Many = m, Place = p, Breath = s, Base = b };

        public static readonly string[] PlaceNames = Words.PlaceNames;
        public static readonly string[] ColourNames = Words.ColourNames;
        public static readonly string[] ShapeNames = Words.ShapeNames;
        public static readonly string[] SkinNames = Words.SkinNames;
        /// <summary>First kind of each place. Opening a place brings its first gather with it.</summary>
        public static readonly Kind[] FirstKind = { Kind.Marble, Kind.Lantern, Kind.Float, Kind.Cloche, Kind.Moonlet };
        /// <summary>How much light a place needs, and what the next place costs to open.</summary>
        public static readonly double[] LightNeed = Prices.Light;
        public static readonly double[] OpenCost = Prices.Open;
        /// <summary>Total light (one per place) at which each re-melt is offered.</summary>
        public static readonly double[] RemeltAt = Prices.Remelt;

        static UpgradeDef U(string id, Section s, Place from, double cost, string name, string line, string does, int max = 1, double grow = 1, bool verb = false, string needs = null, string rival = null, Colour? sand = null, double sandCost = 0)
            => new() { Id = id, Section = s, From = from, Cost = cost, Name = name, Line = line, Does = does, Max = max, Growth = grow, Verb = verb, Needs = needs, Rival = rival, Sand = sand, SandCost = sandCost };

        public static readonly UpgradeDef[] Upgrades =
        {
            U("block", H, Be, 60, "Cherrywood Block", "A wooden cup, wetter than you are.", "New shape: Block. Rounder, sags half as much, and grows 40% bigger before it sings.", verb: true),
            U("jacks", H, Be, 900, "Jacks", "Big tongs. They have opinions about necks.", "New shape: Jacks. Pinches a neck, and the far bubble fills faster and faster.", verb: true),
            U("paddle", H, Sq, 9000, "Cork Paddle", "For anything that would like to stand up on its own.", "New shape: Paddle. A flat foot and a wide bowl. The wider, the better paid.", verb: true),
            U("optic", H, Be, 2600, "Optic Mould", "Ribs, like a pumpkin. Or like you, in January.", "New shape: Optic. Turning winds the ribs, and every bit of twist is worth money.", verb: true),
            U("longdrop", H, Sq, 26000, "The Long Drop", "A hook, a height and some nerve.", "New shape: Long Drop. Stop turning and it stretches. Length pays. Evenness does not matter.", verb: true),
            U("twin", H, Ha, 1.1e6, "Twin Ring", "One is company.", "New shape: Twin. Two breaths a piece, and the two values multiply.", verb: true),
            U("cane", H, Be, 420, "Candy Cane", "Stripes from the sweetshop. Do not lick.", "New skin: Cane. Each whole turn winds the stripes and adds value.", verb: true),
            U("murrine", H, Sq, 15000, "Murrine Tray", "Four hundred flowers in a baking tin.", "New skin: Murrine. Flowers that open as the glass swells. The bigger they open, the more they pay.", verb: true),
            U("leaf", H, Ha, 420000, "Silver Leaf", "Do not sneeze.", "New skin: Silver Leaf. Tears into flecks as it stretches. The thinner, the better paid.", verb: true),
            U("thread", H, Ha, 2.4e6, "Trailing Thread", "Hot string. Works like string. Is not string.", "New skin: Thread. Laid in a spiral while you turn. Pays for twist and evenness together.", verb: true),
            U("crackle", H, Ob, 3.6e7, "Crackle Bucket", "Cold water, held with bad intent.", "New skin: Crackle. Let go early, while it is hot, and the crackle pays for what you gave up.", verb: true),
            U("chair", H, Be, 150, "Gaffer's Chair", "Orla's. Still has her cushion.", "The pipe turns itself, and each level turns it faster. Your hands can think about something else.", 3, 14, true),
            U("gloves", H, Be, 320, "Welsh Flannel Mitts", "Orla's. Darned eleven times. Rated for toast, but never told.", "Hold thinner glass: it bursts later, and thin glass pays more.", 4, 13),
            U("tweezers", H, Sq, 42000, "Tweezers", "For people who like three small things.", "Pieces come three at a time, a bit cheaper each. Closes the Mallet.", verb: true, rival: "mallet"),
            U("mallet", H, Sq, 42000, "Mallet", "For people who like one large thing.", "One gather in six comes out double size. Closes the Tweezers.", verb: true, rival: "tweezers"),

            U("gather", F, Be, 25, "Bigger Gather", "More glass on the pipe. That is the whole secret.", "Unlocks the next, larger thing to make.", 11, 5),
            U("furnace", F, Be, 12, "Furnace", "Do not let it go out.", "Hotter and bigger: everything you make is worth 30% more.", 8, 7.5),
            U("glory", F, Sq, 70000, "Glory Hole", "That is really what it is called.", "The glass reheats while you blow, so it never stiffens and never slows.", verb: true),
            U("annealer", F, Be, 1300, "Annealing Oven", "Cooling down slowly is a skill. Ask anyone.", "Thin and daring pieces survive the night, and pay more for it.", 5, 11),
            U("coal", F, Be, 90, "Good Coal", "Welsh. It says so on the lump.", "The next gather arrives sooner.", 4, 16),
            U("skylight", F, Ha, 700000, "Skylight", "A hole in the roof, but on purpose.", "Daring pays double and never costs you your chain. Closes the Hood.", verb: true, rival: "hood"),
            U("hood", F, Ha, 700000, "Copper Hood", "Keeps the draught off. Keeps the vicar off.", "The moment for a Good Breath is half as wide again. Closes the Skylight.", verb: true, rival: "skylight"),

            U("lungs", B, Be, 35, "Lungs", "Up the hill and back before breakfast.", "Blow faster.", 6, 9),
            U("cheeks", B, Be, 200, "Cheeks", "Like a hamster. A proud one.", "The first puff is instant. No slow start.", verb: true),
            U("whistle", B, Be, 550, "Whistle Tip", "It sings a bit sooner, and a bit longer.", "The note starts earlier and the moment is wider.", 3, 20, true),
            U("overtone", B, Ha, 3.6e6, "Overtone", "The note above the note.", "The Good Breath chain runs to 12, and each link rings a chord.", verb: true),
            U("bellows", B, Cr, 6e9, "Airship Bellows", "Off an airship. The airship was finished with them.", "Hold to pump. Breath never tires, and everything comes out twice the size.", verb: true),
            U("chorus", B, Ob, 9e7, "Chorus", "They were humming anyway.", "Every Good Breath, each of your people finishes a piece at once.", verb: true),

            U("amber", C, Be, 700, "Amber", "Marmalade, held up to a window.", "New colour: Amber. Stays hot longer and pays more.", verb: true),
            U("cobalt", C, Sq, 20000, "Cobalt", "The blue of a very good coat.", "New colour: Cobalt. Stiff: sags a third as much.", verb: true),
            U("ruby", C, Ha, 1.6e6, "Ruby", "There is real gold in it. Nobody tell Juno.", "New colour: Ruby. Daring pays double.", verb: true),
            U("sea", C, Sq, 30000, "Sea", "Ground up wave, more or less.", "New colour: Sea. Loves a slump: a slump counts as evenness. Spare sea sand makes it richer.", verb: true, sand: Colour.Sea, sandCost: 10),
            U("vaseline", C, Ha, 5e6, "Vaseline", "Uranium. Only a little. It is fine.", "New colour: Vaseline. Glows by itself, and hung pieces keep paying. Spare sand makes it richer.", verb: true, sand: Colour.Vaseline, sandCost: 12),
            U("moon", C, Ob, 1.5e8, "Moon", "It would like to go back up, please.", "New colour: Moon. Sags upwards, and grows half as big again. Spare sand makes it richer.", verb: true, sand: Colour.Moon, sandCost: 15),
            U("frit", C, Sq, 34000, "Frit", "Coloured grit. Tastes of nothing. Wick checked.", "Deeper colour: coloured glass pays 20% more.", 5, 12),
            U("mix", C, Ob, 6e7, "Mixing Plate", "Two colours who had not met.", "A second colour, swirled into the first. Pays for both.", verb: true),
            U("book", C, Sq, 50000, "Style Book", "Everything you ever did by accident, with names.", "Each named style you have found makes every piece worth a little more, for good.", 3, 40),

            U("wick", P, Be, 480, "Wick", "Nine. Thinks glass is a slow kind of candle.", "Hire Wick. Repeats your last good piece, with a wobble."),
            U("juno", P, Be, 3400, "Juno", "Lamplighter. Out of work. Mentions it.", "Hire Juno. Steady, quick, resigned."),
            U("twins", P, Sq, 36000, "Hal and Mal", "One wage, two opinions.", "Hire the Twins. Fast, and rarely the same twice."),
            U("vicar", P, Sq, 140000, "The Vicar", "Against vanity. For a very large window.", "Hire the Vicar. Slow, but his are worth more."),
            U("ines", P, Ha, 1.9e6, "Ines", "Harbourmaster. Says it will turn.", "Hire Ines. Comes and goes like clockwork, mostly comes."),
            U("osei", P, Ob, 5e7, "Dr. Osei", "Astronomer. Between moons.", "Hire Dr. Osei. The steadiest hands on the hill."),
            U("teach", P, Be, 5200, "Lessons", "Watch my hands. No, my hands.", "Steadier hands: everyone's copies are closer to yours.", 6, 9, needs: "wick"),
            U("copybook", P, Sq, 11000, "Copybook", "Copy it exactly. Then we will talk about style.", "Record any recent piece on anyone. They repeat what you give them.", verb: true, needs: "wick"),
            U("cart", P, Sq, 24000, "Cart", "Three good wheels.", "Trips to the crash site are quicker and bring back more.", 4, 14, needs: "wick"),
            U("bell", P, Be, 1700, "Door Bell", "It works. You will wish it did not.", "One more order at the door.", 2, 60),
            U("lamplighter", P, Ha, 900000, "Lamplighter's Pole", "Juno's. She never handed it in.", "Every piece you have hung earns a little, all the time.", needs: "juno"),
            U("song", P, Sq, 60000, "Work Song", "Eleven verses. Nine are about soup.", "People work faster.", 4, 15, needs: "wick"),
        };
        public const double LightPower = .27, PeopleLight = 1.5, TrickleRate = .0002, HeartWorth = .3;
        /// <summary>Price of the next level when `level` are owned. Tuned level by level where a smooth curve is not enough.</summary>
        public static double PriceOf(UpgradeDef d, int level) => d.Id == "gather" ? GatherCost[Math.Min(level + 1, GatherCost.Length - 1)] : Tuned.TryGetValue(d.Id, out var t) && level < t.Length ? t[level] : d.Cost * Math.Pow(d.Growth, level);
        /// <summary>By kind reached. The first kind of a place comes with the place.</summary>
        public static readonly double[] GatherCost = Prices.Gather;
        public static readonly Dictionary<string, double[]> Tuned = Prices.Of;
        static Dictionary<string, UpgradeDef> byId;
        public static UpgradeDef Def(string id) { if (byId == null) { var d = new Dictionary<string, UpgradeDef>(); foreach (var u in Upgrades) { d[u.Id] = u; double a = PriceOf(u, u.Id == "gather" ? 0 : 0), z = PriceOf(u, u.Max - 1); u.Cost = a; u.Growth = u.Max > 1 && a > 0 ? System.Math.Pow(z / a, 1.0 / (u.Max - 1)) : 1; } byId = d; } return id != null && byId.TryGetValue(id, out var r) ? r : null; }

        /// <summary>Upgrades that survive a re-melt: colours, people, places and what you learned about colour.</summary>
        public static bool Kept(string id) => Def(id) is { } d && (id is "amber" or "cobalt" or "ruby" or "sea" or "vaseline" or "moon" or "wick" or "juno" or "twins" or "vicar" or "ines" or "osei" or "copybook" or "cart" or "bell" or "book" or "mix");

        public static readonly string[] PersonIds = { "wick", "juno", "twins", "vicar", "ines", "osei" };
        public static readonly string[] PersonNames = Words.PersonNames;
        public static readonly string[] PersonTrades = Words.PersonTrades;
        public static readonly float[] PersonSeconds = { 14, 12, 9.5f, 21, 11.5f, 11 };
        public static readonly float[] PersonSkill = { .42f, .55f, .45f, .6f, .62f, .72f };
        public static readonly double[] PersonWorth = { 1, 1, 1, 2.1, 1.15, 1.3 };

        public static readonly RouteDef[] Routes =
        {
            new() { Name = "The Tideline", Line = "Where the splash came ashore. Bring a bucket.", Seconds = 150, Sand = Colour.Sea, Amount = 6, From = Sq },
            new() { Name = "The Glowing Field", Line = "Turnips you could read by.", Seconds = 240, Sand = Colour.Vaseline, Amount = 7, From = Ha },
            new() { Name = "The Rim", Line = "As near as the sheep will go.", Seconds = 330, Sand = Colour.Moon, Amount = 8, From = Ob },
            new() { Name = "Right Up To It", Line = "You can put your hand on it. It is not cold.", Seconds = 360, Sand = Colour.Moon, Amount = 18, From = Cr },
        };
        /// <summary>What the cart may bring back beside sand. The key before the bar is the effect.</summary>
        internal static readonly string[] Finds =
        {
            "sand|A second sack. Double the sand.", "glints|A tin of glints somebody buried. A good minute's takings.", "warm|A lump that is still warm. Everyone works double for three minutes.",
            "light|A lamp, still lit. It lights the place a little.", "orders|A bundle of letters. Every order at the door pays half as much again.", "chain|A tuning fork. Your chain is full.",
        };

    }
}
