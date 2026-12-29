using System; using System.Collections.Generic;
namespace OGB.Rules
{
    /// <summary>The Style Book. Every piece is one of these; the first rule that fits, from the rarest down, names it.</summary>
    public sealed partial class GameRules
    {
        static StyleDef S(string n, string l, bool secret = false) => new() { Name = n, Line = l, Secret = secret };
        public StyleDef[] Styles => StyleTable;
        public static readonly StyleDef[] StyleTable =
        {
            /* 0*/ S("Good Round One", "Round, even, let go at the right moment. Start here. End here."),
            /* 1*/ S("Honest Wobble", "Nearly round. So is the world."),
            /* 2*/ S("Slump", "It got tired. Who has not."),
            /* 3*/ S("Gob", "Let go rather early. Heavy for its size, like a biscuit."),
            /* 4*/ S("Soap Bubble", "Very even, very thin. Look at it from over there."),
            /* 5*/ S("The Near Miss", "One more second and it was confetti. Named after the pub."),
            /* 6*/ S("Onion", "A little past the moment. Makes nobody cry."),
            /* 7*/ S("Flying Saucer", "Spun flat. It has been seen over the church.", true),
            /* 8*/ S("Angel Hair", "Burst. Orla used to stuff cushions with it, once."),
            /* 9*/ S("Party Weather", "Burst, with trimmings. Swept up and sold by the scoop."),
            /*10*/ S("Red Rain", "Burst ruby. Expensive to walk through."),
            /*11*/ S("Lucky Penny", "Burst with the leaf on. Found in shoes until spring."),
            /*12*/ S("Shooting Star", "Burst moon glass. It all went up. Make a wish.", true),
            /*13*/ S("Champagne", "Burst with a neck on. Somebody cheered."),
            /*14*/ S("Two for Sorrow", "Got one bubble right, then got ambitious.", true),
            /*15*/ S("Cannonball", "Block-round and dead even. Do not roll it at the vicar."),
            /*16*/ S("Pudding", "Round from the block, then sat down."),
            /*17*/ S("Fishbowl", "Block-round and thin. The fish is extra."),
            /*18*/ S("Medicine Bottle", "One spoon, twice a day."),
            /*19*/ S("Genie", "A long neck and a lot of nerve. Rub it and see."),
            /*20*/ S("Swan", "The neck went its own way. Better for it."),
            /*21*/ S("Scent Bottle", "Small with a neck. Smells of furnace."),
            /*22*/ S("Fruit Bowl", "Flat-footed and wide. Currently one lemon."),
            /*23*/ S("Goldfish Heaven", "Wide, thin and level. You could not fault it."),
            /*24*/ S("Hat", "Stood up, leaned over. Somebody will wear it."),
            /*25*/ S("Pumpkin", "Ribs, hardly twisted. Would make a good coach."),
            /*26*/ S("Barley Sugar", "Ribs with a proper twist in them."),
            /*27*/ S("Whirlpool", "Turned until the ribs went dizzy."),
            /*28*/ S("Icicle", "Long, thin, and sulks in the sun."),
            /*29*/ S("Walking Stick", "Long, with a bend in. Somebody's grandfather is delighted."),
            /*30*/ S("Organ Pipe", "Long and dead straight. Hums if you ask it."),
            /*31*/ S("Snowman", "Two breaths, one on the other. No scarf supplied."),
            /*32*/ S("Cottage Loaf", "Two breaths, both good. Still warm."),
            /*33*/ S("Lazy Gourd", "Two breaths, one opinion about gravity."),
            /*34*/ S("Humbug", "Straight stripes. Wick has licked it."),
            /*35*/ S("Barber's Pole", "Stripes, well wound. Short back and sides."),
            /*36*/ S("Seaside Rock", "Stripes wound tight, all the way through."),
            /*37*/ S("Meadow", "Flowers, half open."),
            /*38*/ S("Thousand Flowers", "Every one of them open. The bees are confused."),
            /*39*/ S("Pocket Money", "Leaf, still mostly in one piece."),
            /*40*/ S("Night Sky", "Leaf torn to stars. Cobalt behind. Do not count them."),
            /*41*/ S("Fish Scales", "Leaf torn small. Slippery to look at."),
            /*42*/ S("Beehive", "A thread laid so evenly it looks like work."),
            /*43*/ S("Bird's Nest", "A thread laid by somebody thinking of lunch."),
            /*44*/ S("Frost on the Pond", "Dipped hot, cracked all over, perfectly sound."),
            /*45*/ S("Old Plate", "Cracked late and gently. Looks inherited."),
            /*46*/ S("Low Tide", "Sea glass, lying down, where it belongs."),
            /*47*/ S("Marmalade", "Amber, round and even. Spread thinly."),
            /*48*/ S("Reading Light", "Vaseline, thin enough to read by. Do not eat near it."),
            /*49*/ S("Runaway", "Moon glass that leaned for the door. Tie it down.", true),
            /*50*/ S("Heart in Mouth", "Ruby, right at the edge. You both held your breath."),
            /*51*/ S("Weather Map", "Two colours who met in the middle and stayed."),
        };

