// The Dino Fight Club (a puzzle pack, under the ground in the mine's hall; 2026-12-10).
//
// The user (2026-11-29): "at the large area of the mine, add a 'dinosaur fight club' where players can bet on which
// dinosaur will win in combat. If a player guesses correctly, they are rewarded with an item. The fights happen every 60s
// regardless of player interaction". Then (2026-12-10): "re-work the fight club so that the dinosaurs have actually combat
// animations, damage indicators, and interact in a semi-realistic fashion rather than just ramming into each other
// repeatedly. You can make the arena bigger, and make the betting more intuitive with actual rewards i.e. items, and if a
// player wins three times in a row, they get a gourd!" It was part of the Dinosaurs pack until then; it is a puzzle of its
// own now so that it can hold a gourd.
//
// In the mine's hall (WinterIsleMine.Hub, its floor at WinterIsleMine.Floor), on the bearing furthest from where the line
// comes in. The root is the arena's middle, turned so that local +z looks at the hall's middle and +x runs round the hall
// from Red's end to Blue's; everything is placed in that frame (onGround false, heights over the hall's floor).
//  - The ring: an oval of sand ARENA x 2 x Bz, fenced (1.15 m: nobody jumps in), Red Horn's corner at -CornerX, Blue
//    Plates' at +CornerX. The fighters (parts as the wandering dinosaurs, FighterScale) have no colliders.
//  - A bet post beyond each end: a podium with a big button ("Fight Bet Red" / "Fight Bet Blue": empties whose scale is the
//    box a player's use ray must meet), the fighter's name board, four pips (how many have backed it), a ring that lights
//    on a player's own PC round the button they backed, a gold lamp for the winner and a prize tray.
//  - The scoreboard behind the ring: the club's name, both fighters' life bars and numbers, their form (one to five pips),
//    the betting clock (twelve lamps going out), three gold streak lamps (each PC shows its own player's), and the lamps
//    green (bets open) and red (fighting).
//  - The prize wall (the game's own tools and six golden trophies) and the start corner with the gourd's vice.
//  - Kept switched off for Winter Walk to copy: the life bars over the fighters, digits (scoreboard and the numbers that
//    jump off a hit), sparks and dust, and the sounds (tools\fightsound.py).
// Winter Walk's FightClub.cs runs it all; FightClubControl (PuzzleScripts) carries the host's word and the players' bets,
// and wins the puzzle (the gourd) for the first player in a save to back the winner three times in a row.
// Build WinterIsle first: the hall's ways in are read from WinterIsle.mineline.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class FightClubPuzzle : PuzzleDef
{
    public override string Name => "FightClub";
    public override Vector2 Footprint => new Vector2(30f, 12f);
    public override Vector2? FixedSite => Placed().centre;
    public override bool Underground => true;
    public override float? FixedHeight => WinterIsleMine.Floor;
    public override float Yaw => Placed().yaw;

    public const float Centre = 19.8f;                  // the arena's middle from the hall's middle
    public const float A = 12f, Bz = 4.8f;              // the oval's half-length (round the hall) and half-width
    public const float CornerX = 7.8f, FighterScale = 1.2f;
    public const float PostX = 14.2f, PostZ = 1.0f;     // the bet posts' middles
    public const float BoardZ = -5.18f;                  // the scoreboard's face
    const float PrizeBearing = 44f, CornerBearing = -50f;
    static readonly int[] Tools = { 2, 2, 5, 5, 4, 4, 9, 19, 8, 29, 3, 20, 7 };      // PuzzleVanillaItemType: torches, binoculars, walkie-talkies, megaphone, compass, laser, night vision, radio, flare gun, clock
    const int Trophies = 6;

    static Color B(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f).linear;

    // ---- where: the bearing from the hall's middle furthest from the line's ways in ----
    static (Vector2 centre, float yaw, float bearing, float gap)? placed;
    static (Vector2 centre, float yaw, float bearing, float gap) Placed()
    {
        if (placed.HasValue) return placed.Value;
        Vector2 hub = WinterIsleMine.Hub;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        string file = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.mineline"));
        if (!System.IO.File.Exists(file)) throw new System.Exception("FightClub: no WinterIsle.mineline: build WinterIsle first (the fight club stands in the mine's hall)");
        var ways = new List<float>();
        foreach (string row in System.IO.File.ReadAllLines(file))
        {
            string[] f = row.Split(' ');
            if (f.Length < 5 || f[0] == "L" || f[0].StartsWith("#")) continue;
            var at = new Vector2(float.Parse(f[0], inv), float.Parse(f[2], inv));
            float r = (at - hub).magnitude;
            if (r > WinterIsleMine.RingRadius + 2.5f && r < WinterIsleMine.HallRadius + 3f) ways.Add(Mathf.Atan2(at.y - hub.y, at.x - hub.x) * Mathf.Rad2Deg);
        }
        float bearing = 0f, gap = -1f;
        for (int k = 0; k < 72; k++)
        {
            float a = k * 5f, least = 180f;
            foreach (float w in ways) least = Mathf.Min(least, Mathf.Abs(Mathf.DeltaAngle(a, w)));
            if (least > gap) { gap = least; bearing = a; }
        }
        // the club spans about 60 degrees either way of its bearing (the prize wall at 44, the start corner at 50)
        if (gap < 66f) throw new System.Exception("FightClub: no room in the mine's hall (the line's ways in come within " + gap.ToString("0", inv) + " degrees of every bearing)");
        float br = bearing * Mathf.Deg2Rad;
        Vector2 u = new Vector2(Mathf.Cos(br), Mathf.Sin(br));
        Vector2 centre = hub + u * Centre;
        float yaw = Mathf.Atan2(-u.x, -u.y) * Mathf.Rad2Deg;      // local +z towards the hub
        placed = (centre, yaw, bearing, gap);
        return placed.Value;
    }

    // a point of the hall in the club's frame: phi degrees round from the arena's bearing, r metres from the hall's middle
    static Vector2 P(float phi, float r) { float a = phi * Mathf.Deg2Rad; return new Vector2(r * Mathf.Sin(a), Centre - r * Mathf.Cos(a)); }

    // nothing may stand in the mantrips' way (their ring at RingRadius) or through the hall's wall and dome
    static float worst; static string worstWhat;
    static void Check(Mesh mesh, Vector3 offset, string what)
    {
        foreach (Vector3 v0 in mesh.vertices)
        {
            Vector3 v = v0 + offset;
            float r = new Vector2(v.x, v.z - Centre).magnitude;
            float wall = v.y < 4.4f ? 25.8f : v.y < 8f ? Mathf.Lerp(25.8f, 23.8f, (v.y - 4.4f) / 3.6f) : Mathf.Lerp(23.8f, 18.8f, (v.y - 8f) / 3f);
            float bad = Mathf.Max(r - wall, v.y < 3.2f ? 14.2f - r : 0f);
            if (bad > worst) { worst = bad; worstWhat = what + " at " + Sdk.F(v.x) + ", " + Sdk.F(v.y) + ", " + Sdk.F(v.z); }
        }
    }

    PuzzleBuilder b;
    Material bare, glow, bulbs;
    GameObject Put(string name, MeshBuilder mb, Material mat, bool collider, Transform parent = null)
    {
        Mesh mesh = mb.ToMesh();
        Piece p = b.MeshPiece(name, mesh, mat, collider);
        if (parent != null) p.Transform.SetParent(parent, false);
        p.Transform.localPosition = Vector3.zero; p.Transform.localRotation = Quaternion.identity;
        if (parent == null) Check(mesh, Vector3.zero, name);
        return p.Go;
    }
    GameObject Marker(string name, Vector3 at, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent != null ? parent : b.Root.transform, false);
        go.transform.localPosition = at;
        return go;
    }

    // a glowing box (BWM/FairyLight), turned by yaw about the up axis
    static void Glow(MeshBuilder mb, Vector3 c, Vector3 size, Color col, float yaw = 0f, float phase = 0f) => Kit.AddGlow(mb, c, size, yaw, col, phase);
    // a glowing quad facing 'outward' (BWM/FairyLight reads uv.x 1 as lit)
    static void GQuad(MeshBuilder mb, Vector3 a, Vector3 bq, Vector3 c, Vector3 d, Vector3 outward, Color col, bool lit = true)
    {
        var uv = new Vector2(lit ? 1f : 0f, 0f);
        if (Vector3.Dot(Vector3.Cross(d - a, bq - a), outward) >= 0f) mb.QuadUV(a, bq, c, d, uv, uv, uv, uv, col, col, col, col);
        else mb.QuadUV(a, d, c, bq, uv, uv, uv, uv, col, col, col, col);
    }
    // an upright glowing disc facing +z (a lamp's lens): an octagonal slab
    static void Lens(MeshBuilder mb, Vector3 c, float r, Color col, float depth = 0.04f)
    {
        const int n = 10;
        for (int k = 0; k < n; k++)
        {
            float a0 = 2f * Mathf.PI * k / n, a1 = 2f * Mathf.PI * (k + 1) / n;
            Vector3 p0 = c + new Vector3(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, depth * 0.5f), p1 = c + new Vector3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, depth * 0.5f);
            Vector3 q0 = p0 - new Vector3(0f, 0f, depth), q1 = p1 - new Vector3(0f, 0f, depth);
            Vector3 cf = c + new Vector3(0f, 0f, depth * 0.5f);
            GQuad(mb, cf, p0, p1, p1, Vector3.forward, col);
            GQuad(mb, p0, p1, q1, q0, (p0 + p1) * 0.5f - c, col);
        }
    }
    // a dark round backing for a lamp (so it reads as a lamp when it is off)
    static void Socket(MeshBuilder mb, Vector3 c, float r)
    {
        const int n = 10; Color col = new Color(0.06f, 0.055f, 0.05f);
        Vector3 cf = c + new Vector3(0f, 0f, 0.012f);
        for (int k = 0; k < n; k++)
        {
            float a0 = 2f * Mathf.PI * k / n, a1 = 2f * Mathf.PI * (k + 1) / n;
            DinosaursPuzzle.Quad(mb, cf, cf + new Vector3(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 0f), cf + new Vector3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0f), cf + new Vector3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0f), Vector3.forward, col);
        }
    }
    // a glowing upright cylinder (the bet buttons)
    static void GlowDrum(MeshBuilder mb, Vector3 foot, float r, float h, Color col, bool lit)
    {
        const int n = 14;
        Vector3 top = foot + Vector3.up * h;
        for (int k = 0; k < n; k++)
        {
            float a0 = 2f * Mathf.PI * k / n, a1 = 2f * Mathf.PI * (k + 1) / n;
            Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r, d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r;
            GQuad(mb, foot + d0, top + d0, top + d1, foot + d1, d0 + d1, col, lit);
            GQuad(mb, top, top + d0, top + d1, top + d1, Vector3.up, col * 1.15f, lit);
        }
    }

    // a seven-segment digit, centred on c, facing +z
    static readonly string[] Segs = { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg" };
    static void Digit(MeshBuilder mb, int d, Vector3 c, float w, float h, float t, Color col)
    {
        float hx = w / 2f - t / 2f, hy = h / 2f - t / 2f;
        foreach (char s in Segs[d])
        {
            Vector3 at; Vector3 size;
            switch (s)
            {
                case 'a': at = new Vector3(0f, hy, 0f); size = new Vector3(w - t * 1.2f, t, t * 0.5f); break;
                case 'd': at = new Vector3(0f, -hy, 0f); size = new Vector3(w - t * 1.2f, t, t * 0.5f); break;
                case 'g': at = Vector3.zero; size = new Vector3(w - t * 1.2f, t, t * 0.5f); break;
                case 'f': at = new Vector3(-hx, hy / 2f, 0f); size = new Vector3(t, hy - t * 0.6f, t * 0.5f); break;
                case 'b': at = new Vector3(hx, hy / 2f, 0f); size = new Vector3(t, hy - t * 0.6f, t * 0.5f); break;
                case 'e': at = new Vector3(-hx, -hy / 2f, 0f); size = new Vector3(t, hy - t * 0.6f, t * 0.5f); break;
                default: at = new Vector3(hx, -hy / 2f, 0f); size = new Vector3(t, hy - t * 0.6f, t * 0.5f); break;
            }
            Glow(mb, c + at, size, col);
        }
    }

    public override void Build(PuzzleBuilder builder)
    {
        b = builder;
        worst = 0f; worstWhat = null;
        bare = IsleKit.Bare(b);
        glow = b.ShaderMaterial("BWM/FairyLight", "Fight Glow", m => { m.SetFloat("_Twinkle", 0f); m.SetFloat("_Glow", 2.2f); });
        bulbs = b.ShaderMaterial("BWM/FairyLight", "Fight Bulbs", m => { m.SetFloat("_Twinkle", 0.35f); m.SetFloat("_Glow", 2.4f); m.SetFloat("_Speed", 2.2f); });
        var place = Placed();
        Color sand = B(204, 178, 126), sandDark = B(176, 150, 104), wood = B(120, 82, 48), darkWood = B(70, 48, 30), red = B(196, 36, 32), blue = B(40, 76, 190),
            gold = B(250, 196, 70), brass = B(170, 130, 60), iron = B(52, 52, 56);

        Ring(sand, sandDark, wood, darkWood, red, blue, gold);
        foreach (int side in new[] { -1, 1 }) BetPost(side, side < 0 ? "Red" : "Blue", side < 0 ? red : blue, wood, darkWood, brass, gold);
        Scoreboard(darkWood, wood, red, blue, gold);
        PrizeWall(wood, darkWood, gold, brass);
        Fighters(red, blue);
        Store(red, blue, gold, sand);

        // the gourd's corner (the start switch only lights its lamp: the club runs every minute whatever it says)
        Vector2 corner = P(CornerBearing, 22.8f);
        IsleKit.StartCorner(b, corner.x, corner.y, -CornerBearing, true, 0f, false);

        // the lights (RoomLights: real lamps within 70 m of the camera)
        void Light(string name, Vector3 at) => Marker("Room Light FightClub " + name, at);
        Light("RingA FFD9A6 17.0 1.7", new Vector3(-6.5f, 7f, 0f));
        Light("RingB FFD9A6 17.0 1.7", new Vector3(6.5f, 7f, 0f));
        Light("Board FFE4BC 9.0 1.0", new Vector3(0f, 5.2f, -2.4f));
        Light("Red FF9E8E 8.0 1.0", new Vector3(-PostX, 3.4f, PostZ + 1.4f));
        Light("Blue A2BAFF 8.0 1.0", new Vector3(PostX, 3.4f, PostZ + 1.4f));
        Vector2 pw = P(PrizeBearing, 22.6f);
        Light("Prizes FFE6BA 7.0 1.0", new Vector3(pw.x, 3.2f, pw.y));
        Vector2 sc = P(CornerBearing, 21.2f);
        Light("Gourd FFE6BA 7.0 0.9", new Vector3(sc.x, 3.4f, sc.y));

        var control = new Piece(Marker("Fight Club Control", new Vector3(0f, 2f, 0f)));
        b.AddCustomScript(control, "FightClubControl");

        if (worst > 0.01f) throw new System.Exception("FightClub: " + worstWhat + " stands " + Sdk.F(worst) + " m into the mantrips' way or the hall's wall");
        Debug.Log("[BWM] FightClub: in the mine's hall at " + Sdk.F(place.centre.x) + ", " + Sdk.F(place.centre.y) + " (bearing " + Sdk.F(place.bearing) + " from the hall's middle, "
            + Sdk.F(place.gap) + " degrees from the line's ways in); the ring " + Sdk.F(2f * A) + " x " + Sdk.F(2f * Bz) + " m, " + Tools.Length + " tools and " + Trophies + " trophies to win");
    }

    // ---- the ring ----
    void Ring(Color sand, Color sandDark, Color wood, Color darkWood, Color red, Color blue, Color gold)
    {
        const int N = 72;
        Vector3 E(float t, float grow = 0f) => new Vector3((A + grow) * Mathf.Cos(t), 0f, (Bz + grow) * Mathf.Sin(t));
        // the sand in four quarters (a mesh drawn forward takes four lights: as one oval it shared four)
        for (int q = 0; q < 4; q++)
        {
            var mb = new MeshBuilder();
            for (int k = q * N / 4; k < (q + 1) * N / 4; k++)
            {
                float t0 = 2f * Mathf.PI * k / N, t1 = 2f * Mathf.PI * (k + 1) / N;
                Vector3 a = E(t0) + Vector3.up * 0.06f, c = E(t1) + Vector3.up * 0.06f, mid = Vector3.up * 0.06f;
                Vector3 a2 = E(t0, -1.4f) + Vector3.up * 0.06f, c2 = E(t1, -1.4f) + Vector3.up * 0.06f;
                DinosaursPuzzle.Quad(mb, mid, a2, c2, c2, Vector3.up, sand);
                DinosaursPuzzle.Quad(mb, a2, a, c, c2, Vector3.up, sandDark);      // trodden darker round the edge
                DinosaursPuzzle.Quad(mb, E(t0), E(t1), c, a, E((t0 + t1) / 2f), sandDark);
            }
            // the corners' marks: a disc of the team's colour in the sand
            if (q == 1) Kit.AddDisc(mb, new Vector3(-CornerX, 0.06f, 0f), 1.5f, 0.01f, red * 0.8f, 28);
            if (q == 0) Kit.AddDisc(mb, new Vector3(CornerX, 0.06f, 0f), 1.5f, 0.01f, blue * 0.8f, 28);
            Put("Fight Sand " + (q + 1), mb, bare, true);
        }
        // the fence: boards, a top rail and posts, in four pieces; bulbs on the posts
        var bulbMesh = new MeshBuilder();
        Color[] bulbCols = { new Color(1f, 0.15f, 0.1f), new Color(0.2f, 1f, 0.3f), new Color(1f, 0.75f, 0.25f) };
        for (int q = 0; q < 4; q++)
        {
            var mb = new MeshBuilder();
            for (int k = q * N / 4; k < (q + 1) * N / 4; k++)
            {
                float t0 = 2f * Mathf.PI * k / N, t1 = 2f * Mathf.PI * (k + 1) / N;
                Vector3 a = E(t0, 0.06f), c = E(t1, 0.06f), mid = (a + c) / 2f, dir = c - a;
                float yaw = Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg;
                Kit.AddBox(mb, mid, new Vector3(dir.magnitude + 0.03f, 1.15f, 0.1f), k % 2 == 0 ? wood : wood * 0.9f, yaw);
                Kit.AddBox(mb, mid + Vector3.up * 1.1f, new Vector3(dir.magnitude + 0.05f, 0.08f, 0.2f), darkWood, yaw);
                // (detail, 2026-12-11: the boards' joints on both faces, a rounded handrail on the rail, a kick board)
                Vector3 along = dir.normalized;
                foreach (float f in new[] { -0.17f, 0.17f })
                    Kit.AddBox(mb, mid + along * (dir.magnitude * f) + Vector3.up * 0.06f, new Vector3(0.014f, 1.02f, 0.104f), darkWood * 0.75f, yaw);
                Shapes.Cyl(mb, a + Vector3.up * 1.2f - along * 0.02f, c + Vector3.up * 1.2f + along * 0.02f, 0.045f, 0.045f, darkWood * 1.15f, 8, false, false);
                Kit.AddBox(mb, mid, new Vector3(dir.magnitude + 0.03f, 0.16f, 0.13f), darkWood * 0.85f, yaw);
                if (k % 4 == 0)
                {
                    Vector3 post = E(t0, 0.16f);
                    Kit.AddBox(mb, post, new Vector3(0.18f, 1.36f, 0.18f), darkWood, yaw);
                    Shapes.Cyl(mb, post, post + Vector3.up * 0.12f, 0.15f, 0.14f, darkWood * 0.75f, 10);
                    Shapes.Cyl(mb, post + Vector3.up * 1.18f, post + Vector3.up * 1.22f, 0.12f, 0.12f, gold, 10);
                    Shapes.Cyl(mb, post + Vector3.up * 1.34f, post + Vector3.up * 1.37f, 0.13f, 0.13f, gold, 10);
                    Glow(bulbMesh, post + Vector3.up * 1.45f, new Vector3(0.13f, 0.17f, 0.13f), bulbCols[(k / 4) % 3], 0f, k * 0.7f);
                }
            }
            Put("Fight Fence " + (q + 1), mb, bare, true);
        }
        Put("Fight Fence Bulbs", bulbMesh, bulbs, false);
    }

    // ---- a bet post beyond one end of the ring ----
    void BetPost(int side, string team, Color colour, Color wood, Color darkWood, Color brass, Color gold)
    {
        float x = side * PostX, z = PostZ;
        var mb = new MeshBuilder();
        Kit.AddBox(mb, new Vector3(x, 0f, z), new Vector3(1.0f, 0.92f, 0.86f), darkWood);                         // the podium
        Kit.AddBox(mb, new Vector3(x, 0.92f, z), new Vector3(1.1f, 0.06f, 0.96f), brass);                          // its brass top
        Kit.AddBox(mb, new Vector3(x, 0.05f, z + 0.44f), new Vector3(0.9f, 0.6f, 0.02f), colour * 0.75f);          // a panel of the team's colour
        // (detail, 2026-12-11: a plinth, panels on the sides and back, brass corners; a gold frame round the name board,
        // gold finials on its posts)
        Kit.AddBox(mb, new Vector3(x, 0f, z), new Vector3(1.06f, 0.1f, 0.92f), darkWood * 0.7f);
        foreach (int s in new[] { -1, 1 })
        {
            Kit.AddBox(mb, new Vector3(x + s * 0.505f, 0.2f, z), new Vector3(0.012f, 0.55f, 0.62f), darkWood * 0.75f);
            foreach (int t in new[] { -1, 1 }) Kit.AddBox(mb, new Vector3(x + s * 0.49f, 0.1f, z + t * 0.42f), new Vector3(0.04f, 0.82f, 0.04f), brass);
        }
        Kit.AddBox(mb, new Vector3(x, 0.2f, z - 0.435f), new Vector3(0.75f, 0.55f, 0.012f), darkWood * 0.75f);
        // the name board behind it, on two posts, with four pips under it
        float bz = z - 0.75f;
        foreach (int s in new[] { -1, 1 }) Kit.AddBox(mb, new Vector3(x + s * 0.95f, 0f, bz), new Vector3(0.12f, 3.0f, 0.12f), darkWood);
        Kit.AddBox(mb, new Vector3(x, 1.6f, bz - 0.05f), new Vector3(2.0f, 1.25f, 0.06f), darkWood);
        for (int k = 0; k < 4; k++) Socket(mb, new Vector3(x - 0.48f + k * 0.32f, 1.78f, bz - 0.02f), 0.1f);
        Socket(mb, new Vector3(x, 3.05f, bz - 0.02f), 0.2f);
        Kit.AddBox(mb, new Vector3(x, 2.9f, bz - 0.05f), new Vector3(0.6f, 0.32f, 0.06f), darkWood);
        Kit.AddBox(mb, new Vector3(x, 2.85f, bz - 0.05f), new Vector3(2.1f, 0.05f, 0.09f), gold);
        Kit.AddBox(mb, new Vector3(x, 1.55f, bz - 0.05f), new Vector3(2.1f, 0.05f, 0.09f), gold);
        foreach (int s in new[] { -1, 1 })
        {
            Kit.AddBox(mb, new Vector3(x + s * 1.03f, 1.55f, bz - 0.05f), new Vector3(0.05f, 1.35f, 0.09f), gold);
            Shapes.Ball(mb, new Vector3(x + s * 0.95f, 3.07f, bz), 0.075f, gold, 10, 6);
        }
        // the prize tray before the podium
        Kit.AddBox(mb, new Vector3(x, 0f, z + 1.5f), new Vector3(1.3f, 0.12f, 0.9f), wood);
        foreach (int s in new[] { -1, 1 }) Kit.AddBox(mb, new Vector3(x + s * 0.62f, 0.12f, z + 1.5f), new Vector3(0.06f, 0.1f, 0.9f), darkWood);
        foreach (int s in new[] { -1, 1 }) Kit.AddBox(mb, new Vector3(x, 0.12f, z + 1.5f + s * 0.42f), new Vector3(1.3f, 0.1f, 0.06f), darkWood);
        Put("Bet Post " + team, mb, bare, true);
        IsleKit.PaintedWords(b, "Bet Words " + team, "Bet" + team, x, bz - 0.01f, 0f, 1.75f, 2.0f, 0.56f, false, 0f, true);

        var on = new MeshBuilder(); GlowDrum(on, new Vector3(x, 0.98f, z), 0.3f, 0.14f, colour * 1.6f, true);
        Put("Bet Button " + team + " On", on, glow, false);
        var off = new MeshBuilder(); GlowDrum(off, new Vector3(x, 0.98f, z), 0.3f, 0.14f, colour * 0.55f, false);
        Put("Bet Button " + team + " Off", off, bare, true).SetActive(false);
        Marker("Fight Bet " + team, new Vector3(x, 1.06f, z)).transform.localScale = new Vector3(0.9f, 0.5f, 0.9f);
        var ring = new MeshBuilder();
        for (int k = 0; k < 4; k++)
        {
            float yaw = k * 90f; Vector2 o = IsleKit.Turn(0f, 0.53f, yaw);
            Glow(ring, new Vector3(x + o.x, 0.97f, z + o.y), new Vector3(1.1f, 0.05f, 0.05f), new Color(1f, 0.95f, 0.75f), yaw);
        }
        Put("Your Bet " + team, ring, glow, false).SetActive(false);
        for (int k = 0; k < 4; k++)
        {
            var pip = new MeshBuilder(); Lens(pip, new Vector3(x - 0.48f + k * 0.32f, 1.78f, bz), 0.085f, colour * 1.8f);
            Put("Bet Pip " + team + " " + (k + 1), pip, glow, false).SetActive(false);
        }
        var win = new MeshBuilder(); Lens(win, new Vector3(x, 3.05f, bz), 0.18f, gold * 1.6f);
        Put("Win Lamp " + team, win, glow, false).SetActive(false);
        Marker("Prize Tray " + team, new Vector3(x, 0.45f, z + 1.5f));
    }

    // ---- the scoreboard behind the ring ----
    void Scoreboard(Color darkWood, Color wood, Color red, Color blue, Color gold)
    {
        float z = BoardZ;
        var mb = new MeshBuilder();
        foreach (int s in new[] { -1, 1 }) Kit.AddBox(mb, new Vector3(s * 2.5f, 0f, z - 0.12f), new Vector3(0.18f, 5.0f, 0.18f), darkWood);
        Kit.AddBox(mb, new Vector3(0f, 2.25f, z - 0.08f), new Vector3(4.9f, 2.75f, 0.08f), darkWood);
        Kit.AddBox(mb, new Vector3(0f, 4.98f, z - 0.06f), new Vector3(5.0f, 0.08f, 0.22f), wood);
        // (detail, 2026-12-11: a gold edge under the board, gold finials, a crest with a star, a garland along the top)
        Kit.AddBox(mb, new Vector3(0f, 2.2f, z - 0.06f), new Vector3(4.96f, 0.06f, 0.12f), gold);
        foreach (int s in new[] { -1, 1 }) Shapes.Ball(mb, new Vector3(s * 2.5f, 5.1f, z - 0.12f), 0.1f, gold, 10, 6);
        Kit.AddBox(mb, new Vector3(0f, 5.06f, z - 0.08f), new Vector3(1.2f, 0.16f, 0.06f), darkWood);
        Buildings.Star(mb, new Vector3(0f, 5.42f, z - 0.08f), Vector3.forward, Vector3.up, 0.2f, 0.05f, gold);
        Shapes.Cyl(mb, new Vector3(-2.4f, 4.93f, z + 0.06f), new Vector3(2.4f, 4.93f, z + 0.06f), 0.035f, 0.035f, new Color(0.1f, 0.3f, 0.14f), 7);
        for (int k = 0; k < 16; k++) Shapes.Ball(mb, new Vector3(-2.25f + k * 0.3f, 4.88f, z + 0.06f), 0.025f, Kit.BulbColors[k % Kit.BulbColors.Length], 5, 3);
        // the bars' troughs, the numbers' and pips' sockets
        foreach (int s in new[] { -1, 1 })
        {
            Kit.AddBox(mb, new Vector3(s * 1.225f, 3.5f, z - 0.03f), new Vector3(2.05f, 0.34f, 0.02f), new Color(0.04f, 0.035f, 0.03f));
            for (int k = 0; k < 5; k++) Socket(mb, new Vector3(s * (2.1f - k * 0.26f), 2.62f, z), 0.09f);
            Socket(mb, new Vector3(s * 2.25f, 4.62f, z), 0.17f);
        }
        for (int k = 0; k < 3; k++) Socket(mb, new Vector3((k - 1) * 0.3f, 3.12f, z), 0.11f);
        for (int k = 0; k < 12; k++) Socket(mb, new Vector3(-1.1f + k * 0.2f, 2.5f, z), 0.07f);
        Put("Fight Board", mb, bare, true);
        IsleKit.PaintedWords(b, "Fight Club Words", "FightClub", 0f, z + 0.005f, 0f, 2.75f, 4.12f, 0.79f, false, 0f, true);

        // the bars (each a unit long from its pivot, scaled by Winter Walk): Red's pivot at its inner end runs to -x, Blue's to +x
        foreach (var (team, s, colour) in new[] { ("Red", -1f, red), ("Blue", 1f, blue) })
        {
            var fill = new MeshBuilder(); Glow(fill, new Vector3(s * 0.5f, 0f, 0f), new Vector3(1f, 0.26f, 0.03f), colour * 1.7f);
            Put("Board Fill " + team, fill, glow, false).transform.localPosition = new Vector3(s * 0.2f, 3.5f, z + 0.02f);
            var trail = new MeshBuilder(); Glow(trail, new Vector3(s * 0.5f, 0f, 0f), new Vector3(1f, 0.26f, 0.02f), new Color(1f, 0.92f, 0.6f));
            Put("Board Trail " + team, trail, glow, false).transform.localPosition = new Vector3(s * 0.2f, 3.5f, z);
            for (int k = 0; k < 3; k++) Marker("Board Number " + team + " " + (k + 1), new Vector3((s < 0f ? -1.75f : 1.15f) + k * 0.3f, 3.07f, z + 0.03f));      // (1 the hundreds, read left to right)
            for (int k = 0; k < 5; k++)
            {
                var pip = new MeshBuilder(); Lens(pip, new Vector3(s * (2.1f - k * 0.26f), 2.62f, z + 0.02f), 0.075f, colour * 1.9f);
                Put("Form " + team + " " + (k + 1), pip, glow, false).SetActive(false);
            }
        }
        for (int k = 0; k < 3; k++)
        {
            var lamp = new MeshBuilder(); Lens(lamp, new Vector3((k - 1) * 0.3f, 3.12f, z + 0.02f), 0.095f, gold * 1.7f);
            Put("Streak Lamp " + (k + 1), lamp, glow, false).SetActive(false);
        }
        for (int k = 0; k < 12; k++)
        {
            var lamp = new MeshBuilder(); Lens(lamp, new Vector3(-1.1f + k * 0.2f, 2.5f, z + 0.02f), 0.06f, new Color(0.5f, 1f, 0.55f));
            Put("Clock Lamp " + (k + 1), lamp, glow, false).SetActive(false);
        }
        var open = new MeshBuilder(); var fight = new MeshBuilder();
        foreach (int s in new[] { -1, 1 })
        {
            Lens(open, new Vector3(s * 2.25f, 4.62f, z + 0.02f), 0.15f, new Color(0.3f, 1f, 0.4f));
            Lens(fight, new Vector3(s * 2.25f, 4.62f, z + 0.02f), 0.15f, new Color(1f, 0.18f, 0.12f));
        }
        Put("Fight Lamp Open", open, glow, false);
        Put("Fight Lamp Fight", fight, glow, false).SetActive(false);
    }

    // ---- the prize wall: the game's own tools on two shelves, golden trophies on the top one ----
    void PrizeWall(Color wood, Color darkWood, Color gold, Color brass)
    {
        Vector2 at = P(PrizeBearing, 24.85f);      // its back, against the hall's wall
        float yaw = -PrizeBearing;
        Vector2 Off(float along, float outw) => at + IsleKit.Turn(along, outw, yaw);
        Vector3 V(Vector2 q, float y) => new Vector3(q.x, y, q.y);
        var mb = new MeshBuilder();
        Kit.AddBox(mb, V(Off(0f, 0.05f), 0f), new Vector3(3.8f, 2.6f, 0.08f), darkWood, yaw);
        foreach (int s in new[] { -1, 1 }) Kit.AddBox(mb, V(Off(s * 1.9f, 0.35f), 0f), new Vector3(0.08f, 2.6f, 0.6f), darkWood, yaw);
        foreach (float h in new[] { 0.45f, 1.1f, 1.75f })
        {
            Kit.AddBox(mb, V(Off(0f, 0.35f), h), new Vector3(3.8f, 0.06f, 0.6f), wood, yaw);
            Kit.AddBox(mb, V(Off(0f, 0.63f), h + 0.06f), new Vector3(3.8f, 0.07f, 0.03f), brass, yaw);      // a lip so nothing rolls off
        }
        Kit.AddBox(mb, V(Off(0f, 0.35f), 2.6f), new Vector3(3.9f, 0.08f, 0.66f), wood, yaw);
        Kit.AddBox(mb, V(Off(0f, 0.6f), 2.62f), new Vector3(1.62f, 0.58f, 0.05f), darkWood, yaw);
        // (detail, 2026-12-11: a moulded cornice, brass pilasters at its front edges, a plinth)
        Kit.AddBox(mb, V(Off(0f, 0.36f), 2.68f), new Vector3(4.0f, 0.06f, 0.72f), darkWood * 0.8f, yaw);
        Kit.AddBox(mb, V(Off(0f, 0.36f), 0f), new Vector3(3.9f, 0.12f, 0.66f), darkWood * 0.7f, yaw);
        foreach (int s in new[] { -1, 1 }) Kit.AddBox(mb, V(Off(s * 1.9f, 0.66f), 0.12f), new Vector3(0.1f, 2.48f, 0.03f), brass, yaw);
        Put("Prize Wall", mb, bare, true);
        Vector2 sign = Off(0f, 0.68f);
        IsleKit.PaintedWords(b, "Prize Words", "FightPrizes", sign.x, sign.y, yaw, 1.5f, 2.66f, 0.48f, false, 0f, true);

        for (int i = 0; i < Tools.Length; i++)
        {
            int row = i < 7 ? 0 : 1, col = i < 7 ? i : i - 7, perRow = row == 0 ? 7 : Tools.Length - 7;
            Vector2 q = Off(-1.6f + 3.2f * (col + 0.5f) / perRow, 0.36f);
            b.Part("Vanilla Item", q.x, q.y, (row == 0 ? 0.45f : 1.1f) + 0.2f, yaw + 180f, false).Named("Fight Club Gear " + (i + 1))
                .Set("PuzzleVanillaItem", "itemType", Tools[i]).Set("PuzzleVanillaItem", "savesOnReload", false);
        }
        // golden trophies (three-horned dinosaurs on a base)
        var trophy = new MeshBuilder();
        Kit.AddBox(trophy, new Vector3(0f, -0.13f, 0f), new Vector3(0.2f, 0.05f, 0.28f), darkWood);
        Kit.AddBox(trophy, new Vector3(0f, -0.08f, 0f), new Vector3(0.16f, 0.025f, 0.24f), gold);
        DinosaursPuzzle.Blob(trophy, new Vector3(0f, 0.02f, 0f), new Vector3(0.07f, 0.065f, 0.12f), gold, gold * 0.85f, 10, 6);
        DinosaursPuzzle.Blob(trophy, new Vector3(0f, 0.03f, 0.13f), new Vector3(0.045f, 0.042f, 0.055f), gold, gold * 0.85f, 8, 5);
        foreach (int sg in new[] { -1, 1 }) DinosaursPuzzle.Cone(trophy, new Vector3(0.018f * sg, 0.05f, 0.15f), new Vector3(0.026f * sg, 0.1f, 0.21f), 0.009f, gold * 1.1f, 6);
        DinosaursPuzzle.Cone(trophy, new Vector3(0f, 0.03f, 0.17f), new Vector3(0f, 0.05f, 0.21f), 0.008f, gold * 1.1f, 6);
        DinosaursPuzzle.Cone(trophy, new Vector3(0f, 0.02f, -0.1f), new Vector3(0f, -0.02f, -0.22f), 0.03f, gold, 8);
        foreach (int lx in new[] { -1, 1 }) foreach (int lz in new[] { -1, 1 })
            DinosaursPuzzle.Tube(trophy, new Vector3(0.045f * lx, -0.01f, 0.07f * lz), new Vector3(0.045f * lx, -0.06f, 0.07f * lz), 0.018f, 0.016f, gold, 6);
        for (int n = 0; n < Trophies; n++)
        {
            Vector2 q = Off(-1.5f + 3.0f * (n + 0.5f) / Trophies, 0.36f);
            Piece item = b.Item("Fight Trophy " + (n + 1), trophy.ToMesh(), bare, q.x, q.y, 1.75f + 0.2f, 0.6f, false);      // (a mesh of its own: an item saves its mesh under its name)
            item.Transform.localRotation = Quaternion.Euler(0f, yaw + 180f, 0f);
            Component c = item.Component("PuzzleItem");
            Sdk.Set(c, "savesOnReload", false);
            Sdk.Set(c, "canBelt", true);
            Sdk.Set(c, "canBackpack", true);
        }
    }

    // ---- the fighters, in their corners facing each other ----
    void Fighters(Color red, Color blue)
    {
        Color oldScarf = DinosaursPuzzle.scarf;
        foreach (var (team, sx, kind, skin, cloth) in new[] { ("Red", -1f, 2, B(168, 78, 58), red), ("Blue", 1f, 1, B(78, 112, 150), blue) })
        {
            var dino = new GameObject("Fighter " + team);
            dino.transform.SetParent(b.Root.transform, false);
            dino.transform.localPosition = new Vector3(sx * CornerX, 0.06f, 0f);
            dino.transform.localRotation = Quaternion.Euler(0f, sx < 0f ? 90f : -90f, 0f);
            dino.transform.localScale = Vector3.one * FighterScale;
            Color belly = Color.Lerp(skin, B(230, 220, 190), 0.55f), dark = skin * 0.6f; dark.a = 1f;
            // (2026-12-10: the dinosaurs' skinned bodies, a cloth of the team's colour over the back, its scarf, all plates)
            var look = new DinosaursPuzzle.Look { skin = skin, belly = belly, dark = dark, accent = kind == 1 ? B(210, 120, 50) : B(196, 64, 58), scarf = cloth, cloth = cloth, rideable = false, seed = kind * 31 + 5 };
            Material eyesMat = b.ShaderMaterial("BWM/FairyLight", "Fighter Eyes", m => { m.SetFloat("_Twinkle", 0.2f); m.SetFloat("_Glow", 2.5f); m.SetFloat("_Speed", 6f); });
            DinosaursPuzzle.BuildDino(b, dino.transform, kind, "Fighter " + team + " Skin", look, bare, eyesMat, 0.065f);
            Preview.CloseUps(dino, "Fighter-" + team);
        }
        DinosaursPuzzle.scarf = oldScarf;
    }

    // ---- kept switched off, for Winter Walk to copy ----
    void Store(Color red, Color blue, Color gold, Color sand)
    {
        var store = Marker("Fight Store", new Vector3(0f, 0.5f, 0f));
        // a life bar to hang over each fighter: a dark back, the trail (what was lost a moment ago) and the fill, each a unit
        // long from the bar's left end (Winter Walk scales them)
        foreach (var (team, colour) in new[] { ("Red", red), ("Blue", blue) })
        {
            var bar = Marker("Fight Bar " + team, Vector3.zero, store.transform);
            var back = new MeshBuilder(); Kit.AddBox(back, new Vector3(0f, -0.14f, 0.02f), new Vector3(1.72f, 0.28f, 0.03f), new Color(0.05f, 0.045f, 0.04f));
            Put("Fight Bar " + team + " Back", back, bare, false, bar.transform);
            var trail = new MeshBuilder(); Glow(trail, new Vector3(0.5f, 0f, 0f), new Vector3(1f, 0.17f, 0.02f), new Color(1f, 0.92f, 0.6f));
            Put("Fight Bar " + team + " Trail", trail, glow, false, bar.transform).name = "Trail";
            var fill = new MeshBuilder(); Glow(fill, new Vector3(0.5f, 0f, 0f), new Vector3(1f, 0.17f, 0.03f), colour * 1.7f);
            Put("Fight Bar " + team + " Fill", fill, glow, false, bar.transform).name = "Fill";
            bar.transform.Find("Fight Bar " + team + " Back").name = "Back";
            bar.transform.Find("Trail").localPosition = new Vector3(-0.8f, 0f, 0f);
            bar.transform.Find("Fill").localPosition = new Vector3(-0.8f, 0f, -0.01f);
        }
        // digits: the scoreboard's (warm white) and the ones that jump off a hit (orange, bigger)
        for (int d = 0; d < 10; d++)
        {
            var mb = new MeshBuilder(); Digit(mb, d, Vector3.zero, 0.22f, 0.38f, 0.055f, new Color(1f, 0.9f, 0.7f));
            Put("Fight Digit " + d, mb, glow, false, store.transform).name = "Digit " + d;
            var hit = new MeshBuilder(); Digit(hit, d, Vector3.zero, 0.34f, 0.58f, 0.09f, new Color(1f, 0.55f, 0.12f));
            Put("Fight Hit Digit " + d, hit, glow, false, store.transform).name = "Hit Digit " + d;
        }
        var spark = new MeshBuilder(); Glow(spark, Vector3.zero, new Vector3(0.07f, 0.07f, 0.07f), new Color(1f, 0.85f, 0.5f));
        Put("Fight Spark", spark, glow, false, store.transform);
        var dust = new MeshBuilder(); DinosaursPuzzle.Blob(dust, Vector3.zero, new Vector3(0.3f, 0.22f, 0.3f), sand, sand * 0.9f, 8, 5);
        Put("Fight Dust", dust, bare, false, store.transform);

        // the sounds (tools\fightsound.py), each on a source Winter Walk copies and plays at the level the game's sliders give
        foreach (string name in new[] { "Bell", "Thud", "Clash", "Whoosh", "Bellow", "Snort", "Chime", "Fanfare" })
        {
            var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Fight/Fight" + name + ".wav");
            if (clip == null) throw new System.Exception("FightClub: Assets/Audio/Fight/Fight" + name + ".wav is missing (python tools/fightsound.py makes it)");
            var go = Marker("Fight Sound " + name, Vector3.zero, store.transform);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip; source.loop = false; source.playOnAwake = false; source.volume = 1f;
            source.spatialBlend = 1f; source.dopplerLevel = 0f; source.spread = 40f; source.priority = 90;
            source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 6f; source.maxDistance = 140f;
        }
        store.SetActive(false);
    }
}
