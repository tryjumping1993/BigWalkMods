// The Winter Isle's coal mine: one low single-track line that runs under the whole island and comes up into the
// open at a dozen or so stations spread across it, and one great hall under the mountain's summit, a pillar of
// coal left standing in its middle. Mantrips run round the line all day, stopping at every station and in the
// hall. Part of the island's pack: WinterIslePuzzle calls PlaceStations, FindRoute and Build.
//
// The tunnels are small: 2.9 m wide and 1.75 m to the crown, enough for the people sitting in a mantrip and
// no more (on foot it is a crouch). Only the hall is cavernous. The line is found, not drawn: the stations are
// put where the land allows, joined into one round by the shortest tour, and each leg is routed under ground
// high enough to cover it. The floor follows a few metres under the surface and ramps up to it at each station
// (at most 1 in 7). Where there is too little ground overhead the tunnel runs in a stone shed, and the island's
// mesh leaves the ground out there (InCut).
//
// Nothing from the sky lights the mine. Lamps hang in some stretches and not in others, and their light is
// worked out here and stored in the mesh's colours (shader BWM/Mine). Winter Walk's MineDriver moves the mantrips
// along the line, which Build writes beside the plugin as WinterIsle.mineline, and opens the gates when the mine
// tower's five plinths hold gourds (TheTreePuzzle builds that tower at the first station; it reads where from
// WinterIsle.mine, which Build also writes).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Bwm;
using UnityEngine;

public static class WinterIsleMine
{
    public const float Floor = 30f;                 // the hall's level, metres above the sea
    // A tunnel: room for a mantrip and its riders standing (release S, 2026-11-29: "standing riders", and no more seating
    // anyone who stands in one). A standing player's collider is 1.5 m tall (measured in the game: -0.75 to +0.75 about
    // the origin); a mantrip's decks are 0.71 m over the floor, so a rider standing on one reaches 2.21 m. The timber sets'
    // caps (their underside WallHeight + 0.12) are at 2.62 m and the crown 2.95. Until then 1.25 and 1.75: room for
    // seated riders only, the caps at 1.37 m.
    public const float HalfWidth = 1.45f, WallHeight = 2.5f, Crown = 2.95f;
    public const float HallRadius = 26f, RingRadius = 12f, HallHeight = 13f, PillarRadius = 5f;
    public const float StationRadius = 9f, TowerStationRadius = 24f;      // the level ground at a station (the tower's holds the mining yard too)
    public const float LowestFloor = 1.6f, Cover = 4.6f, Grade = 0.14f;   // (Cover was 3.4: the same 1.65 m of rock over the crown)
    const float BankCost = 5f;      // the route's cost for each metre the ground lies below the floor the grade holds the line at
    // Mantrips: as many as run about 45 s apart round the loop (set by LegTimes; 12 on the old island's 792 s loop)
    public static int Trips = 12;
    public const float TripGap = 45f;
    // The ride between two stops (MineDriver's motion: 20 m/s, easing to 1.4 m/s over the last and first 34 m) may take
    // no more than this (the user, 2026-11-28: no station-to-station ride over 30 s); the build fails otherwise
    public const float LongestRide = 30f;
    const float LineSpeed = 20f, StopSpeed = 1.4f, Ease = 34f;

    // The hall: under the lower ski face on the half-size island (release S, 2026-11-29; 135 m of rock over its floor);
    // it was under the summit, which no leg under 30 s reaches now
    public static Vector2 Hub = new Vector2(-1200f, -1310f);
    public static readonly List<Vector2> Stations = new List<Vector2>();      // the first is the mine tower's
    // the way the line runs through each station, where the island gives one (zero: from the station before to the one
    // after, as always); release S: the plaza's station in the neck by the lake faces south, or its leg out ran into the lake
    public static readonly List<Vector2> StationFacing = new List<Vector2>();
    public static Vector2 Tower, TowerFacing = Vector2.up;                    // where the mine tower stands, and the way from it to the track

    // the line, a closed round sampled every two metres: where the floor's middle is, the level way to its right,
    // and what is there (0 open air at a station, 1 tunnel, 2 the hall)
    static readonly List<Vector3> line = new List<Vector3>();
    static readonly List<Vector2> lineRight = new List<Vector2>();
    static readonly List<int> lineKind = new List<int>();
    static readonly List<bool> lineCut = new List<bool>();
    static readonly List<int> stops = new List<int>();
    // Where the Crystal Cavern's way down meets the line (ChooseJunction, 2026-11-28): the line's point, the side the cave
    // is on (+1 the line's right, -1 its left), the way from the line into the cave, and the middle of the floor at the
    // adit's far end, where a plate faces the cave and the cave's rock begins. The mantrips halt there (stop 2 in the
    // line's file). -1: none.
    public static int Junction = -1, JunctionSide;
    public static Vector3 JunctionInto, JunctionPlate;
    public const float JunctionDepth = 4f;          // the adit's length, from the halt chamber's wall to the plate
    // The cavern's halt (release S, 2026-11-29; the user: "the part of the mine around the cavern entrance should be much
    // larger, and players should be able to get out"): a chamber 28 m along the line and 13 m across, the track down its
    // middle and a level floor either side to step off onto, 5.2 m high; the adit leaves its wall. Until then the adit
    // left the tunnel's own wall through a window a crouching player could pass, beside a mantrip that filled the bore.
    public const int HaltRings = 7;                 // the chamber reaches this many points (2 m each) either way along the line
    public const float HaltSide = 6.5f, HaltHigh = 5.2f;
    public static float JunctionReach => HaltSide - 0.05f + JunctionDepth;      // from the line's middle to the plate
    // seconds a mantrip waits: at the hall and the cavern's halt longer than at a station, to get off and on (MineDriver)
    public const float DwellStation = 7f, DwellLong = 15f;
    static readonly HashSet<long> cutCells = new HashSet<long>();
    static readonly List<Vector3> lampPlaces = new List<Vector3>();
    const float Step = 2f;

