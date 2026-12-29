using System.Collections.Generic;
using System.Text;

namespace OGB.Rules
{
    /// <summary>Every line the player reads that is not an upgrade, a style or a route. Plain data.
    /// A signed letter ends with a line break and then the name, so the last line can be set smaller and to the right.</summary>
    public static class Words
    {
        public const string Title = "One Good Breath", Tagline = "The moon fell down. You blow glass. Start small.";

        // ---------------------------------------------------------------- names, in enum order

        public static readonly string[] KindNames = { "Marble", "Bead", "Bauble", "Bottle", "Lantern", "Bell", "Float", "Lens", "Cloche", "Dome", "Moonlet", "Moon" };
        public static readonly string[] KindPlurals = { "marbles", "beads", "baubles", "bottles", "lanterns", "bells", "floats", "lenses", "cloches", "domes", "moonlets", "moons" };
        public static readonly string[] ShapeNames = { "Free", "Block", "Jacks", "Paddle", "Optic", "Long Drop", "Twin" };
        public static readonly string[] ShapeLines =
        {
            "Just you and the pipe. It sags if you stop turning.",
            "A wet cherrywood cup. Rounder, steadier and bigger.",
            "Pinches a neck. All the air goes to the far end.",
            "Flattens the base, so it can stand up without you.",
            "Presses ribs in. Turning twists them, and twist is paid by the turn.",
            "Stop turning and it stretches. Length is money, straightness isn't.",
            "Two breaths, one piece. The two halves multiply."
        };
        public static readonly string[] SkinNames = { "Plain", "Cane", "Murrine", "Silver Leaf", "Thread", "Crackle" };
        public static readonly string[] SkinLines =
        {
            "Nothing on it. Some people prefer that.",
            "Stripes. Every full turn winds them tighter and adds to the price.",
            "Small glass flowers. They open as it swells.",
            "Silver that tears as the glass stretches. Thin is best.",
            "A hot thread, laid round while you turn.",
            "Let go early, while it's hot, and it cracks like pond ice."
        };
        public static readonly string[] ColourNames = { "Clear", "Amber", "Sea", "Cobalt", "Ruby", "Vaseline", "Moon" };
        public static readonly string[] ColourLines =
        {
            "Honest. Does what you do.",
            "Stays hot longer.",
            "Likes a droop. Sagging counts as even.",
            "Stiff. Sags a third as much.",
            "Daring pays double.",
            "Glows, and goes on paying from the shelf.",
            "Lighter than air. Sags upwards, and grows half as big again."
        };
        public static readonly string[] PlaceNames = { "The Bench", "The Square", "The Harbour", "The Observatory", "The Crater" };
        public static readonly string[] PlaceLines =
        {
            "A furnace, a stool, and Orla's handwriting on everything.",
            "Wet cobbles, crooked houses, and a pub that got lucky.",
            "Black water, standing still, waiting to be told.",
            "No roof, one telescope, a great deal of sky.",
            "The moon, half in the ground. It hasn't moved. People have checked."
        };
        public static readonly string[] PersonNames = { "Wick", "Juno", "Hal and Mal", "The Vicar", "Ines", "Dr. Osei" };
        public static readonly string[] PersonTrades = { "Candles, aged nine", "Lamplighter, lately", "Twins, one wage", "Vicar", "Harbourmaster", "Astronomer, between moons" };
        public static readonly string[] SectionNames = { "Hands", "Fire", "Breath", "Colour", "People" };

        // ---------------------------------------------------------------- letters

        public static string Letter(string key) => key != null && Letters.TryGetValue(key, out var s) ? s : "";