        /// <summary>The name of a piece, from what it measured. Pure: the same piece always has the same name.</summary>
        public static int StyleOf(Piece p)
        {
            if (p == null) return 0;
            Skin k = p.Skin; Shape s = p.Shape; Colour c = p.Colour;
            if (p.Burst) return p.Twin ? 14 : c == Colour.Moon ? 12 : c == Colour.Ruby ? 10 : k == Skin.Leaf ? 11 : s == Shape.Jacks ? 13 : k != Skin.Plain ? 9 : 8;
            bool slump = p.Slump > .34f, bold = p.Daring > .02f;
            if (p.Tall < .8f && s == Shape.Free && !slump) return 7;
            if (p.Daring > .62f) return c == Colour.Ruby ? 50 : s == Shape.Jacks ? 19 : 5;
            switch (k)   // a skin names the piece; a plain one is named by its shape, then its colour
            {
                case Skin.Cane: return p.Twist < 1f ? 34 : p.Twist < 2.6f ? 35 : 36;
                case Skin.Murrine: return p.Size < 1.25f ? 37 : 38;
                case Skin.Leaf: return c == Colour.Cobalt ? 40 : p.Thin < .6f ? 39 : 41;
                case Skin.Thread: return p.Even > .72f && p.Twist > 1f ? 42 : 43;
                case Skin.Crackle: return p.Hot > .62f ? 44 : 45;
            }
            if (p.Size < .72f) return s == Shape.Jacks ? 21 : 3;
            if (p.Mix != null && p.Perfect && s == Shape.Free) return 51;
            if (c == Colour.Moon && slump) return 49;
            if (c == Colour.Sea && slump) return 46;
            if (p.Twin) return slump ? 33 : p.Perfect ? 32 : 31;
            switch (s)
            {
                case Shape.Block: return p.Slump > .2f ? 16 : p.Thin > .8f ? 17 : 15;
                case Shape.Jacks: return slump ? 20 : bold ? 19 : 18;
                case Shape.Paddle: return slump ? 24 : p.Thin > .76f && p.Even > .8f ? 23 : 22;
                case Shape.Optic: return p.Twist < 1f ? 25 : p.Twist < 2.8f ? 26 : 27;
                case Shape.LongDrop: return p.Slump > .36f ? 29 : p.Tall > 1.9f && p.Slump < .25f ? 30 : 28;
            }
            if (c == Colour.Amber && p.Even > .72f) return 47;
            if (c == Colour.Vaseline && p.Thin > .6f) return 48;
            if (slump) return 2;
            if (p.Thin > .82f && p.Even > .85f) return 4;
            if (bold) return 6;
            return p.Even > .74f && p.Perfect ? 0 : 1;
        }
    }
}