    static string LandFile => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Land", "WinterIsle.mine"));
    static string LineFile => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.mineline"));

    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    static float Hash(int a, int b, int c)
    {
        unchecked
        {
            uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
        }
    }
    static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    // Where the stations go. 'fixedPlaces' are the ones the island wants (the first is the mine tower's); more are
    // added wherever the land is furthest from any station, until there are 'want'. 'ground' is the height grid
    // (NaN off the island); 'allowed' keeps them off the plaza, the lake, the puzzle sites and the pistes.
    // (Apart: no two stations closer; 150 m until release S, whose stations are spaced for rides under 30 s)
    public const float Apart = 120f;
    public static void PlaceStations(IList<Vector2> fixedPlaces, int want, Func<Vector2, float> ground, Func<Vector2, bool> allowed, float x0, float z0, float x1, float z1,
        IList<Vector2> facings = null)
    {
        Stations.Clear(); StationFacing.Clear();
        int asked = 0;
        bool Good(Vector2 p)
        {
            float h = ground(p);
            if (float.IsNaN(h) || h < 3f || !allowed(p)) return false;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f, n = ground(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 10f);
                if (float.IsNaN(n) || Mathf.Abs(n - h) > 4.5f) return false;
            }
            return true;
        }
        foreach (Vector2 place in fixedPlaces)
        {
            // the nearest good ground to where it was asked for
            Vector2 best = place; bool found = false;
            for (float r = 0f; r <= 60f && !found; r += 6f)
                for (int k = 0; k < 12 && !found; k++)
                {
                    float a = k * Mathf.PI / 6f;
                    Vector2 q = place + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (Good(q)) { best = q; found = true; }
                }
            bool apart = true;
            foreach (Vector2 s in Stations) if ((s - best).magnitude < Apart) apart = false;
            Vector2 facing = facings != null && asked < facings.Count ? facings[asked] : Vector2.zero;
            asked++;
            if ((found || Stations.Count == 0) && apart) { Stations.Add(best); StationFacing.Add(facing); }
            else Debug.LogWarning("[BWM] Winter Isle mine: no station near " + F(place.x) + ", " + F(place.y) + (found ? ": the nearest good ground (" + F(best.x) + ", " + F(best.y) + ") is within " + Apart + " m of another station" : ": no good ground within 60 m"));
        }
        while (Stations.Count < want)
        {
            Vector2 best = Vector2.zero; float bestD = 0f;
            for (float z = z0 + 30f; z < z1 - 30f; z += 12f)
                for (float x = x0 + 30f; x < x1 - 30f; x += 12f)
                {
                    var p = new Vector2(x, z);
                    float h = ground(p);
                    if (float.IsNaN(h) || h < 5f || h > 90f) continue;
                    float d = (p - Hub).magnitude * 0.7f;
                    foreach (Vector2 s in Stations) d = Mathf.Min(d, (s - p).magnitude);
                    if (d > bestD && Good(p)) { bestD = d; best = p; }
                }
            if (bestD < 170f) break;
            Stations.Add(best); StationFacing.Add(Vector2.zero);
        }
    }

    // The line: the shortest round through the hall and every station, each leg routed under ground that covers
    // it. 'heightAt' is the finished ground; 'avoid' is ground a tunnel should not pass under near the surface.
    // 'shut' is ground no tunnel may pass under at all; 'ceiling' the highest a tunnel's floor may be at a point (NaN:
    // as the ground allows), which is how the line is taken under the railway wherever it crosses it.
    // 'via' (release S, 2026-11-29): a place the line must pass through, running along 'viaDir' there, straight for 30 m
    // either way: where the Crystal Cavern's way down is to meet it (ChooseJunction then finds it there). Not a station.
    public static void FindRoute(Func<Vector2, float> heightAt, Func<Vector2, bool> avoid, float x0, float z0, float x1, float z1, Func<Vector2, bool> shut = null, Func<Vector2, float> ceiling = null,
        Vector2? via = null, Vector2 viaDir = default)
    {
        // ---- the order: nearest neighbour from the hall, then uncrossed (2-opt). Node 0 is the hall ----
        var nodes = new List<Vector2> { Hub };
        nodes.AddRange(Stations);
        int viaNode = -1;
        if (via.HasValue) { viaNode = nodes.Count; nodes.Add(via.Value); }
        int n = nodes.Count;
        var order = new List<int> { 0 };
        var used = new bool[n];
        used[0] = true;
        while (order.Count < n)
        {
            int last = order[order.Count - 1], best = -1; float bestD = float.MaxValue;
            for (int k = 0; k < n; k++)
                if (!used[k] && (nodes[k] - nodes[last]).magnitude < bestD) { bestD = (nodes[k] - nodes[last]).magnitude; best = k; }
            used[best] = true; order.Add(best);
        }
        for (bool better = true; better;)
        {
            better = false;
            for (int i = 0; i < n - 1; i++)
                for (int j = i + 2; j < n; j++)
                {
                    if (i == 0 && j == n - 1) continue;
                    Vector2 a = nodes[order[i]], b2 = nodes[order[i + 1]], c = nodes[order[j]], d = nodes[order[(j + 1) % n]];
                    if ((a - c).magnitude + (b2 - d).magnitude < (a - b2).magnitude + (c - d).magnitude - 0.01f) { order.Reverse(i + 1, j - i); better = true; }
                }
        }

        // ---- each leg, by the cheapest way over a 6 m grid: low ground costs dear, the sea is shut ----
        const float G = 6f;
        int gx = Mathf.CeilToInt((x1 - x0) / G) + 1, gz = Mathf.CeilToInt((z1 - z0) / G) + 1;
        var gh = new float[gx * gz];
        var bad = new bool[gx * gz];
        for (int k = 0; k < gh.Length; k++)
        {
            var p = new Vector2(x0 + (k % gx) * G, z0 + (k / gx) * G);
            gh[k] = heightAt(p);
            bad[k] = !float.IsNaN(gh[k]) && avoid(p);
        }
        // The lowest ground over each cell and its eight neighbours (the sea counting as 0): a tunnel's cover is the lowest
        // ground across its width, and on a 6 m grid a line along a cliff's brink saw only the ground inland of it
        var ghMin = new float[gx * gz];
        for (int k = 0; k < gh.Length; k++)
        {
            int ci = k % gx, cj = k / gx;
            float least = float.MaxValue;
            for (int oj = -1; oj <= 1; oj++)
                for (int oi = -1; oi <= 1; oi++)
                {
                    int ni = ci + oi, nj = cj + oj;
                    if (ni < 0 || nj < 0 || ni >= gx || nj >= gz) continue;
                    float v = gh[nj * gx + ni];
                    least = Mathf.Min(least, float.IsNaN(v) ? 0f : v);
                }
            ghMin[k] = least;
        }
        var closed = new bool[gx * gz];
        // Ground within 12 m of a leg already routed: later legs keep off it. Where the next station lies back the way
        // the line came, the leg out of a station turned round beyond Loop and ran back along the leg in, 2 to 5 m from
        // it and at nearly its level: at three places one tunnel's wall and floor stood in the other's bore, and a
        // mantrip's rider drove through a slab of stone (the recording of 2026-11-28, at -963, -2238).
        var taken = new bool[gx * gz];
        var byStation = new bool[gx * gz];      // within 28 m of any station: no other leg comes this near
        for (int k = 0; k < gh.Length; k++)
        {
            if (float.IsNaN(gh[k])) continue;
            var p = new Vector2(x0 + (k % gx) * G, z0 + (k / gx) * G);
            closed[k] = shut != null && shut(p);
            foreach (Vector2 s in Stations) if ((s - p).sqrMagnitude < 28f * 28f) { byStation[k] = true; break; }
        }
        int CellOf(Vector2 p) => Mathf.Clamp(Mathf.RoundToInt((p.y - z0) / G), 0, gz - 1) * gx + Mathf.Clamp(Mathf.RoundToInt((p.x - x0) / G), 0, gx - 1);
        Vector2 PlaceOf(int k) => new Vector2(x0 + (k % gx) * G, z0 + (k / gx) * G);
        var cost = new float[gx * gz];
        var from = new int[gx * gz];
        int[] di = { 1, -1, 0, 0, 1, 1, -1, -1 }, dj = { 0, 0, 1, -1, 1, -1, 1, -1 };
        // A leg leaves its station straight on and comes into the next one straight on: the ground behind each end
        // (within Loop of the station, and not ahead of where the leg starts or ends) costs dear, and so does coming
        // near any other station. Until 2026-11-24 a leg could turn straight back: at the station by the bridge the
        // line reversed within 4 m and the returning tunnel's shed stood on the station's own track.
        const float Loop = 34f;
        List<Vector2> Leg(Vector2 start, Vector2 end, Vector2 startStation, Vector2 startDir, Vector2 endStation, Vector2 endDir)
        {
            bool hasStart = !float.IsNaN(startStation.x), hasEnd = !float.IsNaN(endStation.x);
            int s = CellOf(start), e = CellOf(end);
            // The floor the grade holds the line at near each end: a station's floor is its ground, the hall's is Floor,
            // and the floor falls no faster than Grade from either. Where the ground under a cell is lower than that, the
            // tunnel there is a shed on a bank the build heaps up: across an inlet beside the west cliff's station, 125 m
            // from it, the floor stood at 30 m over ground at 5 to 11 m and the bank was 25 m high (2026-11-28). Such
            // ground costs by how far it falls short, so the line keeps to high ground until it may go down.
            float startFloor = hasStart ? gh[CellOf(startStation)] : Floor, endFloor = hasEnd ? gh[CellOf(endStation)] : Floor;
            // (the via is under ground: the line's floor there is whatever the grade from the stops either side makes it)
            if (via.HasValue && hasStart && (startStation - via.Value).sqrMagnitude < 1f) startFloor = LowestFloor;
            if (via.HasValue && hasEnd && (endStation - via.Value).sqrMagnitude < 1f) endFloor = LowestFloor;
            if (float.IsNaN(startFloor)) startFloor = Floor;
            if (float.IsNaN(endFloor)) endFloor = Floor;
            for (int k = 0; k < cost.Length; k++) { cost[k] = float.MaxValue; from[k] = -1; }
            var open = new SortedSet<(float cost, int cell)> { (0f, s) };
            cost[s] = 0f;
            while (open.Count > 0)
            {
                var top = open.Min; open.Remove(top);
                if (top.cell == e) break;
                if (top.cost > cost[top.cell]) continue;
                int ci = top.cell % gx, cj = top.cell / gx;
                for (int k = 0; k < 8; k++)
                {
                    int ni = ci + di[k], nj = cj + dj[k];
                    if (ni < 0 || nj < 0 || ni >= gx || nj >= gz) continue;
                    int nk = nj * gx + ni;
                    float h = gh[nk];
                    if (float.IsNaN(h) || h < 2.6f) continue;
                    Vector2 q = PlaceOf(nk);
                    bool nearEnd = (q - start).magnitude < 40f || (q - end).magnitude < 40f;
                    if (closed[nk] && (q - start).magnitude > 24f && (q - end).magnitude > 24f) continue;
                    float weight = 1f + (nearEnd ? 0f : (h < LowestFloor + Cover + Crown ? 14f : 0f) + (bad[nk] ? 40f : 0f));
                    bool ownStart = hasStart && (q - startStation).sqrMagnitude < Loop * Loop, ownEnd = hasEnd && (q - endStation).sqrMagnitude < Loop * Loop;
                    if (ownStart && Vector2.Dot(q - startStation, startDir) < 9f) weight += 200f;
                    if (ownEnd && Vector2.Dot(q - endStation, endDir) > -9f) weight += 200f;
                    if (byStation[nk] && !ownStart && !ownEnd) weight += 200f;
                    // ...and the ground ahead of a station (80 m out) is the next leg's, the ground behind it the last leg's: a leg
                    // into the mine tower's station swung round in front of it, 37 m out, before coming in from behind, and the
                    // leg out ran through it at the same level (2026-11-28, -1091, -1302; another round the station at -869, -2249)
                    if (hasEnd && (q - endStation).sqrMagnitude < 80f * 80f && Vector2.Dot(q - endStation, endDir) > 9f) weight += 200f;
                    if (hasStart && (q - startStation).sqrMagnitude < 80f * 80f && Vector2.Dot(q - startStation, startDir) < -9f) weight += 200f;
                    if (taken[nk] && (q - start).sqrMagnitude > 30f * 30f && (q - end).sqrMagnitude > 30f * 30f) weight += 160f;
                    float held = Mathf.Max(LowestFloor, Mathf.Max(startFloor - Grade * (q - start).magnitude, endFloor - Grade * (q - end).magnitude));
                    float shortfall = held - ghMin[nk] - 1f;
                    if (shortfall > 0f) weight += BankCost * shortfall;
                    float c2 = top.cost + (k < 4 ? 1f : 1.41421f) * weight;
                    if (c2 < cost[nk]) { cost[nk] = c2; from[nk] = top.cell; open.Add((c2, nk)); }
                }
            }
            var cells = new List<Vector2>();
            if (from[e] < 0 && e != s) return new List<Vector2> { start, end };      // no way found: a straight line, and the build will say so
            for (int k = e; k >= 0; k = from[k])
            {
                cells.Add(PlaceOf(k));
                int ti = k % gx, tj = k / gx;
                for (int oj = -2; oj <= 2; oj++)
                    for (int oi = -2; oi <= 2; oi++)
                        if (ti + oi >= 0 && tj + oj >= 0 && ti + oi < gx && tj + oj < gz) taken[(tj + oj) * gx + ti + oi] = true;
            }
            cells.Reverse();
            var path = new List<Vector2> { start };
            for (int k = 4; k < cells.Count - 4; k += 4) path.Add(cells[k]);      // every 24 m, so the smoothing has room
            path.Add(end);
            return path;
        }

        // ---- the round as points: station, leg, station ... with the hall's ring where node 0 comes ----
        var round = new List<Vector2>();
        var stopPlaces = new List<Vector2>();
        Vector2 MouthOf(Vector2 towards) => Hub + (towards - Hub).normalized * (HallRadius + 8f);
        // the way the line runs through a station (from the node before to the node after), or through the via its given way
        Vector2 Through(int node, int before, int after)
        {
            Vector2 d = (nodes[after] - nodes[before]).normalized;
            Vector2 v = node == viaNode ? viaDir.normalized : node >= 1 && node - 1 < StationFacing.Count ? StationFacing[node - 1].normalized : Vector2.zero;
            if (v.sqrMagnitude < 0.5f) return d;
            return Vector2.Dot(v, d) < 0f ? -v : v;
        }
        float Reach(int node) => node == viaNode ? 30f : 11f;
        for (int i = 0; i < n; i++)
        {
            int here = order[i], next = order[(i + 1) % n], prev = order[(i + n - 1) % n];
            if (here == 0)
            {
                // in by the mouth facing the last station, anticlockwise round the pillar, out by the mouth facing the next
                float aIn = Mathf.Atan2(nodes[prev].y - Hub.y, nodes[prev].x - Hub.x), aOut = Mathf.Atan2(nodes[next].y - Hub.y, nodes[next].x - Hub.x);
                while (aOut < aIn + 1.2f) aOut += 2f * Mathf.PI;
                round.Add(Hub + new Vector2(Mathf.Cos(aIn), Mathf.Sin(aIn)) * 19f);
                int steps = Mathf.CeilToInt((aOut - aIn - 0.9f) / 0.2f);
                for (int k = 0; k <= steps; k++)
                {
                    float a = Mathf.Lerp(aIn + 0.45f, aOut - 0.45f, (float)k / steps);
                    round.Add(Hub + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * RingRadius);
                }
                float aMid = (aIn + aOut) / 2f;
                stopPlaces.Add(Hub + new Vector2(Mathf.Cos(aMid), Mathf.Sin(aMid)) * RingRadius);
                round.Add(Hub + new Vector2(Mathf.Cos(aOut), Mathf.Sin(aOut)) * 19f);
            }
            else
            {
                // straight through the station: a point either side of it on the line from the last node to the next
                // (through the via, 30 m either side along its own way: not a stop)
                Vector2 through = Through(here, prev, next);
                round.Add(nodes[here] - through * Reach(here));
                round.Add(nodes[here]);
                round.Add(nodes[here] + through * Reach(here));
                if (here != viaNode) stopPlaces.Add(nodes[here]);
            }
            int after = order[(i + 2) % n];
            Vector2 legStart = here == 0 ? MouthOf(nodes[next]) : nodes[here] + Through(here, prev, next) * Reach(here);
            Vector2 legEnd = next == 0 ? MouthOf(nodes[here]) : nodes[next] - Through(next, here, after) * Reach(next);
            var none = new Vector2(float.NaN, float.NaN);
            List<Vector2> leg = Leg(legStart, legEnd,
                here == 0 ? none : nodes[here], here == 0 ? Vector2.zero : Through(here, prev, next),
                next == 0 ? none : nodes[next], next == 0 ? Vector2.zero : Through(next, here, after));
            if (here == 0) round.Add(legStart);
            for (int k = 1; k + 1 < leg.Count; k++) round.Add(leg[k]);
            if (next == 0) round.Add(legEnd);
        }
        for (int pass = 0; pass < 3; pass++)
        {
            var smooth = new List<Vector2>();
            for (int k = 0; k < round.Count; k++)
            {
                Vector2 p = round[k], q = round[(k + 1) % round.Count];
                smooth.Add(Vector2.Lerp(p, q, 0.25f));
                smooth.Add(Vector2.Lerp(p, q, 0.75f));
            }
            round = smooth;
        }
        // ...every two metres
        var flat = new List<Vector2>();
        float carry = 0f;
        for (int k = 0; k < round.Count; k++)
        {
            Vector2 p = round[k], q = round[(k + 1) % round.Count];
            float length = (q - p).magnitude;
            for (; carry < length; carry += Step) flat.Add(Vector2.Lerp(p, q, carry / Mathf.Max(length, 0.001f)));
            carry -= length;
        }
        int count = flat.Count;
        stops.Clear();
        foreach (Vector2 place in stopPlaces)
        {
            int best = 0; float bestD = float.MaxValue;
            for (int k = 0; k < count; k++) { float d = (flat[k] - place).sqrMagnitude; if (d < bestD) { bestD = d; best = k; } }
            stops.Add(best);
        }

        // ---- what each point is, and the floor's height: the hall's level in the hall, the ground at a station,
        //      otherwise as far under the ground as covers the tunnel, never steeper than Grade ----
        var kind = new int[count];
        var right = new Vector2[count];
        var surface = new float[count];      // the lowest ground over the tunnel's width
        var floor = new float[count];
        var held = new bool[count];
        for (int k = 0; k < count; k++)
        {
            Vector2 t = (flat[(k + 1) % count] - flat[(k + count - 1) % count]).normalized;
            right[k] = new Vector2(t.y, -t.x);
            kind[k] = (flat[k] - Hub).magnitude < HallRadius - 0.6f ? 2 : 1;
            float low = float.MaxValue;
            for (int side = -1; side <= 1; side++)
            {
                float h = heightAt(flat[k] + right[k] * (side * 2.2f));
                low = Mathf.Min(low, float.IsNaN(h) ? 0f : h);
            }
            surface[k] = low;
        }
        for (int s = 0; s < stops.Count; s++)
        {
            if (kind[stops[s]] == 2) continue;
            for (int o = -4; o <= 4; o++) kind[(stops[s] + o + count) % count] = 0;
        }
        for (int k = 0; k < count; k++)
        {
            held[k] = kind[k] != 1;
            float centre = heightAt(flat[k]);
            floor[k] = kind[k] == 2 ? Floor : kind[k] == 0 ? (float.IsNaN(centre) ? surface[k] : centre) + 0.02f : Mathf.Max(LowestFloor, surface[k] - Cover);
        }
        // ...and no higher than the ceiling (under the railway); the passes below then ramp the floor down to it
        var cap = new float[count];
        int capped = 0;
        for (int k = 0; k < count; k++)
        {
            cap[k] = float.NaN;
            if (ceiling == null || kind[k] != 1) continue;
            float limit = ceiling(flat[k]);
            if (float.IsNaN(limit)) continue;
            cap[k] = Mathf.Max(LowestFloor, limit);
            if (floor[k] > cap[k]) { floor[k] = cap[k]; capped++; }
        }
        float rise = Grade * Step;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int k = 0; k < count * 2; k++) { int i = k % count, before = (i + count - 1) % count; if (!held[i]) floor[i] = Mathf.Min(floor[i], floor[before] + rise); }
            for (int k = count * 2 - 1; k >= 0; k--) { int i = k % count, behind = (i + 1) % count; if (!held[i]) floor[i] = Mathf.Min(floor[i], floor[behind] + rise); }
        }
        for (int pass = 0; pass < 2; pass++)      // ...and up to meet a station or the hall
        {
            for (int k = 0; k < count * 2; k++) { int i = k % count, before = (i + count - 1) % count; if (!held[i]) floor[i] = Mathf.Max(floor[i], floor[before] - rise); }
            for (int k = count * 2 - 1; k >= 0; k--) { int i = k % count, behind = (i + 1) % count; if (!held[i]) floor[i] = Mathf.Max(floor[i], floor[behind] - rise); }
        }
        for (int pass = 0; pass < 3; pass++)      // round the corners of the ramps
        {
            var eased = (float[])floor.Clone();
            for (int k = 0; k < count; k++)
                if (!held[k]) eased[k] = (floor[(k + count - 1) % count] + floor[k] * 2f + floor[(k + 1) % count]) / 4f;
            floor = eased;
        }
        for (int k = 0; k < count; k++) if (!float.IsNaN(cap[k]) && floor[k] > cap[k]) floor[k] = cap[k];      // (the easing may not lift it back)
        if (ceiling != null) Debug.Log("[BWM] Winter Isle mine: the floor taken down under the railway at " + capped + " points of the line");

        line.Clear(); lineRight.Clear(); lineKind.Clear(); lineCut.Clear(); cutCells.Clear();
        for (int k = 0; k < count; k++)
        {
            line.Add(new Vector3(flat[k].x, floor[k], flat[k].y));
            lineRight.Add(right[k]);
            lineKind.Add(kind[k]);
            bool cut = kind[k] == 1 && surface[k] < floor[k] + Crown + 1.1f;
            lineCut.Add(cut);
        }
        // the ground is left out over the cuts, and a little way past each end of one
        for (int k = 0; k < count; k++)
        {
            bool near = false;
            for (int o = -1; o <= 1; o++) if (lineCut[(k + o + count) % count]) near = true;
            if (!near) continue;
            Vector2 t = new Vector2(-right[k].y, right[k].x);
            for (float along = -1f; along <= 1.01f; along += 0.5f)
                for (float lateral = -2.4f; lateral <= 2.41f; lateral += 0.4f)
                    cutCells.Add(CutKey(flat[k] + t * along + right[k] * lateral));
        }
        // the tower: beside the first station's track, on the side with the more level ground
        {
            int at = stops[StopOfStation(0, stopPlaces)];
            Vector2 here = new Vector2(line[at].x, line[at].z);
            float onRight = heightAt(here + lineRight[at] * 8f), onLeft = heightAt(here - lineRight[at] * 8f);
            float sign = Mathf.Abs(onRight - line[at].y) <= Mathf.Abs(onLeft - line[at].y) ? 1f : -1f;
            Tower = here + lineRight[at] * (sign * 8f);
            TowerFacing = -lineRight[at] * sign;
        }
        ChooseJunction();
        LegTimes();
    }

    // The ride from each stop to the next (stations, the hall, the cavern's halt) as MineDriver will run it; the build fails
    // if any takes longer than LongestRide. Sets Trips from the round's time.
    static void LegTimes()
    {
        int count = line.Count;
        var all = new List<int>(stops);
        if (Junction >= 0 && !all.Contains(Junction)) all.Add(Junction);
        all.Sort();
        var along = new float[count + 1];
        for (int k = 0; k < count; k++) along[k + 1] = along[k] + (line[(k + 1) % count] - line[k]).magnitude;
        float total = along[count];
        float SpeedAt(float mid)
        {
            float toStop = float.MaxValue;
            foreach (int s in all) { float d = Mathf.Abs(mid - along[s]); toStop = Mathf.Min(toStop, Mathf.Min(d, total - d)); }
            return Mathf.Lerp(StopSpeed, LineSpeed, Smooth(toStop / Ease));
        }
        var report = new StringBuilder();
        float lap = 0f, worst = 0f;
        string worstAt = "";
        for (int s = 0; s < all.Count; s++)
        {
            int from = all[s], to = all[(s + 1) % all.Count];
            float time = 0f, metres = 0f;
            for (int k = from; k != to; k = (k + 1) % count)
            {
                float a = along[k], seg = along[k + 1] - along[k];
                time += seg / SpeedAt(a + seg * 0.5f);
                metres += seg;
            }
            lap += time + (from == Junction || lineKind[from] == 2 ? DwellLong : DwellStation);
            string Name(int p) => p == Junction ? "the cavern's halt" : lineKind[p] == 2 ? "the hall" : "the station at " + F(line[p].x) + ", " + F(line[p].z);
            report.Append(s > 0 ? "; " : "").Append(Name(from)).Append(" to ").Append(Name(to)).Append(' ').Append(metres.ToString("0")).Append(" m ").Append(time.ToString("0.0")).Append(" s");
            if (time > worst) { worst = time; worstAt = Name(from) + " to " + Name(to); }
        }
        Trips = Mathf.Max(4, Mathf.RoundToInt(lap / TripGap));
        Debug.Log("[BWM] Winter Isle mine: " + all.Count + " stops, a round of " + total.ToString("0") + " m in " + lap.ToString("0") + " s with the waits; " + Trips + " mantrips; legs: " + report);
        {
            // the line as routed (x y z kind stop), for tools/mine/legplot.py, whether or not the build goes on
            var dump = new StringBuilder("# the mine's line as routed by the island's last build: x floor z kind stop (1 a station or the hall, 2 the cavern's halt)\n");
            for (int k = 0; k < count; k++) dump.Append(F(line[k].x)).Append(' ').Append(F(line[k].y)).Append(' ').Append(F(line[k].z)).Append(' ').Append(lineKind[k]).Append(' ').Append(stops.Contains(k) ? 1 : k == Junction ? 2 : 0).Append('\n');
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "logs", "mine-route.txt")), dump.ToString());
        }
        if (worst > LongestRide)
            throw new Exception("Winter Isle mine: the ride from " + worstAt + " takes " + worst.ToString("0.0") + " s, over " + LongestRide.ToString("0") + " s (see the legs in the log)");
    }
    // The straight tunnel nearest the cave's way down (CrystalCavernPuzzle.MineTarget), clear of stations, sheds and bends
    // for 28 m each way; the adit leaves it on the side away from the chamber
    static void ChooseJunction()
    {
        Junction = -1;
        int count = line.Count;
        Vector3 target = CrystalCavernPuzzle.MineTarget;
        float best = float.MaxValue;
        for (int k = 0; k < count; k++)
        {
            bool fits = true;
            for (int o = -14; o <= 14 && fits; o++) { int i = (k + o + count) % count; if (lineKind[i] != 1 || lineCut[i]) fits = false; }
            if (!fits || Vector2.Dot(lineRight[(k + count - 6) % count], lineRight[(k + 6) % count]) < 0.995f) continue;
            float dx = line[k].x - target.x, dz = line[k].z - target.z, d = dx * dx + dz * dz;
            if (d < best) { best = d; Junction = k; }
        }
        if (Junction < 0 || best > 30f * 30f)
            throw new Exception("Winter Isle mine: no straight tunnel within 30 m of the Crystal Cavern's way down (" + (Junction < 0 ? "none at all" : Mathf.Sqrt(best).ToString("0.0", CultureInfo.InvariantCulture) + " m") + ")");
        Vector2 at = new Vector2(line[Junction].x, line[Junction].z), r = lineRight[Junction];
        JunctionSide = Vector2.Dot(CrystalCavernPuzzle.Centre - at, r) > 0f ? -1 : 1;
        JunctionInto = new Vector3(r.x, 0f, r.y) * JunctionSide;
        JunctionPlate = line[Junction] + JunctionInto * JunctionReach;
        Debug.Log("[BWM] Winter Isle mine: the Crystal Cavern's way down meets the line at point " + Junction + " (" + F(line[Junction].x) + ", " + F(line[Junction].y) + ", " + F(line[Junction].z)
            + "), " + F(Mathf.Sqrt(best)) + " m from where it was wanted; the mantrips halt there");
    }

    static int StopOfStation(int station, List<Vector2> stopPlaces)
    {
        int best = 0; float bestD = float.MaxValue;
        for (int k = 0; k < stopPlaces.Count; k++) { float d = (stopPlaces[k] - Stations[station]).sqrMagnitude; if (d < bestD) { bestD = d; best = k; } }
        return best;
    }

    // Ground the island keeps clear of trees and rocks: over the sheds and at the stations (place, radius)
    public static IEnumerable<(Vector2 at, float radius)> KeptClear()
    {
        for (int k = 0; k < line.Count; k += 2)
            if (lineCut[k] || lineKind[k] == 0) yield return (new Vector2(line[k].x, line[k].z), lineKind[k] == 0 ? 5.5f : 3.2f);
    }
    // The open stretch of track at every station: the line's points in the open air (y is the floor, 0.17 m under the rail)
    public static IEnumerable<Vector3> StationTrack()
    {
        for (int k = 0; k < line.Count; k++) if (lineKind[k] == 0) yield return line[k];
    }
    // Where the tunnel runs in a shed, and the height of the shed's roof: the island heaps its ground over each one
    // (a low bank of snow, not a grey strip of roof across the forest)
    public static IEnumerable<(Vector2 at, float roof)> ShedRoofs()
    {
        for (int k = 0; k < line.Count; k++)
        {
            bool near = false;
            for (int o = -1; o <= 1; o++) if (lineCut[(k + o + line.Count) % line.Count]) near = true;
            if (near) yield return (new Vector2(line[k].x, line[k].z), line[k].y + Crown + 0.55f);
        }
    }

    static long CutKey(Vector2 p) => ((long)Mathf.FloorToInt(p.x / 1.5f) << 32) ^ (uint)Mathf.FloorToInt(p.y / 1.5f);
    // Where two parts of the line (not neighbours along it) come within 5.5 m of each other in plan with their floors
    // less than 2.6 m apart: one bore would stand in the other. There should be none.
    public static int SelfCrossings(out string where)
    {
        where = "";
        int n = line.Count, found = 0;
        var grid = new Dictionary<long, List<int>>();
        for (int i = 0; i < n; i++)
        {
            if (lineKind[i] == 2) continue;
            long key = ((long)Mathf.FloorToInt(line[i].x / 6f) << 32) ^ (uint)Mathf.FloorToInt(line[i].z / 6f);
            if (!grid.TryGetValue(key, out List<int> list)) grid[key] = list = new List<int>();
            list.Add(i);
        }
        var seen = new HashSet<long>();
        for (int i = 0; i < n; i++)
        {
            if (lineKind[i] == 2) continue;
            int cx = Mathf.FloorToInt(line[i].x / 6f), cz = Mathf.FloorToInt(line[i].z / 6f);
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (!grid.TryGetValue(((long)(cx + dx) << 32) ^ (uint)(cz + dz), out List<int> list)) continue;
                    foreach (int j in list)
                    {
                        int gap = Mathf.Min(Mathf.Abs(i - j), n - Mathf.Abs(i - j));
                        if (gap <= 24 || j < i) continue;
                        float px = line[i].x - line[j].x, pz = line[i].z - line[j].z;
                        if (px * px + pz * pz > 5.5f * 5.5f || Mathf.Abs(line[i].y - line[j].y) > 2.6f) continue;
                        long pair = ((long)(i / 30) << 32) ^ (uint)(j / 30);
                        if (!seen.Add(pair)) continue;
                        found++;
                        if (found <= 6) where += (where.Length > 0 ? "; " : "") + Sdk.F(line[i].x) + ", " + Sdk.F(line[i].z);
                    }
                }
        }
        return found;
    }
    // How far p is from the nearest point of the line (for whoever stands a building somewhere: a shed is 3.4 m to a side)
    public static float LineDistance(Vector2 p)
    {
        float least = float.MaxValue;
        foreach (Vector3 q in line) least = Mathf.Min(least, (new Vector2(q.x, q.z) - p).magnitude);
        return least;
    }
    // Whether the island's ground is left out at p: where it would stand inside a shed's bore (MarkCuts)
    // (...or in the Crystal Cavern's mouth: every place that asks about the mine's cuts wants that one too)
    public static bool InCut(Vector2 p) => groundCuts.Contains(CutKey(p)) || CrystalCavernPuzzle.InCut(p);
    // ...the mine's own (not the cavern's): the ground over a shed's bore
    public static bool InShedCut(Vector2 p) => groundCuts.Contains(CutKey(p));
    // the line's floor nearest a point (in plan)
    public static float FloorNear(Vector2 p)
    {
        float best = float.MaxValue, y = 0f;
        foreach (Vector3 q in line) { float dx = q.x - p.x, dz = q.z - p.y, d = dx * dx + dz * dz; if (d < best) { best = d; y = q.y; } }
        return y;
    }
    // the middles of the cells left out (for keeping the dressing off the holes)
    public static IEnumerable<Vector2> CutCells()
    {
        foreach (long k in groundCuts) yield return new Vector2(((int)(k >> 32) + 0.5f) * 1.5f, ((int)(uint)k + 0.5f) * 1.5f);
    }
    // Whether p lies in front of a station's tunnel mouth (within 16 m of it, on the open track's side of its wall, less
    // a metre): the island heaps its banks over the sheds right up to the mouth's wall, but never out over the open track
    static List<(Vector2 at, Vector2 outwards, float floor, bool shed)> stationMouths;
    public static bool InFrontOfMouth(Vector2 p)
    {
        foreach (var (m, o, _, _) in StationMouths())
            if ((p - m).sqrMagnitude < 16f * 16f && Vector2.Dot(p - m, o) > -1.5f) return true;      // (the apron runs 1.5 m in)
        return false;
    }
    // Each station's tunnel mouth: its first tunnel point (in plan), the level way out of the tunnel, the floor's height,
    // and whether a shed starts there (its first points are cut and roofed: the apron may run in behind the wall)
    public static List<(Vector2 at, Vector2 outwards, float floor, bool shed)> StationMouths()
    {
        if (stationMouths == null)
        {
            stationMouths = new List<(Vector2, Vector2, float, bool)>();
            int count = line.Count;
            for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                if ((lineKind[i] == 0) == (lineKind[j] == 0) || lineKind[i] == 2 || lineKind[j] == 2) continue;
                int inner = lineKind[i] == 0 ? j : i, step = lineKind[i] == 0 ? 1 : -1;
                Vector3 inside = line[inner], outside = lineKind[i] == 0 ? line[i] : line[j];
                bool shed = lineCut[inner] || lineCut[(inner + step + count) % count];
                stationMouths.Add((new Vector2(inside.x, inside.z), new Vector2(outside.x - inside.x, outside.z - inside.z).normalized, inside.y, shed));
            }
        }
        return stationMouths;
    }
    // Whether a point is in the bore or on the open track: within 1.7 m of the line's middle (not in the hall), from
    // just under its floor to its roof. For what the island lays on the ground (the scatter).
    static Dictionary<long, List<int>> boreGrid;
    public static bool InBore(Vector3 p, float radius = 1.7f, float below = 0.4f)
    {
        if (boreGrid == null)
        {
            boreGrid = new Dictionary<long, List<int>>();
            for (int i = 0; i < line.Count; i++)
            {
                if (lineKind[i] == 2) continue;
                long key = ((long)Mathf.FloorToInt(line[i].x / 8f) << 32) ^ (uint)Mathf.FloorToInt(line[i].z / 8f);
                if (!boreGrid.TryGetValue(key, out List<int> list)) boreGrid[key] = list = new List<int>();
                list.Add(i);
            }
        }
        int cx = Mathf.FloorToInt(p.x / 8f), cz = Mathf.FloorToInt(p.z / 8f);
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                if (!boreGrid.TryGetValue(((long)(cx + dx) << 32) ^ (uint)(cz + dz), out List<int> list)) continue;
                foreach (int i in list)
                {
                    Vector3 q = line[i];
                    float ax = q.x - p.x, az = q.z - p.z;
                    if (ax * ax + az * az < radius * radius && p.y > q.y - below && p.y < q.y + Crown + 0.55f) return true;
                }
            }
        return false;
    }
    static readonly HashSet<long> groundCuts = new HashSet<long>();

    // The mine cut through the ground. The ground is heaped over the sheds (ShedRoofs), but not within 6.5 m of a
    // station's open track, and a heap's sides slope: so for the first metres inside every tunnel mouth, and here and
    // there along a shed, the island's ground stood inside the bore. A rider saw a mound of snow filling the mouth
    // they were about to go through, and drove through it (the user, 2026-11-28: "another instance of the mine being
    // blocked by geometry"). Wherever the finished ground would lie between a shed's floor and its roof's top, across
    // the bore and a little past its walls, the ground is left out there (1.5 m cells, as the ground's fine mesh is):
    // the stone shed, 6.6 m wide, stands in the opening. Call once the ground is final and before its mesh is made.
    public static void MarkCuts(Func<Vector2, float> heightAt)
    {
        groundCuts.Clear(); boreGrid = null;
        int count = line.Count, rows = 0, bare = 0;
        for (int i = 0; i < count; i++)
        {
            int j = (i + 1) % count;
            if (lineKind[i] != 1 && lineKind[j] != 1) continue;
            // (nothing on the stretch from the open track to the mouth: those rows lay in front of the mouth's wall, where
            // nothing covers a cut; the island heaps its bank behind the wall and the station's flat lies in front)
            if (lineKind[i] == 0 || lineKind[j] == 0)
            {
                // ...but the tube and its wall begin at the open point, so the stretch from it to the first tunnel point is
                // inside the tunnel: the ground left there ran from the floor up into the lining as a white wedge inside
                // two station mouths (-851, -924 and -889, -1067; the sweep of 2026-12-11). Its cells are left out where the
                // ground stands in the bore, from 1.1 m behind the wall's face (a 1.5 m cell reaches 1.06 m from its middle,
                // so none of them shows in front of the wall).
                if (lineKind[i] == 1 || lineKind[j] == 1)
                {
                    Vector3 face = lineKind[i] == 0 ? line[i] : line[j], deep = lineKind[i] == 0 ? line[j] : line[i];
                    Vector2 f2 = new Vector2(face.x, face.z), d2 = new Vector2(deep.x, deep.z);
                    float len = (d2 - f2).magnitude;
                    if (len < 0.01f) continue;
                    Vector2 into = (d2 - f2) / len, across = new Vector2(into.y, -into.x);
                    for (float cx = Mathf.Floor((Mathf.Min(f2.x, d2.x) - 3f) / 1.5f) * 1.5f; cx <= Mathf.Max(f2.x, d2.x) + 3f; cx += 1.5f)
                        for (float cz = Mathf.Floor((Mathf.Min(f2.y, d2.y) - 3f) / 1.5f) * 1.5f; cz <= Mathf.Max(f2.y, d2.y) + 3f; cz += 1.5f)
                        {
                            Vector2 c = new Vector2(cx + 0.75f, cz + 0.75f);
                            float al = Vector2.Dot(c - f2, into), ac = Mathf.Abs(Vector2.Dot(c - f2, across));
                            if (al < 1.1f || al > len + 0.75f || ac > 2.2f) continue;
                            float g = heightAt(c);
                            if (!float.IsNaN(g) && g > face.y - 0.6f && g < face.y + Crown + 0.6f) { groundCuts.Add(CutKey(c)); rows++; }
                        }
                }
                continue;
            }
            bool shed = false;
            for (int o = -1; o <= 2; o++) if (lineCut[(i + o + count) % count]) shed = true;
            // (every 0.35 m: at 0.7 m a ground that rises steeply from a mouth's apron to the hill passed into the bore
            // between two samples, at -1760, -2394)
            for (float u = 0f; u < 0.99f; u += 0.17f)
            {
                Vector3 at = Vector3.Lerp(line[i], line[j], u);
                Vector2 flat = new Vector2(at.x, at.z);
                // (in the bore's height at a sample, or above it at one sample and below it at the next: a bank's 58
                // degree face fell through the whole height between two samples, and a sheet of ground stood in the
                // shed at -2857, -2339 where the line runs along a cliff's edge)
                bool inside = false;
                float before = float.NaN;
                // (on the stretch from a station's open track into its mouth the band starts just over the floor: the
                // station's flat lies 2 cm under it, and taking it for ground in the bore cut a hole in front of the mouth's
                // wall down to the void under the island, a player's F8 mark at -1084, -1268)
                bool mouth = lineKind[(i - 1 + count) % count] == 0 || lineKind[i] == 0 || lineKind[j] == 0 || lineKind[(j + 1) % count] == 0;      // (and its first metres inside: the apron lies there at the floor)
                for (float lateral = -1.9f; lateral <= 1.91f; lateral += 0.475f)
                {
                    float g = heightAt(flat + lineRight[i] * lateral);
                    if (float.IsNaN(g)) { before = float.NaN; continue; }
                    float low = at.y + (mouth ? 0.15f : -0.6f), high = at.y + Crown + 0.6f;
                    if (g > low && g < high) inside = true;
                    if (!float.IsNaN(before) && ((before >= high && g <= low) || (before <= low && g >= high))) inside = true;
                    before = g;
                }
                if (!inside) continue;
                if (!shed) { bare++; continue; }
                rows++;
                for (float lateral = -2.2f; lateral <= 2.21f; lateral += 0.55f) groundCuts.Add(CutKey(flat + lineRight[i] * lateral));
            }
        }
        Debug.Log("[BWM] Winter Isle mine: the ground left out where it stood inside a shed's bore: " + rows + " rows across the line, " + groundCuts.Count
            + " cells; " + bare + " rows where it stands in the bore with no shed to cover a cut (left alone)");
    }

    public static void Save()
    {
        var landLines = new List<string> { F(Tower.x) + " " + F(Tower.y) + " " + F(TowerFacing.x) + " " + F(TowerFacing.y) };
        if (Junction >= 0)      // the Crystal Cavern's build reads where its way down meets the line (LoadJunction)
            landLines.Add("J " + Junction + " " + F(JunctionPlate.x) + " " + F(JunctionPlate.y) + " " + F(JunctionPlate.z) + " " + F(JunctionInto.x) + " " + F(JunctionInto.z));
        File.WriteAllLines(LandFile, landLines);
        var text = new StringBuilder("# the line: x y z kind(0 open, 1 tunnel, 2 hall) stop; lamps: L x y z\n");
        foreach (Vector3 lamp in lampPlaces) text.Append("L ").Append(F(lamp.x)).Append(' ').Append(F(lamp.y)).Append(' ').Append(F(lamp.z)).Append('\n');
        for (int k = 0; k < line.Count; k++)
            text.Append(F(line[k].x)).Append(' ').Append(F(line[k].y + 0.17f)).Append(' ').Append(F(line[k].z)).Append(' ').Append(lineKind[k]).Append(' ').Append(stops.Contains(k) ? 1 : k == Junction ? 2 : 0).Append('\n');
        Directory.CreateDirectory(Path.GetDirectoryName(LineFile));
        File.WriteAllText(LineFile, text.ToString());
    }

    // For the other packs' builds (The Tree): where the island's last build put the mine tower
    public static bool Load()
    {
        if (!File.Exists(LandFile)) return false;
        string[] parts = File.ReadAllLines(LandFile)[0].Split(' ');
        if (parts.Length < 4) return false;
        Tower = new Vector2(float.Parse(parts[0], CultureInfo.InvariantCulture), float.Parse(parts[1], CultureInfo.InvariantCulture));
        TowerFacing = new Vector2(float.Parse(parts[2], CultureInfo.InvariantCulture), float.Parse(parts[3], CultureInfo.InvariantCulture));
        return true;
    }

    // For the Crystal Cavern's build: where the island's last build put the junction (the plate's floor, the way into the cave)
    public static bool LoadJunction()
    {
        Junction = -1;
        if (!File.Exists(LandFile)) return false;
        foreach (string row in File.ReadAllLines(LandFile))
        {
            string[] p = row.Split(' ');
            if (p.Length < 7 || p[0] != "J") continue;
            float N(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
            Junction = int.Parse(p[1], CultureInfo.InvariantCulture);
            JunctionPlate = new Vector3(N(2), N(3), N(4));
            JunctionInto = new Vector3(N(5), 0f, N(6));
            return true;
        }
        return false;
    }

    static readonly Color Rock = new Color(0.78f, 0.72f, 0.64f), Coal = new Color(0.13f, 0.13f, 0.15f), Ballast = new Color(0.55f, 0.5f, 0.45f);
    static readonly Color Timber = new Color(0.55f, 0.39f, 0.22f), Steel = new Color(0.5f, 0.5f, 0.54f), Tie = new Color(0.26f, 0.19f, 0.13f);
    static readonly Color LampGlass = new Color(1f, 0.74f, 0.4f), Stone = new Color(0.56f, 0.56f, 0.58f);

    // A tunnel's shape across: upright walls in two panels each, and a round arch of six over them
    static Vector2[] Profile(float w, float wall, float crown)
    {
        var points = new List<Vector2> { new Vector2(-w, 0f), new Vector2(-w, wall * 0.52f), new Vector2(-w, wall) };
        for (int k = 1; k < 6; k++)
        {
            float a = Mathf.PI * (1f - k / 6f);
            points.Add(new Vector2(w * Mathf.Cos(a), wall + (crown - wall) * Mathf.Sin(a)));
        }
        points.Add(new Vector2(w, wall)); points.Add(new Vector2(w, wall * 0.52f)); points.Add(new Vector2(w, 0f));
        return points.ToArray();
    }

    public static void Build(PuzzleBuilder b, Vector3 root, Func<Vector2, float> heightAt)
    {
        int capShort = 0;
        int count = line.Count;
        var lamps = new List<Vector3>();
        var solid = new MeshBuilder();
        Vector3 W3(Vector2 p, float up) => new Vector3(p.x, Floor + up, p.y);      // in the hall
        Vector3 Loc(Vector3 w) => w - root;
        Vector3 Side(int i) => new Vector3(lineRight[i].x, 0f, lineRight[i].y);
        Vector2 Flat(int i) => new Vector2(line[i].x, line[i].z);
        int Wrap(int i) => ((i % count) + count) % count;

        // how far along the line each point is from the open air (a station), for daylight in the tunnel mouths
        var toOpen = new float[count];
        for (int k = 0; k < count; k++) toOpen[k] = lineKind[k] == 0 ? 0f : 1e6f;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int k = 0; k < count * 2; k++) { int i = k % count; toOpen[i] = Mathf.Min(toOpen[i], toOpen[Wrap(i - 1)] + Step); }
            for (int k = count * 2 - 1; k >= 0; k--) { int i = k % count; toOpen[i] = Mathf.Min(toOpen[i], toOpen[Wrap(i + 1)] + Step); }
        }
        float Day(int i) { float d = Smooth(1f - toOpen[Wrap(i)] / 26f); return d * d; }

        // ---- lamps: by the stations and the hall, and in a stretch now and then between; dark otherwise ----
        bool LitStretch(int i) => toOpen[i] < 70f || Mathf.Repeat(i * Step, 190f) < 70f;
        var lampAt = new List<int>();
        bool InHalt(int k) { if (Junction < 0) return false; int d = Mathf.Abs(k - Junction); d = Mathf.Min(d, count - d); return d <= HaltRings + 1; }
        for (int k = 0; k < count; k += 7)
            if (lineKind[k] == 1 && LitStretch(k) && !InHalt(k)) { lampAt.Add(k); lamps.Add(line[k] + Side(k) * (HalfWidth - 0.35f) + Vector3.up * 1.2f); }
        var hallLamps = new List<Vector3>();
        for (int k = 0; k < 18; k++)
        {
            float a = 2f * Mathf.PI * k / 18f;
            hallLamps.Add(W3(Hub + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (HallRadius - 0.9f), 3.7f));
        }
        for (int k = 0; k < 6; k++)
        {
            float a = 2f * Mathf.PI * (k + 0.5f) / 6f;
            hallLamps.Add(W3(Hub + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (PillarRadius + 0.35f), 3.6f));
        }
        lamps.AddRange(hallLamps);
        // the lamps in 24 m squares, so a point only looks at the ones near it
        var lampGrid = new Dictionary<long, List<Vector3>>();
        long LampKey(float x, float z) => ((long)Mathf.FloorToInt(x / 24f) << 32) ^ (uint)Mathf.FloorToInt(z / 24f);
        void GridLamp(Vector3 lamp)
        {
            long key = LampKey(lamp.x, lamp.z);
            if (!lampGrid.TryGetValue(key, out List<Vector3> list)) lampGrid[key] = list = new List<Vector3>();
            list.Add(lamp);
        }
        var haltLamps = new List<Vector3>();
        if (Junction >= 0)      // in the adit to the Crystal Cavern, on the face of the plate at its far end, and round the halt's walls (real lights: MineDriver)
        {
            lamps.Add(line[Junction] + JunctionInto * (HaltSide + 1.6f) + Vector3.up * 1.2f);
            lamps.Add(JunctionPlate + JunctionInto * 0.35f + Vector3.up * 2.6f);
            foreach (int o in new[] { -5, 0, 5 })
                foreach (int side in new[] { -1, 1 })
                {
                    if (o == 0 && side * JunctionSide > 0) continue;      // (the adit is there)
                    int k = Wrap(Junction + o);
                    haltLamps.Add(line[k] + Side(k) * (side * (HaltSide - 0.35f)) + Vector3.up * 2.9f);
                }
            lamps.AddRange(haltLamps);
        }
        foreach (Vector3 lamp in lamps) GridLamp(lamp);
        Color Lit(Vector3 w, Color albedo, float day = 0f)
        {
            float r = 0.62f, g = 0.62f, bl = 0.64f;      // (the game's own light falls on this too; these colours are a tint)
            for (int ox = -1; ox <= 1; ox++)
                for (int oz = -1; oz <= 1; oz++)
                {
                    if (!lampGrid.TryGetValue(LampKey(w.x + ox * 24f, w.z + oz * 24f), out List<Vector3> list)) continue;
                    foreach (Vector3 lamp in list)
                    {
                        float dx = lamp.x - w.x, dy = lamp.y - w.y, dz = lamp.z - w.z;
                        float d2 = dx * dx + dy * dy + dz * dz;
                        if (d2 > 576f) continue;
                        float fade = 1f - Mathf.Sqrt(d2) / 24f;
                        float light = 0.12f * fade * fade / (1f + d2 / 5f);      // only a hint: Winter Walk puts real lights at the lamps
                        r += light; g += light * 0.74f; bl += light * 0.42f;
                    }
                }
            r += 0.34f * day; g += 0.35f * day; bl += 0.38f * day;
            // a slow, smooth change of tone from place to place (a shade of its own on every panel read as a patchwork)
            float tone = 0.9f + 0.2f * Mathf.PerlinNoise(w.x * 0.21f + w.y * 0.17f + 40f, w.z * 0.21f - w.y * 0.13f + 90f);
            return new Color(albedo.r * r * tone, albedo.g * g * tone, albedo.b * bl * tone, 1f);
        }
        var props = new MeshBuilder();        // timber, crates, lamp stems: flat colours
        var glass = new MeshBuilder();        // lamp glass: glows (shader BWM/FairyLight)
        // A quad, facing 'seen' (or away from it, with 'away'): the game's own materials draw one side only. Its
        // texture coordinates are metres, laid flat along whichever axis the quad faces.
        void Q(MeshBuilder mb, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color albedo, float day, Vector3 seen, bool away = false, bool plain = false)
        {
            Vector3 normal = Vector3.Cross(p2 - p0, p1 - p0);
            if (normal.sqrMagnitude < 1e-10f) normal = Vector3.Cross(p3 - p0, p1 - p0);
            if ((Vector3.Dot(normal, seen - (p0 + p2) * 0.5f) < 0f) != away) { Vector3 swap = p1; p1 = p3; p3 = swap; normal = -normal; }
            float ax = Mathf.Abs(normal.x), ay = Mathf.Abs(normal.y), az = Mathf.Abs(normal.z);
            Vector2 UV(Vector3 p) => ay >= ax && ay >= az ? new Vector2(p.x, p.z) : ax >= az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
            if (plain) mb.QuadUV(Loc(p0), Loc(p1), Loc(p2), Loc(p3), UV(p0), UV(p1), UV(p2), UV(p3), albedo, albedo, albedo, albedo);
            else mb.QuadUV(Loc(p0), Loc(p1), Loc(p2), Loc(p3), UV(p0), UV(p1), UV(p2), UV(p3), Lit(p0, albedo, day), Lit(p1, albedo, day), Lit(p2, albedo, day), Lit(p3, albedo, day));
        }
        void Solid(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            solid.Quad(Loc(p0), Loc(p1), Loc(p2), Loc(p3), Color.white);
            solid.Quad(Loc(p3), Loc(p2), Loc(p1), Loc(p0), Color.white);
        }
        // a box standing on 'foot' (world), its z along 'forward'; glowing ones are lamp glass
        void Box(MeshBuilder unused, Vector3 foot, Vector3 size, Vector2 forward, Color albedo, float day = 0f, float glow = 0f, float phase = 0f)
        {
            var f = new Vector3(forward.x, 0f, forward.y) * (size.z / 2f);
            var s = new Vector3(forward.y, 0f, -forward.x) * (size.x / 2f);
            Vector3 up = Vector3.up * size.y, middle = foot + up * 0.5f;
            Vector3[] low = { foot - s - f, foot + s - f, foot + s + f, foot - s + f };
            if (glow > 0.5f)
            {
                var uv = new Vector2(1f, phase);
                void G(Vector3 a, Vector3 b2, Vector3 c, Vector3 d) { glass.QuadUV(Loc(a), Loc(b2), Loc(c), Loc(d), uv, uv, uv, uv, albedo, albedo, albedo, albedo); }
                for (int k = 0; k < 4; k++) G(low[k], low[(k + 1) % 4], low[(k + 1) % 4] + up, low[k] + up);
                G(low[0] + up, low[1] + up, low[2] + up, low[3] + up);
                G(low[0], low[3], low[2], low[1]);
                return;
            }
            for (int k = 0; k < 4; k++) Q(props, low[k], low[(k + 1) % 4], low[(k + 1) % 4] + up, low[k] + up, albedo, day, middle, true);
            Q(props, low[0] + up, low[1] + up, low[2] + up, low[3] + up, albedo, day, middle, true);
            Q(props, low[0], low[3], low[2], low[1], albedo, day, middle, true);
        }
        // ...and a box's collider (benches and crates players meet: the mine's timber has none)
        void SolidBox(Vector3 foot, Vector3 size, Vector2 forward)
        {
            var f = new Vector3(forward.x, 0f, forward.y) * (size.z / 2f);
            var s = new Vector3(forward.y, 0f, -forward.x) * (size.x / 2f);
            Vector3 up = Vector3.up * size.y;
            Vector3[] low = { foot - s - f, foot + s - f, foot + s + f, foot - s + f };
            for (int k = 0; k < 4; k++) Solid(low[k], low[(k + 1) % 4], low[(k + 1) % 4] + up, low[k] + up);
            Solid(low[0] + up, low[1] + up, low[2] + up, low[3] + up);
        }
        void Lamp(MeshBuilder mb, Vector3 at, int seed)
        {
            Box(mb, at + Vector3.up * 0.1f, new Vector3(0.04f, 0.3f, 0.04f), Vector2.up, Tie);
            Box(mb, at - Vector3.up * 0.14f, new Vector3(0.2f, 0.24f, 0.2f), Vector2.up, LampGlass, 0f, 1f, Hash(5, seed, 3));
        }
        // a heap of coal: a lumpy cone on 'foot'
        void Heap(MeshBuilder mb, Vector3 foot, float radius, float height, int seed)
        {
            Vector3 top = foot + Vector3.up * height;
            for (int k = 0; k < 9; k++)
            {
                float a0 = 2f * Mathf.PI * k / 9f, a1 = 2f * Mathf.PI * (k + 1) / 9f;
                float r0 = radius * (0.75f + 0.5f * Hash(seed, k, 1)), r1 = radius * (0.75f + 0.5f * Hash(seed, (k + 1) % 9, 1));
                Vector3 p0 = foot + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r0, p1 = foot + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r1;
                Vector3 m0 = Vector3.Lerp(p0, top, 0.55f) + Vector3.up * 0.12f * Hash(seed, k, 2), m1 = Vector3.Lerp(p1, top, 0.55f) + Vector3.up * 0.12f * Hash(seed, (k + 1) % 9, 2);
                Q(mb, p0, p1, m1, m0, Coal, 0f, foot + Vector3.up * 0.2f, true);
                Q(mb, m0, m1, top, top, Coal, 0f, foot + Vector3.up * 0.2f, true);
            }
        }
        // the wall across a tube's end, between its profile and a rectangle (half-width 'wide', height 'top')
        // (skirt: how far the wall goes on below the floor, closing whatever the ground leaves open under it)
        void Bulkhead(MeshBuilder mb, Vector3 centre, Vector3 rightways, Vector2[] prof, float wide, float top, Color albedo, float day, Vector3 seen, float skirt = 0f, bool plain = false)
        {
            Vector3 V(float lateral, float y) => centre + rightways * lateral + Vector3.up * y;
            Vector3 tl = V(-wide, top), tr = V(wide, top);
            int apex = 0;
            for (int k = 1; k < prof.Length; k++) if (prof[k].y > prof[apex].y) apex = k;
            void T(Vector3 p0, Vector3 p1, Vector3 p2) { Q(mb, p0, p1, p2, p2, albedo, day, seen, false, plain); Solid(p0, p1, p2, p2); }
            for (int k = 0; k < apex; k++) T(tl, V(prof[k].x, prof[k].y), V(prof[k + 1].x, prof[k + 1].y));
            T(tl, V(prof[apex].x, prof[apex].y), tr);
            for (int k = apex; k + 1 < prof.Length; k++) T(tr, V(prof[k].x, prof[k].y), V(prof[k + 1].x, prof[k + 1].y));
            T(V(-wide, 0f), V(prof[0].x, 0f), tl);
            T(V(wide, 0f), tr, V(prof[prof.Length - 1].x, 0f));
            if (skirt > 0f) { T(V(-wide, -skirt), V(wide, -skirt), V(wide, 0f)); T(V(-wide, -skirt), V(wide, 0f), V(-wide, 0f)); }
        }
        // a rock tube through 'centres' (the floor's middle at each ring), 'rights' the level way to the right at
        // each; 'open' leaves wall panels out (ring, panel); 'day' is the daylight at each ring
        void Tube(MeshBuilder mb, IList<Vector3> centres, IList<Vector3> rights, Vector2[] prof, int seed, Func<int, int, bool> open, Func<int, float> day, bool capEnd)
        {
            int n = centres.Count - 1, last = prof.Length - 1;
            bool OpenNear(int ring, int k)
            {
                if (open == null) return false;
                for (int dr = -1; dr <= 0; dr++)
                    for (int dk = -1; dk <= 0; dk++)
                    {
                        int rr = ring + dr, kk = k + dk;
                        if (rr < 0 || rr >= n || kk < 0 || kk >= last) continue;
                        if (open(rr, kk)) return true;
                    }
                return false;
            }
            Vector3 P(int ring, int k)
            {
                Vector2 pr = prof[k];
                bool plain = ring == 0 || ring == n || OpenNear(ring, k);
                float rough = plain ? 0f : (Hash(seed, ring, k) - 0.5f) * 0.1f;      // nearly true: the game's tunnels are smooth
                if (k == 0 || k == last) rough = Mathf.Abs(rough) * 0.5f;
                Vector2 outward = (pr - new Vector2(0f, 0.7f)).normalized * rough;
                if (k == 0 || k == last) outward.y = 0f;
                Vector3 along = ring < n ? centres[ring + 1] - centres[ring] : centres[ring] - centres[ring - 1];
                float slip = 0f;
                return centres[ring] + rights[ring] * (pr.x + outward.x) + Vector3.up * (pr.y + outward.y) + along.normalized * slip;
            }
            for (int ring = 0; ring < n; ring++)
            {
                float light = (day(ring) + day(ring + 1)) * 0.5f;
                for (int k = 0; k < last; k++)
                {
                    if (open != null && open(ring, k)) continue;
                    bool upright = Mathf.Abs(prof[k].x - prof[k + 1].x) < 0.01f;
                    bool seam = upright && (k == 1 || k == last - 2);
                    Color albedo = seam ? Coal : Rock;
                    Vector3 p0 = P(ring, k), p1 = P(ring + 1, k), p2 = P(ring + 1, k + 1), p3 = P(ring, k + 1);
                    Q(mb, p0, p1, p2, p3, albedo, light, centres[ring] + Vector3.up * 0.8f);
                    Solid(p0, p1, p2, p3);      // the roof too: it is low enough to bump a head on
                }
                if (open != null && open(ring, -1)) continue;      // (panel -1: the floor, left out where a wider room has its own)
                Vector3 fl = P(ring, 0), fr = P(ring, last), fl2 = P(ring + 1, 0), fr2 = P(ring + 1, last);
                Q(mb, fl, fr, fr2, fl2, Ballast, light, centres[ring] + Vector3.up * 0.8f);
                Solid(fl, fr, fr2, fl2);
            }
            if (capEnd)
            {
                Vector3 centre = centres[n] + (centres[n] - centres[n - 1]).normalized * 0.3f + Vector3.up * 0.7f;
                for (int k = 0; k < last; k++)
                {
                    Q(mb, P(n, k), P(n, k + 1), centre, centre, Coal, 0f, centres[n - 1] + Vector3.up * 0.7f);
                    Solid(P(n, k), P(n, k + 1), centre, centre);
                }
            }
        }

        Material mineMaterial = b.ShaderMaterial("BWM/Mine", "Mine");
        // (the adit is walked upright since release S: 1.5 m to its crown before, a crouch)
        Vector2[] main = Profile(HalfWidth, WallHeight, Crown), small = Profile(1.1f, 1.0f, 1.4f), adit = Profile(1.6f, 2.3f, 2.9f);
        // the cavern's halt: walls, a low vault, and the floor across its width
        Vector2[] haltRoom = { new Vector2(-HaltSide, 0f), new Vector2(-HaltSide, HaltHigh - 1.4f), new Vector2(-HaltSide * 0.72f, HaltHigh - 0.45f), new Vector2(-HaltSide * 0.3f, HaltHigh),
            new Vector2(HaltSide * 0.3f, HaltHigh), new Vector2(HaltSide * 0.72f, HaltHigh - 0.45f), new Vector2(HaltSide, HaltHigh - 1.4f), new Vector2(HaltSide, 0f) };
        int crossCuts = 0, sets = 0, runs = 0, sheds = 0;
        float leastCover = float.MaxValue, lowest = float.MaxValue, tunnelLength = 0f;
        var shed = new MeshBuilder();
        var mouths = new MeshBuilder();
        var gatePlaces = new List<(Vector3 at, float yaw)>();
        var hallMouths = new List<float>();      // bearings from the hub where the line comes through the hall's wall

        // ---- the tunnels: every unbroken run of tunnel points, a point of overlap into what lies at each end ----
        int start0 = 0;
        while (start0 < count && lineKind[start0] == 1) start0++;      // begin at something that is not tunnel
        if (start0 == count) start0 = 0;
        var pieces = new List<MeshBuilder>();
        for (int walked = 0; walked < count;)
        {
            int first = Wrap(start0 + walked);
            if (lineKind[first] != 1) { walked++; continue; }
            int length = 0;
            while (length < count && lineKind[Wrap(first + length)] == 1) length++;
            walked += length;
            // from the last point before the run to the first after it, so the tube meets the station or the hall
            int from = first - 1, to = first + length;
            int ringCount = to - from;
            var centres = new List<Vector3>();
            var rights = new List<Vector3>();
            for (int k = from; k <= to; k++) { centres.Add(line[Wrap(k)]); rights.Add(Side(Wrap(k))); }
            // cross-cuts: a short dead end to a coal face, alternately left and right, where there is deep rock and light
            int jr = -1;      // the Crystal Cavern's junction, if it is in this run: no cross-cut within 40 m of it
            for (int ring = 0; ring <= ringCount; ring++) if (Wrap(from + ring) == Junction) jr = ring;
            var cuts = new List<(int ring, int side)>();
            for (int ring = 30; ring < ringCount - 30; ring += 56)
            {
                int i = Wrap(from + ring);
                float over = heightAt(Flat(i)) - line[i].y;
                bool straight = Vector2.Dot(lineRight[Wrap(i - 4)], lineRight[Wrap(i + 4)]) > 0.995f;
                if (!(LitStretch(i) && over > 9f && straight && !lineCut[i] && (jr < 0 || Mathf.Abs(ring - jr) > 20))) continue;
                // ...on a side with ground over the whole cross-cut: one beside a cove came out of the cliff's face 10 m from the
                // line, and from outside its inside showed as a black arch on the snow (2026-11-28, -943, -2256)
                bool Covered(int side)
                {
                    for (float d = 0f; d <= 12f; d += 1.5f)
                    {
                        float g = heightAt(Flat(i) + lineRight[i] * (side * (HalfWidth + d)));
                        if (float.IsNaN(g) || g - line[i].y < Crown + 4f) return false;
                    }
                    return true;
                }
                int want = cuts.Count % 2 == 0 ? -1 : 1;
                if (Covered(want)) cuts.Add((ring, want));
                else if (Covered(-want)) cuts.Add((ring, -want));
            }
            bool Open(int ring, int k)
            {
                if (jr >= 0 && ring >= jr - HaltRings && ring < jr + HaltRings) return true;      // the halt chamber stands there (its floor too)
                if (k < 0) return false;
                foreach (var cut in cuts)
                    if ((ring == cut.ring || ring == cut.ring - 1) && (cut.side < 0 ? k <= 1 : k >= main.Length - 3)) return true;
                return false;
            }
            if (jr >= 0 && (jr - HaltRings < 1 || jr + HaltRings > ringCount - 1))
                throw new Exception("Winter Isle mine: the Crystal Cavern's halt chamber does not fit in its tunnel (point " + jr + " of " + ringCount + ")");
            var mb = new MeshBuilder();
            Tube(mb, centres, rights, main, 100 + runs, Open, ring => Day(from + ring), false);
            foreach (var cut in cuts)
            {
                int i = Wrap(from + cut.ring);
                Vector3 into = Side(i) * cut.side, mouth = line[i] + into * (HalfWidth - 0.05f);
                Vector3 across = new Vector3(into.z, 0f, -into.x);
                Bulkhead(mb, mouth, across, small, 2.3f, WallHeight + 0.4f, Rock * 0.9f, 0f, mouth - into + Vector3.up * 0.7f);
                var cc = new List<Vector3>(); var cr = new List<Vector3>();
                for (int k = 0; k <= 5; k++) { cc.Add(mouth + into * (k * 2f)); cr.Add(across); }
                lamps.Add(mouth + into * 5f + Vector3.up * 1.1f);
                GridLamp(mouth + into * 5f + Vector3.up * 1.1f);
                Tube(mb, cc, cr, small, 200 + crossCuts, null, ring => 0f, true);
                Heap(mb, mouth + into * 8f + across * 0.2f, 0.9f, 0.7f, 300 + crossCuts);
                Heap(mb, mouth + into * 6f - across * 0.5f, 0.5f, 0.4f, 340 + crossCuts);
                Lamp(mb, mouth + into * 5f + Vector3.up * 1.2f, 60 + crossCuts);
                crossCuts++;
            }
            // the way into the Crystal Cavern: a window in the wall like a cross-cut's, a lined adit 4 m long, and at its far
            // end a plate 6 m wide and 3.9 m high facing the cave, whose rock begins there (the cavern's build leaves out
            // every face of its own on this side of the plate, so nothing of it stands in the adit or the tunnel)
            if (jr >= 0)
            {
                // the halt chamber: the room along the line, a wall at each end round the tunnel's bore, its wall on the
                // adit's side open where the adit leaves it (release S)
                var hc = new List<Vector3>(); var hr = new List<Vector3>();
                for (int ring = jr - HaltRings; ring <= jr + HaltRings; ring++) { hc.Add(centres[ring]); hr.Add(rights[ring]); }
                int aditPanel = JunctionSide > 0 ? haltRoom.Length - 2 : 0;
                bool HaltOpen(int ring, int k) => k == aditPanel && (ring == HaltRings - 1 || ring == HaltRings);
                Tube(mb, hc, hr, haltRoom, 555, HaltOpen, ring => 0f, false);
                foreach (int end in new[] { jr - HaltRings, jr + HaltRings })
                {
                    Vector3 inwards = (centres[jr] - centres[end]).normalized;
                    Bulkhead(mb, centres[end] + inwards * 0.02f, rights[end], main, HaltSide + 0.05f, HaltHigh + 0.05f, Rock * 0.92f, 0f, centres[end] + inwards * 3f + Vector3.up);
                    // (the tunnel's tube ended at the ring, 2 cm behind the wall: a white hairline round the opening, seen from
                    // the room as a mantrip left it, in the first lap of release S. A collar of the tube 6 cm long runs through
                    // the wall, so its face stands 4 cm inside the tube's end, as at the stations' mouths)
                    Tube(mb, new[] { centres[end], centres[end] + inwards * 0.06f }, new[] { rights[end], rights[end] }, main, 556, null, ring => 0f, false);
                }
                // over it, rock enough for a room this high (the junction is chosen in deep rock; this says if it is not)
                for (int ring = jr - HaltRings; ring <= jr + HaltRings; ring += 2)
                {
                    float over = heightAt(new Vector2(centres[ring].x, centres[ring].z)) - centres[ring].y;
                    if (over < HaltHigh + 2f) throw new Exception("Winter Isle mine: only " + over.ToString("0.0", CultureInfo.InvariantCulture) + " m of ground over the Crystal Cavern's halt chamber");
                }
                // benches along the far wall, a timber frame round the adit's mouth, crates; lamps on the walls
                int farSide = -JunctionSide;
                foreach (int o in new[] { -4, 3 })
                {
                    int k = Wrap(Junction + o);
                    Vector2 along2 = new Vector2(-lineRight[k].y, lineRight[k].x);
                    Box(mb, line[k] + Side(k) * (farSide * (HaltSide - 0.45f)), new Vector3(0.45f, 0.45f, 3.2f), along2, Timber);
                    SolidBox(line[k] + Side(k) * (farSide * (HaltSide - 0.45f)), new Vector3(0.45f, 0.45f, 3.2f), along2);
                }
                foreach (int o in new[] { -6, 6 })
                {
                    int k = Wrap(Junction + o);
                    Vector2 along2 = new Vector2(-lineRight[k].y, lineRight[k].x);
                    Box(mb, line[k] + Side(k) * (JunctionSide * (HaltSide - 0.7f)), new Vector3(0.9f, 0.8f, 0.9f), along2, Timber * 0.8f);
                    Box(mb, line[k] + Side(k) * (JunctionSide * (HaltSide - 0.7f)) + Vector3.up * 0.8f, new Vector3(0.7f, 0.6f, 0.7f), along2, Timber * 0.9f);
                    SolidBox(line[k] + Side(k) * (JunctionSide * (HaltSide - 0.7f)), new Vector3(0.9f, 1.4f, 0.9f), along2);
                }
                foreach (Vector3 lamp in haltLamps) Lamp(mb, lamp + Vector3.up * 0.1f, 790 + (int)(lamp.x * 7f));
                Vector3 into = JunctionInto, mouth = line[Junction] + into * (HaltSide - 0.05f);
                Vector3 across = new Vector3(into.z, 0f, -into.x);
                // (larger than the opening in the room's wall, which is 3.8 m high and follows the track's grade: as high as
                // it, one corner of the opening showed over this wall's top as a pale wedge, and the room's floor fell away
                // from its foot in a white strip; what stands over the vault is in the rock and hidden)
                Bulkhead(mb, mouth, across, adit, 2.6f, HaltHigh - 0.8f, Rock * 0.9f, 0f, mouth - into + Vector3.up * 0.7f, 0.6f);
                Vector2 aditForward = new Vector2(into.x, into.z);
                foreach (int side in new[] { -1, 1 })
                    Box(mb, mouth - into * 0.15f + across * (side * 1.85f), new Vector3(0.3f, 3.1f, 0.3f), aditForward, Timber);
                Box(mb, mouth - into * 0.15f + Vector3.up * 3.1f, new Vector3(4.0f, 0.3f, 0.32f), aditForward, Timber * 0.9f);
                var cc = new List<Vector3>(); var cr = new List<Vector3>();
                // (4 cm past the wall at each end, so neither wall's face meets the tube's end in one line)
                for (int k = 0; k <= 2; k++) { cc.Add(mouth + into * (-0.04f + k * (JunctionDepth + 0.08f) / 2f)); cr.Add(across); }
                Tube(mb, cc, cr, adit, 777, null, ring => 0f, false);
                Bulkhead(mb, mouth + into * JunctionDepth, across, adit, 3.0f, 3.9f, Rock * 0.9f, 0f, mouth + into * (JunctionDepth + 3f) + Vector3.up * 1.5f);
                Lamp(mb, line[Junction] + into * (HaltSide + 1.6f) + Vector3.up * 1.3f, 777);
                Lamp(mb, JunctionPlate + into * 0.35f + Vector3.up * 2.75f, 778);      // ...and one on the plate's face, the miners' at the breakthrough
            }
            // each end: a wall round the mouth, and a gate just inside a mouth that opens to the air
            foreach (bool atStart in new[] { true, false })
            {
                int end = Wrap(atStart ? from : to), inner = Wrap(atStart ? from + 1 : to - 1);
                Vector3 outwards = (line[end] - line[inner]).normalized;
                if (lineKind[end] == 2)
                {
                    Bulkhead(mb, line[end] + outwards * 0.02f, Side(end), main, 4.4f, 4.6f, Rock, 0f, line[end] + outwards * 3f + Vector3.up);      // (up past the hall wall's second band, left out at the mouth)
                    Tube(mb, new[] { line[end], line[end] + outwards * 0.06f }, new[] { Side(end), Side(end) }, main, 557, null, ring => 0f, false);      // (a collar through the wall: see the halt's)
                    hallMouths.Add(Mathf.Atan2(line[end].z - Hub.y, line[end].x - Hub.x));
                }
                else
                {
                    // (as high as the ground behind it across its whole width, 4.4 m each side, and 2.5 m on down under the
                    // floor: 3.3 m wide and stopping at the floor, it left the ground's cut open beside and under it)
                    float top = Crown + 0.6f;
                    for (float lateral = -4f; lateral <= 4.01f; lateral += 1f)
                    {
                        float g = heightAt(Flat(inner) + new Vector2(Side(end).x, Side(end).z) * lateral);
                        if (!float.IsNaN(g)) top = Mathf.Max(top, g + 0.4f - line[end].y);
                    }
                    // (4 cm inside the tube's end, so the tube comes through it: 3 cm before it, the slit between the wall
                    // and the tube's first ring showed as a white hairline round the opening, the daylight behind the lining)
                    // (in the sheds' dressed stone, as plain colour: in the tunnels' rock, its lamps' light baked in, the face
                    // drew black in daylight, a dark slab over every mouth, a player's F8 mark at -1084, -1268)
                    Bulkhead(shed, line[end] - outwards * 0.04f, Side(end), main, 4.4f, top, Stone * 1.05f, 1f, line[end] + outwards * 3f + Vector3.up, 2.5f, true);
                    WinterIsleSeams.Opening("mine mouth", line[end], -outwards, HalfWidth - 0.15f, line[end].y + 0.3f, line[end].y + Crown - 0.2f, 6f, 4f);
                    {
                        // a stone cap on the wall, 3 m back over the tube, as wide as the wall and up to its top (an overhang left dark pockets under its ends where the bank lay lower): the bank is
                        // not heaped over the first 1.5 m behind a station's mouth (the apron), and where the shed's bore cut
                        // the ground a hole stood there with the shed's roof in it, behind mouths 8, 9 and 11 (the sweep of
                        // 2026-12-11). Where the bank is higher the cap is in the ground.
                        Vector3 capO = line[end] - outwards * 0.04f, capR = Side(end), capBack = -outwards;
                        float capY0 = Crown + 0.3f, capY1 = top;
                        if (capY1 - capY0 > 0.1f)
                        {
                            Vector3 CapP(float lat, float d, float y) => capO + capR * lat + capBack * d + Vector3.up * y;
                            void CapF(Vector3 a0, Vector3 a1, Vector3 a2, Vector3 a3, Vector3 from) { Q(shed, a0, a1, a2, a3, Stone * 1.05f, 1f, from, false, true); Solid(a0, a1, a2, a3); }
                            float capMid = (capY0 + capY1) / 2f;
                            // (back as far as the bank stays under the cap's top anywhere across it, to 10 m: behind mouths 9
                            // and 11 the hole ran on 4 to 7 m behind the wall)
                            // (at least 7.5 m: MarkCuts takes the ground out over the first two segments behind a mouth wherever it
                            // dips into the bore's height, and the tube's lining is drawn from inside only, so from above the
                            // tunnel showed through a trench 5 m long behind mouths 9 and 11)
                            float capD = 7.5f;
                            for (float dd = 8f; dd <= 10.01f; dd += 0.5f)
                            {
                                bool under = false;
                                for (float lat = -4.4f; lat <= 4.41f; lat += 1.1f)
                                {
                                    Vector3 cq = CapP(lat, dd, 0f);
                                    float cg = heightAt(new Vector2(cq.x, cq.z));
                                    if (!float.IsNaN(cg) && cg < cq.y + capY1 - 0.05f) under = true;
                                }
                                if (!under) break;
                                capD = dd;
                            }
                            CapF(CapP(-4.4f, 0f, capY1), CapP(4.4f, 0f, capY1), CapP(4.4f, capD, capY1), CapP(-4.4f, capD, capY1), CapP(0f, capD / 2f, capY1 + 6f));      // top
                            CapF(CapP(-4.4f, capD, capY0), CapP(4.4f, capD, capY0), CapP(4.4f, capD, capY1), CapP(-4.4f, capD, capY1), CapP(0f, capD + 6f, capMid));      // back
                            // (the sides down to under the floor: from the side, under a side that stopped over the crown, the tunnel showed through
                            // the ground left out behind the wall)
                            // (only as far back as it stays out of the bore: behind the mouth at -848, -941 the line turns 90 degrees within
                            // 10 m and a side carried straight back stood in it, which the bore audit found)
                            foreach (float cs in new[] { -1f, 1f })
                            {
                                float lowD = 0f;
                                for (float dd = 0.25f; dd <= capD + 0.01f; dd += 0.25f)
                                {
                                    bool clear = true;
                                    for (float yy = -0.5f; yy <= capY0 + 0.01f && clear; yy += 0.5f)
                                        if (InBore(CapP(cs * 4.4f, dd, yy), 2.2f, 0.6f)) clear = false;
                                    if (!clear) break;
                                    lowD = dd;
                                }
                                if (lowD > 0.2f) CapF(CapP(cs * 4.4f, 0f, -0.5f), CapP(cs * 4.4f, lowD, -0.5f), CapP(cs * 4.4f, lowD, capY0), CapP(cs * 4.4f, 0f, capY0), CapP(cs * 10f, lowD / 2f, capY0 / 2f));
                                CapF(CapP(cs * 4.4f, 0f, capY0), CapP(cs * 4.4f, capD, capY0), CapP(cs * 4.4f, capD, capY1), CapP(cs * 4.4f, 0f, capY1), CapP(cs * 10f, capD / 2f, capMid));
                                if (lowD < capD - 0.2f) capShort++;
                            }
                            
                        }
                    }
                    foreach (int side in new[] { -1, 1 })
                        Box(mouths, line[end] + outwards * 0.25f + Side(end) * (side * (HalfWidth + 0.12f)), new Vector3(0.3f, WallHeight + 0.35f, 0.3f), new Vector2(outwards.x, outwards.z), Timber, 1f);
                    Box(mouths, line[end] + outwards * 0.25f + Vector3.up * (WallHeight + 0.35f), new Vector3(HalfWidth * 2f + 0.9f, 0.32f, 0.34f), new Vector2(outwards.x, outwards.z), Timber * 0.9f, 1f);
                    int gateAt = Wrap(atStart ? from + 2 : to - 2);
                    // (square to the tunnel at the gate, which stands 4 m inside: turned as the mouth is, on a curve the
                    // frame's post came through the lining into the bore, a pale slab beside the track at -2973, -2329)
                    Vector3 gateOut = atStart ? line[Wrap(gateAt - 1)] - line[Wrap(gateAt + 1)] : line[Wrap(gateAt + 1)] - line[Wrap(gateAt - 1)];
                    gatePlaces.Add((line[gateAt], Mathf.Atan2(gateOut.x, gateOut.z) * Mathf.Rad2Deg));
                }
            }
            // timber sets every six metres, a lamp on the wall under some of them
            for (int ring = 2; ring < ringCount - 1; ring += 3)
            {
                if (jr >= 0 && Mathf.Abs(ring - jr) <= HaltRings + 1) continue;      // (none in the halt chamber)
                int i = Wrap(from + ring);
                Vector2 forward = new Vector2(-lineRight[i].y, lineRight[i].x);
                float light = Day(i);
                foreach (int side in new[] { -1, 1 })
                    Box(mb, line[i] + Side(i) * (side * (HalfWidth - 0.2f)), new Vector3(0.2f, WallHeight + 0.12f, 0.2f), forward, Timber * (0.8f + 0.3f * Hash(40, i, side + 1)), light);
                Box(mb, line[i] + Vector3.up * (WallHeight + 0.12f), new Vector3(HalfWidth * 2f - 0.1f, 0.2f, 0.22f), forward, Timber * (0.8f + 0.3f * Hash(41, i, 0)), light);
                sets++;
            }
            foreach (int i in lampAt)
            {
                int ring = Wrap(i - from);
                if (ring > 0 && ring < ringCount) Lamp(mb, line[i] + Side(i) * (HalfWidth - 0.35f) + Vector3.up * 1.2f, i);
            }
            // where there is too little ground overhead: a stone shed, its walls down into the ground either side, swept
            // along each run of shed in one piece (boxes laid one per 2 m segment left a wedge open on the outside of
            // every bend: WinterIsleSeams L3). (The roof lies under the bank of ground the island heaps over it: ShedRoofs.)
            var shedRun = new List<int>();
            void EmitShed()
            {
                if (shedRun.Count >= 2)
                {
                    // (a point further each way, while still in the tunnel: MarkCuts cuts the rows of the segment before a
                    // shed and of the one after it too)
                    int before = Wrap(shedRun[0] - 1), after = Wrap(shedRun[shedRun.Count - 1] + 1);
                    if (lineKind[before] == 1) shedRun.Insert(0, before);
                    if (lineKind[after] == 1) shedRun.Add(after);
                    var pts = new List<Vector3>(); var floorLow = new List<float>(); var top = new List<float>(); var roofLow = new List<float>();
                    foreach (int p in shedRun)
                    {
                        Vector3 c = line[p] - root;
                        pts.Add(c); floorLow.Add(c.y - 3f); top.Add(c.y + Crown + 0.55f); roofLow.Add(c.y + Crown + 0.3f);
                    }
                    Kit.SweepBox(shed, pts, -3.37f, -1.87f, floorLow, top, Stone * (0.9f + 0.15f * Hash(70, shedRun[0], 0)));
                    Kit.SweepBox(shed, pts, 1.87f, 3.37f, floorLow, top, Stone * (0.9f + 0.15f * Hash(70, shedRun[0], 2)));
                    Kit.SweepBox(shed, pts, -3.3f, 3.3f, roofLow, top, Stone * (0.92f + 0.12f * Hash(71, shedRun[0], 0)));
                }
                shedRun.Clear();
            }
            for (int ring = 0; ring < ringCount; ring++)
            {
                int i = Wrap(from + ring), j = Wrap(i + 1);
                float over = heightAt(Flat(i)) - line[i].y - Crown;
                if (!float.IsNaN(over) && !lineCut[i]) leastCover = Mathf.Min(leastCover, over);
                lowest = Mathf.Min(lowest, line[i].y);
                tunnelLength += Step;
                if (!lineCut[i] && !lineCut[j]) { EmitShed(); continue; }
                if (shedRun.Count == 0) shedRun.Add(i);
                shedRun.Add(j);
                sheds++;
            }
            EmitShed();
            pieces.Add(mb);
            runs++;
        }
        // rock: with tangents for the game's normal map, and casting shadows both ways so the sun stays out
        Piece RockPiece(string name, MeshBuilder mb)
        {
            Mesh mesh = mb.ToMesh();
            // smooth shading: every corner takes the mean of the faces meeting there that turn less than about 50
            // degrees from its own (the arch and the walls round off; a wall's foot and a bulkhead's edge stay sharp)
            Vector3[] at = mesh.vertices, normals = mesh.normals;
            var meet = new Dictionary<Vector3Int, List<int>>();
            for (int v = 0; v < at.Length; v++)
            {
                var key = new Vector3Int(Mathf.RoundToInt(at[v].x * 200f), Mathf.RoundToInt(at[v].y * 200f), Mathf.RoundToInt(at[v].z * 200f));
                if (!meet.TryGetValue(key, out List<int> list)) meet[key] = list = new List<int>();
                list.Add(v);
            }
            var smoothed = new Vector3[at.Length];
            foreach (List<int> list in meet.Values)
                foreach (int v in list)
                {
                    Vector3 sum = Vector3.zero;
                    foreach (int o in list) if (Vector3.Dot(normals[v], normals[o]) > 0.64f) sum += normals[o];
                    smoothed[v] = sum.sqrMagnitude > 1e-8f ? sum.normalized : normals[v];
                }
            mesh.normals = smoothed;
            mesh.RecalculateTangents();
            Piece piece = b.MeshPiece(name, mesh, mineMaterial, false);
            piece.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            return piece;
        }
        for (int k = 0; k < pieces.Count; k++) RockPiece("Mine Tunnel " + (k + 1), pieces[k]);

        // ---- the hall: a round room under the summit, a pillar of coal left standing in the middle ----
        {
            var mb = new MeshBuilder();
            const int N = 72;
            float[] ringR = { HallRadius, HallRadius, HallRadius, 24f, 19f, 11f, PillarRadius * 0.6f };
            float[] ringY = { 0f, 2.2f, 4.4f, 8f, 11f, 12.6f, HallHeight };
            Vector3 HP(int seg, int ring)
            {
                seg %= N;
                float a = 2f * Mathf.PI * seg / N;
                float rr = ringR[ring] + (ring >= 1 && ring <= 5 ? (Hash(91, seg, ring) - 0.5f) * 0.7f : 0f);
                return W3(Hub + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr, ringY[ring]);
            }
            for (int seg = 0; seg < N; seg++)
            {
                float a = 2f * Mathf.PI * (seg + 0.5f) / N;
                bool mouth = false;
                foreach (float bearing in hallMouths) if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, bearing * Mathf.Rad2Deg)) * Mathf.Deg2Rad * HallRadius < 2.6f) mouth = true;
                for (int ring = 0; ring < 6; ring++)
                {
                    if (ring < 2 && mouth) continue;      // (the first two bands: the tunnels stand 2.95 m high since release S, and the second band, 2.2 to 4.4 m, stood in a standing rider's face: the bore audit)
                    Color albedo = ring == 0 ? Coal : Rock;
                    Q(mb, HP(seg, ring), HP(seg + 1, ring), HP(seg + 1, ring + 1), HP(seg, ring + 1), albedo, 0f, W3(Hub, 4f));
                    // (the dome too, out of reach as it is: Winter Walk's Unstuck looks up for a roof of ours under the
                    // island's ground, and with colliders on the lowest 4.4 m only it lifted anyone standing in the hall up
                    // onto the ski face 117 m above, release S, at the fight club's pads)
                    Solid(HP(seg, ring), HP(seg + 1, ring), HP(seg + 1, ring + 1), HP(seg, ring + 1));
                }
                float[] floorR = { PillarRadius - 0.5f, 9f, 13f, 17f, 21f, HallRadius + 0.5f };
                float a0 = 2f * Mathf.PI * seg / N, a1 = 2f * Mathf.PI * (seg + 1) / N;
                Vector2 d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)), d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                for (int k = 0; k + 1 < floorR.Length; k++)
                    Q(mb, W3(Hub + d0 * floorR[k], 0f), W3(Hub + d1 * floorR[k], 0f), W3(Hub + d1 * floorR[k + 1], 0f), W3(Hub + d0 * floorR[k + 1], 0f), Ballast, 0f, W3(Hub, 4f));
                Solid(W3(Hub + d0 * floorR[0], 0f), W3(Hub + d1 * floorR[0], 0f), W3(Hub + d1 * floorR[5], 0f), W3(Hub + d0 * floorR[5], 0f));
            }
            float[] pillarY = { 0f, 3f, 6f, 10f, HallHeight };
            for (int k = 0; k < 12; k++)
            {
                float a0 = 2f * Mathf.PI * k / 12f, a1 = 2f * Mathf.PI * (k + 1) / 12f;
                for (int level = 0; level + 1 < pillarY.Length; level++)
                {
                    float r0 = PillarRadius + (Hash(94, k, level) - 0.5f) * 0.6f, r1 = PillarRadius + (Hash(94, (k + 1) % 12, level) - 0.5f) * 0.6f;
                    float r2 = PillarRadius + (Hash(94, (k + 1) % 12, level + 1) - 0.5f) * 0.6f, r3 = PillarRadius + (Hash(94, k, level + 1) - 0.5f) * 0.6f;
                    Vector3 p0 = W3(Hub + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r0, pillarY[level]), p1 = W3(Hub + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r1, pillarY[level]);
                    Vector3 p2 = W3(Hub + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r2, pillarY[level + 1]), p3 = W3(Hub + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r3, pillarY[level + 1]);
                    Q(mb, p0, p1, p2, p3, Coal, 0f, W3(Hub, (pillarY[level] + pillarY[level + 1]) * 0.5f), true);
                    if (level == 0) Solid(p0, p1, p2, p3);
                }
            }
            for (int k = 0; k < hallLamps.Count; k++) Lamp(mb, hallLamps[k] + Vector3.up * 0.2f, 500 + k);
            // coal heaps and crates against the wall, clear of the mouths
            for (int k = 0; k < 12; k++)
            {
                float a = 2f * Mathf.PI * (k + 0.3f) / 12f;
                bool mouth = false;
                foreach (float bearing in hallMouths) if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, bearing * Mathf.Rad2Deg)) * Mathf.Deg2Rad * HallRadius < 7f) mouth = true;
                if (mouth) continue;
                Vector2 at = Hub + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (HallRadius - 3.2f);
                if (k % 3 == 1) Box(mb, W3(at, 0f), new Vector3(1.1f, 0.9f, 1.1f), new Vector2(Mathf.Cos(a + 0.4f), Mathf.Sin(a + 0.4f)), Timber * 0.9f);
                else Heap(mb, W3(at, 0f), 1.9f + 0.6f * Hash(96, k, 0), 1.3f + 0.5f * Hash(96, k, 1), 400 + k);
            }
            RockPiece("Mine Hall", mb);
        }

        // ---- the track: two rails and sleepers all the way round ----
        float trackLength = 0f;
        {
            var mb = new MeshBuilder();
            for (int k = 0; k < count; k++)
            {
                int j = Wrap(k + 1);
                Vector3 p = line[k], q = line[j];
                float day = lineKind[k] == 0 ? 1f : lineKind[k] == 2 ? 0f : Day(k);
                foreach (float side in new[] { -0.45f, 0.45f })
                {
                    Vector3 pi = p + Side(k) * (side - 0.04f), po = p + Side(k) * (side + 0.04f), qi = q + Side(j) * (side - 0.04f), qo = q + Side(j) * (side + 0.04f);
                    Vector3 up = Vector3.up * 0.17f, lowUp = Vector3.up * 0.05f;
                    Vector3 core = p + Side(k) * side + Vector3.up * 0.1f;
                    Q(mb, pi + up, po + up, qo + up, qi + up, Steel, day, core, true);
                    Q(mb, pi + lowUp, pi + up, qi + up, qi + lowUp, Steel * 0.6f, day, core, true);
                    Q(mb, po + lowUp, po + up, qo + up, qo + lowUp, Steel * 0.6f, day, core, true);
                }
                Vector3 t = (q - p).normalized * 0.11f, w = Side(k) * 0.75f, lift = Vector3.up * 0.08f;
                foreach (float along in new[] { 0f, 0.5f })
                {
                    Vector3 c = Vector3.Lerp(p, q, along) + lift;
                    Q(mb, c - w - t, c + w - t, c + w + t, c - w + t, Tie, day, c + Vector3.up);
                }
                trackLength += (q - p).magnitude;
            }
            b.MeshPiece("Mine Track", mb.ToMesh(), mineMaterial, false);
        }

        b.MeshPiece("Mine Sheds", shed.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Mine Stone", m => Kit.SetStone(m)));
        RockPiece("Mine Mouths", mouths);
        b.MeshPiece("Mine Props", props.ToMesh(), mineMaterial, false);
        b.MeshPiece("Mine Lamps", glass.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Mine Lamps", m => { m.SetFloat("_Twinkle", 0.1f); m.SetFloat("_Glow", 2.4f); m.SetFloat("_Speed", 2.1f); }), false);

        // ---- the gates: bars across every mouth that opens to the air, until the mine is open ----
        {
            var gate = new MeshBuilder();
            foreach (int side in new[] { -1, 1 })
                Kit.AddBox(gate, new Vector3(side * (HalfWidth - 0.2f), 0f, 0f), new Vector3(0.22f, Crown - 0.1f, 0.22f), Timber);
            for (int k = 0; k < 4; k++) Kit.AddBox(gate, new Vector3(0f, 0.15f + k * 0.4f, 0f), new Vector3(HalfWidth * 2f - 0.2f, 0.26f, 0.1f), Timber * (0.8f + 0.25f * Hash(80, k, 0)));
            Kit.AddBox(gate, new Vector3(0f, 0.6f, -0.08f), new Vector3(1f, 0.5f, 0.05f), new Color(0.85f, 0.2f, 0.15f));
            Mesh gateMesh = b.SaveMesh("Mine Gate", gate.ToMesh());
            Material gateMaterial = b.ShaderMaterial("BWM/Snowy", "Mine Timber", m => m.SetFloat("_SnowLine", 2f));
            var gates = new GameObject("Mine Gates");
            gates.transform.SetParent(b.Root.transform, false);
            for (int k = 0; k < gatePlaces.Count; k++)
            {
                var go = new GameObject("Mine Gate " + (k + 1));
                go.transform.SetParent(gates.transform, false);
                go.transform.position = gatePlaces[k].at;
                go.transform.rotation = Quaternion.Euler(0f, gatePlaces[k].yaw, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = gateMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = gateMaterial;
                go.AddComponent<MeshCollider>().sharedMesh = gateMesh;
            }
        }

        // ---- the portals: a heavy timber frame round every mouth that opens to the air, a little roof over it, and a
        //      string of Christmas lights along its lintel ----
        {
            var portal = new MeshBuilder();
            for (int k = 0; k < gatePlaces.Count; k++)
            {
                Vector3 at = gatePlaces[k].at - root;
                Quaternion turn = Quaternion.Euler(0f, gatePlaces[k].yaw, 0f);
                Vector3 right = turn * Vector3.right, back = turn * Vector3.forward;
                float postH = Crown + 0.5f;
                foreach (int side in new[] { -1, 1 })
                    Kit.AddBox(portal, at + right * (side * (HalfWidth + 0.62f)) - back * 0.2f, new Vector3(0.45f, postH, 0.45f), Timber * 0.85f, gatePlaces[k].yaw);      // (0.4 m clear of the lining: at 0.08 m a post showed inside it)
                Kit.AddBox(portal, at + Vector3.up * postH - back * 0.2f, new Vector3(HalfWidth * 2f + 1.3f, 0.45f, 0.5f), Timber * 0.75f, gatePlaces[k].yaw);      // the lintel
                Kit.AddBox(portal, at + Vector3.up * (postH + 0.45f) + back * 0.3f, new Vector3(HalfWidth * 2f + 1.9f, 0.14f, 1.5f), Timber * 0.6f, gatePlaces[k].yaw);      // the hood
                Kit.AddBox(portal, at + Vector3.up * (postH + 0.05f) + back * 0.08f, new Vector3(1.4f, 0.35f, 0.04f), new Color(0.9f, 0.86f, 0.76f), gatePlaces[k].yaw);      // a name board
                Vector3 l = gatePlaces[k].at + right * (HalfWidth + 0.55f) + back * 0.2f + Vector3.up * (postH + 0.3f), r = gatePlaces[k].at - right * (HalfWidth + 0.55f) + back * 0.2f + Vector3.up * (postH + 0.3f);
                Kit.LightString(b, "Portal Lights " + (k + 1), new List<Vector3> { new Vector3(l.x - root.x, l.y - root.y, l.z - root.z), new Vector3(r.x - root.x, r.y - root.y, r.z - root.z) }, 0.25f, 0.3f, false, false, 400 + k);
            }
            b.MeshPiece("Mine Portals", portal.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), true);
        }

        Piece walls = b.MeshPiece("Mine Walls", solid.ToMesh(), mineMaterial);
        walls.Go.GetComponent<MeshRenderer>().enabled = false;

        // ---- the mantrips, after the user's reference (docs/reference/mantrip.jpg): a long, very low white carrier on
        //      four road wheels, a broad flat deck at the nose and a shorter one at the tail, a sunken blue well
        //      between with black seats and a steering wheel, and a chain on short posts along each side. Built
        //      facing +z; the origin is the rail's top (the wheels stand on the floor either side of the track).
        //      Winter Walk moves them (MineDriver) ----
        {
            var car = new MeshBuilder();
            var glow = new MeshBuilder();
            const float Down = -0.17f;      // the floor, below the rail's top
            // (2026-12-10: drawn by Vehicles.Mantrip; it has no mesh collider, only the boxes below)
            Vehicles.Mantrip(car);
            foreach (int sx in new[] { -1, 1 })
            {
                Kit.AddGlow(glow, new Vector3(sx * 0.4f, Down + 0.46f, 2.66f), new Vector3(0.2f, 0.14f, 0.04f), 0f, new Color(1f, 0.92f, 0.7f), 0.3f);
                Kit.AddGlow(glow, new Vector3(sx * 0.45f, Down + 0.46f, -2.535f), new Vector3(0.16f, 0.1f, 0.04f), 0f, new Color(1f, 0.15f, 0.1f), 0.6f);
            }
            Mesh carMesh = b.SaveMesh("Mantrip", car.ToMesh());
            Mesh glowMesh = b.SaveMesh("Mantrip Lamps", glow.ToMesh());
            Material carMaterial = b.ShaderMaterial("BWM/Snowy", "Mantrip", m => m.SetFloat("_SnowLine", 2f));
            Material glowMaterial = b.ShaderMaterial("BWM/FairyLight", "Mantrip Lamps", m => { m.SetFloat("_Twinkle", 0.05f); m.SetFloat("_Glow", 3f); });
            var tripsRoot = new GameObject("Mine Trips");
            tripsRoot.transform.SetParent(b.Root.transform, false);
            // the hold every mantrip's stop button asks the host for travels to everyone through this script (MineControl.cs)
            Piece controlPiece = b.Empty("Mine Control", 0f, 0f, 0f);
            Component mineControl = b.AddCustomScript(controlPiece, "MineControl");
            for (int i = 0; i < Trips; i++)
            {
                var trip = new GameObject("Mantrip " + i);
                trip.transform.SetParent(tripsRoot.transform, false);
                trip.transform.position = W3(Hub + new Vector2(Mathf.Cos(i * 0.7f), Mathf.Sin(i * 0.7f)) * RingRadius, 0.17f);
                var body = new GameObject("Body");
                body.transform.SetParent(trip.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = carMesh;
                body.AddComponent<MeshRenderer>().sharedMaterial = carMaterial;
                // boxes to stand on and bump into, not the mesh: twelve moving mesh colliders would cost every frame
                foreach (var box in new[] { (new Vector3(0f, 0.04f, -0.2f), new Vector3(1.9f, 0.14f, 2.8f)), (new Vector3(0f, 0.3f, 1.95f), new Vector3(1.96f, 0.5f, 1.6f)), (new Vector3(0f, 0.3f, -2.05f), new Vector3(1.96f, 0.5f, 0.95f)),
                    (new Vector3(-0.93f, 0.25f, -0.2f), new Vector3(0.1f, 0.5f, 2.8f)), (new Vector3(0.93f, 0.25f, -0.2f), new Vector3(0.1f, 0.5f, 2.8f)) })
                {
                    BoxCollider collider = body.AddComponent<BoxCollider>();
                    collider.center = box.Item1; collider.size = box.Item2;
                }
                var lampsGo = new GameObject("Lamps");
                lampsGo.transform.SetParent(trip.transform, false);
                lampsGo.AddComponent<MeshFilter>().sharedMesh = glowMesh;
                lampsGo.AddComponent<MeshRenderer>().sharedMaterial = glowMaterial;
                if (i == 0) Preview.CloseUpsAloft(trip, "Mantrip");
                int seatNumber = 0;
                foreach (float bz in new[] { -0.95f, 0.25f })
                    foreach (int sx in new[] { -1, 1 })
                    {
                        var seat = new Piece(new GameObject("Seat " + (++seatNumber)));
                        seat.Transform.SetParent(trip.transform, false);
                        seat.Transform.localPosition = new Vector3(0.42f * sx, -0.17f + 0.52f, bz + 0.04f);
                        b.AddScript(seat, "PuzzleSeat");
                        seat.Set("PuzzleSeat", "pose", sx < 0 ? 12 : 13);      // ChairliftLeft, ChairliftRight
                        Kit.SeatClick(seat, 0.6f, 0.6f);
                        // (Kit.SeatUp as every seat: until release S the timber sets' caps crossed the tunnel 1.37 m above the
                        // floor and the seats were only 0.12 m up, or every cap went through the rider's head)
                        seat.Set("PuzzleSeat", "seatOffset", new Vector3(0f, Kit.SeatUp, 0f));
                    }
                // the stop button (release S): the game's push button on the plate at the front of the well, facing the
                // seats; alone in its own group, one push is a success, which asks the host to hold every mantrip (or let
                // them go again: MineControl, MineDriver)
                Piece stop = b.Part("Button Sim", 0f, 0f, 0f, 0f).Named("Mine Stop " + i);
                stop.Transform.SetParent(trip.transform, false);
                stop.Transform.localPosition = new Vector3(0.62f, -0.17f + 0.86f, 1.03f);
                stop.Transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                stop.Set("PuzzleSimPressSwitch", "group", "mine stop " + i);
                stop.Set("PuzzleSimPressSwitch", "activeSeconds", 1f);
                stop.Set("PuzzleSimPressSwitch", "timeoutSeconds", 4f);
                stop.On("PuzzleSimPressSwitch", "onSuccess", mineControl, "Stop", i);
                // the radio (2026-11-29, the user: "permanent radios ... so that players can click them during travel"): a mark
                // where Winter Walk puts a copy of the game's own fixed radio, trimmed to its speaker and microphone and tuned
                // to the walkie-talkies' channel (Radios); on the plate at the front of the well, the other side from the stop
                // button, facing the seats
                var radio = new GameObject("Fixed Radio Mantrip " + i);
                radio.transform.SetParent(trip.transform, false);
                radio.transform.localPosition = new Vector3(-0.45f, -0.17f + 0.62f, 0.98f);
                radio.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        lampPlaces.Clear(); lampPlaces.AddRange(lamps);
        Save();
        Debug.Log("[BWM] Winter Isle mine: the mouths' caps' sides stop short of the bore at " + capShort + " sides");
        Debug.Log("[BWM] Winter Isle mine: " + Stations.Count + " stations and the hall on a round of " + Sdk.F(trackLength) + " m (" + Sdk.F(tunnelLength) + " m of it in " + runs + " tunnels, "
            + (sheds * Step).ToString("0") + " m under sheds), floor from " + Sdk.F(lowest) + " m to " + Sdk.F(Floor) + " m, least rock overhead " + Sdk.F(leastCover) + " m; " + crossCuts + " cross-cuts, "
            + sets + " timber sets, " + lamps.Count + " lamps, " + gatePlaces.Count + " gates, " + Trips + " mantrips");
        Yard(b, root, heightAt);
    }

    // The mining yard round the mine tower (whose headframe The Tree builds, at Tower): a coal tipple on a trestle over a
    // short siding with three loaded tubs on it, heaps of coal under snow, the lamp house with its lit windows, a sign
    // with the crossed pick and hammer, barrels and a stack of pit props, and lights strung round it all
    static void Yard(PuzzleBuilder b, Vector3 root, Func<Vector2, float> heightAt)
    {
        if (Stations.Count == 0) return;
        Vector2 away = -TowerFacing, along = new Vector2(TowerFacing.y, -TowerFacing.x);
        Vector2 Y(float out_, float side) => Tower + away * out_ + along * side;
        Vector3 G(Vector2 q, float up = 0f) => new Vector3(q.x - root.x, heightAt(q) + up - root.y, q.y - root.z);
        float yaw = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg, facing = Mathf.Atan2(TowerFacing.x, TowerFacing.y) * Mathf.Rad2Deg;
        var mb = new MeshBuilder();
        var glow = new MeshBuilder();
        Color timber = new Color(0.45f, 0.31f, 0.19f), iron = new Color(0.22f, 0.22f, 0.25f), rust = new Color(0.45f, 0.22f, 0.12f), coal = new Color(0.08f, 0.08f, 0.09f);
        // the siding: two rails on sleepers, parallel to the line, with three tubs on it
        Vector2 sidingA = Y(6f, -11f), sidingB = Y(6f, 11f);
        for (float t = 0f; t <= 1.001f; t += 1f / 22f)
            Kit.AddBox(mb, G(Vector2.Lerp(sidingA, sidingB, t), -0.05f), new Vector3(1.5f, 0.12f, 0.22f), timber * 0.8f, yaw + 90f);
        foreach (int sgn in new[] { -1, 1 })
        {
            Vector2 ra = sidingA + away * (sgn * 0.45f), rb = sidingB + away * (sgn * 0.45f);
            Kit.AddBox(mb, (G(ra, 0.07f) + G(rb, 0.07f)) * 0.5f, new Vector3(0.07f, 0.1f, (rb - ra).magnitude), iron, yaw);
        }
        for (int i = 0; i < 3; i++)
        {
            Vector2 tub = Vector2.Lerp(sidingA, sidingB, 0.2f + i * 0.17f);
            Vector3 f = G(tub, 0.12f);
            Kit.AddBox(mb, f + Vector3.up * 0.25f, new Vector3(0.95f, 0.65f, 1.4f), rust * (0.9f + 0.1f * i), yaw);      // the tub
            Kit.AddBox(mb, f + Vector3.up * 0.88f, new Vector3(0.85f, 0.18f, 1.25f), coal, yaw);                          // its load
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Kit.AddBox(mb, f + Quaternion.Euler(0f, yaw, 0f) * new Vector3(sx * 0.48f, 0f, sz * 0.45f), new Vector3(0.08f, 0.3f, 0.3f), iron, yaw);      // wheels
        }
        // the tipple: a timber trestle over the siding's far end with a hopper on it and a chute down to the tubs
        Vector2 tip = Y(6f, 8f);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Kit.AddBox(mb, G(tip + away * (sx * 1.4f) + along * (sz * 1.6f)), new Vector3(0.3f, 4.2f, 0.3f), timber, yaw);
        Kit.AddBox(mb, G(tip, 4.2f), new Vector3(3.4f, 0.25f, 3.8f), timber * 0.85f, yaw);
        Kit.AddBox(mb, G(tip, 4.45f), new Vector3(2.4f, 1.6f, 2.4f), timber * 0.75f, yaw);                       // the hopper
        Kit.AddBox(mb, G(tip, 6.05f), new Vector3(2.9f, 0.2f, 2.9f), new Color(0.55f, 0.16f, 0.13f), yaw);      // its roof
        Kit.AddBox(mb, G(tip - along * 1.6f, 2.4f), new Vector3(0.7f, 0.25f, 2.2f), iron, yaw + 25f);           // the chute
        // coal heaps, black under a cap of snow
        Material coalMaterial = b.ShaderMaterial("BWM/Snowy", "Coal", m => m.SetColor("_Tint", new Color(0.12f, 0.12f, 0.13f)));
        foreach (var (o, sd, r, h) in new[] { (11f, 6f, 3.2f, 1.8f), (12.5f, 10f, 2.4f, 1.3f), (13f, 2f, 2.0f, 1.0f) })
        {
            Vector2 at = Y(o, sd);
            Piece heap = b.MeshPiece("Coal Heap", Kit.Mound(r, h, (int)(o * 7 + sd), 8, 18), coalMaterial, true);
            heap.Transform.position = b.Root.transform.position + G(at, -0.1f);
        }
        // the lamp house: a cabin facing the line, its windows lit. It stands clear of the line: at its old fixed
        // place (11 m out, 7 m along) the tunnel beyond the station turned under it, and the shed's mouth stood in the
        // cabin's corner (the user, 2026-11-28: "one of the mine entrances overlapping with a cabin"). The first of
        // these places 9.5 m or more from every point of the line is taken.
        Vector2 house = Y(11f, -7f);
        float houseClear = 0f;
        foreach (var (o, sd) in new[] { (11f, -7f), (14f, -9f), (17f, -7f), (15f, -14f), (20f, -10f), (21f, -3f), (24f, -8f), (18f, -18f), (26f, 0f), (28f, -12f) })
        {
            Vector2 at = Y(o, sd);
            float least = float.MaxValue;
            foreach (Vector3 q in line) least = Mathf.Min(least, (new Vector2(q.x, q.z) - at).magnitude);
            if (least > houseClear) { houseClear = least; house = at; }
            if (least >= 9.5f) break;
        }
        Debug.Log("[BWM] Winter Isle mine: the lamp house stands " + Sdk.F(houseClear) + " m from the line");
        var houseMesh = new MeshBuilder();      // its own mesh, so the lamps inside light it (a mesh takes four lights)
        Kit.FitCabin(b, Kit.AddCabin(houseMesh, glow, G(house, -0.05f), new Vector2(5f, 6.5f), facing, 6061), "Lamp House", root);
        WinterIslePuzzle.Lamp(root + Kit.AddPorchLamp(houseMesh, glow, G(house, -0.05f), new Vector2(5f, 6.5f), facing), 0.8f);
        b.MeshPiece("Cabin Lamp House", houseMesh.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), false);
        // the sign: a red board on two posts by the siding, a pick and a hammer crossed on it
        Vector2 sign = Y(2.5f, -12f);
        Vector3 sf = G(sign);
        Quaternion st = Quaternion.Euler(0f, facing, 0f);
        Kit.AddBox(mb, sf + st * new Vector3(-1.1f, 0f, 0f), new Vector3(0.16f, 2.6f, 0.16f), timber, facing);
        Kit.AddBox(mb, sf + st * new Vector3(1.1f, 0f, 0f), new Vector3(0.16f, 2.6f, 0.16f), timber, facing);
        Kit.AddBox(mb, sf + st * new Vector3(0f, 1.5f, 0.1f), new Vector3(2.4f, 1.0f, 0.1f), new Color(0.6f, 0.12f, 0.1f), facing);
        Kit.AddBox(mb, sf + st * new Vector3(0f, 1.62f, 0.17f), new Vector3(0.08f, 0.75f, 0.04f), new Color(0.9f, 0.86f, 0.76f), facing + 0f);      // the handles
        Kit.AddBox(mb, sf + st * new Vector3(0f, 1.62f, 0.18f) + Vector3.up * 0.0f, new Vector3(0.75f, 0.08f, 0.04f), new Color(0.9f, 0.86f, 0.76f), facing);
        Kit.AddBox(mb, sf + st * new Vector3(-0.3f, 2.25f, 0.19f), new Vector3(0.45f, 0.12f, 0.05f), new Color(0.9f, 0.86f, 0.76f), facing);      // the pick's head
        Kit.AddBox(mb, sf + st * new Vector3(0.35f, 1.48f, 0.19f), new Vector3(0.12f, 0.3f, 0.05f), new Color(0.9f, 0.86f, 0.76f), facing);       // the hammer's
        // barrels and a stack of pit props by the lamp house
        // (beside the house's wall and behind it: the house can be walked into now, and two of the barrels stood in its
        // doorway, the props through its back wall)
        for (int i = 0; i < 4; i++) Kit.AddDisc(mb, G(house - along * 3.15f + away * (-2.2f + i * 0.7f)), 0.32f, 0.9f, i % 2 == 0 ? rust : iron, 12);
        for (int i = 0; i < 9; i++)
        {
            int row = i < 4 ? 0 : i < 7 ? 1 : 2;
            int inRow = row == 0 ? i : row == 1 ? i - 4 : i - 7;
            Vector2 prop = house + away * 5.3f + along * (-0.5f + inRow * 0.32f + row * 0.16f);
            Kit.AddBox(mb, G(prop, 0.15f + row * 0.28f), new Vector3(0.28f, 0.28f, 3f), timber * 1.1f, facing);
        }
        for (int i = 0; i < 10; i++)      // the posts for the lights strung round the yard (below)
        {
            float a = Mathf.PI * 2f * i / 10f;
            Kit.AddBox(mb, G(Y(8f, 0f) + away * (Mathf.Cos(a) * 9f) + along * (Mathf.Sin(a) * 14f)), new Vector3(0.12f, 2.68f, 0.12f), timber);
        }
        b.MeshPiece("Mining Yard", mb.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"), true);
        b.MeshPiece("Mining Yard Windows", glow.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Lantern Glow", m => { m.SetFloat("_Twinkle", 0.12f); m.SetFloat("_Glow", 2.2f); m.SetFloat("_Speed", 3.1f); }), false);
        // lights strung round the yard on posts
        var ring = new List<Vector3>();
        for (int i = 0; i <= 10; i++)
        {
            float a = Mathf.PI * 2f * i / 10f;
            Vector2 q = Y(8f, 0f) + away * (Mathf.Cos(a) * 9f) + along * (Mathf.Sin(a) * 14f);
            ring.Add(new Vector3(q.x - root.x, heightAt(q) + 2.6f - root.y, q.y - root.z));      // (from the island's own heights: the framework's ground is last build's)
        }
        Kit.LightString(b, "Yard Lights", ring, 0.35f, 0.5f, false, false, 61);
    }
}