        public static readonly Dictionary<string, string> Letters = new()
        {
            ["bench.0"] = "Gone to look at the moon. Back Thursday. Do not let the furnace go out.\nOrla",
            ["bench.25"] = "There is a light on at the glassworks. I can see my own hands. I'd forgotten the left one.\nMrs. Tansley, The Near Miss",
            ["bench.50"] = "It has been Thursday twice now. I went in and watered the geranium and ate the cake. Your aunt won't mind about the geranium.\nMrs. Tansley",
            ["bench.75"] = "Somebody is standing outside your window. It is most of the village. They are being polite about it.",
            ["bench.100"] = "You've run out of shelf. That bench has wheels, if you kick the brake. The square is downhill.\nJuno, formerly lamps",

            ["square.0"] = "The moon came down on a Tuesday and missed us by a field. We used to be The Plough.\nMrs. Tansley, The Near Miss",
            ["square.25"] = "Three windows lit on the north side. The residents have seen each other's wallpaper and are adjusting.\nConstable Bray",
            ["square.50"] = "I counted your lamps. There are more than I used to look after. I'm not saying anything by that.\nJuno",
            ["square.75"] = "The pub has put its tables out. People sit at them and look up, out of habit.",
            ["square.100"] = "You can read a newspaper in the square now, and people are. Ines says the harbour next, and bring a coat.\nJuno",

            ["harbour.0"] = "No tide since the moon came down. The water just stands there. So do the boats. Mind the third step.\nInes, harbourmaster",
            ["harbour.25"] = "Home. You were out. Furnace lit, well done. Gone to see what that glow is in the square.\nOrla, on the back of an envelope",
            ["harbour.50"] = "You just missed your aunt. She looked at every lamp in the square, one at a time, and asked which way you went. I said the harbour. She said \"Naturally.\"\nJuno",
            ["harbour.75"] = "Two boats went out by your light and two came back. That is the right number.\nInes",
            ["harbour.100"] = "The big lamp turned over at nine and lit the hill. There's a door up there, and somebody waving. They may have been waving for some time.\nInes",

            ["observatory.0"] = "You'll be the glass. Come in, mind the sky. The roof went when the moon went past it.\nDr. Osei, astronomer, between moons",
            ["observatory.25"] = "Got to the harbour. You'd gone. Ines gave me tea and a look. That is a good lighthouse.\nOrla",
            ["observatory.50"] = "The beans have come up under your cloches. They lean towards the glass, not the stars. I have made a note of it.\nDr. Osei",
            ["observatory.75"] = "I have preached against vanity for twenty years. From up here I can see my own church with the lights on, and I should like to withdraw some of it.\nThe Vicar",
            ["observatory.100"] = "I have done the sums. We can't put the old one back. It's cracked, and nobody has the ladder. How big can you go?\nDr. Osei",

            ["crater.0"] = "It's smaller than it looked. I think most of it was shine.\nWick",
            ["crater.25"] = "Everybody has walked up with a lamp. Strictly it's a procession and they need a permit. I've brought a lamp.\nConstable Bray",
            ["crater.50"] = "Reached the top of the hill and saw your lights going down the other side. I give up. Going home to sit by the furnace. No moon and a bad road, so don't wait up.\nOrla",
            ["crater.75"] = "Your little moons have stayed where you put them. I have begun naming them. The children have begun renaming them.\nDr. Osei",
            ["crater.100"] = "We've brought the bellows off the airship. It took forty of us and Mal. Everyone has eaten. Whenever you like.\nHal",

            ["first.piece"] = "One marble. It can live on the workbench, next to the ring where Orla puts her tea.",
            ["first.burst"] = "Too much breath, and now it's gold fluff. Nan Gill buys it by the bag. She does hats.",
            ["first.perfect"] = "You let go while it was singing. Orla calls that a good breath. She says most people talk through theirs.",
            ["first.order"] = "There's an order at the door. No hurry. They've brought sandwiches.",
            ["first.style"] = "Orla keeps a book of these. When the glass does something new she gives it a name, so she can say it was on purpose.",
            ["first.trip"] = "The cart is back with sand in it, and two things nobody will identify. You can keep one.",
            ["first.person"] = "You're an employer now. They will copy what you do, including the parts you'd rather they didn't.",

            ["person.wick"] = "I'm nine and I know candles. This is a candle that takes longer. I can start now.\nWick",
            ["person.juno"] = "I lit forty-four lamps a night until the moon landed on the gasworks. It's fine. I've got my own pole.\nJuno",
            ["person.twins"] = "We take one wage, so it's like getting half of us free. Don't ask which half.\nHal and Mal",
            ["person.vicar"] = "I have often spoken against vanity. I would like to learn to make a very large window. I'll bring my own apron.\nThe Vicar",
            ["person.ines"] = "I've a harbour with no tide in it. You can have the hours I used to spend on high water.\nInes",
            ["person.osei"] = "I'm used to working nights, and to looking at one thing for a very long time. I believe that's the job.\nDr. Osei",

            ["colour.clear"] = "Clear glass hides nothing, including the thumbprint.",
            ["colour.amber"] = "Amber holds its heat, so you have longer to change your mind. It's the colour of the pub window before you've gone in.",
            ["colour.sea"] = "Sea green, from the sand at the edge of the crater. It likes to droop. Let it, and people pay as if you'd kept it straight.",
            ["colour.cobalt"] = "Cobalt is stiff and hardly sags. Constable Bray says it's the only colour he'd leave alone in a room.",
            ["colour.ruby"] = "Ruby looks black until there's a light behind it. It pays double when you frighten yourself.",
            ["colour.vaseline"] = "The turnip field by the crash site glows at night, and this is why. It goes on earning from the shelf. Wash your hands.",
            ["colour.moon"] = "Moon dust, melted. It sags upwards. Keep hold of the pipe.",

            ["remelt.1"] = "Under the lid of the pot, in chalk: \"Don't sulk. It's all still in there.\"\nOrla",
            ["remelt.2"] = "The ironmonger took your tools back and is selling them to you again at a tenth of the price. He won't be drawn on why.",
            ["remelt.3"] = "Wick asked where the old ones go. I said into the new ones. Wick held one up to the lamp for a while and said yes, there.\nJuno",
            ["remelt.4"] = "Further round the lid: \"The fourth time, I kept my favourite back. It sat on the shelf and did nothing. Put it in.\"\nOrla",
            ["remelt.5"] = "The pot has a colour of its own now. Nobody ordered it. Mrs. Tansley says it looks like here.",

            ["trip.0"] = "There's a folding chair on the shingle, facing the moon, and a flask beside it. The tea is still warm. No aunt.",
            ["trip.1"] = "One glove, and a signpost the moon has knocked round to face the wrong way. That accounts for some of the Thursdays.",
            ["trip.2"] = "Chalked on a boulder in Orla's writing: \"Seen it. That won't mend. Going home to see about the furnace.\"",
            ["trip.3"] = "There are old footprints here, right up to the side of it, in Orla's size. It looks as though she knocked.",

            ["finale.0"] = "Everyone has stopped talking. Somebody is holding the dog.",
            ["finale.1"] = "Wick joins in, then Juno. The glass jumps.",
            ["finale.2"] = "Hal and Mal are on the same handle. The Vicar has rolled up both sleeves.",
            ["finale.3"] = "Ines is calling the strokes. Dr. Osei has put down the notebook.",
            ["finale.4"] = "Your colours go in, one at a time. Nobody pushes.",
            ["finale.5"] = "Look back. The bench, the square, the harbour, the hill. They're all sending what they've got.",
            ["finale.6"] = "It's singing every note at once. It isn't going to burst.",
            ["finale.7"] = "Let go.",

            ["end.orla"] = "There you are. It's Thursday.",
            ["endless.1"] = "Other villages have written in. Little Soke would like one in green. Great Soke would like one bigger than Little Soke's. No rush.",
            ["away"] = "The furnace didn't go out. There's a shelf of new glass to look at, and some tea from earlier."
        };

        // ---------------------------------------------------------------- the ending

