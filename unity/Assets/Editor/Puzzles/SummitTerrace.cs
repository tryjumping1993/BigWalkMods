// The summit's restaurant terrace: its frame, shared by whichever restaurant stands on it, and which restaurant that is.
//
// THE BUILD FLAG (the user, 2026-12-18: "For public release, change the restaurant at the summit to La Carreta ... Make it
// a build flag whether to have Cast Iron Pizza or La Carreta shown. The Cast Iron Pizza version will be for me and my
// friends only"). The environment variable BWM_RESTAURANT names the restaurant: "LaCarreta" (the default: what a public
// release ships) or "CastIronPizza" (the user's own pizzeria, for them and their friends). bwm.ps1 sets it from its
// -Restaurant argument or from bwm.local.ps1, and tools\pipeline.py reads the same variable. What follows it:
//  - which of the two restaurant packs is built at all (PuzzleDef.InBuild: the other is not a puzzle of this build, and
//    bwm.ps1 takes its pack out of the profile, or both would stand in the same place);
//  - the painted name on the teleporter booths at the landing and the plaza (Island Gear: BoothSign);
//  - which pack a players' zip holds, and its version's ending (tools\pipeline.py, tools\install\Package.ps1).
// Both restaurants stand on the same terrace, on the same lot (9 x 14 m, the door at the same place), so the terrace's
// furniture, the disc golf and the teleporters' ends are the same for both.
using UnityEngine;

public static class SummitTerrace
{
    // ---- the terrace's frame: u out from the summit along Bearing, v across (positive to the right looking out) ----
    public const float Bearing = 235f;
    public const float TerraceFrom = 10.5f, TerraceTo = 44f, TerraceHalf = 13f;
    public const float ShopFront = 28f, ShopDepth = 14f, ShopHalf = 4.5f;
    public static Vector2 Out => new Vector2(Mathf.Sin(Bearing * Mathf.Deg2Rad), Mathf.Cos(Bearing * Mathf.Deg2Rad));
    public static Vector2 Side => new Vector2(Out.y, -Out.x);
    public static Vector2 At(float u, float v) => WinterIslePuzzle.Summit + Out * u + Side * v;

    // ---- which restaurant ----
    public const string Carreta = "LaCarreta", Pizzeria = "CastIronPizza";
    public static string Restaurant
    {
        get
        {
            string s = System.Environment.GetEnvironmentVariable("BWM_RESTAURANT");
            if (string.IsNullOrWhiteSpace(s)) return Carreta;
            s = s.Trim();
            if (string.Equals(s, Carreta, System.StringComparison.OrdinalIgnoreCase)) return Carreta;
            if (string.Equals(s, Pizzeria, System.StringComparison.OrdinalIgnoreCase)) return Pizzeria;
            throw new System.Exception("BWM_RESTAURANT is '" + s + "': it must be " + Carreta + " or " + Pizzeria);
        }
    }
    public static bool IsCarreta => Restaurant == Carreta;
    // the painted board on the teleporter booths that go there (tools\sign_art.py)
    public static string BoothSign => IsCarreta ? "ToCarreta" : "ToPizzeria";
}
