// CRYSTAL CAVERN: a secret cave hollowed out of the back of the mountain, and a puzzle in the middle of it.
// The user, 2026-11-28: "a secret, beautiful crystal cavern that hollows out the backside of the mountain and has a
// puzzle in the middle that involves players shooting out certain crystals in a certain order".
//
// WHERE. The mouth is in a gully at the foot of a cliff on the mountain's south-west back (-2487, 119, -2355), about
// 80 m above the railway between Seal Point and West Cliffs and a stiff walk up from West Cliffs. No path leads to it
// and a curtain of icicles hangs across it. A passage winds 55 m into the mountain (it bends, so nothing shows from
// outside) and opens into a chamber 92 m long, 80 m wide and up to 40 m high, with more than 100 m of rock over it.
// tools\sites\cavernsite.py found the place: clear of the railway's tunnels, the mine and every puzzle.
//
// THE CAVE is one field (negative in air, positive in rock: the chamber's dome, two side grottos, four pillars, the
// passage, a low mound in the middle with a ring of ice round it) turned into one watertight surface by surface nets
// on a 1.5 m grid, so the passage runs into the chamber with no seam. Nothing from the sky lights it: every crystal is
// a lamp, and the light they throw on the rock is worked out here and stored in the rock's vertex colours (BWM/Mine,
// as the coal mine). The crystals themselves are BWM/Crystal.
//
// THE PUZZLE (1 or more players, no clock). Seven great crystals, each its own colour, stand round the chamber: on
// the walls, up near the roof, in the grottos. The altar on the mound shows five colours in a row. Each player takes a
// crystal lance from the rack (aim, press use: a beam). Shoot out the great crystal of the first colour, then the
// second, and so on; a great crystal that is shot goes dark. A wrong one relights them all and the row starts again.
// All five in order win. PuzzleScripts\CrystalShots.cs holds the order and the state (the host decides, every PC
// shows it); Winter Walk's CrystalDriver reads each player's own shot and tells the host, and draws the beams.
//
// The island's build leaves the ground out where it would stand in the mouth (MarkCuts / InCut) and plants nothing
// there; the puzzle is Underground, so the island does not level the mountainside over it or tread a path to it.
//
// 2026-12-21 (the final review of the edition's shaders): THE ROOM ANSWERS THE PUZZLE. Until now the light of the seven
// great crystals and the heart was baked into the rock with every other crystal's, so "a great crystal that is shot out
// goes dark while its glow stays on the rock". Their eight lamps are 'live' now: left out of the bake (Lit) and handed to
// the rock's material instead (BWM/Mine: _Live, _CaveLamp k, _CaveCol k, in the world's frame: the cavern never moves),
// which adds them a pixel at a time by the bake's own rule, each as lit as Winter Walk's CrystalDriver says it is. The
// rock's own brightness rides in the vertex colour's alpha for that. The crystals carry two numbers in their texture
// coordinates (how far along its shard a point is; a number of its cluster's own) for BWM/Crystal's light from within
// and each cluster's own breath; the scenery's crystals take those, flaws inside and flashes off their faces, the great
// crystals and the heart white flashes only (their colour is the puzzle), the key's gems and the lances nothing new.
// No random number was added and no solid part moved.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class CrystalCavernPuzzle : PuzzleDef
{
    public override string Name => "CrystalCavern";
    public override Vector2 Footprint => new Vector2(100f, 100f);
    public override Vector2? FixedSite => Centre;
    public override bool Underground => true;
    public override float? FixedHeight => Floor;

    // ---- the place (world), which the island's build reads too ----
    // Release S (2026-11-29), the half-size island: in the mountain's north-west foot, its mouth (-1563, 100, -1032) looking
    // north-west over the lowland, its way down meeting the mine between the hall and the North-west station (found by a
    // search of the new ground for a mouth facing any way: every west-facing place, as the cave faced until then, lay
    // 700 m or more from where the mine can run with its legs under 30 s). Until then (-2392, -2356), floor 116, facing west.
    public static readonly Vector2 Centre = new Vector2(-1490f, -1093f);      // the chamber's middle
    public const float Floor = 97f;                                          // its floor, metres above the sea
    // In the puzzle's own frame the mountain's heart is towards +x and the mouth at -x; the frame is turned by Turn (the
    // root's yaw, Unity's way: local +x is world (cos, -sin), local +z is (sin, cos)), so Rot / Unrot turn between them
    public const float Turn = 40f;
    public override float Yaw => Turn;
    public static Vector2 Rot(Vector2 l) { float c = Mathf.Cos(Turn * Mathf.Deg2Rad), s = Mathf.Sin(Turn * Mathf.Deg2Rad); return new Vector2(l.x * c + l.y * s, -l.x * s + l.y * c); }
    static Vector3 Rot3(Vector3 l) { Vector2 r = Rot(new Vector2(l.x, l.z)); return new Vector3(r.x, l.y, r.y); }
    static Vector3 Unrot3(Vector3 w) { float c = Mathf.Cos(Turn * Mathf.Deg2Rad), s = Mathf.Sin(Turn * Mathf.Deg2Rad); return new Vector3(w.x * c - w.z * s, w.y, w.x * s + w.z * c); }
    static Vector2 ToWorld(float x, float z) => Centre + Rot(new Vector2(x, z));
    const float A = 46f, B = 40f, H = 38f;                                    // the chamber's half-length, half-width and height
    const float PassageIn = -39f, MouthX = -96f, MouthZ = 1f, Bend = -7f;
    const float MouthRise = 2.4f;                                             // the passage's floor at the mouth, above the chamber's
    public static Vector2 MouthWorld => ToWorld(MouthX, MouthZ);
    public static Vector2 MouthInside(float metres) => ToWorld(MouthX + metres, MouthZ);      // that far in from the mouth

    const int Targets = 7, Need = 5;
    static readonly Color[] Hues =
    {
        new Color(1f, 0.1f, 0.14f), new Color(1f, 0.34f, 0.02f), new Color(1f, 0.95f, 0.16f), new Color(0.12f, 1f, 0.25f),      // (amber deep orange, gold lemon: at 0.48 and 0.9 green they were hard to tell apart on the altar)
        new Color(0.08f, 0.95f, 1f), new Color(0.16f, 0.32f, 1f), new Color(0.72f, 0.2f, 1f),
    };
    static readonly string[] HueNames = { "Ruby", "Amber", "Gold", "Emerald", "Aqua", "Sapphire", "Amethyst" };
    // where each great crystal is, seen from the mound: bearing (degrees from +x towards +z) and height (degrees up)
    static readonly (float bearing, float up)[] TargetAt = { (38f, 13f), (97f, 40f), (148f, 60f), (214f, 22f), (266f, 50f), (322f, 9f), (4f, 68f) };

    // ---- noise ----
    static float Hash(int x, int y, int z, int s)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + z * 1274126177 + s * 974634777;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }
    static float Noise(Vector3 p, int s)
    {
        int xi = Mathf.FloorToInt(p.x), yi = Mathf.FloorToInt(p.y), zi = Mathf.FloorToInt(p.z);
        float fx = p.x - xi, fy = p.y - yi, fz = p.z - zi;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); fz = fz * fz * (3f - 2f * fz);
        float a = Mathf.Lerp(Mathf.Lerp(Hash(xi, yi, zi, s), Hash(xi + 1, yi, zi, s), fx), Mathf.Lerp(Hash(xi, yi + 1, zi, s), Hash(xi + 1, yi + 1, zi, s), fx), fy);
        float b = Mathf.Lerp(Mathf.Lerp(Hash(xi, yi, zi + 1, s), Hash(xi + 1, yi, zi + 1, s), fx), Mathf.Lerp(Hash(xi, yi + 1, zi + 1, s), Hash(xi + 1, yi + 1, zi + 1, s), fx), fy);
        return Mathf.Lerp(a, b, fz);
    }
    static float Fbm(Vector3 p, int s) => Noise(p, s) * 0.57f + Noise(p * 2.03f, s + 1) * 0.29f + Noise(p * 4.1f, s + 2) * 0.14f;
    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    static float SMin(float a, float b, float k) { float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k); return Mathf.Lerp(b, a, h) - k * h * (1f - h); }

    // ---- the passage: s is 0 where it meets the chamber and 1 at the mouth ----
    static float PassX(float s) => Mathf.Lerp(PassageIn, MouthX, s);
    static float PassZ(float s) => MouthZ * s + Bend * Mathf.Sin(Mathf.PI * Mathf.Clamp01(s));
    static float PassFloor(float s) => MouthRise * Smooth(s);
    static float PassHalf(float s) => Mathf.Lerp(3.6f, 2.5f, Mathf.Clamp01(s));
    static float PassTall(float s) => Mathf.Lerp(6.0f, 4.2f, Mathf.Clamp01(s));
    const int PassSamples = 76;
    static float Passage(Vector3 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i < PassSamples; i++)
        {
            float s = -0.14f + 1.24f * i / (PassSamples - 1);      // a little way into the chamber, and out past the mouth
            float w = PassHalf(s), h = PassTall(s), floor = PassFloor(s);
            float dx = p.x - PassX(s), dz = p.z - PassZ(s), dy = p.y - (floor + 0.35f * h);
            float across = Mathf.Sqrt(dx * dx + dz * dz) / w, upDown = dy / (0.65f * h);
            float d = Mathf.Max((Mathf.Sqrt(across * across + upDown * upDown) - 1f) * w, floor - p.y);
            if (d < best) best = d;
        }
        return best;
    }

    // ---- the chamber ----
    // the floor: a flat-topped mound in the middle (the puzzle stands on it), a ring of ice round it, rougher further out
    static float FloorAt(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        float mound = 0.6f * Smooth((9f - r) / 3f);
        float lake = -0.75f * Smooth(1f - Mathf.Abs(r - 13.6f) / 3.4f);
        float rough = (Noise(new Vector3(x * 0.11f, 0f, z * 0.11f), 51) - 0.5f) * 0.7f * Mathf.Clamp01((r - 18f) / 6f);
        return mound + lake + rough;
    }
    static readonly (Vector3 at, Vector3 half)[] Grottos =
    {
        (new Vector3(12f, 5f, 37f), new Vector3(13f, 9f, 11f)),
        (new Vector3(24f, 4f, -33f), new Vector3(12f, 8f, 11f)),
    };
    static readonly Vector2[] Pillars = { new Vector2(15f, 21f), new Vector2(-17f, 23f), new Vector2(20f, -20f), new Vector2(-14f, -25f) };

    // ================= the way down to the mine (2026-11-28) =================
    // The user: "expand the caverns to link up with the mine at one point. Light the path from the big cavern to the mine
    // with crystals." From the south-east grotto out through its east wall (level), over the mine's line (50 m above it),
    // down a corkscrew on the line's far side (two turns, a ramp of 1 in 4; widened half way down into a middle grotto),
    // into a lower grotto beside the line, and a neck to the plate at the end of the adit the island's mine builds
    // (WinterIsleMine.Junction...). The island's build picks the junction (the straight tunnel nearest MineTarget) and
    // writes it to unity/Land/WinterIsle.mine: build WinterIsle first, and this pack again whenever the line changes.
    // tools\sites\descent.py lays the same out from the files and prints its clearances.
    public static Vector3 MineTarget { get { Vector2 t = ToWorld(50f, -58f); return new Vector3(t.x, Floor - 55f, t.y); } }
    // (ScrewFromLine 36 since release S: the mine's halt chamber reaches 6.5 m from the line, 5 m more than its tunnel did)
    public const float ScrewRadius = 19f, ScrewFromLine = 36f, ScrewSlope = 0.28f, ScrewTop = -4f;      // (a ramp of 1 in 3.6, two turns: at 1 in 4 it took three, 365 m)
    struct Node { public Vector3 c; public float w, h; public bool calm; }      // c: the floor's middle; calm: walls without wobble
    static readonly List<Node> nodes = new List<Node>();
    static readonly Dictionary<long, List<int>> nodeGrid = new Dictionary<long, List<int>>();
    struct Room { public Vector3 at, half, ax; public float floor; }            // ax: its long way, level
    static readonly List<Room> rooms = new List<Room>();
    static Vector3 plateLocal, plateInto, plateAcross, screwCentre, middleAt, lowerAt;
    static float floorJ;
    static bool hasDescent;
    const float NodeCell = 8f;
    static long NodeKey(int x, int y, int z) => ((long)x * 73856093L) ^ ((long)y * 19349663L) ^ ((long)z * 83492791L);

    // Lays the way down out from the junction the island chose; returns a line for the build's log. Fails the build where
    // the way would come within 4 m of the line elsewhere or within 3.5 m of the cave's floor above it.
    static string DesignDescent(Vector3 rootPos)
    {
        nodes.Clear(); nodeGrid.Clear(); rooms.Clear(); hasDescent = false;
        if (!WinterIsleMine.LoadJunction()) throw new Exception("Crystal Cavern: unity/Land/WinterIsle.mine names no junction with the mine: build WinterIsle first");
        plateLocal = Unrot3(WinterIsleMine.JunctionPlate - rootPos);
        plateInto = Unrot3(WinterIsleMine.JunctionInto).normalized;
        plateAcross = new Vector3(plateInto.z, 0f, -plateInto.x);
        floorJ = plateLocal.y;
        Vector3 lineAt = plateLocal - plateInto * (WinterIsleMine.JunctionReach);
        screwCentre = lineAt + plateInto * ScrewFromLine; screwCentre.y = 0f;
        float r = ScrewRadius;
        Vector3 tip = new Vector3(Grottos[1].at.x + Grottos[1].half.x * 0.83f, 0.3f, Grottos[1].at.z);      // the south-east grotto's east end, on its floor
        float bottomAngle = Mathf.Atan2(-plateInto.z, -plateInto.x);                                        // the corkscrew's foot faces the line
        // ...and the way in from the grotto meets its top along it: the top is where a straight line from the grotto touches
        // the circle (with the top facing the grotto, the way in came at the centre and turned 100 degrees in 8 m onto the
        // corkscrew; on the inside of that hairpin the walkway folded over itself and the test player stopped dead)
        float towards = Mathf.Atan2(tip.z - screwCentre.z, tip.x - screwCentre.x);
        float tipDist = new Vector2(tip.x - screwCentre.x, tip.z - screwCentre.z).magnitude;
        float beta = Mathf.Acos(Mathf.Clamp(r / Mathf.Max(tipDist, r + 0.01f), -1f, 1f));
        float drop = ScrewTop - floorJ, total = float.MaxValue;
        int sense = 1;
        foreach (int sg in new[] { 1, -1 })
        {
            float t = Mathf.Repeat((bottomAngle - (towards + sg * beta)) * sg, 2f * Mathf.PI);
            while (drop / (t * r * 0.92f) > ScrewSlope) t += 2f * Mathf.PI;
            if (t < total) { total = t; sense = sg; }
        }
        float topAngle = bottomAngle - sense * total;
        Vector3 Ring(float a, float y, float out_ = 0f) => new Vector3(screwCentre.x + (r + out_) * Mathf.Cos(a), y, screwCentre.z + (r + out_) * Mathf.Sin(a));
        Vector3 Tangent(float a) => new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * sense;
        Vector3 top = Ring(topAngle, ScrewTop);
        void Add(Vector3 c, float w, float h, bool calm = false) => nodes.Add(new Node { c = c, w = w, h = h, calm = calm });
        // in: level out of the grotto, then a curve down that meets the corkscrew along its run
        Vector3 exitDir = new Vector3(top.x - tip.x, 0f, top.z - tip.z).normalized;
        for (float s = -5f; s <= 4f; s += 1f) Add(tip + exitDir * s, 3.4f, 4.8f);
        Vector3 p0 = tip + exitDir * 4f, p1 = p0 + exitDir * 7f, p2 = top - Tangent(topAngle) * 8f, p3 = top;
        int inSteps = Mathf.CeilToInt((p3 - p0).magnitude + 4f);
        for (int i = 1; i <= inSteps; i++)
        {
            float u = (float)i / inSteps, v = 1f - u;
            Vector3 q = v * v * v * p0 + 3f * v * v * u * p1 + 3f * v * u * u * p2 + u * u * u * p3;
            q.y = Mathf.Lerp(0.3f, ScrewTop, Smooth(u));
            Add(q, 3.4f, 4.7f);
        }
        int inCount = nodes.Count;
        // the corkscrew: level for its last eighth (the lower grotto's floor), widened half way into the middle grotto
        float length = total * r;
        int screwSteps = Mathf.CeilToInt(length);
        float uMid = 0.5f, bestMid = float.MaxValue, awayAngle = bottomAngle + Mathf.PI;      // where it is farthest from the line
        for (int k = -6; k <= 6; k++)
        {
            float u = (awayAngle + k * 2f * Mathf.PI - topAngle) / (sense * total);
            if (u > 0.2f && u < 0.8f && Mathf.Abs(u - 0.5f) < bestMid) { bestMid = Mathf.Abs(u - 0.5f); uMid = u; }
        }
        float YAt(float u) => Mathf.Lerp(ScrewTop, floorJ, Mathf.Min(1f, u / 0.92f));
        for (int i = 1; i <= screwSteps; i++)
        {
            float u = (float)i / screwSteps;
            float bump = Smooth(1f - Mathf.Abs(u - uMid) * length / 11f);
            // (3.4 m to either side: at 2.6 the flat floor was 2.2 m each way, and a walker 1 m off the middle met the lumpy
            // corner where the floor turns up into the wall, which the 1.5 m grid makes; the test player stalled there)
            Add(Ring(topAngle + sense * total * u, YAt(u), 2.6f * bump), 3.4f + 2.6f * bump, 4.7f + 2.8f * bump);
        }
        middleAt = Ring(topAngle + sense * total * uMid, YAt(uMid), 2.6f);
        Vector3 foot = nodes[nodes.Count - 1].c;
        // the neck: level, from the foot to 0.8 m past the plate (what of it lies past the plate is left out: see Face)
        Vector3 neckEnd = plateLocal - plateInto * 0.8f; neckEnd.y = floorJ;
        float neckLength = new Vector3(neckEnd.x - foot.x, 0f, neckEnd.z - foot.z).magnitude;
        for (float s = 1f; s < neckLength; s += 1f)
        {
            Vector3 q = Vector3.Lerp(foot, neckEnd, s / neckLength); q.y = floorJ;
            bool calm = (q - plateLocal).magnitude < 5f;
            Add(q, calm ? 1.8f : 3.0f, calm ? 3.2f : 4.2f, calm);
        }
        Add(neckEnd, 1.8f, 3.2f, true);
        // the lower grotto: round the foot and the level run into it, its long way along the line, its floor the neck's
        lowerAt = foot - Tangent(bottomAngle) * 4f + plateInto * 1.5f;
        rooms.Add(new Room { at = lowerAt + Vector3.up * 2.8f, half = new Vector3(8.5f, 4.4f, 5f), ax = plateAcross, floor = floorJ });
        // where each segment may matter
        for (int i = 0; i + 1 < nodes.Count; i++)
        {
            Node a = nodes[i], bb = nodes[i + 1];
            float pad = Mathf.Max(a.w, bb.w) * 1.3f + 1.5f, up = Mathf.Max(a.h, bb.h) + 1.5f;
            Vector3 lo = Vector3.Min(a.c, bb.c) - new Vector3(pad, 1.5f, pad), hi = Vector3.Max(a.c, bb.c) + new Vector3(pad, up, pad);
            for (int x = Mathf.FloorToInt(lo.x / NodeCell); x <= Mathf.FloorToInt(hi.x / NodeCell); x++)
                for (int y = Mathf.FloorToInt(lo.y / NodeCell); y <= Mathf.FloorToInt(hi.y / NodeCell); y++)
                    for (int z = Mathf.FloorToInt(lo.z / NodeCell); z <= Mathf.FloorToInt(hi.z / NodeCell); z++)
                    {
                        long key = NodeKey(x, y, z);
                        if (!nodeGrid.TryGetValue(key, out List<int> list)) nodeGrid[key] = list = new List<int>();
                        list.Add(i);
                    }
        }
        hasDescent = true;
        // the path as built, for the tools (tools/sites/droptest.py, tools/record/cavern.py): world x y z of the floor's
        // middle and the passage's half-width, one a metre
        {
            var text = new System.Text.StringBuilder("# the Crystal Cavern's way down as built: x y z halfwidth (world metres), from the grotto to the plate\n");
            foreach (Node nd in nodes)
            {
                Vector3 wpt = Rot3(nd.c) + rootPos;
                text.Append(Sdk.F(wpt.x)).Append(' ').Append(Sdk.F(wpt.y)).Append(' ').Append(Sdk.F(wpt.z)).Append(' ').Append(Sdk.F(nd.w)).Append('\n');
            }
            System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Land", "CrystalCavern.descent")), text.ToString());
        }

        // ---- clearances: the build fails on any ----
        string lineFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.mineline"));
        if (!System.IO.File.Exists(lineFile)) throw new Exception("Crystal Cavern: no " + lineFile + ": build WinterIsle first");
        var linePoints = new List<Vector3>();
        foreach (string row in System.IO.File.ReadAllLines(lineFile))
        {
            string[] f = row.Split(' ');
            if (f.Length < 4 || f[0] == "L" || f[0].StartsWith("#")) continue;
            if (f[3] == "2") continue;      // (the hall)
            linePoints.Add(Unrot3(new Vector3(float.Parse(f[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture) - 0.17f,
                float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture)) - rootPos));
        }
        float leastLine = float.MaxValue; Vector3 leastWay = Vector3.zero, leastMine = Vector3.zero;
        foreach (Node nd in nodes)
        {
            Vector3 flatToPlate = nd.c - plateLocal; flatToPlate.y = 0f;
            if (flatToPlate.magnitude < 9f) continue;                      // the neck and the lower grotto meet the line there
            Vector3 pc = nd.c + Vector3.up * (nd.h * 0.45f);
            foreach (Vector3 lp in linePoints)
            {
                if (Mathf.Abs(lp.x - pc.x) > 30f || Mathf.Abs(lp.z - pc.z) > 30f) continue;
                float rock = (pc - (lp + Vector3.up * 0.9f)).magnitude - (nd.w * 1.15f + 0.3f) - 1.6f;
                if (rock < leastLine) { leastLine = rock; leastWay = nd.c; leastMine = lp; }
            }
        }
        foreach (Room rm in rooms)
            foreach (Vector3 lp in linePoints)
            {
                Vector3 d = lp - rm.at; d.y = 0f;
                float rock = d.magnitude - Mathf.Max(rm.half.x, rm.half.z) - 1.6f - 0.8f;
                Vector3 flatToPlate = lp - plateLocal; flatToPlate.y = 0f;
                if (flatToPlate.magnitude > 12f && Mathf.Abs(lp.y - rm.floor) < 8f && rock < leastLine) { leastLine = rock; leastWay = rm.at; leastMine = lp; }
            }
        if (leastLine < 4f)
            throw new Exception("Crystal Cavern: the way down comes within " + leastLine.ToString("0.0") + " m of rock of the mine's line (at " + leastWay + ", the line at " + leastMine + ")");
        for (int i = inCount; i < nodes.Count; i++)
        {
            Vector3 above = nodes[i].c + Vector3.up * (nodes[i].h + 3.5f);
            if (above.y > -7f && CaveField(above) < 0f) throw new Exception("Crystal Cavern: the way down comes within 3.5 m of the cave's floor at " + nodes[i].c);
        }
        float walked = 0f;
        for (int i = 1; i < nodes.Count; i++) walked += (nodes[i].c - nodes[i - 1].c).magnitude;
        return "the way down to the mine: " + walked.ToString("0") + " m (a corkscrew of " + (total / (2f * Mathf.PI)).ToString("0.00") + " turns, radius " + r + ", from "
            + ScrewTop + " to " + floorJ.ToString("0.0") + " m about the floor, a ramp of " + (drop / (length * 0.92f)).ToString("0.00") + "), " + rooms.Count + " lower grotto, "
            + leastLine.ToString("0.0") + " m of rock at least between it and the line elsewhere";
    }

    // Negative in the way down's air: a tube of upright ellipses with flat floors through the nodes, and the rooms
    static float Descent(Vector3 p)
    {
        float best = 1e6f;
        if (nodeGrid.TryGetValue(NodeKey(Mathf.FloorToInt(p.x / NodeCell), Mathf.FloorToInt(p.y / NodeCell), Mathf.FloorToInt(p.z / NodeCell)), out List<int> list))
        {
            // The walls are the union of the segments' tubes; the floor is ONE plane, the nearest segment's own slope carried
            // past its ends. (Each segment with its own floor, clamped at its ends, and the lowest of them taken, made a
            // staircase of 1 m treads on the ramps, 0.4 m below where it should be; on the 1.5 m grid that came out as small
            // ridges every few metres, at which the test player stalled walking up the corkscrew, always at the same spots.)
            float wobble = -1f, walls = 1e6f, nearest = float.MaxValue, floorY = 0f;
            foreach (int i in list)
            {
                Node a = nodes[i], bb = nodes[i + 1];
                Vector3 ab = bb.c - a.c;
                float t = Mathf.Clamp01(Vector3.Dot(p - a.c, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                Vector3 c = a.c + ab * t;
                float w = Mathf.Lerp(a.w, bb.w, t), h = Mathf.Lerp(a.h, bb.h, t);
                if (!(a.calm && bb.calm)) { if (wobble < 0f) wobble = Fbm(p * 0.3f, 71); w *= 1f + (wobble - 0.5f) * 0.3f; }
                float dx = p.x - c.x, dz = p.z - c.z, dy = p.y - (c.y + 0.35f * h);
                float across = Mathf.Sqrt(dx * dx + dz * dz) / w, upDown = dy / (0.65f * h);
                walls = Mathf.Min(walls, (Mathf.Sqrt(across * across + upDown * upDown) - 1f) * w);
                float near = (p - c).sqrMagnitude;
                if (near < nearest)
                {
                    nearest = near;
                    float flat2 = ab.x * ab.x + ab.z * ab.z;
                    float tf = flat2 > 1e-6f ? ((p.x - a.c.x) * ab.x + (p.z - a.c.z) * ab.z) / flat2 : t;
                    floorY = a.c.y + ab.y * Mathf.Clamp(tf, -1.5f, 2.5f);
                }
            }
            if (walls < 1e5f) best = Mathf.Max(walls, floorY - p.y);
        }
        foreach (Room rm in rooms)
        {
            Vector3 q = p - rm.at;
            float reach = Mathf.Max(rm.half.x, rm.half.z) + 3f;
            if (Mathf.Abs(q.y) > rm.half.y + 3f || q.x * q.x + q.z * q.z > reach * reach) continue;
            float along = q.x * rm.ax.x + q.z * rm.ax.z, side = q.x * rm.ax.z - q.z * rm.ax.x;
            float k = Mathf.Sqrt(along * along / (rm.half.x * rm.half.x) + q.y * q.y / (rm.half.y * rm.half.y) + side * side / (rm.half.z * rm.half.z));
            float d = Mathf.Max((k - 1f) * rm.half.y + (Fbm(p * 0.25f, 83) - 0.5f) * 1.6f, rm.floor - p.y);
            best = SMin(best, d, 2f);
        }
        return best;
    }
    // The walkway: on the way down below WalkFrom, players walk on a hidden ramp laid on the designed floor (the floor plane of
    // the nearest segment), and the rock's own floor faces over it are drawn only, as the mine's tunnels are drawn and its
    // "Mine Walls" are the collider. On a 1.5 m grid the rock's floor is lumpy where it turns up into the walls and where the
    // path runs across the grid's diagonal, and the test player, walking up the corkscrew with the game's input, stalled at
    // the same spots on every run (2026-11-28). WalkHalf of the passage's width is ramp; the rock floor within WalkBare of
    // it loses its collider.
    const float WalkFrom = -0.5f, WalkHalf = 0.8f, WalkBare = 0.74f;
    static bool OverWalkway(Vector3 p, out float floorAt)
    {
        floorAt = 0f;
        if (!hasDescent || !nodeGrid.TryGetValue(NodeKey(Mathf.FloorToInt(p.x / NodeCell), Mathf.FloorToInt(p.y / NodeCell), Mathf.FloorToInt(p.z / NodeCell)), out List<int> list)) return false;
        // (the nearest segment of all, which must itself carry ramp, and the point alongside it, not past its ends: the first
        // version took the nearest of the ramp's segments only, so the rock floor just uphill of where the ramp begins lost
        // its collider with nothing under it, and the test player fell through it 58 m to the mine)
        float nearest = float.MaxValue, lateral = 0f, width = 0f, floorY = 0f, along = 0f;
        int seg = -1;
        foreach (int i in list)
        {
            Node a = nodes[i], bb = nodes[i + 1];
            Vector3 ab = bb.c - a.c;
            float t = Mathf.Clamp01(Vector3.Dot(p - a.c, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            Vector3 c = a.c + ab * t;
            float near = (p - c).sqrMagnitude;
            if (near >= nearest) continue;
            nearest = near;
            seg = i;
            float flat2 = ab.x * ab.x + ab.z * ab.z;
            along = flat2 > 1e-6f ? ((p.x - a.c.x) * ab.x + (p.z - a.c.z) * ab.z) / flat2 : t;
            floorY = a.c.y + ab.y * Mathf.Clamp(along, -1.5f, 2.5f);
            lateral = Mathf.Sqrt((p.x - c.x) * (p.x - c.x) + (p.z - c.z) * (p.z - c.z));
            width = Mathf.Lerp(a.w, bb.w, t);
        }
        floorAt = floorY;
        // (past a segment's end it must run on into another that carries ramp: on the outside of a bend a point is nearest a
        // node, not any segment's middle, and the ramp, whose strips turn with the path, does cover it)
        bool Carried(int i) => i >= 1 && i + 1 < nodes.Count && nodes[i].c.y <= WalkFrom && nodes[i + 1].c.y <= WalkFrom;
        return seg >= 0 && Carried(seg) && (along >= 0f || Carried(seg - 1)) && (along <= 1f || Carried(seg + 1)) && lateral < WalkBare * width && Mathf.Abs(p.y - floorY) < 0.9f;
    }

    // The cave's rock faces on the mine's side of the plate, near it: left out (the plate, the adit and the tunnel are the island's)
    static bool BehindPlate(Vector3 g)
    {
        if (!hasDescent) return false;
        Vector3 q = g - plateLocal;
        float across = Vector3.Dot(q, plateInto);
        return across < 0f && across > -6.5f && Mathf.Abs(Vector3.Dot(q, plateAcross)) < 6.5f && q.y > -2.5f && q.y < 6.5f;
    }

    // The field: negative in the cave's air, positive in rock (deep under the chamber's floor only the way down is air)
    static float Field(Vector3 p)
    {
        float cave = p.y < -6f ? -p.y : CaveField(p);
        if (hasDescent) cave = SMin(cave, Descent(p), 2.2f);
        return cave;
    }

    // The chamber, its grottos, pillars and the passage in from the mouth
    static float CaveField(Vector3 p)
    {
        float k = Mathf.Sqrt(p.x * p.x / (A * A) + p.y * p.y / (H * H) + p.z * p.z / (B * B));
        float dome = (k - 1f) * H + (Fbm(p * 0.07f, 11) - 0.5f) * 10f + (Fbm(p * 0.21f, 23) - 0.5f) * 3.2f;
        foreach (var g in Grottos)
        {
            Vector3 q = p - g.at;
            float kg = Mathf.Sqrt(q.x * q.x / (g.half.x * g.half.x) + q.y * q.y / (g.half.y * g.half.y) + q.z * q.z / (g.half.z * g.half.z));
            dome = SMin(dome, (kg - 1f) * g.half.y + (Fbm(p * 0.25f, 37) - 0.5f) * 2.4f, 3f);
        }
        float cave = Mathf.Max(dome, FloorAt(p.x, p.z) - p.y);
        for (int i = 0; i < Pillars.Length; i++)
        {
            float dx = p.x - Pillars[i].x, dz = p.z - Pillars[i].y, t = Mathf.Clamp01(p.y / 30f) * 2f - 1f;
            float radius = 2.0f + 2.6f * t * t + (Fbm(p * 0.3f, 61 + i) - 0.5f) * 1.6f;
            cave = Mathf.Max(cave, radius - Mathf.Sqrt(dx * dx + dz * dz));
        }
        if (p.x < PassageIn + 9f) cave = SMin(cave, Passage(p), 2.2f);
        return cave;
    }
    static Vector3 Grad(Vector3 p)
    {
        const float e = 0.4f;
        return new Vector3(Field(p + Vector3.right * e) - Field(p - Vector3.right * e), Field(p + Vector3.up * e) - Field(p - Vector3.up * e), Field(p + Vector3.forward * e) - Field(p - Vector3.forward * e)).normalized;
    }
    // From a point in the air along dir to the rock: where, and the rock's face there (pointing into the air)
    static bool Trace(Vector3 from, Vector3 dir, float far, out Vector3 hit, out Vector3 normal)
    {
        float t = 0f, last = 0f;
        hit = from; normal = Vector3.up;
        for (int i = 0; i < 600 && t < far; i++)
        {
            float d = Field(from + dir * t);
            if (d >= 0f)
            {
                float lo = last, hi = t;
                for (int b = 0; b < 12; b++) { float mid = (lo + hi) * 0.5f; if (Field(from + dir * mid) >= 0f) hi = mid; else lo = mid; }
                hit = from + dir * lo;
                normal = -Grad(hit);
                return true;
            }
            last = t;
            t += Mathf.Max(0.25f, -d * 0.55f);
        }
        return false;
    }

    // ---- light ----
    // ('live': a great crystal's or the heart's: not baked into the rock but added by the rock's shader, so that it can go out)
    struct Lamp { public Vector3 at; public Color colour; public float power, range; public bool live; }
    static readonly List<Lamp> lamps = new List<Lamp>();
    static Color Lit(Vector3 p, Vector3 n)
    {
        float v = Fbm(p * 0.35f, 31);
        Color rock = Color.Lerp(new Color(0.2f, 0.21f, 0.27f), new Color(0.44f, 0.45f, 0.53f), v);
        if (n.y > 0.75f) rock = Color.Lerp(rock, new Color(0.4f, 0.41f, 0.46f), 0.5f);      // trodden floor: paler, evener
        float r = 0.07f, g = 0.085f, b = 0.125f;      // the dark is never quite black: a cold glimmer from everywhere
        for (int i = 0; i < lamps.Count; i++)
        {
            Lamp l = lamps[i];
            if (l.live) continue;
            Vector3 to = l.at - p;
            float d2 = to.sqrMagnitude;
            if (d2 > l.range * l.range) continue;
            float d = Mathf.Sqrt(d2);
            float fall = 1f / (1f + d2 / (l.range * l.range * 0.045f)) * Smooth(1f - d / l.range);
            float facing = Mathf.Max(0.22f, Vector3.Dot(n, to) / Mathf.Max(d, 0.01f));
            float k = l.power * fall * facing;
            r += l.colour.r * k; g += l.colour.g * k; b += l.colour.b * k;
        }
        // (alpha: the rock's own brightness, which BWM/Mine lights with the live lamps: its colour is about g x (0.96, 1, 1.2))
        return new Color(rock.r * r, rock.g * g, rock.b * b, rock.g);
    }
    // A triangle of rock, facing the air (towards 'air'), lit at each corner
    static void Rock(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c, Vector3 air)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        if (n.sqrMagnitude < 1e-10f) return;
        if (Vector3.Dot(n, air) < 0f) { Vector3 swap = b; b = c; c = swap; n = -n; }
        n.Normalize();
        mb.TriColors(a, b, c, Lit(a, n), Lit(b, n), Lit(c, n));
    }

    // ---- crystals ----
    static Color Bright(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);
    // One six-sided crystal from 'foot' along 'dir': a shaft and a point. Its texture coordinates are not a picture's: x is
    // how far along the shard a corner is (0 at the foot, 0.72 at the shoulder, 1 at the tip), y a number of its cluster's own
    // ('own', 0..1), for BWM/Crystal's light from within and each cluster's own breath
    static void Shard(MeshBuilder mb, Vector3 foot, Vector3 dir, float length, float radius, Color colour, System.Random random, float own = 0f)
    {
        Vector2 U(float along) => new Vector2(along, own);
        dir.Normalize();
        Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right).normalized, other = Vector3.Cross(dir, side);
        float spin = (float)random.NextDouble() * 6.283f;
        var low = new Vector3[6]; var high = new Vector3[6];
        for (int k = 0; k < 6; k++)
        {
            float a = spin + k * Mathf.PI / 3f;
            Vector3 out_ = side * Mathf.Cos(a) + other * Mathf.Sin(a);
            low[k] = foot + out_ * radius * 0.8f;
            high[k] = foot + dir * length * 0.72f + out_ * radius;
        }
        Vector3 tip = foot + dir * length;
        for (int k = 0; k < 6; k++)
        {
            int j = (k + 1) % 6;
            Color face = Bright(colour, 0.78f + 0.44f * (float)random.NextDouble());
            Vector3 n = Vector3.Cross(low[j] - low[k], high[k] - low[k]);
            Vector3 outward = (low[k] + low[j]) * 0.5f - foot;
            if (Vector3.Dot(n, outward) >= 0f)
            {
                mb.TriUV(low[k], low[j], high[j], U(0f), U(0f), U(0.72f), face); mb.TriUV(low[k], high[j], high[k], U(0f), U(0.72f), U(0.72f), face);
                mb.TriUV(high[k], high[j], tip, U(0.72f), U(0.72f), U(1f), Bright(face, 1.12f));
            }
            else
            {
                mb.TriUV(low[k], high[j], low[j], U(0f), U(0.72f), U(0f), face); mb.TriUV(low[k], high[k], high[j], U(0f), U(0.72f), U(0.72f), face);
                mb.TriUV(high[k], tip, high[j], U(0.72f), U(1f), U(0.72f), Bright(face, 1.12f));
            }
        }
    }
    // A cluster: one great shard along the rock's face and a ring of lesser ones leaning out round its foot
    static void Cluster(MeshBuilder mb, Vector3 at, Vector3 normal, float size, Color colour, System.Random random, int lesser = -1)
    {
        float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        normal.Normalize();
        Vector3 side = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized, other = Vector3.Cross(normal, side);
        Vector3 lean = (normal + (side * R(-0.18f, 0.18f) + other * R(-0.18f, 0.18f))).normalized;
        // (the cluster's own number, from where it stands: drawn from 'random' it would have moved everything made after it)
        float own = Hash(Mathf.RoundToInt(at.x * 10f), Mathf.RoundToInt(at.y * 10f), Mathf.RoundToInt(at.z * 10f), 977);
        Shard(mb, at - normal * size * 0.12f, lean, size, size * 0.13f, colour, random, own);
        int n = lesser >= 0 ? lesser : random.Next(5, 9);
        for (int k = 0; k < n; k++)
        {
            float a = R(0f, 6.283f), tilt = R(0.35f, 0.95f), len = size * R(0.28f, 0.66f);
            Vector3 round = side * Mathf.Cos(a) + other * Mathf.Sin(a);
            Vector3 dir = (normal * Mathf.Cos(tilt) + round * Mathf.Sin(tilt)).normalized;
            Shard(mb, at + round * size * R(0.04f, 0.2f) - normal * size * 0.1f, dir, len, len * R(0.11f, 0.17f), Bright(colour, R(0.8f, 1.1f)), random, own);
        }
    }

    // ---- what the island's build needs: the ground left out where it would stand in the mouth ----
    // The hood of rock over the mouth, in the puzzle's frame: its half-width and its top over the passage's floor
    const float HoodFrom = -97.6f, HoodTo = -80f;
    static float HoodHalf(float s) => PassHalf(s) + 1.5f;
    static float HoodTall(float s) => PassTall(s) + 1.6f;
    static float PassS(float x) => (PassageIn - x) / (PassageIn - MouthX);
    static readonly HashSet<long> cuts = new HashSet<long>();
    static long CutKey(Vector2 p) => ((long)Mathf.FloorToInt(p.x / 1.5f) << 32) ^ (uint)Mathf.FloorToInt(p.y / 1.5f);
    public static bool InCut(Vector2 world) => cuts.Contains(CutKey(world));
    // Call once the island's ground is final: wherever it would lie inside the hood over the mouth (in the passage, or
    // under the hood's rock), it is left out. Where the ground stands above the hood it stays and covers it.
    public static void MarkCuts(Func<Vector2, float> heightAt)
    {
        cuts.Clear();
        for (float x = HoodFrom + 0.6f; x <= HoodTo; x += 0.5f)
        {
            float s = PassS(x), half = HoodHalf(s) - 0.7f, zc = PassZ(s);
            for (float lateral = -half; lateral <= half; lateral += 0.5f)
            {
                Vector2 world = ToWorld(x, zc + lateral);
                float ground = heightAt(world);
                if (float.IsNaN(ground)) continue;
                float hood = Floor + PassFloor(s) + HoodTall(s) * Mathf.Sqrt(Mathf.Max(0f, 1f - lateral * lateral / (HoodHalf(s) * HoodHalf(s))));
                if (ground < hood - 0.15f) cuts.Add(CutKey(world));
            }
        }
        Debug.Log("[BWM] Crystal Cavern: the ground left out in the cavern's mouth: " + cuts.Count + " cells");
    }

    // ================= build =================
    public override void Build(PuzzleBuilder b)
    {
        var random = new System.Random(7741);
        float R(float lo, float hi) => lo + (hi - lo) * (float)random.NextDouble();
        Vector3 rootPos = b.Root.transform.position;
        lamps.Clear();
        Vector3 eye = new Vector3(0f, 0.6f + 1.3f, 0f);      // a player's eyes on the mound
        string descentNote = DesignDescent(rootPos);

        // ---- 1. where the crystals are (they are the lamps: the rock is lit from them) ----
        var crystalMesh = new MeshBuilder();         // every crystal that is only scenery
        var starMesh = new MeshBuilder();            // the sparks in the roof
        var targetLit = new MeshBuilder[Targets]; var targetOut = new MeshBuilder[Targets];
        var targetAt = new Vector3[Targets]; var targetNormal = new Vector3[Targets]; var targetSize = new float[Targets];
        for (int k = 0; k < Targets; k++)
        {
            float az = TargetAt[k].bearing * Mathf.Deg2Rad, el = TargetAt[k].up * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az));
            if (!Trace(eye, dir, 90f, out Vector3 hit, out Vector3 normal)) throw new Exception("Crystal Cavern: no rock found for great crystal " + (k + 1));
            // lean the crystal a little towards the mound, so its length shows from there
            normal = (normal * 0.75f + (eye - hit).normalized * 0.25f).normalized;
            targetAt[k] = hit; targetNormal[k] = normal; targetSize[k] = 6.8f;
            targetLit[k] = new MeshBuilder(); targetOut[k] = new MeshBuilder();
            Cluster(targetLit[k], hit, normal, targetSize[k], Hues[k], new System.Random(900 + k), 7);
            Cluster(targetOut[k], hit, normal, targetSize[k], Bright(Color.Lerp(Hues[k], new Color(0.4f, 0.42f, 0.5f), 0.6f), 0.09f), new System.Random(900 + k), 7);
            lamps.Add(new Lamp { at = hit + normal * targetSize[k] * 0.55f, colour = Hues[k], power = 2.3f, range = 26f, live = true });
            Debug.Log("[BWM] Crystal Cavern: great crystal " + (k + 1) + " (" + HueNames[k] + ") at " + Sdk.F(hit.x) + ", " + Sdk.F(hit.y) + ", " + Sdk.F(hit.z) + ", " + Sdk.F((hit - eye).magnitude) + " m from the mound");
        }
        // the heart: a great cluster hanging from the roof over the mound
        if (!Trace(new Vector3(0f, 4f, 0f), Vector3.up, 80f, out Vector3 heartAt, out Vector3 heartNormal)) throw new Exception("Crystal Cavern: no roof over the mound");
        var heartDim = new MeshBuilder(); var heartBright = new MeshBuilder();
        Color heartColour = new Color(0.75f, 0.92f, 1f);
        Cluster(heartDim, heartAt, Vector3.down, 9.5f, Bright(heartColour, 0.5f), new System.Random(77), 11);
        Cluster(heartBright, heartAt, Vector3.down, 9.5f, Bright(heartColour, 2.2f), new System.Random(77), 11);
        lamps.Add(new Lamp { at = heartAt + Vector3.down * 6f, colour = heartColour, power = 2.6f, range = 46f, live = true });
        // scenery: pale clusters wherever the rock is, more of them low down
        Color[] pale = { new Color(0.5f, 0.85f, 1f), new Color(0.35f, 1f, 0.85f), new Color(0.82f, 0.78f, 1f), new Color(0.6f, 0.95f, 1f) };
        int scenery = 0;
        for (int tries = 0; tries < 400 && scenery < 84; tries++)
        {
            float az = R(0f, 6.283f), el = Mathf.Asin(R(-0.04f, 1f) * R(0.25f, 1f));
            Vector3 dir = new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az));
            Vector3 from = new Vector3(R(-10f, 10f), R(1.5f, 9f), R(-10f, 10f));
            if (!Trace(from, dir, 90f, out Vector3 hit, out Vector3 normal)) continue;
            if (hit.x < PassageIn - 2f) continue;                                         // the passage has its own
            float r = Mathf.Sqrt(hit.x * hit.x + hit.z * hit.z);
            if (r < 19f && hit.y < 3f) continue;                                          // the mound and the ice stay clear
            bool near = false;
            for (int k = 0; k < Targets; k++) if ((hit - targetAt[k]).magnitude < 8f) near = true;
            if (near) continue;
            float size = R(0.7f, 1.6f) * (random.Next(5) == 0 ? 2.1f : 1f);
            Color colour = Bright(pale[random.Next(pale.Length)], R(0.45f, 0.8f));
            Cluster(crystalMesh, hit, normal, size, colour, random);
            lamps.Add(new Lamp { at = hit + normal * size * 0.6f, colour = colour, power = 0.55f + size * 0.3f, range = 7f + size * 3.2f });
            scenery++;
        }
        // the passage: small teal clusters now and then, enough to see the way by
        int along = 0;
        for (int i = 0; i < 26; i++)
        {
            float s = 0.06f + 0.86f * i / 25f;
            Vector3 from = new Vector3(PassX(s), PassFloor(s) + 1.6f, PassZ(s));
            float a = R(0f, 6.283f);
            Vector3 dir = new Vector3(0.15f * Mathf.Cos(a), R(-0.1f, 1f), Mathf.Sin(a) > 0f ? 1f : -1f).normalized;
            if (!Trace(from, dir, 12f, out Vector3 hit, out Vector3 normal)) continue;
            float size = R(0.5f, 1.25f);
            Color colour = Bright(new Color(0.3f, 1f, 0.85f), R(0.5f, 0.8f));
            Cluster(crystalMesh, hit, normal, size, colour, random, 4);
            lamps.Add(new Lamp { at = hit + normal * size * 0.6f, colour = colour, power = 0.75f, range = 9f });
            along++;
        }
        // the ice ring glows from below
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            lamps.Add(new Lamp { at = new Vector3(Mathf.Cos(a) * 13.6f, 0.2f, Mathf.Sin(a) * 13.6f), colour = new Color(0.35f, 0.9f, 1f), power = 0.5f, range = 9f });
        }
        // sparks in the roof, like stars
        int stars = 0;
        for (int tries = 0; tries < 900 && stars < 320; tries++)
        {
            float az = R(0f, 6.283f), el = Mathf.Asin(R(0.3f, 1f));
            Vector3 dir = new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az));
            if (!Trace(new Vector3(R(-18f, 18f), 3f, R(-18f, 18f)), dir, 90f, out Vector3 hit, out Vector3 normal)) continue;
            float size = R(0.06f, 0.14f);
            Color c = random.Next(4) == 0 ? new Color(0.8f, 0.6f, 1f) : random.Next(2) == 0 ? new Color(0.6f, 0.95f, 1f) : new Color(1f, 1f, 1f);
            Kit.AddGlow(starMesh, hit + normal * 0.12f, Vector3.one * size, R(0f, 90f), c, R(0f, 1f));
            stars++;
        }

        // the way down: a crystal every 6 m on alternate walls, pale teal, every fourth bigger and in one of the great
        // crystals' seven colours; more in the grottos; two at the plate, which the mantrips' riders see through the adit
        var descentLights = new List<(Vector3 at, Color colour, float range, float power)>();
        int descentCrystals = 0;
        {
            var dr = new System.Random(4411);
            float Rd(float lo, float hi) => lo + (hi - lo) * (float)dr.NextDouble();
            void Crystal(Vector3 from, Vector3 dir, float size, Color colour, int lesser, float power, float range, bool light)
            {
                if (Field(from) >= 0f || !Trace(from, dir.normalized, 10f, out Vector3 hit, out Vector3 normal)) return;
                Cluster(crystalMesh, hit, normal, size, colour, dr, lesser);
                lamps.Add(new Lamp { at = hit + normal * size * 0.6f, colour = colour, power = power, range = range });
                if (light) descentLights.Add((hit + normal * 1.3f, colour, range * 0.8f, 0.9f));
                descentCrystals++;
            }
            float walkedSoFar = 0f, nextAt = 7f;
            int marker = 0;
            for (int i = 1; i < nodes.Count; i++)
            {
                walkedSoFar += (nodes[i].c - nodes[i - 1].c).magnitude;
                if (walkedSoFar < nextAt) continue;
                nextAt += 6f;
                Vector3 c = nodes[i].c;
                if ((c - plateLocal).magnitude < 3f) continue;
                Vector3 dir = nodes[Mathf.Min(i + 1, nodes.Count - 1)].c - nodes[Mathf.Max(i - 1, 0)].c; dir.y = 0f; dir.Normalize();
                Vector3 sideDir = new Vector3(dir.z, 0f, -dir.x) * (marker % 2 == 0 ? 1f : -1f);
                bool big = marker % 4 == 3;
                Color colour = big ? Bright(Hues[(marker / 4) % Targets], 0.85f) : Bright(new Color(0.45f, 1f, 0.9f), Rd(0.6f, 0.85f));
                Crystal(c + Vector3.up * 1.4f, sideDir + Vector3.up * Rd(0.05f, 0.45f), big ? Rd(1.4f, 2.0f) : Rd(0.55f, 1.0f), colour, big ? 6 : 4, big ? 1.4f : 0.8f, big ? 13f : 9f, marker % 3 == 0);
                marker++;
            }
            for (int k = 0; k < 6; k++)      // the middle grotto's walls
            {
                float a = k * Mathf.PI / 3f + 0.4f;
                Crystal(middleAt + Vector3.up * 2.2f, new Vector3(Mathf.Cos(a), Rd(0.1f, 0.7f), Mathf.Sin(a)), Rd(1.0f, 1.9f), Bright(Hues[(k * 3) % Targets], 0.8f), 6, 1.2f, 12f, k % 2 == 0);
            }
            for (int k = 0; k < 7; k++)      // the lower grotto's
            {
                float a = k * Mathf.PI * 2f / 7f + 0.2f;
                Crystal(lowerAt + Vector3.up * 2.0f, new Vector3(Mathf.Cos(a), Rd(0.0f, 0.8f), Mathf.Sin(a)), Rd(1.0f, 2.2f), k == 3 ? Bright(new Color(0.75f, 0.92f, 1f), 1.2f) : Bright(Hues[(k * 2 + 1) % Targets], 0.8f), 7, 1.3f, 13f, k % 2 == 1);
            }
            foreach (int sideSign in new[] { 1, -1 })      // either side of the opening, on the cave's side of the plate
                Crystal(plateLocal + plateInto * 1.6f + Vector3.up * 1.5f, plateAcross * sideSign + Vector3.up * 0.15f, 0.8f, Bright(new Color(0.45f, 1f, 0.9f), 0.9f), 4, 1.0f, 8f, sideSign > 0);
            descentLights.Add((lowerAt + Vector3.up * 3.2f, new Color(0.6f, 0.9f, 1f), 13f, 1.2f));
            descentLights.Add((middleAt + Vector3.up * 3.5f, new Color(0.7f, 0.85f, 1f), 13f, 1.1f));
            descentLights.Add((plateLocal + plateInto * 1.5f + Vector3.up * 2.2f, new Color(0.45f, 1f, 0.9f), 7f, 1.0f));
        }

        // ---- 2. the rock: surface nets over the field ----
        const float V = 1.5f;
        // (the chamber's own grid, grown on the same points to take in the way down)
        float x0 = MouthX, y0 = -3f, z0 = -58.5f, x1 = 57f, y1 = 51f, z1 = 58.5f;
        foreach (Node nd in nodes)
        {
            float pad = nd.w * 1.3f + 3f;
            x1 = Mathf.Max(x1, nd.c.x + pad); z0 = Mathf.Min(z0, nd.c.z - pad); z1 = Mathf.Max(z1, nd.c.z + pad); y0 = Mathf.Min(y0, nd.c.y - 3f);
        }
        foreach (Room rm in rooms)
        {
            float pad = Mathf.Max(rm.half.x, rm.half.z) + 4f;
            x1 = Mathf.Max(x1, rm.at.x + pad); z0 = Mathf.Min(z0, rm.at.z - pad); z1 = Mathf.Max(z1, rm.at.z + pad); y0 = Mathf.Min(y0, rm.floor - 3f);
        }
        y0 = -3f - Mathf.Ceil((-3f - y0) / V) * V; z0 = -58.5f - Mathf.Ceil((-58.5f - z0) / V) * V;
        int nx = Mathf.CeilToInt((x1 - x0) / V), ny = Mathf.CeilToInt((y1 - y0) / V), nz = Mathf.CeilToInt((z1 - z0) / V);
        var f = new float[nx + 1, ny + 1, nz + 1];
        for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= ny; j++)
                for (int k = 0; k <= nz; k++)
                    f[i, j, k] = Field(new Vector3(x0 + i * V, y0 + j * V, z0 + k * V));
        var cell = new Vector3[nx, ny, nz];
        var has = new bool[nx, ny, nz];
        int[,] edges = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
        var corner = new Vector3[8]; var value = new float[8];
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < ny; j++)
                for (int k = 0; k < nz; k++)
                {
                    int inside = 0;
                    for (int c = 0; c < 8; c++)
                    {
                        int di = c & 1, dj = (c >> 1) & 1, dk = (c >> 2) & 1;
                        value[c] = f[i + di, j + dj, k + dk];
                        corner[c] = new Vector3(x0 + (i + di) * V, y0 + (j + dj) * V, z0 + (k + dk) * V);
                        if (value[c] < 0f) inside++;
                    }
                    if (inside == 0 || inside == 8) continue;
                    Vector3 sum = Vector3.zero; int crossings = 0;
                    for (int e = 0; e < 12; e++)
                    {
                        float fa = value[edges[e, 0]], fb = value[edges[e, 1]];
                        if ((fa < 0f) == (fb < 0f)) continue;
                        sum += Vector3.Lerp(corner[edges[e, 0]], corner[edges[e, 1]], fa / (fa - fb));
                        crossings++;
                    }
                    cell[i, j, k] = sum / crossings;
                    has[i, j, k] = true;
                }
        var rock = new MeshBuilder();
        var rockFloor = new MeshBuilder();
        int quads = 0;
        void Face(int i0, int j0, int k0, int i1, int j1, int k1, int i2, int j2, int k2, int i3, int j3, int k3, Vector3 air)
        {
            if (!has[i0, j0, k0] || !has[i1, j1, k1] || !has[i2, j2, k2] || !has[i3, j3, k3]) return;
            Vector3 a = cell[i0, j0, k0], bb = cell[i1, j1, k1], c = cell[i2, j2, k2], d = cell[i3, j3, k3];
            Vector3 mid = (a + bb + c + d) * 0.25f;
            if (BehindPlate(mid)) return;
            // (any face of the floor, by its own facing: on a slope much of the floor is made on the grid's level edges, whose
            // faces count as facing sideways, and those kept their colliders, lumps standing over the ramp)
            Vector3 n = Vector3.Cross(bb - a, c - a) + Vector3.Cross(c - a, d - a);
            if (Vector3.Dot(n, air) < 0f) n = -n;
            bool floorFacing = n.sqrMagnitude > 1e-8f && n.normalized.y > 0.45f;
            // ...and every face below knee height within the walkway's band, whatever its facing: where the ramp in meets the
            // corkscrew a steep crease of the rock's floor stood up through the ramp, and the test player stopped dead at it
            // (and all four corners too: at the walkway's upper end a 1.5 m face whose middle lay over its last segment reached
            // past the ramp's end, and walking up the test player fell through it, release S, at -1481.3, -1156.6)
            bool over = OverWalkway(mid, out float floorAt) && OverWalkway(a, out _) && OverWalkway(bb, out _) && OverWalkway(c, out _) && OverWalkway(d, out _);
            MeshBuilder target = over && (floorFacing || mid.y < floorAt + 0.6f) ? rockFloor : rock;      // (drawn only: the walkway is under it)
            Rock(target, a, bb, c, air); Rock(target, a, c, d, air);
            quads++;
        }
        for (int i = 0; i < nx; i++)
            for (int j = 1; j < ny; j++)
                for (int k = 1; k < nz; k++)
                {
                    float fa = f[i, j, k], fb = f[i + 1, j, k];
                    if ((fa < 0f) != (fb < 0f)) Face(i, j - 1, k - 1, i, j, k - 1, i, j, k, i, j - 1, k, fb < 0f ? Vector3.right : Vector3.left);
                }
        for (int i = 1; i < nx; i++)
            for (int j = 0; j < ny; j++)
                for (int k = 1; k < nz; k++)
                {
                    float fa = f[i, j, k], fb = f[i, j + 1, k];
                    if ((fa < 0f) != (fb < 0f)) Face(i - 1, j, k - 1, i, j, k - 1, i, j, k, i - 1, j, k, fb < 0f ? Vector3.up : Vector3.down);
                }
        for (int i = 1; i < nx; i++)
            for (int j = 1; j < ny; j++)
                for (int k = 0; k < nz; k++)
                {
                    float fa = f[i, j, k], fb = f[i, j, k + 1];
                    if ((fa < 0f) != (fb < 0f)) Face(i - 1, j - 1, k, i, j - 1, k, i, j, k, i - 1, j, k, fb < 0f ? Vector3.forward : Vector3.back);
                }
        // stalactites from the roof and a few stalagmites on the floor (rock too: lit, solid)
        void Spike(Vector3 foot, Vector3 dir, float length, float radius)
        {
            Vector3 side = Vector3.Cross(dir, Vector3.right).normalized, other = Vector3.Cross(dir, side);
            float spin = R(0f, 6.283f);
            Vector3 tip = foot + dir * length + (side * R(-0.1f, 0.1f) + other * R(-0.1f, 0.1f)) * length;
            for (int k = 0; k < 6; k++)
            {
                float a0 = spin + k * Mathf.PI / 3f, a1 = spin + (k + 1) * Mathf.PI / 3f;
                Vector3 p0 = foot - dir * 0.5f + (side * Mathf.Cos(a0) + other * Mathf.Sin(a0)) * radius, p1 = foot - dir * 0.5f + (side * Mathf.Cos(a1) + other * Mathf.Sin(a1)) * radius;
                Rock(rock, p0, p1, tip, (p0 + p1) * 0.5f - foot);
            }
        }
        int spikes = 0;
        for (int tries = 0; tries < 300 && spikes < 70; tries++)
        {
            Vector3 from = new Vector3(R(-38f, 38f), 2f, R(-34f, 34f));
            if (Field(from) >= 0f || !Trace(from, Vector3.up, 60f, out Vector3 hit, out Vector3 normal) || normal.y > -0.6f) continue;
            if ((new Vector2(hit.x, hit.z)).magnitude < 7f) continue;      // the heart hangs there
            Spike(hit, Vector3.down, R(1.2f, 5.5f), R(0.3f, 0.9f));
            spikes++;
        }
        for (int tries = 0; tries < 200 && spikes < 96; tries++)
        {
            float a = R(0f, 6.283f), r = R(20f, 38f);
            Vector3 at = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            if (at.x < -24f && Mathf.Abs(at.z) < 12f) continue;           // the way in from the passage stays open
            at.y = FloorAt(at.x, at.z);
            if (Field(at + Vector3.up * 1.2f) >= 0f) continue;
            Spike(at, Vector3.up, R(0.8f, 3.4f), R(0.35f, 0.8f));
            spikes++;
        }
        // (the rock is lit live by the great crystals and the heart, the first eight lamps made above: where each stands in the
        // world, its range, and its colour times its power as plain numbers, which is what the bake multiplies by)
        Material rockMaterial = b.ShaderMaterial("BWM/Mine", "Cavern Rock", m =>
        {
            m.SetFloat("_Grain", 0.42f); m.SetFloat("_Live", 1f); m.SetFloat("_Relief", 0.6f); m.SetFloat("_Sheen", 1f); m.SetFloat("_Fleck", 1f);
            int liveLamps = 0;
            foreach (Lamp lamp in lamps)
            {
                if (!lamp.live) continue;
                if (liveLamps >= 8) throw new Exception("Crystal Cavern: BWM/Mine holds eight live lamps");
                Vector3 world = b.Root.transform.TransformPoint(lamp.at);
                m.SetVector("_CaveLamp" + liveLamps, new Vector4(world.x, world.y, world.z, lamp.range));
                m.SetVector("_CaveCol" + liveLamps, new Vector4(lamp.colour.r * lamp.power, lamp.colour.g * lamp.power, lamp.colour.b * lamp.power, 0f));
                liveLamps++;
            }
            if (liveLamps != Targets + 1) throw new Exception("Crystal Cavern: " + liveLamps + " live lamps, not the " + Targets + " great crystals and the heart (CrystalDriver counts on that order)");
        });
        Piece rockPiece = b.MeshPiece("Cavern Rock", rock.ToMesh(), rockMaterial, true);
        var rockRenderer = rockPiece.Go.GetComponent<MeshRenderer>();
        if (rockRenderer != null) rockRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        // the way down's floor: the rock's floor faces drawn, and the hidden ramp players walk on
        int walkQuads = 0;
        if (hasDescent)
        {
            b.MeshPiece("Cavern Rock Floor", rockFloor.ToMesh(), rockMaterial, false);
            var ramp = new MeshBuilder();
            for (int i = 1; i + 1 < nodes.Count; i++)
            {
                Node a = nodes[i], bb = nodes[i + 1];
                if (a.c.y > WalkFrom || bb.c.y > WalkFrom) continue;
                Vector3 Side(int k) { Vector3 d = nodes[Mathf.Min(k + 1, nodes.Count - 1)].c - nodes[Mathf.Max(k - 1, 0)].c; d.y = 0f; d.Normalize(); return new Vector3(d.z, 0f, -d.x); }
                Vector3 sa = Side(i) * (WalkHalf * a.w), sb = Side(i + 1) * (WalkHalf * bb.w), up = Vector3.up * 0.04f;
                Vector3 p0 = a.c - sa + up, p1 = a.c + sa + up, p2 = bb.c + sb + up, p3 = bb.c - sb + up;
                ramp.Tri(p0, p2, p1, Color.white); ramp.Tri(p0, p3, p2, Color.white);
                ramp.Tri(p0, p1, p2, Color.white); ramp.Tri(p0, p2, p3, Color.white);      // (both ways, as the mine's walls)
                walkQuads++;
            }
            Piece walk = b.MeshPiece("Cavern Walkway", ramp.ToMesh(), rockMaterial, true);
            walk.Go.GetComponent<MeshRenderer>().enabled = false;
        }
        Debug.Log("[BWM] Crystal Cavern: rock of " + quads + " faces on a " + nx + " x " + ny + " x " + nz + " grid, " + spikes + " spikes, lit by " + lamps.Count + " crystals ("
            + scenery + " clusters in the chamber, " + along + " along the passage, " + descentCrystals + " on the way down), " + stars + " sparks");
        Debug.Log("[BWM] Crystal Cavern: " + descentNote + "; a walkway of " + walkQuads + " metres under it");

        // ---- 3. the crystals ----
        // (2026-12-21: the scenery's crystals breathe each in their own time, glow from their feet, hold flaws and flash as one
        // walks past; the great crystals and the heart, whose colours are the puzzle, keep an even glow and flash white only;
        // the key's gems and the lances are as they were. BwmCrystal.shader)
        Material crystal = b.ShaderMaterial("BWM/Crystal", "Cavern Crystal", m => { m.SetFloat("_Own", 1f); m.SetFloat("_Inner", 1f); m.SetFloat("_Veil", 0.3f); m.SetFloat("_Sparkle", 1f); m.SetFloat("_Disperse", 0.4f); m.SetFloat("_Ping", 1f); });
        Material great = b.ShaderMaterial("BWM/Crystal", "Cavern Great Crystal", m => { m.SetFloat("_Own", 1f); m.SetFloat("_Veil", 0.2f); m.SetFloat("_Sparkle", 0.6f); m.SetFloat("_Ping", 1f); });
        Material keyCrystal = b.ShaderMaterial("BWM/Crystal", "Cavern Key Crystal");
        Material ice = b.ShaderMaterial("BWM/Crystal", "Cavern Ice", m => { m.SetFloat("_Glow", 0.55f); m.SetFloat("_Core", 0.9f); m.SetFloat("_Rim", 0.9f); m.SetFloat("_Pulse", 0.06f); });
        Material beamMaterial = b.ShaderMaterial("BWM/Crystal", "Cavern Beam", m => { m.SetFloat("_Glow", 4.5f); m.SetFloat("_Core", 1.2f); m.SetFloat("_Rim", 0.6f); m.SetFloat("_Pulse", 0f); });
        b.MeshPiece("Cavern Crystals", crystalMesh.ToMesh(), crystal, false);
        b.MeshPiece("Cavern Sparks", starMesh.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Cavern Sparks", m => { m.SetFloat("_Twinkle", 0.85f); m.SetFloat("_Glow", 2.6f); m.SetFloat("_Speed", 1.1f); }), false);
        for (int k = 0; k < Targets; k++)
        {
            var holder = new GameObject("Target " + (k + 1));
            holder.transform.SetParent(b.Root.transform, false);
            Piece lit = b.MeshPiece("Target " + (k + 1) + " Lit", targetLit[k].ToMesh(), great, false);
            Piece gone = b.MeshPiece("Target " + (k + 1) + " Out", targetOut[k].ToMesh(), great, false);
            lit.Transform.SetParent(holder.transform, false); lit.Go.name = "Lit";
            gone.Transform.SetParent(holder.transform, false); gone.Go.name = "Out";
            gone.Go.SetActive(false);
            // what a shot has to hit: a generous capsule along the great shard
            var solid = new GameObject("Crystal Target " + (k + 1));
            solid.transform.SetParent(holder.transform, false);
            solid.transform.localPosition = targetAt[k] + targetNormal[k] * targetSize[k] * 0.45f;
            solid.transform.localRotation = Quaternion.FromToRotation(Vector3.up, targetNormal[k]);
            var capsule = solid.AddComponent<CapsuleCollider>();
            capsule.direction = 1; capsule.radius = 2.1f; capsule.height = targetSize[k] * 1.15f;
        }
        Piece dim = b.MeshPiece("Heart Dim", heartDim.ToMesh(), great, false);
        Piece bright = b.MeshPiece("Heart Bright", heartBright.ToMesh(), great, false);
        bright.Go.SetActive(false);
        // the ring of ice round the mound: a pale glowing sheet to walk on
        {
            var sheet = new MeshBuilder();
            const int Around = 56;
            for (int k = 0; k < Around; k++)
            {
                float a0 = k * 2f * Mathf.PI / Around, a1 = (k + 1) * 2f * Mathf.PI / Around;
                Vector3 i0 = new Vector3(Mathf.Cos(a0) * 10.4f, -0.14f, Mathf.Sin(a0) * 10.4f), i1 = new Vector3(Mathf.Cos(a1) * 10.4f, -0.14f, Mathf.Sin(a1) * 10.4f);
                Vector3 o0 = new Vector3(Mathf.Cos(a0) * 16.8f, -0.14f, Mathf.Sin(a0) * 16.8f), o1 = new Vector3(Mathf.Cos(a1) * 16.8f, -0.14f, Mathf.Sin(a1) * 16.8f);
                Color c = Bright(new Color(0.45f, 0.9f, 1f), 0.8f + 0.07f * Mathf.Sin(k * 1.7f));
                sheet.Tri(i0, o1, o0, c); sheet.Tri(i0, i1, o1, c);
            }
            b.MeshPiece("Cavern Ice Ring", sheet.ToMesh(), ice, true);
        }

        // ---- 4. the mouth outside: a hood of rock over it, icicles across it, a slab to walk in on ----
        {
            var hood = new MeshBuilder();
            // (dark, like the mountain's crags: a mid grey came out lilac under the sky. Its feet spread 2.4 m wider than
            // the hood the ground is cut for: the cut leaves out whole 1.5 m cells, and their square edge showed beside it)
            Color stone = new Color(0.2f, 0.195f, 0.19f);
            const int Rings = 15, Arc = 12;
            var outer = new Vector3[Rings + 1, Arc + 1];
            for (int i = 0; i <= Rings; i++)
            {
                float x = Mathf.Lerp(HoodFrom, HoodTo, (float)i / Rings), s = PassS(x), w = HoodHalf(s), h = HoodTall(s), zc = PassZ(s), floor = PassFloor(s);
                for (int k = 0; k <= Arc; k++)
                {
                    float t = Mathf.PI * k / Arc, bump = 1f + (Noise(new Vector3(x * 0.4f, k * 0.7f, 3f), 71) - 0.5f) * 0.5f + (Hash(i, k, 2, 31) - 0.5f) * 0.16f;
                    float low = 1f - Mathf.Sin(t), wide = w * bump + 2.4f * low * low;
                    outer[i, k] = new Vector3(x + (k == 0 || k == Arc || i == 0 ? 0f : (Hash(i, k, 4, 17) - 0.5f) * 0.5f), floor + (k == 0 || k == Arc ? -2.8f : h * Mathf.Sin(t) * bump), zc - wide * Mathf.Cos(t));
                }
            }
            for (int i = 0; i < Rings; i++)
                for (int k = 0; k < Arc; k++)
                {
                    Color c = Bright(stone, 0.7f + 0.55f * Hash(i, k, 0, 5));
                    Vector3 a = outer[i, k], bb = outer[i + 1, k], cc = outer[i + 1, k + 1], d = outer[i, k + 1];
                    Vector3 mid = (a + bb + cc + d) * 0.25f, axis = new Vector3(mid.x, PassFloor(PassS(mid.x)) + 1f, PassZ(PassS(mid.x)));
                    if (Vector3.Dot(Vector3.Cross(bb - a, cc - a), mid - axis) >= 0f) { hood.Tri(a, bb, cc, c); hood.Tri(a, cc, d, c); }
                    else { hood.Tri(a, cc, bb, c); hood.Tri(a, d, cc, c); }
                }
            // the face round the opening, and a collar of rock running in to meet the cave
            float s1 = PassS(HoodFrom), wi = PassHalf(s1) + 0.3f, hi = PassTall(s1) + 0.3f, zm = PassZ(s1), fm = PassFloor(s1);
            var inner = new Vector3[Arc + 1]; var deep = new Vector3[Arc + 1];
            for (int k = 0; k <= Arc; k++)
            {
                float t = Mathf.PI * k / Arc;
                float y = k == 0 || k == Arc ? -0.6f : hi * Mathf.Sin(t);
                inner[k] = new Vector3(HoodFrom, fm + y, zm - wi * Mathf.Cos(t));
                float sd = PassS(MouthX + 2.4f);
                deep[k] = new Vector3(MouthX + 2.4f, PassFloor(sd) + (k == 0 || k == Arc ? -0.6f : (PassTall(sd) + 0.3f) * Mathf.Sin(t)), PassZ(sd) - (PassHalf(sd) + 0.3f) * Mathf.Cos(t));
            }
            Color dark = Kit.Dry(new Color(0.2f, 0.21f, 0.25f));
            for (int k = 0; k < Arc; k++)
            {
                Color c = Bright(stone, 0.8f + 0.25f * Hash(k, 3, 1, 9));
                hood.Tri(outer[0, k], inner[k], inner[k + 1], c); hood.Tri(outer[0, k], inner[k + 1], outer[0, k + 1], c);      // faces -x (out of the mountain)
                hood.Tri(inner[k], deep[k], deep[k + 1], dark); hood.Tri(inner[k], deep[k + 1], inner[k + 1], dark);            // faces into the passage
            }
            // the slab: level with the passage's floor inside, running out and down into the snow
            Vector3 l0 = new Vector3(MouthX + 3f, PassFloor(PassS(MouthX + 3f)) + 0.02f, zm - wi - 0.4f), r0 = new Vector3(MouthX + 3f, l0.y, zm + wi + 0.4f);
            Vector3 l1 = new Vector3(MouthX - 7.5f, MouthRise - 2.6f, zm - wi - 4.2f), r1 = new Vector3(MouthX - 7.5f, MouthRise - 2.6f, zm + wi + 4.2f);
            Vector3 lm = new Vector3(MouthX - 1.2f, MouthRise + 0.02f, zm - wi - 3.4f), rm = new Vector3(MouthX - 1.2f, MouthRise + 0.02f, zm + wi + 3.4f);
            Color slab = new Color(0.2f, 0.195f, 0.19f);
            hood.Tri(l0, r0, rm, slab); hood.Tri(l0, rm, lm, slab); hood.Tri(lm, rm, r1, slab); hood.Tri(lm, r1, l1, slab);
            b.MeshPiece("Cavern Mouth", hood.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), true);
            // boulders at its feet, half sunk
            var boulders = new MeshBuilder();
            foreach (var (bx, bz, size, seed) in new[] { (-99.5f, -4.6f, 2.6f, 1), (-98.6f, 5.6f, 2.2f, 2), (-101.5f, -6.8f, 1.6f, 3), (-102f, 6.4f, 1.8f, 4), (-96.5f, -5.6f, 1.9f, 5),
                                                         (-97.4f, -8f, 2.6f, 6), (-96.9f, 7.8f, 2.8f, 7), (-92.5f, -7.6f, 2.3f, 8), (-91.5f, 7.4f, 2.1f, 9), (-87.5f, -6.6f, 1.9f, 10), (-86.5f, 6.8f, 2.2f, 11) })
                Kit.AddRock(boulders, new Vector3(bx, MouthRise - 1.4f, zm + bz), new Vector3(size, size * 0.8f, size * 0.9f), 300 + seed);
            b.MeshPiece("Cavern Mouth Boulders", boulders.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), true);
            // the curtain of icicles: it hides the way in, and is walked through
            var icicles = new MeshBuilder();
            var iceRandom = new System.Random(55);
            for (int k = 0; k < 46; k++)
            {
                float u = (k + 0.5f) / 46f * 2f - 1f + ((float)iceRandom.NextDouble() - 0.5f) * 0.03f;      // across the opening, -1..1
                float top = fm + hi * Mathf.Sqrt(Mathf.Max(0.02f, 1f - u * u)) + 0.15f;
                float length = (0.5f + 0.5f * (float)iceRandom.NextDouble()) * (top - fm) * (Mathf.Abs(u) < 0.45f ? 0.86f : 0.97f);
                Vector3 from = new Vector3(HoodFrom + 0.25f + (float)iceRandom.NextDouble() * 0.5f, top, zm + u * wi);
                Shard(icicles, from, Vector3.down, length, 0.07f + 0.09f * (float)iceRandom.NextDouble(), Bright(new Color(0.75f, 0.92f, 1f), 0.5f + 0.5f * (float)iceRandom.NextDouble()), iceRandom);
            }
            b.MeshPiece("Cavern Icicles", icicles.ToMesh(), ice, false);
            // a few pale shards in the snow below the mouth, for anyone who looks twice
            var hint = new MeshBuilder();
            foreach (var (hx, hz, size) in new[] { (-104f, 3.5f, 0.5f), (-108.5f, -2.5f, 0.38f), (-114f, 1.5f, 0.3f) })
            {
                Vector3 world = b.WorldPoint(hx, zm + hz, 0f, true);
                Cluster(hint, Unrot3(world - rootPos) - Vector3.up * 0.1f, Vector3.up, size, Bright(new Color(0.45f, 0.95f, 0.9f), 0.7f), iceRandom, 3);
            }
            b.MeshPiece("Cavern Hint Shards", hint.ToMesh(), crystal, false);
        }

        // ---- 5. the puzzle on the mound ----
        float top0 = FloorAt(0f, 0f);
        IsleKit.StartCorner(b, 4.3f, 0f, -90f, true, top0, false);
        // the altar: a slab on two stones, five sockets in a row, read from the mound (first on the left, with one pip
        // before it, the fifth with five). A back of rock stands on the passage's side: from there the row read backwards.
        var furniture = new MeshBuilder();
        Color altarStone = Kit.Dry(new Color(0.36f, 0.37f, 0.42f)), altarDark = Kit.Dry(new Color(0.2f, 0.21f, 0.25f));
        Kit.AddBox(furniture, new Vector3(-3.7f, top0, 0f), new Vector3(0.7f, 0.78f, 3.4f), altarDark);
        Kit.AddBox(furniture, new Vector3(-3.7f, top0 + 0.78f, 0f), new Vector3(1.0f, 0.12f, 3.8f), altarStone);
        Kit.AddBox(furniture, new Vector3(-4.32f, top0, 0f), new Vector3(0.24f, 1.95f, 4.1f), altarDark);
        Color pip = Kit.Dry(new Color(0.95f, 0.9f, 0.62f));
        for (int s = 0; s < Need; s++)      // sockets and pips
        {
            float z = -1.36f + s * 0.68f;
            Kit.AddDisc(furniture, new Vector3(-3.7f, top0 + 0.9f, z), 0.2f, 0.035f, altarDark, 10);
            for (int p = 0; p <= s; p++)
                Kit.AddBox(furniture, new Vector3(-3.3f, top0 + 0.9f, z + (p - s * 0.5f) * 0.095f), new Vector3(0.06f, 0.012f, 0.06f), pip);
        }
        // the rack of lances
        Kit.AddBox(furniture, new Vector3(0.4f, top0, -4.4f), new Vector3(1.2f, 0.7f, 1.1f), altarDark);
        Kit.AddBox(furniture, new Vector3(0.4f, top0 + 0.7f, -4.4f), new Vector3(1.4f, 0.08f, 1.3f), altarStone);
        b.MeshPiece("Cavern Altar", furniture.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Cavern Stone", m => m.SetFloat("_SnowLine", 2f)), true);
        // the key: in each socket one small crystal of each colour (the script shows the right one), a blank one for
        // when the puzzle is not running, and a white ring for "done"
        var gemMeshes = new Mesh[Targets];
        for (int c = 0; c < Targets; c++)
        {
            var gem = new MeshBuilder();
            Shard(gem, Vector3.zero, Vector3.up, 0.5f, 0.13f, Bright(Hues[c], 1.25f), new System.Random(40 + c));
            gemMeshes[c] = b.SaveMesh("Key Gem " + (c + 1), gem.ToMesh());
        }
        var blankBuilder = new MeshBuilder(); Shard(blankBuilder, Vector3.zero, Vector3.up, 0.34f, 0.1f, new Color(0.1f, 0.11f, 0.14f), new System.Random(39));
        Mesh blankMesh = b.SaveMesh("Key Blank", blankBuilder.ToMesh());
        var doneBuilder = new MeshBuilder();
        for (int k = 0; k < 12; k++)
        {
            float a0 = k * Mathf.PI / 6f, a1 = (k + 1) * Mathf.PI / 6f;
            Vector3 i0 = new Vector3(Mathf.Cos(a0) * 0.22f, 0f, Mathf.Sin(a0) * 0.22f), i1 = new Vector3(Mathf.Cos(a1) * 0.22f, 0f, Mathf.Sin(a1) * 0.22f);
            Vector3 o0 = i0 * 1.35f, o1 = i1 * 1.35f;
            doneBuilder.Tri(i0, o1, o0, Color.white); doneBuilder.Tri(i0, i1, o1, Color.white);
        }
        Mesh doneMesh = b.SaveMesh("Key Done", doneBuilder.ToMesh());
        GameObject Shown(string name, Transform parent, Mesh mesh, Material material, bool on)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.SetActive(on);
            return go;
        }
        for (int s = 0; s < Need; s++)
        {
            Piece slot = b.Empty("Key " + (s + 1), -3.7f, -1.36f + s * 0.68f, top0 + 0.93f, false);
            for (int c = 0; c < Targets; c++) Shown("Gem " + (c + 1), slot.Transform, gemMeshes[c], keyCrystal, false);
            Shown("Blank", slot.Transform, blankMesh, keyCrystal, true);
            Shown("Done", slot.Transform, doneMesh, beamMaterial, false).transform.localPosition = new Vector3(0f, 0.012f, 0f);
        }
        // a red flare over the altar for a wrong shot (the script shows it for a moment)
        {
            var wrong = new MeshBuilder();
            Kit.AddStar(wrong, Vector3.zero, 0.55f, 0.08f, new Color(1f, 0.1f, 0.1f));
            Piece flare = b.MeshPiece("Fizzle", wrong.ToMesh(), beamMaterial, false);
            flare.Transform.position = b.WorldPoint(-3.7f, 0f, top0 + 2.1f, false);
            flare.Transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, 90f, 0f);
            flare.Go.SetActive(false);
        }
        // the lances: a grip and a clear crystal, 34 cm in all. Use is the trigger (Winter Walk's CrystalDriver). The game
        // holds an item upright a third of a metre before the eyes, its pivot half a metre below them: the first lance,
        // 82 cm long, stood across the middle of its holder's view.
        for (int n = 0; n < 4; n++)
        {
            var lance = new MeshBuilder();
            Kit.AddBox(lance, new Vector3(0f, -0.02f, 0.07f), new Vector3(0.04f, 0.04f, 0.14f), new Color(0.05f, 0.05f, 0.06f));
            Kit.AddBox(lance, new Vector3(0f, -0.035f, 0.15f), new Vector3(0.09f, 0.07f, 0.025f), new Color(0.3f, 0.26f, 0.12f));
            Shard(lance, new Vector3(0f, 0f, 0.15f), Vector3.forward, 0.2f, 0.026f, Bright(new Color(0.7f, 0.95f, 1f), 1.3f), new System.Random(60 + n));
            Piece item = b.Item("Crystal Lance " + (n + 1), lance.ToMesh(), keyCrystal, 0.4f - 0.36f + n * 0.24f, -4.4f - 0.2f, top0 + 0.86f, 0.5f, false);
            Component puzzleItem = item.Component("PuzzleItem");
            Sdk.Set(puzzleItem, "savesOnReload", false);
            Sdk.Set(puzzleItem, "canBelt", true);
            Sdk.Set(puzzleItem, "canBackpack", true);
            Sdk.Set(puzzleItem, "sounds", 11);            // LaserPointer
            Sdk.Set(puzzleItem, "useAnimation", 6);       // FlareGun: plays once when use is pressed
        }
        // the beams and the sparks where they land: drawn by CrystalDriver, a few at a time
        {
            var beam = new MeshBuilder();
            for (int k = 0; k < 6; k++)
            {
                float a0 = k * Mathf.PI / 3f, a1 = (k + 1) * Mathf.PI / 3f;
                // a cone, 1.2 cm at the lance and 7 cm at the far end: to its shooter, half a metre behind its start, it looks
                // an even line; to the others it thickens towards what it hits
                Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f), d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                Vector3 n0 = d0 * 0.012f, n1 = d1 * 0.012f, f0 = d0 * 0.07f + Vector3.forward, f1 = d1 * 0.07f + Vector3.forward;
                beam.Tri(n0, n1, f1, new Color(0.8f, 1f, 1f)); beam.Tri(n0, f1, f0, new Color(0.8f, 1f, 1f));
            }
            Mesh beamMesh = b.SaveMesh("Crystal Beam", beam.ToMesh());
            var spark = new MeshBuilder();
            Kit.AddStar(spark, Vector3.zero, 0.6f, 0.1f, new Color(0.9f, 1f, 1f));
            Mesh sparkMesh = b.SaveMesh("Crystal Spark", spark.ToMesh());
            for (int n = 1; n <= 4; n++)
            {
                Shown("Crystal Beam " + n, b.Root.transform, beamMesh, beamMaterial, false);
                Shown("Crystal Spark " + n, b.Root.transform, sparkMesh, beamMaterial, false);
            }
        }
        // the script: the order, the state, the shots
        Component shots = b.AddCustomScript(b.Empty("Crystal Shots", 0f, 0f, top0 + 3f, false), "CrystalShots");
        Sdk.Set(shots, "count", Targets);
        Sdk.Set(shots, "need", Need);
        b.RootPiece.On("PuzzleSDK", "onPuzzleStart", shots, "Begin");
        b.RootPiece.On("PuzzleSDK", "onPuzzleStop", shots, "End");

        // ---- 6. for Winter Walk: real lamps for players and parts, and where it is indoors (no snow, no mist) ----
        void RoomLight(string name, Vector3 at, Color c, float range, float power)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            string hex = ((int)(Mathf.Clamp01(c.r) * 255f)).ToString("X2") + ((int)(Mathf.Clamp01(c.g) * 255f)).ToString("X2") + ((int)(Mathf.Clamp01(c.b) * 255f)).ToString("X2");
            var go = new GameObject("Room Light Cavern " + name + " " + hex + " " + range.ToString("0.0", inv) + " " + power.ToString("0.0#", inv));
            go.transform.SetParent(b.Root.transform, false);
            go.transform.localPosition = at;
        }
        RoomLight("Mound", new Vector3(0f, top0 + 5f, 0f), new Color(0.75f, 0.92f, 1f), 16f, 1.5f);
        for (int k = 0; k < Targets; k++) RoomLight("Great " + (k + 1), targetAt[k] + targetNormal[k] * 3f, Hues[k], 12f, 1.6f);
        for (int i = 0; i < 4; i++)
        {
            float s = 0.12f + 0.25f * i;
            RoomLight("Passage " + (i + 1), new Vector3(PassX(s), PassFloor(s) + 2.6f, PassZ(s)), new Color(0.4f, 1f, 0.85f), 9f, 0.9f);
        }
        Piece hall = b.Empty("Indoors Crystal Cavern", 2f, 0f, 22f, false);
        hall.Transform.localScale = new Vector3(112f, 58f, 106f);
        Piece way = b.Empty("Indoors Crystal Passage", (PassageIn + MouthX) * 0.5f - 1f, -3f, 4f, false);
        way.Transform.localScale = new Vector3(MouthX - PassageIn > 0f ? 1f : PassageIn - MouthX - 2f, 14f, 26f);
        // the way down: its lights, and a box round the corkscrew and the grottos (its face towards the line 7 m off it)
        for (int i = 0; i < descentLights.Count; i++) RoomLight("Descent " + (i + 1), descentLights[i].at, descentLights[i].colour, descentLights[i].range, descentLights[i].power);
        // (from the plate, 5.4 m from the line's middle, out past the middle grotto's far wall; across, the corkscrew and the
        // grottos. Centred on the corkscrew it left out the middle grotto's outer half and the last 1.6 m before the plate:
        // tools/sites/droptest.py found Winter Walk letting the mist and the sky's light in there)
        float boxNear = WinterIsleMine.JunctionReach, boxFar = ScrewFromLine + ScrewRadius + 2.6f + 6f + 1.5f;
        Vector3 boxAt = plateLocal - plateInto * boxNear + plateInto * ((boxNear + boxFar) * 0.5f);
        Piece down = b.Empty("Indoors Crystal Descent", boxAt.x, boxAt.z, (ScrewTop + floorJ) * 0.5f, false);
        down.Transform.localScale = new Vector3(2f * (ScrewRadius + 2.6f + 6f + 1.5f), ScrewTop - floorJ + 12f, boxFar - boxNear);
        down.Transform.rotation = b.Root.transform.rotation * Quaternion.LookRotation(plateInto, Vector3.up);
    }
}