        /// <summary>One short prompt per finale beat, 0..7. The last one is the only thing on screen.</summary>
        public static readonly string[] FinalePrompts = { "Hold", "Keep going", "Let them help", "Keep turning", "Here come your colours", "Look back", "Listen", "let go" };
        /// <summary>Shown when the player lets go before the end. Nothing is lost.</summary>
        public const string FinaleWaiting = "It'll keep. Carry on when you like.";
        public const string FinaleAsk = "One breath, about a minute long. You can stop in the middle. It will wait.";
        /// <summary>After the moon leaves the pipe, one line each as the light crosses the places. Then Letters["end.orla"].</summary>
        public static readonly string[] Ending =
        {
            "It comes off the pipe.",
            "It doesn't fall.",
            "The crater has shadows again.",
            "Then the hill.",
            "Then the harbour, where the water has started to move.",
            "Then the square.",
            "Then a workbench, and the first marble you made."
        };
        /// <summary>Notes that can appear between the credits.</summary>
        public static readonly string[] CreditNotes =
        {
            "High water, 6.42. I checked it twice.\nInes",
            "They've asked me to put the lamps out at night, so people can see it. So that's a job.\nJuno",
            "No longer between moons.\nDr. Osei",
            "Mum says it's the biggest candle she's ever seen. I didn't correct her.\nWick",
            "We're keeping the name.\nMrs. Tansley, The Near Miss"
        };
        public static readonly string[] Credits =
        {
            "One Good Breath",
            "",
            "Made with Claude and bloodshot, in Unity 7,",
            "for Josh Hamilton at nearbycoder.",
            "",
            "The village, the tools, the moon and the people",
            "were written as code and built with bloodshot.",
            "",
            "The music and the sounds were written as code too.",
            "",
            "Seen at the glassworks",
            "Wick",
            "Juno",
            "Hal and Mal, one credit",
            "The Vicar",
            "Ines",
            "Dr. Osei",
            "",
            "Heard at the door",
            "Mr. Pell",
            "The postmistress",
            "Mrs. Tansley",
            "Constable Bray",
            "Nan Gill, and the goat",
            "",
            "Orla, back Thursday",
            "",
            "The glass was made by you.",
            "",
            "Thank you for not letting the furnace go out."
        };
        /// <summary>The player's own numbers, for the end of the credits. Leaves out anything that is zero.</summary>
        public static List<string> CreditTally(long pieces, long burst, int styles, int hung)
        {
            var l = new List<string>();
            if (pieces > 0) l.Add(pieces == 1 ? "1 breath" : pieces + " breaths");
            if (burst > 0) l.Add(burst + " of them too long");
            if (styles > 0) l.Add(styles == 1 ? "1 thing with a name" : styles + " things with names");
            if (hung > 0) l.Add(hung + " still hanging up");
            return l;
        }

        // ---------------------------------------------------------------- orders

        static Order O(string who, string text, double mult = 3, Kind? k = null, Colour? c = null, Shape? s = null, Skin? n = null, bool even = false, bool thin = false, bool slump = false, bool burst = false, bool tall = false)
        {
            var o = new Order { Who = who, Text = text, Mult = mult, Kind = k, Colour = c, Shape = s, Skin = n, Even = even, Thin = thin, Slumped = slump, Burst = burst, Tall = tall };
            o.Want = Want(o); return o;
        }
        /// <summary>The order in plain words, using the names on the dials: "Lantern, Cobalt, tall".</summary>
        public static string Want(Order o)
        {
            var b = new StringBuilder();
            void Add(string s) { if (b.Length > 0) b.Append(", "); else if (s.Length > 0) s = char.ToUpperInvariant(s[0]) + s.Substring(1); b.Append(s); }
            if (o.Kind is Kind k) Add(KindNames[(int)k]);
            if (o.Colour is Colour c) Add(c == Colour.Moon ? "Moon glass" : ColourNames[(int)c]); // "Moon" alone is the kind
            if (o.Skin is Skin n) Add(SkinNames[(int)n]);
            if (o.Shape is Shape s) Add(ShapeNames[(int)s]);
            if (o.Even) Add("even"); if (o.Thin) Add("thin"); if (o.Tall) Add("tall"); if (o.Slumped) Add("sagging"); if (o.Burst) Add("burst");
            return b.Length == 0 ? "Anything" : b.ToString();
        }
        /// <summary>How to do the hard part of an order, or empty when picking the right dials is enough.</summary>
        public static string How(Order o) => o == null ? "" : o.Burst ? "Keep blowing until it goes." : o.Slumped ? "Stop turning and let it droop." : o.Thin ? "Wait for it to sing, then wait a little longer."
            : o.Tall ? "The Long Drop does this. Stop turning and let it stretch." : o.Even ? "Keep it turning the whole way." : "";

