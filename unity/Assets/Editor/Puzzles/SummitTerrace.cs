// The summit's restaurants: which of them stand there, and each one's lot.
//
// THE BUILD FLAG (the user, 2026-12-18: "For public release, change the restaurant at the summit to La Carreta ... Make it
// a build flag whether to have Cast Iron Pizza or La Carreta shown"; and later that day: "Add a third option that allows for
// both restaurants to exist on the summit, being the version that ships by default on GitHub. We'll make a separate GitHub
// repository for the version I plan to share with a wider audience"). The environment variable BWM_RESTAURANT says which:
//   Both           (the default: what this repository's releases ship) Cast Iron Pizza on its terrace to the south-west,
//                  La Carreta on a terrace of its own to the east, beside the gondola's top station;
//   LaCarreta      La Carreta alone, on the south-west terrace (for the wider audience's repository);
//   CastIronPizza  the user's own pizzeria alone, as it was.
// bwm.ps1 sets it from its -Restaurant argument or from bwm.local.ps1, and tools\pipeline.py reads the same variable. What
// follows it:
//  - which restaurant packs are built at all (PuzzleDef.InBuild: one that is not in the build is no puzzle of it, and
//    bwm.ps1 takes its pack out of the profile);
//  - where La Carreta stands (LotOf), and so its terrace's length, its raised deck and its own pad back to the plaza;
//  - the painted name on the teleporter booths at the landing and the plaza (Island Gear: BoothSign);
//  - which packs a players' zip holds, and its version's ending (tools\pipeline.py, tools\install\Package.ps1).
// The island's own pack is the same for all three: it lowers its ground under the south-west terrace only (which always
// stands), and bakes neither restaurant's light strings (they hang over the terraces' own decks, not the island's ground).
using UnityEngine;

public static class SummitTerrace
{
    // A terrace's frame: u out from the summit along Bearing, v across (positive to the right looking out). The shop's
    // front is ShopFront out, whichever lot: a terrace that starts further out only has a shorter forecourt.
    public readonly struct Lot
    {
        public readonly float Bearing, From, To, Half;
        public Lot(float bearing, float from, float to, float half) { Bearing = bearing; From = from; To = to; Half = half; }
        public Vector2 Out => new Vector2(Mathf.Sin(Bearing * Mathf.Deg2Rad), Mathf.Cos(Bearing * Mathf.Deg2Rad));
        public Vector2 Side => new Vector2(Out.y, -Out.x);
        public Vector2 At(float u, float v) => WinterIslePuzzle.Summit + Out * u + Side * v;
    }
    // ---- the south-west terrace (the island and the disc golf go by it) ----
    public const float Bearing = 235f;
    public const float TerraceFrom = 10.5f, TerraceTo = 44f, TerraceHalf = 13f;
    public const float ShopFront = 28f, ShopDepth = 14f, ShopHalf = 4.5f;
    public static readonly Lot Main = new Lot(Bearing, TerraceFrom, TerraceTo, TerraceHalf);
    public static Vector2 Out => Main.Out;
    public static Vector2 Side => Main.Side;
    public static Vector2 At(float u, float v) => Main.At(u, v);
    // ---- the east terrace, La Carreta's when both stand: between the gondola's top station (12 m out at bearing 58, its
    // ski table 22 m out at 64) and the Prop Hunt warehouse (its nearest corner 56 m out at bearing 123), starting 24.5 m
    // out: beyond the ring of lights round the pavilion, the firework post 14 m out at bearing 123, and the gondola's
    // trail map, a board 3 m wide 22.8 m out at bearing 100 (at 22 m the terrace's head railing ran through it) ----
    public static readonly Lot East = new Lot(106f, 24.5f, 44f, 13f);

    // ---- which restaurants ----
    public const string Carreta = "LaCarreta", Pizzeria = "CastIronPizza", Both = "Both";
    public static string Restaurant
    {
        get
        {
            string s = System.Environment.GetEnvironmentVariable("BWM_RESTAURANT");
            if (string.IsNullOrWhiteSpace(s)) return Both;
            s = s.Trim();
            foreach (string name in new[] { Both, Carreta, Pizzeria })
                if (string.Equals(s, name, System.StringComparison.OrdinalIgnoreCase)) return name;
            throw new System.Exception("BWM_RESTAURANT is '" + s + "': it must be " + Both + ", " + Carreta + " or " + Pizzeria);
        }
    }
    public static bool IsBoth => Restaurant == Both;
    public static bool IsCarreta => Restaurant == Carreta;
    public static bool Has(string restaurant) => IsBoth || Restaurant == restaurant;
    public static Lot LotOf(string restaurant) => IsBoth && restaurant == Carreta ? East : Main;
    // the painted board on the teleporter booths at the landing and the plaza (tools\sign_art.py): the restaurant's name,
    // or THE SUMMIT when there are two (the pads arrive on the south-west terrace either way)
    public static string BoothSign => IsBoth ? "ToSummit" : IsCarreta ? "ToCarreta" : "ToPizzeria";
}
