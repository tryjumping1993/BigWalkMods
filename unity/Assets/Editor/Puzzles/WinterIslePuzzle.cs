// Winter Isle: the land the winter edition is built on. Not a puzzle (type None).
//
// A snow island in the open sea south-west of the opening area, generated to fill the water between the
// mainland shore and well past the south-west corner of the game's terrain square, with a causeway to the
// shore. The coastline comes from the sea itself (it keeps a channel's width from the mainland) and wanders in
// coves and headlands.
//
// The land:
//   - a mountain range in the west, crested with crags and cut by cliff bands, with a spur running north-east
//     towards the plaza and two lower headlands in the south
//   - rolling lowland in the east and middle, scattered with rounded granite knolls, where most puzzles go
//   - a gorge winding down to the north shore, too deep to climb and too wide to jump
//   - a creek running from the high valley to a frozen lake and on to a beach on the south shore, iced over
//   - sandy coves between rocky stretches of coast
// The plaza and every puzzle site are levelled, whatever the land round them does. Paths are routed from the
// plaza to the landing and to every puzzle by the easiest gradient, so they wind round the steep ground.
//
// The set dressing (the game's own granite, trees, shrubs and logs, with snow) is placed by WinterIsleDressing
// and made in the game by the Winter Walk plugin. The build also registers the island's heights as land (so
// other puzzles can be sited on it) and marks the ground no puzzle may take: paths, the plaza, the lake, rocks.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class WinterIslePuzzle : PuzzleDef
{
    public override string Name => "WinterIsle";
    public override int PuzzleType => 2;

    // The box of sea the island may fill (world metres). It runs past the terrain square's edge at -1024, which
    // the game allows: land there holds players like any other.
    // (The box, the ovals and the mountain's place, height and radii are the island's knobs (release S, 2026-11-29: the
    // user wants half the area). They hold the island as it stood; a trial build reads others from the file named by the
    // environment variable BWM_ISLE_KNOBS, see Knobs below.)
    // (Release S, 2026-11-29, the user: "reduce the island's XY footprint by 50%": the box was -3120..-360 x -2700..-501,
    // the island 3.535 km2; now 1.80 km2, the layout "halfR4" the user approved, tools/sites/shrinkplan.py)
    static float X0 = -2250f, X1 = -360f, Z0 = -2052f, Z1 = -501f;      // (a whole number of cells from the old corner)
    const float Cell = 3f;
    // where the box cuts the land, the coast stands RimInset inside it, wavering by RimWobble at RimFreq (a box cutting
    // the mountain's foot left long straight coasts at 45 +- 15 m: a smaller island wants a deeper, broader wobble;
    // until release S 45, 30, 0.013)
    static float RimInset = 70f, RimWobble = 90f, RimFreq = 0.007f;
    // the box as it was until release S: the random knolls, coves and islets are drawn over it
    const float OldX0 = -3120f, OldX1 = -360f, OldZ0 = -2700f, OldZ1 = -501f;
    static int OldRow => Mathf.RoundToInt((OldX1 - OldX0) / Cell) + 1;
    static int OldCount => OldRow * (Mathf.RoundToInt((OldZ1 - OldZ0) / Cell) + 1);
    static Vector2 OldAt(int k) => new Vector2(OldX0 + (k % OldRow) * Cell, OldZ0 + (k / OldRow) * Cell);
    // The island's outline: two overlapping ovals (west and east), roughened by coves; the east one reaches the
    // causeway and is cut back where it would come within a channel's width of the mainland
    static (Vector2 centre, Vector2 radius)[] Ovals = { (new Vector2(-1230f, -1060f), new Vector2(570f, 400f)), (new Vector2(-740f, -870f), new Vector2(295f, 320f)) };      // (the west one was 620 x 420)
    const float Channel = 50f;          // open water kept between the island and the mainland
    const float Skirt = 24f;            // how far the submerged rim runs out from the coast
    static readonly Vector2 ShorePoint = new Vector2(-468f, -700f);     // where the causeway meets the mainland

    // The island's lamps: every lantern, porch lamp and station lamp that throws light at night (2026-11-24: with the
    // night as dark as the game's, they are what lights the island after dark). The build gathers them here (the mine,
    // the railway and the airport add theirs), and Garlands gives each a warm point in the tiny lights' mesh so it shows
    // from far off, bakes its pool of light into the ground's glow map, and writes them all beside the Winter Walk
    // plugin as WinterIsle.lamps, where IsleLamps.cs sets real lights on the few nearest the camera. 'seen' false is a
    // lamp under a roof with no point and no pool of its own (the covered bridge's inside).
    public static readonly List<(Vector3 at, float power, bool seen)> Lamps = new List<(Vector3, float, bool)>();
    public static void Lamp(Vector3 world, float power = 1f, bool seen = true) => Lamps.Add((world, power, seen));

    public static readonly Vector2 Plaza = new Vector2(-705f, -795f);   // the open middle, where The Tree stands
    public const float PlazaRadius = 24f;

    // The summit: a level sanctuary ringed by crags, with no trail; the gondola is the only way up. The Tree's
    // twenty summit plinths stand on it (TheTreePuzzle).
    public static Vector2 Summit => Peak;      // the great mountain's top (see Peak below)
    // the summit's levelled flat (21 m until 2026-11-29: then a plateau, the user's choice, so Summit Shot fits on top
    // beside the pavilion, the pizzeria, the gondola's top and the Lookouts' post: see Summit Shot's site)
    public const float SummitRadius = 40f;
    // Summit Shot's place on the plateau, 40 m north of the summit's middle (SummitShotPuzzle.FixedSite), and how far its
    // level ground reaches round it (its pad is 37 x 32 m)
    public static Vector2 SummitShotSpot => Summit + new Vector2(Mathf.Cos(85f * Mathf.Deg2Rad), Mathf.Sin(85f * Mathf.Deg2Rad)) * 40f;
    public const float SummitShotReach = 26f;
    // The prop hunt warehouse's place (PropHuntPuzzle; the user, 2026-12-09: "expand the top of the mountain" for "a large
    // warehouse at the summit"): a third lobe of the summit's plateau, 72 m out at 300 degrees (south-south-east of the
    // summit, clear of the ski face, the gondola's top, Summit Shot, the airstrip's deck and the pizzeria's terrace), at the
    // summit's level, reaching 30 m round its middle (the warehouse is 44 x 30 m)
    public static Vector2 PropHuntSpot => Summit + new Vector2(Mathf.Cos(300f * Mathf.Deg2Rad), Mathf.Sin(300f * Mathf.Deg2Rad)) * 72f;
    public const float PropHuntReach = 30f;
    public const float SummitLiftReach = 27f;      // the summit lift's top station, from the summit
    // The gondola: from a station just west of the plaza straight up to the summit's eastern edge
    static Vector2 GondolaDir => (Summit - Plaza).normalized;
    public static Vector2 GondolaBottom => Plaza + GondolaDir * 55f;
    public static Vector2 GondolaTop => Summit - GondolaDir * 12f;
    // The ski lift: a chairlift from beside the lodge at the pistes' foot up to the bench at the tree line, between the
    // middle and right-hand runs, so a skier rides back up instead of walking to the plaza. Winter Walk runs it
    // (GondolaDriver.ConfigureLift) and opens it with the gondola.
    public const int SkiLiftChairs = 26;
    public const float SkiLiftSide = 1.6f;
    public static Vector2 SkiLiftBottom
    {
        get
        {
            Vector2 finish = PisteFinish(out Vector2 down, out float half);
            return finish + new Vector2(down.y, -down.x) * (Mathf.Min(half, 24f) + 44f) - down * 30f;
        }
    }
    public static Vector2 SkiLiftTop
    {
        get
        {
            float along = 478f * SkiK;
            float angle = SkiBearing - (RunOffset(1, along) + RunOffset(2, along)) * 0.5f;
            return Peak + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * along;
        }
    }
    public const float GondolaSide = 2f;          // each line runs this far either side of the centre
    public const int GondolaCabins = 16;

    // Ridges: lines of (x, crest height, z), and how far their slopes reach
    static readonly (Vector3[] line, float width)[] Ridges =
    {
        (new[] { new Vector3(-1230f, 38f, -700f), new Vector3(-1120f, 80f, -760f), new Vector3(-1020f, 92f, -820f), new Vector3(-945f, 64f, -880f), new Vector3(-905f, 34f, -955f) }, 115f),
        (new[] { new Vector3(-1020f, 70f, -820f), new Vector3(-905f, 58f, -765f), new Vector3(-830f, 30f, -690f) }, 85f),
        (new[] { new Vector3(-1215f, 20f, -1150f), new Vector3(-1160f, 42f, -1110f), new Vector3(-1090f, 30f, -1080f) }, 80f),
        (new[] { new Vector3(-700f, 14f, -990f), new Vector3(-640f, 28f, -965f), new Vector3(-585f, 18f, -985f) }, 70f),
        (new[] { new Vector3(-1760f, 26f, -950f), new Vector3(-1630f, 66f, -1005f), new Vector3(-1510f, 84f, -1075f), new Vector3(-1400f, 52f, -1150f) }, 120f),
        (new[] { new Vector3(-1460f, 22f, -1330f), new Vector3(-1310f, 44f, -1380f), new Vector3(-1160f, 30f, -1350f) }, 90f),
    };
    public static readonly Vector2 Lake = new Vector2(-822f, -1012f);
    public const float LakeRadius = 32f, LakeLevel = 1f, LakeShore = 1.75f;
    static readonly Vector2[] Gorge = { new Vector2(-868f, -712f), new Vector2(-815f, -668f), new Vector2(-760f, -660f), new Vector2(-718f, -632f), new Vector2(-690f, -596f) };
    const float GorgeDepth = 9f;
    // The creek's bed: (x, floor height, z), falling all the way from the high valley to the sea
    static readonly Vector3[] Creek =
    {
        new Vector3(-1010f, 30f, -905f), new Vector3(-962f, 20f, -938f), new Vector3(-915f, 10f, -972f), new Vector3(-868f, 3f, -998f),
        new Vector3(-822f, 0.75f, -1012f), new Vector3(-790f, 0.6f, -1052f), new Vector3(-772f, 0.3f, -1100f), new Vector3(-765f, -1.5f, -1160f),
    };

    // The great mountain, south-west of the old island: three times the height of the base game's highest point
    // (about 185 m). Three sides are steep and craggy. The fourth, facing east-north-east towards the old island,
    // is the ski face: a broad, even apron falling about 21 degrees for a kilometre and a half to the shore
    // below the lake, kept clear of rocks and trees. The top is a small level summit.
    // (was -2250, -1900 until release S, and -1800, -1580 in it: 90 m north since 2026-11-29, the user: "It's fine to move
    // the peak inland". There the coast's falloff had lowered the summit to 431 m with the ski face's crest 90 m above it
    // beside it; here, with FalloffCap and the summit's flat kept after the no-walls sweeps (3b2), the summit's flat is the
    // mountain's top at about 600 m. 90 m keeps the ground at the Crystal Cavern's mouth where it was, to a metre)
    public static Vector2 Peak = new Vector2(-1800f, -1490f);
    public static float PeakHeight = 580f;
    public const float SummitFlat = 26f;
    // The mountain sinks into the sea over a width that grows with its height (RawHeight), at most this wide
    static float FalloffCap = 300f;      // (none until 2026-11-29)
    static float SteepRadius = 460f, SkiRadius = 975.4f;      // (were 650 and 1450: a smaller island, its mountain moved in and still walkable)
    static float SkiBearing = 0.2323f, SkiHalfWidth = 0.95f;      // radians: the bearing from the peak, and the face's half-width
    // (the face was 1000 m at 0.32 from -1800, -1580 in release S; with the peak moved it is turned and shortened so its foot,
    // and the Downhill finish, the lift's foot and the lodge by it, stay where they were)
    // Distances along the ski face are written for a face 1450 m long, and on the steep sides for a radius of 650 m:
    // these scale them to the knobs (1 for the island as it stood). The face's top 150 m (the band under the summit and
    // the headwall, with the middle run's ramp through them) keep their size: compressed with the rest, the ramp became
    // an 11 m cliff and the summit could not be walked to (a trial of 2026-11-29)
    public static float SkiK => SkiRadius / 1450f;
    public static float SteepK => SteepRadius / 650f;
    static float HalfK => SkiHalfWidth / 0.95f;
    static float FaceAt(float metres) => metres <= 150f ? metres : 150f + (metres - 150f) * ((SkiRadius - 150f) / 1300f);
    // 1 on the middle of the ski face, 0 off it
    public static float SkiFace(Vector2 p)
    {
        Vector2 d = p - Peak;
        float off = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, SkiBearing * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
        off += (Mathf.PerlinNoise(d.magnitude * 0.0065f, 1.3f + (d.x * d.y > 0f ? 0f : 5f)) - 0.5f) * 0.24f * HalfK;      // the face's sides are buttresses and bays, not one straight wall
        return 1f - Smooth((off - SkiHalfWidth * 0.5f) / (SkiHalfWidth * 0.5f));
    }
    // Cirques on the steep sides: (bearing from the peak in radians, distance to the bowl's middle, radius, floor height)
    static readonly (float bearing, float distance, float radius, float floor)[] Cirques =
    {
        (1.75f, 300f, 210f, 195f),      // north, between the ski face and the northern ridge
        (3.1f, 285f, 190f, 220f),       // west, under the long ridge
        (4.3f, 280f, 180f, 200f),       // south-west, between the knob and the southern spur
    };
    // Three lesser peaks on the steep sides, joined to the main one by saddles: (offset from the peak, height, radius).
    // Well below the summit (a fifth to three fifths lower), so the main peak stands alone above them
    static readonly (Vector2 off, float height, float radius)[] LesserPeaks =
    {
        (new Vector2(-330f, 215f), 360f, 400f),      // a long shoulder lying across the north-west
        (new Vector2(95f, -430f), 470f, 350f),       // the second summit, four fifths of the main one, across a deep col to the south
        (new Vector2(-470f, -250f), 220f, 300f),     // a low knob to the south-west
    };
    // how far below the lesser top the saddle between it and the main summit lies (a share of the lesser top's height)
    static readonly float[] SaddleDrop = { 0.2f, 0.3f, 0.2f };
    // Couloirs down the steep sides: (bearing from the peak in radians, where it ends, how deep it is cut). They wander
    // a little and each ends in a fan of snow and fallen rock at its foot; between them the sides stand as buttresses.
    // Spaced unevenly, so no two faces alike
    static readonly (float bearing, float end, float depth)[] Couloirs =
    {
        (1.42f, 560f, 40f), (1.86f, 470f, 30f), (2.62f, 600f, 46f), (2.98f, 430f, 26f), (3.55f, 540f, 38f),
        (4.12f, 500f, 34f), (4.62f, 420f, 28f), (5.08f, 610f, 44f), (5.52f, 470f, 30f),
    };
    // The ski face is not one plane: two rocky ribs run down it from under the summit, wandering, and split it into
    // three runs. 1 on a rib, 0 on open piste (and off the ski face).
    public static float Rib(Vector2 p)
    {
        Vector2 d = p - Peak;
        float along = d.magnitude;
        if (along < 540f * SkiK || along > SkiRadius - 120f) return 0f;      // none in the open bowl: rock there stood as a wall across its lip
        float off = Mathf.DeltaAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, SkiBearing * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        off += (Mathf.PerlinNoise(along * 0.004f + 7.1f, 3.3f) - 0.5f) * 0.3f;      // the ribs wander as they descend
        float rib = Mathf.Max(1f - Smooth(Mathf.Abs(off - 0.27f) / 0.075f), 1f - Smooth(Mathf.Abs(off + 0.25f) / 0.065f));
        // broken into lengths, with gaps where one run crosses to the next
        return rib * Smooth((Mathf.PerlinNoise(along * 0.006f + 1.7f, off > 0f ? 9.9f : 4.4f) - 0.38f) / 0.12f) * Smooth((along - 540f * SkiK) / 80f);
    }
    // The pistes: above the tree line the whole upper face is open snow; below it three runs wind down through
    // the forest, each a cleared ribbon 50 to 70 m wide, swinging from side to side and meeting at the bottom.
    // 1 on a piste, 0 off it.
    public const float TreeLine = 330f;      // metres above the sea, on average
    // ...and here: the line rises and falls by up to 75 m across the mountain, so the forest does not stop at one height
    public static float TreeLineAt(Vector2 p) => TreeLine + 75f * (Mathf.PerlinNoise(p.x * 0.0045f + 21.7f, p.y * 0.0045f + 3.3f) - 0.5f) * 2f;
    public static float Piste(Vector2 p) => Piste(p, true);
    // ...only the runs themselves, where the snow is groomed (the open bowl round them is not)
    public static float Groomed(Vector2 p) => Piste(p, false);
    static float Piste(Vector2 p, bool withBowl)
    {
        float ski = SkiFace(p);
        if (ski <= 0f) return 0f;
        Vector2 d = p - Peak;
        float along = d.magnitude;
        float off = Mathf.DeltaAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, SkiBearing * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        float open = withBowl ? 1f - Smooth((along - 380f * SkiK) / (140f * SkiK)) : 0f;      // the bowl under the summit, all open
        float best = 0f;
        for (int run = 0; run < 3; run++)
        {
            float centre = RunOffset(run, along);
            float across = Mathf.Abs(off - centre) * along;      // metres from the run's middle
            float half = RunHalf(run, along);
            best = Mathf.Max(best, 1f - Smooth((across - half) / 6f));
        }
        best = Mathf.Max(best, CatTrack(along, off));
        return ski * Mathf.Max(open * (1f - Rib(p)), best);
    }
    // A cat track: a narrow groomed lane cut level across the forest from the left run to the right one, where the
    // middle pitch eases into the lower one (1 on it). It runs along a contour, so it is level, and cuts through the
    // spurs between the runs in a notch.
    public static float CatTrackAlong => 925f * SkiK;
    // The runs' grooming (step 3b3): no rise and no pitch over GroomPitch degrees along a run from GroomFrom metres from
    // the peak (where the forest runs leave the bowl) down to above the finish, fading in and out over GroomFade metres
    // and out to GroomEdge metres beyond a run's edge
    static float GroomPitch = 38f, GroomPitchAfter = 45f, GroomFrom = 330f, GroomFade = 25f, GroomEdge = 12f;
    // ...and across a run, edge to edge, the ground slopes at most this much (2026-12-17: see GroomRuns)
    static float GroomCross = 10f, GroomCrossHalf = 14f, GroomCrossEase = 12f;
    // (the right-hand run's top, down to about 470 m from the peak, crosses a 58 degree face, its ground falling 55 to 59
    // degrees across it: a level bench there would be a cut and a fill of 24 m each, so it is left as it lies)
    static float GroomCrossFrom(int run) => run == 2 ? 480f : GroomFrom;
    // (and the left-hand run only down to where it runs into the middle one, whose ground it is from there: each held
    // to its own level across, the two left rises of over a metre along their seam)
    static float GroomCrossTo(int run) => 1e9f;
    static float CatTrack(float along, float off)
    {
        float lane = 1f - Smooth((Mathf.Abs(along - CatTrackAlong) - 3.5f) / 2.5f);
        if (lane <= 0f) return 0f;
        float left = RunOffset(0, along), right = RunOffset(2, along);
        return lane * Smooth((off - left) / 0.02f) * Smooth((right - off) / 0.02f);
    }
    // The middle of run 0, 1 or 2 at a distance from the peak, and its half-width there (the same sums as Piste)
    // The finish arch at the foot of the middle run: its middle, the way the run goes there, and the run's half-width
    public static Vector2 PisteFinish(out Vector2 direction, out float half)
    {
        Vector2 mid = RunCentre(1, SkiRadius - 110f, out half);
        direction = (RunCentre(1, SkiRadius - 104f, out _) - mid).normalized;
        return mid;
    }
    // A run's line across the face (radians off the face's bearing) and its half-width, at a distance from the peak:
    // two to four real bends of 15 to 30 degrees on the way down, the side runs drawing in over the last 600 m and
    // joining the middle one's line, which straightens for the run-out; wide on open pitches and narrow in places,
    // by a factor of two or three (the mountain-shots.sh camera follows run 1: keep its swing() in step)
    static float RunSwing(int run, float along) => 0.05f * Mathf.Sin(along / ((run == 1 ? 115f : 100f + run * 12f) * SkiK) + run * 2.1f) * Smooth((along - 300f * SkiK) / (200f * SkiK));
    // (the two side runs join it at different places: the left one half-way down, the right one near the foot; joined
    // at the same place they drew a heart round the forest between)
    static float RunOffset(int run, float along)
    {
        float main = RunSwing(1, along) * (1f - Smooth((along - (SkiRadius - 230f * SkiK)) / (130f * SkiK)));
        if (run == 1) return main;
        float join = run == 0 ? Smooth((1010f * SkiK - along) / (380f * SkiK)) : Smooth((SkiRadius - 110f - along) / (420f * SkiK));
        return (run == 0 ? -0.3f : 0.36f) * join + Mathf.Lerp(main, RunSwing(run, along), join);
    }
    // narrow throats and wide pitches: from a third to one and a half times the run's usual width
    static float RunHalf(int run, float along) => (run == 1 ? 20f : 14f) * (0.35f + 1.2f * Mathf.PerlinNoise(along * 0.0065f + run * 3.1f, 0.5f))
        + 8f * Smooth((along - (SkiRadius - 330f * SkiK)) / (170f * SkiK));
    // Where the ski lodge and its hut stand, beside run 1's foot (section 12 builds them there). The hut's place is
    // found by the island's build (HutAt, from step 6a): until 2026-12-11 it stood 16 m down the run, 9.5 m lower, and
    // the island levels each house's ground to its lowest point with a bank round it, so the hut's levelling (after the
    // lodge's) cut away half the lodge's ground, and the shelf left standing came up through the lodge's floor as a
    // slanted bank of snow in its back room. Up the run it stood in Stocking Sort's site.
    // Every puzzle stands at the height its own build found the island's ground at its middle (its site.json's y), and
    // the island levels each site to the ground's height there at the time of its build, rounded to half a metre. When
    // the island's shape changes that height changes, and a puzzle not built again stands in the air or under the snow:
    // from the build of 2026-12-09 (the summit's third lobe) until 2026-12-11 Big Air stood 7 m under the snow, Stocking
    // Sort 4.5 m, Downhill and Light the Tree 3 m and Santa's List 1.5 m, in every release. So the island's build reads
    // the height grid it has just written and names every puzzle that must be built again.
    static void CheckSiteHeights()
    {
        string landFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Land", "WinterIsle.land"));
        if (!System.IO.File.Exists(landFile)) return;
        byte[] d = System.IO.File.ReadAllBytes(landFile);
        float x0 = System.BitConverter.ToSingle(d, 0), z0 = System.BitConverter.ToSingle(d, 4), cell = System.BitConverter.ToSingle(d, 8);
        int nx = System.BitConverter.ToInt32(d, 12), nz = System.BitConverter.ToInt32(d, 16);
        var stale = new List<string>();
        int looked = 0;
        foreach (string dir in System.IO.Directory.GetDirectories(System.IO.Path.Combine(Application.dataPath, "Puzzles")))
        {
            string file = System.IO.Path.Combine(dir, "site.json");
            if (!System.IO.File.Exists(file)) continue;
            string text = System.IO.File.ReadAllText(file);
            float Field(string key)
            {
                var m = System.Text.RegularExpressions.Regex.Match(text, "\"" + key + "\"" + @"\s*:\s*([-0-9.eE]+)");
                return m.Success ? float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : float.NaN;
            }
            float x = Field("x"), z = Field("z"), y = Field("y");
            string name = System.IO.Path.GetFileName(dir);
            if (name == "WinterIsle" || System.Text.RegularExpressions.Regex.IsMatch(text, @"""fixedHeight""\s*:\s*true")) continue;      // (the island itself; a cavern)
            float fx = (x - x0) / cell, fz = (z - z0) / cell;      // (between the grid's points as the puzzles' builds read it: World.Ground.At)
            if (float.IsNaN(x) || fx < 0f || fz < 0f || fx >= nx || fz >= nz) continue;      // (not on the island)
            int i = (int)fx, j = (int)fz;
            float H(int ii, int jj) => System.BitConverter.ToSingle(d, 20 + 4 * (jj * (nx + 1) + ii));
            float ground = Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), fx - i), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), fx - i), fz - j);
            if (float.IsNaN(ground)) continue;
            looked++;
            if (float.IsNaN(y)) { stale.Add(name + " (no height recorded: built before 2026-12-11)"); continue; }
            if (Mathf.Abs(ground - y) > 0.05f) stale.Add(name + " (built at " + Sdk.F(y) + " m, its ground is now " + Sdk.F(ground) + " m)");
        }
        if (stale.Count == 0) Debug.Log("[BWM] Winter Isle: every puzzle's site (" + looked + ") is at the height its puzzle was built at");
        else Debug.LogWarning("[BWM] Winter Isle: build these again, their ground has moved: " + string.Join("; ", stale));
    }

    // The tops of the sheds, platforms, hoods and ice as the last build found them (WinterIsleSeams writes
    // Land/WinterIsle.tops): a drawn vertex within 1.5 m of a top cell keeps out of the band where the ground and the top
    // would cut through each other, over it by 0.32 m where the ground lies mostly over that top, under it by 0.12 m
    // where it lies mostly under (WinterIsleSeams L2: 68 such cells on 2026-12-11, the ground coming up through sheds'
    // roofs and lying flush with platforms)
    static Dictionary<long, (float top, bool over)> prevTops;
    static List<float[]> prevOpenings;
    // a cell of the ground over a shed's bore, left out (WinterIsleMine.InShedCut), that is drawn again as a lid (below): not
    // within 2.2 m behind a mine mouth's wall, which the wall's cap covers
    static bool ShedLid(Vector2 cellMid)
    {
        if (!WinterIsleMine.InShedCut(cellMid)) return false;
        KeepOffTops(cellMid, 0f);      // (loads the openings)
        foreach (float[] o in prevOpenings)
        {
            if (o[5] >= 2f) continue;      // (the railway's)
            float dx = cellMid.x - o[0], dz = cellMid.y - o[2];
            float al = dx * o[3] + dz * o[4], ac = Mathf.Abs(dx * o[4] - dz * o[3]);
            if (al > -o[8] && al < 2.2f && ac < o[5] + 3f) return false;
        }
        return true;
    }

    static float KeepOffTops(Vector2 p, float y)
    {
        if (prevTops == null)
        {
            prevTops = new Dictionary<long, (float, bool)>();
            string file = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Land", "WinterIsle.tops"));
            if (System.IO.File.Exists(file))
                foreach (string line in System.IO.File.ReadAllLines(file))
                {
                    string[] w = line.Split(' ');
                    if (w.Length < 4) continue;
                    long key = ((long)int.Parse(w[0]) << 32) ^ (uint)int.Parse(w[1]);
                    prevTops[key] = (float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture), w[3] == "over");
                }
            Debug.Log("[BWM] Winter Isle: " + prevTops.Count + " top cells from the last build to keep the ground off");
        }
        // in a mouth's opening (and 1.5 m round it), under its floor
        if (prevOpenings == null)
        {
            prevOpenings = new List<float[]>();
            string of = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Land", "WinterIsle.openings"));
            if (System.IO.File.Exists(of))
                foreach (string line in System.IO.File.ReadAllLines(of))
                {
                    string[] w = line.Split(' ');
                    if (w.Length < 10) continue;
                    var v = new float[10];
                    for (int k = 0; k < 10; k++) v[k] = float.Parse(w[k], System.Globalization.CultureInfo.InvariantCulture);
                    prevOpenings.Add(v);
                }
        }
        foreach (float[] o in prevOpenings)
        {
            float dx = p.x - o[0], dz = p.y - o[2];
            float al = dx * o[3] + dz * o[4], ac = Mathf.Abs(dx * o[4] - dz * o[3]);
            if (al < -o[8] - 0.4f || al > o[9] + 0.75f || ac > o[5] + 0.75f) continue;
            // (behind the wall's face, inside the tube, under its floor: the band starts 0.3 m over the floor, and ground let
            // down only to the band's foot lay as a snow slab across the rails inside a station mouth, -1455, -841; in
            // front, the station's flat at the floor is left as it is)
            float floorY = o[6] - 0.3f;
            if (al >= 0f && o[5] < 2f) { if (y < o[7]) y = Mathf.Min(y, floorY - 0.15f); }      // (a mine mouth, whose tube has a floor; only ground in the bore's height: the hill over the tube stays)
            else if (y > o[6] - 0.08f && y < o[7]) y = o[6] - 0.08f;
        }
        if (prevTops.Count == 0) return y;
        float raise = float.MinValue, lower = float.MaxValue;
        for (float dx = -1.5f; dx <= 1.51f; dx += 0.5f)
            for (float dz = -1.5f; dz <= 1.51f; dz += 0.5f)
            {
                long key = ((long)Mathf.FloorToInt((p.x + dx) / 0.5f) << 32) ^ (uint)Mathf.FloorToInt((p.y + dz) / 0.5f);
                if (!prevTops.TryGetValue(key, out var t)) continue;
                if (t.over) raise = Mathf.Max(raise, t.top + 0.32f); else lower = Mathf.Min(lower, t.top - 0.12f);
            }
        if (raise == float.MinValue && lower == float.MaxValue) return y;
        // never by a cut (a tunnel's or a shed's mouth, a portal): moved there the ground stood in the openings and
        // spiked at their edges (the first try: openings with ground in them 1 to 5, spikes 33 to 55)
        for (float dx = -3f; dx <= 3.01f; dx += 1.5f)
            for (float dz = -3f; dz <= 3.01f; dz += 1.5f)
            {
                var q = new Vector2(p.x + dx, p.y + dz);
                if (WinterIsleMine.InCut(q) || WinterIsleRail.InCut(q)) return y;
            }
        if (raise > float.MinValue) return Mathf.Max(y, raise);
        return Mathf.Min(y, lower);
    }

    public static Vector2 HutAt, LodgeAt;
    public static float LodgeYaw = float.NaN, HutYaw = float.NaN;
    static string LodgeFile => System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Land", "WinterIsle.lodge"));
    static void ReadLodge()
    {
        if (LodgeAt != Vector2.zero || !System.IO.File.Exists(LodgeFile)) return;
        foreach (string line in System.IO.File.ReadAllLines(LodgeFile))
        {
            string[] w = line.Split(' ');
            if (w.Length < 4) continue;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            Vector2 at = new Vector2(float.Parse(w[1], ci), float.Parse(w[2], ci));
            float yaw = float.Parse(w[3], ci);
            if (w[0] == "lodge") { LodgeAt = at; LodgeYaw = yaw; } else if (w[0] == "hut") { HutAt = at; HutYaw = yaw; }
        }
    }
    static float ToSegmentStatic(Vector2 q, Vector2 a, Vector2 e) { float t = Mathf.Clamp01(Vector2.Dot(q - a, e - a) / (e - a).sqrMagnitude); return (q - Vector2.Lerp(a, e, t)).magnitude; }
    public static (Vector2 lodge, Vector2 hut) LodgeSpots()
    {
        Vector2 runMid = RunCentre(1, SkiRadius - 110f, out float runHalf), runNext = RunCentre(1, SkiRadius - 104f, out _);
        Vector2 runDir = (runNext - runMid).normalized, runSide = new Vector2(runDir.y, -runDir.x);
        ReadLodge();
        if (LodgeAt != Vector2.zero) return (LodgeAt, HutAt != Vector2.zero ? HutAt : LodgeAt);
        Vector2 lodge = runMid + runSide * (Mathf.Min(runHalf, 24f) + 17f) + runDir * 14f;      // (before 2026-12-11: in Stocking Sort's site)
        return (lodge, lodge + runDir * 16f + runSide * 4f);
    }
    public static Vector2 RunCentre(int run, float along, out float half)
    {
        float centre = RunOffset(run, along);
        half = RunHalf(run, along);
        float angle = SkiBearing - centre;      // Piste measures 'off' as bearing minus angle
        return Peak + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * along;
    }
    // 1 where the ski face is forest: below the tree line, off the pistes
    public static float SkiForest(Vector2 p, float height)
    {
        // the forest reaches higher on the spurs between the runs (tongues up the ridges) than beside them
        float along = (p - Peak).magnitude, clear = float.MaxValue;
        for (int run = 0; run < 3; run++) { Vector2 c = RunCentre(run, along, out float half); clear = Mathf.Min(clear, (p - c).magnitude - half); }
        float line = TreeLineAt(p) + 60f * Smooth((clear - 25f) / 45f) - 30f;
        float stand = 1f - Smooth((height - line + 120f) / 120f);
        float stragglers = 0.14f * (1f - Smooth((height - line - 10f) / 100f)) * Smooth((height - line + 40f) / 40f);      // a few stunted trees well above the edge
        return SkiFace(p) * (1f - Smooth((Piste(p) - 0.1f) / 0.3f)) * Mathf.Max(stand, stragglers) * Smooth((height - 6f) / 10f);
    }      // a hard edge at a piste, thinning out over the last 150 m below the tree line, and stragglers above it
    // The ski face's height, as a share of the peak's, at u from the summit (0) to the foot (1). Stepped, as a real
    // ski mountain is: under the summit a short slope and a band of rock, a headwall, a broad bowl, a bench at the
    // trees, a pitch through them, a long easier pitch and a flat run-out. Concave as a whole (each pitch gentler than
    // the one above it, the bench aside), so from the top the runs are seen dropping away to the foot. Each step is (metres out from the
    // summit's edge, slope in degrees, metres over which the slope changes to it); the drops are summed in a table
    // and scaled to the peak's height. 'gap' is the line the middle run takes through the band: there the band and the
    // headwall are one steep ramp, so a skier can get down from the top
    static readonly (float at, float degrees, float ramp)[] SkiSteps =
    {
        (0f, 28f, 0f), (35f, 50f, 6f), (60f, 36f, 6f), (150f, 27f, 14f), (420f, 13f, 14f), (470f, 24f, 14f), (900f, 15f, 20f), (1320f, 6f, 20f),
    };
    const float BandTop = 35f, BandFoot = 150f;      // where the gap's ramp begins and ends
    static float[] skiTable;
    static float SkiTable(float metres)
    {
        if (skiTable == null)
        {
            int n = Mathf.CeilToInt(SkiRadius) + 2;
            var drop = new float[n];
            float total = 0f;
            for (int m = 0; m < n - 1; m++)
            {
                float at = m + 0.5f, degrees = SkiSteps[0].degrees;
                for (int g = 1; g < SkiSteps.Length; g++)
                    degrees += (SkiSteps[g].degrees - SkiSteps[g - 1].degrees) * Smooth((at - FaceAt(SkiSteps[g].at) + SkiSteps[g].ramp * 0.5f) / SkiSteps[g].ramp);
                if (m < SkiRadius) total += Mathf.Tan(degrees * Mathf.Deg2Rad);
                drop[m + 1] = total;
            }
            skiTable = new float[n];
            for (int m = 0; m < n; m++) skiTable[m] = Mathf.Max(0f, 1f - drop[m] / total);
        }
        float f = Mathf.Clamp(metres, 0f, skiTable.Length - 1.001f);
        int i = (int)f;
        return Mathf.Lerp(skiTable[i], skiTable[i + 1], f - i);
    }
    static float SkiProfile(float u, float gap = 0f)
    {
        float metres = Mathf.Clamp01(u) * SkiRadius;
        float share = SkiTable(metres);
        float top = BandTop, foot = BandFoot;      // (the face's top keeps its size: see FaceAt)
        if (gap > 0f && metres > top && metres < foot)
            share = Mathf.Lerp(share, Mathf.Lerp(SkiTable(top), SkiTable(foot), (metres - top) / (foot - top)), gap);
        return share;
    }
    static float MountainRadius(Vector2 p) => Mathf.Lerp(SteepRadius, SkiRadius, SkiFace(p));
    // how far the mountain's ground reaches at p (for the island's outline): the main cone or any lesser peak
    static float MountainReach(Vector2 p)
    {
        float reach = MountainRadius(p) - (p - Peak).magnitude;
        foreach (var lesser in LesserPeaks) reach = Mathf.Max(reach, lesser.radius * SteepK - (p - Peak - lesser.off * SteepK).magnitude);
        return reach;
    }
    static float SoftMax(float a, float b, float k) { float h = Mathf.Clamp01(0.5f + 0.5f * (a - b) / k); return Mathf.Lerp(b, a, h) + k * h * (1f - h); }
    static float MountainHeight(Vector2 p)
    {
        float ski = SkiFace(p);
        // off the ski face the whole mass is pushed about by a slow noise, so no contour is a circle
        Vector2 q = p + new Vector2(Mathf.PerlinNoise(p.x * 0.0021f + 5.5f, p.y * 0.0021f + 1.1f) - 0.5f, Mathf.PerlinNoise(p.x * 0.0021f + 9.2f, p.y * 0.0021f + 6.6f) - 0.5f) * (230f * SteepK * (1f - ski) * Smooth((p - Peak).magnitude / (260f * SteepK)));      // and not at the top, so the summit stays where Peak says
        Vector2 dq = q - Peak;
        // the top is a short crest across the head of the ski face, not a point: its middle is the summit, its ends
        // a little lower, with a notch or two
        var crestDir = new Vector2(-Mathf.Sin(SkiBearing), Mathf.Cos(SkiBearing));
        float alongCrest = Mathf.Clamp(Vector2.Dot(dq, crestDir), -95f, 85f);
        Vector2 dqc = dq - crestDir * alongCrest;
        float crestDrop = 26f * (alongCrest / 90f) * (alongCrest / 90f) + 9f * Mathf.Abs(Mathf.Sin(alongCrest * 0.07f + 1.1f)) * Smooth(Mathf.Abs(alongCrest) / 30f);
        // (the top is also the summit's plateau: its disc and Summit Shot's lobe, so the plateau is the mountain's own top and
        // not ground raised onto a cone: 2026-11-29)
        float dTop = Mathf.Min(dqc.magnitude - SummitFlat, Mathf.Min((q - Peak).magnitude - SummitRadius, Mathf.Min((q - SummitShotSpot).magnitude - SummitShotReach, (q - PropHuntSpot).magnitude - PropHuntReach)));
        float d = Mathf.Max(0f, dTop), radius = MountainRadius(p);
        float t = Mathf.Clamp01(1f - d / radius);
        float h = (PeakHeight - crestDrop) * Mathf.Pow(t, 1.45f);
        // ...and its steep sides no steeper than about 56 degrees anywhere: the profile is steepest at the top, 61 degrees on
        // the half-size mountain, and the no-walls sweeps (step 3b, 58 degrees) cut the summit back to fit, 30 m across its flat
        // (2026-11-29). The upper flanks are a little fuller instead (up to some 40 m, none beyond about 360 m out)
        h = Mathf.Max(h, (PeakHeight - crestDrop) - 1.48f * d);
        float skiOff = Mathf.DeltaAngle(Mathf.Atan2(p.y - Peak.y, p.x - Peak.x) * Mathf.Rad2Deg, SkiBearing * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        if (ski > 0f)
        {
            // the ski face is not one plane: a headwall under the summit, an upper pitch, a bench, the long middle
            // pitch and a gentle run-out (SkiProfile), the steps a little higher or lower across the face
            // (the steps a little higher or lower across the face, so no step is a straight line)
            float u = Mathf.Clamp01(d / SkiRadius + 0.02f * Mathf.Sin(skiOff * 5f + 1f) * Mathf.Sin(Mathf.Clamp01(d / SkiRadius) * Mathf.PI));
            float alongFace = dq.magnitude;
            float gap = 1f - Smooth((Mathf.Abs(skiOff * alongFace) - 16f) / 12f);      // the middle run's way through the rock band
            float skiH = PeakHeight * SkiProfile(u, gap);
            // rollers: low swells across the fall line every 70 to 100 m, a metre or two high, on the bowl and the
            // pitches (not on the bench or the run-out, which stay gentle)
            float benchHere = Smooth((alongFace - 440f * SkiK) / 20f) * (1f - Smooth((alongFace - 500f * SkiK) / 20f));
            skiH += 1.0f * Mathf.Sin(alongFace * (6.2831853f / 85f) + (Mathf.PerlinNoise(alongFace * 0.004f, skiOff * 2f + 3f) - 0.5f) * 4f)
                * Smooth((alongFace - 160f * SkiK) / 60f) * (1f - Smooth((alongFace - 1290f * SkiK) / 60f)) * (1f - 0.85f * benchHere)
                * (0.6f + 0.8f * Mathf.PerlinNoise(skiOff * 4f + 1.7f, alongFace * 0.003f));
            // the bowl's arms: a rocky ridge on each side, running out from under the summit and dying away into the
            // forest's spurs, so the bowl is a basin held between walls (the northern arm the higher, 110 m over the
            // bowl's floor at its highest, the southern 80), with notches along their crests
            // (they run on down beside the outer runs as forested ridges, lower as they go, so from the runs there is
            // always a ridge standing over the trees on either side)
            float armRise = Smooth((alongFace - 50f * SkiK) / (110f * SkiK)) * (1f - Smooth((alongFace - 950f * SkiK) / (320f * SkiK))) * (1f - 0.55f * Smooth((alongFace - 450f * SkiK) / (450f * SkiK)));
            skiH += 110f * Mathf.Exp(-Mathf.Pow((skiOff + 0.55f * HalfK) / (0.11f * HalfK), 2f)) * armRise * (0.72f + 0.5f * Mathf.PerlinNoise(alongFace * 0.011f, 4.2f));
            skiH += 80f * Mathf.Exp(-Mathf.Pow((skiOff - 0.57f * HalfK) / (0.1f * HalfK), 2f)) * armRise * (0.72f + 0.5f * Mathf.PerlinNoise(alongFace * 0.011f, 9.6f));
            h = Mathf.Lerp(h, skiH, ski);
        }
        // aretes and cirques: five spurs run out from the summit with bowls hollowed between them (steep sides only)
        float angle = Mathf.Atan2(dq.y, dq.x);
        float spur = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(angle * 5f + 1.3f + (Mathf.PerlinNoise(q.x * 0.003f, q.y * 0.003f) - 0.5f) * 3f), 2.2f);
        float carve = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);      // most half-way down, none at the top or the foot
        h *= 1f - (1f - spur) * 0.16f * carve * (1f - ski);      // (gentle: five even aretes read as a pattern)
        // couloirs and buttresses: a few deep gullies cut down each steep side, converging on the summit, each ending in
        // a fan of snow and fallen rock where it meets the gentler ground
        if (ski < 1f && h > 40f)
        {
            float r = dq.magnitude;
            foreach (var couloir in Couloirs)
            {
                float wander = couloir.bearing + 0.07f * Mathf.Sin(r / 95f + couloir.bearing * 3f);
                float lateral = Mathf.DeltaAngle(angle * Mathf.Rad2Deg, wander * Mathf.Rad2Deg) * Mathf.Deg2Rad * r;
                float width = 8f + r * 0.045f;
                if (Mathf.Abs(lateral) > width * 4f) continue;
                float end = couloir.end * SteepK;
                float cut = couloir.depth * Smooth((r - 70f) / 150f) * (1f - Smooth((r - end) / 80f));
                h -= cut * Mathf.Exp(-Mathf.Pow(lateral / width, 2f)) * (1f - ski);
                float fan = 20f * Mathf.Exp(-Mathf.Pow(lateral / (width * 2.6f), 2f)) * Mathf.Exp(-Mathf.Pow((r - end - 60f) / 75f, 2f));
                h += fan * (1f - ski) * Smooth(h / 60f);
            }
        }
        // cirques: three great bowls bitten out of the steep sides between the lesser peaks, each with a level floor
        // and walls rising steeply to the ridges round it, so the ridges between are aretes
        foreach (var cirque in Cirques)
        {
            Vector2 at = Peak + new Vector2(Mathf.Cos(cirque.bearing), Mathf.Sin(cirque.bearing)) * (cirque.distance * SteepK);
            float cd = (q - at).magnitude, cr = cirque.radius * SteepK;
            if (cd < cr * 1.4f)
            {
                float bowl = cirque.floor + Mathf.Pow(cd / cr, 2.4f) * 420f + (Mathf.PerlinNoise(q.x * 0.02f, q.y * 0.02f) - 0.5f) * 18f;
                h = Mathf.Lerp(h, Mathf.Min(h, bowl), 1f - ski);
            }
        }
        // the lesser peaks, melted into the main one, each its own shape: a level ridge, a rounded dome, a blunt knob
        // with one steep face (three alike read as three cones)
        for (int lp = 0; lp < LesserPeaks.Length; lp++)
        {
            var lesser = LesserPeaks[lp];
            lesser.off *= SteepK; lesser.radius *= SteepK;      // (a copy: the table keeps the 650 m mountain's)
            Vector2 lrel = q - Peak - lesser.off;
            Vector2 outward = lesser.off.normalized, across = new Vector2(-outward.y, outward.x);
            float ld;
            if (lp == 0) ld = new Vector2(Vector2.Dot(lrel, outward), Vector2.Dot(lrel, across) / 2.3f).magnitude;      // a ridge lying across
            else if (lp == 2) ld = new Vector2(Vector2.Dot(lrel, outward) * (Vector2.Dot(lrel, outward) > 0f ? 1.8f : 0.85f), Vector2.Dot(lrel, across)).magnitude;      // steep on its outer side
            else ld = lrel.magnitude;
            float x = Mathf.Clamp01(ld / lesser.radius);
            float shape = lp == 1 ? Mathf.Pow(1f - x, 1.3f) * (1f - 0.06f * Mathf.Exp(-x * 14f))      // a peak with a small rocky top
                : lp == 0 ? 1f - Mathf.Pow(x, 0.85f) * (0.75f + 0.25f * x)        // a ridge with a broad top
                : Mathf.Pow(1f - x, 1.1f) * (1f - 0.12f * Mathf.Exp(-x * 9f));     // a knob, its top blunted
            float lesserH = lesser.height * shape * (1f - ski), lesserSoft = 45f * Smooth(lesserH / 60f);
            if (x < 1f) h = lesserSoft > 0.01f ? SoftMax(h, lesserH, lesserSoft) : Mathf.Max(h, lesserH);
            // ...and a ridge from the main summit out to it, its saddle a fifth lower than the lesser top, so the
            // three are one massif and not three cones
            Vector2 rel = q - Peak;
            float f = Mathf.Clamp01(Vector2.Dot(rel, lesser.off) / lesser.off.sqrMagnitude);
            float beside = (rel - lesser.off * f).magnitude;
            float crest = lesser.height * (1f - SaddleDrop[lp] * Mathf.Sin(f * Mathf.PI)) + (PeakHeight - lesser.height) * (1f - f) * (1f - f);
            crest += (Mathf.PerlinNoise(f * 7f + lesser.height, 3.7f) - 0.5f) * 56f * Mathf.Sin(f * Mathf.PI);      // a broken crest: notches and knobs
            // (a soft maximum adds a quarter of its width where the two are equal, so its width shrinks to nothing as
            // the ridge's height goes to nothing: otherwise it lifted all the low ground round it by several metres)
            float ridgeH = (crest - beside * 1.15f) * (1f - ski);
            float ridgeSoft = 30f * Smooth(ridgeH / 40f);
            h = ridgeSoft > 0.01f ? SoftMax(h, ridgeH, ridgeSoft) : Mathf.Max(h, ridgeH);
        }
        if (h <= 0.5f) return Mathf.Max(0f, h);
        // crags and spurs on the steep sides; the ski face only rolls a little
        // (big buttresses and couloirs; little of the finer ridged noise, which on a steep face ran down it in flutes)
        // (less of it than before: the couloirs carry the structure now, and finer ridged noise ran down the sides in
        // evenly spaced stripes)
        float rough = (Ridged(p.x * 0.006f + 11.3f, p.y * 0.006f + 4.9f) - 0.4f) * 42f + (Ridged(p.x * 0.017f + 2.1f, p.y * 0.017f + 7.7f) - 0.45f) * 4f + (Ridged(p.x * 0.05f + 6.3f, p.y * 0.05f + 1.2f) - 0.5f) * 1.5f;
        float roll = (Mathf.PerlinNoise(p.x * 0.004f + 3.3f, p.y * 0.004f + 8.8f) - 0.5f) * 6f;      // long rolls only (some cross-slope)
        float body = Smooth(h / 60f) * Smooth((p - Peak).magnitude / 150f);      // none at the foot or on the summit
        float rib = Rib(p) * Smooth((h - TreeLine + 40f) / 60f);      // rock ribs only above the trees; below, the face is even ground under forest
        // below the bowl each run lies in its own shallow valley: the forest between stands on spurs some metres higher
        if (ski > 0f)
        {
            float alongSpur = (p - Peak).magnitude;
            // (from the distance to the nearest run's middle, so the spur's sides are long gentle slopes under trees,
            // never a step at a piste's edge)
            float clearOfRuns = float.MaxValue;
            for (int run = 0; run < 3; run++)
            {
                Vector2 c = RunCentre(run, alongSpur, out float half);
                clearOfRuns = Mathf.Min(clearOfRuns, (p - c).magnitude - half);
            }
            float spurH = 18f * Smooth((clearOfRuns - 8f) / 55f) * (0.6f + 0.8f * Mathf.PerlinNoise(p.x * 0.006f + 3.1f, p.y * 0.006f + 7.9f));
            spurH *= 1f - (1f - Smooth((Mathf.Abs(alongSpur - CatTrackAlong) - 6f) / 14f));      // the cat track cuts through in a notch
            h += ski * spurH * Smooth((alongSpur - 480f * SkiK) / (160f * SkiK)) * (1f - Smooth((alongSpur - 1250f * SkiK) / (120f * SkiK)));
        }
        float berm = 0f;      // (a bank along each piste's edge showed bare and drew a brown outline round every run)      // a low bank along each piste's edge
        return Mathf.Max(0f, h + Mathf.Lerp(rough, roll, ski * (1f - rib)) * body + rib * ski * 16f * body + berm);
    }

    static readonly List<(Vector2 at, float radius, float height)> knolls = new List<(Vector2, float, float)>();

    public override Vector2 Footprint => new Vector2(X1 - X0, Z1 - Z0);
    // The pack's root stays where it was first placed (it must be over the game's terrain square, which the island
    // now runs well past); everything is built relative to it
    public override Vector2? FixedSite => new Vector2(-869f, -909.5f);
    // Where puzzles stood before they were spread out (x, z, radius): kept as coast guards only, so the coast that grew
    // round them stays as it is (without them a new inlet would reach the railway near -828, -1502)
    static readonly Vector3[] FormerSites =
    {
        new Vector3(-890f, -650f, 14.87f), new Vector3(-890f, -1520f, 18.38f), new Vector3(-1070f, -2030f, 19.85f), new Vector3(-920f, -1220f, 16.97f),
        new Vector3(-500f, -860f, 17.69f), new Vector3(-605f, -816f, 16.28f), new Vector3(-761f, -890f, 21.21f), new Vector3(-520f, -960f, 21.21f),
        new Vector3(-583f, -756f, 13.89f), new Vector3(-640f, -770f, 11.40f), new Vector3(-520f, -790f, 14.87f), new Vector3(-780f, -800f, 19.80f),
        new Vector3(-710f, -1250f, 21.93f), new Vector3(-1777.426f, -1573.016f, 7.07f),
        // ...and where they stood from 2026-11-21 until the final layout (2026-11-22: puzzle-specs\layout-final.json), each
        // old site (radius from its old footprint) that the new sites do not cover, plus Lookouts' removed Far West beacon
        new Vector3(-690f, -720f, 10.63f), new Vector3(-876f, -2172f, 21.21f), new Vector3(-1014f, -2130f, 21.21f), new Vector3(-1129.486f, -1783.964f, 7.07f),
        new Vector3(-1460f, -650f, 21.40f), new Vector3(-2976f, -2268f, 13.89f), new Vector3(-2975f, -1565f, 25.46f), new Vector3(-1008f, -1632f, 16.28f),
        new Vector3(-1010f, -1280f, 17.03f), new Vector3(-612f, -846f, 19.80f), new Vector3(-760f, -730f, 14.21f), new Vector3(-1809.807f, -1493.246f, 7.07f),
        new Vector3(-1152f, -1434f, 16.97f), new Vector3(-2420f, -1610f, 22.20f), new Vector3(-750f, -1030f, 16.28f), new Vector3(-1272f, -1260f, 19.85f),
        new Vector3(-1428f, -774f, 14.87f), new Vector3(-714f, -1246f, 21.93f), new Vector3(-2750f, -2120f, 7f),
    };

    static readonly Color PackedSnow = new Color(0.8f, 0.85f, 0.93f);

    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    // Level steps with a riser between: 'riser' is the share of each step that is slope (0.3 = cliff bands)
    static float Terrace(float raw, float step, float riser)
    {
        float t = raw / step, f = Mathf.Floor(t);
        return (f + Smooth((t - f - (1f - riser)) / riser)) * step;
    }

    static float Fbm(float x, float z, int octaves)
    {
        float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * Mathf.PerlinNoise(x * freq + o * 17.3f, z * freq + o * 31.7f);
            norm += amp; amp *= 0.5f; freq *= 2.03f;
        }
        return sum / norm;
    }

    static float Ridged(float x, float z) { float n = 1f - Mathf.Abs(Mathf.PerlinNoise(x, z) * 2f - 1f); return n * n; }

    // Distance from p to a line of points (x, y, z) on the ground plane, and the line's y there
    static float ToLine(Vector2 p, Vector3[] line, out float y)
    {
        float best = float.MaxValue; y = line[0].y;
        for (int i = 0; i + 1 < line.Length; i++)
        {
            Vector2 a = new Vector2(line[i].x, line[i].z), b = new Vector2(line[i + 1].x, line[i + 1].z), ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            float d = (p - (a + ab * t)).magnitude;
            if (d < best) { best = d; y = Mathf.Lerp(line[i].y, line[i + 1].y, t); }
        }
        return best;
    }

    static float ToLine(Vector2 p, Vector2[] line)
    {
        float best = float.MaxValue;
        for (int i = 0; i + 1 < line.Length; i++)
        {
            Vector2 ab = line[i + 1] - line[i];
            float t = Mathf.Clamp01(Vector2.Dot(p - line[i], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            best = Mathf.Min(best, (p - (line[i] + ab * t)).magnitude);
        }
        return best;
    }

    // How much the high ground rises at p (before the crags), for the land and for where beaches may be
    static float RidgeHeight(Vector2 p)
    {
        float high = 0f;
        foreach (var ridge in Ridges)
        {
            float d = ToLine(p, ridge.line, out float crest);
            float f = Mathf.Pow(1f - Smooth(d / ridge.width), 1.35f);
            float c = crest * f;
            high = Mathf.Max(high, c) + 0.15f * Mathf.Min(high, c);
        }
        return high;
    }

    // The coast's wandering, in metres added to how far inside the coastline a point is. Broad: wide coves and
    // bulges. Full: those, with rocky points pushed out along the lines of one ridged noise and narrow inlets cut
    // in along the lines of another, so the outline is ragged at the scale a walker sees.
    static float CoastBroad(Vector2 p)
    {
        return (Mathf.PerlinNoise(p.x * 0.0032f + 13.1f, p.y * 0.0032f + 2.7f) - 0.5f) * 150f
            + (Mathf.PerlinNoise(p.x * 0.006f + 3.3f, p.y * 0.006f + 8.8f) - 0.5f) * 100f + (Mathf.PerlinNoise(p.x * 0.02f + 1.3f, p.y * 0.02f + 4.1f) - 0.5f) * 34f;
    }
    static float CoastFull(Vector2 p)
    {
        float points = (Ridged(p.x * 0.0085f + 31.3f, p.y * 0.0085f + 9.9f) - 0.3f) * 80f;
        float inlets = Ridged(p.x * 0.0125f + 7.7f, p.y * 0.0125f + 41.4f);
        return CoastBroad(p) + points - inlets * inlets * 70f;
    }

    // Deep coves bitten out of the coast, each with a beach round its head, and a bar of sand out to an islet
    // (chosen by the build, where the coast is low and nothing else is)
    static readonly List<(Vector2 at, float radius)> coveList = new List<(Vector2, float)>();
    static readonly List<(Vector2 from, Vector2 to)> barList = new List<(Vector2, Vector2)>();
    static float ToBar(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
        return (p - (a + ab * t)).magnitude;
    }

    // How much of a sandy cove a point of coast is: sand gathers in the bays (where the coast is pushed in), in
    // stretches a slow noise picks, away from the high ground. The points between the bays are rock.
    static float BeachAmount(Vector2 p)
    {
        float b = Smooth((Mathf.PerlinNoise(p.x * 0.0075f + 61.1f, p.y * 0.0075f + 3.7f) - 0.4f) / 0.1f);
        float bay = Smooth((-CoastFull(p) - 1f) / 20f);
        float sand = b * bay;
        foreach (var cove in coveList)
        {
            float d = (p - cove.at).magnitude;
            if (d < cove.radius + 60f) sand = Mathf.Max(sand, 1f - Smooth((d - cove.radius - 10f) / 45f));
        }
        sand *= (1f - Smooth(RidgeHeight(p) / 10f)) * Smooth(((p - Lake).magnitude - LakeRadius - 25f) / 40f);      // (the lake's shore is snow, not sand)
        foreach (var bar in barList)
        {
            float d = ToBar(p, bar.from, bar.to);
            if (d < 40f) sand = Mathf.Max(sand, 1f - Smooth((d - 12f) / 24f));
        }
        return sand;
    }

    // Height above sea level at a point 'inside' metres in from the coastline, before any levelling
    static float RawHeight(float x, float z, float inside)
    {
        // the submerged rim runs out further in some places than others, so the shallows round the coast vary
        float skirt = Skirt * (0.45f + 1.1f * Mathf.PerlinNoise(x * 0.008f + 17.7f, z * 0.008f + 4.4f));
        if (inside <= -skirt) return float.NaN;
        var p = new Vector2(x, z);
        float beach = BeachAmount(p);
        if (inside <= 0f)
        {
            float t = Smooth((inside + skirt) / skirt);
            return Mathf.Lerp(Mathf.Lerp(-14f, 0.4f, t), Mathf.Lerp(-7f, 0.25f, t * t), beach);      // beaches shelve gently; the rim is deep enough that its edge never shows
        }

        // rolling lowland, rising from the shore (slowly behind a beach)
        float rise = Smooth(inside / Mathf.Lerp(26f, 48f, beach));
        float lowland = 0.9f + (2f + 10f * Fbm(x * 0.0045f + 40.2f, z * 0.0045f + 17.9f, 3) + 3f * Mathf.PerlinNoise(x * 0.018f + 9.1f, z * 0.018f + 61.4f)) * rise;
        // ...broken up so that no view across it stays open for long: sharp-crested ridgelets (like moraines),
        // hummocks, dells, and a fine unevenness underfoot
        float ridgelets = (Ridged(x * 0.0105f + 3.3f, z * 0.0105f + 7.7f) - 0.35f) * 8f;
        float hummocks = (Fbm(x * 0.042f + 21.7f, z * 0.042f + 5.3f, 2) - 0.5f) * 4f;
        float dells = Smooth((Mathf.PerlinNoise(x * 0.019f + 77.1f, z * 0.019f + 12.9f) - 0.6f) / 0.12f) * 3.5f;
        float fine = (Mathf.PerlinNoise(x * 0.09f + 3.9f, z * 0.09f + 44.2f) - 0.5f) * 1.1f + (Mathf.PerlinNoise(x * 0.21f + 8.1f, z * 0.21f + 1.7f) - 0.5f) * 0.45f;
        float underMountain = 1f - Smooth(MountainHeight(p) / 30f);      // (on the mountain the lowland's hummocks made dunes of the ski face)
        // little stream gullies winding through the lowland: the lines where a slow noise crosses its middle value,
        // cut a couple of metres deep with soft banks, a branch network from a second noise
        float g1 = Mathf.Abs(Mathf.PerlinNoise(x * 0.0055f + 61.1f, z * 0.0055f + 13.7f) - 0.5f), g2 = Mathf.Abs(Mathf.PerlinNoise(x * 0.011f + 7.3f, z * 0.011f + 88.8f) - 0.5f);
        float gully = Mathf.Max(1f - Smooth(g1 / 0.075f), 0.6f * (1f - Smooth(g2 / 0.055f)));      // (wide and shallow: narrow ones made V-trenches on the 3 m grid)
        gully = gully * gully * (3f - 2f * gully);
        lowland -= gully * 1.6f * Smooth(inside / 40f) * underMountain;
        lowland += (Mathf.Max(ridgelets, -1.5f) + hummocks - dells) * Smooth(inside / 45f) * underMountain + fine * Smooth(inside / 8f);
        // in places the lowland is benched: level shelves a couple of metres apart with a bank between
        float benched = Smooth((Mathf.PerlinNoise(x * 0.0065f + 91.7f, z * 0.0065f + 33.1f) - 0.5f) / 0.12f) * Smooth(inside / 40f);
        if (benched > 0f) lowland = Mathf.Lerp(lowland, Terrace(lowland, 2.4f, 0.25f), benched);
        float beachY = 0.35f + inside * 0.035f + fine * 0.3f;
        float y = Mathf.Lerp(lowland, Mathf.Min(lowland, beachY), beach * (1f - Smooth((inside - 14f) / 24f)));

        // the mountains: ridges, crested with crags, cut into cliff bands; straight from the sea where they meet it
        float high = RidgeHeight(p);
        float mountain = Mathf.Clamp01(high / 30f);
        high += (Ridged(x * 0.022f + 5.1f, z * 0.022f + 8.3f) - 0.45f) * 14f * mountain + (Ridged(x * 0.06f + 1.7f, z * 0.06f + 3.9f) - 0.5f) * 4f * mountain;
        high = Mathf.Max(0f, high);
        high *= Smooth(inside / Mathf.Max(24f, high * 0.9f));      // (down to the sea over a width that grows with its height: within 16 m it stood as a wall of flutes)
        y += Mathf.Lerp(high, Terrace(high, 8f, 0.32f), 0.25f);
        // the great mountain comes down to the sea over a width that grows with its height there (30 m for a low
        // flank, half its height for a high one), so its sea cliffs are steep, not a sheer drop of a hundred metres
        // drawn in long thin streaks
        float mountainHere = MountainHeight(p);
        y += mountainHere * Smooth(inside / Mathf.Max(30f, Mathf.Min(mountainHere, FalloffCap)));

        // granite knolls: rounded domes
        foreach (var k in knolls)
        {
            float d = (p - k.at).magnitude;
            if (d >= k.radius) continue;
            float f = 1f - (d / k.radius) * (d / k.radius);
            y += k.height * Mathf.Pow(f, 0.6f) * Smooth(inside / 10f);
        }

        // the gorge: a narrow floor, walls too steep to climb
        float toGorge = ToLine(p, Gorge);
        if (toGorge < 15f) y = Mathf.Max(0.6f, y - GorgeDepth * (1f - Smooth((toGorge - 3.5f) / 10f)));

        // the creek's bed, and its banks
        float toCreek = ToLine(p, Creek, out float bed);
        if (toCreek < 17f && y > bed) y = Mathf.Lerp(bed, y, Smooth((toCreek - 3.5f) / 12f));

        // the lake's hollow: its bed under the ice 0.35 m lower than the ice's top (the ice is what players walk on), and
        // round it a low shore that rises to LakeShore within 6 m: the ground's shader paints everything under about 1.35 m
        // as the sea's wet shingle, and the lake at 1 m had a dark ring round it (a player's F8 mark at -833, -1025)
        float toLake = (p - Lake).magnitude;
        if (toLake < LakeRadius + 18f) y = Mathf.Lerp(LakeLevel, y, Smooth((toLake - LakeRadius) / 18f));
        if (toLake < LakeRadius + 24f)
        {
            float rim = Mathf.Lerp(LakeShore, LakeLevel, Smooth((toLake - LakeRadius - 6f) / 18f));
            float shore = Mathf.Lerp(LakeLevel - 0.35f, rim, Smooth((toLake - LakeRadius - 1f) / 5f));      // (it meets the ice's top at the ice's edge, R + 3)
            y = toLake < LakeRadius + 3f ? shore : Mathf.Max(y, shore);
        }
        return y;
    }

    // Falling snow: one particle emitter that a small script keeps over each player's camera while they are on or
    // near the island. Flakes drift on a light wind with a wandering flutter, and live in world space so that
    // walking does not drag them along.
    // The falling snow (and, with 'blizzard', the driving snow Winter Walk's WeatherDriver switches on in a blizzard:
    // four times as much, small and fast, blown flat by the wind)
    void Snowfall(PuzzleBuilder b, bool blizzard = false)
    {
        Piece fall = b.Empty(blizzard ? "Blizzard Snowfall" : "Snowfall", 0f, 0f, 0f, false);
        ParticleSystem ps = fall.Go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.duration = 10f;
        main.startLifetime = blizzard ? new ParticleSystem.MinMaxCurve(2.5f, 4f) : new ParticleSystem.MinMaxCurve(6f, 9f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.075f);
        main.startColor = new Color(1f, 1f, 1f, 0.92f);
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = blizzard ? 16000 : 9000;
        main.scalingMode = ParticleSystemScalingMode.Shape;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = blizzard ? 4200f : 1100f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(46f, 1f, 46f);

        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        // (the wind: down the prevailing (1, -1), as Winter Walk's own, WeatherDriver.Blow; until 2026-12-21 along +x. This
        // particle snowfall is only the fallback now, where the simulated one cannot run)
        velocity.x = blizzard ? new ParticleSystem.MinMaxCurve(6.4f, 10.6f) : new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
        velocity.y = blizzard ? new ParticleSystem.MinMaxCurve(-4.5f, -2.5f) : new ParticleSystem.MinMaxCurve(-2.6f, -1.5f);     // falling
        velocity.z = blizzard ? new ParticleSystem.MinMaxCurve(-10.6f, -6.4f) : new ParticleSystem.MinMaxCurve(-0.95f, -0.35f);

        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = blizzard ? 2.2f : 0.55f;
        noise.frequency = 0.3f;
        noise.scrollSpeed = 0.25f;
        noise.octaveCount = 2;

        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        // (No collision module: flakes that stopped at roofs and walls, layer 10, cost 19 fps at the plaza and 25 in the
        // belfry, 2026-11-24. Winter Walk switches the snowfall off under a roof instead: MineDriver.Roofed.)
        ParticleSystemRenderer renderer = fall.Go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = b.ShaderMaterial("BWM/Snowflake", "Snowflake");
        if (blizzard) { renderer.renderMode = ParticleSystemRenderMode.Stretch; renderer.velocityScale = 0.012f; renderer.lengthScale = 1f; }      // streaks
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        Component follow = b.AddCustomScript(fall, "SnowfallFollow");
        Sdk.Set(follow, "areaCentre", new Vector3((X0 + X1) / 2f, 0f, (Z0 + Z1) / 2f));
        Sdk.Set(follow, "areaSize", new Vector3(X1 - X0, 0f, Z1 - Z0));
        if (blizzard) { Sdk.Set(follow, "height", 7f); fall.Go.SetActive(false); }      // (Winter Walk switches it on)
    }

    // The falling snow simulated on the graphics card (Winter Walk's SnowFall, 2026-12-13; the user: "adding actual simulated
    // particle effects for snow in the players' viewports"): the flakes' meshes, 16,384 quads each (every corner carries its
    // flake's number in its second texture coordinates, its corner in the first; BWM/SnowFall places it from the flake's
    // texel), and the simulation's material (BWM/SnowSim) on a renderer that is never drawn, all switched off. Winter Walk
    // switches on as many meshes as the weather wants and leaves the particle snowfall above switched off meanwhile.
    // Since 2026-12-21 also the far snow's renderers and materials, the lamps' balls ("Snow Halo") and a storm's haze ("Snow
    // Haze"): see the blocks below. The last two meshes' flakes are the spindrift's grains while it blows.
    void SnowFallSim(PuzzleBuilder b)
    {
        const int PerMesh = 16384, Meshes = 8;
        Piece root = b.Empty("Snow Fall Sim", 0f, 0f, 0f, false);
        Material draw = b.ShaderMaterial("BWM/SnowFall", "Snow Fall");
        for (int m = 0; m < Meshes; m++)
        {
            var mesh = new Mesh { name = "Snow Flakes " + m, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var corners = new Vector2[PerMesh * 4];
            var ids = new Vector2[PerMesh * 4];
            var tris = new int[PerMesh * 6];
            for (int k = 0; k < PerMesh; k++)
            {
                int v = k * 4;
                float id = m * PerMesh + k;
                corners[v] = new Vector2(-1f, -1f); corners[v + 1] = new Vector2(1f, -1f); corners[v + 2] = new Vector2(1f, 1f); corners[v + 3] = new Vector2(-1f, 1f);
                for (int c = 0; c < 4; c++) ids[v + c] = new Vector2(id, 0f);
                int t = k * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1; tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            mesh.vertices = new Vector3[PerMesh * 4];
            mesh.uv = corners;
            mesh.uv2 = ids;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(160f, 160f, 160f));      // (the vertex shader places every flake; the root follows the camera)
            Piece piece = b.Empty("Snow Flakes " + m, 0f, 0f, 0f, false);
            piece.Transform.SetParent(root.Transform, false);
            piece.Go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Snow Flakes " + m, mesh);
            var rend = piece.Go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = draw;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            rend.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
        {
            var quad = new Mesh { name = "Snow Sim Quad" };
            quad.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            quad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            quad.RecalculateBounds();
            Piece sim = b.Empty("Snow Sim Material", 0f, 0f, 0f, false);
            sim.Transform.SetParent(root.Transform, false);
            sim.Go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Snow Sim Quad", quad);
            var simRenderer = sim.Go.AddComponent<MeshRenderer>();
            simRenderer.sharedMaterial = b.ShaderMaterial("BWM/SnowSim", "Snow Sim");
            simRenderer.enabled = false;
        }
        // 2026-12-21 (the review of the snow in the air). All switched off: Winter Walk's SnowFall switches each on as it takes it up.
        // The far snow: a second, wider box of flakes, drawn with the first four meshes again (no new mesh data) and materials
        // of its own (BWM/SnowFall with _FlakeFar set, and a second BWM/SnowSim: Winter Walk gives it its own pair of textures)
        {
            Material farDraw = b.ShaderMaterial("BWM/SnowFall", "Snow Fall Far");
            for (int far = 0; far < 4; far++)
            {
                Piece farPiece = b.Empty("Snow Far Flakes " + far, 0f, 0f, 0f, false);
                farPiece.Transform.SetParent(root.Transform, false);
                farPiece.Go.AddComponent<MeshFilter>().sharedMesh = root.Transform.Find("Snow Flakes " + far).GetComponent<MeshFilter>().sharedMesh;
                var farRend = farPiece.Go.AddComponent<MeshRenderer>();
                farRend.sharedMaterial = farDraw;
                farRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                farRend.receiveShadows = false;
                farRend.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                farRend.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                farPiece.Go.SetActive(false);
            }
            Piece farSim = b.Empty("Snow Sim Far Material", 0f, 0f, 0f, false);
            farSim.Transform.SetParent(root.Transform, false);
            farSim.Go.AddComponent<MeshFilter>().sharedMesh = root.Transform.Find("Snow Sim Material").GetComponent<MeshFilter>().sharedMesh;
            var farSimRenderer = farSim.Go.AddComponent<MeshRenderer>();
            farSimRenderer.sharedMaterial = b.ShaderMaterial("BWM/SnowSim", "Snow Sim Far");
            farSimRenderer.enabled = false;
        }
        // The lamps' balls of falling snow: 2,048 flakes for each of the eight lamps Winter Walk lights at night (IsleLamps), the
        // lamp's slot in the second texture coordinates' y (1 + slot; a simulated flake has 0 there). BWM/SnowFall places each by
        // formula about its lamp: no texel, no simulation. The near flakes' material.
        {
            const int HaloLamps = 8, HaloEach = 2048;
            var haloMesh = new Mesh { name = "Snow Halo", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var haloCorners = new Vector2[HaloLamps * HaloEach * 4];
            var haloIds = new Vector2[HaloLamps * HaloEach * 4];
            var haloTris = new int[HaloLamps * HaloEach * 6];
            for (int lamp = 0; lamp < HaloLamps; lamp++)
                for (int flake = 0; flake < HaloEach; flake++)
                {
                    int quadIndex = lamp * HaloEach + flake, hv = quadIndex * 4, ht = quadIndex * 6;
                    haloCorners[hv] = new Vector2(-1f, -1f); haloCorners[hv + 1] = new Vector2(1f, -1f); haloCorners[hv + 2] = new Vector2(1f, 1f); haloCorners[hv + 3] = new Vector2(-1f, 1f);
                    for (int corner = 0; corner < 4; corner++) haloIds[hv + corner] = new Vector2(flake, 1 + lamp);
                    haloTris[ht] = hv; haloTris[ht + 1] = hv + 2; haloTris[ht + 2] = hv + 1; haloTris[ht + 3] = hv; haloTris[ht + 4] = hv + 3; haloTris[ht + 5] = hv + 2;
                }
            haloMesh.vertices = new Vector3[HaloLamps * HaloEach * 4];
            haloMesh.uv = haloCorners;
            haloMesh.uv2 = haloIds;
            haloMesh.triangles = haloTris;
            haloMesh.bounds = new Bounds(Vector3.zero, new Vector3(160f, 160f, 160f));      // (a lamp is lit within 60 m of the camera; the root follows the camera)
            Piece haloPiece = b.Empty("Snow Halo", 0f, 0f, 0f, false);
            haloPiece.Transform.SetParent(root.Transform, false);
            haloPiece.Go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Snow Halo", haloMesh);
            var haloRend = haloPiece.Go.AddComponent<MeshRenderer>();
            haloRend.sharedMaterial = draw;
            haloRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            haloRend.receiveShadows = false;
            haloRend.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            haloRend.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            haloPiece.Go.SetActive(false);
        }
        // A storm's haze (BWM/SnowHaze): one triangle over the whole view, which its shader lays on the screen itself
        {
            var hazeMesh = new Mesh { name = "Snow Haze" };
            hazeMesh.SetVertices(new List<Vector3> { new Vector3(-1f, -1f, 0f), new Vector3(3f, -1f, 0f), new Vector3(-1f, 3f, 0f) });
            hazeMesh.SetTriangles(new[] { 0, 1, 2 }, 0);
            hazeMesh.bounds = new Bounds(Vector3.zero, new Vector3(160f, 160f, 160f));      // (never culled: the root follows the camera)
            Piece hazePiece = b.Empty("Snow Haze", 0f, 0f, 0f, false);
            hazePiece.Transform.SetParent(root.Transform, false);
            hazePiece.Go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Snow Haze", hazeMesh);
            var hazeRend = hazePiece.Go.AddComponent<MeshRenderer>();
            hazeRend.sharedMaterial = b.ShaderMaterial("BWM/SnowHaze", "Snow Haze");
            hazeRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hazeRend.receiveShadows = false;
            hazeRend.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            hazeRend.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            hazePiece.Go.SetActive(false);
        }
        root.Go.SetActive(false);
    }

    // The snow's local effects (docs/winter-isle-snow-plan.md, stage 4), as switched-off prototypes that Winter Walk's
    // SnowEffects copies into pools and plays where they happen: powder falling from a fir's bough as its snow goes, the
    // puff where that lands (also kicked up by boots in deep powder and by skis), and spindrift blown low over open snow.
    void SnowEffects(PuzzleBuilder b)
    {
        Piece holder = b.Empty("Snow Effects", 0f, 0f, 0f, false);
        Material flake = b.ShaderMaterial("BWM/Snowflake", "Snowflake");
        // a clump of snow that falls from a fir, and a drop of meltwater: Winter Walk draws them instanced (TreeSnow).
        // A clump is a few soft, bumpy lumps pushed together (one many-sided lump read as a stone)
        void Clump(string name, int lumps, Color colour, Material material, int seed)
        {
            var random = new System.Random(seed);
            float R(float a, float c) => a + (c - a) * (float)random.NextDouble();
            // a ball of 42 points (an icosahedron, each face split in four), its triangles as indices into them
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var ball = new List<Vector3> {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g),
                new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) };
            for (int i = 0; i < ball.Count; i++) ball[i] = ball[i].normalized;
            var faces = new[] { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            var middle = new Dictionary<long, int>();
            int Between(int a, int c)
            {
                long key = a < c ? a * 1000L + c : c * 1000L + a;
                if (!middle.TryGetValue(key, out int m)) { m = ball.Count; ball.Add(((ball[a] + ball[c]) * 0.5f).normalized); middle[key] = m; }
                return m;
            }
            var fine = new List<int>();
            for (int f = 0; f < faces.Length; f += 3)
            {
                int a = faces[f], c = faces[f + 1], d = faces[f + 2], ac = Between(a, c), cd = Between(c, d), da = Between(d, a);
                fine.AddRange(new[] { a, ac, da, c, cd, ac, d, da, cd, ac, cd, da });
            }
            var verts = new List<Vector3>();
            var colours = new List<Color>();
            var tris = new List<int>();
            for (int k = 0; k < lumps; k++)
            {
                // the first lump in the middle, the others round it, smaller
                Vector3 at = k == 0 ? Vector3.zero : new Vector3(R(-1f, 1f), R(-0.6f, 0.6f), R(-1f, 1f)).normalized * R(0.2f, 0.4f);
                float size = k == 0 ? 0.62f : R(0.22f, 0.45f);
                if (lumps == 1) size = 1f;
                float shade = R(0.95f, 1.02f);
                int first = verts.Count;
                foreach (Vector3 p in ball)
                {
                    float bump = lumps == 1 ? 1f : R(0.74f, 1.24f);
                    verts.Add(at + Vector3.Scale(p * (bump * size * 0.5f), new Vector3(1f, 0.85f, 1f)));
                    colours.Add(new Color(colour.r * shade, colour.g * shade, colour.b * shade, 1f));
                }
                for (int i = 0; i < fine.Count; i++) tris.Add(first + fine[i]);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetColors(colours);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();      // shared corners: soft
            mesh.RecalculateBounds();
            // (an inside-out ball would show only its far side: turn every triangle if the first looks inwards)
            Vector3 v0 = verts[tris[0]], v1 = verts[tris[1]], v2 = verts[tris[2]];
            if (Vector3.Dot(Vector3.Cross(v1 - v0, v2 - v0), (v0 + v1 + v2) / 3f) < 0f)
            {
                for (int i = 0; i < tris.Count; i += 3) { int s = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = s; }
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
            }
            Piece piece = b.Empty(name, 0f, 0f, 0f, false);
            piece.Transform.SetParent(holder.Transform, false);
            piece.Go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh(name, mesh);
            var rend = piece.Go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = material;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        Clump("Snow Chunk", 7, new Color(0.96f, 0.97f, 1f, 1f), b.ShaderMaterial("BWM/Snowy", "Snow Lump", m => { m.SetFloat("_SnowLine", -2f); m.SetFloat("_SnowNoise", 0f); m.SetFloat("_Surface", 0f); m.enableInstancing = true; }), 411);
        Clump("Snow Drip", 1, new Color(0.72f, 0.8f, 0.9f, 1f), b.ShaderMaterial("BWM/Snowy", "Meltwater", m => { m.SetFloat("_SnowLine", 2f); m.SetColor("_ShadeColor", new Color(0.75f, 0.83f, 0.95f, 1f)); m.enableInstancing = true; }), 97);
        // the quad Winter Walk draws every particle of thrown snow with (SnowSpray: instanced, BWM/SnowSpray)
        {
            var quad = new Mesh { name = "Snow Spray" };
            quad.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            quad.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            quad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            quad.RecalculateBounds();
            Piece piece = b.Empty("Snow Spray", 0f, 0f, 0f, false);
            piece.Transform.SetParent(holder.Transform, false);
            piece.Go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Snow Spray", quad);
            var rend = piece.Go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = b.ShaderMaterial("BWM/SnowSpray", "Snow Spray", m => { m.enableInstancing = true; });
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // footsteps in soft powder (tools\snowstepsound.py): Winter Walk's SnowSounds builds the game's own footstep set from
        // these clips for a physics material it gives the island's snow; the sources only carry the clips
        {
            Piece steps = b.Empty("Snow Steps", 0f, 0f, 0f, false);
            steps.Transform.SetParent(holder.Transform, false);
            foreach (string file in System.IO.Directory.GetFiles(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Audio", "SnowSteps"), "*.wav"))
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(file);
                var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SnowSteps/" + name + ".wav");
                if (clip == null) throw new System.Exception("Winter Isle: Assets/Audio/SnowSteps/" + name + ".wav did not import (python tools/snowstepsound.py makes it)");
                var go = new GameObject(name);
                go.transform.SetParent(steps.Transform, false);
                var source = go.AddComponent<AudioSource>();
                source.clip = clip; source.playOnAwake = false; source.loop = false; source.volume = 1f;
                source.spatialBlend = 1f; source.dopplerLevel = 0f; source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 1f; source.maxDistance = 40f;
                source.enabled = false;
            }
            if (steps.Transform.childCount == 0) throw new System.Exception("Winter Isle: no snow footstep sounds in Assets/Audio/SnowSteps (python tools/snowstepsound.py makes them)");
        }
        // the snow on the players (Winter Walk's SnowCoat draws each of their parts again with this material, where snow
        // lies on it: BWM/SnowCoat); a renderer that is never drawn, to carry the material
        {
            var quad = new Mesh { name = "Snow Coat Quad" };
            quad.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            quad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            quad.RecalculateNormals();
            quad.RecalculateBounds();
            Piece piece = b.Empty("Snow Coat", 0f, 0f, 0f, false);
            piece.Transform.SetParent(holder.Transform, false);
            piece.Go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Snow Coat Quad", quad);
            var rend = piece.Go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = b.ShaderMaterial("BWM/SnowCoat", "Snow Coat");
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.enabled = false;
        }
        ParticleSystem Make(string name)
        {
            Piece piece = b.Empty(name, 0f, 0f, 0f, false);
            piece.Transform.SetParent(holder.Transform, false);
            ParticleSystem ps = piece.Go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule m = ps.main;
            m.playOnAwake = false;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Shape;      // (Winter Walk scales a copy to the tree: its shape, not its flakes, which at a tree's size were a white ball)
            ParticleSystemRenderer r = piece.Go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = flake;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }
        Gradient Fade(float a)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(a, 0.1f), new GradientAlphaKey(a * 0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // powder off a bough as its snow goes (a sphere of 1 m, scaled to the lump): a few flakes and crumbs that fall
        // with it, spreading a little as they go
        {
            ParticleSystem ps = Make("Shed Fall");
            ParticleSystem.MainModule m = ps.main;
            m.loop = false; m.duration = 0.6f; m.maxParticles = 100;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.35f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.07f);
            m.startColor = new Color(1f, 1f, 1f, 1f);
            m.gravityModifier = 0.5f;
            ParticleSystem.EmissionModule e = ps.emission;
            e.enabled = true; e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, 44), new ParticleSystem.Burst(0.12f, 26), new ParticleSystem.Burst(0.3f, 14) });
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.55f;
            ParticleSystem.NoiseModule n = ps.noise;
            n.enabled = true; n.strength = 0.35f; n.frequency = 0.6f;
            ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
            c.enabled = true; c.color = Fade(0.95f);
        }
        // the puff where it lands, or where a boot or a ski throws powder up: a low cloud that spreads and settles
        {
            ParticleSystem ps = Make("Snow Puff");
            ParticleSystem.MainModule m = ps.main;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;      // (scaled whole: a ski's spray is a small copy, a tree's load landing a big one)
            m.loop = false; m.duration = 0.5f; m.maxParticles = 80;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.3f, 1f);
            m.gravityModifier = 0.06f;
            ParticleSystem.EmissionModule e = ps.emission;
            e.enabled = true; e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, 50) });
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true; s.shapeType = ParticleSystemShapeType.Hemisphere; s.radius = 0.6f;
            ParticleSystem.LimitVelocityOverLifetimeModule lv = ps.limitVelocityOverLifetime;
            lv.enabled = true; lv.limit = 0.3f; lv.dampen = 0.12f;
            ParticleSystem.SizeOverLifetimeModule so = ps.sizeOverLifetime;
            so.enabled = true; so.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.5f));
            ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
            c.enabled = true; c.color = Fade(0.65f);
        }
        // spindrift: snow blown low along the ground, streaking down the wind (local +x: Winter Walk turns it to the wind
        // and keeps it at the camera's feet)
        {
            ParticleSystem ps = Make("Spindrift");
            ParticleSystem.MainModule m = ps.main;
            m.loop = true; m.duration = 5f; m.maxParticles = 2500; m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);
            m.gravityModifier = 0f;
            ParticleSystem.EmissionModule e = ps.emission;
            e.enabled = true; e.rateOverTime = 600f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(36f, 0.5f, 36f);
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
            v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(4f, 8.5f); v.y = new ParticleSystem.MinMaxCurve(-0.1f, 0.35f); v.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            ParticleSystem.NoiseModule n = ps.noise;
            n.enabled = true; n.strength = 0.9f; n.frequency = 0.45f; n.scrollSpeed = 0.4f;
            ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
            c.enabled = true; c.color = Fade(0.4f);
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 1.2f;
        }
        holder.Go.SetActive(false);
    }

    // The freezing fog round the island, and the glow of its lights through it: a box of fog round the whole island for
    // the view from outside (BWM/FogBox), and over the lowland, the lodge and the summit big soft blooms of red and green
    // light (BWM/VeilGlow) that show through the fog from the mainland and fade out as a player comes near.
    // (Until 2026-11-22 three ribbons of mist ringed the island's box too, BWM/Veil: seen from the island they stood over
    // the mainland as flat red and green walls with hard edges where the rings crossed, "out of place and amateurish", the
    // user. Their mesh was still worked out at every build, to count its panels, and thrown away: gone on 2026-12-21.)
    void Veil(PuzzleBuilder b, Vector3 root, System.Func<Vector2, float> heightAt)
    {
        // the blooms: red and green by turns, over the places that are lit. Small (a third of the size they were first
        // made, at the user's word, 2026-11-22): the fog itself carries the red and green now (BWM/Veil). And faint
        // (BwmVeilGlow's _Strength, 0.2 from 0.55 on 2026-11-24): once the lights threw a natural amount of light, balls
        // of red and green as bright as these over the woods were the one thing left that no light of that size could make
        const float BloomSize = 0.3f;
        var gv = new List<Vector3>(); var gu = new List<Vector2>(); var gu2 = new List<Vector2>(); var gc = new List<Color>(); var gt = new List<int>();
        var places = new List<(Vector2 at, float up, float radius)>
        {
            (Plaza, 24f, 150f), (Plaza + new Vector2(120f, 40f), 18f, 110f), (Plaza + new Vector2(-110f, -90f), 18f, 110f), (Plaza + new Vector2(60f, -150f), 16f, 100f),
            (ShorePoint + (Plaza - ShorePoint).normalized * 60f, 14f, 90f), (Lake, 14f, 100f), (GondolaBottom, 22f, 90f),
            (PisteFinish(out _, out _), 26f, 140f), (SkiLiftBottom, 20f, 100f), (SkiLiftTop, 20f, 110f), (Summit, 26f, 170f),
        };
        if (WinterIsleMine.Stations.Count > 0) places.Add((WinterIsleMine.Tower, 20f, 110f));
        // ...and over the puzzles, which all carry lights: one bloom over each group of sites within 160 m of each other,
        // unless a bloom above already hangs within 120 m (so they follow the puzzles wherever they are moved)
        {
            var groups = new List<(Vector2 sum, int n)>();
            foreach (Vector3 site in b.OtherSites)
            {
                var siteAt = new Vector2(site.x, site.y);
                if (siteAt.x < X0 || siteAt.x > X1 || siteAt.y < Z0 || siteAt.y > Z1 || float.IsNaN(heightAt(siteAt)) || heightAt(siteAt) < 0.5f) continue;      // only those on the island
                int gi = groups.FindIndex(q => (q.sum / q.n - siteAt).magnitude < 160f);
                if (gi < 0) groups.Add((siteAt, 1)); else groups[gi] = (groups[gi].sum + siteAt, groups[gi].n + 1);
            }
            int fixedPlaces = places.Count;
            foreach (var (groupSum, groupCount) in groups)
            {
                Vector2 groupAt = groupSum / groupCount;
                bool nearBloom = false;
                for (int fp = 0; fp < fixedPlaces; fp++) if ((places[fp].at - groupAt).magnitude < 120f) nearBloom = true;
                if (!nearBloom) places.Add((groupAt, 16f, groupCount > 1 ? 120f : 100f));
            }
        }
        for (int i = 0; i < places.Count; i++)
        {
            float h = heightAt(places[i].at);
            if (float.IsNaN(h)) h = 0f;
            var centre = new Vector3(places[i].at.x - root.x, h + places[i].up - root.y, places[i].at.y - root.z);
            Color c = i % 2 == 0 ? new Color(1f, 0.16f, 0.1f) : new Color(0.12f, 1f, 0.3f);
            int v0 = gv.Count;
            foreach (var corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) })
            { gv.Add(centre); gu.Add(corner); gu2.Add(new Vector2(places[i].radius * BloomSize, i * 1.7f)); gc.Add(c); }
            gt.AddRange(new[] { v0, v0 + 1, v0 + 2, v0, v0 + 2, v0 + 3 });
        }
        var glow = new Mesh();
        glow.SetVertices(gv); glow.SetUVs(0, gu); glow.SetUVs(1, gu2); glow.SetColors(gc); glow.SetTriangles(gt, 0);
        glow.bounds = new Bounds(new Vector3((X0 + X1) / 2f - root.x, 300f - root.y, (Z0 + Z1) / 2f - root.z), new Vector3(X1 - X0 + 800f, 1400f, Z1 - Z0 + 800f));      // (every vertex sits at its bloom's centre: the real extent is the shader's)
        Piece glowPiece = b.MeshPiece("Fog Glow", glow, b.ShaderMaterial("BWM/VeilGlow", "Veil Glow"), false);
        glowPiece.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // The fog that hides the island from afar (the user, 2026-11-22: from the mainland the mountain stood clear over the
        // ribbons, which are clear near the viewer and end 330 m up): distance fog inside a box round the whole island,
        // up past the summit, drawn on the box's outer faces only while the camera is outside it (BWM/FogBox)
        const float FogBottom = -40f, FogTop = 760f;
        var fogBox = new MeshBuilder();
        Kit.AddBox(fogBox, new Vector3((X0 + X1) / 2f - root.x, FogBottom - root.y, (Z0 + Z1) / 2f - root.z), new Vector3(X1 - X0, FogTop - FogBottom, Z1 - Z0), Color.white);
        Material fogMaterial = b.ShaderMaterial("BWM/FogBox", "Fog Box", m =>
        {
            m.SetVector("_BoxMin", new Vector4(X0, FogBottom, Z0, 0f));
            m.SetVector("_BoxMax", new Vector4(X1, FogTop, Z1, 0f));
        });
        Piece fogPiece = b.MeshPiece("Fog Box", fogBox.ToMesh(), fogMaterial, false);
        fogPiece.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Debug.Log("[BWM] Winter Isle: " + places.Count + " blooms of light, and a fog box " + (X1 - X0) + " x " + (Z1 - Z0) + " m to " + FogTop + " m up");
    }

    // The island's tiny lights. The mountain is strung like a Christmas tree: one string winds down it from the summit
    // in a spiral, a turn every 42 m of height, a bulb about every 6 m, except across the ski face, where the strings
    // line both edges of each run instead; and both sides of the railway carry bulbs
    // wherever it runs in the open. Each bulb is a bead on a short stake (BWM/TinyLight draws all of them as one mesh;
    // at night they are lit, and never smaller than a pixel or two, so the strings show from across the island).
    //
    // The light they throw is a small light's (the user, 2026-11-24: "a natural amount of illumination"): it falls off
    // with the square of the distance, so a bulb 0.8 m up its stake lights a pool of snow about a metre across, and a
    // string of small bulbs between posts (Kit.LightString, at every puzzle) a soft band under it. Near the camera
    // Winter Walk lights every surface of ours from the bulbs and strings themselves (IsleGlow.cs, BwmGlow.hlsl); this
    // bakes the same light on the ground into a map of the island that the ground's shader adds at night beyond that.
    // (Before, each bulb's colour was spread 4 m round it at a third of full light, which lit the hillsides in bands of
    // red and green ten metres wide, while the strings at the puzzles threw no light at all: black snow under them.)
    //
    // 2026-12-21 (the final review of the lights): the mesh also says when each light comes on at dusk and what it does in
    // time (BWM/TinyLight; nothing of what the build writes for the plugin changes, and no random number moves):
    //  - the colour's alpha is the order. The lamps come on first, within a few seconds of each other (as their glass
    //    does, BWM/FairyLight's panes); then the strung bulbs from the shore up the mountain, by their height; the star on
    //    the summit's pavilion (The Tree's pack) after the last of them. At dawn it runs the other way.
    //  - the second uv's y is the code: the mountain's spiral is one set whose swell climbs it towards the star; the runs'
    //    and the railway's bulbs are steady with a few twinkle bulbs; a lamp flickers as a flame does.
    //  - every lamp has a second square, four and a half times the size: the air round it, which is not drawn in clear air
    //    and is a soft ball of light round the lamp in mist and driving snow (the weather's haze, Winter Walk's).
    // The numbers are IsleGlow's too: a bulb's and a string bulb's light at 1 m (a lantern's is 1.6), and how far each
    // counts. (Chosen in the game at midnight: with a bulb counted to 5 m the pools of three red bulbs in a row ran
    // together into a red wash over the railway's bed; to 3.6 m each stake stands in its own pool with dark between.)
    const float GlowBulbPower = 0.16f, GlowBulbRange = 3.6f, GlowFairyPower = 0.05f, GlowStringRange = 9f;
    const float GlowMapScale = 2f;      // the map holds the light times this (the ground's _GlowStrength is one over it)
    void Garlands(PuzzleBuilder b, Vector3 root, System.Func<Vector2, float> heightAt, Material ground)
    {
        var bulbs = new List<(Vector3 at, Color color, float code)>();      // code: its place along its set and the set's programme over four (BwmBulb.hlsl)
        Color red = new Color(1f, 0.14f, 0.1f), green = new Color(0.12f, 0.95f, 0.28f), gold = new Color(1f, 0.74f, 0.22f);
        Color Pick(int n) { int run = n / 3 % 5; return run == 4 ? gold : run % 2 == 0 ? red : green; }      // runs of three: red, green, red, green, gold (so their light on the snow keeps its colour)
        var stakes = new MeshBuilder();
        var stakeColor = new Color(0.2f, 0.17f, 0.14f);
        int bulbsCut = 0;
        void Bulb(Vector3 world, float stake, float code = 0f)
        {
            // (none where the ground is left out for the mine, nor in its bore: its stake would stand in a tunnel)
            if (WinterIsleMine.InCut(new Vector2(world.x, world.z)) || WinterIsleMine.InBore(world - Vector3.up * stake, 1.7f, 1.5f)) { bulbsCut++; return; }
            if (stake > 0.05f) Kit.AddBox(stakes, new Vector3(world.x - root.x, world.y - stake - root.y, world.z - root.z), new Vector3(0.035f, stake - 0.03f, 0.035f), stakeColor);
            bulbs.Add((world, Pick(bulbs.Count), code));
        }

        // the mountain's spiral
        int onMountain = 0;
        {
            const float Top = 580f, Bottom = 60f, Pitch = 42f, Spacing = 6f;
            float theta = 0f;
            Vector2 last = new Vector2(1e9f, 0f);
            float lastRadius = 40f;
            while (true)
            {
                float want = Top - Pitch * theta / (2f * Mathf.PI);
                if (want < Bottom) break;
                var dir = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
                // outward from the summit to where the ground first drops below the string's height here
                float found = -1f, prev = heightAt(Peak + dir * 4f);
                for (float r = 12f; r < 1700f; r += 8f)
                {
                    float h = heightAt(Peak + dir * r);
                    if (float.IsNaN(h)) break;
                    if (prev >= want && h < want)
                    {
                        float lo = r - 8f, hi = r;
                        for (int it = 0; it < 5; it++) { float mid = (lo + hi) * 0.5f; if (heightAt(Peak + dir * mid) >= want) lo = mid; else hi = mid; }
                        found = (lo + hi) * 0.5f;
                        break;
                    }
                    prev = h;
                }
                if (found > 0f)
                {
                    Vector2 p = Peak + dir * found;
                    lastRadius = found;
                    // (not across the ski face: there the strings follow the runs, below)
                    if ((p - last).magnitude >= Spacing && SkiFace(p) < 0.2f && !WinterIsleMine.InCut(p) && !WinterIsleRail.InCut(p))
                    {
                        float g = heightAt(p);
                        // (one set, a swell running along it: its places count down from the summit, so the swell, which runs
                        // towards higher numbers, climbs to the star)
                        if (g > 2f) { Bulb(new Vector3(p.x, g + 0.8f, p.y), 0.8f, Mathf.Max(0, 8000 - onMountain) + 0.25f); onMountain++; }
                        last = p;
                    }
                }
                theta += 1.5f / Mathf.Max(lastRadius, 30f);      // about a metre and a half of string a step
            }
        }

        // the ski face: both edges of each of its three runs are lit from under the summit to the finish, and the cat
        // track across between them (the user, 2026-11-22: strings across the slope looked awkward; they follow the runs)
        int onPistes = 0;
        {
            const float Spacing = 6f, Out = 1.5f;      // a bulb every 6 m, 1.5 m outside the run's edge
            bool InsideAnother(Vector2 q, int run, float along)
            {
                for (int r2 = 0; r2 < 3; r2++)
                {
                    if (r2 == run) continue;
                    Vector2 c2 = RunCentre(r2, along, out float h2);
                    if ((q - c2).magnitude < h2 + Out * 0.5f) return true;
                }
                return false;
            }
            void Place(Vector2 q)
            {
                if (WinterIsleMine.InCut(q) || WinterIsleRail.InCut(q)) return;
                float g = heightAt(q);
                if (float.IsNaN(g) || g < 2f) return;
                Bulb(new Vector3(q.x, g + 0.8f, q.y), 0.8f);
                onPistes++;
            }
            for (int run = 0; run < 3; run++)
            {
                var lastEdge = new[] { new Vector2(1e9f, 0f), new Vector2(1e9f, 0f) };
                for (float along = 60f; along <= SkiRadius - 110f; along += 1f)
                {
                    Vector2 c = RunCentre(run, along, out float half);
                    Vector2 t = (RunCentre(run, along + 1f, out _) - c).normalized;
                    var across = new Vector2(-t.y, t.x);
                    for (int side = 0; side < 2; side++)
                    {
                        Vector2 q = c + across * ((side == 0 ? 1f : -1f) * (half + Out));
                        if ((q - lastEdge[side]).magnitude < Spacing) continue;
                        lastEdge[side] = q;
                        if (!InsideAnother(q, run, along)) Place(q);
                    }
                }
            }
            // the cat track: a level lane at CatTrackAlong from the left run to the right one, 4.5 m either side of its middle
            for (int side = 0; side < 2; side++)
            {
                float along = CatTrackAlong + (side == 0 ? 4.5f : -4.5f);
                float from = SkiBearing - RunOffset(0, along), to = SkiBearing - RunOffset(2, along);
                int steps = Mathf.CeilToInt(Mathf.Abs(to - from) * along / Spacing);
                for (int k = 0; k <= steps; k++)
                {
                    float angle = Mathf.Lerp(from, to, (float)k / steps);
                    Vector2 q = Peak + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * along;
                    bool inRun = false;
                    for (int r = 0; r < 3; r++) { Vector2 c = RunCentre(r, along, out float h); if ((q - c).magnitude < h + Out) inRun = true; }
                    if (!inRun) Place(q);
                }
            }
        }

        // the railway: a bulb each side by turns, every point of open track (4 m)
        int onRail = 0;
        foreach (RailLine l in WinterIsleRail.Lines)
            for (int i = 0; i < l.N; i++)
            {
                if (l.Kind[i] == 1) continue;      // not in the tunnels
                Vector3 side = WinterIsleRail.Right(l, i) * (i % 2 == 0 ? 2.7f : -2.7f);
                Vector3 at = l.P[i] + side;
                float g = heightAt(new Vector2(at.x, at.z));
                // on the ground a stake in the snow; on a trestle a short post on the deck's edge
                float y = l.Kind[i] == 2 || float.IsNaN(g) ? l.P[i].y + 1.1f : Mathf.Max(g, l.P[i].y - 0.4f) + 0.9f;
                Bulb(new Vector3(at.x, y, at.z), l.Kind[i] == 2 ? 1.1f : 0.9f);
                onRail++;
            }

        // the island's lamps: a warm point each (in the lantern's glass, where its halo shows round it at night)
        int strung = bulbs.Count;
        var lampColor = new Color(1f, 0.78f, 0.5f);
        foreach (var lamp in Lamps) if (lamp.seen) bulbs.Add((lamp.at, lampColor, 0.75f));      // (a flame's flicker)

        // one mesh of squares, each vertex at its bulb's centre (the shader turns them to the camera)
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var uv2 = new List<Vector2>(); var colors = new List<Color>(); var tris = new List<int>();
        var random = new System.Random(1224);
        for (int bulbAt = 0; bulbAt < bulbs.Count; bulbAt++)
        {
            var bulb = bulbs[bulbAt];
            bool isLamp = bulbAt >= strung;
            float phase = (float)random.NextDouble();
            var centre = new Vector3(bulb.at.x - root.x, bulb.at.y - root.y, bulb.at.z - root.z);
            // when in the dusk it comes on: a lamp among the first, each at its own moment; a strung bulb by its height
            float order = isLamp ? 0.15f * Mathf.Repeat((bulbAt - strung) * 0.618034f, 1f) : Mathf.Clamp01(bulb.at.y / 600f);
            var lightColour = new Color(bulb.color.r, bulb.color.g, bulb.color.b, order);
            // (a lamp twice: itself, and the air round it, a square four and a half times the size)
            foreach (float size in isLamp ? new[] { 1f, 4.5f } : new[] { 1f })
            {
                int v0 = verts.Count;
                foreach (var corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) })
                { verts.Add(centre); uvs.Add(corner * size); uv2.Add(new Vector2(phase, bulb.code)); colors.Add(lightColour); }
                tris.AddRange(new[] { v0, v0 + 1, v0 + 2, v0, v0 + 2, v0 + 3 });
            }
        }
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetUVs(1, uv2); mesh.SetColors(colors); mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(new Vector3((X0 + X1) / 2f - root.x, 300f - root.y, (Z0 + Z1) / 2f - root.z), new Vector3(X1 - X0 + 200f, 1400f, Z1 - Z0 + 200f));
        Piece lights = b.MeshPiece("Tiny Lights", mesh, b.ShaderMaterial("BWM/TinyLight", "Tiny Lights"), false);
        lights.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // The covered bridge's own bulbs and stars (its step's "Covered Bridge Ornaments": three thousand faceted drops and
        // the stars, built by hand as BWM/FairyLight's plain glow) are drawn as the strings' bulbs are: a white heart on the
        // facets that face the eye, which flash in turn as a walker passes under them, dimmer by day, the sun's glint.
        // Set here on their material, so that the bridge's own step need not know of it (found by name: none, no harm)
        Transform bridgeBulbs = b.Root.transform.Find("Covered Bridge Ornaments");
        MeshRenderer bridgeBulbsDrawn = bridgeBulbs != null ? bridgeBulbs.GetComponent<MeshRenderer>() : null;
        if (bridgeBulbsDrawn != null && bridgeBulbsDrawn.sharedMaterial != null)
        {
            bridgeBulbsDrawn.sharedMaterial.SetFloat("_Heart", 1f);
            UnityEditor.EditorUtility.SetDirty(bridgeBulbsDrawn.sharedMaterial);
        }
        else Debug.LogWarning("[BWM] Winter Isle lights: no \"Covered Bridge Ornaments\" to draw as bulbs (the bridge's bulbs stay plain glow)");
        if (bulbsCut > 0) Debug.Log("[BWM] Winter Isle lights: " + bulbsCut + " bulbs left out in the mine's cuts and bore");
        Piece stakePiece = b.MeshPiece("Tiny Light Stakes", stakes.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Bare", m => m.SetFloat("_SnowLine", 2f)), false);
        stakePiece.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // the light on the snow, over the island's box
        const int W = 2048;      // (1.35 m a pixel: a lamp's pool is only a few metres across)
        int H = Mathf.CeilToInt(W * (Z1 - Z0) / (X1 - X0));
        var pool = new Vector3[W * H];
        float perX = W / (X1 - X0), perZ = H / (Z1 - Z0);
        // What one bulb (ab zero) or one stretch of string from a to a + ab throws on level ground at p: BwmGlow.hlsl's
        // BwmOneGlow with the normal straight up and the ground's wrap of 0.3
        Vector3 Throw(Vector3 p, Vector3 a, Vector3 ab, float perLength2, float half2, float perRange2, Vector3 light)
        {
            Vector3 to = a + ab * Mathf.Clamp01(Vector3.Dot(p - a, ab) * perLength2) - p;
            float d2 = to.sqrMagnitude, fade = d2 * perRange2;
            if (fade >= 1f) return Vector3.zero;
            float window = 1f - fade * fade;
            float facing = Mathf.Clamp01(to.y / Mathf.Sqrt(Mathf.Max(d2, 1e-4f)) * 0.7f + 0.3f);
            d2 = Mathf.Max(d2, 0.3f);
            return light * (window * window * facing / Mathf.Sqrt(d2 * (d2 + half2)));
        }
        // each strung bulb's pool (narrower than a pixel of the map, so nine points a pixel)
        int reach = Mathf.CeilToInt(GlowBulbRange * perX) + 1, pooledBulbs = 0;
        var glowText = new System.Text.StringBuilder("# the Winter Isle's strung bulbs: x y z r g b (winterwalk/IsleGlow.cs lights what is near them at night)\n");
        for (int strungBulb = 0; strungBulb < strung; strungBulb++)
        {
            var bulb = bulbs[strungBulb];
            glowText.Append(Sdk.F(bulb.at.x)).Append(' ').Append(Sdk.F(bulb.at.y)).Append(' ').Append(Sdk.F(bulb.at.z)).Append(' ')
                .Append(Sdk.F(bulb.color.r)).Append(' ').Append(Sdk.F(bulb.color.g)).Append(' ').Append(Sdk.F(bulb.color.b)).Append('\n');
            float under = heightAt(new Vector2(bulb.at.x, bulb.at.z));
            if (float.IsNaN(under) || bulb.at.y < under || bulb.at.y - under > GlowBulbRange) continue;      // (a bulb on a trestle lights its deck, not the ground far below)
            pooledBulbs++;
            var light = new Vector3(bulb.color.r, bulb.color.g, bulb.color.b) * (GlowBulbPower * GlowMapScale / 9f);
            float px = (bulb.at.x - X0) * perX - 0.5f, pz = (bulb.at.z - Z0) * perZ - 0.5f;
            for (int dz = -reach; dz <= reach; dz++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int ix = Mathf.RoundToInt(px) + dx, iz = Mathf.RoundToInt(pz) + dz;
                    if (ix < 0 || iz < 0 || ix >= W || iz >= H) continue;
                    Vector3 sum = Vector3.zero;
                    for (int sz = -1; sz <= 1; sz++)
                        for (int sx = -1; sx <= 1; sx++)
                            sum += Throw(new Vector3(X0 + (ix + 0.5f + sx / 3f) / perX, under, Z0 + (iz + 0.5f + sz / 3f) / perZ), bulb.at, Vector3.zero, 0f, 0f, 1f / (GlowBulbRange * GlowBulbRange), light);
                    pool[iz * W + ix] += sum;
                }
        }
        System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.glow")), glowText.ToString());
        // ...and every light string's band: the island's own (stations, the bridge) and the puzzles', which their builds
        // list in unity\Land\Strings (not the ones in a lobby group, which are not always there)
        var strings = new List<(Vector3 a, Vector3 c, Vector3 color, int bulbs)>();
        foreach (PuzzleBuilder.GlowStretch own in b.Strings)
            if (own.piece != null && own.piece.transform.parent == b.Root.transform) strings.Add((own.a, own.b, new Vector3(own.color.r, own.color.g, own.color.b), own.bulbs));
        int ownStrings = strings.Count, stringFiles = 0;
        if (System.IO.Directory.Exists(Cli.StringsDir))
            foreach (string file in System.IO.Directory.GetFiles(Cli.StringsDir, "*.strings"))
            {
                // (not the summit's restaurants', whichever stand there, SummitTerrace.cs: their strings hang over their terraces'
                // own decks, not over the island's ground, and the island's pack is to be the same for every choice)
                if (System.IO.Path.GetFileNameWithoutExtension(file) == SummitTerrace.Pizzeria || System.IO.Path.GetFileNameWithoutExtension(file) == SummitTerrace.Carreta) continue;
                if (System.IO.Path.GetFileNameWithoutExtension(file) == b.Root.name) continue;
                stringFiles++;
                foreach (string line in System.IO.File.ReadAllLines(file))
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    string[] f = line.Split(' ');
                    if (f.Length < 11 || f[10] != "0") continue;
                    var v = new float[9];
                    bool good = int.TryParse(f[9], out int count);
                    for (int k = 0; k < 9 && good; k++) good = float.TryParse(f[k], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v[k]);
                    if (good) strings.Add((new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], v[5]), new Vector3(v[6], v[7], v[8]), count));
                }
            }
        int pooledStrings = 0;
        foreach (var str in strings)
        {
            Vector3 ab = str.c - str.a;
            float length2 = ab.sqrMagnitude;
            if (length2 < 1e-4f) { ab = Vector3.zero; length2 = 0f; }
            Vector3 light = str.color * (GlowFairyPower * str.bulbs * GlowMapScale);
            int ix0 = Mathf.FloorToInt((Mathf.Min(str.a.x, str.c.x) - GlowStringRange - X0) * perX), ix1 = Mathf.CeilToInt((Mathf.Max(str.a.x, str.c.x) + GlowStringRange - X0) * perX);
            int iz0 = Mathf.FloorToInt((Mathf.Min(str.a.z, str.c.z) - GlowStringRange - Z0) * perZ), iz1 = Mathf.CeilToInt((Mathf.Max(str.a.z, str.c.z) + GlowStringRange - Z0) * perZ);
            bool any = false;
            for (int iz = Mathf.Max(0, iz0); iz <= Mathf.Min(H - 1, iz1); iz++)
                for (int ix = Mathf.Max(0, ix0); ix <= Mathf.Min(W - 1, ix1); ix++)
                {
                    float wx = X0 + (ix + 0.5f) / perX, wz = Z0 + (iz + 0.5f) / perZ, wy = heightAt(new Vector2(wx, wz));
                    if (float.IsNaN(wy)) continue;
                    Vector3 lit = Throw(new Vector3(wx, wy, wz), str.a, ab, length2 > 0f ? 1f / length2 : 0f, length2 * 0.25f, 1f / (GlowStringRange * GlowStringRange), light);
                    if (lit.x + lit.y + lit.z <= 0f) continue;
                    pool[iz * W + ix] += lit;
                    any = true;
                }
            if (any) pooledStrings++;
        }
        Debug.Log("[BWM] Winter Isle light strings: " + strings.Count + " stretches (" + ownStrings + " the island's own, the rest from " + stringFiles + " puzzles' lists), " + pooledStrings + " of them with light on the island's ground");
        // ...and each lamp's, in the map's alpha (the ground's shader gives it the lamps' colour, and shows it only
        // where a lamp is too far from the camera to be lit for real): as tight as a real lamp's light on level snow,
        // which is a third of its brightest 3 m out and nearly nothing at 6 m, so the dark lies between the lamps
        // (not one hung high over the ground, or under it)
        float lampSigma = 2.2f * perX;
        int lampReach = Mathf.CeilToInt(lampSigma * 3f), pooled = 0;
        var lampPool = new float[W * H];
        foreach (var lamp in Lamps)
        {
            if (!lamp.seen) continue;
            float under = heightAt(new Vector2(lamp.at.x, lamp.at.z));
            if (float.IsNaN(under) || lamp.at.y < under || lamp.at.y - under > 6f) continue;
            pooled++;
            float px = (lamp.at.x - X0) * perX - 0.5f, pz = (lamp.at.z - Z0) * perZ - 0.5f;
            for (int dz = -lampReach; dz <= lampReach; dz++)
                for (int dx = -lampReach; dx <= lampReach; dx++)
                {
                    int ix = Mathf.RoundToInt(px) + dx, iz = Mathf.RoundToInt(pz) + dz;
                    if (ix < 0 || iz < 0 || ix >= W || iz >= H) continue;
                    float ddx = ix - px, ddz = iz - pz;
                    lampPool[iz * W + ix] += Mathf.Exp(-(ddx * ddx + ddz * ddz) / (2f * lampSigma * lampSigma)) * lamp.power;
                }
        }
        var lampText = new System.Text.StringBuilder("# the Winter Isle's lamps: x y z power (winterwalk/IsleLamps.cs sets real lights on the nearest at night)\n");
        foreach (var lamp in Lamps)
            lampText.Append(Sdk.F(lamp.at.x)).Append(' ').Append(Sdk.F(lamp.at.y)).Append(' ').Append(Sdk.F(lamp.at.z)).Append(' ').Append(Sdk.F(lamp.power)).Append('\n');
        System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.lamps")), lampText.ToString());
        Debug.Log("[BWM] Winter Isle lamps: " + Lamps.Count + " (" + pooled + " with a pool of light on the snow), written to WinterIsle.lamps");

        var texture = new Texture2D(W, H, TextureFormat.RGBA32, false);
        var pixels = new Color[W * H];
        for (int k = 0; k < pixels.Length; k++)
        {
            pixels[k] = new Color(Mathf.Min(1f, pool[k].x), Mathf.Min(1f, pool[k].y), Mathf.Min(1f, pool[k].z)).gamma;
            pixels[k].a = Mathf.Min(1f, lampPool[k]);
        }
        texture.SetPixels(pixels);
        texture.Apply();
        const string poolPath = "Assets/Puzzles/WinterIsle/LightPools.png";
        System.IO.File.WriteAllBytes(poolPath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        UnityEditor.AssetDatabase.ImportAsset(poolPath, UnityEditor.ImportAssetOptions.ForceUpdate);
        var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(poolPath);
        importer.wrapMode = TextureWrapMode.Clamp; importer.sRGBTexture = true; importer.mipmapEnabled = true; importer.maxTextureSize = 2048;
        importer.alphaSource = UnityEditor.TextureImporterAlphaSource.FromInput; importer.alphaIsTransparency = false;
        importer.npotScale = UnityEditor.TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
        ground.SetTexture("_GlowMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(poolPath));
        ground.SetVector("_GlowBox", new Vector4(X0, Z0, 1f / (X1 - X0), 1f / (Z1 - Z0)));
        UnityEditor.EditorUtility.SetDirty(ground);
        Debug.Log("[BWM] Winter Isle tiny lights: " + onMountain + " on the mountain's spiral, " + onPistes + " along the ski runs and the cat track, " + onRail + " along the railway (written to WinterIsle.glow); " + pooledBulbs + " with a pool on the snow, baked into a " + W + " x " + H + " map");
    }

    // ---- trial builds of the ground alone (release S, 2026-11-29) ----
    // With the environment variable BWM_ISLE_KNOBS naming a JSON file of KnobFile, the build takes the knobs from it,
    // shapes and levels the ground (steps 0 to 3d: no railway, nothing built), writes the height grid to 'landOut' (the
    // .land format: x0 z0 cell nx nz, then heights row by row, NaN off the land), logs the land's area and stops. Run it
    // with -NoExport -NoPreview and put the island's scene back afterwards (git checkout): nothing else is touched.
    [System.Serializable]
    class KnobFile
    {
        public float x0, x1, z0, z1, peakX, peakZ, peakHeight, steepRadius, skiRadius, skiBearing, skiHalfWidth, rimInset, rimWobble, rimFreq, falloffCap;      // 0: keep the island's own
        public float[] ovals;                 // centre x, centre z, radius x, radius z for each oval
        public float[] sites;                 // x, z, radius for each puzzle site: these replace the other puzzles' sites
        public bool dropFormerSites;          // the old sites that guard the coast's line (FormerSites) left out
        public string landOut;
    }
    static string trialOut;
    static bool dropFormerSites = true;      // (since release S: the old sites guarded a coast that has gone)

    static void LoadKnobs(PuzzleBuilder b)
    {
        trialOut = null;
        string file = System.Environment.GetEnvironmentVariable("BWM_ISLE_KNOBS");
        if (string.IsNullOrEmpty(file) || !System.IO.File.Exists(file)) return;
        var k = JsonUtility.FromJson<KnobFile>(System.IO.File.ReadAllText(file));
        if (k.x0 != 0f) X0 = k.x0;
        if (k.x1 != 0f) X1 = k.x1;
        if (k.z0 != 0f) Z0 = k.z0;
        if (k.z1 != 0f) Z1 = k.z1;
        if (k.peakX != 0f || k.peakZ != 0f) Peak = new Vector2(k.peakX, k.peakZ);
        if (k.peakHeight != 0f) PeakHeight = k.peakHeight;
        if (k.steepRadius != 0f) SteepRadius = k.steepRadius;
        if (k.skiRadius != 0f) SkiRadius = k.skiRadius;
        if (k.skiBearing != 0f) SkiBearing = k.skiBearing;
        if (k.skiHalfWidth != 0f) SkiHalfWidth = k.skiHalfWidth;
        if (k.rimInset != 0f) RimInset = k.rimInset;
        if (k.rimWobble != 0f) RimWobble = k.rimWobble;
        if (k.rimFreq != 0f) RimFreq = k.rimFreq;
        if (k.falloffCap != 0f) FalloffCap = k.falloffCap;
        skiTable = null;
        if (k.ovals != null && k.ovals.Length >= 4)
        {
            Ovals = new (Vector2, Vector2)[k.ovals.Length / 4];
            for (int i = 0; i < Ovals.Length; i++) Ovals[i] = (new Vector2(k.ovals[i * 4], k.ovals[i * 4 + 1]), new Vector2(k.ovals[i * 4 + 2], k.ovals[i * 4 + 3]));
        }
        if (k.sites != null && k.sites.Length >= 3)
        {
            b.OtherSites.Clear();
            for (int i = 0; i + 2 < k.sites.Length; i += 3) b.OtherSites.Add(new Vector3(k.sites[i], k.sites[i + 1], k.sites[i + 2]));
        }
        dropFormerSites = k.dropFormerSites;
        trialOut = string.IsNullOrEmpty(k.landOut) ? null : k.landOut;
        Debug.Log("[BWM] Winter Isle knobs from " + file + ": box " + X0 + ".." + X1 + " x " + Z0 + ".." + Z1 + ", peak " + Peak + " " + PeakHeight + " m, steep radius " + SteepRadius + ", ski face " + SkiRadius + " at " + SkiBearing + " +- " + SkiHalfWidth
            + ", " + Ovals.Length + " ovals, " + b.OtherSites.Count + " sites" + (trialOut != null ? "; the ground alone, to " + trialOut : ""));
    }

    // Grooms the three runs in the height grid (steps 2b and 3b3; the user, 2026-12-12: "Smooth all three runs"). The
    // mountain's shape left humps on the runs, up to 4.6 m high (three of about 3 m at 43 degrees between Downhill's second
    // and third rows), and drops of 50 to 57 degrees: the old handling popped a skier over a hump, the riding model of
    // 2026-12-12 adds no energy, and its skiers stalled in front of them. Each run is walked in strips 2 m apart across it,
    // from where the forest runs begin (GroomFrom) to above the finish; along each strip the ground may not rise and may not
    // fall faster than 'pitch' degrees. A pass down a strip cuts each hump to the hollow before it and fills a steep step's
    // foot; a pass up it fills each hollow to the hump after it and cuts the step's top; their mean keeps both rules (each
    // of them does), so a run is cut and filled about equally. Beyond a run's edge the ground takes the change at the edge,
    // easing off over GroomEdge (a bank), and the change fades in and out over GroomFade at the ends. The runs are groomed
    // one after another, the middle one first, each point by the run whose middle it is nearest (in half-widths; a side run
    // hands its ground over to the middle one as it joins it). Several passes, since the strips are finer than the 3 m grid,
    // whose own slopes between its points (mixed with the face's cross slope) broke the rules where one pass had kept them.
    // 'hold' (0 or 1, or null) keeps ground as it is (the levelled sites' flats), and a strip starts again where it leaves
    // such ground. What went wrong on the way is in the comments below and in CLAUDE.md ("The engineering pass of
    // 2026-12-12"); Z:\Temp\claude\BigWalkMods\groom\runcheck.py checks a .land grid's runs (with BWM_ISLE_STAGES, each step's).
    //
    // Across (2026-12-17). The strips smoothed each run along its length and left it as it lay across: between Downhill's
    // second and third rows the middle run was the crest of a ridge, level for 8 m and falling 30 to 45 degrees to either
    // side inside its own width (the row's outside lanes lay 5 m under its middle one, and a test skier steering for the
    // lit gates got down one run in five; found when the user asked whether the slopes' puzzles can be finished). So
    // before the strips are walked, each station across a run is held to GroomCross degrees from edge to edge: the mean
    // of the highest such profile under the ground and the lowest over it, which cuts a crest and fills its flanks about
    // equally (and tilts a side slope less). The strips' own rule comes after it in each pass, so it is the one that
    // holds exactly; the banks beyond the edges take the edges' change as before.
    static void GroomRuns(float[] height, int count, int nx, int nz, System.Func<Vector2, float> hold, int passes, float pitch, string when)
    {
        int row = nx + 1;
        float tanMax = Mathf.Tan(pitch * Mathf.Deg2Rad), tanCross = Mathf.Tan(GroomCross * Mathf.Deg2Rad);
        const float stepAlong = 1.5f, stepAcross = 2f;
        float groomFrom = GroomFrom, groomTo = SkiRadius - 140f;      // (the finish arch stands at SkiRadius - 110)
        float GridH(Vector2 q)
        {
            float fi = (q.x - X0) / Cell, fj = (q.y - Z0) / Cell;
            int gi = Mathf.FloorToInt(fi), gj = Mathf.FloorToInt(fj);
            if (gi < 0 || gj < 0 || gi >= nx || gj >= nz) return float.NaN;
            float gu = fi - gi, gv = fj - gj; int gk = gj * row + gi;
            return Mathf.Lerp(Mathf.Lerp(height[gk], height[gk + 1], gu), Mathf.Lerp(height[gk + row], height[gk + row + 1], gu), gv);
        }
        Vector2 RunPoint(int run, float along, float across)
        {
            float angle = SkiBearing - (RunOffset(run, along) + across / along);
            return Peak + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * along;
        }
        int nAlong = Mathf.FloorToInt((groomTo - groomFrom) / stepAlong) + 1;
        var before = (float[])height.Clone();
        var H = new float[nAlong]; var F = new float[nAlong]; var B = new float[nAlong];
        var Held = new bool[nAlong];
        int climbed = 0;
        // Across: at each station down a run, the ground GroomCrossHalf either side of its middle (or to its edges, if
        // nearer) along the line square to the way the run goes there, held to GroomCross; beyond that the ground takes the
        // change at the last sample, easing off over GroomCrossEase. (Square to the run, not along the strips' own
        // 'across', which is a circle about the peak: a run swings up to 30 degrees off the line from the peak, and held
        // level along such a line on a 32 degree pitch its ground was twisted to 20 degrees across: Slalom's rows, where a
        // test rider then drifted 2 m off every lane.) Each point takes it by the same shares between the runs as below.
        void LevelAcross(int run)
        {
            int nMax = Mathf.CeilToInt((GroomCrossHalf + GroomCrossEase) / stepAcross) + 1, wide = 2 * nMax + 1;
            var centre = new Vector2[nAlong]; var way = new Vector2[nAlong]; var change = new float[nAlong * wide];
            var h = new float[wide];
            for (int s = 0; s < nAlong; s++)
            {
                float along = groomFrom + s * stepAlong;
                centre[s] = RunPoint(run, along, 0f);
                way[s] = (RunPoint(run, along + 3f, 0f) - RunPoint(run, along - 3f, 0f)).normalized;
                var side = new Vector2(way[s].y, -way[s].x);
                float fade = Smooth((along - GroomCrossFrom(run)) / GroomFade) * Smooth((GroomCrossTo(run) - along) / GroomFade)
                    * Smooth((along - groomFrom) / GroomFade) * Smooth((groomTo - along) / GroomFade);
                if (fade <= 0f) continue;
                int reach = Mathf.FloorToInt(Mathf.Min(RunHalf(run, along), GroomCrossHalf) / stepAcross);
                bool all = true;
                for (int i = -reach; i <= reach && all; i++) { h[i + nMax] = GridH(centre[s] + side * (i * stepAcross)); all = !float.IsNaN(h[i + nMax]); }
                if (!all) continue;
                for (int i = -reach; i <= reach; i++)
                {
                    if (hold != null && hold(centre[s] + side * (i * stepAcross)) >= 0.99f) continue;
                    float under = float.MaxValue, over = float.MinValue;
                    for (int j = -reach; j <= reach; j++)
                    {
                        float away = Mathf.Abs(i - j) * stepAcross * tanCross;
                        under = Mathf.Min(under, h[j + nMax] + away);
                        over = Mathf.Max(over, h[j + nMax] - away);
                    }
                    change[s * wide + i + nMax] = ((under + over) * 0.5f - h[i + nMax]) * fade;
                }
                for (int sgn = -1; sgn <= 1; sgn += 2)
                    for (int i = reach + 1; i <= nMax; i++)
                        change[s * wide + sgn * i + nMax] = change[s * wide + sgn * reach + nMax] * (1f - Smooth((i - reach) * stepAcross / GroomCrossEase));
            }
            float Nearness(int r, float along, float off)
            {
                float n = Mathf.Abs((off - RunOffset(r, along)) * along) / Mathf.Max(1f, RunHalf(r, along));
                if (r == 1) return n;
                Vector2 mine = RunPoint(r, along, 0f), middle = RunPoint(1, along, 0f);
                return n + 1f - Smooth((mine - middle).magnitude / Mathf.Max(1f, RunHalf(1, along)));
            }
            float reachAll = GroomCrossHalf + GroomCrossEase + 4f;
            for (int k = 0; k < count; k++)
            {
                if (float.IsNaN(height[k])) continue;
                Vector2 p = new Vector2(X0 + (k % row) * Cell, Z0 + (k / row) * Cell), d = p - Peak;
                float along = d.magnitude;
                if (along < groomFrom - 30f || along > groomTo + 30f) continue;
                // the station whose square line passes through this point
                float fs = Mathf.Clamp((along - groomFrom) / stepAlong, 0f, nAlong - 1.001f);
                if ((p - centre[Mathf.RoundToInt(fs)]).sqrMagnitude > 4f * reachAll * reachAll) continue;
                Vector2 c = default, v = default;
                for (int it = 0; it < 4; it++)
                {
                    int s0 = Mathf.Min(Mathf.FloorToInt(fs), nAlong - 2); float u = fs - s0;
                    c = Vector2.Lerp(centre[s0], centre[s0 + 1], u); v = Vector2.Lerp(way[s0], way[s0 + 1], u).normalized;
                    if (it < 3) fs = Mathf.Clamp(fs + Vector2.Dot(p - c, v) / Mathf.Max(0.5f, (centre[s0 + 1] - centre[s0]).magnitude), 0f, nAlong - 1.001f);
                }
                if (Mathf.Abs(Vector2.Dot(p - c, v)) > 2f) continue;      // (beyond the run's ends)
                float fi = Vector2.Dot(p - c, new Vector2(v.y, -v.x)) / stepAcross + nMax;
                int i0 = Mathf.FloorToInt(fi), sA = Mathf.Min(Mathf.FloorToInt(fs), nAlong - 2);
                if (i0 < 0 || i0 >= wide - 1) continue;
                float ua = fs - sA, uc = fi - i0;
                float dd = Mathf.Lerp(Mathf.Lerp(change[sA * wide + i0], change[(sA + 1) * wide + i0], ua), Mathf.Lerp(change[sA * wide + i0 + 1], change[(sA + 1) * wide + i0 + 1], ua), uc);
                if (Mathf.Abs(dd) < 0.005f) continue;
                float off = Mathf.DeltaAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, SkiBearing * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                float w = hold != null ? 1f - hold(p) : 1f, nearness = Nearness(run, along, off);
                for (int other = 0; other < 3 && w > 0f; other++)
                    if (other != run) w *= Smooth((Nearness(other, along, off) - nearness) / 0.25f + 0.5f);
                if (w > 0f) height[k] += dd * w;
            }
        }
        for (int pass = 0; pass < passes; pass++)
            foreach (int run in new[] { 1, 0, 2 })
            {
                if (tanCross > 0f) LevelAcross(run);
                float widest = (run == 1 ? 20f : 14f) * 1.55f + 8f;      // RunHalf at its widest
                int nAcross = Mathf.CeilToInt(widest / stepAcross);
                var delta = new float[(2 * nAcross + 1) * nAlong];
                // the ground under every strip, and where it is held
                int nStrips = 2 * nAcross + 1;
                var was = new float[nStrips * nAlong]; var now = new float[nStrips * nAlong];
                var held = new bool[nStrips * nAlong]; var wholeStrip = new bool[nStrips];
                for (int ci = -nAcross; ci <= nAcross; ci++)
                {
                    int at = (ci + nAcross) * nAlong;
                    wholeStrip[ci + nAcross] = true;
                    for (int ai = 0; ai < nAlong; ai++)
                    {
                        Vector2 q = RunPoint(run, groomFrom + ai * stepAlong, ci * stepAcross);
                        was[at + ai] = now[at + ai] = GridH(q);
                        if (float.IsNaN(was[at + ai])) wholeStrip[ci + nAcross] = false;
                        held[at + ai] = hold != null && hold(q) >= 0.99f;
                    }
                }
                for (int ci = -nAcross; ci <= nAcross; ci++)
                {
                    int at = (ci + nAcross) * nAlong;
                    if (!wholeStrip[ci + nAcross]) { for (int ai = 0; ai < nAlong; ai++) delta[at + ai] = float.NaN; continue; }
                    for (int ai = 0; ai < nAlong; ai++) { H[ai] = now[at + ai]; Held[ai] = held[at + ai]; }
                    F[0] = H[0];
                    for (int ai = 1; ai < nAlong; ai++)
                    {
                        F[ai] = Held[ai] || Held[ai - 1] ? H[ai] : Mathf.Clamp(H[ai], F[ai - 1] - tanMax * stepAlong, F[ai - 1]);
                        if (pass == 0 && ci == 0 && was[at + ai] > was[at + ai - 1] + 0.05f) climbed++;
                    }
                    B[nAlong - 1] = H[nAlong - 1];
                    for (int ai = nAlong - 2; ai >= 0; ai--) B[ai] = Held[ai] || Held[ai + 1] ? H[ai] : Mathf.Clamp(H[ai], B[ai + 1], B[ai + 1] + tanMax * stepAlong);
                    for (int ai = 0; ai < nAlong; ai++) delta[at + ai] = (F[ai] + B[ai]) * 0.5f - was[at + ai];
                }
                for (int k = 0; k < count; k++)
                {
                    if (float.IsNaN(height[k])) continue;
                    Vector2 p = new Vector2(X0 + (k % row) * Cell, Z0 + (k / row) * Cell), d = p - Peak;
                    float along = d.magnitude;
                    if (along < groomFrom || along > groomTo) continue;
                    float off = Mathf.DeltaAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, SkiBearing * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    float across = (off - RunOffset(run, along)) * along, half = RunHalf(run, along);
                    float w = 1f - Smooth((Mathf.Abs(across) - half) / GroomEdge);
                    if (w <= 0f) continue;
                    // (each point is groomed by the run whose middle it is nearest, in half-widths, easing over a quarter
                    // of one between two: where run 0 joins run 1, run 1's strips lifted run 0's side by up to 7 m and
                    // run 0's own then levelled it into shelves, leaving the ground across Slalom's fourth row at 27
                    // degrees, and every test skier drifted off its middle lane)
                    // A side run hands its ground over to the middle one as it joins it: within the middle run's half-width
                    // of the middle run's middle it counts as further off (where they met with each run grooming its own,
                    // the middle run's 38 degree fill below a 50 degree step left a 2.6 m rise at the seam)
                    float Nearness(int r)
                    {
                        float n = Mathf.Abs((off - RunOffset(r, along)) * along) / Mathf.Max(1f, RunHalf(r, along));
                        if (r == 1) return n;
                        Vector2 mine = RunPoint(r, along, 0f), middle = RunPoint(1, along, 0f);
                        return n + 1f - Smooth((mine - middle).magnitude / Mathf.Max(1f, RunHalf(1, along)));
                    }
                    float nearness = Nearness(run);
                    for (int other = 0; other < 3 && w > 0f; other++)
                        if (other != run) w *= Smooth((Nearness(other) - nearness) / 0.25f + 0.5f);
                    if (w <= 0f) continue;
                    // (beyond the run's edge the bank takes the edge's change, easing off: groomed on their own, the strips
                    // there filled a gully between runs 0 and 1 by 15 m)
                    across = Mathf.Clamp(across, -half, half);
                    w *= Smooth((along - groomFrom) / GroomFade) * Smooth((groomTo - along) / GroomFade) * (hold != null ? 1f - hold(p) : 1f);
                    if (w <= 0f) continue;
                    float fa = (along - groomFrom) / stepAlong, fc = across / stepAcross + nAcross;
                    int ai0 = Mathf.Clamp(Mathf.FloorToInt(fa), 0, nAlong - 2), ci0 = Mathf.FloorToInt(fc);
                    if (ci0 < 0 || ci0 >= 2 * nAcross) continue;
                    float ua = Mathf.Clamp01(fa - ai0), uc = fc - ci0;
                    float dd = Mathf.Lerp(Mathf.Lerp(delta[ci0 * nAlong + ai0], delta[ci0 * nAlong + ai0 + 1], ua), Mathf.Lerp(delta[(ci0 + 1) * nAlong + ai0], delta[(ci0 + 1) * nAlong + ai0 + 1], ua), uc);
                    if (float.IsNaN(dd)) continue;
                    float dh = dd * w;
                    if (Mathf.Abs(dh) >= 0.01f) height[k] += dh;
                }
            }
        int moved = 0; float mostCut = 0f, mostFill = 0f;
        for (int k = 0; k < count; k++)
        {
            if (float.IsNaN(height[k]) || float.IsNaN(before[k])) continue;
            float dh = height[k] - before[k];
            if (Mathf.Abs(dh) < 0.01f) continue;
            moved++; mostCut = Mathf.Min(mostCut, dh); mostFill = Mathf.Max(mostFill, dh);
        }
        Debug.Log("[BWM] Winter Isle: the runs groomed " + when + " (" + Sdk.F(groomFrom) + " to " + Sdk.F(groomTo) + " m from the peak, no rise, at most "
            + Sdk.F(pitch) + " degrees, " + passes + " passes): " + moved + " points moved, cut up to " + Sdk.F(-mostCut) + " m, filled up to "
            + Sdk.F(mostFill) + " m; the runs' middles climbed " + climbed + " times before");
    }

    // For debugging the ground's early steps: with BWM_ISLE_STAGES naming a folder, the height grid is written there as
    // <stage>.land (the trial's .land format) after the runs' grooming, the sites' levelling, the no-walls sweeps, the
    // flats' mending and the crags
    static void DumpStage(string stage, int nx, int nz, int count, float[] height)
    {
        string dir = System.Environment.GetEnvironmentVariable("BWM_ISLE_STAGES");
        if (string.IsNullOrEmpty(dir)) return;
        System.IO.Directory.CreateDirectory(dir);
        using (var w = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(dir, stage + ".land"))))
        {
            w.Write(X0); w.Write(Z0); w.Write(Cell); w.Write(nx); w.Write(nz);
            for (int k = 0; k < count; k++) w.Write(height[k] > 0.2f ? height[k] : float.NaN);
        }
    }

    static void WriteTrial(int nx, int nz, int count, float[] height, PuzzleBuilder b)
    {
        int land = 0;
        using (var w = new System.IO.BinaryWriter(System.IO.File.Create(trialOut)))
        {
            w.Write(X0); w.Write(Z0); w.Write(Cell); w.Write(nx); w.Write(nz);
            for (int k = 0; k < count; k++)
            {
                bool on = height[k] > 0.2f;
                if (on) land++;
                w.Write(on ? height[k] : float.NaN);
            }
        }
        Debug.Log("[BWM] Winter Isle trial: the land is " + Sdk.F(land * Cell * Cell / 1e6f) + " km2 (" + land + " points of " + count + "), written to " + trialOut + "; nothing else was built");
    }

    public override void Build(PuzzleBuilder b)
    {
        LoadKnobs(b);
        Vector3 root = b.Root.transform.position;      // on the sea floor, at the box's centre
        Lamps.Clear();
        int nx = Mathf.RoundToInt((X1 - X0) / Cell), nz = Mathf.RoundToInt((Z1 - Z0) / Cell);
        int row = nx + 1, count = row * (nz + 1);
        Vector2 At(int k) => new Vector2(X0 + (k % row) * Cell, Z0 + (k / row) * Cell);
        int Cell_(Vector2 p) => Mathf.Clamp(Mathf.RoundToInt((p.y - Z0) / Cell), 0, nz) * row + Mathf.Clamp(Mathf.RoundToInt((p.x - X0) / Cell), 0, nx);
        const float diag = 1.41421f;

        // Fills a grid with the distance (in cells) to the nearest cell that starts at 0: two chamfer passes
        void Spread(float[] d, int w, int h)
        {
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float v = d[j * w + i];
                    if (i > 0) v = Mathf.Min(v, d[j * w + i - 1] + 1f);
                    if (j > 0) v = Mathf.Min(v, d[(j - 1) * w + i] + 1f);
                    if (i > 0 && j > 0) v = Mathf.Min(v, d[(j - 1) * w + i - 1] + diag);
                    if (i < w - 1 && j > 0) v = Mathf.Min(v, d[(j - 1) * w + i + 1] + diag);
                    d[j * w + i] = v;
                }
            for (int j = h - 1; j >= 0; j--)
                for (int i = w - 1; i >= 0; i--)
                {
                    float v = d[j * w + i];
                    if (i < w - 1) v = Mathf.Min(v, d[j * w + i + 1] + 1f);
                    if (j < h - 1) v = Mathf.Min(v, d[(j + 1) * w + i] + 1f);
                    if (i < w - 1 && j < h - 1) v = Mathf.Min(v, d[(j + 1) * w + i + 1] + diag);
                    if (i > 0 && j < h - 1) v = Mathf.Min(v, d[(j + 1) * w + i - 1] + diag);
                    d[j * w + i] = v;
                }
        }

        // 0. Granite knolls, kept off the plaza and the puzzle sites
        knolls.Clear();
        var knollRandom = new System.Random(1717);
        // (drawn over the box the island had until release S, and those outside today's box dropped, so a smaller island
        // keeps the knolls, coves and islets of the ground it keeps)
        for (int tries = 0; tries < 1600 && knolls.Count < 170; tries++)
        {
            var at = new Vector2(OldX0 + (float)knollRandom.NextDouble() * (OldX1 - OldX0), OldZ0 + (float)knollRandom.NextDouble() * (OldZ1 - OldZ0));
            float radius = 14f + (float)knollRandom.NextDouble() * 22f, tall = 4f + (float)knollRandom.NextDouble() * 9f;
            if (tries % 2 == 1) { radius *= 0.6f; tall *= 0.7f; }      // half of them smaller: humps and hillocks
            if (at.x < X0 || at.x > X1 || at.y < Z0 || at.y > Z1) continue;
            bool clear = (at - Plaza).magnitude > PlazaRadius + radius + 25f && (at - Lake).magnitude > LakeRadius + radius + 10f;
            foreach (Vector3 site in b.OtherSites)
                if ((at - new Vector2(site.x, site.y)).magnitude < site.z + radius + 15f) clear = false;
            if (clear) knolls.Add((at, radius, tall));
        }

        // 1. Distance from every grid point to the mainland (terrain above about -1 m), over a padded grid
        const int pad = 24;
        int pw = row + 2 * pad, ph = nz + 1 + 2 * pad;
        var toLand = new float[pw * ph];
        for (int j = 0; j < ph; j++)
            for (int i = 0; i < pw; i++)
                toLand[j * pw + i] = b.Ground.At(X0 + (i - pad) * Cell, Z0 + (j - pad) * Cell, out float y) && y > -1f ? 0f : 1e6f;
        Spread(toLand, pw, ph);

        // 2. Heights above sea level, before levelling; and how much of each point is beach.
        //    Near anything that has a place (the plaza, puzzle sites, the lake, the creek, the gorge, the causeway's
        //    landing) the coast keeps its broad line, so none of them is ever cut off by a new inlet.
        float Guard(Vector2 p)
        {
            float g = Mathf.Min((p - Plaza).magnitude - PlazaRadius, (p - Lake).magnitude - LakeRadius);
            g = Mathf.Min(g, Mathf.Min(ToLine(p, Creek, out _), ToLine(p, Gorge)));
            g = Mathf.Min(g, (p - ShorePoint).magnitude - 90f);
            foreach (Vector3 site in b.OtherSites) g = Mathf.Min(g, (p - new Vector2(site.x, site.y)).magnitude - site.z);
            if (!dropFormerSites) foreach (Vector3 s in FormerSites) g = Mathf.Min(g, (p - new Vector2(s.x, s.y)).magnitude - s.z);
            return g;
        }
        var inside = new float[count];
        var offMainland = new float[count];
        for (int k = 0; k < count; k++)
        {
            Vector2 p = At(k);
            float toMainland = toLand[(k / row + pad) * pw + k % row + pad] * Cell - Channel;
            float toEdge = Mathf.Min(Mathf.Min(p.x - X0, X1 - p.x), Mathf.Min(p.y - Z0, Z1 - p.y)) - 10f;
            float shape = float.MinValue;
            foreach (var oval in Ovals)
            {
                Vector2 d = new Vector2((p.x - oval.centre.x) / oval.radius.x, (p.y - oval.centre.y) / oval.radius.y);
                float wobble = 1f + 0.08f * Mathf.Sin(Mathf.Atan2(d.y, d.x) * 3f + oval.centre.x) + 0.05f * Mathf.Sin(Mathf.Atan2(d.y, d.x) * 5f + oval.centre.y);
                shape = Mathf.Max(shape, (wobble - d.magnitude) * Mathf.Min(oval.radius.x, oval.radius.y));
            }
            shape = Mathf.Max(shape, MountainReach(p) + 80f);      // the mountain's own ground
            toEdge = Mathf.Min(toEdge, shape);
            float coves = Mathf.Lerp(CoastBroad(p), CoastFull(p), Smooth((Guard(p) - 30f) / 55f))
                + (Mathf.PerlinNoise(p.x * 0.05f + 6.6f, p.y * 0.05f + 2.4f) - 0.5f) * 14f * (1f - BeachAmount(p));      // rocky shores ragged, beaches smooth
            // ...but where the great mountain comes down to the sea, only the broad line: the mountain fades out by its
            // distance from the water, so every narrow inlet carved its flank into fins and spires
            if (MountainReach(p) > -150f)
            {
                float mountainHere = MountainHeight(p);
                if (mountainHere > 5f) coves = Mathf.Lerp(coves, CoastBroad(p), Smooth(mountainHere / 50f));
            }
            // the coves can push the coast outwards, but never off the grid (the land would end there in a straight
            // cut): the coast stays about 45 m inside it, wavering, with room for the submerged rim
            float toGrid = Mathf.Min(Mathf.Min(p.x - X0, X1 - p.x), Mathf.Min(p.y - Z0, Z1 - p.y));
            // (the west and south edges, which cut the mountain's foot, by the knobs; the north and east as ever)
            float rim = Mathf.Min(Mathf.Min(p.x - X0, p.y - Z0) - RimInset + (Mathf.PerlinNoise(p.x * RimFreq + 5.1f, p.y * RimFreq + 9.4f) - 0.5f) * RimWobble,
                                  Mathf.Min(X1 - p.x, Z1 - p.y) - 45f + (Mathf.PerlinNoise(p.x * 0.013f + 5.1f, p.y * 0.013f + 9.4f) - 0.5f) * 30f);
            inside[k] = Mathf.Min(Mathf.Min(toMainland, toEdge) + coves, rim);
            offMainland[k] = Mathf.Min(toMainland, toGrid - 45f);
        }
        // Coves: three or four round bays bitten out of low coast well away from everything, so the island's outline
        // is not an oval; BeachAmount puts sand round the head of each
        coveList.Clear();
        barList.Clear();
        var coveRandom = new System.Random(808);
        for (int tries = 0; tries < 60000 && coveList.Count < 4; tries++)
        {
            Vector2 drawn = OldAt(coveRandom.Next(OldCount));
            if (drawn.x < X0 || drawn.x > X1 || drawn.y < Z0 || drawn.y > Z1) continue;
            int k = Cell_(drawn);
            if (Mathf.Abs(inside[k]) > 4f || offMainland[k] < 160f) continue;
            Vector2 p = At(k);
            if (Mathf.Min(Mathf.Min(p.x - X0, X1 - p.x), Mathf.Min(p.y - Z0, Z1 - p.y)) < 150f || Guard(p) < 230f || RidgeHeight(p) > 10f) continue;
            bool apart = true;
            foreach (var other in coveList) if ((other.at - p).magnitude < 430f) apart = false;
            if (apart) coveList.Add((p, 85f + (float)coveRandom.NextDouble() * 45f));
        }
        for (int k = 0; k < count; k++)
        {
            Vector2 p = At(k);
            foreach (var cove in coveList)
            {
                Vector2 d = p - cove.at;
                if (d.magnitude > cove.radius * 1.3f) continue;
                float r = cove.radius * (1f + 0.12f * Mathf.Sin(Mathf.Atan2(d.y, d.x) * 3f + cove.at.x) + 0.06f * Mathf.Sin(Mathf.Atan2(d.y, d.x) * 7f + cove.at.y));
                inside[k] = Mathf.Min(inside[k], d.magnitude - r);
            }
        }
        // Islets: a few small rocky ones standing off the coast, clear of the channel and of each other
        var islets = new List<(Vector2 at, float radius)>();
        var isletRandom = new System.Random(4242);
        for (int tries = 0; tries < 20000 && islets.Count < 7; tries++)
        {
            Vector2 drawn = OldAt(isletRandom.Next(OldCount));
            float radius = 10f + (float)isletRandom.NextDouble() * 14f;
            if (drawn.x < X0 || drawn.x > X1 || drawn.y < Z0 || drawn.y > Z1) continue;
            int k = Cell_(drawn);
            if (inside[k] > -48f - radius || inside[k] < -120f || offMainland[k] < 60f + radius) continue;
            Vector2 p = At(k);
            bool apart = true;
            foreach (var other in islets) if ((other.at - p).magnitude < 190f) apart = false;
            if (apart) islets.Add((p, radius));
        }
        // A bar: the islet nearest the shore is joined to it by a low spit of sand (as the base island's two halves are)
        {
            float nearest = float.MaxValue; Vector2 barFrom = Vector2.zero, barTo = Vector2.zero;
            foreach (var islet in islets)
                for (int k = 0; k < count; k++)
                {
                    if (inside[k] < 2f || inside[k] > 8f) continue;
                    float d = (At(k) - islet.at).magnitude;
                    if (d < nearest && d > islet.radius + 35f) { nearest = d; barFrom = islet.at; barTo = At(k); }
                }
            if (nearest < 170f)
            {
                barList.Add((barFrom, barTo + (barTo - barFrom).normalized * 12f));
                for (int k = 0; k < count; k++)
                {
                    Vector2 p = At(k);
                    float d = ToBar(p, barFrom, barTo);
                    if (d < 30f) inside[k] = Mathf.Max(inside[k], 9f + 3f * Mathf.PerlinNoise(p.x * 0.05f, p.y * 0.05f) - d);
                }
            }
        }
        var height = new float[count];
        var beach = new float[count];
        for (int k = 0; k < count; k++)
        {
            Vector2 p = At(k);
            float lift = 0f;
            foreach (var islet in islets)
            {
                Vector2 d = p - islet.at;
                if (d.magnitude > islet.radius * 1.6f + 40f) continue;
                float r = islet.radius * (1f + 0.3f * Mathf.Sin(Mathf.Atan2(d.y, d.x) * 3f + islet.at.x) + 0.15f * Mathf.Sin(Mathf.Atan2(d.y, d.x) * 5f + islet.at.y));
                inside[k] = Mathf.Max(inside[k], r - d.magnitude);
                lift = Mathf.Max(lift, (1.2f + islet.radius * 0.1f) * Smooth((r - d.magnitude) / (r * 0.8f)));      // a low hump for the dressing's granite to stand on
            }
            height[k] = RawHeight(p.x, p.y, inside[k]);
            if (lift > 0f && height[k] > 0f) height[k] += lift;
            beach[k] = lift > 0f ? 0f : BeachAmount(p);
        }

        DumpStage("2-raw", nx, nz, count, height);
        // 2b. The runs are groomed (2026-12-12; the user chose "Smooth all three runs"): see GroomRuns. Once here, before
        //     the sites are levelled (step 3), which then level theirs on the groomed runs as before (with the grooming faded
        //     out round them, a run cut by 3 m met an uncut site's edge as a 3 m rise: the first try), and again after the
        //     no-walls sweeps and the flats' mending (3b3), which erode a run that passes the top of a drop
        GroomRuns(height, count, nx, nz, null, 3, GroomPitch, "before the sites are levelled");
        DumpStage("2b-groomed", nx, nz, count, height);
        // 3. Level the plaza and every puzzle site on the island, each at the height the land has at its centre
        bool rail = trialOut == null && WinterIsleRail.Load();      // the mountain railway's line (tools/railroute.py): benched in 3c (not in a trial of the ground alone)
        if (!rail) Debug.LogWarning("[BWM] Winter Isle: no railway (unity/Land/WinterIsle.rail: run tools\\railroute.py)");
        var sites = new List<Vector2>();
        var flats = new List<(Vector2 at, float radius, float blend)> { (Plaza, PlazaRadius, 16f), (Summit, SummitRadius, 14f), (GondolaBottom, 10f, 9f) };
        flats.Add((PropHuntSpot, PropHuntReach, 14f));      // the warehouse's lobe (PropHuntPuzzle is a scenery pack, which the island does not level as a site), at the summit's level
        var flatPad = new Dictionary<int, float>();      // flat -> the top of its puzzle's pad over the flat's level (PuzzleBuilder.PadTops)
        // the mine's portals: where each tunnel's line meets the mountainside, with a level apron outside
        {
            Vector2 Bearing(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 finish = PisteFinish(out Vector2 finishDir, out float finishHalf);
            // Release S (2026-11-29), the half-size island: six stations round the lowland's crescent, spaced so that no ride
            // from one stop to the next (with the hall under the lower ski face and the Crystal Cavern's halt) takes over 30 s
            // (WinterIsleMine.LegTimes fails the build otherwise). The old island's thirteen were a 792 s round with legs up to
            // 77 s. North-west and the one between the plaza and North stand off the railway (45 m: StationAllowed). The
            // plaza, the lake and the creek from the lake to the south sea lie under 2.6 m, which no tunnel passes under, so
            // the east lowland joins the rest only by the neck between the lake and the north shore: the plaza's station
            // stands in that neck, by the railway's Plaza station (one in the east lowland itself could only be a dead end,
            // and the first build's leg out of it went round the whole island: 2.5 km).
            var wanted = new List<Vector2>
            {
                new Vector2(-882f, -1380f),       // the mine tower's: the south lowland, below the pistes' foot
                new Vector2(-848f, -940f),        // the plaza's, in the neck west of the plaza
                new Vector2(-889f, -1094f),       // beyond the lake
                new Vector2(-1453f, -838f),       // north-west (at -1560, -832 the leg from the cavern's halt swung round to it: 446 m, 31.5 s)
                new Vector2(-1238f, -820f),       // north
                new Vector2(-1082f, -902f),       // between north and the plaza
            };
            bool StationAllowed(Vector2 p)
            {
                if ((p - Plaza).magnitude < PlazaRadius + 16f || (p - Lake).magnitude < LakeRadius + 18f || (p - GondolaBottom).magnitude < 26f || (p - Summit).magnitude < 60f) return false;
                if (MountainHeight(p) > 4f && Piste(p) > 0.05f) return false;
                foreach (Vector3 site in b.OtherSites) if ((p - new Vector2(site.x, site.y)).magnitude < site.z + 18f) return false;
                if (rail && WinterIsleRail.Distance(p, 64f) < 45f) return false;
                if (WinterIsleAirport.Outside(p) < 30f || WinterIsleAirport.StripOutside(p) < 20f) return false;
                // ...and only where its level ground will last: 3b wears a flat that stands by a sea cliff down to a
                // slope (two stations ended on the brink of 50 and 60 m cliffs with their track diving 16 m, and the
                // snow heaped over their sheds stood out over the water), so the sea must be further off than the
                // flat's edge plus a 58 degree fall from its level; and not on a mountainside
                float here = height[Cell_(p)];
                if (!(here > 0.5f)) return false;
                float clear = WinterIsleMine.StationRadius + 6f + here / 1.6f;
                for (int a = 0; a < 16; a++)
                {
                    var dir = new Vector2(Mathf.Cos(a * Mathf.PI / 8f), Mathf.Sin(a * Mathf.PI / 8f));
                    for (int ring = 1; ring <= 3; ring++)
                    {
                        Vector2 q = p + dir * (clear * ring / 3f);
                        if (q.x < X0 || q.x > X1 || q.y < Z0 || q.y > Z1 || !(height[Cell_(q)] > 0.3f)) return false;
                    }
                    Vector2 near = p + dir * 15f;
                    if (Mathf.Abs(height[Cell_(near)] - here) > 10f) return false;
                }
                return true;
            }
            // (the plaza's station faces south: from the one before to the one after, it faced south-east into the lake, and
            // its leg out turned back west round 1 km of the island to cross the creek)
            var facings = new List<Vector2> { Vector2.zero, new Vector2(0f, -1f) };
            WinterIsleMine.PlaceStations(wanted, 0, p => p.x < X0 || p.x > X1 || p.y < Z0 || p.y > Z1 ? float.NaN : height[Cell_(p)], StationAllowed, X0, Z0, X1, Z1, facings);
            if (WinterIsleMine.Stations.Count < wanted.Count) Debug.LogWarning("[BWM] Winter Isle mine: only " + WinterIsleMine.Stations.Count + " of " + wanted.Count + " stations found ground");
        }
        for (int station = 0; station < WinterIsleMine.Stations.Count; station++)
            flats.Add((WinterIsleMine.Stations[station], station == 0 ? WinterIsleMine.TowerStationRadius : WinterIsleMine.StationRadius, 8f));
        foreach (Vector3 site in b.OtherSites)
        {
            var at = new Vector2(site.x, site.y);
            if (at.x < X0 || at.x > X1 || at.y < Z0 || at.y > Z1 || !(height[Cell_(at)] > 0.2f)) continue;      // not on the island
            sites.Add(at);
            // A site on a slope is cut in as a terrace: the blend round its flat widens with the height it has to make
            // up at r + 12 (1.5 m of blend a metre, as the railway's banks), from 10 m on level ground to 36 m, so the
            // banks lie back instead of standing as cliffs. Sites on level ground keep the 10 m blend.
            float centre = Mathf.Round(height[Cell_(at)] * 2f) / 2f, drop = 0f;
            for (int a = 0; a < 24; a++)
            {
                Vector2 q = at + new Vector2(Mathf.Cos(a * Mathf.PI / 12f), Mathf.Sin(a * Mathf.PI / 12f)) * (site.z + 12f);
                if (q.x < X0 || q.x > X1 || q.y < Z0 || q.y > Z1) continue;
                float hq = height[Cell_(q)];
                if (hq > 0f) drop = Mathf.Max(drop, Mathf.Abs(hq - centre));
            }
            flats.Add((at, site.z + 2f, Mathf.Clamp(drop * 1.5f, 10f, 36f)));
            if (b.PadTops.TryGetValue(at, out float padTop)) flatPad[flats.Count - 1] = padTop;
        }
        if (rail) flats.Add((WinterIsleRail.TowerSpot(out _), 8f, 6f));      // the train tower's ground, beside the Plaza Halt
        var level = new float[flats.Count];
        for (int f = 0; f < flats.Count; f++) level[f] = Mathf.Round(height[Cell_(flats[f].at)] * 2f) / 2f;
        // a flat whose middle is on the summit's (Summit Shot, the pizzeria, disc golf, the Lookouts' post) is the summit's level
        for (int f = 2; f < flats.Count; f++) if ((flats[f].at - Summit).magnitude < SummitRadius || (flats[f].at - PropHuntSpot).magnitude < PropHuntReach) level[f] = level[1];      // (and the warehouse's lobe)
        for (int k = 0; k < count; k++)
        {
            if (!(height[k] > 0f)) continue;
            Vector2 p = At(k);
            for (int f = 0; f < flats.Count; f++)
            {
                float d = (p - flats[f].at).magnitude;
                if (d < flats[f].radius + flats[f].blend) height[k] = Mathf.Lerp(level[f], height[k], Smooth((d - flats[f].radius) / flats[f].blend));
            }
            float airport = WinterIsleAirport.Outside(p);      // the airport's runway and apron
            if (airport < WinterIsleAirport.Blend) height[k] = Mathf.Lerp(WinterIsleAirport.Level, height[k], Smooth(airport / WinterIsleAirport.Blend));
        }
        DumpStage("3-levelled", nx, nz, count, height);
        var preWall = (float[])height.Clone();      // (the ground as levelled, for 3b2)
        // 3b. No walls: nowhere is the ground steeper than about 58 degrees (the sea counting as height 0). Two sweeps
        //     each way of "no higher than a neighbour plus a step" erode any sheer drop, inland or at the shore,
        //     into a steep slope, whatever made it
        {
            float step = 1.6f * Cell, stepDiag = step * 1.41421f;
            int walled = 0;
            void Limit(int k, int n, float s)
            {
                float hn = float.IsNaN(height[n]) ? 0f : height[n];
                if (height[k] > hn + s) { height[k] = hn + s; walled++; }
            }
            for (int pass = 0; pass < 2; pass++)
            {
                for (int j = 0; j <= nz; j++)
                    for (int i = 0; i <= nx; i++)
                    {
                        int k = j * row + i;
                        if (float.IsNaN(height[k])) continue;
                        if (i > 0) Limit(k, k - 1, step);
                        if (j > 0) { Limit(k, k - row, step); if (i > 0) Limit(k, k - row - 1, stepDiag); if (i < nx) Limit(k, k - row + 1, stepDiag); }
                    }
                for (int j = nz; j >= 0; j--)
                    for (int i = nx; i >= 0; i--)
                    {
                        int k = j * row + i;
                        if (float.IsNaN(height[k])) continue;
                        if (i < nx) Limit(k, k + 1, step);
                        if (j < nz) { Limit(k, k + row, step); if (i < nx) Limit(k, k + row + 1, stepDiag); if (i > 0) Limit(k, k + row - 1, stepDiag); }
                    }
            }
            Debug.Log("[BWM] Winter Isle: " + walled + " lowerings to take sheer drops back to 58 degrees");
        }
        DumpStage("3b-walls", nx, nz, count, height);
        // 3b2. Flats stay flat (2026-11-29). On the half-size island the mountain's top is steep, and with a wall under its
        //      south side (a cirque's) the sweeps above took the summit's flat back by 30 m across its width, so it was a slope
        //      (and until the peak was moved inland the coast's falloff had lowered the summit to 431 m with the ski face's crest
        //      90 m above it beside it: see FalloffCap). Every flat the sweeps cut into is put back at its level, and the ground
        //      round it filled up to a 58 degree slope from its edge wherever the sweeps left it lower: a shoulder, not a gouge.
        //      Filling never makes anything steeper than the sweeps allow. (Cells of fother flat at fother level are left.)
        {
            int flatsMended = 0, flatFilled = 0;
            for (int f = 0; f < flats.Count; f++)
            {
                var (fat, fr, fb) = flats[f];
                int fci = Mathf.RoundToInt((fat.x - X0) / Cell), fcj = Mathf.RoundToInt((fat.y - Z0) / Cell);
                int inner = Mathf.CeilToInt(fr / Cell);
                bool wasCut = false;
                for (int fdj = -inner; fdj <= inner && !wasCut; fdj++)
                    for (int fdi = -inner; fdi <= inner; fdi++)
                    {
                        int fi2 = fci + fdi, fj2 = fcj + fdj;
                        if (fi2 < 0 || fj2 < 0 || fi2 > nx || fj2 > nz) continue;
                        int fk = fj2 * row + fi2;
                        if (!float.IsNaN(height[fk]) && height[fk] < preWall[fk] - 0.05f && (At(fk) - fat).magnitude <= fr) { wasCut = true; break; }
                    }
                if (!wasCut) continue;
                flatsMended++;
                float flatTop = level[f];
                int freach = Mathf.CeilToInt(Mathf.Min(fr + flatTop / 1.6f, fr + 40f) / Cell);      // (a touch-up: with no limit, a 600 m plateau's cone raised half the mountain by 20 to 170 m)
                for (int fdj = -freach; fdj <= freach; fdj++)
                    for (int fdi = -freach; fdi <= freach; fdi++)
                    {
                        int fi2 = fci + fdi, fj2 = fcj + fdj;
                        if (fi2 < 0 || fj2 < 0 || fi2 > nx || fj2 > nz) continue;
                        int fk = fj2 * row + fi2;
                        if (float.IsNaN(height[fk])) continue;
                        Vector2 fq = At(fk);
                        float fcone = flatTop - 1.6f * Mathf.Max(0f, (fq - fat).magnitude - fr);
                        if (fcone <= height[fk] + 0.01f) continue;
                        bool fother = false;
                        for (int fg = 0; fg < flats.Count && !fother; fg++)
                            if (fg != f && Mathf.Abs(level[fg] - flatTop) > 0.5f && (fq - flats[fg].at).magnitude < flats[fg].radius + flats[fg].blend) fother = true;
                        if (fother) continue;
                        height[fk] = fcone; flatFilled++;
                    }
            }
            Debug.Log("[BWM] Winter Isle: " + flatsMended + " flats the sweeps cut into put back (the summit's at " + Sdk.F(level[1]) + " m), " + flatFilled + " points round them filled up to 58 degrees from their edges");
        }
        // 3b3. The runs groomed again: the no-walls sweeps lower a run where it passes the top of a drop (run 2 under its
        //      start, by up to 23 m at its edge), and left a step of 2.7 m in it. Levelled flats are held, and a strip starts
        //      again where it leaves one; the pitch allowed is GroomPitchAfter (45): at 38 a pass down from the level of
        //      Slalom's start clearing filled the run's side below it by 6 m for a hundred metres (the run there is 34
        //      degrees, so a fill at 38 dies out by a tenth of a metre a metre), and skipping the clearing's blend left
        //      its terrace's edge standing in the run at over 45 degrees
        GroomRuns(height, count, nx, nz, q =>
        {
            // (a flat itself is held; its bank is not: where Slalom's start clearing's bank reached into run 0 it dropped
            // at over 45 degrees for 18 m, held in part 6 m were left)
            for (int f = 0; f < flats.Count; f++) if ((q - flats[f].at).magnitude < flats[f].radius + 1f) return 1f;
            return 0f;
        }, 4, GroomPitchAfter, "after the sites' levelling and the no-walls sweeps");
        DumpStage("3b2-mended", nx, nz, count, height);
        float Slope(int k)      // steepest rise to a neighbour, as a gradient (1 = 45 degrees)
        {
            int i = k % row, j = k / row;
            float s = 0f, y = height[k];
            if (i > 0 && !float.IsNaN(height[k - 1])) s = Mathf.Max(s, Mathf.Abs(height[k - 1] - y));
            if (i < nx && !float.IsNaN(height[k + 1])) s = Mathf.Max(s, Mathf.Abs(height[k + 1] - y));
            if (j > 0 && !float.IsNaN(height[k - row])) s = Mathf.Max(s, Mathf.Abs(height[k - row] - y));
            if (j < nz && !float.IsNaN(height[k + row])) s = Mathf.Max(s, Mathf.Abs(height[k + row] - y));
            return s / Cell;
        }

        // 3a. Crags: where the ground is steep it is rock, so break it into facets and ledges instead of the smooth
        //     sweep the grid gives (the plaza, the puzzle sites and gentle ground are left alone)
        {
            var craggy = new float[count];
            // (not on the groomed runs: a crag 3 m high stood in Downhill's run beside its third row of gates, and skiers were
            // popped over the lumps; the clipping check of 2026-12-11)
            for (int k = 0; k < count; k++) craggy[k] = float.IsNaN(height[k]) ? 0f : Smooth((Slope(k) - 0.75f) / 0.5f) * (1f - Groomed(At(k)));
            for (int k = 0; k < count; k++)
            {
                if (craggy[k] <= 0f || height[k] < 1f) continue;
                Vector2 p = At(k);
                float facets = (Ridged(p.x * 0.11f + 4.4f, p.y * 0.11f + 9.1f) - 0.4f) * 2.6f + (Mathf.PerlinNoise(p.x * 0.31f + 2.2f, p.y * 0.31f + 6.6f) - 0.5f) * 1.4f;
                height[k] += facets * craggy[k] * 0.35f;
            }
            // facets: steep ground is broken into planar faces some 24 m across, each the plane the slope has at its
            // middle, so that neighbouring faces meet at creases and steps: buttresses and slabs, not smooth noise
            // (one face in four is laid back into a ledge that holds snow)
            var preFacet = (float[])height.Clone();
            float SampleH(Vector2 q)
            {
                float fx = Mathf.Clamp((q.x - X0) / Cell, 0f, nx - 0.001f), fz = Mathf.Clamp((q.y - Z0) / Cell, 0f, nz - 0.001f);
                int i0 = (int)fx, j0 = (int)fz, k0 = j0 * row + i0;
                float tx = fx - i0, tz = fz - j0;
                float a0 = preFacet[k0], a1 = preFacet[k0 + 1], a2 = preFacet[k0 + row], a3 = preFacet[k0 + row + 1];
                if (float.IsNaN(a0) || float.IsNaN(a1) || float.IsNaN(a2) || float.IsNaN(a3)) return preFacet[Cell_(q)];
                return Mathf.Lerp(Mathf.Lerp(a0, a1, tx), Mathf.Lerp(a2, a3, tx), tz);
            }
            const float FacetCell = 36f;
            var planes = new Dictionary<long, (Vector2 at, float h, Vector2 grad)>();
            (Vector2 at, float h, Vector2 grad) Plane(int ci, int cj)
            {
                long key = ((long)ci << 32) ^ (uint)cj;
                if (planes.TryGetValue(key, out var pl)) return pl;
                float jx = Mathf.PerlinNoise(ci * 0.71f + 3.3f, cj * 0.71f + 9.1f), jz = Mathf.PerlinNoise(ci * 0.71f + 17.7f, cj * 0.71f + 1.9f);
                var facetAt = new Vector2((ci + 0.05f + 0.9f * jx) * FacetCell, (cj + 0.05f + 0.9f * jz) * FacetCell);
                float hc = SampleH(facetAt);
                var grad = new Vector2(SampleH(facetAt + Vector2.right * 9f) - SampleH(facetAt - Vector2.right * 9f), SampleH(facetAt + Vector2.up * 9f) - SampleH(facetAt - Vector2.up * 9f)) / 18f;
                // (no faces laid back into ledges: every ledge's snow cap read as the same scallop stamped across the face;
                // the snow shader draws broken ledges of snow instead)
                pl = (facetAt, hc, grad);
                planes[key] = pl;
                return pl;
            }
            int faceted = 0;
            for (int k = 0; k < count; k++)
            {
                if (craggy[k] <= 0f || height[k] < 3f) continue;
                Vector2 p = At(k);
                if ((p - Summit).magnitude < SummitRadius + 30f) continue;
                float byShore = Smooth((inside[k] - 25f) / 45f);      // none at the sea's edge: there a plane fitted to the cliff top stood out as a row of teeth
                if (byShore <= 0f) continue;
                int ci = Mathf.FloorToInt(p.x / FacetCell), cj = Mathf.FloorToInt(p.y / FacetCell);
                float nearestD = float.MaxValue, secondD = float.MaxValue; (Vector2 at, float h, Vector2 grad) nearest = default, second = default;
                for (int oj = -1; oj <= 1; oj++)
                    for (int oi = -1; oi <= 1; oi++)
                    {
                        var facet = Plane(ci + oi, cj + oj);
                        float dd = (facet.at - p).sqrMagnitude;
                        if (dd < nearestD) { secondD = nearestD; second = nearest; nearestD = dd; nearest = facet; }
                        else if (dd < secondD) { secondD = dd; second = facet; }
                    }
                // where two faces meet, a short steep blend instead of a sheer step (sheer steps ran down a face in flutes)
                float planeH = nearest.h + Vector2.Dot(nearest.grad, p - nearest.at);
                float otherH = second.h + Vector2.Dot(second.grad, p - second.at);
                // (a face whose middle or slope was sampled out over the open sea has no height: leave the ground
                // as it is there, or the mesh had holes in the slopes above the shore)
                if (float.IsNaN(planeH)) continue;
                if (float.IsNaN(otherH)) otherH = planeH;
                float edge = Smooth((Mathf.Sqrt(secondD) - Mathf.Sqrt(nearestD)) / 7f);
                planeH = Mathf.Lerp((planeH + otherH) * 0.5f, planeH, edge);
                planeH = Mathf.Clamp(planeH, height[k] - 7f, height[k] + 7f);      // creases and steps, never a wall tens of metres high
                height[k] = Mathf.Lerp(height[k], planeH, craggy[k] * 0.9f * byShore);
                faceted++;
            }
            Debug.Log("[BWM] Winter Isle crags: " + faceted + " points of steep ground faceted into " + planes.Count + " faces");
            // cliff bands: on the mountain's upper steep sides the ground steps down in bands of rock 15 to 25 m tall and
            // steeper than 60 degrees, with snowy ledges between. The steps wander across the contours and break off
            // in places, so they are bands of cliff and not terraces
            int banded = 0;
            for (int k = 0; k < count; k++)
            {
                if (craggy[k] <= 0f || height[k] < 60f) continue;
                Vector2 p = At(k);
                float fromPeak = (p - Peak).magnitude;
                if (fromPeak > 1150f || fromPeak < SummitRadius + 40f || Piste(p) > 0.2f) continue;
                // (in patches a few hundred metres across, on about a third of the steep ground: bands everywhere at
                // one spacing read from the air as a terraced hillside)
                float patch = Smooth((Mathf.PerlinNoise(p.x * 0.0045f + 3.3f, p.y * 0.0045f + 8.1f) - 0.55f) / 0.1f);
                float band = craggy[k] * Smooth((height[k] - 110f) / 90f) * patch * Smooth((inside[k] - 40f) / 60f);
                if (band <= 0f) continue;
                float warp = (Mathf.PerlinNoise(p.x * 0.006f + 1.7f, p.y * 0.006f + 5.2f) - 0.5f) * 90f + (Mathf.PerlinNoise(p.x * 0.03f + 9.9f, p.y * 0.03f + 2.6f) - 0.5f) * 14f;
                float stepH = 45f + 25f * Mathf.PerlinNoise(p.x * 0.004f + 9.1f, p.y * 0.004f + 0.7f);      // two or three bands down a face, not ten
                float stepped = Terrace(height[k] + warp, stepH, 0.3f) - warp;
                height[k] = Mathf.Lerp(height[k], stepped, 0.62f * band);
                banded++;
            }
            Debug.Log("[BWM] Winter Isle cliff bands: " + banded + " points");
        }

        DumpStage("3a-crags", nx, nz, count, height);
        // 3c. The railway (WinterIsleRail): which stretches of the line run on the ground, in tunnels or on trestles,
        //     then the ground benched to the line where it runs on it, a level bed with cuttings and embankments either
        //     side (wider at the stations, and running on into each tunnel's portal). Each cell takes the bench of the
        //     nearest point of the line. Then how much room the dressing leaves round the line, per cell
        var railClear = new float[count];
        for (int k = 0; k < count; k++) railClear[k] = 1e6f;
        if (rail)
        {
            float GridHeight(Vector2 p)
            {
                if (p.x < X0 || p.x > X1 || p.y < Z0 || p.y > Z1) return float.NaN;
                float fx = Mathf.Clamp((p.x - X0) / Cell, 0f, nx - 0.001f), fz = Mathf.Clamp((p.y - Z0) / Cell, 0f, nz - 0.001f);
                int i0 = (int)fx, j0 = (int)fz, k0 = j0 * row + i0;
                float a0 = height[k0], a1 = height[k0 + 1], a2 = height[k0 + row], a3 = height[k0 + row + 1];
                if (float.IsNaN(a0) || float.IsNaN(a1) || float.IsNaN(a2) || float.IsNaN(a3)) return height[Cell_(p)];
                return Mathf.Lerp(Mathf.Lerp(a0, a1, fx - i0), Mathf.Lerp(a2, a3, fx - i0), fz - j0);
            }
            WinterIsleRail.Classify(GridHeight);
            int lineCount = WinterIsleRail.Line.Count;
            var nearestPoint = new Dictionary<int, (float d, int i)>();
            var gaps = new float[lineCount];
            for (int i = 0; i < lineCount; i++)
            {
                Vector3 lp = WinterIsleRail.Line[i];
                var at = new Vector2(lp.x, lp.z);
                float g = GridHeight(at);
                gaps[i] = float.IsNaN(g) ? 6f : g - lp.y;
                WinterIsleRail.Bench(i, gaps[i], out float half, out float bank, out _);
                float reach = Mathf.Max(half + bank, WinterIsleRail.Keep(i) + 6f);
                int r = Mathf.CeilToInt(reach / Cell) + 1, centre = Cell_(at);
                for (int oj = -r; oj <= r; oj++)
                    for (int oi = -r; oi <= r; oi++)
                    {
                        int ci = centre % row + oi, cj = centre / row + oj;
                        if (ci < 0 || cj < 0 || ci > nx || cj > nz) continue;
                        int k = cj * row + ci;
                        if (float.IsNaN(height[k])) continue;
                        float d = (At(k) - at).magnitude;
                        if (d > reach) continue;
                        if (nearestPoint.TryGetValue(k, out var had) && had.d <= d) continue;
                        nearestPoint[k] = (d, i);
                    }
            }
            int benched = 0;
            foreach (var cell in nearestPoint)
            {
                int k = cell.Key, i = cell.Value.i;
                float d = cell.Value.d;
                WinterIsleRail.Bench(i, gaps[i], out float half, out float bank, out float strength);
                float keep = WinterIsleRail.Keep(i);
                if (keep > 0f) railClear[k] = d - keep;
                if (strength <= 0f || d > half + bank) continue;
                float pull = strength * (1f - Smooth((d - half) / bank));
                height[k] = Mathf.Lerp(height[k], WinterIsleRail.Line[i].y - WinterIsleRail.BenchBelow, pull);
                benched++;
            }
            Debug.Log("[BWM] Winter Isle railway: " + benched + " points of ground benched to the line");
        }

        // 3d. Close the coast. The rim under water ends where the land's outline says (beyond it there is no ground at
        //     all), and benching lifts whatever rim lies under the line: where the railway runs along a sea cliff its bed
        //     reached that edge 20 to 40 m up, and the ground stopped there in a row of sheer strips with the sea showing
        //     between them (players, 2026-11-24: "some map edges look unfinished"). So wherever the ground's edge stands
        //     higher than a beach's rim, more ground is grown out from it, each ring about 58 degrees lower than the
        //     last (as 3b's limit), until the edge is deep under water everywhere
        void CloseCoast(string after)
        {
            const float Deep = -14f, Enough = -6.5f;
            float fall = 1.6f * Cell;
            int grown = 0, rings = 0, reachedBox = 0;
            float highest = float.MinValue; Vector2 highestAt = Vector2.zero;
            var frontier = new List<int>();
            for (int k = 0; k < count; k++)
            {
                if (!(height[k] > Enough)) continue;
                int i = k % row, j = k / row;
                bool edge = i == 0 || j == 0 || i == nx || j == nz
                    || float.IsNaN(height[k - 1]) || float.IsNaN(height[k + 1]) || float.IsNaN(height[k - row]) || float.IsNaN(height[k + row])
                    || float.IsNaN(height[k - row - 1]) || float.IsNaN(height[k - row + 1]) || float.IsNaN(height[k + row - 1]) || float.IsNaN(height[k + row + 1]);
                if (!edge) continue;
                frontier.Add(k);
                if (height[k] > highest) { highest = height[k]; highestAt = At(k); }
            }
            int began = frontier.Count;
            while (frontier.Count > 0 && rings < 400)
            {
                rings++;
                var add = new Dictionary<int, float>();
                foreach (int k in frontier)
                {
                    int i = k % row, j = k / row;
                    for (int dj = -1; dj <= 1; dj++)
                        for (int di = -1; di <= 1; di++)
                        {
                            if (di == 0 && dj == 0) continue;
                            int ni = i + di, nj = j + dj;
                            if (ni < 0 || nj < 0 || ni > nx || nj > nz) { reachedBox++; continue; }
                            int n = nj * row + ni;
                            if (!float.IsNaN(height[n])) continue;
                            float h = Mathf.Max(Deep, height[k] - (di != 0 && dj != 0 ? fall * 1.41421f : fall));
                            if (!add.TryGetValue(n, out float had) || h > had) add[n] = h;      // the gentlest fall from any neighbour
                        }
                }
                frontier.Clear();
                foreach (var a in add)
                {
                    height[a.Key] = a.Value;
                    grown++;
                    if (a.Value > Enough) frontier.Add(a.Key);
                }
            }
            Debug.Log("[BWM] Winter Isle coast closed (after " + after + "): " + began + " points of the ground's edge stood above " + Sdk.F(Enough) + " m (the highest " + Sdk.F(highest) + " m at " + Sdk.F(highestAt.x) + ", " + Sdk.F(highestAt.y)
                + "); " + grown + " points of ground grown out from them in " + rings + " rings" + (reachedBox > 0 ? "; " + reachedBox + " TIMES THE ISLAND'S BOX STOPPED IT (an open edge is left there)" : ""));
        }
        CloseCoast("the benching");
        if (trialOut != null) { WriteTrial(nx, nz, count, height, b); return; }

        // 4. Where the causeway lands; then paths from the plaza to the landing and to every site, by the easiest
        //    gradient (Dijkstra over the grid: steep steps cost a great deal, very steep ones are not allowed)
        int landingCell = 0; float best = float.MaxValue;
        for (int k = 0; k < count; k++)
        {
            if (!(height[k] >= 0.45f)) continue;
            float d = (At(k) - ShorePoint).sqrMagnitude;
            if (d < best) { best = d; landingCell = k; }
        }
        Vector2 landing = At(landingCell);
        var cost = new float[count];
        var from = new int[count];
        int start = Cell_(Plaza);
        int[] di = { 1, -1, 0, 0, 1, 1, -1, -1 }, dj = { 0, 0, 1, -1, 1, -1, 1, -1 };
        // The easiest way from any of 'sources' to every cell, or until 'goal' is reached: steep ground costs more,
        // too steep is impassable, and a slow noise makes routes meander rather than run in straight lines
        void Search(List<int> sources, int goal)
        {
            for (int k = 0; k < count; k++) { cost[k] = float.MaxValue; from[k] = -1; }
            var open = new SortedSet<(float cost, int cell)>();
            foreach (int s in sources) { cost[s] = 0f; open.Add((0f, s)); }
            while (open.Count > 0)
            {
                var current = open.Min;
                open.Remove(current);
                int k = current.cell, i = k % row, j = k / row;
                if (k == goal) return;
                if (current.cost > cost[k]) continue;
                for (int n = 0; n < 8; n++)
                {
                    int ni = i + di[n], nj = j + dj[n];
                    if (ni < 0 || nj < 0 || ni > nx || nj > nz) continue;
                    int nk = nj * row + ni;
                    if (!(height[nk] > 0.4f)) continue;
                    float run = Cell * (n < 4 ? 1f : diag), grade = Mathf.Abs(height[nk] - height[k]) / run;
                    if (grade > 0.5f) continue;
                    float lakeside = (At(nk) - Lake).magnitude < LakeRadius ? 4f : 1f;      // go round the lake, not over it
                    Vector2 q = At(nk);
                    float wander = 0.6f + 0.8f * Mathf.PerlinNoise(q.x * 0.026f + 7.1f, q.y * 0.026f + 3.3f);
                    float c = cost[k] + run * (1f + 40f * grade * grade) * lakeside * wander;
                    if (c >= cost[nk]) continue;
                    open.Remove((cost[nk], nk));
                    cost[nk] = c; from[nk] = k;
                    open.Add((c, nk));
                }
            }
        }
        Search(new List<int> { start }, -1);
        var reachable = new bool[count];      // walkable from the plaza at all
        for (int k = 0; k < count; k++) reachable[k] = from[k] >= 0 || k == start;
        var toPath = new float[count];
        for (int k = 0; k < count; k++) toPath[k] = 1e6f;
        int routed = 0;
        var routes = new List<(List<Vector2> points, bool trail)>();
        var targets = new List<int> { landingCell };
        foreach (Vector2 site in sites) if (site.x > -2300f) targets.Add(Cell_(site));      // (the far west is reached by train, mine or plane: a trail round the mountain's foot drew a dark ring)
        // Trails for exploring: to the highest ground walkable in each part of the island, the lake, and the beaches
        int trails = 0;
        int Highest(System.Func<Vector2, bool> where)
        {
            int bestCell = -1; float bestHeight = 0f;
            for (int k = 0; k < count; k++)
                if (reachable[k] && height[k] > bestHeight && where(At(k))) { bestHeight = height[k]; bestCell = k; }
            return bestCell;
        }
        var trailEnds = new List<int>
        {
            Highest(p => p.x < -1400f),                               // the western range
            Highest(p => p.x > -1400f && p.x < -1000f && p.y < -1250f),   // the southern ridge
            Highest(p => p.x > -800f && p.y < -900f),                 // the southern headland
        };
        int lakeShore = Cell_(Lake + (Plaza - Lake).normalized * (LakeRadius + 10f));
        if (reachable[lakeShore]) trailEnds.Add(lakeShore);
        var beachEnds = new List<Vector2>();
        for (int k = 0; k < count; k += 7)
        {
            if (!reachable[k] || !(beach[k] > 0.45f) || !(height[k] > 0.8f && height[k] < 2.5f)) continue;
            Vector2 p = At(k);
            bool far = true;
            foreach (Vector2 e in beachEnds) if ((e - p).magnitude < 230f) far = false;
            if (far) { beachEnds.Add(p); trailEnds.Add(k); }
        }
        // ...and out to the rocky points: the tips of the headlands, where the view is along the coast
        var pointEnds = new List<Vector2>();
        for (int k = 3; k < count; k += 5)
        {
            if (!reachable[k] || beach[k] > 0.1f || !(height[k] > 1.5f && height[k] < 9f) || inside[k] > 14f || inside[k] < 4f) continue;
            Vector2 p = At(k);
            if (Ridged(p.x * 0.0085f + 31.3f, p.y * 0.0085f + 9.9f) < 0.7f) continue;      // on a point (CoastFull's ridge lines)
            bool far = true;
            foreach (Vector2 e in pointEnds) if ((e - p).magnitude < 300f) far = false;
            foreach (Vector2 e in beachEnds) if ((e - p).magnitude < 150f) far = false;
            if (far) { pointEnds.Add(p); trailEnds.Add(k); }
        }
        foreach (Vector2 station in WinterIsleMine.Stations)      // a mine station is somewhere to walk to (not those on the mountain's far sides: a trail round its foot drew a dark ring on the rock)
        {
            if (station.x < -1500f) continue;
            int apron = Cell_(station + (Plaza - station).normalized * 6f);
            if (reachable[apron]) trailEnds.Add(apron);
        }
        for (int s = 0; rail && s < WinterIsleRail.Stops.Count; s++)      // the railway's stations in the lowland: walked to from the plaza
        {
            Vector2 station = WinterIsleRail.Station(s);
            if (station.x < -1500f) continue;
            Vector2 toPlaza = (Plaza - station).normalized;
            int apron = Cell_(station + toPlaza * (WinterIsleRail.StationHalf + 3f));
            if (reachable[apron]) trailEnds.Add(apron);
        }
        {
            int apron = Cell_(WinterIsleAirport.ApronMiddle);      // the airport
            if (reachable[apron]) trailEnds.Add(apron);
        }
        foreach (int end in trailEnds) if (end >= 0 && !targets.Contains(end)) { targets.Add(end); trails++; }
        // Each route is found from the whole network laid so far, so it branches off the nearest path instead of
        // running all the way back to the plaza beside the others (which made the paths spokes of a wheel)
        List<Vector2> landingRoute = null;
        var network = new List<int> { start };
        var onNetwork = new bool[count];
        onNetwork[start] = true;
        foreach (int target in targets)
        {
            if (!reachable[target]) { Debug.LogWarning("[BWM] Winter Isle: no walkable route from the plaza to " + At(target)); continue; }
            if (onNetwork[target]) continue;
            Search(network, target);
            // the route as points, smoothed into curves (Chaikin), then drawn into the grid
            var route = new List<Vector2>();
            bool isTrail = !(target == landingCell || sites.Exists(s => Cell_(s) == target));
            for (int k = target; k >= 0; k = from[k])
            {
                route.Add(At(k));
                if (!onNetwork[k]) { onNetwork[k] = true; network.Add(k); }
            }
            for (int pass = 0; pass < 4 && route.Count > 2; pass++)
            {
                var smooth = new List<Vector2> { route[0] };
                for (int i = 0; i + 1 < route.Count; i++)
                {
                    smooth.Add(Vector2.Lerp(route[i], route[i + 1], 0.25f));
                    smooth.Add(Vector2.Lerp(route[i], route[i + 1], 0.75f));
                }
                smooth.Add(route[route.Count - 1]);
                route = smooth;
            }
            for (int i = 0; i + 1 < route.Count; i++)
            {
                float length = (route[i + 1] - route[i]).magnitude;
                for (float s = 0f; s <= length; s += 1f) toPath[Cell_(Vector2.Lerp(route[i], route[i + 1], s / Mathf.Max(length, 0.001f)))] = 0f;
            }
            routed++;
            routes.Add((route, isTrail));
            if (target == landingCell) landingRoute = route;
        }
        // 4a. The way up from the landing is a graded lane (players, 2026-11-23: "can't climb the first hill to get onto
        //     the island after the bridge"). The search allows a step of 1.5 m between cells 3 m apart (27 degrees), the
        //     bank behind the landing beach stood 10 m high at 35 to 45 degrees, and the trodden track up it is a metre
        //     wide. So along that route the ground is cut down to a grade of one in five (11 degrees), 5 m wide, with
        //     banks that lie back from it; only ever cut, never filled, and never the railway's bed or a levelled flat.
        if (landingRoute != null && landingRoute.Count > 2)
        {
            const float MaxGrade = 0.2f, HalfWidth = 2.5f;
            int n = landingRoute.Count;
            var lane = new float[n];
            float steepest = 0f, deepest = 0f, length = 0f;
            for (int i = 0; i < n; i++) { float h = height[Cell_(landingRoute[i])]; lane[i] = float.IsNaN(h) ? 0.6f : Mathf.Max(h, 0.6f); }
            for (int i = 1; i < n; i++)
            {
                float ds = (landingRoute[i] - landingRoute[i - 1]).magnitude;
                length += ds;
                if (ds > 0.01f) steepest = Mathf.Max(steepest, Mathf.Abs(lane[i] - lane[i - 1]) / Mathf.Max(ds, Cell * 0.25f));
            }
            var natural = (float[])lane.Clone();
            for (int i = 1; i < n; i++) lane[i] = Mathf.Min(lane[i], lane[i - 1] + MaxGrade * (landingRoute[i] - landingRoute[i - 1]).magnitude);
            for (int i = n - 2; i >= 0; i--) lane[i] = Mathf.Min(lane[i], lane[i + 1] + MaxGrade * (landingRoute[i + 1] - landingRoute[i]).magnitude);
            for (int i = 0; i < n; i++) deepest = Mathf.Max(deepest, natural[i] - lane[i]);
            int cut = 0, kept = 0;
            for (int k = 0; k < count; k++)
            {
                if (!(height[k] > 0.6f)) continue;
                Vector2 p = At(k);
                if (Mathf.Abs(p.x - landingRoute[0].x) > length + 30f || Mathf.Abs(p.y - landingRoute[0].y) > length + 30f) continue;
                float nearest = float.MaxValue; int at = -1;
                for (int i = 0; i < n; i++) { float d2 = (landingRoute[i] - p).sqrMagnitude; if (d2 < nearest) { nearest = d2; at = i; } }
                float d = Mathf.Sqrt(nearest), depth = height[k] - lane[at];
                if (depth <= 0.02f) continue;
                float blend = Mathf.Clamp(depth * 1.6f, 3f, 18f);
                if (d >= HalfWidth + blend) continue;
                bool spared = railClear[k] < 2f;
                for (int f = 0; f < flats.Count && !spared; f++) spared = (p - flats[f].at).magnitude < flats[f].radius + 2f;
                if (spared) { if (d < HalfWidth + 1f) kept++; continue; }
                height[k] = Mathf.Lerp(lane[at], height[k], Smooth((d - HalfWidth) / blend));
                cut++;
            }
            Debug.Log("[BWM] Winter Isle: the lane up from the landing: " + Sdk.F(length) + " m from " + landingRoute[0] + " to " + landingRoute[n - 1] + ", was as steep as "
                + Sdk.F(Mathf.Atan(steepest) * Mathf.Rad2Deg) + " degrees, now " + Sdk.F(Mathf.Atan(MaxGrade) * Mathf.Rad2Deg) + "; cut up to " + Sdk.F(deepest) + " m deep over " + cut + " grid points"
                + (kept > 0 ? "; " + kept + " points on it left alone (the railway's bed or a levelled flat)" : ""));
        }
        Spread(toPath, row, nz + 1);      // now in cells; times Cell for metres
        float PathDistance(Vector2 p) => toPath[Cell_(p)] * Cell;
        var structures = new List<(Vector2 at, float radius)>();      // cabins and the like: the dressing keeps off them
        // the gondola's stations, the summit, and a corridor under the cable, kept clear of trees and rocks
        structures.Add((Summit, SummitRadius + 1f));
        structures.Add((PropHuntSpot, PropHuntReach + 1f));      // (no trees or rocks in the warehouse)
        structures.Add((GondolaBottom, 14f));
        // Radio Silence's posts in and beside the gorge: kept clear of trees, rocks and scatter but never levelled (its
        // spec forbids levelling the gorge, so they are not ExtraSites)
        foreach (Vector3 post in new RadioSilencePuzzle().KeepClearSites) structures.Add((new Vector2(post.x, post.y), post.z + 1f));
        // the racks beside Big Air's start hut and Slalom's hut (step 13), and Big Air's hut itself (not a site)
        {
            Vector2 airMid = RunCentre(2, 1030f * SkiK, out float airHalf);
            Vector2 airDown = (RunCentre(2, 1030f * SkiK + 1f, out _) - RunCentre(2, 1030f * SkiK - 1f, out _)).normalized, airRight = new Vector2(airDown.y, -airDown.x);
            structures.Add((airMid + airRight * (airHalf + 3f), 8f));
            structures.Add((airMid + airRight * (airHalf + 5f), 5f));
            Vector2 slMid = RunCentre(0, 600f * SkiK, out float slHalf);
            Vector2 slDown = (RunCentre(0, 600f * SkiK + 6f, out _) - slMid).normalized, slAcross = new Vector2(slDown.y, -slDown.x);
            Vector2 slHut = Vector2.Dot(SlalomPuzzle.Site - slMid, slAcross) >= 0f ? slAcross : -slAcross;
            structures.Add((slMid + slHut * (slHalf + 5f), 8f));
        }
        for (int station = 0; station < WinterIsleMine.Stations.Count; station++)
            structures.Add((WinterIsleMine.Stations[station], (station == 0 ? WinterIsleMine.TowerStationRadius : WinterIsleMine.StationRadius) + 1f));
        for (float t = 0f; t <= 1f; t += 0.004f) structures.Add((Vector2.Lerp(GondolaBottom, GondolaTop, t), 10f));      // a lift line cut through the forest
        structures.Add((SkiLiftBottom, 16f));
        // the lodge and its hut (LodgeSpots): they can be walked into now, so nothing is planted in them. Until
        // 2026-11-28 they were solid blocks and the firs along the run's edge stood inside them unseen.
        // (the lodge and its hut are found, and kept clear, after the mine is routed: below, by the hamlet's lift check)
        structures.Add((CrystalCavernPuzzle.MouthInside(2f), 9f));      // the Crystal Cavern's mouth: nothing planted in it
        structures.Add((SkiLiftTop, 13f));
        if (rail && WinterIsleRail.HasSummitLine)      // the summit lift's stations and line
        {
            Vector2 liftFoot = WinterIsleRail.SummitLiftFoot(), liftTop = Summit + (liftFoot - Summit).normalized * SummitLiftReach;
            structures.Add((liftFoot, 9f)); structures.Add((liftTop, 9f));
            for (float t = 0f; t <= 1f; t += 0.05f) structures.Add((Vector2.Lerp(liftFoot, liftTop, t), 6f));
        }
        for (float t = 0f; t <= 1f; t += 0.006f) structures.Add((Vector2.Lerp(SkiLiftBottom, SkiLiftTop, t), 8f));      // ...and the ski lift's
        {
            Vector2 finishAt = PisteFinish(out _, out _);
            for (float t = 0f; t <= 1f; t += 0.02f) structures.Add((Vector2.Lerp(SkiLiftBottom, finishAt, t), 6f));      // a clear way from the finish to the lift
        }
        bool[] cutNear = null;      // (set once the cuts are final: within 6 m of a cell the ground is left out of)
        bool Free(Vector2 p, float margin)      // clear of paths, the plaza, the lake, structures and every puzzle site
        {
            if (cutNear != null && cutNear[Cell_(p)]) return false;      // nothing over or beside a hole in the ground (trees stood 49 m over the void there)
            if (PathDistance(p) < 3.5f + margin || (p - Plaza).magnitude < PlazaRadius + margin || (p - Lake).magnitude < LakeRadius + 6f + margin) return false;
            if (MountainHeight(p) > 4f && Piste(p) > 0.3f) return false;      // the pistes are kept clear; the ribs between them take rocks and trees
            foreach (var s in structures) if ((p - s.at).magnitude < s.radius + margin) return false;
            if (railClear[Cell_(p)] < margin) return false;
            if (WinterIsleAirport.Outside(p) < 4f + margin || WinterIsleAirport.StripOutside(p) < 3f + margin) return false;
            foreach (Vector3 site in b.OtherSites)
                if ((p - new Vector2(site.x, site.y)).magnitude < site.z + 3f + margin) return false;
            return true;
        }

        // 5. Ground no puzzle may take: paths, the plaza's edge, the lake; the dressing adds its rocks
        var blocked = new bool[count];
        var trodden = new float[count];
        for (int k = 0; k < count; k++)
        {
            if (float.IsNaN(height[k])) continue;
            Vector2 p = At(k);
            float pathDistance = Mathf.Min(PathDistance(p), Mathf.Max(0f, (p - Plaza).magnitude - PlazaRadius + 3f));
            trodden[k] = 1f - Smooth((pathDistance - 0.4f + (Mathf.PerlinNoise(p.x * 0.15f, p.y * 0.15f) - 0.5f) * 0.9f) / 1.6f);      // a narrow, ragged-edged track
            blocked[k] = pathDistance < 7f || (p - Lake).magnitude < LakeRadius + 8f;
        }
        void Block(Vector2 p, float radius)
        {
            int r = Mathf.CeilToInt(radius / Cell), centre = Cell_(p);
            for (int oj = -r; oj <= r; oj++)
                for (int oi = -r; oi <= r; oi++)
                {
                    int i = centre % row + oi, j = centre / row + oj;
                    if (i >= 0 && j >= 0 && i <= nx && j <= nz && oi * oi + oj * oj <= r * r) blocked[j * row + i] = true;
                }
        }

        foreach (var st in structures) Block(st.at, st.radius + 3f);
        for (int k = 0; k < count; k++) if (railClear[k] < 3f) blocked[k] = true;      // the railway's bed, banks and stations
        for (int k = 0; k < count; k++) if (WinterIsleAirport.Outside(At(k)) < 6f || WinterIsleAirport.StripOutside(At(k)) < 4f) blocked[k] = true;      // the airport, the summit's airstrip

        // 6. The set dressing: the game's own rocks and plants, placed here and made by the Winter Walk plugin
        var toWater = new float[count];
        var toLandCells = new float[count];
        for (int k = 0; k < count; k++)
        {
            bool wet = !(height[k] > 0f);
            toWater[k] = wet ? 0f : 1e6f;
            toLandCells[k] = wet ? 1e6f : 0f;
        }
        Spread(toWater, row, nz + 1);
        Spread(toLandCells, row, nz + 1);
        // For swimming (winterwalk/SwimDriver.cs): how far each point of the sea is from the island's land, on a 6 m
        // grid, in steps of 2 m (255 = 510 m or more). Written beside the Winter Walk plugin as WinterIsle.coast.
        {
            string coastFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.coast"));
            int coastWide = nx / 2 + 1, coastDeep = nz / 2 + 1;
            using (var coast = new System.IO.BinaryWriter(System.IO.File.Create(coastFile)))
            {
                coast.Write(X0); coast.Write(Z0); coast.Write(Cell * 2f); coast.Write(coastWide); coast.Write(coastDeep);
                for (int cj = 0; cj < coastDeep; cj++)
                    for (int ci = 0; ci < coastWide; ci++)
                        coast.Write((byte)Mathf.Clamp(Mathf.RoundToInt(toLandCells[Mathf.Min(cj * 2, nz) * row + Mathf.Min(ci * 2, nx)] * Cell / 2f), 0, 255));
            }
            Debug.Log("[BWM] Winter Isle: wrote the sea's distance from land for swimming (" + coastWide + " x " + coastDeep + " points)");
        }
        // The ground's height anywhere: a smooth curve through the grid's heights (bicubic; bilinear at the rim of
        // the land, where the grid runs out), with crags on steep ground away from the paths. The mesh follows
        // exactly this, so banks, peaks and the shore are not flat 3 m facets.
        var crag = new float[count];
        for (int k = 0; k < count; k++)
            crag[k] = float.IsNaN(height[k]) || height[k] < 1.2f ? 0f : Smooth((Slope(k) - 0.62f) / 0.45f) * Smooth((toPath[k] * Cell - 5f) / 6f);
        float Cubic(float h0, float h1, float h2, float h3, float t) => h1 + 0.5f * t * (h2 - h0 + t * (2f * h0 - 5f * h1 + 4f * h2 - h3 + t * (3f * (h1 - h2) + h3 - h0)));
        float HeightIn(int i, int j, float tx, float tz)      // in the cell whose low corner is (i, j), all four corners land
        {
            int k = j * row + i;
            float h00 = height[k], h10 = height[k + 1], h01 = height[k + row], h11 = height[k + row + 1];
            float y = Mathf.Lerp(Mathf.Lerp(h00, h10, tx), Mathf.Lerp(h01, h11, tx), tz);
            bool cubic = i >= 1 && j >= 1 && i + 2 <= nx && j + 2 <= nz;
            for (int oj = -1; oj <= 2 && cubic; oj++)
                for (int oi = -1; oi <= 2; oi++)
                    if (float.IsNaN(height[k + oj * row + oi])) { cubic = false; break; }
            if (cubic)
            {
                float r0 = Cubic(height[k - row - 1], height[k - row], height[k - row + 1], height[k - row + 2], tx);
                float r1 = Cubic(height[k - 1], h00, h10, height[k + 2], tx);
                float r2 = Cubic(height[k + row - 1], h01, h11, height[k + row + 2], tx);
                float r3 = Cubic(height[k + 2 * row - 1], height[k + 2 * row], height[k + 2 * row + 1], height[k + 2 * row + 2], tx);
                // the curve may bulge a little past the corners (rounding a crest), but not ring at a cliff's foot and lip
                float lo = Mathf.Min(Mathf.Min(h00, h10), Mathf.Min(h01, h11)), hi = Mathf.Max(Mathf.Max(h00, h10), Mathf.Max(h01, h11));
                y = Mathf.Clamp(Cubic(r0, r1, r2, r3, tz), lo - 0.04f * (hi - lo) - 0.05f, hi + 0.04f * (hi - lo) + 0.05f);
            }
            float rough = Mathf.Lerp(Mathf.Lerp(crag[k], crag[k + 1], tx), Mathf.Lerp(crag[k + row], crag[k + row + 1], tx), tz);
            if (rough > 0f)
            {
                float x = X0 + (i + tx) * Cell, z = Z0 + (j + tz) * Cell;
                y += rough * ((Ridged(x * 0.17f + 2.7f, z * 0.17f + 8.3f) - 0.4f) * 1.1f + (Mathf.PerlinNoise(x * 0.43f + 6.1f, z * 0.43f + 1.9f) - 0.5f) * 0.5f);
            }
            return y;
        }
        float HeightAt(Vector2 p)
        {
            float fx = Mathf.Clamp((p.x - X0) / Cell, 0f, nx - 0.001f), fz = Mathf.Clamp((p.y - Z0) / Cell, 0f, nz - 0.001f);
            int i = (int)fx, j = (int)fz, k = j * row + i;
            if (float.IsNaN(height[k]) || float.IsNaN(height[k + 1]) || float.IsNaN(height[k + row]) || float.IsNaN(height[k + row + 1])) return height[Cell_(p)];
            return HeightIn(i, j, fx - i, fz - j);
        }
        float ToShore(Vector2 p) { int k = Cell_(p); return toWater[k] > 0f ? toWater[k] * Cell : -toLandCells[k] * Cell; }
        // 6a. A hamlet of cabins near the plaza, on gentle ground off the paths, facing the nearest path
        var cabins = new List<(Vector2 at, float yaw, Vector2 size)>();
        var cabinRandom = new System.Random(1903);
        for (int tries = 0; tries < 4000 && cabins.Count < 9; tries++)
        {
            float a = (float)cabinRandom.NextDouble() * Mathf.PI * 2f, d = 45f + (float)cabinRandom.NextDouble() * 75f;
            Vector2 p = Plaza + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
            int k = Cell_(p);
            if (!(height[k] > 1.5f) || Slope(k) > 0.14f || PathDistance(p) > 16f || !Free(p, -6f)) continue;
            // ...and wholly off every puzzle's site and Radio Silence's posts (Free lets a cabin come within r - 3 of a
            // site's centre, and two stood inside Radio Silence's footprint: 7 m covers the biggest cabin's corner)
            bool offSites = true;
            foreach (Vector3 site in b.OtherSites) if ((p - new Vector2(site.x, site.y)).magnitude < site.z + 7f) offSites = false;
            foreach (Vector3 post in new RadioSilencePuzzle().KeepClearSites) if ((p - new Vector2(post.x, post.y)).magnitude < post.z + 7f) offSites = false;
            if (!offSites) continue;
            bool apart = true;
            foreach (var c in cabins) if ((c.at - p).magnitude < 17f) apart = false;
            if (!apart) continue;
            // face the path: the downhill direction of the path distance
            Vector2 toward = new Vector2(PathDistance(p + Vector2.left * 3f) - PathDistance(p + Vector2.right * 3f), PathDistance(p + Vector2.down * 3f) - PathDistance(p + Vector2.up * 3f));
            float facing = toward.sqrMagnitude > 0.01f ? Mathf.Atan2(toward.x, toward.y) * Mathf.Rad2Deg : 0f;
            var size = new Vector2(5.5f + (float)cabinRandom.NextDouble() * 2.5f, 6.5f + (float)cabinRandom.NextDouble() * 3f);
            cabins.Add((p, facing, size));
            structures.Add((p, size.magnitude * 0.5f + 9f));      // a clearing round each cabin: no trees or rocks
            Block(p, size.magnitude * 0.5f + 4f);
        }

        string dressingFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.dressing"));
        // Snow banked against a rock: a drift round it with a tail trailing downwind (the wind is from the
        // north-west). Where two drifts overlap the bigger one wins, so a tor's boulders do not pile up drifts.
        var preDrift = (float[])height.Clone();
        var drift = new float[count];
        void Bank(Vector2 at, float radius, float amount)
        {
            Vector2 lee = new Vector2(0.8f, -0.6f), across = new Vector2(0.6f, 0.8f);
            int r = Mathf.CeilToInt(radius * 2f / Cell), centre = Cell_(at);
            for (int oj = -r; oj <= r; oj++)
                for (int oi = -r; oi <= r; oi++)
                {
                    int i = centre % row + oi, j = centre / row + oj;
                    if (i < 0 || j < 0 || i > nx || j > nz) continue;
                    int k = j * row + i;
                    if (!(preDrift[k] > 0.6f)) continue;
                    Vector2 q = At(k) - at;
                    float along = Vector2.Dot(q, lee), side = Vector2.Dot(q, across);
                    if (along > 0f) along /= 2f;      // the tail runs twice as far downwind
                    float d = Mathf.Sqrt(along * along + side * side) / radius;
                    float bump = amount * (1f - Smooth(d)) * (0.75f + 0.5f * Mathf.PerlinNoise(At(k).x * 0.2f, At(k).y * 0.2f));
                    if (bump <= drift[k]) continue;
                    // no drift on paths, the plaza, the lake, cabins or puzzle sites, and it tapers off towards them
                    Vector2 g = At(k);
                    bump *= !Free(g, 0f) ? 0f : !Free(g, 2f) ? 0.35f : !Free(g, 4f) ? 0.7f : 1f;
                    if (bump <= drift[k]) continue;
                    // (onto the ground as it is now, not onto what it was before the drifts: this runs from the dressing,
                    // after the houses' ground is settled and the mine's sheds are heaped over, and "preDrift + bump" put
                    // each cell near a big rock back to its old height. Beside a shed on its 25 m bank that dug a pit
                    // to the old ground, whose side stood in the mine's bore at -2857, -2339: found by the bore's audit)
                    height[k] += bump - drift[k];
                    drift[k] = bump;
                }
        }
        // The mine's line, routed under the finished ground; nothing is planted over its sheds
        {
            bool MineAvoid(Vector2 p)
            {
                if ((p - Plaza).magnitude < PlazaRadius + 14f || (p - Lake).magnitude < LakeRadius + 14f || (p - GondolaBottom).magnitude < 22f) return true;
                foreach (Vector3 site in b.OtherSites) if ((p - new Vector2(site.x, site.y)).magnitude < site.z + 10f) return true;
                foreach (var c in cabins) if ((c.at - p).magnitude < 16f) return true;
                if (railClear[Cell_(p)] < 8f) return true;      // no shed across the railway
                if (WinterIsleAirport.Outside(p) < 10f) return true;      // ...or the airport
                return false;
            }
            // ...and always under the railway, never through it: a tunnel follows the ground 3.4 m down, and where the
            // railway is itself in a tunnel under a low hill the two met (at -699, -977 the mine's floor was 4 m above the
            // rails, inside the railway's bore, and its unseen walls knocked standing passengers out of the coaches; at
            // -858, -933 its roof stood in the track's bed). Within 8 m of the railway the mine's floor is held low enough
            // that its roof and shed (2.3 m) clear the railway's bed (0.75 m under the rails) by 0.9 m; where that would be
            // below the lowest floor a mine may have (the railway near sea level) it may not cross at all.
            float MineCeiling(Vector2 p)
            {
                if (!rail) return float.NaN;
                if (WinterIsleRail.Nearest(p, 16f, out float railY) > 8f || float.IsNaN(railY)) return float.NaN;
                return railY - 0.75f - WinterIsleMine.Crown - 0.55f - 0.9f;
            }
            // The Crystal Cavern (release S): the line passes through where its way down is to meet it, running square to the
            // way from the chamber there (the way down comes over the line from the chamber's side and turns down a corkscrew
            // on its far side), and keeps out of that corkscrew (it may pass under the chamber: the line runs 35 m and more
            // below the cave's floor there)
            Vector3 caveTarget = CrystalCavernPuzzle.MineTarget;
            Vector2 caveAt = new Vector2(caveTarget.x, caveTarget.z), caveAway = (caveAt - CrystalCavernPuzzle.Centre).normalized;
            Vector2 caveScrew = caveAt + caveAway * CrystalCavernPuzzle.ScrewFromLine;
            bool MineShut(Vector2 p)
            {
                if ((p - caveScrew).magnitude < 24f) return true;
                // ...nor under the creek where its bed is low (release S: the leg from the plaza's station to the lake's
                // crossed its valley at -897, -978 in a shed on a 13 m bank, a dam of snow across the creek)
                for (int c = 0; c + 1 < Creek.Length; c++)
                {
                    Vector2 a = new Vector2(Creek[c].x, Creek[c].z), e = new Vector2(Creek[c + 1].x, Creek[c + 1].z);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, e - a) / (e - a).sqrMagnitude);
                    if ((p - Vector2.Lerp(a, e, t)).magnitude < 16f && Mathf.Lerp(Creek[c].y, Creek[c + 1].y, t) < 18f) return true;      // (12 until the bore audit found the creek's ice in the bore where the line, held by the grade from the plaza's high station, passed 13 m under a 13 m bed)
                }
                if (!rail) return false;
                if (WinterIsleRail.Nearest(p, 16f, out float railY) > 10f || float.IsNaN(railY)) return false;
                return railY - 0.75f - WinterIsleMine.Crown - 0.55f - 0.9f < WinterIsleMine.LowestFloor + 0.05f;
            }
            WinterIsleMine.FindRoute(p => p.x < X0 || p.x > X1 || p.y < Z0 || p.y > Z1 ? float.NaN : HeightAt(p), MineAvoid, X0, Z0, X1, Z1, MineShut, MineCeiling,
                caveAt, new Vector2(caveAway.y, -caveAway.x));
            foreach (var kept in WinterIsleMine.KeptClear()) structures.Add(kept);
            // A cabin gives way to the mine. The hamlet is placed before the line is routed, and a line leaves its station
            // straight on: at -708, -849 a tunnel's mouth stood in a cabin's corner (the user, 2026-11-28: "one of the mine
            // entrances overlapping with a cabin"). Any cabin within 6 m (plus its own half-diagonal) of the line where it
            // is in the open or in a shed is not built.
            int cabinsBefore = cabins.Count;
            cabins.RemoveAll(c =>
            {
                foreach (var kept in WinterIsleMine.KeptClear()) if ((kept.at - c.at).magnitude < c.size.magnitude * 0.5f + 6f) return true;
                return false;
            });
            // ...and others are found in their place, well clear of the whole line (22 m)
            var refill = new System.Random(4407);
            int moved = cabinsBefore - cabins.Count;
            for (int tries = 0; tries < 8000 && cabins.Count < cabinsBefore; tries++)
            {
                float a = (float)refill.NextDouble() * Mathf.PI * 2f, d = 45f + (float)refill.NextDouble() * 90f;
                Vector2 p = Plaza + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                int k = Cell_(p);
                if (!(height[k] > 1.5f) || Slope(k) > 0.14f || PathDistance(p) > 20f || !Free(p, -6f)) continue;
                bool fits = WinterIsleMine.LineDistance(p) >= 22f;
                foreach (Vector3 site in b.OtherSites) if ((p - new Vector2(site.x, site.y)).magnitude < site.z + 7f) fits = false;
                foreach (Vector3 post in new RadioSilencePuzzle().KeepClearSites) if ((p - new Vector2(post.x, post.y)).magnitude < post.z + 7f) fits = false;
                foreach (var c in cabins) if ((c.at - p).magnitude < 17f) fits = false;
                if (!fits) continue;
                Vector2 toward = new Vector2(PathDistance(p + Vector2.left * 3f) - PathDistance(p + Vector2.right * 3f), PathDistance(p + Vector2.down * 3f) - PathDistance(p + Vector2.up * 3f));
                float facing = toward.sqrMagnitude > 0.01f ? Mathf.Atan2(toward.x, toward.y) * Mathf.Rad2Deg : 0f;
                var size = new Vector2(5.5f + (float)refill.NextDouble() * 2.5f, 6.5f + (float)refill.NextDouble() * 3f);
                cabins.Add((p, facing, size));
                structures.Add((p, size.magnitude * 0.5f + 9f));
                Block(p, size.magnitude * 0.5f + 4f);
            }
            Debug.Log("[BWM] Winter Isle: " + moved + " of " + cabinsBefore + " cabins stood on the mine's line and were moved; the hamlet has " + cabins.Count);
            // ...and none stands in the gondola's or the ski lift's station or under their lines (2026-12-11: cabin 7 stood
            // in the gondola's bottom station, its parked cabins hanging through the roof: the hamlet kept off the stations'
            // tree clearings by the same 6 m less as off any other). One that does is given another place, keeping its
            // number and so its looks; this runs after the mine is routed, so the line is as it was
            float ToSegment(Vector2 q, Vector2 a, Vector2 e) { float t = Mathf.Clamp01(Vector2.Dot(q - a, e - a) / (e - a).sqrMagnitude); return (q - Vector2.Lerp(a, e, t)).magnitude; }
            bool ClearOfLifts(Vector2 q, Vector2 size)
            {
                float half = size.magnitude * 0.5f;
                return (q - GondolaBottom).magnitude >= half + 16f && ToSegment(q, GondolaBottom, GondolaTop) >= half + 7f
                    && (q - SkiLiftBottom).magnitude >= half + 14f && ToSegment(q, SkiLiftBottom, SkiLiftTop) >= half + 6f;
            }
            var away = new System.Random(5501);
            int unlifted = 0;
            for (int ci = 0; ci < cabins.Count; ci++)
            {
                if (ClearOfLifts(cabins[ci].at, cabins[ci].size)) continue;
                for (int tries = 0; tries < 8000; tries++)
                {
                    float a = (float)away.NextDouble() * Mathf.PI * 2f, d = 45f + (float)away.NextDouble() * 90f;
                    Vector2 p = Plaza + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    int k = Cell_(p);
                    if (!(height[k] > 1.5f) || Slope(k) > 0.14f || PathDistance(p) > 20f || !Free(p, -6f) || !ClearOfLifts(p, cabins[ci].size)) continue;
                    bool fits = WinterIsleMine.LineDistance(p) >= 22f;
                    foreach (Vector3 site in b.OtherSites) if ((p - new Vector2(site.x, site.y)).magnitude < site.z + 7f) fits = false;
                    foreach (Vector3 post in new RadioSilencePuzzle().KeepClearSites) if ((p - new Vector2(post.x, post.y)).magnitude < post.z + 7f) fits = false;
                    for (int cj = 0; cj < cabins.Count; cj++) if (cj != ci && (cabins[cj].at - p).magnitude < 17f) fits = false;
                    if (!fits) continue;
                    Vector2 toward = new Vector2(PathDistance(p + Vector2.left * 3f) - PathDistance(p + Vector2.right * 3f), PathDistance(p + Vector2.down * 3f) - PathDistance(p + Vector2.up * 3f));
                    float facing = toward.sqrMagnitude > 0.01f ? Mathf.Atan2(toward.x, toward.y) * Mathf.Rad2Deg : 0f;
                    Debug.Log("[BWM] Winter Isle: cabin " + (ci + 1) + " stood by the gondola or the ski lift at " + Sdk.F(cabins[ci].at.x) + ", " + Sdk.F(cabins[ci].at.y) + "; moved to " + Sdk.F(p.x) + ", " + Sdk.F(p.y));
                    cabins[ci] = (p, facing, cabins[ci].size);
                    structures.Add((p, cabins[ci].size.magnitude * 0.5f + 9f));
                    Block(p, cabins[ci].size.magnitude * 0.5f + 4f);
                    unlifted++;
                    break;
                }
            }
            { int crossings = WinterIsleMine.SelfCrossings(out string crossAt); Debug.Log("[BWM] Winter Isle mine: the line comes within its own bore at " + crossings + " places" + (crossings > 0 ? " (" + crossAt + ")" : "")); if (crossings > 0) throw new System.Exception("Winter Isle mine: the line runs through its own bore at " + crossAt); }
            // The ski lodge (2026-12-11): until then it stood where a sum on the run put it, and from 2026-11-28 its south-west
            // corner stood inside Stocking Sort's pad, whose corner its levelling cut 7 m down. Now the build looks for the
            // flattest ground near the pistes' foot clear of every puzzle's site (with room for a bank), the pistes, the
            // lifts, the mine's line, the railway and the paths, facing the finish; then its hut beside it, behind its front,
            // where the ground is nearest its level. Both are written to Land/WinterIsle.lodge for the packs that read them.
            {
                float H0(Vector2 q) { int k = Cell_(q); return height[k]; }
                Vector2 finishAt = PisteFinish(out Vector2 finishDir, out _);
                float bestScore = float.MaxValue; Vector2 lodgePick = Vector2.zero;
                bool SitesClear(Vector2 q, float margin) { foreach (Vector3 site in b.OtherSites) if ((q - new Vector2(site.x, site.y)).magnitude < site.z + margin) return false; return true; }
                for (float dx = -130f; dx <= 130.01f; dx += 4f)
                    for (float dz = -130f; dz <= 130.01f; dz += 4f)
                    {
                        Vector2 q = finishAt + new Vector2(dx, dz);
                        float toFinish = (q - finishAt).magnitude;
                        if (toFinish < 35f || toFinish > 130f || !(H0(q) > 3f)) continue;
                        if (!SitesClear(q, 24f) || PathDistance(q) < 9f) continue;
                        if (ToSegmentStatic(q, SkiLiftBottom, SkiLiftTop) < 18f || (q - SkiLiftBottom).magnitude < 26f || ToSegmentStatic(q, GondolaBottom, GondolaTop) < 20f) continue;
                        if (WinterIsleMine.LineDistance(q) < 30f || railClear[Cell_(q)] < 20f || WinterIsleAirport.Outside(q) < 30f) continue;
                        float lo = float.MaxValue, hi = float.MinValue; bool ok = true;
                        for (float ox = -13.5f; ox <= 13.51f && ok; ox += 3f)
                            for (float oz = -13.5f; oz <= 13.51f && ok; oz += 3f)
                            {
                                if (ox * ox + oz * oz > 14f * 14f) continue;
                                Vector2 r2 = q + new Vector2(ox, oz);
                                float h = H0(r2);
                                if (!(h > 2f) || Piste(r2) > 0.05f) { ok = false; break; }
                                lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                            }
                        if (!ok) continue;
                        float score = (hi - lo) + 0.02f * toFinish;
                        if (score < bestScore) { bestScore = score; lodgePick = q; }
                    }
                if (lodgePick == Vector2.zero) throw new System.Exception("Winter Isle: no room for the ski lodge near the pistes' foot");
                Vector2 toFinish2 = (finishAt - lodgePick).normalized;
                LodgeAt = lodgePick; LodgeYaw = Mathf.Atan2(toFinish2.x, toFinish2.y) * Mathf.Rad2Deg;
                float lodgeLevel = H0(lodgePick), hutScore = float.MaxValue;
                Vector2 hutPick = lodgePick - toFinish2 * 20f;
                for (float ring = 17f; ring <= 27.01f; ring += 2f)
                    for (int a = 0; a < 36; a++)
                    {
                        Vector2 dirQ = new Vector2(Mathf.Cos(a * Mathf.PI / 18f), Mathf.Sin(a * Mathf.PI / 18f)), q = lodgePick + dirQ * ring;
                        if (Vector2.Dot(dirQ, toFinish2) > 0.45f || !(H0(q) > 2f) || !SitesClear(q, 16f + 2f * Mathf.Abs(H0(q) - lodgeLevel))) continue;
                        bool ok = PathDistance(q) >= 5f;
                        for (int c = 0; c < 8 && ok; c++) if (Piste(q + new Vector2(Mathf.Cos(c * Mathf.PI / 4f), Mathf.Sin(c * Mathf.PI / 4f)) * 6f) > 0.05f) ok = false;
                        if (!ok || WinterIsleMine.LineDistance(q) < 22f || ToSegmentStatic(q, SkiLiftBottom, SkiLiftTop) < 12f || railClear[Cell_(q)] < 12f) continue;
                        float score = Mathf.Abs(H0(q) - lodgeLevel) + 0.05f * ring;
                        if (score < hutScore) { hutScore = score; hutPick = q; }
                    }
                HutAt = hutPick; HutYaw = LodgeYaw - 8f;
                structures.Add((LodgeAt, 20f)); structures.Add((HutAt, 13f));
                Block(LodgeAt, 16f); Block(HutAt, 8f);
                System.IO.File.WriteAllText(LodgeFile, string.Format(System.Globalization.CultureInfo.InvariantCulture, "lodge {0:0.###} {1:0.###} {2:0.###}\nhut {3:0.###} {4:0.###} {5:0.###}\n", LodgeAt.x, LodgeAt.y, LodgeYaw, HutAt.x, HutAt.y, HutYaw));
                Debug.Log("[BWM] Winter Isle: the lodge at " + Sdk.F(LodgeAt.x) + ", " + Sdk.F(LodgeAt.y) + " (its ground within 14 m from " + Sdk.F(lodgeLevel) + " m, " + Sdk.F((LodgeAt - finishAt).magnitude) + " m from the finish), its hut at " + Sdk.F(HutAt.x) + ", " + Sdk.F(HutAt.y) + " (" + Sdk.F(H0(HutAt)) + " m)");
            }
            // A house's ground is lowered to its lowest point, so none of it stands above the floor inside (a cabin's
            // floor is 0.3 m over its foot, which is the lowest ground under it: a mound of snow lay in every room).
            float Settle(Vector2 at, float radius, Vector2 keepAt = default, float keepRadius = 0f)
            {
                int r = Mathf.CeilToInt((radius + 7f) / Cell), centre = Cell_(at);
                float low = float.MaxValue;
                for (int pass = 0; pass < 2; pass++)
                    for (int oj = -r; oj <= r; oj++)
                        for (int oi = -r; oi <= r; oi++)
                        {
                            int i = centre % row + oi, j = centre / row + oj;
                            if (i < 0 || j < 0 || i > nx || j > nz) continue;
                            int k = j * row + i;
                            if (float.IsNaN(height[k])) continue;
                            float d = (At(k) - at).magnitude;
                            if (pass == 0) { if (d <= radius) low = Mathf.Min(low, height[k]); }
                            else if (low < float.MaxValue && !(keepRadius > 0f && (At(k) - keepAt).magnitude < keepRadius)) height[k] = Mathf.Min(height[k], low - 0.1f + Mathf.Max(0f, d - radius) * 0.5f);
                        }
                return low;
            }
            foreach (var c in cabins) Settle(c.at, c.size.magnitude * 0.5f + 2.2f);      // (out past the doorstep ramp's end)
            {
                var (lodgeAt, hutAt) = LodgeSpots();
                float lodgeLow = Settle(lodgeAt, 12.5f);
                // ...and under the deck in front of it (Piste Furniture: 14 x 5.5 m, 9.25 to 14.75 m out, at the lodge's
                // level), 1 m past its edges and falling away as Settle's does: it reached past the lodge's 12.5 m and the
                // ground came up 0.2 m through its middle, in sight from the door (the clip check, 2026-12-11)
                if (lodgeLow < float.MaxValue && !float.IsNaN(LodgeYaw))
                {
                    Vector2 deckFwd = new Vector2(Mathf.Sin(LodgeYaw * Mathf.Deg2Rad), Mathf.Cos(LodgeYaw * Mathf.Deg2Rad)), deckSide = new Vector2(deckFwd.y, -deckFwd.x);
                    int dr = Mathf.CeilToInt(24f / Cell), dc = Cell_(lodgeAt);
                    for (int oj = -dr; oj <= dr; oj++)
                        for (int oi = -dr; oi <= dr; oi++)
                        {
                            int i = dc % row + oi, j = dc / row + oj;
                            if (i < 0 || j < 0 || i > nx || j > nz) continue;
                            int k = j * row + i;
                            if (float.IsNaN(height[k])) continue;
                            Vector2 q = At(k) - lodgeAt;
                            float along = Vector2.Dot(q, deckFwd) - 12f, across = Vector2.Dot(q, deckSide);
                            float outside = Mathf.Max(0f, Mathf.Max(Mathf.Abs(along) - 3.75f, Mathf.Abs(across) - 8f));
                            height[k] = Mathf.Min(height[k], lodgeLow - 0.1f + outside * 0.5f);
                        }
                }
                Settle(hutAt, 6.2f, lodgeAt, 12.5f);
            }
            // where the tunnel runs in a shed, the ground is heaped over its roof: a low bank of snow with gentle sides
            // ...but not into the stations: the banks ran 10 m out from each tunnel mouth and met over the 16 m of open
            // track between them, so every station lay buried under 1.5 to 2.5 m of ground (found 2026-11-24)
            var stationTrack = new List<Vector3>(WinterIsleMine.StationTrack());
            bool InStation(Vector2 q, float within)
            {
                foreach (Vector3 st in stationTrack) { float sdx = q.x - st.x, sdz = q.y - st.z; if (sdx * sdx + sdz * sdz < within * within) return true; }
                return false;
            }
            // How high each shed stands over the ground it was built on (before the banks): a shed at the ground's level is
            // heaped over 3.2 m deep; one whose floor stands above the ground sits on a bank of fill. Banks over 4 m are listed.
            {
                int shedPoints = 0, onFill = 0;
                var worst = new List<(float bank, Vector2 at)>();
                foreach (var shed in WinterIsleMine.ShedRoofs())
                {
                    shedPoints++;
                    float natural = HeightAt(shed.at);
                    if (float.IsNaN(natural)) natural = 0f;
                    float bank = shed.roof + 0.9f - natural;
                    if (bank <= 4f) continue;
                    onFill++;
                    bool merged = false;
                    for (int w = 0; w < worst.Count; w++)
                        if ((worst[w].at - shed.at).magnitude < 40f) { if (bank > worst[w].bank) worst[w] = (bank, shed.at); merged = true; break; }
                    if (!merged) worst.Add((bank, shed.at));
                }
                worst.Sort((a, b2) => b2.bank.CompareTo(a.bank));
                var text = new System.Text.StringBuilder("[BWM] Winter Isle mine: " + shedPoints + " points of shed; " + onFill + " of them on a bank over 4 m");
                for (int w = 0; w < worst.Count && w < 8; w++) text.Append(w == 0 ? ": " : "; ").Append(Sdk.F(worst[w].bank)).Append(" m at ").Append(Sdk.F(worst[w].at.x)).Append(", ").Append(Sdk.F(worst[w].at.y));
                Debug.Log(text.ToString());
            }
            int bermed = 0;
            foreach (var shed in WinterIsleMine.ShedRoofs())
            {
                float need = shed.roof + 0.9f;
                int sci = Mathf.RoundToInt((shed.at.x - X0) / Cell), scj = Mathf.RoundToInt((shed.at.y - Z0) / Cell);
                for (int sdj = -4; sdj <= 4; sdj++)
                    for (int sdi = -4; sdi <= 4; sdi++)
                    {
                        int si = sci + sdi, sj = scj + sdj;
                        if (si < 0 || sj < 0 || si > nx || sj > nz) continue;
                        int sk = sj * row + si;
                        if (float.IsNaN(height[sk])) continue;
                        Vector2 sp = At(sk);
                        // (right up to the mouth's wall, but never out over the open track: kept 6.5 m off the station's track
                        // until 2026-11-29, the heap stopped short of every mouth and its sloping side met the shed's roof in
                        // facets, the ground through the roof here and cut away there, players' F8 marks at -753, -990 and
                        // -871, -2239)
                        // (and not 2.5 m off the station's track either: that left a strip right behind the mouth's wall in
                        // the band of the shed's bore, which MarkCuts then cut, a pit behind the wall at -569, -750)
                        if (WinterIsleMine.InFrontOfMouth(sp)) continue;
                        float wanted = need - Mathf.Max(0f, (sp - shed.at).magnitude - 4.5f) * 0.55f + (Mathf.PerlinNoise(sp.x * 0.08f, sp.y * 0.08f) - 0.5f) * 0.4f;
                        if (wanted > height[sk]) { height[sk] = wanted; bermed++; }
                    }
            }
            Debug.Log("[BWM] Winter Isle: ground heaped over the mine's sheds at " + bermed + " points");
            // Each station mouth's apron: level with the station's floor from 6 m out to 1.5 m behind the mouth's wall,
            // 3 m wider than the bore each side. The 3 m grid ramped from the flat up to the heap across the wall's plane,
            // and up to half a metre of snow stood in the track's way at most mouths (WinterIsleSeams L6, 2026-11-29)
            {
                int mineAproned = 0;
                foreach (var (m, outwards, floor, shed) in WinterIsleMine.StationMouths())
                {
                    // (behind the wall only where a shed starts at the mouth: its cut and roof take the rise to the heap;
                    // in a mouth with rock over it the lowered strip let the hillside's slope down into the bore)
                    float behind = shed ? -1.5f : 0.3f;
                    Vector2 across = new Vector2(outwards.y, -outwards.x);
                    int ci = Mathf.RoundToInt((m.x - X0) / Cell), cj = Mathf.RoundToInt((m.y - Z0) / Cell);
                    for (int nj = -4; nj <= 4; nj++)
                        for (int ni = -4; ni <= 4; ni++)
                        {
                            int i2 = ci + ni, j2 = cj + nj;
                            if (i2 < 0 || j2 < 0 || i2 > nx || j2 > nz) continue;
                            int k2 = j2 * row + i2;
                            if (!(height[k2] > floor - 0.05f)) continue;
                            Vector2 d = At(k2) - m;
                            float outAlong = Vector2.Dot(d, outwards), side = Mathf.Abs(Vector2.Dot(d, across));
                            if (outAlong < behind || outAlong > 6f || side > WinterIsleMine.HalfWidth + 3f) continue;
                            height[k2] = floor - 0.05f; mineAproned++;
                        }
                }
                Debug.Log("[BWM] Winter Isle mine: the mouths' aprons lowered " + mineAproned + " points of ground to the floor");
            }
            // The railway's thin stretches of tunnel (Classify roofed them as stone galleries over a cut): where the bank
            // they need is low, the ground is heaped over them as over the mine's sheds and they are built as ordinary
            // tunnel. A gallery's walls stood 0.4 m out of the snow as flat stone (a player's F8 mark at -675, -1017).
            // Deeper dips keep their gallery. Not within a tunnel's first 16 m (the portal's hood), nor near open track.
            if (rail)
            {
                int heapedRuns = 0, galleryRuns = 0, raised = 0; float worstHeap = 0f;
                void Decide(RailLine l, List<int> run)
                {
                    float most = 0f;
                    foreach (int i in run)
                    {
                        float need = WinterIsleRail.GalleryRoofTop(l, i) + 0.6f, lowest = float.MaxValue;
                        Vector2 c = l.Flat(i), along = (l.Flat(i + 1) - l.Flat(i - 1)).normalized, side = new Vector2(along.y, -along.x);
                        for (float s = -WinterIsleRail.TunnelHalf - 3.5f; s <= WinterIsleRail.TunnelHalf + 3.51f; s += 1.5f)
                        {
                            float g = HeightAt(c + side * s);
                            lowest = Mathf.Min(lowest, float.IsNaN(g) ? 0f : g);
                        }
                        most = Mathf.Max(most, need - lowest);
                    }
                    if (most > 4f) { galleryRuns++; return; }
                    heapedRuns++; worstHeap = Mathf.Max(worstHeap, most);
                    foreach (int i in run)
                    {
                        WinterIsleRail.SetHeaped(l, i);
                        float need = WinterIsleRail.GalleryRoofTop(l, i) + 0.6f;
                        Vector2 c = l.Flat(i);
                        int ci = Mathf.RoundToInt((c.x - X0) / Cell), cj = Mathf.RoundToInt((c.y - Z0) / Cell);
                        for (int dj = -7; dj <= 7; dj++)
                            for (int di = -7; di <= 7; di++)
                            {
                                int i2 = ci + di, j2 = cj + dj;
                                if (i2 < 0 || j2 < 0 || i2 > nx || j2 > nz) continue;
                                int k2 = j2 * row + i2;
                                if (float.IsNaN(height[k2])) continue;
                                Vector2 sp = At(k2);
                                if (WinterIsleRail.NearOpenTrack(sp, 9f)) continue;
                                float d = (sp - c).magnitude;
                                float wanted = need - Mathf.Max(0f, d - WinterIsleRail.TunnelHalf - 4.5f) * 0.55f + (Mathf.PerlinNoise(sp.x * 0.08f, sp.y * 0.08f) - 0.5f) * 0.4f;
                                if (wanted > height[k2]) { height[k2] = wanted; raised++; }
                            }
                    }
                }
                foreach (RailLine l in WinterIsleRail.Lines)
                {
                    var run = new List<int>();
                    bool Gallery(int i) => l.Thin[i] && l.Kind[i] == 1 && l.Inside[i] >= 16f;
                    int first = 0;
                    if (l.Closed) { while (first < l.N && Gallery(first)) first++; if (first == l.N) first = 0; }
                    for (int s = 0; s <= l.N; s++)
                    {
                        int i = l.Closed ? l.W(first + s) : s;
                        if (s < l.N && Gallery(i)) { run.Add(i); continue; }
                        if (run.Count > 0) { Decide(l, run); run = new List<int>(); }
                    }
                }
                WinterIsleRail.RecutThin();
                // Each portal's apron: the bench carried level right up to the headwall and 2.5 m behind it, 2.5 m wider
                // than the bore each side. The bench fades over a tunnel's first 12 m, so the 3 m grid's points at the face
                // still held the hillside, and the fine ground between them and the bench stood as near-vertical facets
                // across the opening (players' F8 mark at -722, -967; the seam sweep found them at most portals)
                int aproned = 0;
                foreach (var (at, inward) in WinterIsleRail.PortalMouths())
                {
                    Vector2 m = new Vector2(at.x, at.z), across = new Vector2(inward.y, -inward.x);
                    float bench = at.y - WinterIsleRail.BenchBelow;
                    int ci = Mathf.RoundToInt((m.x - X0) / Cell), cj = Mathf.RoundToInt((m.y - Z0) / Cell);
                    for (int nj = -5; nj <= 5; nj++)
                        for (int ni = -5; ni <= 5; ni++)
                        {
                            int i2 = ci + ni, j2 = cj + nj;
                            if (i2 < 0 || j2 < 0 || i2 > nx || j2 > nz) continue;
                            int k2 = j2 * row + i2;
                            if (!(height[k2] > bench)) continue;
                            Vector2 d = At(k2) - m;
                            float along = Vector2.Dot(d, inward), side = Mathf.Abs(Vector2.Dot(d, across));
                            if (along < -7f || along > 2.5f || side > WinterIsleRail.TunnelHalf + 2.5f) continue;
                            height[k2] = bench; aproned++;
                        }
                }
                Debug.Log("[BWM] Winter Isle railway: the portals' aprons lowered " + aproned + " points of ground to the bench");
                Debug.Log("[BWM] Winter Isle railway: " + heapedRuns + " thin stretches of tunnel heaped over (banks up to " + Sdk.F(worstHeap) + " m, " + raised + " points raised), " + galleryRuns + " left as stone galleries");
            }
            float worstOver = 0f, worstUnder = 0f; Vector3 overAt = Vector3.zero, underAt = Vector3.zero;
            foreach (Vector3 st in stationTrack)
            {
                float gap = HeightAt(new Vector2(st.x, st.z)) - st.y;
                if (gap > worstOver) { worstOver = gap; overAt = st; }
                if (-gap > worstUnder) { worstUnder = -gap; underAt = st; }
            }
            Debug.Log("[BWM] Winter Isle mine stations: " + stationTrack.Count + " points of open track; the ground stands at most " + Sdk.F(worstOver) + " m over the track's floor (at " + Sdk.F(overAt.x) + ", " + Sdk.F(overAt.z)
                + ") and at most " + Sdk.F(worstUnder) + " m under it (at " + Sdk.F(underAt.x) + ", " + Sdk.F(underAt.z) + ")");
        }
        CloseCoast("the mine's snow banks");
        WinterIsleMine.MarkCuts(HeightAt);      // (the ground is final from here: where it would stand in a shed's bore it is left out)
        CrystalCavernPuzzle.MarkCuts(HeightAt);  // ...and in the mouth of the Crystal Cavern
        {
            // the grid's cells within 6 m of a cut, which the dressing keeps off (Free)
            cutNear = new bool[count];
            int near = 0;
            foreach (var cells in new[] { WinterIsleMine.CutCells(), WinterIsleRail.CutCells() })
                foreach (Vector2 c in cells)
                {
                    int ci = Mathf.RoundToInt((c.x - X0) / Cell), cj = Mathf.RoundToInt((c.y - Z0) / Cell);
                    for (int nj = -3; nj <= 3; nj++)
                        for (int ni = -3; ni <= 3; ni++)
                        {
                            int i2 = ci + ni, j2 = cj + nj;
                            if (i2 < 0 || j2 < 0 || i2 > nx || j2 > nz) continue;
                            int k2 = j2 * row + i2;
                            if (!cutNear[k2] && (At(k2) - c).magnitude < 6f) { cutNear[k2] = true; near++; }
                        }
                }
            Debug.Log("[BWM] Winter Isle: " + near + " points of ground within 6 m of a cut, kept clear of dressing");
        }
        // Woods: a few dense stands that the trails run through (alternately fir and birch), so that a walker is
        // sometimes among close trunks instead of always in the open
        var woods = new List<(Vector2 at, float radius, bool birch)>();
        foreach (var r in routes)
        {
            if (!r.trail) continue;
            for (int i = 6; i < r.points.Count - 6 && woods.Count < 28; i += 4)
            {
                Vector2 p = r.points[i];
                int k = Cell_(p);
                if (!(height[k] > 3f && height[k] < 120f) || Slope(k) > 0.4f || (p - Plaza).magnitude < 140f || (p - Lake).magnitude < LakeRadius + 60f) continue;
                bool clearOfSites = true;
                foreach (Vector3 site in b.OtherSites) if ((p - new Vector2(site.x, site.y)).magnitude < site.z + 70f) clearOfSites = false;
                if (!clearOfSites) continue;
                bool apart = true;
                foreach (var w in woods) if ((w.at - p).magnitude < 140f) apart = false;
                foreach (var c in cabins) if ((c.at - p).magnitude < 60f) apart = false;
                if (apart) woods.Add((p, 55f + 25f * Mathf.PerlinNoise(p.x * 0.01f, p.y * 0.01f), woods.Count % 3 == 1));
            }
        }
        var isletList = new List<(Vector2 at, float radius)>(islets);
        WinterIsleDressing.Dress(new WinterIsleDressing.Land
        {
            Forest = p => SkiForest(p, HeightAt(p)),
            Woods = woods,
            Islets = isletList,
            Lake = Lake,
            LakeRadius = LakeRadius,
            Height = HeightAt,
            Slope = p => Slope(Cell_(p)),
            ToShore = ToShore,
            ToPath = PathDistance,
            Free = Free,
            Beach = p => beach[Cell_(p)] > 0.35f && HeightAt(p) < 4f,
            Block = Block,
            Bank = Bank,
            X0 = X0, X1 = X1, Z0 = Z0, Z1 = Z1,
        }, dressingFile);

        // The ski face as built (after levelling, the no-walls limit and the facets): the slope down the middle run
        // every 25 m, and the ground across the bowl, so the profile can be checked against what it should be
        {
            var line = new System.Text.StringBuilder("[BWM] Winter Isle ski profile (metres from the peak: height, degrees):");
            for (float d = 40f; d <= SkiRadius + 10f; d += 25f)
            {
                Vector2 a0 = RunCentre(1, d, out _), a1 = RunCentre(1, d + 25f, out _);
                float h0 = HeightAt(a0), h1 = HeightAt(a1);
                line.Append($" {d:0}:{h0:0}/{Mathf.Atan2(h0 - h1, (a1 - a0).magnitude) * Mathf.Rad2Deg:0}");
            }
            Debug.Log(line.ToString());
            var across = new System.Text.StringBuilder("[BWM] Winter Isle bowl across at 250 m (radians off the face: height):");
            for (float o = -0.9f; o <= 0.91f; o += 0.1f)
            {
                float angle = SkiBearing - o;
                across.Append($" {o:0.0}:{HeightAt(Peak + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 250f):0}");
            }
            Debug.Log(across.ToString());
            int holes = 0;
            for (int k = 0; k < count; k++) if (float.IsNaN(height[k]) && inside[k] > 5f) holes++;
            if (holes > 0) Debug.Log("[BWM] Winter Isle: " + holes + " points well inside the coast have no height (holes in the ground)");
        }

        // 7. Mesh: only the cells with all four corners, so nothing shows under water beyond the rim.
        //    Vertex colours: red says how fresh the snow is (1 untouched, 0 a trodden path), green how much bare
        //    ground shows through (steep banks, wind-scoured knolls, heath in patches, under bushes), blue sand.
        var bareUnder = new float[count];
        foreach (var cover in WinterIsleDressing.Cover)
        {
            int r = Mathf.CeilToInt((cover.radius + 1.5f) / Cell), centre = Cell_(cover.at);
            for (int oj = -r; oj <= r; oj++)
                for (int oi = -r; oi <= r; oi++)
                {
                    int i = centre % row + oi, j = centre / row + oj;
                    if (i < 0 || j < 0 || i > nx || j > nz) continue;
                    float d = new Vector2(oi, oj).magnitude * Cell;
                    int k = j * row + i;
                    bareUnder[k] = Mathf.Max(bareUnder[k], 1f - Smooth((d - cover.radius * 0.6f) / 2.5f));
                }
        }
        // ...and two more, carried in the mesh's texture coordinates: needle litter under our conifers (x), scree at a
        // rock's foot (y)
        var under = new Vector2[count];
        void Spot(List<(Vector2 at, float radius)> list, bool needles)
        {
            foreach (var spot in list)
            {
                int r = Mathf.CeilToInt((spot.radius + 1.5f) / Cell), centre = Cell_(spot.at);
                for (int oj = -r; oj <= r; oj++)
                    for (int oi = -r; oi <= r; oi++)
                    {
                        int i = centre % row + oi, j = centre / row + oj;
                        if (i < 0 || j < 0 || i > nx || j > nz) continue;
                        float amount = 1f - Smooth((new Vector2(oi, oj).magnitude * Cell - spot.radius * 0.6f) / 2.5f);
                        int k = j * row + i;
                        under[k] = needles ? new Vector2(Mathf.Max(under[k].x, amount), under[k].y) : new Vector2(under[k].x, Mathf.Max(under[k].y, amount));
                    }
            }
        }
        Spot(WinterIsleDressing.Needles, true);
        Spot(WinterIsleDressing.Scree, false);
        // ...and a negative x marks groomed piste (no conifer stands on one), which the ground shader draws as corduroy
        for (int k = 0; k < count; k++)
        {
            if (under[k].x > 0.02f || !(height[k] > 4f)) continue;
            Vector2 p = At(k);
            float piste = MountainHeight(p) > 4f ? Groomed(p) : 0f;      // (corduroy on the runs only: in the open bowl and on the banks it read as stripes everywhere)
            if (piste > 0f) under[k] = new Vector2(-piste, under[k].y);
        }
        var tint = new Color[count];
        var land = new float[count];
        float top = float.MinValue; Vector2 topAt = Vector2.zero;
        for (int k = 0; k < count; k++)
        {
            land[k] = height[k] > 0.2f ? height[k] : float.NaN;
            if (float.IsNaN(height[k])) continue;
            Vector2 p = At(k);
            if (height[k] > top) { top = height[k]; topAt = p; }
            int i = k % row, j = k / row;
            float around = 0f; int n = 0;
            for (int o = -3; o <= 3; o += 6)
            {
                if (i + o >= 0 && i + o <= nx && !float.IsNaN(height[k + o])) { around += height[k + o]; n++; }
                if (j + o >= 0 && j + o <= nz && !float.IsNaN(height[k + o * row])) { around += height[k + o * row]; n++; }
            }
            float convex = n > 0 ? height[k] - around / n : 0f;
            float slope = Slope(k);
            // on steep rock, gullies and couloirs at a larger scale too (24 m round), where snow collects
            float form = 0.5f + convex * 0.11f;
            float steepRock = Smooth((slope - 0.7f) / 0.3f);
            if (steepRock > 0f)
            {
                float wide = 0f; int wn = 0;
                for (int o = -8; o <= 8; o += 16)
                {
                    if (i + o >= 0 && i + o <= nx && !float.IsNaN(height[k + o])) { wide += height[k + o]; wn++; }
                    if (j + o >= 0 && j + o <= nz && !float.IsNaN(height[k + o * row])) { wide += height[k + o * row]; wn++; }
                }
                if (wn > 0) form += (height[k] - wide / wn) * 0.035f * steepRock;
            }
            float heath = Smooth((Mathf.PerlinNoise(p.x * 0.035f + 7.7f, p.y * 0.035f + 2.2f) - 0.58f) / 0.12f) * 0.6f * (1f - Smooth((height[k] - 28f) / 14f));
            float shoreline = height[k] > 0f && height[k] < 1.4f ? 0.55f * (1f - beach[k]) * Smooth((Mathf.PerlinNoise(p.x * 0.022f + 8.8f, p.y * 0.022f + 1.9f) - 0.38f) / 0.25f) : 0f;      // in stretches: elsewhere snow lies to the water
            float underTrees = bareUnder[k] * (height[k] > 150f ? 0.25f : 0.8f);      // (high on the mountain the litter under the trees showed from the air as grey smears along the tree line)
            float bare = Mathf.Clamp01(Mathf.Clamp01((slope - 0.45f) * 1.2f) * 0.3f + Mathf.Clamp01(convex * 0.15f) + heath + underTrees + shoreline) * (1f - trodden[k]);
            float worn = trodden[k] * Smooth((Mathf.PerlinNoise(p.x * 0.08f + 3.1f, p.y * 0.08f + 7.3f) - 0.4f) / 0.3f) * 0.6f;      // trodden through to the ground in places
            // ...and beside the trails the snow lies thin in patches, the earth and litter showing (where walkers look)
            float beside = (1f - Smooth((PathDistance(p) - 2.5f) / 9f)) * (1f - trodden[k]) * Smooth((Mathf.PerlinNoise(p.x * 0.065f + 41.7f, p.y * 0.065f + 9.3f) - 0.48f) / 0.14f) * 0.8f;
            bare = Mathf.Max(bare, Mathf.Max(worn, beside));
            if (under[k].x < 0f) bare *= 1f + under[k].x;      // a groomed piste is snow all over
            else if (MountainHeight(At(k)) > 4f && Piste(At(k)) > 0.001f) bare *= 0.25f;      // ...and so is its edge under the trees
            float sand = beach[k] * (1f - Smooth((height[k] - 0.4f) / 0.8f));      // a strip by the water; above it the beach lies under snow
            tint[k] = new Color(1f - trodden[k], bare, sand, Mathf.Clamp01(form));      // alpha: hollow (0) .. crest (1)
        }
        bool Whole(int i, int j) { int k = j * row + i; return !float.IsNaN(height[k]) && !float.IsNaN(height[k + 1]) && !float.IsNaN(height[k + row]) && !float.IsNaN(height[k + row + 1]); }
        float area = 0f;
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int k = j * row + i;
                if (height[k] > 0f && height[k + 1] > 0f && height[k + row] > 0f && height[k + row + 1] > 0f) area += Cell * Cell;
            }

        // The mesh is twice as fine as the grid (1.5 m) and follows HeightAt. It is the collider too, so players
        // walk on exactly what they see. Colours are the grid's, blended.
        const int Sub = 2;
        int fw = nx * Sub + 1;
        var fineIndex = new int[fw * (nz * Sub + 1)];
        for (int f = 0; f < fineIndex.Length; f++) fineIndex[f] = -1;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var colors = new List<Color>();
        var tris = new List<int>();
        float pizzaLevel = HeightAt(Summit);
        float airstripLevel = HeightAt(WinterIsleAirport.StripAt(WinterIsleAirport.StripFrom, 0f));      // (its deck's top: WinterIsleAirport.Build)
        int Vertex(int fi, int fj, int ci, int cj)      // the fine vertex at (fi, fj), made when first asked for; (ci, cj) is a whole cell it is in
        {
            int f = fj * fw + fi;
            if (fineIndex[f] >= 0) return fineIndex[f];
            float tx = (float)(fi - ci * Sub) / Sub, tz = (float)(fj - cj * Sub) / Sub;
            int k = cj * row + ci;
            var p = new Vector2(X0 + fi * Cell / Sub, Z0 + fj * Cell / Sub);
            fineIndex[f] = verts.Count;
            float y = HeightIn(ci, cj, tx, tz);
            // in a site whose puzzle stands on a pad, the ground is drawn 4 cm under the pad's top (the pad's edge stood
            // 0.25-0.3 m out of the snow, its sides and its own snow showing: a player's F8 mark at Midnight Finale); the
            // height grid (and so every puzzle's root) keeps the flat's level
            foreach (var fp in flatPad)
            {
                var fl = flats[fp.Key];
                float d = (p - fl.at).magnitude;
                if (d < fl.radius + fl.blend) y += (fp.Value - 0.04f) * (1f - Smooth((d - fl.radius) / fl.blend));
            }
            // under Cast Iron Pizza's terrace (its top is the summit's level, as the plateau's ground is) the ground is
            // drawn 4 cm lower at the terrace's edge and 0.45 m lower from 1.5 m in: level with it, the snow fought the
            // paving for every pixel, and at the plateau's edge 40 m out the ground's curve rises a little before it
            // falls, which stood as a mound of snow on the kitchen's floor (a player's F8 marks, 2026-12-07)
            {
                Vector2 rel = p - Summit;
                float u = Vector2.Dot(rel, SummitTerrace.Out), v = Mathf.Abs(Vector2.Dot(rel, SummitTerrace.Side));
                float inside = Mathf.Min(Mathf.Min(u - SummitTerrace.TerraceFrom, SummitTerrace.TerraceTo - u), SummitTerrace.TerraceHalf - v);
                if (inside >= 0f) y = Mathf.Min(y, pizzaLevel - 0.04f - 0.41f * Smooth(inside / 1.5f));
            }
            // ...and under the summit's airstrip deck, the same way, and easing down to its level within 1 m outside it: at the
            // plateau's edge, where the deck begins, the ground's curve rose to 0.46 m over the deck and lay over its first
            // marks (the clip check, 2026-12-12)
            {
                float outside = WinterIsleAirport.StripOutside(p);
                if (outside < 1f) y = Mathf.Min(y, airstripLevel - 0.04f + (outside > 0f ? 0.6f * Smooth(outside) : -0.41f * Smooth(-outside / 1.5f)));
            }
            y = KeepOffTops(p, y);
            verts.Add(new Vector3(p.x - root.x, y - root.y, p.y - root.z));
            uvs.Add(Vector2.Lerp(Vector2.Lerp(under[k], under[k + 1], tx), Vector2.Lerp(under[k + row], under[k + row + 1], tx), tz));
            colors.Add(Color.Lerp(Color.Lerp(tint[k], tint[k + 1], tx), Color.Lerp(tint[k + row], tint[k + row + 1], tx), tz));
            return fineIndex[f];
        }
        int fineCols = nx * Sub, fineRows = nz * Sub;
        var fineKept = new bool[fineCols * fineRows];
        var fineCut = new bool[fineCols * fineRows];
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                if (!Whole(i, j)) continue;
                for (int sj = 0; sj < Sub; sj++)
                    for (int si = 0; si < Sub; si++)
                    {
                        int fi = i * Sub + si, fj = j * Sub + sj;
                        Vector2 fineAt = new Vector2(X0 + (fi + 0.5f) * Cell / Sub, Z0 + (fj + 0.5f) * Cell / Sub);
                        if (WinterIsleMine.InCut(fineAt) || WinterIsleRail.InCut(fineAt)) { fineCut[fj * fineCols + fi] = true; continue; }      // the mine's open cuts, the railway's portals
                        fineKept[fj * fineCols + fi] = true;
                        int a = Vertex(fi, fj, i, j), bb = Vertex(fi + 1, fj, i, j), c = Vertex(fi, fj + 1, i, j), d = Vertex(fi + 1, fj + 1, i, j);
                        tris.Add(a); tris.Add(c); tris.Add(bb);
                        tris.Add(bb); tris.Add(c); tris.Add(d);
                    }
            }
        {
            // the ground as drawn, for the build's checks of its edges (WinterIsleSeams, run when every piece is built)
            var fineHeights = new float[fw * (fineRows + 1)];
            for (int f = 0; f < fineHeights.Length; f++) fineHeights[f] = fineIndex[f] >= 0 ? verts[fineIndex[f]].y + root.y : float.NaN;
            WinterIsleSeams.SetGround(X0, Z0, Cell / Sub, fineCols, fineRows, fineKept, fineCut, fineHeights);
        }
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();      // over the whole island, so the tiles below share their seam normals
        var normals = mesh.normals;
        Object.DestroyImmediate(mesh);

        // The ground goes in as tiles of TileCells x TileCells cells (each well under 65,535 vertices) rather than one
        // mesh: as one mesh, the game left out whole stretches of it near a player standing on them.
        const int TileCells = 96;
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("Island t:Mesh", new[] { "Assets/Puzzles/WinterIsle/Meshes" }))
        {
            string old = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(old).StartsWith("Island")) UnityEditor.AssetDatabase.DeleteAsset(old);
        }
        Material groundMaterial = b.ShaderMaterial("BWM/Snow", "Snow", m => { m.SetFloat("_RockLine", 0.6f); m.SetFloat("_RockTiling", 0.3f); m.SetVector("_PisteCentre", new Vector4(Peak.x, 0f, Peak.y, 0f)); Kit.SetSnowMaps(m); });
        int tiles = 0;
        for (int tj = 0; tj * TileCells < nz; tj++)
            for (int ti = 0; ti * TileCells < nx; ti++)
            {
                var local = new Dictionary<int, int>();
                var tv = new List<Vector3>(); var tn = new List<Vector3>(); var tu = new List<Vector2>(); var tc = new List<Color>(); var tt = new List<int>();
                int Local(int g)
                {
                    if (local.TryGetValue(g, out int l)) return l;
                    l = tv.Count; local[g] = l;
                    tv.Add(verts[g]); tn.Add(normals[g]); tu.Add(uvs[g]); tc.Add(colors[g]);
                    return l;
                }
                for (int j = tj * TileCells; j < Mathf.Min(nz, (tj + 1) * TileCells); j++)
                    for (int i = ti * TileCells; i < Mathf.Min(nx, (ti + 1) * TileCells); i++)
                    {
                        if (!Whole(i, j)) continue;
                        for (int sj = 0; sj < Sub; sj++)
                            for (int si = 0; si < Sub; si++)
                            {
                                int f = (j * Sub + sj) * fw + i * Sub + si;
                                Vector2 fineAt = new Vector2(X0 + (i * Sub + si + 0.5f) * Cell / Sub, Z0 + (j * Sub + sj + 0.5f) * Cell / Sub);
                                if (WinterIsleMine.InCut(fineAt) || WinterIsleRail.InCut(fineAt)) continue;
                                int a = fineIndex[f], bb = fineIndex[f + 1], c = fineIndex[f + fw], d = fineIndex[f + fw + 1];
                                tt.Add(Local(a)); tt.Add(Local(c)); tt.Add(Local(bb));
                                tt.Add(Local(bb)); tt.Add(Local(c)); tt.Add(Local(d));
                            }
                    }
                if (tt.Count == 0) continue;
                var tile = new Mesh();
                tile.SetVertices(tv); tile.SetNormals(tn); tile.SetUVs(0, tu); tile.SetColors(tc);
                tile.SetTriangles(tt, 0);
                tile.RecalculateBounds();
                b.MeshPiece("Island " + ti + "-" + tj, tile, groundMaterial);
                tiles++;
            }

        // 7a2. Lids over the sheds: the ground left out over a shed's bore (MarkCuts) is drawn again as a mesh of its own,
        //      its corners at the ground's own heights but never under 0.35 m over the tube's crown, with a side down to the
        //      ground wherever a corner was lifted next to ground that is drawn. Left out, the bank stood round a trench
        //      behind mine mouths 8, 9 and 11 whose rim stood over the wall's cap, and the tunnel showed under it (the seam
        //      check's uncovered cut edges). As its own mesh it moves no corner of the ground itself: lifting the ground's
        //      corners instead made a slope of snow through the openings. Not named "Island": Unstuck takes "Island ..."
        //      over a player's head for the ground.
        {
            var lv = new List<Vector3>(); var lu = new List<Vector2>(); var lc = new List<Color>(); var lt = new List<int>();
            int lidCells = 0, skirtEdges = 0;
            for (int sfj = 0; sfj < fineRows; sfj++)
                for (int sfi = 0; sfi < fineCols; sfi++)
                {
                    if (!fineCut[sfj * fineCols + sfi]) continue;
                    var shedMid = new Vector2(X0 + (sfi + 0.5f) * Cell / Sub, Z0 + (sfj + 0.5f) * Cell / Sub);
                    if (!ShedLid(shedMid)) continue;
                    int sci = sfi / Sub, scj = sfj / Sub;
                    if (!Whole(sci, scj)) continue;
                    int[] shedG = { Vertex(sfi, sfj, sci, scj), Vertex(sfi + 1, sfj, sci, scj), Vertex(sfi, sfj + 1, sci, scj), Vertex(sfi + 1, sfj + 1, sci, scj) };
                    var drawnY = new float[4]; var lidY = new float[4];
                    for (int sq = 0; sq < 4; sq++)
                    {
                        var shedCp = new Vector2(X0 + (sfi + (sq & 1)) * Cell / Sub, Z0 + (sfj + (sq >> 1)) * Cell / Sub);
                        drawnY[sq] = verts[shedG[sq]].y;
                        lidY[sq] = Mathf.Max(drawnY[sq], WinterIsleMine.FloorNear(shedCp) + WinterIsleMine.Crown + 0.35f - root.y);
                    }
                    int l0 = lv.Count;
                    for (int sq = 0; sq < 4; sq++) { lv.Add(new Vector3(verts[shedG[sq]].x, lidY[sq], verts[shedG[sq]].z)); lu.Add(uvs[shedG[sq]]); lc.Add(colors[shedG[sq]]); }
                    lt.Add(l0); lt.Add(l0 + 2); lt.Add(l0 + 1);
                    lt.Add(l0 + 1); lt.Add(l0 + 2); lt.Add(l0 + 3);
                    lidCells++;
                    void Skirt(int sk0, int sk1, int snfi, int snfj)
                    {
                        if (snfi < 0 || snfj < 0 || snfi >= fineCols || snfj >= fineRows || !fineKept[snfj * fineCols + snfi]) return;
                        if (lidY[sk0] - drawnY[sk0] < 0.02f && lidY[sk1] - drawnY[sk1] < 0.02f) return;
                        // (none in the bore: at a mouth the ground just behind the wall lies at the floor, and a side down to it
                        // hung across the tunnel; that edge is under the wall's cap and over the lining)
                        for (float sf = 0.1f; sf < 1f; sf += 0.4f)
                        {
                            Vector3 wa = new Vector3(verts[shedG[sk0]].x, Mathf.Lerp(drawnY[sk0], lidY[sk0], sf), verts[shedG[sk0]].z) + root;
                            Vector3 wb = new Vector3(verts[shedG[sk1]].x, Mathf.Lerp(drawnY[sk1], lidY[sk1], sf), verts[shedG[sk1]].z) + root;
                            if (WinterIsleMine.InBore(wa, 2.6f, 0.5f) || WinterIsleMine.InBore(wb, 2.6f, 0.5f)) return;
                        }
                        // (both ways round, each way on corners of its own: on shared corners the two faces' normals cancelled
                        // to nothing, the ground's shader made NaN of it, and the game's bloom spread each such pixel into a
                        // glowing disc: the players' "circles of light" of 2026-12-12, seen from far off as they moved)
                        for (int way = 0; way < 2; way++)
                        {
                            int s0 = lv.Count;
                            lv.Add(new Vector3(verts[shedG[sk0]].x, lidY[sk0], verts[shedG[sk0]].z)); lv.Add(new Vector3(verts[shedG[sk1]].x, lidY[sk1], verts[shedG[sk1]].z));
                            lv.Add(new Vector3(verts[shedG[sk1]].x, drawnY[sk1], verts[shedG[sk1]].z)); lv.Add(new Vector3(verts[shedG[sk0]].x, drawnY[sk0], verts[shedG[sk0]].z));
                            foreach (int sq in new[] { sk0, sk1, sk1, sk0 }) { lu.Add(uvs[shedG[sq]]); lc.Add(colors[shedG[sq]]); }
                            if (way == 0) { lt.Add(s0); lt.Add(s0 + 1); lt.Add(s0 + 2); lt.Add(s0); lt.Add(s0 + 2); lt.Add(s0 + 3); }
                            else { lt.Add(s0); lt.Add(s0 + 2); lt.Add(s0 + 1); lt.Add(s0); lt.Add(s0 + 3); lt.Add(s0 + 2); }
                        }
                        skirtEdges++;
                    }
                    Skirt(0, 1, sfi, sfj - 1);
                    Skirt(2, 3, sfi, sfj + 1);
                    Skirt(0, 2, sfi - 1, sfj);
                    Skirt(1, 3, sfi + 1, sfj);
                }
            if (lt.Count > 0)
            {
                var lidMesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                lidMesh.SetVertices(lv); lidMesh.SetUVs(0, lu); lidMesh.SetColors(lc); lidMesh.SetTriangles(lt, 0);
                lidMesh.RecalculateNormals(); lidMesh.RecalculateBounds();
                Vector3[] lidN = lidMesh.normals; int lidFixed = 0;
                for (int ln = 0; ln < lidN.Length; ln++) if (lidN[ln].sqrMagnitude < 0.25f) { lidN[ln] = Vector3.up; lidFixed++; }      // (a corner of no face with area)
                if (lidFixed > 0) lidMesh.normals = lidN;
                Debug.Log("[BWM] Winter Isle: shed lids' corners with no normal of their own, pointed up: " + lidFixed);
                b.MeshPiece("Shed Lids", lidMesh, groundMaterial);
            }
            Debug.Log("[BWM] Winter Isle: the ground over the sheds drawn as lids: " + lidCells + " cells, " + skirtEdges + " sides down to the ground");
        }

        // 7b. Scatter: what breaks the snow's surface at the height of a walker's eye (60 cm above it). Drift lumps
        //     and sharp-crested ridges lying with the wind, tussocks of dry grass, fallen sticks, stones and pebbles.
        //     None is solid. Drifts are built into the pack as a few large meshes by district; the rest are a few
        //     models drawn where the build's list says (see below).
        {
            var random = new System.Random(77031);
            float Rs(float lo, float hi) => lo + (hi - lo) * (float)random.NextDouble();
            int Region(Vector2 p) => Mathf.Clamp((int)((p.y - Z0) / 290f), 0, 9) * 16 + Mathf.Clamp((int)((p.x - X0) / 290f), 0, 15);
            var lumpVerts = new Dictionary<int, List<Vector3>>();
            var lumpTris = new Dictionary<int, List<int>>();
            var lumpRims = new Dictionary<int, List<int>>();      // each drift's outer ring: its normals are the ground's, so no seam shows
            // each point's drift (BWM/Snowy's _Drift: uv1 = the drift's height, this point's height above the ground, the
            // drift's middle's x and z), so Winter Walk's weather can sink it, raise it and part it under walkers
            var lumpUvs = new Dictionary<int, List<Vector4>>();
            var driftText = new System.Text.StringBuilder("# the island's drifts, written by WinterIslePuzzle's build: x, z of the middle, length, width, height, ridge (1), the wind's way x, z\n");
            // Tussocks, sticks and stones are not built into the pack one by one (that was 49 million vertices, kept
            // twice in memory: 4.7 GB, and half of it video memory). The pack carries a few models of each, and
            // WinterIsle.scatter beside the Winter Walk plugin lists where each stands; Winter Walk (Scatter.cs) draws the
            // ones near the camera, instanced.
            var scatterModels = new List<(string name, MeshBuilder mesh, bool grass)>();
            var scatterPlaces = new List<(int model, Vector3 at, Quaternion turn, float scale)>();
            Vector3 World(Vector2 p, float lift) => new Vector3(p.x, HeightAt(p) + lift, p.y);
            Vector3 On(Vector2 p, float lift) => new Vector3(p.x - root.x, HeightAt(p) + lift - root.y, p.y - root.z);
            Vector2 wind = new Vector2(0.8f, -0.6f), cross = new Vector2(0.6f, 0.8f);
            int lumps = 0, tufts = 0, sticks = 0, stones = 0;
            var straw = new Color(0.86f, 0.74f, 0.42f); var dryStraw = new Color(0.6f, 0.5f, 0.28f);
            var wood = new Color(0.44f, 0.33f, 0.22f); var granite = new Color(0.46f, 0.41f, 0.36f);      // (dark wood in shade reads as a black slit)
            void Stick(MeshBuilder mb, Vector3 from, Vector3 to, float thick)      // a round stick (five sides), tapering
            {
                Vector3 dir = (to - from).normalized;
                Vector3 u = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(u, dir);
                for (int sd = 0; sd < 5; sd++)
                {
                    float t0 = 2f * Mathf.PI * sd / 5f + Mathf.PI * 0.3f, t1 = 2f * Mathf.PI * (sd + 1) / 5f + Mathf.PI * 0.3f;
                    Vector3 d0 = u * Mathf.Cos(t0) + v * Mathf.Sin(t0), d1 = u * Mathf.Cos(t1) + v * Mathf.Sin(t1);
                    mb.Quad(from + d0 * thick, from + d1 * thick, to + d1 * thick * 0.55f, to + d0 * thick * 0.55f, wood * Rs(0.85f, 1.15f));
                }
            }
            // The models. Stones: 1 m across, placed at their real size (6 to 34 cm); their crowns catch snow
            const int StoneModels = 5, StickModels = 6, GrassHeights = 4;
            int firstStone = scatterModels.Count;
            for (int sv = 0; sv < StoneModels; sv++)
            {
                var mb = new MeshBuilder();
                float tall = Rs(0.5f, 0.9f), spin = Rs(0f, 6.28f);
                Vector3 foot = new Vector3(0f, -0.15f, 0f), crown = foot + Vector3.up * tall + new Vector3(Rs(-0.3f, 0.3f), 0f, Rs(-0.3f, 0.3f));
                Color col = granite * (0.8f + 0.35f * sv / (StoneModels - 1f));
                const int sides = 9;      // (round: five-sided stones read as flat chips)
                var rim = new Vector3[sides];
                var shoulder = new Vector3[sides];
                for (int sd = 0; sd < sides; sd++)
                {
                    float sa = spin + sd * 2f * Mathf.PI / sides;
                    rim[sd] = foot + new Vector3(Mathf.Cos(sa), 0f, Mathf.Sin(sa)) * Rs(0.88f, 1.1f);
                    shoulder[sd] = Vector3.Lerp(rim[sd], crown, 0.5f) + Vector3.up * tall * 0.32f;
                }
                for (int sd = 0; sd < sides; sd++)
                {
                    int nxt = (sd + 1) % sides;
                    mb.Quad(rim[sd], rim[nxt], shoulder[nxt], shoulder[sd], col);
                    mb.Tri(shoulder[sd], crown, shoulder[nxt], col * 1.05f);
                }
                scatterModels.Add(("Stone " + sv, mb, false));
            }
            // Sticks: 1 m long along x, with no twig, one or two; placed at their real length between two points of ground
            int firstStick = scatterModels.Count;
            for (int sv = 0; sv < StickModels; sv++)
            {
                var mb = new MeshBuilder();
                Vector3 a0 = new Vector3(-0.5f, 0f, 0f), a1 = new Vector3(0.5f, 0f, 0f);
                float thick = Rs(0.017f, 0.03f);
                Stick(mb, a0, a1, thick);
                for (int tw = 0; tw < sv % 3; tw++)
                {
                    Vector3 fork = Vector3.Lerp(a0, a1, Rs(0.3f, 0.8f));
                    Vector3 off = Quaternion.Euler(0f, Rs(25f, 60f) * (tw % 2 == 0 ? 1f : -1f), 0f) * Vector3.right;
                    Stick(mb, fork, fork + (off + Vector3.up * Rs(0.1f, 0.5f)).normalized * Rs(0.2f, 0.4f), thick * 0.5f);
                }
                scatterModels.Add(("Stick " + sv, mb, false));
            }
            // Dry grass: a tussock standing through the snow, a spray of blades. Three kinds (stiff upright blades,
            // arching grass, seed stalks) at four heights, placed at 0.7 to 1.3 times their size
            int firstGrass = scatterModels.Count;
            for (int gv = 0; gv < 3 * GrassHeights; gv++)
            {
                var gb = new MeshBuilder();
                int kind = gv % 3;
                float tallest = new[] { 0.2f, 0.34f, 0.48f, 0.62f }[gv / 3];
                Vector3 foot = new Vector3(0f, -0.04f, 0f);
                int blades = random.Next(24, 36);      // a full clump of thin blades, not a few flat ones
                if (kind == 1)
                {
                    for (int bl = 0; bl < blades; bl++)
                    {
                        float a = Rs(0f, Mathf.PI * 2f), tall = tallest * Rs(0.4f, 0.9f);
                        var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        var edge = new Vector3(-outward.z, 0f, outward.x) * Rs(0.008f, 0.016f);
                        Vector3 root0 = foot + outward * Rs(0f, 0.08f);
                        Vector3 bend = root0 + Vector3.up * tall * 0.75f + outward * tall * Rs(0.2f, 0.45f);
                        Vector3 tip = bend + Vector3.down * tall * Rs(0.2f, 0.5f) + outward * tall * Rs(0.35f, 0.6f);
                        Color blade = Color.Lerp(straw, dryStraw, Rs(0f, 1f));
                        Color bleached = Color.Lerp(blade, new Color(0.92f, 0.86f, 0.7f), 0.45f);
                        gb.TriColors(root0 - edge, root0 + edge, bend + edge * 0.6f, blade * 0.55f, blade * 0.55f, blade);
                        gb.TriColors(root0 - edge, bend + edge * 0.6f, bend - edge * 0.6f, blade * 0.55f, blade, blade);
                        gb.TriColors(bend - edge * 0.6f, bend + edge * 0.6f, tip, blade, blade, bleached);
                    }
                }
                else if (kind == 2)
                {
                    int stalks = random.Next(8, 14);
                    for (int bl = 0; bl < stalks; bl++)
                    {
                        float a = Rs(0f, Mathf.PI * 2f), tall = tallest * Rs(0.9f, 1.5f);
                        var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        var edge = new Vector3(-outward.z, 0f, outward.x) * 0.006f;
                        Vector3 root0 = foot + outward * Rs(0f, 0.12f), tip = root0 + Vector3.up * tall + outward * tall * Rs(0.05f, 0.3f);
                        Color stalk = Color.Lerp(straw, dryStraw, Rs(0f, 1f)) * 0.8f;
                        gb.TriColors(root0 - edge, root0 + edge, tip, stalk * 0.6f, stalk * 0.6f, stalk);
                        // a seed head: a slim pale tassel drooping from the top (a dark diamond read as a cut-out)
                        Vector3 droopTo = tip + ((tip - root0).normalized * 0.04f + outward * 0.07f + Vector3.down * 0.05f), side = edge * 1.6f;
                        Color seed = Color.Lerp(stalk, new Color(0.85f, 0.78f, 0.62f), 0.5f);
                        gb.TriColors(tip - side, tip + side, droopTo, seed, seed, seed * 0.9f);
                    }
                }
                else
                {
                    for (int bl = 0; bl < blades; bl++)
                    {
                        float a = Rs(0f, Mathf.PI * 2f), lean = Rs(0.15f, 1.3f), tall = tallest * Rs(0.35f, 1f);
                        var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        var edge = new Vector3(-outward.z, 0f, outward.x) * Rs(0.006f, 0.014f);
                        Vector3 root0 = foot + outward * Rs(0f, 0.1f), tip = root0 + Vector3.up * tall + outward * (tall * lean);
                        Color blade = Color.Lerp(straw, dryStraw, Rs(0f, 1f));
                        gb.TriColors(root0 - edge, root0 + edge, tip, blade * 0.55f, blade * 0.55f, Color.Lerp(blade, new Color(0.92f, 0.86f, 0.7f), 0.45f));      // dark at the root, bleached at the tip; drawn from both sides (Cull off)
                    }
                }
                scatterModels.Add(("Grass " + gv, gb, true));
            }
            void PlaceStone(Vector2 at, float radius)
            {
                scatterPlaces.Add((firstStone + random.Next(StoneModels), World(at, 0f), Quaternion.Euler(0f, Rs(0f, 360f), 0f), radius));
            }
            for (float z = Z0 + 2f; z < Z1; z += 2f)
                for (float x = X0 + 2f; x < X1; x += 2f)
                {
                    var p = new Vector2(x + Rs(-1f, 1f), z + Rs(-1f, 1f));
                    int k = Cell_(p);
                    float roll = Rs(0f, 1f), roll2 = Rs(0f, 1f);
                    if (!(height[k] > 0.9f) || !Free(p, -1.9f)) continue;
                    float byPath = 0.7f + 2.4f * (1f - Smooth((PathDistance(p) - 3f) / 22f));      // most where walkers look
                    int region = Region(p);
                    float slope = Slope(k);
                    bool onSand = beach[k] > 0.35f && height[k] < 1.1f;
                    // fields of lumps here, smooth snow there
                    float field = Mathf.PerlinNoise(p.x * 0.023f + 51.7f, p.y * 0.023f + 14.2f);
                    if (!onSand && slope < 0.5f && roll < 0.06f + 0.22f * Smooth((field - 0.38f) / 0.3f))
                    {
                        // a drift: a low teardrop, blunt end to the wind, tail trailing downwind; one in three is a
                        // narrow ridge with a sharp crest (sastrugi)
                        bool ridge = random.Next(3) == 0;
                        float length = ridge ? Rs(2.5f, 7f) : Rs(1.2f, 4.6f), width = length * (ridge ? Rs(0.14f, 0.24f) : Rs(0.32f, 0.55f));
                        float tall = Mathf.Min(ridge ? 0.5f : 0.6f, width * (ridge ? Rs(0.4f, 0.6f) : Rs(0.26f, 0.42f)));
                        if (!lumpVerts.TryGetValue(region, out List<Vector3> lv)) { lv = lumpVerts[region] = new List<Vector3>(); lumpTris[region] = new List<int>(); lumpRims[region] = new List<int>(); lumpUvs[region] = new List<Vector4>(); }
                        List<int> lt = lumpTris[region];
                        List<Vector4> lu = lumpUvs[region];
                        // (finer since 2026-11-30, when walkers began to cut through drifts: a trench is about as wide as
                        // the points are apart)
                        int rings = length > 2.6f ? 9 : 7;
                        const int segments = 22;      // (round: a ten-sided drift showed its straight edges at a walker's feet)
                        // (not over the mine's cuts: the ground is left out there, and a drift would hang in the bore)
                        int first = lv.Count, firstRim = lumpRims[region].Count;
                        bool overCut = WinterIsleMine.InCut(p);
                        lv.Add(On(p, tall)); lu.Add(new Vector4(tall, tall, p.x, p.y));
                        for (int r = 1; r <= rings; r++)
                            for (int sg = 0; sg < segments; sg++)
                            {
                                float t = (float)r / rings, a = 2f * Mathf.PI * sg / segments;
                                float downwind = Mathf.Cos(a) * length * 0.5f * (Mathf.Cos(a) > 0f ? 1.45f : 0.6f), sideways = Mathf.Sin(a) * width * 0.5f;
                                float wobble = 0.85f + 0.3f * Mathf.PerlinNoise(p.x * 0.7f + Mathf.Cos(a) * 1.3f, p.y * 0.7f + Mathf.Sin(a) * 1.3f);
                                Vector2 q = p + (wind * downwind + cross * sideways) * (t * wobble);
                                if (WinterIsleMine.InCut(q)) overCut = true;
                                float c = Mathf.Max(0f, Mathf.Cos(t * Mathf.PI * 0.5f));      // (never below 0: its square root is taken for a ridge)
                                float soft = (1f - t * t) * (1f - t * t);      // a heap runs out flat into the ground, with no lip
                                if (r == rings) lumpRims[region].Add(lv.Count);
                                float lift = tall * (ridge ? c * Mathf.Sqrt(c) : soft) - (r == rings ? 0.07f : 0f);
                                lv.Add(On(q, lift)); lu.Add(new Vector4(tall, lift, p.x, p.y));
                            }
                        if (overCut) { lv.RemoveRange(first, lv.Count - first); lu.RemoveRange(first, lu.Count - first); lumpRims[region].RemoveRange(firstRim, lumpRims[region].Count - firstRim); }
                        else
                        {
                            for (int sg = 0; sg < segments; sg++) { lt.Add(first); lt.Add(first + 1 + (sg + 1) % segments); lt.Add(first + 1 + sg); }
                            driftText.Append(Sdk.F(p.x)).Append('\t').Append(Sdk.F(p.y)).Append('\t').Append(Sdk.F(length)).Append('\t').Append(Sdk.F(width)).Append('\t').Append(Sdk.F(tall))
                                .Append('\t').Append(ridge ? 1 : 0).Append('\t').Append(Sdk.F(wind.x)).Append('\t').Append(Sdk.F(wind.y)).Append('\n');
                        }
                        for (int r = 1; r < rings && !overCut; r++)
                            for (int sg = 0; sg < segments; sg++)
                            {
                                int a = first + 1 + (r - 1) * segments + sg, bb = first + 1 + (r - 1) * segments + (sg + 1) % segments;
                                int c = a + segments, d = bb + segments;
                                lt.Add(a); lt.Add(bb); lt.Add(c);
                                lt.Add(bb); lt.Add(d); lt.Add(c);
                            }
                        if (!overCut) lumps++;
                    }
                    float patch = Mathf.PerlinNoise(p.x * 0.05f + 5.9f, p.y * 0.05f + 77.3f);
                    // the wrack line: a band of driftwood and pebbles where the last high water left them
                    bool wrack = onSand && height[k] > 0.4f && height[k] < 0.8f;
                    float tuftChance = wrack ? 0.03f : (onSand ? 0.1f : 0.07f + 0.26f * Smooth((patch - 0.48f) / 0.2f) * (height[k] < 45f ? 1f : 0.3f)) * byPath;
                    if (roll2 < tuftChance)
                    {
                        // dry grass: a few tussocks standing through the snow
                        int clumps = random.Next(2, 6);
                        for (int c = 0; c < clumps; c++)
                        {
                            Vector2 at = p + new Vector2(Rs(-0.9f, 0.9f), Rs(-0.9f, 0.9f));
                            scatterPlaces.Add((firstGrass + random.Next(3 * GrassHeights), World(at, 0f), Quaternion.Euler(0f, Rs(0f, 360f), 0f), Rs(0.7f, 1.3f)));
                            tufts++;
                        }
                    }
                    else if (roll2 < tuftChance + (wrack ? 0.4f : onSand ? 0.12f : 0.2f * byPath) && slope < 0.3f)
                    {
                        // a fallen stick, half sunk, with a twig or two; its top takes the snow
                        // (each end lies on the ground where it is, so a stick never juts out of a slope or hovers over a dip)
                        float a = Rs(0f, Mathf.PI * 2f), length = Rs(0.4f, 1.4f);
                        var lie = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * length * 0.5f;
                        Vector3 a0 = World(p - lie, 0.005f), a1 = World(p + lie, 0.005f + Rs(0f, 0.05f));
                        Vector3 stickAlong = a1 - a0;
                        var stickFlat = new Vector3(stickAlong.x, 0f, stickAlong.z);
                        // (yaw then pitch, so a model's twigs stay on its upper side)
                        Quaternion turn = Quaternion.LookRotation(stickFlat.normalized, Vector3.up) * Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(0f, 0f, Mathf.Atan2(stickAlong.y, stickFlat.magnitude) * Mathf.Rad2Deg);
                        scatterPlaces.Add((firstStick + random.Next(StickModels), (a0 + a1) * 0.5f, turn, stickAlong.magnitude));
                        sticks++;
                    }
                    else if (roll2 < tuftChance + (wrack ? 0.55f : onSand ? 0.2f : 0.085f * byPath))
                    {
                        // a stone's top showing, its crown catching snow
                        PlaceStone(p, Rs(0.06f, 0.17f));      // small: anything bigger is the game's own textured rock
                        stones++;
                    }
                    else if (roll2 < tuftChance + (wrack ? 0.85f : onSand ? 0.32f : 0.105f * byPath))
                    {
                        // a patch of pebbles
                        int pebbles = random.Next(5, 12);
                        for (int pb = 0; pb < pebbles; pb++) PlaceStone(p + new Vector2(Rs(-0.7f, 0.7f), Rs(-0.7f, 0.7f)), Rs(0.04f, 0.11f));
                        stones += pebbles;
                    }
                }
            // lumps are all snow: the same shader as roofs and boughs lights them like the ground they lie on
            // (drifts sink, grow and part with the weather and walkers; scatter is buried and trodden flat: BWM/Snowy)
            Material lumpMaterial = b.ShaderMaterial("BWM/Snowy", "Drift", m => { m.SetFloat("_SnowLine", -0.5f); m.SetColor("_Tint", new Color(0.94f, 0.96f, 1f)); m.SetFloat("_Drift", 1f); m.SetFloat("_Surface", 0f); m.SetFloat("_Cull", 0f); });      // (two-sided: a trench cut through a drift shows its far wall)
            Material litterMaterial = b.ShaderMaterial("BWM/Snowy", "Litter", m => { m.SetFloat("_SnowLine", 0.7f); m.SetFloat("_SnowEdge", 0.1f); m.SetFloat("_Bury", 1f); });
            Material grassMaterial = b.ShaderMaterial("BWM/Snowy", "Dry Grass", m => { m.SetFloat("_SnowLine", 1.5f); m.SetFloat("_Through", 1f); m.SetFloat("_Cull", 0f); m.SetFloat("_Bury", 1f); });
            foreach (var kv in lumpVerts)
            {
                var lumpMesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                lumpMesh.SetVertices(kv.Value);
                lumpMesh.SetUVs(1, lumpUvs[kv.Key]);
                lumpMesh.SetTriangles(lumpTris[kv.Key], 0);
                lumpMesh.RecalculateNormals();
                // a drift's edge takes the normal of the ground it runs out into
                Vector3[] lumpNormals = lumpMesh.normals;
                foreach (int rim in lumpRims[kv.Key])
                {
                    Vector3 at = kv.Value[rim];
                    var world = new Vector2(at.x + root.x, at.z + root.z);
                    float hx = HeightAt(world + Vector2.right * 0.75f) - HeightAt(world - Vector2.right * 0.75f), hz = HeightAt(world + Vector2.up * 0.75f) - HeightAt(world - Vector2.up * 0.75f);
                    lumpNormals[rim] = new Vector3(-hx / 1.5f, 1f, -hz / 1.5f).normalized;
                }
                lumpMesh.normals = lumpNormals;
                lumpMesh.RecalculateBounds();
                Piece drifts = b.MeshPiece("Drifts " + kv.Key, lumpMesh, lumpMaterial, false);
                drifts.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;      // they are the ground: no shadow of their own
            }
            // The models ride in the pack switched off, as the firs' do ("Scatter Models"); their materials are set
            // up for instancing, which keeps the shader's instanced variants in the pack. Nothing here casts a shadow:
            // at their size it is not missed.
            litterMaterial.enableInstancing = true; grassMaterial.enableInstancing = true;
            var scatterHolder = new GameObject("Scatter Models");
            scatterHolder.transform.SetParent(b.Root.transform, false);
            scatterHolder.transform.localPosition = new Vector3(landing.x - root.x, -60f - root.y, landing.y - root.z);
            scatterHolder.SetActive(false);
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/Puzzles/WinterIsle/Meshes" }))
            {
                string oldMesh = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);      // the merged meshes of earlier builds
                string oldName = System.IO.Path.GetFileNameWithoutExtension(oldMesh);
                if (oldName.StartsWith("Grass ") || oldName.StartsWith("Litter ")) UnityEditor.AssetDatabase.DeleteAsset(oldMesh);
            }
            for (int sm = 0; sm < scatterModels.Count; sm++)
            {
                var go = new GameObject("Scatter Model " + scatterModels[sm].name);
                go.transform.SetParent(scatterHolder.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Scatter " + scatterModels[sm].name, scatterModels[sm].mesh.ToMesh());
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = scatterModels[sm].grass ? grassMaterial : litterMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // Nothing of it where the ground is left out for the mine or the cavern's mouth, nor in the mine's bore or on
            // its open track: a tussock stood in the air in a tunnel's mouth at -2400, -1226, where the ground it grew
            // on had been cut away (the lap recorded on 2026-11-28). Taken out here, after all are placed, so the
            // build's run of random numbers is what it was.
            // (2.2 m from the line's middle, and rooted up to 2 m under the track: a tussock 0.6 m below the floor at a
            // mouth still stood up through it over the rail)
            int scatterCut = scatterPlaces.RemoveAll(s => WinterIsleMine.InCut(new Vector2(s.at.x, s.at.z)) || WinterIsleMine.InBore(s.at, 2.2f, 2f));
            Debug.Log("[BWM] Winter Isle scatter: " + scatterCut + " places left out in the mine's cuts, its bore and the cavern's mouth");
            // WinterIsle.scatter: "BWSC", version, the models' names, then each place: model, position, turn, scale
            string scatterFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.scatter"));
            using (var w = new System.IO.BinaryWriter(System.IO.File.Create(scatterFile)))
            {
                w.Write(new[] { (byte)'B', (byte)'W', (byte)'S', (byte)'C' }); w.Write(1);
                w.Write(scatterModels.Count);
                foreach (var model in scatterModels) { w.Write(model.name); w.Write(model.grass); }
                w.Write(scatterPlaces.Count);
                foreach (var place in scatterPlaces)
                {
                    w.Write((byte)place.model);
                    w.Write(place.at.x); w.Write(place.at.y); w.Write(place.at.z);
                    w.Write((short)Mathf.RoundToInt(place.turn.x * 32767f)); w.Write((short)Mathf.RoundToInt(place.turn.y * 32767f));
                    w.Write((short)Mathf.RoundToInt(place.turn.z * 32767f)); w.Write((short)Mathf.RoundToInt(place.turn.w * 32767f));
                    w.Write(place.scale);
                }
            }
            System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.drifts")), driftText.ToString());
            Debug.Log("[BWM] Winter Isle scatter: " + lumps + " drifts, " + tufts + " tussocks, " + sticks + " sticks, " + stones + " stones and pebbles; " + scatterModels.Count + " models and " + scatterPlaces.Count + " places written to " + scatterFile + "; drifts in " + lumpVerts.Count + " districts");
        }

        // 8. Ice: the lake, and the creek above and below it (sheets just over the beds players walk on)
        var ice = new MeshBuilder();
        var lakeIce = new MeshBuilder();      // the lake's and the creek's: solid, players walk on them (the lake's bed lies 0.35 m under)
        var iceColor = new Color(0.62f, 0.80f, 0.93f);
        var lakeTint = new Color(1f, 1f, 1f, 1f);      // the lake's and the creek's ice is BWM/Ice now: its colour is the material's, this only a tint (2026-12-21) // (materials)
        Kit.AddDisc(lakeIce, new Vector3(Lake.x - root.x, LakeLevel - 0.3f - root.y, Lake.y - root.z), LakeRadius + 3f, 0.34f, lakeTint, 72); // (materials)
        for (int s = 0; s + 1 < Creek.Length; s++)
        {
            Vector3 a = Creek[s], c = Creek[s + 1];
            Vector2 dir = new Vector2(c.x - a.x, c.z - a.z).normalized, side = new Vector2(dir.y, -dir.x) * 4.2f;
            Vector3 A(Vector3 q, float sign) => new Vector3(q.x + side.x * sign - root.x, Mathf.Max(q.y, 0.05f) + 0.12f - root.y, q.z + side.y * sign - root.z);
            lakeIce.Quad(A(a, -1f), A(c, -1f), A(c, 1f), A(a, 1f), lakeTint); // (materials)
            lakeIce.Quad(A(a, 1f), A(c, 1f), A(c, -1f), A(a, -1f), lakeTint); // (materials)
        }
        // floes: plates of ice drifting in the bays, thickest close in, each a little tilted to the swell
        {
            var floeRandom = new System.Random(9911);
            float Rf(float lo, float hi) => lo + (hi - lo) * (float)floeRandom.NextDouble();
            int floes = 0;
            for (int tries = 0; tries < 200000 && floes < 900; tries++)
            {
                int k = floeRandom.Next(count);
                if (float.IsNaN(height[k]) || height[k] > -0.2f || beach[k] < 0.25f || inside[k] < -30f) continue;
                if (inside[k] < -10f && Rf(0f, 1f) > 0.3f) continue;      // most of them hug the shore
                Vector2 p = At(k) + new Vector2(Rf(-1.5f, 1.5f), Rf(-1.5f, 1.5f));
                float radius = Rf(0.9f, 3.6f) * Mathf.Lerp(1.2f, 0.6f, Mathf.Clamp01(-inside[k] / 30f));
                var floeSnow = new Color(0.97f, 0.98f, 1f);
                Vector3 at = new Vector3(p.x - root.x, -root.y, p.y - root.z);
                Vector2 rock = new Vector2(Rf(-5f, 5f), Rf(-5f, 5f));
                Kit.AddFloe(ice, at, radius, Rf(0.12f, 0.3f), rock, tries, iceColor, floeSnow);
                // (no floe pushed up onto another: from the air a small plate on a larger one read as a ring)
                floes++;
            }
            Debug.Log("[BWM] Winter Isle: " + coveList.Count + " coves, " + barList.Count + " sand bar, " + islets.Count + " islets, " + floes + " ice floes");
        }
        // shore ice: a ledge of ice frozen onto the shore all along the water's edge, broken into plates a few metres
        // across (snow ending straight in open water read as a hard edge)
        {
            var shoreRandom = new System.Random(4471);
            float Rs(float lo, float hi) => lo + (hi - lo) * (float)shoreRandom.NextDouble();
            var shoreSnow = new Color(0.96f, 0.97f, 1f);
            int shoreIce = 0;
            for (int sk = 0; sk < count && shoreIce < 12000; sk++)
            {
                float hk = height[sk];
                if (float.IsNaN(hk) || hk > 0.1f || hk < -0.9f) continue;
                int si = sk % row, sj = sk / row;
                bool byLand = false;
                for (int odj = -1; odj <= 1 && !byLand; odj++)
                    for (int odi = -1; odi <= 1; odi++)
                    {
                        int ni = si + odi, nj = sj + odj;
                        if (ni < 0 || nj < 0 || ni > nx || nj > nz) continue;
                        float hn = height[nj * row + ni];
                        if (!float.IsNaN(hn) && hn > 0.35f) { byLand = true; break; }
                    }
                if (!byLand || Rs(0f, 1f) > 0.72f) continue;
                Vector2 sp = At(sk) + new Vector2(Rs(-1.2f, 1.2f), Rs(-1.2f, 1.2f));
                if ((sp - Lake).magnitude < LakeRadius + 12f) continue;
                Kit.AddFloe(ice, new Vector3(sp.x - root.x, 0.02f - root.y, sp.y - root.z), Rs(1.3f, 3.2f), Rs(0.05f, 0.12f), new Vector2(Rs(-1.5f, 1.5f), Rs(-1.5f, 1.5f)), sk, iceColor, shoreSnow);
                shoreIce++;
            }
            Debug.Log("[BWM] Winter Isle: " + shoreIce + " plates of shore ice");
        }
        // (a light dusting with soft edges: with _SnowNoise 0.9 and a hard edge, half of the lake's top was crisp white blobs
        // a foot across, a player's F8 mark at -833, -1025)
        Material iceMaterial = b.ShaderMaterial("BWM/Snowy", "Ice", m => { m.SetFloat("_SnowLine", 1.06f); m.SetFloat("_SnowNoise", 0.4f); m.SetFloat("_SnowEdge", 0.22f); });
        b.MeshPiece("Ice", ice.ToMesh(), iceMaterial, false);
        // The frozen lake and the creek are real ice (BWM/Ice, as the ice island's; the final review of 2026-12-21: the lake was one flat pale-blue // (materials)
        // disc of BWM/Snowy, "the least believable" surface of the lowland): dark clear ice with white fracture walls and bubbles going down // (materials)
        // into it, the sky mirrored at a distance with a dark line of firs round it, a glitter path under a low sun, the lamps and Christmas // (materials)
        // lights mirrored at night, and snow laid in streaks down the wind that the sun takes off and a storm brings back. The sea's floes // (materials)
        // and the shore ice stay matte ("Ice", above). The piece, its name and its collider are as they were. // (materials)
        Material lakeMaterial = IceIsle.Ice(b, "Lake Ice", 2f, 1.5f, false, m => // (materials)
        { // (materials)
            m.SetColor("_Deep", new Color(0.10f, 0.26f, 0.33f)); m.SetColor("_Pale", new Color(0.80f, 0.90f, 0.94f)); // (materials)
            m.SetFloat("_Cracks", 1.15f); m.SetFloat("_Bubbles", 1f); m.SetFloat("_Depth", 0.8f); m.SetFloat("_Turquoise", 1f); m.SetFloat("_Through", 1.3f); // (materials)
            m.SetFloat("_Dust", 0.42f); m.SetFloat("_Weather", 1f); m.SetFloat("_Horizon", 0.6f); // (materials)
        }); // (materials)
        b.MeshPiece("Lake Ice", lakeIce.ToMesh(), lakeMaterial, true); // (materials)

        // 9. Our own trees: firs, slim spruces and bare birches (WinterIsleDressing.TreeModels), each model with a
        // lighter version for distance; every such tree on the island is one of them, turned and scaled a little
        // (their textures: tools/treetex.py, a 4096 px atlas of snow-laden sprays and 2048 px tiling bark)
        Material firMaterial = b.ShaderMaterial("BWM/Fir", "Fir", m => Kit.SetTreeMaps(m, "FirBark"));
        Material birchMaterial = b.ShaderMaterial("BWM/Fir", "Birch", m => Kit.SetTreeMaps(m, "BirchBark"));
        var models = new List<(Mesh near, Mesh far, float height, Material material)>();
        // where each model's sprays are, by the clump of snow they hold: Winter Walk drops that snow from them (TreeSnow)
        var boughText = new System.Text.StringBuilder("# the island firs' sprays, written by WinterIslePuzzle's build. model, clump code (Kit.AddFir), x, y, z of its middle, length, its number, its bough, its part (0 main, 1 lower layer, 2 and 3 sides), x, y, z of its start, x, y, z of its tip\n");
        int boughCount = 0;
        for (int v = 0; v < WinterIsleDressing.TreeModels.Count; v++)
        {
            var (kind, tall, seed) = WinterIsleDressing.TreeModels[v];
            var near = new MeshBuilder();
            var far = new MeshBuilder();
            if (kind == "birch") { Kit.AddBirch(near, Vector3.zero, tall, seed, 1f); Kit.AddBirch(far, Vector3.zero, tall, seed, 0.5f); }
            else
            {
                float girth = kind == "spruce" ? 0.58f : kind == "pine" ? 0.9f : 1f, clear = kind == "pine" ? 0.5f : 0f;
                var sprays = new List<Kit.FirBough>();
                Kit.AddFir(near, Vector3.zero, tall, seed, 1f, girth, clear, sprays);
                Kit.AddFir(far, Vector3.zero, tall, seed, 0.5f, girth, clear, new List<Kit.FirBough>());      // (numbered the same way; its sprays are not listed)
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                foreach (var s in sprays)
                {
                    boughText.Append(v).Append('\t').Append(s.code).Append('\t').Append(s.middle.x.ToString("0.###", inv)).Append('\t').Append(s.middle.y.ToString("0.###", inv))
                        .Append('\t').Append(s.middle.z.ToString("0.###", inv)).Append('\t').Append(s.length.ToString("0.###", inv))
                        .Append('\t').Append(s.id).Append('\t').Append(s.bough).Append('\t').Append(s.part)
                        .Append('\t').Append(s.start.x.ToString("0.###", inv)).Append('\t').Append(s.start.y.ToString("0.###", inv)).Append('\t').Append(s.start.z.ToString("0.###", inv))
                        .Append('\t').Append(s.tip.x.ToString("0.###", inv)).Append('\t').Append(s.tip.y.ToString("0.###", inv)).Append('\t').Append(s.tip.z.ToString("0.###", inv)).Append('\n');
                    boughCount++;
                }
            }
            models.Add((b.SaveMesh("Fir " + v, near.ToMesh(true)), b.SaveMesh("Fir " + v + " far", far.ToMesh(true)), tall, kind == "birch" ? birchMaterial : firMaterial));
        }
        System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.boughs")), boughText.ToString());
        Debug.Log("[BWM] Winter Isle: " + boughCount + " fir sprays listed for the falling snow");
        // The models ride in the pack switched off, far under the island; Winter Walk copies them to every place
        // the dressing list gives ("fir:<model>")
        var firModels = new GameObject("Fir Models");
        firModels.transform.SetParent(b.Root.transform, false);
        firModels.transform.localPosition = new Vector3(landing.x - root.x, -60f - root.y, landing.y - root.z);
        firModels.SetActive(false);
        for (int v = 0; v < models.Count; v++)
        {
            var model = models[v];
            var go = new GameObject("Fir Model " + v);
            go.transform.SetParent(firModels.transform, false);
            var lods = new LOD[2];
            for (int l = 0; l < 2; l++)
            {
                var part = new GameObject(l == 0 ? "Near" : "Far");
                part.transform.SetParent(go.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = l == 0 ? model.near : model.far;
                var rend = part.AddComponent<MeshRenderer>();
                rend.sharedMaterial = model.material;
                // the far version from about 300 m (a 15 m fir at the game's Very High LOD bias, 1.5), gone past about
                // 2.6 km: the near one's needle sprays cost most of the island's frame time (2026-11-22: 137 fps at the
                // east lowland with the old 0.012 / 0.002, 149 at these; the far one now reads the same at that range)
                lods[l] = new LOD(l == 0 ? 0.045f : 0.0075f, new Renderer[] { rend });
            }
            go.AddComponent<LODGroup>().SetLODs(lods);
            CapsuleCollider trunk = go.AddComponent<CapsuleCollider>();
            trunk.center = Vector3.up * (model.height * 0.3f);
            trunk.radius = model.material == birchMaterial ? 0.18f : Mathf.Max(0.25f, model.height * 0.03f);
            trunk.height = model.height * 0.6f;
        }

        // 10. The hamlet's cabins, and lanterns along the trails
        var cabinMesh = new MeshBuilder();
        var glowMesh = new MeshBuilder();
        int seedCabin = 0;
        foreach (var cabin in cabins)
        {
            float ground = Mathf.Min(HeightAt(cabin.at), Mathf.Min(HeightAt(cabin.at + Vector2.one * 3f), HeightAt(cabin.at - Vector2.one * 3f)));
            var foot = new Vector3(cabin.at.x - root.x, ground - root.y, cabin.at.y - root.z);
            // (each cabin was one solid box until 2026-11-28; now it is hollow, furnished, and solid part by part)
            var one = new MeshBuilder();      // each in its own mesh, so the lamps inside light it (a mesh takes four lights)
            Kit.FitCabin(b, Kit.AddCabin(one, glowMesh, foot, cabin.size, cabin.yaw, ++seedCabin), "Hamlet " + seedCabin, root);
            Lamp(root + Kit.AddPorchLamp(one, glowMesh, foot, cabin.size, cabin.yaw), 0.7f);
            b.MeshPiece("Cabin Hamlet " + seedCabin, one.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), false);
        }
        // Lanterns: a waymark now and then, not a street. Close together near the plaza and the hamlet, further
        // apart out on the trails, on whichever side, and never two near each other where trails share a stretch.
        // (2026-11-24: every lantern is a lamp that lights what is round it at night, see Lamps. So they also stand
        // on the paths to the puzzles, not only the trails; one stands where each puzzle's path reaches its site, one
        // by each mine station and each lift station, and six round the plaza.)
        int lanterns = 0, onPaths = 0, atSites = 0, atStations = 0, atLifts = 0, roundPlaza = 0;
        var lit = new List<Vector2>();
        var lanternRandom = new System.Random(2512);
        float Rl(float lo, float hi) => lo + (hi - lo) * (float)lanternRandom.NextDouble();
        var openTrack = new List<Vector3>(WinterIsleMine.StationTrack());
        // Ground a lantern may stand on: land, off the railway, the mine's open track, the pistes, the runways, the lake,
        // every puzzle's site and the cabins (and, for one along a path, clear of the stations and other structures)
        bool LanternSpot(Vector2 q, bool clearOfStructures = true)
        {
            if (q.x < X0 + 6f || q.x > X1 - 6f || q.y < Z0 + 6f || q.y > Z1 - 6f) return false;
            float g = HeightAt(q);
            if (float.IsNaN(g) || g < 0.8f) return false;
            if (railClear[Cell_(q)] < 2.5f || WinterIsleRail.InCut(q) || WinterIsleMine.InCut(q)) return false;
            if (MountainHeight(q) > 4f && Piste(q) > 0.2f) return false;
            if (WinterIsleAirport.Outside(q) < 3f || WinterIsleAirport.StripOutside(q) < 3f) return false;
            if ((q - Lake).magnitude < LakeRadius + 2f) return false;
            foreach (Vector3 t in openTrack) { float dx = t.x - q.x, dz = t.z - q.y; if (dx * dx + dz * dz < 3.3f * 3.3f) return false; }
            foreach (Vector3 site in b.OtherSites)
            {
                var centre = new Vector2(site.x, site.y);
                if ((centre - Plaza).magnitude > 5f && (q - centre).magnitude < site.z + 1f) return false;      // (the plaza is The Tree's site)
            }
            foreach (var cabin in cabins) if ((q - cabin.at).magnitude < cabin.size.magnitude * 0.5f + 1.5f) return false;
            if (clearOfStructures) foreach (var s in structures) if ((q - s.at).magnitude < s.radius - 3f) return false;
            return true;
        }
        void Lantern(Vector2 q)
        {
            float g = HeightAt(q);
            Kit.AddFineLantern(cabinMesh, glowMesh, new Vector3(q.x - root.x, g - root.y, q.y - root.z), lanterns);      // (lights-atmosphere) the trail lanterns drawn in detail; this mesh is only drawn (no collider)
            Lamp(new Vector3(q.x, g + 2.18f, q.y));
            lit.Add(q);
            lanterns++;
        }
        // round the plaza, just outside The Tree's ring of lights
        for (int a = 0; a < 6; a++)
        {
            float angle = (a * 60f + 30f) * Mathf.Deg2Rad;
            Vector2 q = Plaza + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (PlazaRadius + 2f);
            if (LanternSpot(q, false)) { Lantern(q); roundPlaza++; }
        }
        // beside each station of the gondola and the ski lift
        foreach (var (end, other) in new[] { (GondolaBottom, GondolaTop), (GondolaTop, GondolaBottom), (SkiLiftBottom, SkiLiftTop), (SkiLiftTop, SkiLiftBottom) })
        {
            Vector2 along = (other - end).normalized, across = new Vector2(along.y, -along.x);
            foreach (float sideways in new[] { 8f, -8f, 11f, -11f })
            {
                Vector2 q = end - along * 3f + across * sideways;
                if (!LanternSpot(q, false) || lit.Exists(o => (o - q).magnitude < 12f)) continue;
                Lantern(q); atLifts++;
                break;
            }
        }
        // beside the open track at each mine station, on the plaza's side first
        foreach (Vector2 station in WinterIsleMine.Stations)
        {
            int nearest = -1; float nearestD = 30f * 30f;
            for (int i = 0; i < openTrack.Count; i++)
            {
                float d = (new Vector2(openTrack[i].x, openTrack[i].z) - station).sqrMagnitude;
                if (d < nearestD) { nearestD = d; nearest = i; }
            }
            if (nearest < 0) continue;
            int next = nearest + 1 < openTrack.Count && (openTrack[nearest + 1] - openTrack[nearest]).magnitude < 6f ? nearest + 1 : nearest - 1;
            if (next < 0 || (openTrack[next] - openTrack[nearest]).magnitude > 6f) continue;
            var here = new Vector2(openTrack[nearest].x, openTrack[nearest].z);
            Vector2 along = (new Vector2(openTrack[next].x, openTrack[next].z) - here).normalized, across = new Vector2(along.y, -along.x);
            if (Vector2.Dot(across, Plaza - here) < 0f) across = -across;
            foreach (float sideways in new[] { 4.6f, -4.6f, 6f, -6f })
            {
                Vector2 q = here + across * sideways;
                if (!LanternSpot(q, false) || lit.Exists(o => (o - q).magnitude < 12f)) continue;
                Lantern(q); atStations++;
                break;
            }
        }
        // where each puzzle's path reaches its site (a site with no path: on the plaza's side), beside the path, not on it
        foreach (Vector3 site in b.OtherSites)
        {
            var at = new Vector2(site.x, site.y);
            if (at.x < X0 || at.x > X1 || at.y < Z0 || at.y > Z1 || float.IsNaN(HeightAt(at)) || (at - Plaza).magnitude < PlazaRadius) continue;
            float ring = site.z + 2.2f, bestPath = 2.6f;
            Vector2 toward = (Plaza - at).normalized;
            for (int a = 0; a < 48; a++)
            {
                var d = new Vector2(Mathf.Cos(a * Mathf.PI / 24f), Mathf.Sin(a * Mathf.PI / 24f));
                float pathDistance = PathDistance(at + d * ring);
                if (pathDistance < bestPath) { bestPath = pathDistance; toward = d; }
            }
            float facing = Mathf.Atan2(toward.y, toward.x);
            for (int turn = 0; turn < 14; turn++)
            {
                float angle = facing + (3.2f + turn / 2 * 3f) / ring * (turn % 2 == 0 ? 1f : -1f);
                Vector2 q = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring;
                if (!LanternSpot(q, false) || lit.Exists(o => (o - q).magnitude < 12f)) continue;
                Lantern(q); atSites++;
                break;
            }
        }
        foreach (var r in routes)
        {
            var pts = new List<Vector2>(r.points);
            pts.Reverse();      // from where the trail leaves the network, outwards
            float run = 0f, next = Rl(15f, 35f);
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 a = pts[i], c = pts[i + 1];
                float seg = (c - a).magnitude;
                while (run + seg >= next)
                {
                    Vector2 p = Vector2.Lerp(a, c, (next - run) / Mathf.Max(seg, 0.001f));
                    Vector2 dir = (c - a).normalized, offset = new Vector2(dir.y, -dir.x) * (Rl(0f, 1f) < 0.5f ? -1f : 1f) * Rl(2.6f, 4f);
                    Vector2 q = p + offset;
                    float fromPlaza = (q - Plaza).magnitude;
                    if (fromPlaza > PlazaRadius + 4f && LanternSpot(q) && !lit.Exists(o => (o - q).magnitude < 30f)) { Lantern(q); onPaths++; }
                    next += Mathf.Lerp(38f, 120f, Smooth((fromPlaza - 120f) / 450f)) * Rl(0.75f, 1.35f);
                }
                run += seg;
            }
        }
        // Snow poles: trail markers every 20 to 30 m on alternate sides, so a trail reads at eye level
        int poles = 0;
        var poled = new List<Vector2>();
        foreach (var r in routes)
        {
            float run = 0f, next = Rl(6f, 20f);
            int side = 1;
            for (int i = 0; i + 1 < r.points.Count; i++)
            {
                Vector2 a = r.points[i], c = r.points[i + 1];
                float seg = (c - a).magnitude;
                while (run + seg >= next)
                {
                    Vector2 p = Vector2.Lerp(a, c, (next - run) / Mathf.Max(seg, 0.001f));
                    Vector2 dir = (c - a).normalized;
                    Vector2 q = p + new Vector2(dir.y, -dir.x) * side * Rl(2.2f, 3f);
                    if ((q - Plaza).magnitude > PlazaRadius + 6f && HeightAt(q) > 0.8f && !poled.Exists(o => (o - q).magnitude < 12f) && !lit.Exists(o => (o - q).magnitude < 8f))
                    {
                        Kit.AddSnowPole(cabinMesh, new Vector3(q.x - root.x, HeightAt(q) - root.y, q.y - root.z), poles);
                        poled.Add(q);
                        poles++;
                    }
                    next += Rl(20f, 30f);
                    side = -side;
                }
                run += seg;
            }
        }
        b.MeshPiece("Hamlet and Lanterns", cabinMesh.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), false);
        b.MeshPiece("Warm Windows", glowMesh.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Lantern Glow", m => { m.SetFloat("_Twinkle", 0.12f); m.SetFloat("_Glow", 2.2f); m.SetFloat("_Speed", 3.1f); }), false);

        // Viewpoints for review shots: along every path, every 130 m, looking the way the path goes
        var views = new System.Text.StringBuilder("x\tz\tdx\tdz\n");
        foreach (var r in routes)
        {
            float run = 0f, next = 60f;
            for (int i = 0; i + 1 < r.points.Count; i++)
            {
                float seg = (r.points[i + 1] - r.points[i]).magnitude;
                while (run + seg >= next)
                {
                    Vector2 p = Vector2.Lerp(r.points[i], r.points[i + 1], (next - run) / Mathf.Max(seg, 0.001f));
                    Vector2 dir = (r.points[0] - r.points[r.points.Count - 1]).normalized;      // routes run from the end back to the plaza: look outwards
                    if (Piste(p) > 0.2f && MountainHeight(p) > 4f) { next += 40f; continue; }      // the pistes have their own review (tools/review/mountain-shots.sh)
                    views.Append(Sdk.F(p.x)).Append('\t').Append(Sdk.F(p.y)).Append('\t').Append(Sdk.F(dir.x)).Append('\t').Append(Sdk.F(dir.y)).Append('\n');
                    next += 130f;
                }
                run += seg;
            }
        }
        System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "world", "winter-viewpoints.tsv")), views.ToString());
        Debug.Log("[BWM] Winter Isle: " + cabins.Count + " cabins, " + lanterns + " lanterns (" + onPaths + " along the paths and trails, " + atSites + " at puzzle sites, " + atStations
            + " at mine stations, " + atLifts + " at lift stations, " + roundPlaza + " round the plaza), " + poles + " snow poles");

        // 11. The gondola: two stations, pylons and the cable between, and the cabins. Winter Walk moves the cabins
        //     (GondolaDriver): it reads the cable's line from the "Gondola Line" markers, P0 at the bottom station.
        //     Until The Tree's five plinths hold gourds they wait in the bottom station.
        {
            Vector2 dir2 = (GondolaTop - GondolaBottom).normalized, side2 = new Vector2(dir2.y, -dir2.x);
            float bottomDeck = HeightAt(GondolaBottom), topDeck = HeightAt(GondolaTop);
            const float CableOverDeck = 5.6f, Clearance = 7.5f;
            float length = (GondolaTop - GondolaBottom).magnitude;
            int spans = Mathf.Max(2, Mathf.CeilToInt(length / 80f));      // long spans: the line is nearly two kilometres
            // cable points: the stations, and a pylon top at each span's end, raised until every point of the cable
            // between clears the ground (and the trees beside it) by Clearance
            var line = new List<Vector3>();
            for (int i = 0; i <= spans; i++)
            {
                Vector2 p = Vector2.Lerp(GondolaBottom, GondolaTop, (float)i / spans);
                float y = i == 0 ? bottomDeck + CableOverDeck : i == spans ? topDeck + CableOverDeck : HeightAt(p) + 21f;      // (towers as tall as a real gondola's: at 12 m they looked squat for the spans)
                line.Add(new Vector3(p.x, y, p.y));
            }
            for (int pass = 0; pass < 20; pass++)
            {
                bool raised = false;
                for (int i = 0; i < spans; i++)
                    for (float t = 0.05f; t < 1f; t += 0.05f)
                    {
                        Vector3 c = Vector3.Lerp(line[i], line[i + 1], t);
                        float need = HeightAt(new Vector2(c.x, c.z)) + Clearance - c.y;
                        if (need <= 0f) continue;
                        if (i > 0) line[i] += Vector3.up * (need + 0.5f);
                        if (i + 1 < spans) line[i + 1] += Vector3.up * (need + 0.5f);
                        raised = true;
                    }
                if (!raised) break;
            }
            var markers = new GameObject("Gondola Line");
            markers.transform.SetParent(b.Root.transform, false);
            for (int i = 0; i < line.Count; i++)
            {
                var m = new GameObject("P" + i);
                m.transform.SetParent(markers.transform, false);
                m.transform.position = line[i];
            }

            var gm = new MeshBuilder();      // (since 2026-12-11 the collider; 'gl' is drawn: Buildings.GondolaStation and GondolaPylon)
            var gl = new MeshBuilder();
            var red = new Color(0.72f, 0.09f, 0.08f); var green = new Color(0.1f, 0.33f, 0.18f); var gold = new Color(0.95f, 0.72f, 0.2f);
            var steel = new Color(0.32f, 0.33f, 0.36f); var timber = new Color(0.42f, 0.29f, 0.18f); var cream = new Color(0.9f, 0.86f, 0.76f);
            Vector3 L(Vector2 p, float y) => new Vector3(p.x - root.x, y - root.y, p.y - root.z);
            float yaw2 = Mathf.Atan2(dir2.x, dir2.y) * Mathf.Rad2Deg;
            // pylons: a tapering steel mast with a crossarm carrying both lines, a ladder of rungs, a lamp
            for (int i = 1; i < spans; i++)
            {
                Vector2 p = new Vector2(line[i].x, line[i].z);
                float foot = HeightAt(p) - 0.6f, mastTop = line[i].y + 0.6f;
                Kit.AddBox(gm, L(p, foot), new Vector3(2.6f, 0.8f, 2.6f), cream * 0.8f, yaw2);                // footing
                // mast: tapering in two lengths, with a collar between, as a tubular lift tower does
                float split = foot + 0.8f + (mastTop - foot - 0.8f) * 0.58f;
                Buildings.GondolaPylon(gl, L(p, foot), split - foot, mastTop - foot, new Vector3(dir2.x, 0f, dir2.y), GondolaSide, red, gold, steel, cream, 300 + i);
                Kit.AddBox(gm, L(p, foot + 0.8f), new Vector3(2.2f, split - foot - 0.8f, 2.2f), steel * 0.75f, yaw2);
                Kit.AddBox(gm, L(p, split - 0.3f), new Vector3(2.5f, 0.45f, 2.5f), steel * 0.6f, yaw2);
                Kit.AddBox(gm, L(p, split), new Vector3(1.45f, mastTop - split, 1.45f), steel * 0.75f, yaw2);
                Kit.AddBox(gm, L(p, mastTop), new Vector3(0.5f, 0.5f, 0.5f) + new Vector3(0f, 0f, 0f), steel, yaw2);
                Vector2 armA = p + side2 * (GondolaSide + 0.6f), armB = p - side2 * (GondolaSide + 0.6f);
                Kit.AddBox(gm, L(Vector2.Lerp(armA, armB, 0.5f), mastTop + 0.2f), new Vector3(2f * GondolaSide + 4.4f, 1.1f, 1.3f), red, yaw2 + 90f);
                for (int sgn = -1; sgn <= 1; sgn += 2)
                    Kit.AddBox(gm, L(p + side2 * GondolaSide * sgn, mastTop - 0.15f), new Vector3(0.8f, 0.5f, 3.4f), red, yaw2);    // sheave trains
                for (float y = foot + 1.5f; y < mastTop - 1f; y += 0.6f)
                    Kit.AddBox(gm, L(p + dir2 * 0.4f, y), new Vector3(0.45f, 0.05f, 0.05f), steel * 1.2f, yaw2 + 90f);       // rungs
                Kit.AddBall(gm, L(p, mastTop + 0.75f), 0.22f, gold);
                // a wreath on the mast, facing down the line
                Vector3 wreathAt = L(p - dir2 * 1.15f, split + 1.2f);
                for (int k = 0; k < 12; k++)
                {
                    float wa = 2f * Mathf.PI * k / 12f;
                    Vector3 off = new Vector3(side2.x, 0f, side2.y) * (Mathf.Cos(wa) * 0.55f) + Vector3.up * (Mathf.Sin(wa) * 0.55f);
                    Kit.AddBall(gm, wreathAt + off, 0.16f, green);
                }
                Kit.AddBall(gm, wreathAt + Vector3.down * 0.55f, 0.13f, red);
            }
            // stations: a timber platform under a pitched roof, open at the ends, the bullwheel overhead, garlands
            void Station(Vector2 at, float deck, bool bottom)
            {
                float w = 2f * GondolaSide + 4.2f, d = 13f, roofY = deck + CableOverDeck + 1.2f;
                Kit.AddBox(gm, L(at, deck - 1.2f), new Vector3(w + 1f, 1.2f, d + 1f), cream * 0.75f, yaw2);       // plinth
                Kit.AddBox(gm, L(at, deck), new Vector3(w, 0.25f, d), timber, yaw2);                              // deck
                for (int cx = -1; cx <= 1; cx += 2)
                    for (int cz = -1; cz <= 1; cz += 2)
                        Kit.AddBox(gm, L(at + side2 * (w * 0.5f - 0.3f) * cx + dir2 * (d * 0.5f - 0.4f) * cz, deck + 0.25f), new Vector3(0.45f, roofY - deck - 0.25f, 0.45f), timber, yaw2);
                // roof: two slopes meeting over the middle
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    Vector2 at2 = at + side2 * (w * 0.27f) * sgn;
                    for (int seg = 0; seg < 4; seg++)
                    {
                        Vector3 c = L(at2, roofY + 0.9f - 0.45f * Mathf.Abs(sgn));
                        Kit.AddBox(gm, c + Quaternion.Euler(0f, yaw2, 0f) * new Vector3(0f, 0f, (seg - 1.5f) * (d + 1.6f) / 4f), new Vector3(w * 0.6f, 0.25f, (d + 1.6f) / 4f + 0.05f), seg % 2 == 0 ? red : red * 0.9f, yaw2);
                    }
                }
                Kit.AddBox(gm, L(at, roofY + 1.25f), new Vector3(0.5f, 0.4f, d + 1.8f), gold, yaw2);              // ridge
                // the bullwheel at the far end, where the cable turns
                Vector2 wheel = at + dir2 * (d * 0.5f) * (bottom ? -1f : 1f);
                Kit.AddDisc(gm, L(wheel, deck + CableOverDeck - 0.1f), GondolaSide + 0.3f, 0.3f, steel, 20);
                // a sign board over the boarding side, and wreaths on the posts
                Kit.AddBox(gm, L(at - dir2 * (d * 0.5f - 0.4f) * (bottom ? -1f : 1f), roofY - 0.9f), new Vector3(w * 0.7f, 0.8f, 0.12f), green, yaw2);
                for (int cx = -1; cx <= 1; cx += 2)
                    Kit.AddBall(gm, L(at + side2 * (w * 0.5f - 0.3f) * cx - dir2 * (d * 0.5f - 0.1f) * (bottom ? -1f : 1f), deck + 2.1f), 0.32f, green);
            }
            Station(GondolaBottom, bottomDeck, true);
            Station(GondolaTop, topDeck, false);
            foreach (var (sAt, sDeck, sBottom) in new[] { (GondolaBottom, bottomDeck, true), (GondolaTop, topDeck, false) })
                Buildings.GondolaStation(gl, new Buildings.Frame(L(sAt, sDeck), new Vector3(dir2.x, 0f, dir2.y)), 2f * GondolaSide + 4.2f, 13f, CableOverDeck + 1.2f, sBottom, CableOverDeck, GondolaSide, red, green, gold, timber, steel, cream, sBottom ? 410 : 420);
            // lights round both stations' eaves
            foreach (var (at, deck, label) in new[] { (GondolaBottom, bottomDeck, "Bottom"), (GondolaTop, topDeck, "Top") })
            {
                float w = 2f * GondolaSide + 4.2f, d = 13f, eave = deck + CableOverDeck + 1.2f + 0.45f;
                var ring = new List<Vector3>();
                foreach (var (cx, cz) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f), (-1f, -1f) })
                {
                    Vector2 q = at + side2 * ((w * 0.6f + 0.2f) * cx) + dir2 * ((d * 0.5f + 0.8f) * cz);
                    ring.Add(new Vector3(q.x - root.x, eave - root.y, q.y - root.z));
                }
                Kit.LightString(b, "Gondola " + label + " Station Lights", ring, 0.25f, 0.4f, false, false, label.Length);
            }
            // the cables: thin dark boxes run each line (and round the bullwheels)
            for (int sgn = -1; sgn <= 1; sgn += 2)
                for (int i = 0; i < spans; i++)
                {
                    Vector3 a = line[i] + new Vector3(side2.x, 0f, side2.y) * GondolaSide * sgn, c = line[i + 1] + new Vector3(side2.x, 0f, side2.y) * GondolaSide * sgn;
                    Vector3 cableMid = (a + c) * 0.5f, run = c - a;
                    var turn = Quaternion.LookRotation(run.normalized, Vector3.up);
                    // a box from a to c, 6 cm thick
                    Vector3 u = turn * Vector3.right * 0.07f, v = turn * Vector3.up * 0.07f;
                    Vector3 a0 = a - root, c0 = c - root;
                    gm.Quad(a0 - u - v, c0 - u - v, c0 - u + v, a0 - u + v, steel * 0.5f);
                    gm.Quad(a0 + u + v, c0 + u + v, c0 + u - v, a0 + u - v, steel * 0.5f);
                    gm.Quad(a0 - u + v, c0 - u + v, c0 + u + v, a0 + u + v, steel * 0.5f);
                    gm.Quad(a0 + u - v, c0 + u - v, c0 - u - v, a0 - u - v, steel * 0.5f);
                    Buildings.Cable(gl, a0, c0, 0.035f, steel * 0.5f);
                }
            Piece gondolaPiece = b.MeshPiece("Gondola", gl.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), false);
            gondolaPiece.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Gondola Collider", gm.ToMesh());

            // cabins: an open-fronted car on a hanger, red with gold trim and a wreath, two chairlift seats facing
            // forward. Built facing +z with the grip at the origin; Winter Walk turns and moves them.
            var car = new MeshBuilder();
            const float Drop = 3.6f;      // grip to floor
            Kit.AddBox(car, new Vector3(0f, -Drop, 0f), new Vector3(1.9f, 0.12f, 1.5f), Kit.Dry(timber));               // floor (under the roof: no snow)
            Kit.AddBox(car, new Vector3(0f, -Drop + 0.12f, -0.68f), new Vector3(1.9f, 1.75f, 0.12f), red);              // back wall
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                Kit.AddBox(car, new Vector3(0.9f * sgn, -Drop + 0.12f, -0.1f), new Vector3(0.12f, 0.75f, 1.3f), red);  // low sides
                Kit.AddBox(car, new Vector3(0.9f * sgn, -Drop + 0.87f, 0.68f), new Vector3(0.1f, 1.0f, 0.1f), gold);   // front posts
                Kit.AddBox(car, new Vector3(0.9f * sgn, -Drop + 0.87f, -0.62f), new Vector3(0.1f, 1.0f, 0.1f), gold);
            }
            Kit.AddBox(car, new Vector3(0f, -Drop + 1.87f, 0f), new Vector3(2.1f, 0.14f, 1.7f), red);                   // roof
            Kit.AddBox(car, new Vector3(0f, -Drop + 2.01f, 0f), new Vector3(1.7f, 0.1f, 1.3f), gold);
            // the bench stands 0.3 m clear of the back wall: a seated rider's eyes are 0.4 m behind the seat's point, and
            // with the bench against the wall they were inside it (the rider saw only red, and could not be seen)
            Kit.AddBox(car, new Vector3(0f, -Drop + 0.12f, -0.15f), new Vector3(1.7f, 0.42f, 0.42f), Kit.Dry(timber * 1.15f)); // bench
            Kit.AddBox(car, new Vector3(0f, -Drop + 2.11f, -0.05f), new Vector3(0.14f, Drop - 2.11f, 0.14f), steel); // hanger
            Kit.AddBox(car, new Vector3(0f, -0.25f, -0.05f), new Vector3(0.3f, 0.35f, 0.5f), steel * 0.8f);         // grip
            Kit.AddBox(car, new Vector3(0f, -Drop + 0.5f, 0.66f), new Vector3(1.8f, 0.06f, 0.06f), gold);           // safety bar
            Kit.AddDisc(car, new Vector3(0f, -Drop + 1.2f, -0.75f), 0.3f, 0.06f, green, 12);                      // wreath (lies flat on the wall's back)
            Kit.AddBall(car, new Vector3(0f, -Drop + 0.98f, -0.78f), 0.07f, red);
            // (2026-12-10: drawn by Vehicles.GondolaCabin; the boxes above stay as its collider)
            var carLook = new MeshBuilder();
            Vehicles.GondolaCabin(carLook, Drop);
            Mesh carMesh = b.SaveMesh("Gondola Cabin Collider", car.ToMesh()), carLookMesh = b.SaveMesh("Gondola Cabin", carLook.ToMesh());
            Material carMaterial = b.ShaderMaterial("BWM/Snowy", "Cabin", m => { m.SetFloat("_SnowLine", 0.8f); m.SetFloat("_Local", 1f); });      // (snow-things) _Local: its snow's patterns ride with it
            var cabinsRoot = new GameObject("Gondola Cabins");
            cabinsRoot.transform.SetParent(b.Root.transform, false);
            for (int i = 0; i < GondolaCabins; i++)
            {
                var cabin = new GameObject("Gondola Cabin " + i);
                cabin.transform.SetParent(cabinsRoot.transform, false);
                // parked in the bottom station until Winter Walk takes them
                cabin.transform.position = new Vector3(GondolaBottom.x, bottomDeck + Drop + 0.3f, GondolaBottom.y) + new Vector3(dir2.x, 0f, dir2.y) * ((i - GondolaCabins / 2f) * 0.2f) + Vector3.up * i * 0.01f;
                cabin.transform.rotation = Quaternion.Euler(0f, yaw2, 0f);
                var body = new GameObject("Body");
                body.transform.SetParent(cabin.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = carLookMesh;
                body.AddComponent<MeshRenderer>().sharedMaterial = carMaterial;
                body.AddComponent<MeshCollider>().sharedMesh = carMesh;
                if (i == 0) Preview.CloseUpsAloft(cabin, "Gondola Cabin");
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    var seat = new Piece(new GameObject(sgn < 0 ? "Seat Left" : "Seat Right"));
                    seat.Transform.SetParent(cabin.transform, false);
                    seat.Transform.localPosition = new Vector3(0.42f * sgn, -Drop + 0.54f, -0.05f);
                    b.AddScript(seat, "PuzzleSeat");
                    Kit.SeatBody(seat, sgn < 0 ? 12 : 13, -0.02f, -0.09f);      // ChairliftLeft, ChairliftRight, over the bench's middle
                    Kit.SeatClick(seat, 0.7f, 0.7f);
                }
            }
            Debug.Log("[BWM] Winter Isle gondola: " + Sdk.F(length) + " m, " + (spans - 1) + " pylons, cable from " + Sdk.F(line[0].y) + " to " + Sdk.F(line[spans].y) + " m, " + GondolaCabins + " cabins");
        }

        // 11b. The ski lift: a chairlift from beside the lodge up to the bench at the tree line. Built as the gondola
        //      is (a line of markers "Ski Lift Line" P0.., pylons, two stations, the cable, and chairs that Winter Walk
        //      moves round the loop), but plainer and lower: single steel towers, open two-seat chairs on a hanger.
        //      (Chairlift builds one; the summit lift, from the railway's Summit station up to the crest, is a second)
        void Chairlift(string liftName, Vector2 liftFrom, Vector2 liftTo, int chairCount)
        {
            Vector2 dir3 = (liftTo - liftFrom).normalized, side3 = new Vector2(dir3.y, -dir3.x);
            // Each deck is as high as the ground under any of it (and its step goes where the ground has not already risen past
            // its foot), its stone base down to the lowest ground under it. Until 2026-12-11 the deck stood 0.5 m over the
            // ground at its middle: the ski lift's top station is on a 37 degree face, and the slope stood 3 m over the deck's
            // back and 5 m over its step, with a canopy post in the snow (the clip check, and a look from the deck).
            const float StationW = 2f * SkiLiftSide + 3.4f, StationD = 9f;
            (float deck, float baseDepth, float stepDepth) DeckOver(Vector2 at, bool atBottom)
            {
                float hi = HeightAt(at), lo = hi;
                for (float fx = -0.5f; fx <= 0.501f; fx += 0.125f)
                    for (float fz = -0.5f; fz <= 0.501f; fz += 0.125f)
                    {
                        float g = HeightAt(at + side3 * ((StationW + 0.6f) * fx) + dir3 * ((StationD + 0.6f) * fz));
                        hi = Mathf.Max(hi, g); lo = Mathf.Min(lo, g);
                    }
                float deckY = Mathf.Max(HeightAt(at) + 0.5f, hi + 0.3f);
                Vector2 stepAt = at - dir3 * (StationD * 0.5f + 1.6f) * (atBottom ? 1f : -1f);
                // (the step's top is the deck's level, and it reaches down to the lowest ground under it: at the top the slope
                // falls 0.7 to 3 m below the deck's uphill end before it rises past it, and without the step that was a drop)
                float stepLow = deckY;
                for (float fz = -1.6f; fz <= 1.61f; fz += 0.4f)
                    for (float fx = -0.5f; fx <= 0.501f; fx += 0.25f)
                        stepLow = Mathf.Min(stepLow, HeightAt(stepAt + dir3 * fz + side3 * ((StationW - 1f) * fx)));
                return (deckY, Mathf.Max(1.6f, deckY - lo + 0.4f), Mathf.Max(0.9f, deckY - stepLow + 0.3f));
            }
            var (bottomDeck, bottomBase, bottomStep) = DeckOver(liftFrom, true);
            var (topDeck, topBase, topStep) = DeckOver(liftTo, false);
            const float CableOver = 4.6f, Clear = 5.5f;
            float length = (liftTo - liftFrom).magnitude;
            int spans = Mathf.Max(2, Mathf.CeilToInt(length / 55f));
            var line = new List<Vector3>();
            // The towers stand off the runs where they can: each may move along the line up to 0.4 of a span from its even
            // place, to the least groomed ground there. At their even places one stood in Big Air's Green lane, at its
            // kicker's foot, and the old handling only got a rider past it by popping them over it as if it were a lump of
            // the mountain (the prototype handling stopped dead there: found riding Big Air's lanes, 2026-12-12).
            float GroomedNear(Vector2 q)
            {
                float most = 0f;
                for (float gx = -2.5f; gx <= 2.51f; gx += 2.5f)
                    for (float gz = -2.5f; gz <= 2.51f; gz += 2.5f) most = Mathf.Max(most, Groomed(q + new Vector2(gx, gz)));
                return most;
            }
            var towerAt = new Vector2[spans + 1];
            int onRunsBefore = 0, onRunsAfter = 0;
            for (int i = 0; i <= spans; i++)
            {
                float t0 = (float)i / spans;
                towerAt[i] = Vector2.Lerp(liftFrom, liftTo, t0);
                if (i == 0 || i == spans) continue;
                if (GroomedNear(towerAt[i]) > 0.05f) onRunsBefore++;
                float bestCost = float.MaxValue;
                for (float dt = -0.4f / spans; dt <= 0.4f / spans + 1e-6f; dt += 1f / length)
                {
                    Vector2 q = Vector2.Lerp(liftFrom, liftTo, t0 + dt);
                    float cost = GroomedNear(q) * 100f + Mathf.Abs(dt) * length * 0.02f;
                    if (cost < bestCost) { bestCost = cost; towerAt[i] = q; }
                }
                if (GroomedNear(towerAt[i]) > 0.05f) onRunsAfter++;
            }
            if (onRunsBefore > 0 || onRunsAfter > 0)
                Debug.Log("[BWM] Winter Isle " + liftName.ToLowerInvariant() + ": towers on a groomed run " + onRunsBefore + " at even spacing, " + onRunsAfter + " as placed");
            for (int i = 0; i <= spans; i++)
            {
                Vector2 p = towerAt[i];
                float y = i == 0 ? bottomDeck + CableOver : i == spans ? topDeck + CableOver : HeightAt(p) + 11f;
                line.Add(new Vector3(p.x, y, p.y));
            }
            for (int pass = 0; pass < 20; pass++)
            {
                bool raised = false;
                for (int i = 0; i < spans; i++)
                    for (float t = 0.05f; t < 1f; t += 0.05f)
                    {
                        Vector3 c = Vector3.Lerp(line[i], line[i + 1], t);
                        float need = HeightAt(new Vector2(c.x, c.z)) + Clear - c.y;
                        if (need <= 0f) continue;
                        if (i > 0) line[i] += Vector3.up * (need + 0.4f);
                        if (i + 1 < spans) line[i + 1] += Vector3.up * (need + 0.4f);
                        raised = true;
                    }
                if (!raised) break;
            }
            // The chairs' way (the markers GondolaDriver follows, and the cable): level through each station, out past its
            // deck's far edge, then up or down to the towers. Straight from the station's middle to the first tower, a chair
            // reached the top station's downhill edge 1.1 m below the deck and the cable left the bottom station through its
            // roof (2026-12-11, after the top deck was raised onto its base).
            var path = new List<Vector3>(line);
            Vector3 dirLevel = new Vector3(dir3.x, 0f, dir3.y) * (StationD * 0.5f + 0.7f);
            path.Insert(1, line[0] + dirLevel);
            path.Insert(path.Count - 1, line[spans] - dirLevel);
            var markers = new GameObject(liftName + " Line");
            markers.transform.SetParent(b.Root.transform, false);
            for (int i = 0; i < path.Count; i++)
            {
                var m = new GameObject("P" + i);
                m.transform.SetParent(markers.transform, false);
                m.transform.position = path[i];
            }
            var lm = new MeshBuilder();      // (since 2026-12-11 the collider; 'll' is drawn: Buildings.LiftStation and LiftTower)
            var ll = new MeshBuilder();
            var steel = new Color(0.32f, 0.33f, 0.36f); var yellow = new Color(0.95f, 0.75f, 0.12f); var timber = new Color(0.42f, 0.29f, 0.18f);
            var red = new Color(0.72f, 0.09f, 0.08f); var green = new Color(0.1f, 0.33f, 0.18f); var cream = new Color(0.9f, 0.86f, 0.76f);
            Vector3 L(Vector2 p, float y) => new Vector3(p.x - root.x, y - root.y, p.y - root.z);
            float yaw3 = Mathf.Atan2(dir3.x, dir3.y) * Mathf.Rad2Deg;
            // towers: one round steel post (eight-sided), a yellow crossarm with the sheave trains at both ends
            for (int i = 1; i < spans; i++)
            {
                Vector2 p = new Vector2(line[i].x, line[i].z);
                float foot = HeightAt(p) - 0.4f, towerTop = line[i].y + 0.5f;
                Buildings.LiftTower(ll, L(p, foot), towerTop - foot, new Vector3(dir3.x, 0f, dir3.y), SkiLiftSide, yellow, steel, cream, 500 + i);
                Kit.AddBox(lm, L(p, foot), new Vector3(1.6f, 0.6f, 1.6f), cream * 0.8f, yaw3);
                Kit.AddBox(lm, L(p, foot + 0.6f), new Vector3(0.75f, towerTop - foot - 0.6f, 0.75f), steel, yaw3 + 22.5f);
                Kit.AddBox(lm, L(p, foot + 0.6f), new Vector3(0.75f, towerTop - foot - 0.6f, 0.75f), steel, yaw3 + 67.5f);
                Kit.AddBox(lm, L(p, towerTop), new Vector3(2f * SkiLiftSide + 1.6f, 0.45f, 0.5f), yellow, yaw3 + 90f);
                for (int sgn = -1; sgn <= 1; sgn += 2)
                    Kit.AddBox(lm, L(p + side3 * SkiLiftSide * sgn, towerTop - 0.35f), new Vector3(0.35f, 0.3f, 2.4f), yellow * 0.85f, yaw3);
            }
            // stations: a deck with a ramp down at the boarding end, posts and a flat roof over the bullwheel
            void Station(Vector2 at, float deck, bool bottom, float baseDepth, float stepDepth)
            {
                float w = 2f * SkiLiftSide + 3.4f, d = 9f, roofY = deck + CableOver + 1f;
                Kit.AddBox(lm, L(at, deck - baseDepth), new Vector3(w + 0.6f, baseDepth, d + 0.6f), cream * 0.75f, yaw3);
                Kit.AddBox(lm, L(at, deck), new Vector3(w, 0.2f, d), timber, yaw3);
                Vector2 rampAt = at - dir3 * (d * 0.5f + 1.6f) * (bottom ? 1f : -1f);
                Kit.AddBox(lm, L(rampAt, deck - stepDepth), new Vector3(w - 1f, stepDepth, 3.2f), cream * 0.7f, yaw3);      // a ramp of snow up to the deck
                for (int cx = -1; cx <= 1; cx += 2)
                    for (int cz = -1; cz <= 1; cz += 2)
                        Kit.AddBox(lm, L(at + side3 * (w * 0.5f - 0.25f) * cx + dir3 * (d * 0.5f - 0.3f) * cz, deck + 0.2f), new Vector3(0.35f, roofY - deck - 0.2f, 0.35f), steel, yaw3);
                Kit.AddBox(lm, L(at, roofY), new Vector3(w + 0.8f, 0.3f, d + 0.8f), red, yaw3);
                Kit.AddBox(lm, L(at, roofY + 0.3f), new Vector3(w + 0.2f, 0.12f, d + 0.2f), green, yaw3);
                Vector2 wheel = at + dir3 * (d * 0.5f - 1f) * (bottom ? -1f : 1f);
                Kit.AddDisc(lm, L(wheel, deck + CableOver - 0.1f), SkiLiftSide + 0.25f, 0.25f, steel, 18);
                Kit.AddBox(lm, L(at - dir3 * (d * 0.5f) * (bottom ? 1f : -1f), roofY - 0.8f), new Vector3(w * 0.8f, 0.7f, 0.1f), green, yaw3);      // the lift's sign board
            }
            Station(liftFrom, bottomDeck, true, bottomBase, bottomStep);
            Station(liftTo, topDeck, false, topBase, topStep);
            foreach (var (sAt, sDeck, sBottom, sBase, sStep) in new[] { (liftFrom, bottomDeck, true, bottomBase, bottomStep), (liftTo, topDeck, false, topBase, topStep) })
                Buildings.LiftStation(ll, new Buildings.Frame(L(sAt, sDeck), new Vector3(dir3.x, 0f, dir3.y)), 2f * SkiLiftSide + 3.4f, 9f, CableOver + 1f, sBottom, CableOver, SkiLiftSide, red, green, new Color(0.95f, 0.72f, 0.2f), timber, steel, cream, sBottom ? 610 : 620, sBase, sStep);
            foreach (var (at, deck, label) in new[] { (liftFrom, bottomDeck, "Bottom"), (liftTo, topDeck, "Top") })
            {
                float w = 2f * SkiLiftSide + 3.4f, d = 9f, eave = deck + CableOver + 1f + 0.2f;
                var ring = new List<Vector3>();
                foreach (var (cx, cz) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f), (-1f, -1f) })
                {
                    Vector2 q = at + side3 * ((w * 0.5f + 0.4f) * cx) + dir3 * ((d * 0.5f + 0.4f) * cz);
                    ring.Add(new Vector3(q.x - root.x, eave - root.y, q.y - root.z));
                }
                Kit.LightString(b, liftName + " " + label + " Station Lights", ring, 0.2f, 0.4f, false, false, 7 + label.Length);
            }
            for (int sgn = -1; sgn <= 1; sgn += 2)
                for (int i = 0; i + 1 < path.Count; i++)
                {
                    Vector3 a = path[i] + new Vector3(side3.x, 0f, side3.y) * SkiLiftSide * sgn, c = path[i + 1] + new Vector3(side3.x, 0f, side3.y) * SkiLiftSide * sgn;
                    var turn = Quaternion.LookRotation((c - a).normalized, Vector3.up);
                    Vector3 u = turn * Vector3.right * 0.05f, v = turn * Vector3.up * 0.05f, a0 = a - root, c0 = c - root;
                    lm.Quad(a0 - u - v, c0 - u - v, c0 - u + v, a0 - u + v, steel * 0.5f);
                    lm.Quad(a0 + u + v, c0 + u + v, c0 + u - v, a0 + u - v, steel * 0.5f);
                    lm.Quad(a0 - u + v, c0 - u + v, c0 + u + v, a0 + u + v, steel * 0.5f);
                    lm.Quad(a0 + u - v, c0 + u - v, c0 - u - v, a0 - u - v, steel * 0.5f);
                    Buildings.Cable(ll, a0, c0, 0.028f, steel * 0.5f);
                }
            Piece liftPiece = b.MeshPiece(liftName, ll.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), false);
            liftPiece.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh(liftName + " Collider", lm.ToMesh());

            // the chairs: an open bench for two with a backrest, a footrest and a safety bar, on a hanger to the grip
            var chair = new MeshBuilder();
            const float Drop = 2.6f;
            Kit.AddBox(chair, new Vector3(0f, -Drop, 0f), new Vector3(1.4f, 0.1f, 0.5f), red);                        // seat
            Kit.AddBox(chair, new Vector3(0f, -Drop + 0.1f, -0.25f), new Vector3(1.4f, 0.6f, 0.08f), red);            // back
            Kit.AddBox(chair, new Vector3(0f, -Drop - 0.45f, 0.4f), new Vector3(1.2f, 0.05f, 0.15f), steel);          // footrest
            Kit.AddBox(chair, new Vector3(0f, -Drop + 0.55f, 0.45f), new Vector3(1.3f, 0.05f, 0.05f), steel);         // safety bar
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                Kit.AddBox(chair, new Vector3(0.68f * sgn, -Drop, 0f), new Vector3(0.05f, 0.35f, 0.05f), steel);      // arms
                Kit.AddBox(chair, new Vector3(0.68f * sgn, -Drop + 0.33f, 0.1f), new Vector3(0.05f, 0.05f, 0.45f), steel);
            }
            Kit.AddBox(chair, new Vector3(0f, -Drop + 0.7f, -0.25f), new Vector3(0.08f, Drop - 0.7f, 0.08f), steel); // hanger
            Kit.AddBox(chair, new Vector3(0f, -0.2f, -0.25f), new Vector3(0.22f, 0.28f, 0.4f), steel * 0.8f);       // grip
            // (2026-12-10: drawn by Vehicles.LiftChair; the boxes above stay as its collider)
            var chairLook = new MeshBuilder();
            Vehicles.LiftChair(chairLook, Drop);
            Mesh chairMesh = b.SaveMesh(liftName + " Chair Collider", chair.ToMesh()), chairLookMesh = b.SaveMesh(liftName + " Chair", chairLook.ToMesh());
            Material chairMaterial = b.ShaderMaterial("BWM/Snowy", "Cabin", m => { m.SetFloat("_SnowLine", 0.8f); m.SetFloat("_Local", 1f); });      // (snow-things) _Local: its snow's patterns ride with it
            var chairsRoot = new GameObject(liftName + " Chairs");
            chairsRoot.transform.SetParent(b.Root.transform, false);
            for (int i = 0; i < chairCount; i++)
            {
                var liftChair = new GameObject(liftName + " Chair " + i);
                liftChair.transform.SetParent(chairsRoot.transform, false);
                liftChair.transform.position = new Vector3(liftFrom.x, bottomDeck + Drop + 0.3f, liftFrom.y) + new Vector3(dir3.x, 0f, dir3.y) * ((i - chairCount / 2f) * 0.15f) + Vector3.up * i * 0.01f;
                liftChair.transform.rotation = Quaternion.Euler(0f, yaw3, 0f);
                var body = new GameObject("Body");
                body.transform.SetParent(liftChair.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = chairLookMesh;
                body.AddComponent<MeshRenderer>().sharedMaterial = chairMaterial;
                body.AddComponent<MeshCollider>().sharedMesh = chairMesh;
                if (i == 0) Preview.CloseUpsAloft(liftChair, liftName + " Chair");
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    var seat = new Piece(new GameObject(sgn < 0 ? "Seat Left" : "Seat Right"));
                    seat.Transform.SetParent(liftChair.transform, false);
                    seat.Transform.localPosition = new Vector3(0.36f * sgn, -Drop + 0.08f, -0.02f);
                    b.AddScript(seat, "PuzzleSeat");
                    Kit.SeatBody(seat, sgn < 0 ? 12 : 13, 0.03f, 0.03f);      // ChairliftLeft, ChairliftRight, against the padded back
                    Kit.SeatClick(seat, 0.6f, 0.6f);
                }
            }
            Debug.Log("[BWM] Winter Isle " + liftName.ToLowerInvariant() + ": " + Sdk.F(length) + " m from " + Sdk.F(bottomDeck) + " to " + Sdk.F(topDeck) + " m, " + "bases " + Sdk.F(bottomBase) + " and " + Sdk.F(topBase) + " m deep, steps " + Sdk.F(bottomStep) + " and " + Sdk.F(topStep) + " m, " + (spans - 1) + " towers, " + chairCount + " chairs");
        }
        Chairlift("Ski Lift", SkiLiftBottom, SkiLiftTop, SkiLiftChairs);
        if (rail && WinterIsleRail.HasSummitLine)      // the summit lift: from beyond the end of the railway, up the summit's last 60 m to the crest
        {
            Vector2 liftFoot = WinterIsleRail.SummitLiftFoot();
            Chairlift("Summit Lift", liftFoot, Summit + (liftFoot - Summit).normalized * SummitLiftReach, 10);
        }

        // 11c. The terrain park: kickers of packed snow down the right-hand run below the cat track (the Big Air game's
        //      big one is further down), with flags. Each kicker's collider is named as the pistes' sheet, so Winter
        //      Walk's riding carries a skier or boarder up it and into the air off its lip.
        {
            var park = new MeshBuilder();
            var flags = new MeshBuilder();
            var white = new Color(0.94f, 0.96f, 1f);
            int kickers = 0;
            // (the two that stood at 1035 and 1075 were on Big Air's in-run lanes: BigAir.impl.md.) Their places are metres
            // down a 1450 m face, scaled to the face's length as everything else on it: from release S (2026-11-29) to
            // 2026-12-17 the one kicker left was built at 985 unscaled, which is past the face's foot, on the flat by the
            // lodge where nobody arrives with any speed. It stands 25 m below the cat track now: a rider who drops in from the
            // cat track is in the air most of a second and comes down on the same steep pitch, well above Big Air's hut.
            foreach (var (parkAlong, offset, lip, length, width) in new[] { (962f * SkiK, -0.25f, 1.0f, 6f, 4f) })
            {
                Vector2 parkMid = RunCentre(2, parkAlong, out float half);
                Vector2 down = (RunCentre(2, parkAlong + 6f, out _) - parkMid).normalized, across = new Vector2(down.y, -down.x);
                Vector2 foot = parkMid + across * (offset * half), lipAt = foot + down * length;
                const int Steps = 7;
                for (int st = 0; st < Steps; st++)
                {
                    float t0 = (float)st / Steps, t1 = (float)(st + 1) / Steps;
                    float h0 = lip * t0 * t0 + 0.12f, h1 = lip * t1 * t1 + 0.12f;
                    Vector2 a0 = Vector2.Lerp(foot, lipAt, t0), a1 = Vector2.Lerp(foot, lipAt, t1);
                    Vector3 P(Vector2 q, float y) => new Vector3(q.x - root.x, HeightAt(q) + y - root.y, q.y - root.z);
                    Vector3 aL = P(a0 - across * width / 2f, h0), aR = P(a0 + across * width / 2f, h0), cL = P(a1 - across * width / 2f, h1), cR = P(a1 + across * width / 2f, h1);
                    park.Quad(aL, cL, cR, aR, white); park.Quad(aL, aR, cR, cL, white);
                    park.Quad(P(a0 - across * width / 2f, -0.3f), P(a1 - across * width / 2f, -0.3f), cL, aL, white);
                    park.Quad(P(a0 + across * width / 2f, -0.3f), aR, cR, P(a1 + across * width / 2f, -0.3f), white);
                    if (st == Steps - 1) park.Quad(P(a1 - across * width / 2f, -0.3f), cL, cR, P(a1 + across * width / 2f, -0.3f), white);
                }
                // a flag either side of the lip, red on the left, blue on the right
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    Vector2 f = lipAt + across * (sgn * (width / 2f + 1.2f));
                    var fp = new Vector3(f.x - root.x, HeightAt(f) - root.y, f.y - root.z);
                    Kit.AddBox(flags, fp, new Vector3(0.08f, 2.4f, 0.08f), new Color(0.3f, 0.3f, 0.32f));
                    Kit.AddBox(flags, fp + Vector3.up * 1.8f + new Vector3(down.x, 0f, down.y) * 0.35f, new Vector3(0.04f, 0.5f, 0.7f), sgn < 0 ? new Color(0.85f, 0.12f, 0.1f) : new Color(0.12f, 0.35f, 0.85f), Mathf.Atan2(down.x, down.y) * Mathf.Rad2Deg);
                }
                kickers++;
            }
            // (its object is named as the pistes' sheet, which is what Winter Walk rides on; its mesh keeps its own name, or
            // the sheet's own mesh, saved under that name later, would replace it)
            b.MeshPiece("Terrain Park", park.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), true).Named("Piste Sheet");
            // (No half-pipe since 2026-12-17. It was a channel sixty metres long from HalfPipeAlong, 1170 down the old face:
            // on the half-size face that put its top 8 m below where Big Air's riders land, its walls' open ends in the
            // way of the two outer lanes, and its lower half across the middle run, the left wall's 3.6 m outer face
            // through Downhill's sixth row. Nor did it work: its floor began as an upright 15 cm, the ground it stood on
            // came up through it every few metres, and a test boarder sent down it wall to wall was stopped a dozen
            // times and never left the floor. A pipe needs a pitch of its own, level across, of about 18 degrees; the
            // face has none free.)
            Debug.Log("[BWM] Winter Isle terrain park: " + kickers + " kickers");
        }

        // 14. The coal mine under the mountain (WinterIsleMine)
        WinterIsleMine.Build(b, root, HeightAt);
        if (rail) WinterIsleRail.Build(b, root, HeightAt);      // the mountain railway
        WinterIsleAirport.Build(b, root, HeightAt);              // the airport and the summit's airstrip
        if (rail)
        {
            float nearest = float.MaxValue;
            foreach (Vector3 lp in WinterIsleRail.Line) nearest = Mathf.Min(nearest, WinterIsleAirport.Outside(new Vector2(lp.x, lp.z)));
            Debug.Log("[BWM] Winter Isle: the railway passes " + Sdk.F(nearest) + " m from the airport's ground");
        }

        // 12. The pistes' surface: an unseen sheet a hand's breadth over the snow of the three runs and the bowl, with
        //     no friction at all, so that anyone who steps onto a piste slides down it. (A spike: whether the game's
        //     player slides on it is to be seen in the game.)
        {
            var sheet = new List<Vector3>();
            var sheetTris = new List<int>();
            var corner = new Dictionary<int, int>();
            int Corner(int k)
            {
                if (corner.TryGetValue(k, out int at)) return at;
                Vector2 p = At(k);
                corner[k] = sheet.Count;
                sheet.Add(new Vector3(p.x - root.x, height[k] + 0.08f - root.y, p.y - root.z));
                return corner[k];
            }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int k = j * row + i;
                    if (!Whole(i, j) || !(height[k] > 4f) || Piste(At(k) + new Vector2(Cell, Cell) * 0.5f) < 0.7f) continue;
                    int a = Corner(k), bb = Corner(k + 1), c = Corner(k + row), d = Corner(k + row + 1);
                    sheetTris.Add(a); sheetTris.Add(c); sheetTris.Add(bb);
                    sheetTris.Add(bb); sheetTris.Add(c); sheetTris.Add(d);
                }
            var sheetMesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            sheetMesh.SetVertices(sheet);
            sheetMesh.SetTriangles(sheetTris, 0);
            sheetMesh.RecalculateBounds();
            sheetMesh = b.SaveMesh("Piste Sheet", sheetMesh);
            var slick = new PhysicsMaterial("Piste") { dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum };
            UnityEditor.AssetDatabase.DeleteAsset("Assets/Puzzles/WinterIsle/Piste.physicMaterial");
            UnityEditor.AssetDatabase.CreateAsset(slick, "Assets/Puzzles/WinterIsle/Piste.physicMaterial");
            var sheetGo = new GameObject("Piste Sheet");
            sheetGo.transform.SetParent(b.Root.transform, false);
            MeshCollider sheetCollider = sheetGo.AddComponent<MeshCollider>();
            sheetCollider.sharedMesh = sheetMesh;
            sheetCollider.sharedMaterial = slick;
            Debug.Log("[BWM] Winter Isle pistes: " + (sheetTris.Count / 6 * Cell * Cell / 10000f).ToString("0.0") + " ha of run");
        }

        // 13. Ski gear: a ski, a snowboard and a pole as models that Winter Walk puts on whoever holds the item (GearFit.cs),
        //     and stands of the items to pick up.
        {
            Material gear = b.ShaderMaterial("BWM/Snowy", "Gear", m => m.SetFloat("_SnowLine", 2f));
            var gearModels = new GameObject("Gear Models");
            gearModels.transform.SetParent(b.Root.transform, false);
            // (drawn in detail, with boots, since 2026-12-16: ItemModels.cs. A ski's origin is where the wearer's foot bone goes;
            // the board's feet go at its "Foot L" and "Foot R"; a pole hangs from the hand. One model a colour, as the items'.)
            void Worn(string name, Mesh gearMesh, params Vector4[] feet)
            {
                var go = new GameObject(name);
                go.transform.SetParent(gearModels.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh(name, gearMesh);
                go.AddComponent<MeshRenderer>().sharedMaterial = gear;
                for (int k = 0; k < feet.Length; k++)
                {
                    var socket = new GameObject(k == 0 ? "Foot L" : "Foot R");
                    socket.transform.SetParent(go.transform, false);
                    socket.transform.localPosition = new Vector3(feet[k].x, feet[k].y, feet[k].z);
                    socket.transform.localRotation = Quaternion.Euler(0f, feet[k].w, 0f);
                }
                go.SetActive(false);
            }
            for (int k = 0; k < ItemModels.SkiColours.Length; k++) Worn("Worn Ski " + k, ItemModels.WornSki(ItemModels.SkiColours[k]));
            for (int k = 0; k < ItemModels.BoardColours.Length; k++) Worn("Worn Board " + k, ItemModels.WornBoard(ItemModels.BoardColours[k]), ItemModels.BoardFoot);
            Worn("Worn Pole", ItemModels.Pole());
            // the stands: a low table either side of the way out of the gondola's top station and of each of the ski
            // lift's stations (and by Big Air's, Slalom's and Downhill's huts), three pairs of skis on one and two boards
            // on the other, for the taking. Whoever holds a pair has it on their feet (Winter Walk's SkiDriver), and gear
            // left lying comes back to its place (DiscGolf). Until 2026-11-29 these were racks that put gear on whoever
            // walked up to them (the user: "walk-up pickup should also be removed for skis and jetpacks").
            var rackMesh = new MeshBuilder();
            var rackLook = new MeshBuilder();      // (drawn in detail, 2026-12-11; rackMesh stays the collider)
            Material gearItem = b.ShaderMaterial("BWM/Snowy", "Bare", m => m.SetFloat("_SnowLine", 2f));
            Color[] skiColours = ItemModels.SkiColours, boardColours = ItemModels.BoardColours;
            int standSkis = 0, standBoards = 0;
            // where the piste furniture's marker poles will stand (the same rule as below): a run-edge pole stood at the
            // corner of the ski table by Big Air's hut
            var poleSpots = new List<Vector2>();
            for (int run = 0; run < 3; run++)
                for (float d = 90f; d < SkiRadius - 90f; d += d < 560f ? 22.5f : 11.25f)
                {
                    if (d < 560f && run != 1) continue;
                    Vector2 runMid = RunCentre(run, d, out float runHalf), runNext = RunCentre(run, d + 6f, out _);
                    Vector2 runDir = (runNext - runMid).normalized, runSide = new Vector2(runDir.y, -runDir.x);
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        Vector2 q = runMid + runSide * (sgn * (runHalf + 4f));
                        if (!(HeightAt(q) > 3f) || Groomed(q) > 0.3f) continue;
                        poleSpots.Add(q);
                    }
                }
            void Racks(Vector2 centre, Vector2 outDir, int index)
            {
            Vector2 sideDir = new Vector2(outDir.y, -outDir.x);
            for (int which = 0; which < 2; which++)
            {
                // (the ground as drawn, from the last build's logs\WinterIsle.drawn, where there is one: the drawn ground is
                // not the height grid near a top or inside a pad puzzle's flat, and the summit's table, inside Summit Shot's,
                // stood 0.7 m into the snow drawn at the pad's level; the clip check, 2026-12-11)
                float RackGround(Vector2 q) { float dq = ClipCheck.DrawnSurface(q.x, q.y); return float.IsNaN(dq) ? HeightAt(q) : dq; }
                // on the highest of its corners, each leg down to the ground under it, at the flattest spot up to 12 m out
                // from its place and 8 m to its outer side (one stood half in the slope by the ski lift's top station, on
                // a crag falling 4 m across the table: the clipping check of 2026-12-11)
                Vector2 nominal = centre + sideDir * (which == 0 ? -5f : 5f), outer = sideDir * (which == 0 ? -1f : 1f);
                // (and never within 10 m of a lift's or the gondola's station: the summit's skis stood inside the gondola's top
                // station, 4.8 m from its middle. By a piste, 'out' is towards the run, so those only move along its edge.)
                Vector2 at = nominal;
                float ground = 0f, lowest = 0f, bestScore = float.MaxValue;
                float maxDa = index >= 3 ? 0f : 12f, maxDs = 8f;
                bool NearStation(Vector2 q)
                {
                    foreach (Vector2 st in new[] { GondolaTop, GondolaBottom, SkiLiftTop, SkiLiftBottom }) if ((q - st).magnitude < 10f) return true;
                    foreach (var l in Lamps) if ((new Vector2(l.at.x, l.at.z) - q).magnitude < 2.2f) return true;
                    foreach (Vector2 ps in poleSpots) if ((ps - q).magnitude < 1.9f) return true;
                    return false;
                }
                for (int pass = 0; pass < 2 && bestScore == float.MaxValue; pass++)
                    for (float da = index >= 3 ? -6f : 0f; da <= maxDa + 0.01f; da += 2f)      // (by a piste, away from the run up to 6 m: Downhill's boards stood over a 2.5 m fall)
                        for (float ds = 0f; ds <= maxDs + 0.01f; ds += 2f)
                        {
                            Vector2 c = nominal + outDir * da + outer * ds;
                            if (pass == 0 && NearStation(c)) continue;      // (a second pass takes any, should none be clear)
                            float hi = RackGround(c), lo = hi;
                            foreach (int sa in new[] { -1, 1 })
                                foreach (int sb in new[] { -1, 1 })
                                {
                                    float h = RackGround(c + sideDir * (sa * 1.3f) + outDir * (sb * 0.9f));
                                    hi = Mathf.Max(hi, h); lo = Mathf.Min(lo, h);
                                }
                            float score = hi - lo + 0.04f * (Mathf.Abs(da) + ds);
                            if (score < bestScore) { bestScore = score; at = c; ground = hi; lowest = lo; }
                        }
                if (NearStation(at)) Debug.Log("[BWM] Winter Isle: ski table " + index + "/" + which + " found no place clear of the stations");
                float legDrop = ground - lowest;
                if (legDrop > 0.6f) Debug.Log("[BWM] Winter Isle: ski table " + index + "/" + which + " at " + Sdk.F(at.x) + ", " + Sdk.F(at.y) + " stands on ground falling " + Sdk.F(legDrop) + " m under it");
                var foot = new Vector3(at.x - root.x, ground - root.y, at.y - root.z);
                float standYaw = Mathf.Atan2(outDir.x, outDir.y) * Mathf.Rad2Deg;      // its long side across the way out
                var along = new Vector3(sideDir.x, 0f, sideDir.y);
                Kit.AddBox(rackMesh, foot + Vector3.down * 0.3f, new Vector3(2.4f, 0.72f, 1.6f), new Color(0.4f, 0.28f, 0.18f), standYaw);
                Kit.AddBox(rackMesh, foot + Vector3.up * 0.42f, new Vector3(2.5f, 0.05f, 1.7f), new Color(0.3f, 0.2f, 0.13f), standYaw);
                {
                    // a trestle table: a planked top with a rim, an apron, four splayed legs on the snow, a red skirt board
                    var fr = new Buildings.Frame(foot, new Vector3(outDir.x, 0f, outDir.y));
                    Quaternion q = fr.Q;
                    Color plank = new Color(0.46f, 0.32f, 0.2f), dark = new Color(0.3f, 0.2f, 0.13f);
                    for (int k = 0; k < 6; k++)
                        Shapes.Bevel(rackLook, fr.P(0f, 0.445f, -0.7f + k * 0.28f), new Vector3(2.5f, 0.05f, 0.27f), 0.008f, Shapes.Shade(plank, 0.92f + 0.03f * (k % 3)), q);
                    foreach (int sz in new[] { -1, 1 }) Shapes.Bevel(rackLook, fr.P(0f, 0.48f, sz * 0.83f), new Vector3(2.52f, 0.04f, 0.05f), 0.006f, dark, q);
                    foreach (int sx in new[] { -1, 1 }) Shapes.Bevel(rackLook, fr.P(sx * 1.23f, 0.48f, 0f), new Vector3(0.05f, 0.04f, 1.66f), 0.006f, dark, q);
                    foreach (int sz in new[] { -1, 1 }) Shapes.Bevel(rackLook, fr.P(0f, 0.33f, sz * 0.75f), new Vector3(2.3f, 0.18f, 0.05f), 0.008f, new Color(0.7f, 0.12f, 0.1f), q);
                    foreach (int sx in new[] { -1, 1 })
                        foreach (int sz in new[] { -1, 1 })
                        {
                            Vector3 legFoot = fr.P(sx * 1.16f, 0f, sz * 0.74f);
                            float under = RackGround(new Vector2(legFoot.x + root.x, legFoot.z + root.z)) - ground;      // (the ground under this leg, from the top corner's)
                            Shapes.Beam(rackLook, fr.P(sx * 1.08f, 0.42f, sz * 0.66f), fr.P(sx * 1.16f, under - 0.25f, sz * 0.74f), fr.f, 0.08f, 0.08f, dark);
                        }
                    if (legDrop < 0.15f) foreach (int sx in new[] { -1, 1 }) Shapes.Bevel(rackLook, fr.P(sx * 1.1f, 0.05f, 0f), new Vector3(0.05f, 0.05f, 1.4f), 0.005f, dark, q);
                }
                int count = which == 0 ? 3 : 2;
                for (int n = 0; n < count; n++)
                {
                    Vector3 p = foot + along * ((n - (count - 1) * 0.5f) * (which == 0 ? 0.36f : 0.5f)) + Vector3.up * 0.5f;
                    Piece item = which == 0
                        ? b.Item("Skis " + (++standSkis + 100), SummitDiscGolfPuzzle.SkisMesh(skiColours[n % 3]), gearItem, p.x, p.z, p.y, 3f, false)
                        : b.Item("Snowboard " + (++standBoards + 100), SummitDiscGolfPuzzle.BoardMesh(boardColours[n % 2]), gearItem, p.x, p.z, p.y, 3f, false);
                    item.Set("PuzzleItem", "savesOnReload", false);
                    item.Transform.rotation = Quaternion.Euler(0f, standYaw, 0f);
                }
            }
            }
            Vector2 faceDown = new Vector2(Mathf.Cos(SkiBearing), Mathf.Sin(SkiBearing));
            Racks(Peak + faceDown * 16f, faceDown, 0);
            Vector2 liftDir = (SkiLiftTop - SkiLiftBottom).normalized;
            Racks(SkiLiftBottom - liftDir * 13f, -liftDir, 1);
            Racks(SkiLiftTop + liftDir * 12f, liftDir, 2);
            // Big Air's start hut (run 2, along 1030, on the run's right): a pair 3 m off the run's edge, 5 m up and down
            // the run from the hut, so a lobby can retry without riding the lift (BigAir.impl.md)
            {
                Vector2 airMid = RunCentre(2, 1030f * SkiK, out float airHalf);
                Vector2 airDown = (RunCentre(2, 1030f * SkiK + 1f, out _) - RunCentre(2, 1030f * SkiK - 1f, out _)).normalized, airRight = new Vector2(airDown.y, -airDown.x);
                Racks(airMid + airRight * (airHalf + 3f), -airRight, 3);
            }
            // Slalom's hut (run 0, along 600, on the hut's side): the same, for the Row Clock's retries (Slalom.impl.md)
            {
                Vector2 slMid = RunCentre(0, 600f * SkiK, out float slHalf);
                Vector2 slDown = (RunCentre(0, 600f * SkiK + 6f, out _) - slMid).normalized, slAcross = new Vector2(slDown.y, -slDown.x);
                Vector2 slHut = Vector2.Dot(SlalomPuzzle.Site - slMid, slAcross) >= 0f ? slAcross : -slAcross;
                Racks(slMid + slHut * (slHalf + 5f), -slHut, 4);
            }
            // Downhill's start pad (off run 1's edge beside the ski lift's top station): a pair on the run's edge by
            // the pad, 3 m off the piste. Gear comes off 6 s after its wearer is off a piste (SkiDriver), and the
            // lift-top pair is a longer walk than that from the pad's gate.
            {
                Vector2 dhPad = DownhillPuzzle.StartSite;
                float dhAlong = (dhPad - Peak).magnitude;
                Vector2 dhMid = RunCentre(1, dhAlong, out float dhHalf);
                Vector2 dhDown = (RunCentre(1, dhAlong + 3f, out _) - RunCentre(1, dhAlong - 3f, out _)).normalized, dhAcross = new Vector2(dhDown.y, -dhDown.x);
                Vector2 dhSide = Vector2.Dot(dhPad - dhMid, dhAcross) >= 0f ? dhAcross : -dhAcross;
                Racks(dhMid + dhSide * (dhHalf + 3f) + dhDown * 12f, -dhSide, 5);
                Debug.Log($"[BWM] Downhill's racks: the pad is {Vector2.Dot(dhPad - dhMid, dhSide) - dhHalf:0.0} m off run 1's edge at along {dhAlong:0}");
            }
            {
                Piece racks = b.MeshPiece("Gear Racks", rackLook.ToMesh(), gear, false);
                racks.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Gear Racks Collider", rackMesh.ToMesh());
            }
            Debug.Log("[BWM] Winter Isle: " + standSkis + " pairs of skis and " + standBoards + " snowboards on stands");

            // piste furniture: orange marker poles down both edges of every run, slalom gates down the middle run
            // (red and blue flags alternately, set to one runSide then the other), a finish arch and a lodge at the foot
            var furniture = new MeshBuilder();
            Vector3 Ground3(Vector2 q) => new Vector3(q.x - root.x, HeightAt(q) - root.y, q.y - root.z);
            // A trail map: a board on two posts under a little roof, the mountain's three runs drawn on it as stripes from
            // a white peak in their poles' colours (blue, red, black), and the ski lift's line across
            void TrailMap(Vector2 boardAt, float boardYaw)
            {
                Quaternion bt = Quaternion.Euler(0f, boardYaw, 0f);
                Vector3 boardFoot = Ground3(boardAt);
                var post = new Color(0.36f, 0.24f, 0.15f);
                // (as high as the ground under either end, each post down to its own ground: on the slope by the ski lift's
                // top the board's low edge stood 0.8 m in the snow)
                foreach (float ex in new[] { -1.85f, 1.85f })
                {
                    Vector3 off = bt * new Vector3(ex, 0f, 0f);
                    boardFoot.y = Mathf.Max(boardFoot.y, Ground3(boardAt + new Vector2(off.x, off.z)).y);
                }
                foreach (float ex in new[] { -1.7f, 1.7f })
                {
                    Vector3 off = bt * new Vector3(ex, 0f, 0f);
                    Vector3 postFoot = Ground3(boardAt + new Vector2(off.x, off.z)) - Vector3.up * 0.2f;
                    Kit.AddBox(furniture, postFoot, new Vector3(0.18f, boardFoot.y + 3.4f - postFoot.y, 0.18f), post, boardYaw);
                }
                Kit.AddBox(furniture, boardFoot + bt * new Vector3(0f, 1.3f, 0.12f), new Vector3(3.6f, 2.1f, 0.1f), new Color(0.93f, 0.93f, 0.9f), boardYaw);
                Kit.AddBox(furniture, boardFoot + bt * new Vector3(0f, 3.4f, 0.12f), new Vector3(4.0f, 0.3f, 0.5f), post, boardYaw);      // a little roof
                Kit.AddBox(furniture, boardFoot + bt * new Vector3(0f, 2.75f, 0.19f), new Vector3(0.5f, 0.35f, 0.04f), new Color(0.55f, 0.6f, 0.7f), boardYaw);
                Color[] runColours = { new Color(0.12f, 0.32f, 0.85f), new Color(0.85f, 0.15f, 0.1f), new Color(0.08f, 0.08f, 0.1f) };
                for (int rc = 0; rc < 3; rc++)
                    for (int seg = 0; seg < 5; seg++)
                    {
                        float sx = (rc - 1) * (0.25f + seg * 0.18f) + Mathf.Sin(seg * 1.7f + rc) * 0.08f;
                        Kit.AddBox(furniture, boardFoot + bt * new Vector3(sx, 2.45f - seg * 0.3f, 0.19f), new Vector3(0.09f, 0.32f, 0.04f), runColours[rc], boardYaw);
                    }
                Kit.AddBox(furniture, boardFoot + bt * new Vector3(0f, 1.42f, 0.19f), new Vector3(3.0f, 0.1f, 0.04f), new Color(0.3f, 0.3f, 0.35f), boardYaw);      // the lift's line
            }
            // ...one by the gondola's top station, facing those leaving it, and one at the ski lift's top
            Vector2 faceDownMap = new Vector2(Mathf.Cos(SkiBearing), Mathf.Sin(SkiBearing)), faceSideMap = new Vector2(faceDownMap.y, -faceDownMap.x);
            TrailMap(Peak + faceDownMap * 21f + faceSideMap * 9f, Mathf.Atan2(-faceDownMap.x, -faceDownMap.y) * Mathf.Rad2Deg);
            Vector2 liftDirMap = (SkiLiftTop - SkiLiftBottom).normalized;
            TrailMap(SkiLiftTop + liftDirMap * 13f + new Vector2(liftDirMap.y, -liftDirMap.x) * 5f, Mathf.Atan2(-liftDirMap.x, -liftDirMap.y) * Mathf.Rad2Deg);
            int markers = 0, gates = 0;
            string gateLog = "";
            for (int run = 0; run < 3; run++)
                for (float d = 90f; d < SkiRadius - 90f; d += d < 560f ? 22.5f : 11.25f)      // (from the top: in the bowl too, the runs need marking)      // from where the forest begins: in the open bowl they were a scatter of sticks
                {
                    if (d < 560f && run != 1) continue;      // (in the open bowl three runs' poles stood scattered over it)
                    Vector2 runMid = RunCentre(run, d, out float runHalf), runNext = RunCentre(run, d + 6f, out _);
                    Vector2 runDir = (runNext - runMid).normalized, runSide = new Vector2(runDir.y, -runDir.x);
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        Vector2 q = runMid + runSide * (sgn * (runHalf + 4f));
                        if (!(HeightAt(q) > 3f)) continue;
                        if (Groomed(q) > 0.3f) continue;      // (where two runs meet, one's edge lies inside the other: no poles across a run)
                        // coloured by the run, as a resort's are (blue, red, black), with an orange band at the top
                        Color runColour = run == 0 ? new Color(0.12f, 0.32f, 0.85f) : run == 1 ? new Color(0.85f, 0.12f, 0.1f) : new Color(0.07f, 0.07f, 0.09f);
                        Kit.AddBox(furniture, Ground3(q), new Vector3(0.14f, 2.7f, 0.14f), runColour);
                        Kit.AddBox(furniture, Ground3(q) + Vector3.up * 2.7f, new Vector3(0.15f, 0.5f, 0.15f), new Color(0.95f, 0.45f, 0.08f));
                        Kit.AddBox(furniture, Ground3(q) + Vector3.up * 3.2f, new Vector3(0.22f, 0.12f, 0.22f), new Color(0.1f, 0.1f, 0.1f));
                        markers++;
                    }
                    if (run == 1 && (Mathf.RoundToInt(d / 11.25f) % 6 == 0))
                    {
                        // a gate: two poles and a flag between them, to one runSide of the run's middle
                        int flip = ((int)(d / 90f) % 2 == 0) ? 1 : -1;
                        Color flag = flip > 0 ? new Color(0.85f, 0.1f, 0.1f) : new Color(0.1f, 0.3f, 0.85f);
                        Vector2 g0 = runMid + runSide * (flip * runHalf * 0.4f), g1 = g0 + runSide * (flip * 2.4f);
                        if (!(HeightAt(g0) > 3f)) continue;
                        float gateYaw = Mathf.Atan2(runSide.x, runSide.y) * Mathf.Rad2Deg;
                        // (the flag 1.2 m over the higher pole's ground and each pole up to its top: hung from the ground at its middle,
                        // on the run's side slope its uphill end stood 0.45 m in the snow; the clip check, 2026-12-11)
                        Vector3 gm = Ground3((g0 + g1) * 0.5f);
                        float flagLow = Mathf.Max(gm.y, Mathf.Max(Ground3(g0).y, Ground3(g1).y)) + 1.2f;
                        foreach (Vector2 gp in new[] { g0, g1 })
                            Kit.AddBox(furniture, Ground3(gp), new Vector3(0.1f, Mathf.Max(2.4f, flagLow + 1.2f - Ground3(gp).y), 0.1f), flag);
                        Kit.AddBox(furniture, new Vector3(gm.x, flagLow, gm.z), new Vector3(0.05f, 1.1f, 2.4f), flag, gateYaw);
                        gates++;
                        gateLog += (gateLog.Length > 0 ? "; " : "") + Sdk.F(gm.x + root.x) + ", " + Sdk.F(gm.z + root.z);
                    }
                }
            // the finish: an arch across the middle run near its foot, and a lodge beside it
            {
                Vector2 runMid = RunCentre(1, SkiRadius - 110f, out float runHalf), runNext = RunCentre(1, SkiRadius - 104f, out _);
                Vector2 runDir = (runNext - runMid).normalized, runSide = new Vector2(runDir.y, -runDir.x);
                float archYaw = Mathf.Atan2(runSide.x, runSide.y) * Mathf.Rad2Deg;
                // the arch: two red towers 9 m either side of the middle (not across the whole run-out), a beam and a
                // blue banner with a white band under it
                float archHalf = Mathf.Min(runHalf * 0.8f, 9f);
                float archFoot = Mathf.Min(HeightAt(runMid - runSide * archHalf), HeightAt(runMid + runSide * archHalf)) - root.y;
                Vector3 archMid = new Vector3(runMid.x - root.x, archFoot, runMid.y - root.z);
                foreach (int sgn in new[] { -1, 1 })
                {
                    Vector2 towerAt = runMid + runSide * (sgn * archHalf);
                    Kit.AddBox(furniture, Ground3(towerAt), new Vector3(1.1f, archFoot + 7.4f - (HeightAt(towerAt) - root.y), 1.1f), new Color(0.8f, 0.12f, 0.1f));
                }
                Kit.AddBox(furniture, archMid + Vector3.up * 6.2f, new Vector3(0.6f, 1.2f, archHalf * 2f + 1.1f), new Color(0.85f, 0.1f, 0.1f), archYaw);
                Kit.AddBox(furniture, archMid + Vector3.up * 4.3f, new Vector3(0.14f, 1.9f, archHalf * 2f - 1.1f), new Color(0.12f, 0.28f, 0.72f), archYaw);
                Kit.AddBox(furniture, archMid + Vector3.up * 4.95f, new Vector3(0.2f, 0.42f, archHalf * 2f - 3.5f), new Color(0.96f, 0.96f, 0.94f), archYaw);
                Kit.AddBox(furniture, archMid + Vector3.up * 4.1f, new Vector3(0.2f, 0.18f, archHalf * 2f - 6f), new Color(0.96f, 0.96f, 0.94f), archYaw);
                // the lodge stands off the run-out's edge, a little below the arch, where the view up from the foot
                // takes it in with the arch
                Vector2 lodge = LodgeSpots().lodge;
                // the trail map, beside the deck, facing up the run to skiers arriving
                TrailMap(runMid + runSide * (Mathf.Min(runHalf, 24f) + 5f) + runDir * 2f, Mathf.Atan2(-runDir.x, -runDir.y) * Mathf.Rad2Deg);
                float lodgeYaw = Mathf.Atan2(runDir.x, runDir.y) * Mathf.Rad2Deg;
                // the lodge: a big log A-frame facing the run, a long row of lit windows, a deck with benches in front,
                // and a smaller hut beside it
                var lodgeGlow = new MeshBuilder();
                float faceRun = LodgeYaw;      // (facing the finish; the search above sets it)
                Vector3 lodgeFoot = Ground3(lodge);
                var lodgeMesh = new MeshBuilder();
                // its front: a row of tall windows in the log wall and a row of small ones in the gable (until 2026-12-11
                // glowing panes laid over the wall after the cabin was built; now set into it with frames)
                Kit.FitCabin(b, Kit.AddCabin(lodgeMesh, lodgeGlow, lodgeFoot, new Vector2(12f, 18f), faceRun, 4401, Kit.LodgeFront()), "Lodge", root);
                Lamp(root + Kit.AddPorchLamp(lodgeMesh, lodgeGlow, lodgeFoot, new Vector2(12f, 18f), faceRun));
                b.MeshPiece("Cabin Lodge", lodgeMesh.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), false);
                Quaternion lt = Quaternion.Euler(0f, faceRun, 0f);
                Kit.AddBox(furniture, lodgeFoot + lt * new Vector3(0f, 0f, 12f), new Vector3(14f, 0.35f, 5.5f), new Color(0.42f, 0.29f, 0.18f), faceRun);      // the deck
                for (int bi = -1; bi <= 1; bi += 2)
                {
                    Kit.AddBox(furniture, lodgeFoot + lt * new Vector3(bi * 4f, 0.35f, 13.5f), new Vector3(3f, 0.45f, 0.5f), new Color(0.36f, 0.24f, 0.15f), faceRun);      // benches
                    Kit.AddBox(furniture, lodgeFoot + lt * new Vector3(bi * 4f, 0.8f, 13.5f), new Vector3(1.4f, 0.08f, 0.9f), new Color(0.36f, 0.24f, 0.15f), faceRun);
                }
                var hutMesh = new MeshBuilder();
                Vector2 hutAt = LodgeSpots().hut;
                Kit.FitCabin(b, Kit.AddCabin(hutMesh, lodgeGlow, Ground3(hutAt), new Vector2(5f, 6f), HutYaw, 4402), "Lodge Hut", root);
                b.MeshPiece("Cabin Lodge Hut", hutMesh.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), false);
                Debug.Log("[BWM] Winter Isle: the lodge stands " + Sdk.F(WinterIsleMine.LineDistance(lodge)) + " m from the mine's line, its hut " + Sdk.F(WinterIsleMine.LineDistance(hutAt)) + " m; their floors at " + Sdk.F(lodgeFoot.y + root.y) + " and " + Sdk.F(HeightAt(hutAt)) + " m");
                b.MeshPiece("Lodge Windows", lodgeGlow.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Lantern Glow", m => { m.SetFloat("_Twinkle", 0.12f); m.SetFloat("_Glow", 2.2f); m.SetFloat("_Speed", 3.1f); }), false);
            }
            b.MeshPiece("Piste Furniture", furniture.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), false);
            Debug.Log("[BWM] Winter Isle pistes: " + markers + " marker poles, " + gates + " slalom gates, a finish arch and a lodge");
            Debug.Log("[BWM] Winter Isle pistes: the slalom gates (world x, z): " + gateLog);
        }

        b.RegisterLand(X0, Z0, Cell, nx, nz, land, blocked);

        // 9. The way over from the mainland (the user, 2026-11-22: the old causeway began on the rocks beyond the beach,
        //    hard to find from the training area; its gate's beam floated; "have it be a covered bridge adorned with
        //    decorations"). A covered bridge crosses the shallows from where the training area's exit walkway comes down to
        //    the beach to the island's landing. The island's landing and coast are unchanged (ShorePoint still guards them).
        {
            Material bare = b.ShaderMaterial("BWM/Snowy", "Bare", m => m.SetFloat("_SnowLine", 2f));
            Material snowy = b.ShaderMaterial("BWM/Snowy", "Snowy");
            Vector3 L3(Vector2 q, float y) => new Vector3(q.x - root.x, y - root.y, q.y - root.z);
            // the ground under a point: the island's own, else the mainland's (the game's terrain, from the map)
            float Ground(Vector2 q)
            {
                float h = HeightAt(q);
                if (!float.IsNaN(h) && h > 0.3f) return h;
                return b.Ground.At(q.x, q.y, out float m) && !float.IsNaN(m) ? m : 1.2f;
            }
            Color red = new Color(0.62f, 0.12f, 0.1f), white = new Color(0.94f, 0.93f, 0.9f), wood = new Color(0.36f, 0.25f, 0.17f), dark = new Color(0.22f, 0.15f, 0.1f);
            Color green = new Color(0.1f, 0.34f, 0.17f), gold = new Color(0.95f, 0.72f, 0.2f), stone = new Color(0.46f, 0.47f, 0.5f);

            // the bridge: from the mainland's water's edge to the landing, the deck sloping gently between the ground at its ends
            Vector2 bridgeA = new Vector2(-382f, -719.7f), bridgeB = landing + (landing - new Vector2(-382f, -719.7f)).normalized * 2f;      // (the portal just north of the walkway's last stairs, which land at -378.4, -724.8: clear of them)
            Vector2 u = (bridgeB - bridgeA).normalized, sd = new Vector2(u.y, -u.x);
            float bridgeLength = (bridgeB - bridgeA).magnitude;
            float bridgeYaw = Mathf.Atan2(u.x, u.y) * Mathf.Rad2Deg;
            float deckA = Mathf.Max(Ground(bridgeA), 0.9f) + 0.25f, deckB = Mathf.Max(Ground(bridgeB), 0.9f) + 0.25f;
            float DeckAt(float t) => Mathf.Lerp(deckA, deckB, t / bridgeLength);
            Vector2 AtB(float t, float across) => bridgeA + u * t + sd * across;
            const float HalfIn = 2.0f, WallTop = 3.0f, Eave = 2.75f, Ridge = 1.7f;      // half width inside, wall height, eave half width, ridge over the walls

            var frame = new MeshBuilder();      // deck, walls, beams, piers: solid, never snowy (since 2026-12-11 only the collider)
            var roof = new MeshBuilder();       // the roof: takes snow on top (since 2026-12-11 only the collider)
            var deco = new MeshBuilder();       // garlands, baubles, wreaths, stars: no collider
            var look = new MeshBuilder();       // (2026-12-11) what is drawn: board-and-batten walls with lattice bracing over them,
                                                // a shingled roof with icicles, stone piers, the portals' gables trimmed
            var bridgeRandom = new System.Random(4427);
            float Rb(float lo, float hi) => lo + (hi - lo) * (float)bridgeRandom.NextDouble();
            Quaternion bq = Quaternion.Euler(0f, bridgeYaw, 0f);
            Color dryRed = Kit.Dry(red), dryWhite = Kit.Dry(white), dryDark = Kit.Dry(dark);
            void Both(MeshBuilder mb, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color col) { mb.Quad(p0, p1, p2, p3, col); mb.Quad(p0, p3, p2, p1, col); }

            // ---- (2026-12-21) the bridge is a moving walkway, and dressed for Christmas ----
            // The user: "the bridge to the island is far too long by foot. Have the bridge function as a two-way conveyer
            // belt (like an Airport's accelerators for folks walking around) so players can get on the island quicker, and
            // decorate the bridge beautifully for Christmas." (It is 83.7 m: 46 s at the game's walk.)
            // Two belts, each on the right of whoever rides it, a railing between them. Nothing here moves, and nothing is
            // newly solid but that railing and the portals' columns: a belt is a strip drawn on the deck (BWM/Belt runs its
            // tread and its chasing lights) under an empty box "Moving Walkway <name> <m/s>" over its lane, by which Winter
            // Walk (Walkway.cs) carries whoever stands on the deck there. A belt creeps at its ends and takes BeltRamp
            // metres to reach its speed, as an airport's accelerating walkways do: BeltRamp and BeltSlow are Walkway.cs's
            // Ramp and Slow, and the tread is drawn from the same numbers (BeltTime): change them in both places.
            const float BeltSpeed = 7f, BeltRamp = 8f, BeltSlow = 1f;
            const float BeltIn = 2.6f;                          // plain deck inside each portal before a belt begins
            const float LaneNear = 0.19f, LaneFar = 1.69f;      // a belt's two edges, from the bridge's middle line
            float beltLength = bridgeLength - 2f * BeltIn;
            float BeltSpeedAt(float metresIn)
            {
                float fromEnd = Mathf.Min(metresIn, beltLength - metresIn);
                if (fromEnd <= 0f) return BeltSlow;
                float ramp = Mathf.Min(BeltRamp, beltLength / 2f);
                if (fromEnd >= ramp) return BeltSpeed;
                float ease = fromEnd / ramp;
                ease = ease * ease * (3f - 2f * ease);
                return BeltSlow + (BeltSpeed - BeltSlow) * ease;
            }
            // the seconds a point of a belt takes from the belt's start to 'metresIn' along it: BWM/Belt draws its tread in
            // that time less the clock, so every rib moves at the belt's own speed where it is
            const float BeltStep = 0.05f;
            int beltSteps = Mathf.CeilToInt(beltLength / BeltStep);
            var beltTimes = new float[beltSteps + 1];
            for (int beltStep = 1; beltStep <= beltSteps; beltStep++) beltTimes[beltStep] = beltTimes[beltStep - 1] + BeltStep / BeltSpeedAt((beltStep - 0.5f) * BeltStep);
            float BeltTime(float metresIn)
            {
                float cellAt = Mathf.Clamp(metresIn / BeltStep, 0f, beltSteps);
                int cell = Mathf.Min((int)cellAt, beltSteps - 1);
                return Mathf.Lerp(beltTimes[cell], beltTimes[cell + 1], cellAt - cell);
            }
            var beltMesh = new MeshBuilder();       // the belts' treads, their moving handrails and chasing lights (BWM/Belt)
            var ornaments = new MeshBuilder();      // bulbs, stars and lanterns' panes: what glows (BWM/FairyLight: uv.x 1 lit, uv.y its own phase)
            var ornamentRandom = new System.Random(8129);      // (its own run of numbers: the shingles' stay as they were)
            float Ro(float lo, float hi) => lo + (hi - lo) * (float)ornamentRandom.NextDouble();
            Color warm = new Color(1f, 0.82f, 0.52f), frost = new Color(0.8f, 0.92f, 1f), silver = new Color(0.75f, 0.78f, 0.82f), brass = new Color(0.72f, 0.56f, 0.24f);
            Color[] festive = { new Color(1f, 0.14f, 0.1f), new Color(0.12f, 0.85f, 0.22f), new Color(1f, 0.72f, 0.16f), new Color(0.22f, 0.45f, 1f), warm };
            int bridgeBulbs = 0;
            // a small faceted drop (a bulb): eight faces
            void Drop(MeshBuilder into, Vector3 where, float size, Vector2 mark, Color colour)
            {
                Vector3[] corner = { where + Vector3.up * size * 1.25f, where + Vector3.down * size * 1.25f, where + Vector3.right * size, where + Vector3.left * size, where + Vector3.forward * size, where + Vector3.back * size };
                int[] faces = { 0, 4, 2, 0, 3, 4, 0, 5, 3, 0, 2, 5, 1, 2, 4, 1, 4, 3, 1, 3, 5, 1, 5, 2 };
                for (int face = 0; face < faces.Length; face += 3) into.TriUV(corner[faces[face]], corner[faces[face + 1]], corner[faces[face + 2]], mark, mark, mark, colour);
            }
            void Bulb(Vector3 where, Color colour, float size = 0.032f) { Drop(ornaments, where, size, new Vector2(1f, Ro(0f, 1f)), colour); bridgeBulbs++; }
            // a five-pointed star that glows, facing 'facing' and the other way
            void GlowStar(Vector3 centre, Vector3 facing, Vector3 upward, float radius, float thick, Color colour)
            {
                facing.Normalize();
                Vector3 sideways = Vector3.Cross(upward, facing).normalized; upward = Vector3.Cross(facing, sideways);
                var mark = new Vector2(1f, Ro(0f, 1f));
                var rim = new Vector3[10];
                for (int point = 0; point < 10; point++)
                {
                    float angle = point * Mathf.PI / 5f, reach = point % 2 == 0 ? radius : radius * 0.42f;
                    rim[point] = centre + (sideways * Mathf.Sin(angle) + upward * Mathf.Cos(angle)) * reach;
                }
                for (int point = 0; point < 10; point++)
                {
                    ornaments.TriUV(centre + facing * thick, rim[point], rim[(point + 1) % 10], mark, mark, mark, colour);
                    ornaments.TriUV(centre - facing * thick, rim[(point + 1) % 10], rim[point], mark, mark, mark, Shapes.Shade(colour, 0.85f));
                }
            }
            // a round post in slanting red and white bands, as a candy cane's
            void CandyPole(MeshBuilder into, Vector3 foot, float tall, float radius)
            {
                const int Sides = 8;
                int rings = Mathf.Max(4, Mathf.RoundToInt(tall / (2f * Mathf.PI * radius / Sides)));
                Color stripeRed = Kit.Dry(new Color(0.74f, 0.07f, 0.07f)), stripeWhite = Kit.Dry(new Color(0.93f, 0.92f, 0.88f));
                for (int ring = 0; ring < rings; ring++)
                    for (int face = 0; face < Sides; face++)
                    {
                        float angle0 = 2f * Mathf.PI * face / Sides, angle1 = 2f * Mathf.PI * (face + 1) / Sides;
                        Vector3 out0 = new Vector3(Mathf.Cos(angle0), 0f, Mathf.Sin(angle0)), out1 = new Vector3(Mathf.Cos(angle1), 0f, Mathf.Sin(angle1));
                        Vector3 low = foot + Vector3.up * (tall * ring / rings), high = foot + Vector3.up * (tall * (ring + 1) / rings);
                        Color band = (face + ring) % 4 < 2 ? stripeRed : stripeWhite;
                        Creature.SQuad(into, low + out0 * radius, low + out1 * radius, high + out1 * radius, high + out0 * radius, out0, out1, out1, out0, band, band, band, band);
                    }
            }
            // a little iron lantern with glowing panes, hung 'drop' under a hook
            void HangLantern(Vector3 hook, float drop, float size)
            {
                Vector3 body = hook + Vector3.down * (drop + size * 0.8f);
                Shapes.Cyl(look, hook, body + Vector3.up * (size * 0.86f), 0.008f, 0.008f, dryDark, 4, false, false);
                Shapes.Bevel(look, body + Vector3.up * (size * 0.8f), new Vector3(size * 1.25f, size * 0.12f, size * 1.25f), 0.01f, dryDark, bq);
                Shapes.Bevel(look, body - Vector3.up * (size * 0.8f), new Vector3(size * 1.15f, size * 0.1f, size * 1.15f), 0.01f, dryDark, bq);
                foreach (int cornerX in new[] { -1, 1 })
                    foreach (int cornerZ in new[] { -1, 1 })
                        Shapes.Bevel(look, body + bq * new Vector3(cornerX * size * 0.5f, 0f, cornerZ * size * 0.5f), new Vector3(0.018f, size * 1.5f, 0.018f), 0f, dryDark, bq);
                Kit.AddGlow(ornaments, body, new Vector3(size * 0.86f, size * 1.4f, size * 0.86f), bridgeYaw, new Color(1f, 0.76f, 0.4f), Ro(0f, 1f));
            }
            // a level quad that faces up whichever way its corners run round
            void UpQuad(MeshBuilder into, Vector3 qa, Vector3 qb, Vector3 qc, Vector3 qd, Vector2 ta, Vector2 tb, Vector2 tc, Vector2 td, Color colour)
            {
                if (Vector3.Cross(qb - qa, qc - qa).y < 0f) into.QuadUV(qa, qb, qc, qd, ta, tb, tc, td, colour, colour, colour, colour);
                else into.QuadUV(qa, qd, qc, qb, ta, td, tc, tb, colour, colour, colour, colour);
            }
            // where a thing beside a portal stands: on the ground there, or, over the water or a drop, on a stone footing
            // built up to the deck (until 2026-12-21 the lantern north of the landing's portal stood on the sea's floor,
            // 6.8 m down, its lamp under the water)
            float Footing(Vector2 where, float deck, float wide)
            {
                float groundHere = Ground(where);
                if (groundHere >= deck - 0.9f) return groundHere;
                float low = groundHere - 0.6f, high = deck - 0.2f;
                Kit.AddBox(frame, L3(where, low), new Vector3(wide, high - low, wide), stone, bridgeYaw);
                Shapes.Bevel(look, L3(where, (low + high) / 2f), new Vector3(wide, high - low, wide), 0.04f, Shapes.Shade(stone, 0.85f), bq);
                return high;
            }
            Vector3 along3 = new Vector3(u.x, 0f, u.y), across3 = new Vector3(sd.x, 0f, sd.y);
            // a garland of fir along a line of points: a tube made bushy (its girth changing every hand's breadth), light
            // and dark by turns
            void Fir(MeshBuilder into, Vector3[] line, float thick)
            {
                float length = 0f;
                for (int at = 1; at < line.Length; at++) length += (line[at] - line[at - 1]).magnitude;
                int points = Mathf.Max(line.Length, Mathf.RoundToInt(length / 0.085f) + 1);
                var path = new Vector3[points]; var girth = new float[points];
                for (int at = 0; at < points; at++)
                {
                    float along = (float)at / (points - 1) * (line.Length - 1);
                    int piece = Mathf.Min((int)along, line.Length - 2);
                    path[at] = Vector3.Lerp(line[piece], line[piece + 1], along - piece);
                    girth[at] = thick * (at % 2 == 0 ? Ro(0.95f, 1.25f) : Ro(0.6f, 0.8f)) * (at == 0 || at == points - 1 ? 0.6f : 1f);
                }
                Creature.Tube(into, path, girth, tt => Shapes.Shade(green, 0.72f + 0.5f * Mathf.Abs(Mathf.Sin(tt * points * 1.57f))), 6);
            }
            // a festoon: bulbs on a wire that sags from point to point. Drawn bright only: it throws no light of its own
            // (the bridge's strings that do are few, so that the light they throw reaches far down it: see IsleGlow's 24)
            void Festoon(Vector3[] posts, float sag, float spacing, Color[] colours, float size)
            {
                int bulbAt = 0;
                for (int span = 0; span + 1 < posts.Length; span++)
                {
                    Vector3 hangA = posts[span], hangB = posts[span + 1];
                    float length = (hangB - hangA).magnitude;
                    Vector3 Hang(float along) => Vector3.Lerp(hangA, hangB, along) + Vector3.down * (sag * length * along * (1f - along));
                    int wires = Mathf.Max(4, Mathf.RoundToInt(length / 0.45f));
                    for (int wire = 0; wire < wires; wire++)
                        Shapes.Cyl(deco, Hang((float)wire / wires), Hang((wire + 1f) / wires), 0.006f, 0.006f, new Color(0.05f, 0.09f, 0.06f), 3, false, false);
                    int count = Mathf.Max(2, Mathf.RoundToInt(length / spacing));
                    for (int bulb = 0; bulb < count; bulb++)
                        Bulb(Hang((bulb + 0.5f) / count) + Vector3.down * (size * 1.5f), colours[bulbAt++ % colours.Length], size);
                }
            }

            const float Bay = 2.5f;
            int bays = Mathf.CeilToInt(bridgeLength / Bay);
            for (int k = 0; k < bays; k++)
            {
                float t0 = k * bridgeLength / bays, t1 = (k + 1) * bridgeLength / bays, tm = (t0 + t1) / 2f, len = t1 - t0;
                float y0 = DeckAt(t0), y1 = DeckAt(t1), ym = DeckAt(tm);
                // deck planks, across the bridge, a hair apart in colour
                for (int pl = 0; pl < 5; pl++)
                {
                    float pt = t0 + (pl + 0.5f) * len / 5f;
                    Kit.AddBox(frame, L3(AtB(pt, 0f), DeckAt(pt) - 0.2f), new Vector3(HalfIn * 2f + 0.5f, 0.2f, len / 5f - 0.03f), wood * (0.85f + 0.06f * ((pl + k) % 3)), bridgeYaw);
                    Shapes.Bevel(look, L3(AtB(pt, 0f), DeckAt(pt) - 0.1f), new Vector3(HalfIn * 2f + 0.5f, 0.2f, len / 5f - 0.03f), 0.01f, Kit.Dry(Shapes.Shade(wood, Rb(0.8f, 1.05f))), bq);
                }
                foreach (int side in new[] { -1, 1 })
                {
                    // drawn: red boards to the sill with battens, the white sill, a post, the plate, lattice braces above
                    Vector3 wallMid = L3(AtB(tm, side * (HalfIn + 0.06f)), ym + 0.525f);
                    Shapes.Bevel(look, wallMid, new Vector3(0.12f, 1.05f, len), 0f, dryRed, bq);
                    for (float bt = t0 + 0.2f; bt < t1 - 0.05f; bt += 0.4f)
                        Shapes.Bevel(look, L3(AtB(bt, side * (HalfIn + 0.135f)), DeckAt(bt) + 0.525f), new Vector3(0.03f, 1.05f, 0.06f), 0f, Kit.Dry(Shapes.Shade(red, 0.8f)), bq);
                    Shapes.Bevel(look, L3(AtB(tm, side * (HalfIn + 0.06f)), ym + 1.09f), new Vector3(0.26f, 0.08f, len), 0.01f, white, bq);
                    Shapes.Bevel(look, L3(AtB(t0, side * (HalfIn + 0.06f)), y0 + WallTop / 2f), new Vector3(0.2f, WallTop, 0.2f), 0.02f, dryDark, bq);
                    Shapes.Bevel(look, L3(AtB(tm, side * (HalfIn + 0.06f)), ym + WallTop - 0.11f), new Vector3(0.26f, 0.22f, len), 0.02f, dryDark, bq);
                    Vector3 lo0 = L3(AtB(t0 + 0.1f, side * (HalfIn + 0.06f)), y0 + 1.15f), lo1 = L3(AtB(t1 - 0.1f, side * (HalfIn + 0.06f)), y1 + 1.15f);
                    Vector3 hi0 = L3(AtB(t0 + 0.1f, side * (HalfIn + 0.06f)), y0 + WallTop - 0.24f), hi1 = L3(AtB(t1 - 0.1f, side * (HalfIn + 0.06f)), y1 + WallTop - 0.24f);
                    Vector3 sideN = new Vector3(sd.x, 0f, sd.y) * side;
                    Shapes.Beam(look, lo0, hi1, sideN, 0.1f, 0.1f, dryDark);
                    Shapes.Beam(look, hi0, lo1, sideN, 0.1f, 0.1f, dryDark);
                    // the roof's slope: cedar shingles in courses, boarded underneath, a white fascia, icicles at the eave
                    Vector3 E0 = L3(AtB(t0, side * Eave), y0 + WallTop - 0.05f), E1 = L3(AtB(t1, side * Eave), y1 + WallTop - 0.05f);
                    Vector3 A0 = L3(AtB(t0, 0f), y0 + WallTop + Ridge), A1 = L3(AtB(t1, 0f), y1 + WallTop + Ridge);
                    Vector3 rn = Vector3.Cross(E1 - E0, A0 - E0).normalized; if (rn.y < 0f) rn = -rn;
                    Color shake = new Color(0.36f, 0.32f, 0.3f);
                    const int Courses = 11;
                    for (int c = 0; c < Courses; c++)
                    {
                        float s0 = (float)c / Courses, s1 = (c + 1f) / Courses;
                        float z = 0f;
                        while (z < 1f - 0.01f)
                        {
                            float z1 = Mathf.Min(1f, z + Rb(0.18f, 0.4f));
                            Vector3 a = Vector3.Lerp(Vector3.Lerp(E0, A0, s0), Vector3.Lerp(E1, A1, s0), z), b2 = Vector3.Lerp(Vector3.Lerp(E0, A0, s0), Vector3.Lerp(E1, A1, s0), z1);
                            Vector3 c2 = Vector3.Lerp(Vector3.Lerp(E0, A0, s1), Vector3.Lerp(E1, A1, s1), z1), d2 = Vector3.Lerp(Vector3.Lerp(E0, A0, s1), Vector3.Lerp(E1, A1, s1), z);
                            Color sc = Shapes.Shade(shake, Rb(0.8f, 1.15f));
                            Vector3 lift = rn * 0.025f;
                            Creature.SQuad(look, a + lift, b2 + lift, c2, d2, rn, rn, rn, rn, sc, sc, sc, sc);
                            Vector3 dn = (E0 - A0).normalized;
                            Color foot2 = Kit.Dry(Shapes.Shade(sc, 0.6f));
                            Creature.SQuad(look, a, b2, b2 + lift, a + lift, dn, dn, dn, dn, foot2, foot2, foot2, foot2);
                            z = z1;
                        }
                    }
                    Creature.SQuad(look, E0 - rn * 0.12f, E1 - rn * 0.12f, A1 - rn * 0.12f, A0 - rn * 0.12f, -rn, -rn, -rn, -rn, Kit.Dry(Shapes.Shade(wood, 0.7f)), Kit.Dry(Shapes.Shade(wood, 0.7f)), Kit.Dry(Shapes.Shade(wood, 0.7f)), Kit.Dry(Shapes.Shade(wood, 0.7f)));
                    Shapes.Beam(look, L3(AtB(t0, side * (Eave + 0.02f)), y0 + WallTop - 0.2f), L3(AtB(t1, side * (Eave + 0.02f)), y1 + WallTop - 0.2f), Vector3.up, 0.06f, 0.28f, white);
                    for (float it = t0 + Rb(0.05f, 0.2f); it < t1 - 0.05f; it += Rb(0.16f, 0.45f))
                    {
                        float il = 0.05f + 0.45f * Mathf.Pow(Rb(0f, 1f), 2.3f);
                        Shapes.Icicle(look, L3(AtB(it, side * (Eave + 0.04f)), DeckAt(it) + WallTop - 0.34f), il, 0.013f + il * 0.06f, Buildings.Ice);
                    }
                    // the garland along the eave's fascia: a swag of greenery with a red bow where it hangs from
                    var swag = new Vector3[7]; var swagR = new float[7];
                    for (int g = 0; g < 7; g++)
                    {
                        float gt = Mathf.Lerp(t0, t1, g / 6f);
                        // (0.2 m out from the eave since 2026-12-21: at 0.12 the icicles hung through it)
                        swag[g] = L3(AtB(gt, side * (Eave + 0.2f)), DeckAt(gt) + WallTop - 0.38f - 0.2f * Mathf.Sin(Mathf.PI * g / 6f));
                        swagR[g] = Rb(0.07f, 0.09f);
                    }
                    Fir(deco, swag, 0.075f);
                    Shapes.Ball(deco, swag[0] + Vector3.up * 0.05f, 0.08f, red, 6, 3);
                }
                foreach (int side in new[] { -1, 1 })
                {
                    // the wall: red boards to waist height, open above for the view, a white sill
                    Kit.AddBox(frame, L3(AtB(tm, side * (HalfIn + 0.06f)), ym), new Vector3(0.12f, 1.05f, len), red, bridgeYaw);
                    Kit.AddBox(frame, L3(AtB(tm, side * (HalfIn + 0.06f)), ym + 1.05f), new Vector3(0.24f, 0.08f, len), white, bridgeYaw);
                    // a post at every bay, and the plate along the top
                    Kit.AddBox(frame, L3(AtB(t0, side * (HalfIn + 0.06f)), y0), new Vector3(0.2f, WallTop, 0.2f), dark, bridgeYaw);
                    Kit.AddBox(frame, L3(AtB(tm, side * (HalfIn + 0.06f)), ym + WallTop - 0.22f), new Vector3(0.26f, 0.22f, len), dark, bridgeYaw);
                    // the roof slope, from the eave out over the wall up to the ridge
                    Vector3 e0 = L3(AtB(t0, side * Eave), y0 + WallTop - 0.05f), e1 = L3(AtB(t1, side * Eave), y1 + WallTop - 0.05f);
                    Vector3 r0 = L3(AtB(t0, 0f), y0 + WallTop + Ridge), r1 = L3(AtB(t1, 0f), y1 + WallTop + Ridge);
                    Both(roof, e0, e1, r1, r0, new Color(0.36f, 0.32f, 0.3f));
                    // a fascia board along the eave, and the garland on it: fir balls, a bauble now and then
                    Kit.AddBox(frame, L3(AtB(tm, side * Eave), ym + WallTop - 0.3f), new Vector3(0.08f, 0.28f, len), white, bridgeYaw);
                    if (k % 2 == 0) Shapes.Ball(deco, L3(AtB(t0, side * (Eave + 0.12f)), y0 + WallTop - 0.62f), 0.11f, (k / 2 + side) % 3 == 0 ? gold : red, 8, 5);
                }
                // ---- for Christmas (2026-12-21), bay by bay ----
                foreach (int side in new[] { -1, 1 })
                {
                    // inside, along each wall under its sill: a swag of fir from post to post, a bow where it hangs,
                    // coloured lights wound through it
                    var wallSwag = new Vector3[7];
                    for (int g = 0; g < 7; g++)
                    {
                        float gt = Mathf.Lerp(t0, t1, g / 6f);
                        wallSwag[g] = L3(AtB(gt, side * (HalfIn - 0.09f)), DeckAt(gt) + 0.97f - 0.17f * Mathf.Sin(Mathf.PI * g / 6f));
                    }
                    Fir(deco, wallSwag, 0.055f);
                    Shapes.Ball(deco, wallSwag[0] + Vector3.up * 0.03f, 0.07f, red, 6, 3);
                    for (int g = 0; g < 5; g++)
                    {
                        float gt = Mathf.Lerp(t0, t1, (g + 0.5f) / 5f);
                        Bulb(L3(AtB(gt, side * (HalfIn - 0.17f)), DeckAt(gt) + 0.99f - 0.17f * Mathf.Sin(Mathf.PI * (g + 0.5f) / 5f)), festive[(g + k * 2 + side + 1) % festive.Length], 0.028f);
                    }
                    // the bracket the moving handrail rides on, just inside the wall
                    Shapes.Bevel(look, L3(AtB(tm, side * (HalfIn - 0.11f)), ym + 1.105f), new Vector3(0.08f, 0.05f, len), 0.006f, dryDark, bq);
                    // on the posts by turns: a wreath, a little hanging lantern
                    if (k % 2 == 0) Buildings.Wreath(deco, L3(AtB(t0, side * (HalfIn - 0.07f)), y0 + 2.02f), across3 * -side, Vector3.up, 0.23f, 0.065f, 5300 + k * 2 + side);
                    else HangLantern(L3(AtB(t0, side * (HalfIn - 0.2f)), y0 + WallTop - 0.24f), 0.16f, 0.13f);
                    // outside, icicle lights along the eave: drops of cold white bulbs, each its own length
                    for (int drop = 0; drop < 6; drop++)
                    {
                        float dropAt = t0 + (drop + Ro(0.2f, 0.8f)) * len / 6f;
                        int beads = 2 + (int)(Ro(0f, 1f) * Ro(0f, 1f) * 5f);
                        for (int bead = 0; bead < beads; bead++)
                            Bulb(L3(AtB(dropAt, side * (Eave + 0.1f)), DeckAt(dropAt) + WallTop - 0.47f - bead * 0.085f), frost, 0.022f);
                    }
                }
                if (k % 2 == 0)
                {
                    // the tie beam: a garland looped under it in two swags, a bauble hanging from each, bows at its ends
                    // and its middle, lights along it
                    var beamSwag = new Vector3[13];
                    for (int g = 0; g < 13; g++)
                    {
                        float beamX = Mathf.Lerp(-HalfIn + 0.12f, HalfIn - 0.12f, g / 12f);
                        beamSwag[g] = L3(AtB(t0, beamX), y0 + WallTop - 0.3f - 0.2f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * g / 12f)));
                    }
                    Fir(deco, beamSwag, 0.06f);
                    foreach (int g in new[] { 0, 6, 12 }) Shapes.Ball(deco, beamSwag[g] + Vector3.up * 0.02f, 0.075f, red, 6, 3);
                    foreach (int g in new[] { 3, 9 })
                    {
                        Color bauble = (k / 2 + g) % 3 == 0 ? gold : (k / 2 + g) % 3 == 1 ? red : silver;
                        Shapes.Cyl(deco, beamSwag[g], beamSwag[g] + Vector3.down * 0.17f, 0.004f, 0.004f, dark, 3, false, false);
                        Shapes.Ball(deco, beamSwag[g] + Vector3.down * 0.26f, 0.09f, bauble, 10, 6);
                    }
                    for (int g = 0; g < 12; g++) Bulb((beamSwag[g] + beamSwag[g + 1]) / 2f + Vector3.down * 0.07f, festive[(g + k) % festive.Length], 0.028f);
                    // ...and warm lights up the rafters from both walls to the ridge: an arch of them every second bay,
                    // so the bridge is a tunnel of light from end to end
                    foreach (int side in new[] { -1, 1 })
                        for (int g = 0; g < 11; g++)
                        {
                            float rafterX = Mathf.Lerp(HalfIn - 0.12f, 0.08f, (g + 0.5f) / 11f);
                            Bulb(L3(AtB(t0 + 0.14f, side * rafterX), y0 + WallTop - 0.05f + Ridge * (1f - rafterX / Eave) - 0.2f), warm, 0.028f);
                        }
                }
                else
                {
                    // from the ridge, by turns down the bridge: a glowing star, a lantern
                    Vector3 ridgeHook = L3(AtB(t0, 0f), y0 + WallTop + Ridge - 0.3f);
                    if (k % 4 == 1)
                    {
                        Shapes.Cyl(look, ridgeHook, ridgeHook + Vector3.down * 0.5f, 0.006f, 0.006f, dryDark, 3, false, false);
                        GlowStar(ridgeHook + Vector3.down * 0.76f, along3, Vector3.up, 0.26f, 0.05f, k % 8 == 1 ? new Color(1f, 0.8f, 0.36f) : new Color(1f, 0.93f, 0.8f));
                    }
                    else HangLantern(ridgeHook, 0.42f, 0.2f);
                }
                if (k % 5 == 2)
                {
                    // a star on the roof over every pier, facing both shores
                    Vector3 roofTop = L3(AtB(tm, 0f), ym + WallTop + Ridge);
                    Shapes.Cyl(look, roofTop - Vector3.up * 0.1f, roofTop + Vector3.up * 0.5f, 0.03f, 0.022f, dark, 6);
                    GlowStar(roofTop + Vector3.up * 0.95f, across3, Vector3.up, 0.5f, 0.07f, new Color(1f, 0.82f, 0.4f));
                }
                // a tie beam across every other bay
                if (k % 2 == 0) Kit.AddBox(frame, L3(AtB(t0, 0f), y0 + WallTop - 0.22f), new Vector3(HalfIn * 2f + 0.3f, 0.2f, 0.2f), dark, bridgeYaw);
                if (k % 2 == 0) Shapes.Bevel(look, L3(AtB(t0, 0f), y0 + WallTop - 0.12f), new Vector3(HalfIn * 2f + 0.3f, 0.2f, 0.2f), 0.02f, dryDark, bq);
                // stone piers under it every 12 m or so, down into the water
                if (k % 5 == 2)
                {
                    Kit.AddBox(frame, L3(AtB(tm, 0f), -3f), new Vector3(HalfIn * 2f + 0.8f, ym - 0.2f + 3f, 1.2f), stone, bridgeYaw);
                    Shapes.Bevel(look, L3(AtB(tm, 0f), (-3f + ym - 0.2f) / 2f), new Vector3(HalfIn * 2f + 0.8f, ym - 0.2f + 3f, 1.2f), 0.04f, Shapes.Shade(stone, 0.8f), bq);
                    Vector3 uu = new Vector3(u.x, 0f, u.y);
                    for (int fside = -1; fside <= 1; fside += 2)
                    {
                        Vector3 off = uu * (fside * 0.6f);
                        var pr = new System.Random(k * 7 + fside);
                        float yy = -0.5f;
                        while (yy < ym - 0.45f)
                        {
                            float hh = Mathf.Min(0.24f, ym - 0.25f - yy);
                            float sx = -(HalfIn + 0.4f) + (float)pr.NextDouble() * 0.15f;
                            while (sx < HalfIn + 0.35f)
                            {
                                float ww = Mathf.Min(0.3f + 0.3f * (float)pr.NextDouble(), HalfIn + 0.4f - sx);
                                Vector3 cc = L3(AtB(tm, sx + ww / 2f), yy + hh / 2f) + off;
                                float kk = 0.8f + 0.35f * (float)pr.NextDouble();
                                Shapes.Stone(look, cc, new Vector3(sd.x, 0f, sd.y), Vector3.up, uu * fside, ww - 0.02f, hh - 0.02f, 0.04f, new Color(stone.r * kk, stone.g * kk, stone.b * kk));
                                sx += ww + 0.01f;
                            }
                            yy += 0.24f;
                        }
                    }
                }
            }
            // the railing between the two belts: candy-striped posts with gold balls, two rails, a garland along the top one
            // with lights wound through it; solid to its top (a jump clears it), from the belts' one end to the other
            {
                int spans = Mathf.Max(2, Mathf.RoundToInt(beltLength / 2.4f));
                for (int post = 0; post <= spans; post++)
                {
                    float postT = BeltIn + beltLength * post / spans, postY = DeckAt(postT);
                    CandyPole(look, L3(AtB(postT, 0f), postY), 0.96f, 0.046f);
                    Shapes.Ball(deco, L3(AtB(postT, 0f), postY + 1.01f), 0.062f, gold, 8, 5);
                    if (post == spans) break;
                    float nextT = BeltIn + beltLength * (post + 1) / spans, midT = (postT + nextT) / 2f;
                    Shapes.Beam(look, L3(AtB(postT, 0f), postY + 0.9f), L3(AtB(nextT, 0f), DeckAt(nextT) + 0.9f), Vector3.up, 0.06f, 0.05f, dryDark, 0.008f);
                    Shapes.Beam(look, L3(AtB(postT, 0f), postY + 0.48f), L3(AtB(nextT, 0f), DeckAt(nextT) + 0.48f), Vector3.up, 0.04f, 0.04f, dryWhite, 0.006f);
                    Shapes.Beam(look, L3(AtB(postT, 0f), postY + 0.08f), L3(AtB(nextT, 0f), DeckAt(nextT) + 0.08f), Vector3.up, 0.14f, 0.13f, dryDark, 0.01f);      // its foot, between the belts
                    var railSwag = new Vector3[9];
                    for (int g = 0; g < 9; g++)
                    {
                        float gt = Mathf.Lerp(postT, nextT, g / 8f);
                        railSwag[g] = L3(AtB(gt, 0f), DeckAt(gt) + 0.99f - 0.09f * Mathf.Sin(Mathf.PI * g / 8f));
                    }
                    Fir(deco, railSwag, 0.052f);
                    for (int g = 0; g < 8; g++)
                        Bulb((railSwag[g] + railSwag[g + 1]) / 2f + across3 * (g % 2 == 0 ? 0.075f : -0.075f) + Vector3.up * 0.03f, festive[(g + post) % festive.Length], 0.026f);
                    Kit.AddBox(frame, L3(AtB(midT, 0f), DeckAt(midT)), new Vector3(0.1f, 0.93f, nextT - postT), dark, bridgeYaw);
                }
            }
            // the two belts, their moving handrails on brackets inside the walls, the kerbs with their chasing lights, the
            // comb plates at each end, and the boxes Winter Walk carries riders by
            foreach (int lane in new[] { 1, -1 })      // 1: to the island (on the right, going over); -1: back to the mainland
            {
                float LaneT(float metresIn) => lane > 0 ? BeltIn + metresIn : bridgeLength - BeltIn - metresIn;      // along the bridge, of a point of this belt
                Color rubber = new Color(0.07f, 0.095f, 0.08f), handrail = new Color(0.085f, 0.085f, 0.095f);
                int strips = Mathf.CeilToInt(beltLength / 0.5f);
                beltMesh.Tag = 0;
                for (int strip = 0; strip < strips; strip++)
                {
                    float in0 = strip * beltLength / strips, in1 = (strip + 1) * beltLength / strips, tA = LaneT(in0), tB = LaneT(in1);
                    float yA = DeckAt(tA) + 0.014f, yB = DeckAt(tB) + 0.014f, secA = BeltTime(in0), secB = BeltTime(in1);
                    UpQuad(beltMesh, L3(AtB(tA, lane * LaneNear), yA), L3(AtB(tA, lane * LaneFar), yA), L3(AtB(tB, lane * LaneFar), yB), L3(AtB(tB, lane * LaneNear), yB),
                        new Vector2(0f, secA), new Vector2(1f, secA), new Vector2(1f, secB), new Vector2(0f, secB), rubber);
                    // the handrail: its top, and its face towards the walkers (drawn both ways round: one is culled). Its place
                    // across the tread's pattern (uv.x 0.11 to 0.19) is clear of the chevrons and the candy stripes: grooves
                    // and the seams between pallets ride along it
                    float railIn = HalfIn - 0.165f, railOut = HalfIn - 0.055f, railTop = 1.142f, railFoot = 1.1f;
                    UpQuad(beltMesh, L3(AtB(tA, lane * railIn), DeckAt(tA) + railTop), L3(AtB(tA, lane * railOut), DeckAt(tA) + railTop), L3(AtB(tB, lane * railOut), DeckAt(tB) + railTop), L3(AtB(tB, lane * railIn), DeckAt(tB) + railTop),
                        new Vector2(0.11f, secA), new Vector2(0.19f, secA), new Vector2(0.19f, secB), new Vector2(0.11f, secB), handrail);
                    Vector3 faceA0 = L3(AtB(tA, lane * railIn), DeckAt(tA) + railFoot), faceA1 = L3(AtB(tA, lane * railIn), DeckAt(tA) + railTop);
                    Vector3 faceB0 = L3(AtB(tB, lane * railIn), DeckAt(tB) + railFoot), faceB1 = L3(AtB(tB, lane * railIn), DeckAt(tB) + railTop);
                    Vector2 markA0 = new Vector2(0.12f, secA), markA1 = new Vector2(0.15f, secA), markB0 = new Vector2(0.12f, secB), markB1 = new Vector2(0.15f, secB);
                    beltMesh.QuadUV(faceA0, faceB0, faceB1, faceA1, markA0, markB0, markB1, markA1, handrail, handrail, handrail, handrail);
                    beltMesh.QuadUV(faceA0, faceA1, faceB1, faceB0, markA0, markA1, markB1, markB0, handrail, handrail, handrail, handrail);
                }
                // the kerb between the belt and the wall, brass along its top, and its lights: a pulse runs down them the
                // way the belt goes, every third one in the lane's own colour (green to the island, red back)
                float kerbAt = lane * (LaneFar + 0.125f);
                Vector3 kerbA = L3(AtB(LaneT(0f), kerbAt), DeckAt(LaneT(0f)) + 0.028f), kerbB = L3(AtB(LaneT(beltLength), kerbAt), DeckAt(LaneT(beltLength)) + 0.028f);
                Shapes.Beam(look, kerbA, kerbB, Vector3.up, 0.24f, 0.056f, Kit.Dry(Shapes.Shade(green, 0.55f)), 0.01f);
                Shapes.Beam(look, kerbA + Vector3.up * 0.03f, kerbB + Vector3.up * 0.03f, Vector3.up, 0.05f, 0.008f, Kit.Dry(brass));
                beltMesh.Tag = 1;
                int chasers = Mathf.RoundToInt(beltLength / 0.55f);
                for (int chaser = 0; chaser <= chasers; chaser++)
                {
                    float metresIn = beltLength * chaser / chasers, chaserT = LaneT(metresIn);
                    Color glass = chaser % 3 == 0 ? (lane > 0 ? new Color(0.2f, 1f, 0.3f) : new Color(1f, 0.2f, 0.15f)) : new Color(1f, 0.8f, 0.45f);
                    Drop(beltMesh, L3(AtB(chaserT, kerbAt + lane * 0.06f), DeckAt(chaserT) + 0.085f), 0.026f, new Vector2(0.5f, BeltTime(metresIn)), glass);
                }
                beltMesh.Tag = 0;
                // comb plates: brass, with dark slots, over the belt's two ends
                foreach (int beltEnd in new[] { 0, 1 })
                {
                    float plateT = LaneT(beltEnd == 0 ? -0.2f : beltLength + 0.2f), slotT = LaneT(beltEnd == 0 ? -0.03f : beltLength + 0.03f);
                    Shapes.Bevel(look, L3(AtB(plateT, lane * (LaneNear + LaneFar) / 2f), DeckAt(plateT) + 0.012f), new Vector3(LaneFar - LaneNear + 0.06f, 0.024f, 0.5f), 0.006f, Kit.Dry(brass), bq);
                    for (int slot = 0; slot < 14; slot++)
                        Shapes.Bevel(look, L3(AtB(slotT, lane * (LaneNear + (slot + 0.5f) * (LaneFar - LaneNear) / 14f)), DeckAt(slotT) + 0.0245f), new Vector3(0.035f, 0.004f, 0.16f), 0f, Kit.Dry(Shapes.Shade(brass, 0.35f)), bq);
                }
                // the box over the lane (Walkway.cs): its middle, +z the way the belt runs, its scale the lane's width, a
                // rider's height and the belt's length; its foot is 0.1 m under the deck (the driver tells the deck from a
                // sill or a rail by that); its name ends in the belt's speed, its ramp and its slow speed
                var plainNumbers = System.Globalization.CultureInfo.InvariantCulture;
                var beltMark = new GameObject("Moving Walkway " + (lane > 0 ? "To Isle" : "To Mainland") + " " + BeltSpeed.ToString("0.0", plainNumbers) + " " + BeltRamp.ToString("0.0", plainNumbers) + " " + BeltSlow.ToString("0.0", plainNumbers));
                beltMark.transform.SetParent(b.Root.transform, false);
                Vector2 beltFromAt = AtB(LaneT(0f), 0f), beltToAt = AtB(LaneT(beltLength), 0f), beltMidAt = AtB(bridgeLength / 2f, lane * 1.03f);
                Vector3 beltFrom = new Vector3(beltFromAt.x, DeckAt(LaneT(0f)), beltFromAt.y), beltTo = new Vector3(beltToAt.x, DeckAt(LaneT(beltLength)), beltToAt.y);
                beltMark.transform.position = new Vector3(beltMidAt.x, DeckAt(bridgeLength / 2f) + 1.2f, beltMidAt.y);
                beltMark.transform.rotation = Quaternion.LookRotation((beltTo - beltFrom).normalized, Vector3.up);
                beltMark.transform.localScale = new Vector3(1.86f, 2.6f, beltLength);
            }

            // the portals: a gable closing the roof's end over each mouth, a wreath with a bow and a star on it, a lantern
            // each side, and the deck run out a little onto the ground
            var lanternMesh = new MeshBuilder(); var lanternGlow = new MeshBuilder();
            foreach (int end in new[] { 0, 1 })
            {
                float t = end == 0 ? 0f : bridgeLength, y = DeckAt(t), outward = end == 0 ? -1f : 1f;
                Vector3 gl = L3(AtB(t, -Eave), y + WallTop - 0.05f), gr = L3(AtB(t, Eave), y + WallTop - 0.05f), gtop = L3(AtB(t, 0f), y + WallTop + Ridge);
                frame.Tri(gl, gtop, gr, red); frame.Tri(gl, gr, gtop, red);
                Kit.AddBox(frame, L3(AtB(t, 0f), y + WallTop - 0.25f), new Vector3(Eave * 2f, 0.25f, 0.3f), white, bridgeYaw);
                Vector3 face = L3(AtB(t + outward * 0.18f, 0f), y + WallTop + 0.75f);      // (0.25 until 2026-12-21: the wreath hung 10 cm clear of the gable)
                {
                    Vector3 on = new Vector3(u.x, 0f, u.y) * outward;
                    Creature.SQuad(look, gl, gr, gtop, gtop, on, on, on, on, dryRed, dryRed, dryRed, dryRed);
                    Creature.SQuad(look, gl, gtop, gr, gr, -on, -on, -on, -on, dryRed, dryRed, dryRed, dryRed);
                    for (float x = -Eave + 0.3f; x < Eave - 0.2f; x += 0.3f)
                    {
                        float top2 = y + WallTop - 0.05f + Ridge * (1f - Mathf.Abs(x) / Eave) - 0.08f, bottom2 = y + WallTop;
                        if (top2 - bottom2 < 0.15f) continue;
                        Shapes.Bevel(look, L3(AtB(t + outward * 0.02f, x), (top2 + bottom2) / 2f), new Vector3(0.05f, top2 - bottom2, 0.03f), 0f, Kit.Dry(Shapes.Shade(red, 0.8f)), bq);
                    }
                    Shapes.Bevel(look, L3(AtB(t, 0f), y + WallTop - 0.125f), new Vector3(Eave * 2f, 0.25f, 0.3f), 0.02f, white, bq);
                    foreach (int sg in new[] { -1, 1 })
                        Shapes.Beam(look, L3(AtB(t + outward * 0.06f, sg * (Eave + 0.05f)), y + WallTop - 0.12f), L3(AtB(t + outward * 0.06f, 0f), y + WallTop + Ridge + 0.02f), on, 0.24f, 0.05f, white, 0.005f);
                    // an arch of white boards over the opening
                    for (int ai = 0; ai < 10; ai++)
                    {
                        float a0 = Mathf.PI * ai / 10f, a1 = Mathf.PI * (ai + 1) / 10f;
                        Vector3 p0 = L3(AtB(t + outward * 0.05f, Mathf.Cos(a0) * HalfIn), y + WallTop - 0.5f + Mathf.Sin(a0) * 0.45f);
                        Vector3 p1 = L3(AtB(t + outward * 0.05f, Mathf.Cos(a1) * HalfIn), y + WallTop - 0.5f + Mathf.Sin(a1) * 0.45f);
                        Shapes.Beam(look, p0, p1, on, 0.16f, 0.05f, dryWhite);
                    }
                }
                Buildings.Wreath(deco, face, new Vector3(u.x, 0f, u.y) * outward, Vector3.up, 0.5f, 0.15f, 4500 + end);
                Vector3 out3 = along3 * outward;
                GlowStar(gtop + Vector3.up * 0.5f + out3 * 0.2f, out3, Vector3.up, 0.46f, 0.07f, new Color(1f, 0.82f, 0.4f));      // (a painted star until 2026-12-21; it glows now)
                Kit.AddBox(frame, L3(AtB(t + outward * 1.6f, 0f), y - 0.2f), new Vector3(HalfIn * 2f + 0.5f, 0.2f, 3.2f), wood * 0.9f, bridgeYaw);      // the approach
                for (int pl = 0; pl < 8; pl++)
                    Shapes.Bevel(look, L3(AtB(t + outward * (0.2f + pl * 0.4f), 0f), y - 0.1f), new Vector3(HalfIn * 2f + 0.5f, 0.2f, 0.37f), 0.01f, Shapes.Shade(wood, Rb(0.8f, 1.0f)), bq);

                // (2026-12-21) each mouth dressed for Christmas: warm lights round its arch, a candy-striped column each
                // side of the opening, and beside the approach a snowy fir each side wound with coloured lights, hung with
                // baubles, a star on its top, presents at its foot
                for (int archBulb = 0; archBulb < 21; archBulb++)
                {
                    float archAngle = Mathf.PI * (archBulb + 0.5f) / 21f;
                    Bulb(L3(AtB(t + outward * 0.11f, Mathf.Cos(archAngle) * (HalfIn - 0.03f)), y + WallTop - 0.6f + Mathf.Sin(archAngle) * 0.45f), warm, 0.03f);
                }
                foreach (int flank in new[] { -1, 1 })
                {
                    Vector2 columnAt = AtB(t + outward * 0.45f, flank * (HalfIn + 0.14f));
                    CandyPole(look, L3(columnAt, y), WallTop - 0.55f, 0.1f);
                    Shapes.Ball(deco, L3(columnAt, y + WallTop - 0.42f), 0.14f, gold, 10, 6);
                    Kit.AddBox(frame, L3(columnAt, y), new Vector3(0.2f, WallTop - 0.5f, 0.2f), red, bridgeYaw);
                    // the lantern that stood there before, on real ground or on a footing (see Footing)
                    {
                        Vector2 lanternAt = AtB(t + outward * 1.2f, flank * (Eave + 0.4f));
                        float lanternFoot = Footing(lanternAt, y, 0.7f);
                        Kit.AddLantern(lanternMesh, lanternGlow, L3(lanternAt, lanternFoot), 40 + end * 2 + (flank + 1) / 2);
                        Lamp(new Vector3(lanternAt.x, lanternFoot + 2.18f, lanternAt.y));
                    }
                    Vector2 firAt = AtB(t + outward * 2.3f, flank * (Eave + 1.45f));
                    bool firOnGround = Ground(firAt) >= y - 0.9f;
                    float firFoot = Footing(firAt, y, 1.5f), firTall = 3.3f + 0.3f * flank * outward;
                    int firSeed = 6100 + end * 2 + (flank + 1) / 2;
                    Vector3 firBase = L3(firAt, firFoot);
                    Kit.AddPine(look, firBase, firTall, firSeed);
                    // (the pine's boughs: a cone some 0.27 of its height in radius at its foot, to a point)
                    for (int twinkle = 0; twinkle < 46; twinkle++)
                    {
                        float upTree = 0.14f + 0.8f * twinkle / 45f, turnTree = twinkle * 0.72f + firSeed, coneR = firTall * 0.27f * (1.08f - upTree) * 0.92f;
                        Bulb(firBase + new Vector3(Mathf.Cos(turnTree) * coneR, firTall * upTree, Mathf.Sin(turnTree) * coneR), festive[twinkle % festive.Length], 0.036f);
                    }
                    for (int bauble = 0; bauble < 9; bauble++)
                    {
                        float upTree = 0.2f + 0.62f * bauble / 8f, turnTree = bauble * 2.4f + firSeed * 1.7f, coneR = firTall * 0.27f * (1.08f - upTree) * 0.97f;
                        Shapes.Ball(deco, firBase + new Vector3(Mathf.Cos(turnTree) * coneR, firTall * upTree - 0.06f, Mathf.Sin(turnTree) * coneR), 0.075f, bauble % 3 == 0 ? gold : bauble % 3 == 1 ? red : silver, 8, 5);
                    }
                    GlowStar(firBase + Vector3.up * (firTall + 0.2f), out3, Vector3.up, 0.24f, 0.05f, new Color(1f, 0.82f, 0.4f));
                    Color[] paper = { red, green, new Color(0.2f, 0.34f, 0.7f), gold };
                    for (int present = 0; present < 3 && firOnGround; present++)
                    {
                        float presentTurn = firSeed + present * 2.2f, presentWide = 0.34f + 0.1f * ((present + end) % 3), presentTall = 0.26f + 0.09f * ((present + flank + 2) % 3);
                        Vector2 presentAt = firAt + new Vector2(Mathf.Cos(presentTurn), Mathf.Sin(presentTurn)) * (0.78f + 0.22f * present);
                        if (Mathf.Abs(Ground(presentAt) - firFoot) > 0.5f) continue;
                        TheTreePuzzle.Present(look, L3(presentAt, Ground(presentAt)), new Vector3(presentWide, presentTall, presentWide * 0.85f), paper[(present + end + flank + 2) % 4], present % 2 == 0 ? gold : white, presentTurn * 57f, true);
                    }
                }
                // (2026-12-21) Where the approach's deck ends above the ground, a boarded ramp down to it, one in three and
                // a half. The island's end stood 0.6 to 1.0 m over the sand (measured in the game: 0.55, 0.35 and 0.15 m
                // of ground under a deck at 1.15): arriving, players dropped off it; going back they had to jump onto the
                // bridge, at the wall's side from as high as a jump reaches. The mainland's end is level with its beach.
                {
                    float edgeT = t + outward * 3.2f, rampHalf = HalfIn + 0.25f;
                    float groundOut = Mathf.Min(Ground(AtB(edgeT + outward * 0.6f, -2f)), Mathf.Min(Ground(AtB(edgeT + outward * 0.6f, 0f)), Ground(AtB(edgeT + outward * 0.6f, 2f))));
                    if (y - groundOut > 0.12f)
                    {
                        float run = 0.5f, footY = y;
                        for (; run < 9f; run += 0.25f)
                        {
                            footY = y - run / 3.5f;
                            if (footY <= Ground(AtB(edgeT + outward * run, 0f)) - 0.12f) break;      // its foot is buried a hand deep in the middle
                        }
                        Vector3 rampA = L3(AtB(edgeT, -rampHalf), y), rampB = L3(AtB(edgeT, rampHalf), y);
                        Vector3 rampC = L3(AtB(edgeT + outward * run, rampHalf), footY), rampD = L3(AtB(edgeT + outward * run, -rampHalf), footY);
                        Both(frame, rampA, rampB, rampC, rampD, wood);      // walked on
                        Vector3 rampDown = Vector3.down * (y - footY + 0.5f);
                        Both(frame, rampA, rampD, rampD + Vector3.down * 0.5f, rampA + rampDown, wood);
                        Both(frame, rampB, rampC, rampC + Vector3.down * 0.5f, rampB + rampDown, wood);
                        Vector3 slopeUp = Vector3.Cross(rampB - rampA, rampD - rampA).normalized;
                        if (slopeUp.y < 0f) slopeUp = -slopeUp;
                        float slopeLength = (rampD - rampA).magnitude;
                        int boards = Mathf.Max(2, Mathf.RoundToInt(slopeLength / 0.4f));
                        for (int board = 0; board < boards; board++)
                        {
                            float boardAt = (board + 0.5f) / boards;
                            Shapes.Beam(look, Vector3.Lerp(rampA, rampD, boardAt) - slopeUp * 0.04f, Vector3.Lerp(rampB, rampC, boardAt) - slopeUp * 0.04f, slopeUp, slopeLength / boards - 0.03f, 0.08f, Shapes.Shade(wood, Rb(0.8f, 1.0f)), 0.01f);
                        }
                        foreach (Vector3[] stringer in new[] { new[] { rampA, rampD }, new[] { rampB, rampC } })
                            Shapes.Beam(look, stringer[0] - slopeUp * 0.2f, stringer[1] - slopeUp * 0.2f, slopeUp, 0.16f, 0.26f, Shapes.Shade(wood, 0.6f));
                        Debug.Log("[BWM] Winter Isle: the bridge's " + (end == 0 ? "mainland" : "island") + " approach stood " + Sdk.F(y - groundOut) + " m over the ground: a ramp of " + Sdk.F(run) + " m down to " + Sdk.F(footY) + " m");
                    }
                }
            }
            // festoons that only glow: coloured, scalloped from post to post along the inside of both walls under the plate,
            // and warm and cold white by turns along the roof's ridge outside
            foreach (int side in new[] { -1, 1 })
            {
                var wallPosts = new Vector3[bays + 1];
                for (int bay = 0; bay <= bays; bay++)
                {
                    float bayT = bay * bridgeLength / bays;
                    wallPosts[bay] = L3(AtB(bayT, side * (HalfIn - 0.12f)), DeckAt(bayT) + WallTop - 0.3f);
                }
                Festoon(wallPosts, 0.55f, 0.36f, festive, 0.034f);
            }
            {
                int ridgeSpans = Mathf.CeilToInt(bridgeLength / 6f);
                var ridgePosts = new Vector3[ridgeSpans + 1];
                for (int span = 0; span <= ridgeSpans; span++)
                {
                    float spanT = span * bridgeLength / ridgeSpans;
                    ridgePosts[span] = L3(AtB(spanT, 0f), DeckAt(spanT) + WallTop + Ridge + 0.12f);
                }
                Festoon(ridgePosts, 0.01f, 0.5f, new[] { warm, frost }, 0.04f);
            }
            // the six inside lamps' lanterns, hung from the ridge to 3 m over the deck (the lamps themselves: Lamp(), below)
            {
                int hungLamps = Mathf.Max(1, Mathf.RoundToInt(bridgeLength / 15f));
                for (int hung = 0; hung < hungLamps; hung++)
                {
                    float hungT = bridgeLength * (hung + 0.5f) / hungLamps;
                    HangLantern(L3(AtB(hungT, 0f), DeckAt(hungT) + WallTop + Ridge - 0.3f), WallTop + Ridge - 0.3f - 3.0f - 0.3f * 0.8f, 0.3f);
                }
            }
            // (2026-12-11: the frame and the roof are the colliders; 'look' is drawn)
            Piece bridge = b.MeshPiece("Covered Bridge", look.ToMesh(), snowy, false);
            bridge.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Covered Bridge Collider", frame.ToMesh());
            {
                var roofSolid = new GameObject("Covered Bridge Roof");
                roofSolid.transform.SetParent(b.Root.transform, false);
                roofSolid.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Covered Bridge Roof Collider", roof.ToMesh());
            }
            Piece bridgeDeco = b.MeshPiece("Covered Bridge Garlands", deco.ToMesh(), bare, false);
            bridgeDeco.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // (2026-12-21) the belts, and everything on the bridge that glows without throwing light of its own
            Piece bridgeBelts = b.MeshPiece("Covered Bridge Belts", beltMesh.ToMesh(), b.ShaderMaterial("BWM/Belt", "Belt"), false);
            bridgeBelts.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Piece bridgeOrnaments = b.MeshPiece("Covered Bridge Ornaments", ornaments.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Bridge Ornaments", m => { m.SetFloat("_Twinkle", 0.32f); m.SetFloat("_Glow", 2.7f); m.SetFloat("_Speed", 1.3f); }), false);
            bridgeOrnaments.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Debug.Log("[BWM] Winter Isle: the bridge's moving walkways: two belts of " + Sdk.F(beltLength) + " m at " + Sdk.F(BeltSpeed) + " m/s (" + Sdk.F(BeltTime(beltLength)) + " s standing from end to end); " + bridgeBulbs + " bulbs on the bridge");
            // lights: along both eaves outside, and warm white under the ridge inside. These three are the bridge's strings
            // that throw light (Kit.LightString: IsleGlow lights the 24 stretches nearest the camera): since 2026-12-21 the
            // eaves' posts are 4 m apart, not 5, so two spans make one stretch of light and the bridge has 33 stretches, not
            // 45 (the light then reaches some 30 m down the bridge each way, not 22), and the ridge's bulbs are twice as many
            foreach (int side in new[] { -1, 1 })
            {
                var eaveLights = new List<Vector3>();
                for (float t = 0f; t <= bridgeLength + 0.01f; t += bridgeLength / Mathf.Ceil(bridgeLength / 4f))
                    eaveLights.Add(L3(AtB(t, side * (Eave + 0.18f)), DeckAt(t) + WallTop - 0.2f));
                Kit.LightString(b, side < 0 ? "Bridge Lights Left" : "Bridge Lights Right", eaveLights, 0.25f, 0.45f, false, false, 21 + side);
            }
            var ridgeLights = new List<Vector3>();
            for (float t = 0f; t <= bridgeLength + 0.01f; t += bridgeLength / Mathf.Ceil(bridgeLength / 4f))
                ridgeLights.Add(L3(AtB(t, 0f), DeckAt(t) + WallTop + Ridge - 0.35f));
            Kit.LightString(b, "Bridge Lights Inside", ridgeLights, 0.3f, 0.3f, false, false, 24, new[] { new Color(1f, 0.86f, 0.62f) });
            // real light inside: six lamps (IsleLamps lights the eight nearest), each since 2026-12-21 in a lantern hung
            // 3 m over the deck (they were bare points 3.5 m up, at 0.9: half as bright on the deck under them)
            {
                int ridgeLamps = Mathf.Max(1, Mathf.RoundToInt(bridgeLength / 15f));
                for (int k = 0; k < ridgeLamps; k++)
                {
                    float t = bridgeLength * (k + 0.5f) / ridgeLamps;
                    Vector2 q = AtB(t, 0f);
                    Lamp(new Vector3(q.x, DeckAt(t) + 3.0f, q.y), 1.25f, false);
                }
            }
            // (the lanterns at the portals are placed with the portals, above, since 2026-12-21)
            b.MeshPiece("Bridge Lanterns", lanternMesh.ToMesh(), snowy, false);
            b.MeshPiece("Bridge Lantern Glow", lanternGlow.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Lantern Glow", m => { m.SetFloat("_Twinkle", 0.12f); m.SetFloat("_Glow", 2.2f); m.SetFloat("_Speed", 3.1f); }), false);

            // (No boardwalk: the training area's exit walkway, with its drawbridge, already ends at stairs down to the beach
            // at -378.4, 1.2, -724.8, three metres from the bridge's portal and at its deck's height: players step off it
            // beside the bridge. A boardwalk laid on a tester's shortcut through the woods was built once and removed.)
            Debug.Log("[BWM] Winter Isle: a covered bridge " + Sdk.F(bridgeLength) + " m from the mainland's shore to the landing (deck " + Sdk.F(deckA) + " to " + Sdk.F(deckB) + " m), its portal beside the end of the training area's exit walkway");
        }

        Snowfall(b);
        Snowfall(b, true);
        SnowFallSim(b);
        SnowEffects(b);
        Veil(b, root, HeightAt);
        Garlands(b, root, HeightAt, groundMaterial);
        NightSkyDome.Build(b, new Vector3((X0 + X1) / 2f - root.x, 500f - root.y, (Z0 + Z1) / 2f - root.z), new Vector3(X1 - X0 + 1200f, 3000f, Z1 - Z0 + 1200f));      // the dome BWM/Aurora draws the clear nights' aurora and star on (NightSkyDome.cs)


        // Materials Winter Walk uses at runtime on copies of the game's own objects. A material only reaches the
        // game inside a pack if something in the pack uses it, so a speck deep under the island carries them.
        var speck = new MeshBuilder();
        Kit.AddBox(speck, new Vector3(landing.x - root.x, -30f - root.y, landing.y - root.z), Vector3.one * 0.01f, Color.white);
        b.MeshPiece("Material Store", speck.ToMesh(), b.ShaderMaterial("BWM/SnowOverlay", "SnowOverlay", Kit.SetSnowMaps), false);

        b.Empty("Debug Teleport", topAt.x - root.x, topAt.y - root.z, top + 2f - root.y, false);
        Sdk.Set(b.Puzzle, "debugTeleport", b.Root.transform.Find("Debug Teleport"));

        // The snow's climate map (docs/winter-isle-snow-plan.md, stage 1), from the final ground (after the sites' levelling,
        // the mine's, the railway's and the cavern's cuts, the heaps and the drifts) and the dressing's trees, on an 8 m grid
        // over the island's box, for Winter Walk's snow (how much fresh snow lies where, how fast it melts). Written beside the
        // plugin as WinterIsle.snowclimate, so the players' package carries it. Per point: the ground's height, slope and the
        // way it faces, the shelter of the firs' crowns, how exposed it stands to the wind and whether it is a lee or a
        // windward slope to the prevailing north-west wind, and flags for what the snow must keep off or leave alone. Per
        // 64 m block: a fingerprint of the ground's grid there (Winter Walk's saved tracks are dropped only where it changed).
        // The elevation bands are fixed (fine at the shore), the last ending at this build's highest ground.
        {
            const float SC = 8f;
            const int BlockCells = 8;
            int cw = Mathf.CeilToInt((X1 - X0) / SC) + 1, cd = Mathf.CeilToInt((Z1 - Z0) / SC) + 1, cn = cw * cd;
            int bw = (cw + BlockCells - 1) / BlockCells, bd = (cd + BlockCells - 1) / BlockCells;
            var elev = new ushort[cn]; var slopeB = new byte[cn]; var aspectB = new byte[cn]; var canopyB = new byte[cn];
            var exposureB = new sbyte[cn]; var leeB = new sbyte[cn]; var flagsB = new byte[cn];
            var hgt = new float[cn];
            Vector2 wind = new Vector2(1f, -1f).normalized;      // the prevailing wind blows from the north-west to the south-east
            // the firs' crowns, from the dressing just written
            var firs = new List<Vector3>();
            {
                string df = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.dressing"));
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                if (System.IO.File.Exists(df))
                    foreach (string line in System.IO.File.ReadLines(df))
                    {
                        if (!line.StartsWith("fir:", System.StringComparison.Ordinal)) continue;
                        string[] f = line.Split('\t');
                        if (f.Length < 8 || !float.TryParse(f[1], System.Globalization.NumberStyles.Float, inv, out float fx) || !float.TryParse(f[3], System.Globalization.NumberStyles.Float, inv, out float fz)
                            || !float.TryParse(f[7], System.Globalization.NumberStyles.Float, inv, out float fs)) continue;
                        firs.Add(new Vector3(fx, fs, fz));
                    }
            }
            var firGrid = new Dictionary<long, List<Vector3>>();
            foreach (Vector3 fv in firs)
            {
                long key = ((long)Mathf.FloorToInt(fv.x / 16f) << 32) ^ (uint)Mathf.FloorToInt(fv.z / 16f);
                if (!firGrid.TryGetValue(key, out var lst)) firGrid[key] = lst = new List<Vector3>();
                lst.Add(fv);
            }
            float maxElev = 0f;
            for (int cj = 0; cj < cd; cj++)
                for (int ci = 0; ci < cw; ci++)
                {
                    int c = cj * cw + ci;
                    var cp = new Vector2(X0 + ci * SC, Z0 + cj * SC);
                    float hc = HeightAt(cp);
                    hgt[c] = hc;
                    if (float.IsNaN(hc) || hc < 0.3f) continue;
                    maxElev = Mathf.Max(maxElev, hc);
                    elev[c] = (ushort)Mathf.Clamp(Mathf.RoundToInt(hc * 10f), 0, 65535);
                    float gx = HeightAt(cp + new Vector2(4f, 0f)) - HeightAt(cp - new Vector2(4f, 0f)), gz = HeightAt(cp + new Vector2(0f, 4f)) - HeightAt(cp - new Vector2(0f, 4f));
                    if (float.IsNaN(gx)) gx = 0f; if (float.IsNaN(gz)) gz = 0f;
                    Vector2 grad = new Vector2(gx, gz) / 8f;
                    slopeB[c] = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Atan(grad.magnitude) * Mathf.Rad2Deg * 2f), 0, 180);
                    Vector2 down = grad.sqrMagnitude > 1e-6f ? -grad.normalized : Vector2.zero;
                    float aspect = Mathf.Atan2(down.y, down.x) * Mathf.Rad2Deg;      // the way the ground falls, from +x towards +z
                    aspectB[c] = (byte)(Mathf.RoundToInt((aspect + 360f) % 360f / 360f * 256f) & 255);
                    // lee (+) or windward (-): a slope falling the way the wind blows lies in its lee
                    leeB[c] = (sbyte)Mathf.Clamp(Mathf.RoundToInt(Vector2.Dot(down, wind) * Mathf.Clamp01(grad.magnitude * 1.5f) * 127f), -127, 127);
                    // the firs' crowns within 12 m, the nearer the more
                    float shelter = 0f;
                    int fcx = Mathf.FloorToInt(cp.x / 16f), fcz = Mathf.FloorToInt(cp.y / 16f);
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (firGrid.TryGetValue(((long)(fcx + dx) << 32) ^ (uint)(fcz + dz), out var lst))
                                foreach (Vector3 fv in lst)
                                {
                                    float dd = new Vector2(fv.x - cp.x, fv.z - cp.y).magnitude;
                                    if (dd < 12f) shelter += Mathf.Clamp(fv.y, 0.4f, 2f) * (1f - dd / 12f);
                                }
                    canopyB[c] = (byte)Mathf.Clamp(Mathf.RoundToInt(shelter / 3f * 255f), 0, 255);
                    int fl = 1;      // land
                    if (hc < 2.5f || ToShore(cp) < 8f) fl |= 2;      // the waterline: the sea's or the lake's edge
                    bool built = false;
                    foreach (var fla in flats) if ((cp - fla.at).magnitude < fla.radius) { built = true; break; }
                    if (!built) foreach (var st in structures) if ((cp - st.at).magnitude < st.radius) { built = true; break; }
                    if (built) fl |= 4;      // a pad, a flat or a building: the snow is the built surface's own
                    if (WinterIsleMine.InCut(cp) || WinterIsleRail.InCut(cp)) fl |= 8;      // a cut: a portal, a shed's bore, the cavern's mouth
                    if (Piste(cp) > 0.3f) fl |= 16;      // a groomed piste
                    int pk = Cell_(cp);
                    if (pk >= 0 && pk < count && toPath[pk] * Cell < 3f) fl |= 32;      // a trodden path
                    flagsB[c] = (byte)fl;
                }
            // exposure: how far the ground stands over the mean of its surroundings within about 120 m (a ridge is exposed, a
            // hollow sheltered), in metres, by a summed-area table over the land's heights
            {
                var sum = new double[(cw + 1) * (cd + 1)]; var num = new int[(cw + 1) * (cd + 1)];
                for (int cj = 0; cj < cd; cj++)
                    for (int ci = 0; ci < cw; ci++)
                    {
                        float hc = hgt[cj * cw + ci];
                        bool onLand = !float.IsNaN(hc) && hc >= 0.3f;
                        int sa = (cj + 1) * (cw + 1) + ci + 1;
                        sum[sa] = (onLand ? hc : 0.0) + sum[sa - 1] + sum[sa - (cw + 1)] - sum[sa - (cw + 1) - 1];
                        num[sa] = (onLand ? 1 : 0) + num[sa - 1] + num[sa - (cw + 1)] - num[sa - (cw + 1) - 1];
                    }
                const int R = 15;      // 15 points: 120 m
                for (int cj = 0; cj < cd; cj++)
                    for (int ci = 0; ci < cw; ci++)
                    {
                        int c = cj * cw + ci;
                        if ((flagsB[c] & 1) == 0) continue;
                        int i0 = Mathf.Max(0, ci - R), i1 = Mathf.Min(cw, ci + R + 1), j0 = Mathf.Max(0, cj - R), j1 = Mathf.Min(cd, cj + R + 1);
                        double ss = sum[j1 * (cw + 1) + i1] - sum[j0 * (cw + 1) + i1] - sum[j1 * (cw + 1) + i0] + sum[j0 * (cw + 1) + i0];
                        int nn = num[j1 * (cw + 1) + i1] - num[j0 * (cw + 1) + i1] - num[j1 * (cw + 1) + i0] + num[j0 * (cw + 1) + i0];
                        float mean = nn > 0 ? (float)(ss / nn) : hgt[c];
                        exposureB[c] = (sbyte)Mathf.Clamp(Mathf.RoundToInt(hgt[c] - mean), -127, 127);
                    }
            }
            // the fingerprints of the ground's 3 m grid in each 64 m block (FNV-1a over the heights' bits)
            var prints = new uint[bw * bd];
            for (int bj = 0; bj < bd; bj++)
                for (int bi = 0; bi < bw; bi++)
                {
                    uint hsh = 2166136261u;
                    float bx0 = X0 + bi * BlockCells * SC, bz0 = Z0 + bj * BlockCells * SC;
                    int gi0 = Mathf.Max(0, Mathf.FloorToInt((bx0 - X0) / Cell)), gi1 = Mathf.Min(nx, Mathf.CeilToInt((bx0 + BlockCells * SC - X0) / Cell));
                    int gj0 = Mathf.Max(0, Mathf.FloorToInt((bz0 - Z0) / Cell)), gj1 = Mathf.Min(nz, Mathf.CeilToInt((bz0 + BlockCells * SC - Z0) / Cell));
                    for (int gj = gj0; gj <= gj1; gj++)
                        for (int gi = gi0; gi <= gi1; gi++)
                        {
                            float hv = height[gj * row + gi];
                            int bits = float.IsNaN(hv) ? -1 : Mathf.RoundToInt(hv * 100f);      // (to the centimetre: a rebuild of the same ground prints the same)
                            unchecked { for (int sh = 0; sh < 32; sh += 8) { hsh ^= (uint)((bits >> sh) & 0xff); hsh *= 16777619u; } }
                        }
                    prints[bj * bw + bi] = hsh;
                }
            const int Bands = 8;
            string cf = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.snowclimate"));
            using (var w = new System.IO.BinaryWriter(System.IO.File.Create(cf)))
            {
                w.Write(new[] { (byte)'B', (byte)'W', (byte)'S', (byte)'C' }); w.Write(1);      // the format's version
                w.Write(X0); w.Write(Z0); w.Write(SC); w.Write(cw); w.Write(cd);
                w.Write(BlockCells); w.Write(bw); w.Write(bd);
                w.Write(maxElev); w.Write(Bands);
                float[] bandEdges = { 0f, 6f, 15f, 30f, 60f, 120f, 240f, 400f, Mathf.Max(maxElev, 401f) };      // (Winter Walk's SnowClimate.BandEdges)
                for (int bnd = 0; bnd <= Bands; bnd++) w.Write(bandEdges[bnd]);
                w.Write(wind.x); w.Write(wind.y);
                foreach (ushort v in elev) w.Write(v);
                w.Write(slopeB); w.Write(aspectB); w.Write(canopyB);
                foreach (sbyte v in exposureB) w.Write(v);
                foreach (sbyte v in leeB) w.Write(v);
                w.Write(flagsB);
                foreach (uint v in prints) w.Write(v);
            }
            int landPts = 0, shel = 0, pist = 0, bui = 0, cuts = 0;
            for (int c = 0; c < cn; c++) { if ((flagsB[c] & 1) != 0) landPts++; if (canopyB[c] > 128) shel++; if ((flagsB[c] & 16) != 0) pist++; if ((flagsB[c] & 4) != 0) bui++; if ((flagsB[c] & 8) != 0) cuts++; }
            Debug.Log("[BWM] Winter Isle snow climate: " + cw + " x " + cd + " points of 8 m (" + landPts + " on land; " + shel + " under firs, " + pist + " on pistes, " + bui + " built, " + cuts + " in cuts), "
                + bw * bd + " blocks of 64 m, highest ground " + Sdk.F(maxElev) + " m in " + Bands + " bands, " + firs.Count + " firs; written to WinterIsle.snowclimate");
        }

        WinterIsleSeams.Run(b.Root.transform);      // the checks of where the ground meets what is built into it
        CheckSiteHeights();

        // Meshes that are only drawn are kept on the graphics card alone. A mesh left "readable" also stays in main
        // memory in the game, a second copy. Colliders and particle systems read theirs, so those stay as they are.
        {
            var read = new HashSet<Mesh>();
            foreach (MeshCollider mc in b.Root.GetComponentsInChildren<MeshCollider>(true)) if (mc.sharedMesh != null) read.Add(mc.sharedMesh);
            foreach (ParticleSystem ps in b.Root.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps.shape.mesh != null) read.Add(ps.shape.mesh);
                var pr = ps.GetComponent<ParticleSystemRenderer>();
                if (pr != null && pr.mesh != null) read.Add(pr.mesh);
            }
            int drawnOnly = 0; long drawnVertices = 0, readVertices = 0;
            var seen = new HashSet<Mesh>();
            foreach (MeshFilter mf in b.Root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null || !seen.Add(m)) continue;
                if (read.Contains(m)) { readVertices += m.vertexCount; continue; }
                if (!UnityEditor.AssetDatabase.Contains(m) || !UnityEditor.AssetDatabase.GetAssetPath(m).StartsWith("Assets/Puzzles/WinterIsle/")) continue;      // ours only
                var so = new UnityEditor.SerializedObject(m);
                var readable = so.FindProperty("m_IsReadable");
                if (readable == null) continue;
                readable.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                UnityEditor.EditorUtility.SetDirty(m);
                drawnOnly++; drawnVertices += m.vertexCount;
            }
            Debug.Log("[BWM] Winter Isle meshes: " + drawnOnly + " only drawn (" + drawnVertices / 1000 + "k vertices, on the graphics card alone), colliders' and particles' " + readVertices / 1000 + "k vertices kept readable");
        }

        int steep = 0, flat = 0, sandy = 0;
        for (int k = 0; k < count; k++)
        {
            if (!(height[k] > 0.5f)) continue;
            float s = Slope(k);
            if (s > 0.7f) steep++; else if (s < 0.06f) flat++;
            if (beach[k] > 0.35f && height[k] < 4f) sandy++;
        }
        int mainland = 0;
        for (float mz = -1024f; mz < 1024f; mz += 8f)
            for (float mx = -1024f; mx < 1024f; mx += 8f)
                if (b.Ground.At(mx, mz, out float my) && my > 0.5f) mainland++;
        Debug.Log("[BWM] Winter Isle: " + knolls.Count + " knolls; " + routed + " of " + targets.Count + " paths routed from the plaza (" + trails + " of them trails); the base game's island is " + Sdk.F(mainland * 64f / 1e6f) + " km2");
        Debug.Log("[BWM] Winter Isle: " + Sdk.F(area / 1e6f) + " km2 above the sea, summit " + Sdk.F(top) + " m at " + Sdk.F(topAt.x) + ", " + Sdk.F(topAt.y)
            + "; level ground " + Sdk.F(flat * Cell * Cell / 1e6f) + " km2, cliff " + Sdk.F(steep * Cell * Cell / 1e6f) + " km2, beach " + Sdk.F(sandy * Cell * Cell / 1e6f)
            + " km2; plaza at " + Sdk.F(level[0]) + " m; mesh " + verts.Count + " vertices in " + tiles + " tiles");
    }
}