        /// <summary>The first StarterOrders entries need nothing but a pipe. Kind.Moon orders come from other villages and belong to endless mode.</summary>
        public const int StarterOrders = 14;
        public static readonly Order[] Orders =
        {
            // nothing owned
            O("Edie, six", "A marble. I had one, and now the well has it.", k: Kind.Marble),
            O("Constable Bray", "Something even. I've had enough of things being slightly off.", even: true),
            O("Mrs. Tansley", "One that's sagged. It's for the end of the bar, where Mr. Pell sits.", slump: true),
            O("Nan Gill", "Burst one for me. The gold stuff does very well on hats.", burst: true),
            O("Mr. Pell", "Anything you like. I've no opinion at the moment."),
            O("Miss Ferris, the school", "As thin as you can. I'm teaching see-through on Friday.", 3.5, thin: true),
            O("The Colonel", "Whatever you're making next. I like a surprise, if I'm told about it."),
            O("The piano tuner", "An even one. If it rings true I'll know, and I'll say.", even: true),
            O("The knitting circle", "A droopy one. We have a cushion it would suit.", slump: true),
            O("Dr. Lovage, the vet", "Thin, like a frog's eyelid. You'll have to take my word for that.", 3.5, thin: true),
            O("Edie's brother", "The loudest pop you can do. I'll stand back.", burst: true),
            O("The allotment society", "A burst one, for the bean rows. It looks like frost and the slugs believe it.", burst: true),
            O("Widow Hask", "One that's let itself go. I've been meaning to try it.", slump: true),
            O("The ironmonger", "Even, please. I sell spirit levels. I have a name to keep up.", even: true),

            // clear
            O("The optician", "Clear and thin. Nothing clever.", 3.5, c: Colour.Clear, thin: true),
            O("The doctor", "Clear and dead even. I look at people through it.", 3.5, c: Colour.Clear, even: true),
            O("The magistrate", "Clear. I've nothing against colour. I just don't want it in the house.", c: Colour.Clear),

            // amber
            O("Mrs. Tansley", "Amber, for the snug. Everyone looks better in it, including the pie.", c: Colour.Amber),
            O("Mr. Pell", "Amber. The postmistress said it was a nice colour. I was only in for a stamp.", c: Colour.Amber),
            O("The beekeeper", "Amber and thin. If the bees don't come and look, I'll want to know why.", 3.5, c: Colour.Amber, thin: true),
            O("The Colonel", "Something amber that has given up halfway. It's a portrait.", 3.5, c: Colour.Amber, slump: true),
            O("Miss Ferris, the school", "Tall and amber, for the top of the hall. Last year it was a turnip.", 3.5, c: Colour.Amber, tall: true),
            O("Mr. Dunmore, the baker", "Amber, and round as a bun. I'll know.", 3.5, c: Colour.Amber, s: Shape.Block, even: true),
            O("The allotment society", "A wide amber bowl. The marrow is coming indoors.", 3.5, c: Colour.Amber, s: Shape.Paddle),

            // cobalt
            O("Mr. Pell", "Something tall and blue. I'm only one of those.", 3.5, c: Colour.Cobalt, tall: true),
            O("Widow Hask", "Blue, please. He never liked blue.", c: Colour.Cobalt),
            O("Dr. Lovage, the vet", "A blue one for the waiting room. It settles the spaniels.", c: Colour.Cobalt),
            O("Constable Bray", "Blue, even, official. It's going over the station door.", 3.5, c: Colour.Cobalt, even: true),
            O("The chemist", "A blue bottle with a narrow neck. If it looks like medicine, half of them get better.", 3.5, c: Colour.Cobalt, s: Shape.Jacks),
            O("The sexton", "Blue, with a flat bottom. The last one rolled into the crypt.", 3.5, c: Colour.Cobalt, s: Shape.Paddle),
            O("Edie, six", "Blue with stripes, like the good sweets.", 3.5, c: Colour.Cobalt, n: Skin.Cane),
            O("The fishmonger", "A long blue one. It's an eel, if anyone asks.", 3.5, c: Colour.Cobalt, s: Shape.LongDrop),
            O("The picture house", "Silver in the blue sort. We need a night sky that doesn't flicker.", 4, c: Colour.Cobalt, n: Skin.Leaf),

            // ruby
            O("The postmistress", "Red, so people can find the office. Somebody has been posting letters in the well.", c: Colour.Ruby),
            O("Mrs. Tansley", "A red one for the back door, so they know which door not to use.", c: Colour.Ruby),
            O("Mr. Pell", "Red, this time. Don't read anything into it.", c: Colour.Ruby),
            O("Widow Hask", "Ruby, and as thin as you dare. I'm seventy-four. What would I be saving it for?", 4, c: Colour.Ruby, thin: true),
            O("The Colonel", "Burst a red one. I'd like to hear it from my garden.", 3.5, c: Colour.Ruby, burst: true),
            O("The cricket club", "Red, and properly round. The moon is on our other ball.", 4, c: Colour.Ruby, s: Shape.Block, even: true),
            O("Nan Gill", "A red one with silver on. It's for the goat. She won a thing.", 3.5, c: Colour.Ruby, n: Skin.Leaf),
            O("The jelly judge", "Red, with ribs. I need something to hold the others to.", 3.5, c: Colour.Ruby, s: Shape.Optic),
            O("The Colonel", "Regimental stripes, on red. Try to keep them in step.", 3.5, c: Colour.Ruby, n: Skin.Cane),

            // sea
            O("Old Tam, the ferry", "Green, and let it droop. I never saw a straight wave.", 3.5, c: Colour.Sea, slump: true),
            O("The swimming club", "Green, please. We miss the tide. It used to do half the work.", c: Colour.Sea),
            O("The harbour office", "Green, on a flat base. It has to keep still on a desk that doesn't.", 3.5, c: Colour.Sea, s: Shape.Paddle),
            O("Mr. Moyle, the lighthouse", "A long green one for the stairwell. It's a tall stairwell. I've had time to notice.", 3.5, c: Colour.Sea, s: Shape.LongDrop),
            O("The net menders", "Green with a thread wound round. We'll be able to tell if it's tied wrong.", 3.5, c: Colour.Sea, n: Skin.Thread),
            O("Miss Ferris, the school", "Sea green, and level. I'm using it to explain the horizon.", 3.5, c: Colour.Sea, even: true),
            O("Widow Hask", "A green bottle, like the ones I found behind the shed.", 3.5, c: Colour.Sea, s: Shape.Jacks),
            O("The fishmonger", "Green with silver flecks. A herring, but quieter.", 3.5, c: Colour.Sea, n: Skin.Leaf),
            O("The deckchair man", "Green stripes, to match the deckchairs. Trade is slow. The sea isn't doing anything.", 3.5, c: Colour.Sea, n: Skin.Cane),

            // vaseline
            O("The undertaker", "One that glows, but tactfully.", c: Colour.Vaseline),
            O("Edie, six", "The one that glows. It isn't for me. It's for under the bed.", c: Colour.Vaseline),
            O("Constable Bray", "One that glows by itself. My torch is evidence.", c: Colour.Vaseline),
            O("Dr. Lovage, the vet", "The glowing sort, for the lane. Nobody can see the hedgehogs, least of all the hedgehogs.", c: Colour.Vaseline),
            O("The beekeeper", "Glowing, with little flowers in. The bees do nights now.", 4, c: Colour.Vaseline, n: Skin.Murrine),
            O("Mr. Dunmore, the baker", "A glowing one that can stand up by itself. At four in the morning one of us should.", 3.5, c: Colour.Vaseline, s: Shape.Paddle),
            O("The electrician", "One that glows, with a coil round it. It looks more like electricity than ours does.", 4, c: Colour.Vaseline, n: Skin.Thread),
            O("The mushroom man", "Glowing, with ribs. I'm going to put it in with the others and see who notices.", 4, c: Colour.Vaseline, s: Shape.Optic),

            // moon
            O("Mrs. Tansley", "Moon glass, for the ceiling. No, no string. That's why I want it.", c: Colour.Moon),
            O("Miss Ferris, the school", "Moon glass. I told the class it falls up, and I'd like to still be right on Monday.", c: Colour.Moon),
            O("Widow Hask", "Moon glass, thin. Something that would leave if you opened a window.", 4, c: Colour.Moon, thin: true),
            O("Constable Bray", "Moon glass with a thread on. I've had to write \"last seen rising\" twice.", 4, c: Colour.Moon, n: Skin.Thread),
            O("Edie, six", "Moon glass with silver on. I'm going to tell my brother it's a bit of the real one.", 4, c: Colour.Moon, n: Skin.Leaf),
            O("The man from the council", "Something lighter than air, please, and a note saying whose air.", c: Colour.Moon),
            O("Mr. Pell", "Two joined together, in moon. It's for both of us, actually.", 4, c: Colour.Moon, s: Shape.Twin),

            // tall: needs the Long Drop, on any dial setting that is not another shape
            O("The undertaker", "Something tall. People look up at it and stop talking.", 3.5, tall: true),
            O("The sexton", "A tall one for the church step. People keep finding it with their shins.", 3.5, tall: true),

            // shapes
            O("The egg man", "Round, please. I've looked at eggs for thirty years and I'd like a change.", s: Shape.Block),
            O("The bowls club", "Round. Rounder than last time. Arthur measured last time.", 3.5, s: Shape.Block, even: true),
            O("Mrs. Tansley", "A round one, to stand in for the black. We've been playing with a plum.", s: Shape.Block),
            O("The postmistress", "A bottle with a good tight neck. There's an island I've never been able to deliver to.", s: Shape.Jacks),
            O("Nan Gill", "A bottle with a narrow neck. If it's wide the goat gets her head in.", s: Shape.Jacks),
            O("The model boat man", "A clear bottle. I've built the boat first, which I'm told is the wrong way round.", 3.5, c: Colour.Clear, s: Shape.Jacks),
            O("Mrs. Tansley", "A bowl with a flat bottom. The pub isn't level, and nor are they.", s: Shape.Paddle),
            O("Miss Ferris, the school", "A bowl for the goldfish. He's outgrown the jug.", s: Shape.Paddle),
            O("The allotment society", "Ribbed, like a prize pumpkin. We had one. It was very near the moon at the time.", s: Shape.Optic),
            O("The dressmaker", "Ribs, with a good twist in. I've a skirt that needs showing.", s: Shape.Optic),
            O("The accordion player", "Something with ribs. The real one got wet.", s: Shape.Optic),
            O("Nan Gill", "An icicle that doesn't drip on the goat.", s: Shape.LongDrop),
            O("Mr. Pell", "A long one, please, and tall. I've started standing up straight.", 3.5, s: Shape.LongDrop, tall: true),
            O("Widow Hask", "Long and thin, like the sermon.", 3.5, s: Shape.LongDrop, thin: true),
            O("Hal and Mal", "A double. Hal wants the big end. So does Mal.", s: Shape.Twin),
            O("Miss Ferris, the school", "Two bubbles, one on top of the other. There's been no snow and the children have noticed.", s: Shape.Twin),
            O("Dr. Lovage, the vet", "Two, joined in the middle, like an ant. I get asked about ants.", s: Shape.Twin),
            O("Mr. Dunmore, the baker", "An egg timer, more or less. I'll see to the sand.", s: Shape.Twin),
            O("The postmistress", "Two in one, in red. We'd rather not have a cake.", 4, c: Colour.Ruby, s: Shape.Twin),

            // skins
            O("The sweet shop", "Stripes, wound tight. I'll put it in the window and apologise to the children.", n: Skin.Cane),
            O("The barber", "Striped and tall, for outside. I can't afford the kind that turns.", 3.5, n: Skin.Cane, tall: true),
            O("Nan Gill", "Flowers in the glass. The goat has had all the other ones.", n: Skin.Murrine),
            O("Widow Hask", "Flowers that don't need me to remember them.", n: Skin.Murrine),
            O("The registrar", "Moon glass with flowers in, for a wedding. Mr. Pell has bought a hat.", 4, c: Colour.Moon, n: Skin.Murrine),
            O("The mayor", "Silver. A lot of it. Nobody looks at the chain any more.", n: Skin.Leaf),
            O("The watchmender", "Silver, and thin, so that it tears. I spend all day stopping things doing that.", 3.5, n: Skin.Leaf, thin: true),
            O("The knitting circle", "One with a thread wound round. We'd like to see it done hot.", n: Skin.Thread),
            O("The tailor", "A thread laid round it, nice and even. I shall count.", 3.5, n: Skin.Thread, even: true),
            O("The potter", "Crackled. When I do it they call it a mistake.", n: Skin.Crackle),
            O("The skating club", "Cracked all over, but holding. We're calling it practice.", n: Skin.Crackle),
            O("Mr. Moyle, the lighthouse", "The cracked sort, in clear. From a distance it's frost, and I'm always at a distance.", 3.5, c: Colour.Clear, n: Skin.Crackle),
            O("The dentist", "An amber one, cracked. I'd like to show it to people who don't brush.", 3.5, c: Colour.Amber, n: Skin.Crackle),

            // kinds, smallest first
            O("Sister Agnes", "A bead for my rosary. I've been one short since the bang and I think it shows.", k: Kind.Bead),
            O("Edie, six", "A bead with stripes. I'll swap you a tooth.", 3.5, k: Kind.Bead, n: Skin.Cane),
            O("Mrs. Tansley", "A bauble. The tree is up. The tree is always up.", k: Kind.Bauble),
            O("The knitting circle", "A bauble, already burst. The cat was going to do it anyway.", 3.5, k: Kind.Bauble, burst: true),
            O("Mrs. Tansley", "A bottle that leans. It's for a man who does.", 3.5, k: Kind.Bottle, slump: true),
            O("The choirmaster", "A green bottle. We have nine, and the song wants ten.", 3.5, c: Colour.Sea, s: Shape.Jacks),
            O("The midwife", "A lantern I can see from the far end of the lane. They never come in the afternoon.", k: Kind.Lantern),
            O("The postmistress", "An amber lantern for the night round. I've been doing it by smell.", 3.5, k: Kind.Lantern, c: Colour.Amber),
            O("Constable Bray", "A blue lantern. It's regulation. I looked it up by candle.", 3.5, k: Kind.Lantern, c: Colour.Cobalt),
            O("Nan Gill", "A bell for the goat. She should be easier to avoid.", k: Kind.Bell),
            O("The ironmonger", "A bell for the shop door. People keep just being there.", k: Kind.Bell),
            O("The bell ringers", "A thin one. The bronze bell only ever had the one thing to say.", 4, k: Kind.Bell, thin: true),
            O("The net menders", "Six floats. Start with one.", k: Kind.Float),
            O("The swimming club", "A float for the far end, so we know where to give up.", k: Kind.Float),
            O("The lobster man", "A red float, so I can find the pots. The lobsters would rather I didn't.", 3.5, k: Kind.Float, c: Colour.Ruby),
            O("Mr. Moyle, the lighthouse", "A lens, dead even. I've been out there with a torch, and it's my bad arm.", 3.5, k: Kind.Lens, even: true),
            O("The optician", "A clear lens. My last customer shook hands with the coat stand.", 3.5, k: Kind.Lens, c: Colour.Clear),
            O("Old Tam, the ferry", "An amber lens for the bow. In white light people can see the state of the ferry.", 3.5, k: Kind.Lens, c: Colour.Amber),
            O("The allotment society", "A cloche for the lettuces. They bolt if they're startled.", k: Kind.Cloche),
            O("Dr. Osei", "A tall cloche. The beans have plans.", 3.5, k: Kind.Cloche, tall: true),
            O("The beekeeper", "A cloche with a flat foot. The wind up there has had two.", 3.5, k: Kind.Cloche, s: Shape.Paddle),
            O("The astronomy club", "A dome, in clear. We've been meeting under a tarpaulin and calling it cloud.", 3.5, k: Kind.Dome, c: Colour.Clear),
            O("The roofer", "A dome, even all the way round. I'm only going up that ladder once.", 3.5, k: Kind.Dome, even: true),
            O("The Vicar", "A dome, in ruby. It isn't vanity if everyone can see it.", 4, k: Kind.Dome, c: Colour.Ruby),
            O("Miss Ferris, the school", "A small moon for the school. We'll keep it over the roof and take turns.", k: Kind.Moonlet),
            O("Old Tam, the ferry", "A little moon, if you can spare one. The tide only needs a hint.", k: Kind.Moonlet),
            O("The man from the council", "One moonlet. Please say where you intend to put it.", k: Kind.Moonlet),
            O("Edie, six", "A moonlet with stripes. Nobody else will think of that.", 3.5, k: Kind.Moonlet, n: Skin.Cane),

            // other villages: endless mode only
            O("Little Soke", "A moon in green, if it's no trouble. We've painted the benches to match.", 3.5, k: Kind.Moon, c: Colour.Sea),
            O("Great Soke", "A moon. Bigger than Little Soke's.", k: Kind.Moon),
            O("Cold Barrow", "An amber moon. It's been a blue sort of year.", 3.5, k: Kind.Moon, c: Colour.Amber),
            O("Marsh End", "One that glows without being asked. There's only the four of us.", 3.5, k: Kind.Moon, c: Colour.Vaseline),
            O("Upper Thring", "A moon with ribs. We want people to know it's ours.", 3.5, k: Kind.Moon, s: Shape.Optic),
            O("Nether Thring", "A double. We were sharing with Upper Thring and it isn't working out.", 3.5, k: Kind.Moon, s: Shape.Twin),
            O("Kingscombe", "A red moon. The last time we saw red up there it was the barn.", 3.5, k: Kind.Moon, c: Colour.Ruby),
            O("Long Dole", "A long one. We feel that's obvious.", 3.5, k: Kind.Moon, s: Shape.LongDrop)
        };

        /// <summary>Picks a written order that can be made now and returns a fresh copy (its Mult may be changed). Starts at entry n and walks on to the first
        /// that passes, so any random n gives a fair draw. Null when nothing passes. The caller's test should check kind, colour, shape, skin and recent texts.</summary>
        public static Order Ask(int n, System.Func<Order, bool> possible)
        {
            int c = Orders.Length; n = ((n % c) + c) % c;
            for (int i = 0; i < c; i++)
            {
                var o = Orders[(n + i * 37) % c]; if (possible != null && !possible(o)) continue;
                return new Order { Who = o.Who, Text = o.Text, Want = o.Want, Mult = o.Mult, Kind = o.Kind, Colour = o.Colour, Shape = o.Shape, Skin = o.Skin, Even = o.Even, Thin = o.Thin, Slumped = o.Slumped, Burst = o.Burst, Tall = o.Tall };
            }
            return null;
        }

        // ---------------------------------------------------------------- villagers and apprentices

        /// <summary>Said by somebody in the background when the light goes up. These suit any place.</summary>
        public static readonly string[] Barks =
        {
            "Evening. It is evening, isn't it?",
            "There's my other glove.",
            "I thought you were taller, Derek.",
            "I've been saying good morning to a post.",
            "Look, shadows. I'd missed mine.",
            "The moths are back.",
            "I could thread a needle out here.",
            "That's not my wheelbarrow.",
            "I'm going to read something. Anything.",
            "Don't look straight at it. Well, look a bit.",
            "She's smiling. She might have been smiling for weeks.",
            "We can stop holding hands now. We don't have to.",
            "So that's where I left the ladder.",
            "Nobody tell the council.",
            "Grandad's come out. In his slippers, but out.",
            "They're better than the old ones. Don't tell Juno.",
            "I was going to bed. I'll give it five minutes.",
            "Blue. I'd never have thought of blue.",
            "There's a queue. I don't know what for. I've joined it.",
            "That's the good one. That's the one I'd have.",
            "Is that rain? I'd only been hearing it.",
            "The dog's found himself in a puddle.",
            "It wasn't a ghost, then. It was a sheet.",
            "I can see my breath. I'd assumed it had stopped.",
            "Oh, you've grown a beard.",
            "I said it'd be fine. I said so in the dark, to nobody.",
            "Who's been wearing my hat?",
            "Pass the flask. I can see the flask.",
            "I had this coat down as brown.",
            "Somebody's crying. It's me. Carry on.",
            "I can see who I'm talking to. Sorry, Vicar.",
            "My eyes hurt. It's lovely.",
            "You go home. I'm stopping here.",
            "I've stepped in something. I can see what, now.",
            "Is it finished? Don't finish yet.",
            "Is that your face? I'd got used to the voice.",
            "It feels warmer. It isn't. I've brought a thermometer.",
            "I'd have combed my hair.",
            "Shall we have the sandwiches now or wait for the next one?",
            "I had something ready to say. It's gone."
        };
        /// <summary>Extra lines that only make sense in one place. [place][n].</summary>
        public static readonly string[][] PlaceBarks =
        {
            new[] { "Is it a shop? Are you open?", "I'm only looking. I haven't, for a while.", "Your window's steamed up. I'll wait.", "Orla never let us stand this close.", "That's a lot of glass for one stool.", "Can you see us? We can see you." },
            new[] { "Oh, so that's what colour the door is.", "We painted that fence twice. Two colours, it turns out.", "The clock's wrong. Nobody could tell.", "Hold the baby up. She's never seen the bakery.", "Three doors down, and I'd never met him.", "The gutter's come up lovely." },
            new[] { "That's not our boat. Ours is the one behind it.", "I can see the far side. There's a man. He's waving too.", "The fish have come up to look. So has Arthur.", "Your aunt was here an hour ago. She said \"Hm.\" It was a good one.", "I've walked this quay by counting. It's thirty-one.", "Tell Mr. Moyle he can come down now." },
            new[] { "That's my house. No, that's the shed. That's my house.", "Something's growing. Don't breathe on it.", "I can see the pub. I hope it can't see me.", "Put your hand on the glass. It's not even cold.", "A whole telescope, and we're all looking at the beans.", "You could hang washing up here." },
            new[] { "I thought it'd be rounder.", "I patted it. I don't know why.", "It's got a side we've never seen. It's the same.", "Six miles, uphill, with a chair.", "I wished on that, once. It was about a bicycle.", "Go on, then. We'll hold the lamps." }
        };

        /// <summary>Things the apprentices say while they work, in hiring order: Wick, Juno, the twins, the Vicar, Ines, Dr. Osei.</summary>
        public static readonly string[][] Idle =
        {
            new[] { "It's a candle that takes longer.", "I drew a face on a hot one. It's very long now.", "Is it still hot? Is it still hot now?", "I counted the bubbles. There's one. It's a good one.", "Mine leans. It's looking at yours.", "Nobody's sent me to bed. I think they've forgotten.", "When I'm ten I'm having a bigger pipe.", "Mum says wax is more forgiving. I said what did it do." },
            new[] { "I used to do forty-four of these a night. Lamps. It's fine.", "Lamp nineteen used to stick. I think about lamp nineteen.", "I still wake up at dusk. No reason.", "This was my lamp pole. It's good for all sorts now. Leaning, mostly.", "Yours don't need trimming, do they. No. Lovely.", "They gave me a clock when it ended. It's stopped.", "I don't mind. I've told several people I don't mind.", "One's gone crooked, by the door. I wasn't checking. I was walking past." },
            new[] { "Hal blows, Mal turns. Or we've swapped.", "That's a matching pair. They look nothing like each other.", "One wage, two lunches. We read it very carefully.", "If it's good, it was Mal. Mal told me to say that.", "We don't finish each other's sentences. We can't agree how they end.", "Our mum can tell us apart. She won't say how.", "That was me. That was him. That was the cat.", "We're not arguing. This is just both of us." },
            new[] { "This one isn't for me. It's for the east wall.", "I have measured the east wall. It could be a larger wall.", "I gave a sermon on patience. I cut it short.", "Nobody has ever slept through a window.", "I'm not admiring it. I'm checking it for faults. I'll need longer.", "More blue, I think. The disciples always look cold.", "Pride comes before a fall, so I've put down a mat.", "I did say a word when it burst. It was in Latin." },
            new[] { "High water was at six. Now it isn't at anything.", "Slack water. Slack since Tuesday.", "That one's on the ebb. Blow.", "I've logged it. Fair, with some wobble.", "Forty years of tide tables. They burn beautifully.", "You let go on the turn. That's when you let go.", "The boats all face the same way. I think they're embarrassed.", "Keep it moving. Standing water goes green." },
            new[] { "I don't miss it. I know exactly where it is.", "People ask me what happened. It fell.", "Strictly speaking, I'm on leave.", "I held a chair in lunar studies. They've asked for the chair back.", "Yours is rounder. I've measured, and I've told no one.", "It's a little like Saturn, if you're kind.", "I used to work with something much further away. This is hotter.", "I published a paper saying it wouldn't. It was well received." }
        };
        /// <summary>The same people once the new moon is up. [person][n]. Use these instead of Idle after the credits.</summary>
        public static readonly string[][] IdleAfter =
        {
            new[] { "I helped with that one. I did the first bit.", "It hasn't burned down at all. I keep checking.", "I'm nearly ten." },
            new[] { "I put the lamps out at ten now, so people can see it. Forty-four of them.", "Lamp nineteen still sticks. Good.", "I go out and look at it. Professionally." },
            new[] { "The left side's ours.", "Two wages now. We asked for one and a half.", "We both let go at the same time. First time ever." },
            new[] { "I've had the window put in. Nobody looks at me at all. It's wonderful.", "I've stopped preaching against vanity. I do a short one on gravity.", "It is very large, isn't it. I only ask." },
            new[] { "High water, 6.42. Then low. Then high. I could watch it all day, and that's the job.", "I had to write new tables. I burnt the old ones.", "The boats are facing every way there is." },
            new[] { "People ask me if it'll stay up. I've decided not to publish.", "They've given me the chair back. It's been re-covered.", "It's in slightly the wrong place. I'm going to leave it." }
        };

        // ---------------------------------------------------------------- tips, and coming back

        public static readonly string[] Tips =
        {
            "Turning back and forth works as well as turning round and round.",
            "A pop is still paid for, and some named styles can only be made by popping.",
            "Missing a Good Breath halves your chain. It never takes all of it.",
            "Skipping an order costs nothing. There's always somebody behind them.",
            "If two tools are rivals, you can swap them back whenever you like, for free.",
            "Stop turning for the last second and you get a droop. Several people collect those.",
            "The people who work here copy the piece you gave them. When you make a better one, give them that.",
            "Turning only matters while the glass is hot. Once the colour shows, rest your hand.",
            "Your people keep working for up to twelve hours after you close the game.",
            "Old places stay open. Go back and see what you hung there.",
            "Hold for as long as you like. It pops, you get paid, and the next gather starts by itself.",
            "If letting go is the hard part, there's a setting that does it for you. It costs nothing."
        };
        public static readonly string[] AwayLines =
        {
            "The fire stayed in. They took turns being proud of it.",
            "It rained. The roof held. The bucket helped.",
            "The cat was in. The cat is still in.",
            "Somebody left a pie on the step. It's half a pie now.",
            "The shelf is fuller than you left it. Some of it leans.",
            "Nobody sat in your chair. It's still warm, but nobody sat in it.",
            "They put the best ones at the front.",
            "Mrs. Tansley brought the ladder back. It wasn't ours.",
            "Two people came to look and stayed for the washing up.",
            "It was Thursday again. No sign of her."
        };
        /// <summary>The last away line is about Orla being missing, so it is left out once she's home.</summary>
        public static string AwayLine(int n, bool orlaHome) { int c = AwayLines.Length - (orlaHome ? 1 : 0); return AwayLines[((n % c) + c) % c]; }

        // ---------------------------------------------------------------- the Graphics lab

        public static readonly string[] TechNames =
        {
            "Procedural noise", "Normal mapping", "Roughness", "Ambient occlusion", "Soft shadows", "Light through things",
            "Mirror floor", "Caustics", "Rim light", "Volumetric fog", "Bloom", "ACES tone mapping"
        };
        /// <summary>One line per technique, 01 to 12.</summary>
        public static readonly string[] TechLines =
        {
            "Soot, grain, stains and the tiny seeds in the glass. All of it is worked out, none of it is a photograph.",
            "Chips and mortar lines that catch the light. The wall is flat. Turn this off and see.",
            "Wet stone shines and dry stone doesn't, often an inch apart.",
            "The dark in the corners. Some is baked into the models, and the rest is added as you look.",
            "One cold light from the hill. Its shadows have soft edges, like real ones.",
            "Light goes into wax, skin, leaves and thick glass, and comes out warmer.",
            "The wet floor draws the whole room a second time, upside down.",
            "The bright net your glass throws on the stone. It moves when you turn the pipe.",
            "A thin bright edge on glass and people, so nobody gets lost in the dark.",
            "Furnace haze, sea fog and moon dust, thick enough to hold a beam of light.",
            "Hot glass, coals, lamps and windows glow. Nothing else is allowed to.",
            "Contrast the way film does it. White heat keeps its colour, and black stays black."
        };

        // ---------------------------------------------------------------- settings and small print

        /// <summary>Label by key. SettingLines has the smaller text under it.</summary>
        public static readonly Dictionary<string, string> SettingNames = new()
        {
            ["master"] = "Volume", ["music"] = "Music", ["sfx"] = "Sounds", ["quality"] = "Picture quality", ["text"] = "Text size",
            ["motion"] = "Less movement", ["shake"] = "Shake", ["flash"] = "Flashes", ["cues"] = "Shapes as well as colours",
            ["assist"] = "Let go for me", ["autoturn"] = "Turn for me", ["toggle"] = "Press once to blow, again to let go",
            ["fullscreen"] = "Full screen", ["lab"] = "Graphics lab", ["controls"] = "Controls", ["export"] = "Copy my save", ["import"] = "Paste a save", ["reset"] = "Start again from nothing"
        };
        public static readonly Dictionary<string, string> SettingLines = new()
        {
            ["quality"] = "Chosen for this machine. Change it if you know better.",
            ["motion"] = "Keeps the camera still and the sparks few.",
            ["shake"] = "How much the room minds when something pops.",
            ["flash"] = "Turn this down if bright pops bother you.",
            ["cues"] = "Adds a mark for each colour and for the moment to let go.",
            ["assist"] = "Lets go at a safe moment. Everything can still be finished this way.",
            ["autoturn"] = "The pipe turns by itself, slowly.",
            ["toggle"] = "For hands that would rather not hold.",
            ["lab"] = "Twelve ways this picture is made. Switch each one off and see what goes.",
            ["export"] = "Your whole village as a long line of text. Keep it somewhere.",
            ["import"] = "Replaces the village you have now.",
            ["reset"] = "Everything goes, including the first marble. This can't be undone."
        };
        /// <summary>Small interface lines by key. T(key) returns the key itself if a line is missing, so gaps show up.</summary>
        public static readonly Dictionary<string, string> Ui = new()
        {
            ["hold"] = "Hold to blow", ["turn"] = "Move sideways to turn", ["letgo"] = "Let go when it sings",
            ["continue"] = "Carry on", ["settings"] = "Settings", ["close"] = "Close", ["back"] = "Back", ["yes"] = "Yes", ["no"] = "No", ["skip"] = "Skip", ["keep"] = "Keep this one",
            ["wall"] = "Tools", ["shelf"] = "Colours", ["door"] = "The door", ["window"] = "The window", ["pot"] = "The pot", ["work"] = "The glass", ["book"] = "Style Book",
            ["perfect"] = "Good breath", ["burst"] = "Gold fluff", ["newstyle"] = "New in the book", ["order"] = "Delivered",
            ["owned"] = "Yours", ["maxed"] = "As good as it gets", ["needs"] = "Needs {0}", ["rival"] = "Swaps with {0}, free", ["poor"] = "Not yet", ["refund"] = "Put it back",
            ["open"] = "Move the bench to {0}",
            ["remelt"] = "Re-melt", ["remelt.ask"] = "Choose up to three pieces for the pot. Their colours stay in your glass for good.",
            ["remelt.lose"] = "Your glints go, and most of the wall. The tools come back at a tenth of the price.",
            ["remelt.keep"] = "You keep the places, the people, the book, the colours and the hearts.",
            ["remelt.go"] = "Put them in", ["remelt.not"] = "Not today",
            ["trip"] = "Send the cart", ["trip.out"] = "Back in {0}", ["trip.pick"] = "Pick one. The other goes in the shed.",
            ["orders.none"] = "Nobody at the door. They'll be along.", ["orders.skip"] = "Not this one",
            ["record"] = "Copy this one", ["recorded"] = "{0} is having a go.", ["hire"] = "Take on",
            ["away.title"] = "While you were out", ["away.pick"] = "Pick one to keep.", ["away.cap"] = "They stop after twelve hours and go home.",
            ["style.unknown"] = "Not made yet", ["style.secret"] = "Orla has left this page folded over.",
            ["reset.ask"] = "Start again from nothing? Everything goes, including the first marble.", ["reset.yes"] = "Yes, all of it", ["reset.no"] = "No, leave it",
            ["save.copied"] = "Copied. Paste it somewhere safe.", ["save.pasted"] = "That worked. Welcome back.", ["save.bad"] = "That doesn't look like a save. Nothing has changed.",
            ["save.repaired"] = "Your save was damaged, so this is the one from just before.", ["save.full"] = "This browser won't let the game save. Copy your save by hand before you go.",
            ["rotate"] = "This is wider than it is tall. Turn your phone round.", ["paused"] = "Paused. The glass will wait.", ["sound"] = "Tap for sound", ["loading"] = "Lighting the furnace",
            ["quit"] = "Bank the fire and leave", ["finale"] = "Begin", ["endless"] = "Keep the furnace lit", ["credits"] = "Credits"
        };
        public static string T(string key) => key != null && Ui.TryGetValue(key, out var s) ? s : key ?? "";
        public static string T(string key, string arg) => T(key).Replace("{0}", arg);
        /// <summary>The controls list: what it does, mouse, keyboard, gamepad, touch.</summary>
        public static readonly string[][] Controls =
        {
            new[] { "Blow", "Hold the button", "Hold Space", "Hold A or right trigger", "Hold a finger down" },
            new[] { "Turn", "Move sideways", "A and D, or arrows", "Left stick", "Slide the finger" },
            new[] { "Let go", "Let go", "Let go", "Let go", "Lift off" }
        };
    }
}
