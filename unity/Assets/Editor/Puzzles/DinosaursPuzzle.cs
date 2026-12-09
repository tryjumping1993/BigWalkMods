// Dinosaurs (a scenery pack): friendly walking dinosaurs on the Winter Isle, built in code, that Winter Walk's
// DinoDriver walks about their homes. They stay friendly until a player makes enough noise near them (voice, sprinting,
// jumping, waving, a megaphone or cowbell); then they chase that player at 95 % of a player's sprinting speed, and a
// player they catch drops everything they carry where they stand and wakes at the last tower they visited.
// Each dinosaur is "Dino <n> <Species>" with child parts that the driver animates: "Body", "Head" (neck and head,
// pivoting at the shoulders), "Tail" (pivoting at the hips), "Leg FL/FR/BL/BR" (pivoting at the hip), and "Angry Eyes"
// (glowing red, hidden until it chases). "Dino Control" carries the DinoControl script (host orders, players' reports).
// The homes are on open lowland away from puzzle sites; each dinosaur wanders within its home's radius.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed partial class DinosaursPuzzle : PuzzleDef
{
    public override string Name => "Dinosaurs";
    public override int PuzzleType => 2;
    public override Vector2 Footprint => new Vector2(6f, 6f);
    public override Vector2? FixedSite => WinterIslePuzzle.Plaza;

    // home (world x, z), how far it wanders, species: 0 long-neck, 1 plated, 2 three-horned
    // (2026-11-29, the user: "fix the dinosaurs and make them appear at all times of day"; they could not find them:
    // the homes were spread over the far shelves and woods, and they came out only from 19 h to 6 h. Now all eight live
    // on the open lowland within 700 m of the plaza, by the lake, the lodge, the airport and the hamlet.)
    public static readonly (Vector2 at, float radius, int kind)[] Homes =
    {
        // (each 45 m or more from the sea and the lake, its ground under 12 m of relief across its round: the first of these
        // stood on the lake's shore and on the sea floor off the headland, and a long-neck was seen walking 9 m under water)
        (new Vector2(-740f, -1050f), 30f, 0),       // above the lake's south shore
        (new Vector2(-610f, -965f), 35f, 1),        // the meadow between the hamlet and the lake
        (new Vector2(-760f, -930f), 35f, 0),        // south of the plaza (the headland's high ground is the airfield's since 2026-11-29)
        (new Vector2(-960f, -1215f), 35f, 2),       // the east lowland, by its railway station
        (new Vector2(-1015f, -1590f), 35f, 1),      // by the lodge and the ski lift
        (new Vector2(-890f, -1605f), 40f, 0),       // north of the airport's runway
        (new Vector2(-1020f, -1150f), 35f, 2),      // the lowland west of the lake
        (new Vector2(-700f, -1230f), 35f, 1),       // between the lake and Whiteout Maze
    };
    static readonly string[] Species = { "Longneck", "Plated", "Horned" };

    static Color B(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f).linear;

    public override void Build(PuzzleBuilder b)
    {
        Material bare = IsleKit.Bare(b);
        Material glowMat = b.ShaderMaterial("BWM/FairyLight", "Dino Eyes", m => { m.SetFloat("_Twinkle", 0.2f); m.SetFloat("_Glow", 2.5f); m.SetFloat("_Speed", 6f); });
        Vector3 root = b.Root.transform.position;
        Color[] skins = { B(96, 150, 92), B(70, 132, 128), B(176, 116, 64), B(120, 150, 70) };
        for (int i = 0; i < Homes.Length; i++)
        {
            var (at, _, kind) = Homes[i];
            var dino = new GameObject("Dino " + i + " " + Species[kind]);
            dino.transform.SetParent(b.Root.transform, false);
            float y = b.Ground.At(at.x, at.y, out float gy) ? gy : root.y;
            dino.transform.position = new Vector3(at.x, y, at.y);
            Color skin = skins[(i + kind) % skins.Length], belly = Color.Lerp(skin, B(230, 220, 190), 0.55f), dark = skin * 0.6f;
            dark.a = 1f;
            DinoParts parts = kind == 0 ? Longneck(skin, belly, dark) : kind == 1 ? Plated(skin, belly, dark) : Horned(skin, belly, dark);
            Part(b, dino, "Body", parts.body, Vector3.zero, bare);
            Part(b, dino, "Head", parts.head, parts.headPivot, bare);
            Part(b, dino, "Tail", parts.tail, parts.tailPivot, bare);
            string[] legs = { "Leg FL", "Leg FR", "Leg BL", "Leg BR" };
            for (int l = 0; l < 4; l++) Part(b, dino, legs[l], parts.leg[l], parts.hips[l], bare);
            GameObject eyes = Part(b, dino.transform.Find("Head").gameObject, "Angry Eyes", parts.eyes, Vector3.zero, glowMat);
            eyes.SetActive(false);
            dino.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
        }
        var control = new Piece(new GameObject("Dino Control"));
        control.Transform.SetParent(b.Root.transform, false);
        Component script = b.AddCustomScript(control, "DinoControl");
        CrossbowRack(b, bare, script);
        Debug.Log("[BWM] Dinosaurs: " + Homes.Length + " at their homes");
        FightClub(b, bare, glowMat);
        Monster(b, bare, glowMat);
        Moth(b, bare, glowMat);
    }

    static void CrossbowRack(PuzzleBuilder b, Material bare, Component control)
    {
        const float x = 9f, z = 2f;
        Color wood = B(113, 67, 39);
        var rack = new MeshBuilder();
        foreach (float side in new[] { -1.13f, 1.13f })
            Kit.AddBox(rack, new Vector3(side, -0.15f, 0f), new Vector3(0.14f, 0.91f, 0.6f), wood);
        Kit.AddBox(rack, new Vector3(0f, 0.7f, 0f), new Vector3(2.55f, 0.12f, 0.74f), wood);
        Piece stand = b.MeshPiece("Crossbow Bench", rack.ToMesh(), IsleKit.Snowy(b));
        stand.Transform.position = b.WorldPoint(x, z);
        IsleKit.BoardOnPosts(b, "Crossbow Sign", x, z - 0.62f, 0f, 2.2f, 1.02f, 1.69f, B(22, 58, 40));
        IsleKit.PaintedWords(b, "Crossbow Words", "Crossbows", x, z - 0.55f, 0f, 2.14f, 1.06f, 0.59f);

        // Light guns (the user, 2026-12-08: "change the crossbows into light guns modeled after the ones in the crystal
        // cavern, functioning similarly but with higher damage to godzilla"): the cavern lance's grip and clear crystal,
        // a little longer, with a pistol grip. The items keep the name "Crossbow n" (the scripts and Winter Walk know
        // them by it); held, use fires a beam (DinoDriver.Crossbow.cs).
        Material crystal = b.ShaderMaterial("BWM/Crystal", "Light Gun");
        Color grip = new Color(0.05f, 0.05f, 0.06f), brass = new Color(0.3f, 0.26f, 0.12f), clear = new Color(0.7f, 0.95f, 1f) * 1.3f;
        for (int i = 0; i < 4; i++)
        {
            var bow = new MeshBuilder();
            Kit.AddBox(bow, new Vector3(0f, -0.02f, 0.08f), new Vector3(0.045f, 0.045f, 0.18f), grip);
            Kit.AddBox(bow, new Vector3(0f, -0.1f, 0.03f), new Vector3(0.038f, 0.12f, 0.05f), grip);
            Kit.AddBox(bow, new Vector3(0f, -0.04f, 0.175f), new Vector3(0.1f, 0.08f, 0.03f), brass);
            Cone(bow, new Vector3(0f, 0f, 0.26f), new Vector3(0f, 0f, 0.44f), 0.03f, clear, 6);      // the crystal: two six-sided points, base to base
            Cone(bow, new Vector3(0f, 0f, 0.26f), new Vector3(0f, 0f, 0.17f), 0.03f, clear, 6);
            foreach (int side in new[] { -1, 1 }) Cone(bow, new Vector3(side * 0.03f, 0.012f, 0.2f), new Vector3(side * 0.05f, 0.03f, 0.31f), 0.012f, clear, 5);      // two lesser shards beside it
            Piece item = b.Item("Crossbow " + i, bow.ToMesh(), crystal, x + (i - 1.5f) * 0.62f, z, 0.94f, 0.8f);
            item.Set("PuzzleItem", "useAnimation", (int)BigPuzzleSDK.PuzzleItemUseAnimation.FlareGun);
            item.Set("PuzzleItem", "savesOnReload", false);
            item.On("PuzzleItem", "onUse", control, "UseCrossbow", i);
        }
    }

    static GameObject Part(PuzzleBuilder b, GameObject parent, string name, MeshBuilder mb, Vector3 pivot, Material mat)
    {
        Piece p = b.MeshPiece("Dino " + (parent.transform.parent != null && parent.name == "Head" ? parent.transform.parent.name + " " : "") + parent.name + " " + name, mb.ToMesh(), mat, false);      // (meshes are saved by piece name: until 2026-12-07 every dinosaur's eyes were "Dino Head Angry Eyes", so all had the last one built)
        p.Go.name = name;
        p.Transform.SetParent(parent.transform, false);
        p.Transform.localPosition = pivot;
        p.Transform.localRotation = Quaternion.identity;
        return p.Go;
    }

    sealed class DinoParts
    {
        public MeshBuilder body = new MeshBuilder(), head = new MeshBuilder(), tail = new MeshBuilder(), eyes = new MeshBuilder();
        public MeshBuilder[] leg = { new MeshBuilder(), new MeshBuilder(), new MeshBuilder(), new MeshBuilder() };
        public Vector3 headPivot, tailPivot;
        public Vector3[] hips = new Vector3[4];
    }

    // ---- shapes, each part built about its own pivot ----
    static void Quad(MeshBuilder mb, Vector3 a, Vector3 bq, Vector3 c, Vector3 d, Vector3 outward, Color col)
    {
        if (Vector3.Dot(Vector3.Cross(d - a, bq - a), outward) >= 0f) mb.Quad(a, bq, c, d, col);
        else mb.Quad(a, d, c, bq, col);
    }
    // an ellipsoid, lighter underneath
    static void Blob(MeshBuilder mb, Vector3 c, Vector3 r, Color top, Color under, int seg = 10, int rings = 7)
    {
        for (int j = 0; j < rings; j++)
            for (int k = 0; k < seg; k++)
            {
                Vector3 P(int jj, int kk)
                {
                    float th = Mathf.PI * jj / rings, ph = 2f * Mathf.PI * kk / seg;
                    return c + new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * r.x, Mathf.Cos(th) * r.y, Mathf.Sin(th) * Mathf.Sin(ph) * r.z);
                }
                Vector3 a = P(j, k), bq = P(j, k + 1), cc = P(j + 1, k + 1), d = P(j + 1, k);
                Vector3 mid = (a + bq + cc + d) * 0.25f;
                Color col = mid.y < c.y - r.y * 0.25f ? under : top;
                Quad(mb, a, bq, cc, d, mid - c, col);
            }
    }
    // a tapered limb or neck from a to b, radii ra to rb
    static void Tube(MeshBuilder mb, Vector3 a, Vector3 bEnd, float ra, float rb, Color col, int seg = 8)
    {
        Vector3 axis = (bEnd - a).normalized;
        Vector3 p1 = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized, p2 = Vector3.Cross(p1, axis);
        for (int k = 0; k < seg; k++)
        {
            float a0 = 2f * Mathf.PI * k / seg, a1 = 2f * Mathf.PI * (k + 1) / seg;
            Vector3 d0 = p1 * Mathf.Cos(a0) + p2 * Mathf.Sin(a0), d1 = p1 * Mathf.Cos(a1) + p2 * Mathf.Sin(a1);
            Quad(mb, a + d0 * ra, a + d1 * ra, bEnd + d1 * rb, bEnd + d0 * rb, (d0 + d1) * 0.5f, col);
        }
        Blob(mb, bEnd, Vector3.one * rb, col, col, 6, 4);
    }
    static void Cone(MeshBuilder mb, Vector3 foot, Vector3 tip, float r, Color col, int seg = 8)
    {
        Vector3 axis = (tip - foot).normalized;
        Vector3 p1 = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized, p2 = Vector3.Cross(p1, axis);
        for (int k = 0; k < seg; k++)
        {
            float a0 = 2f * Mathf.PI * k / seg, a1 = 2f * Mathf.PI * (k + 1) / seg;
            Vector3 d0 = p1 * Mathf.Cos(a0) + p2 * Mathf.Sin(a0), d1 = p1 * Mathf.Cos(a1) + p2 * Mathf.Sin(a1);
            Quad(mb, foot + d0 * r, foot + d1 * r, tip, tip, (d0 + d1) * 0.5f, col);
        }
    }
    static void Eyes(DinoParts p, Vector3 headCentre, float spread, float size, MeshBuilder visible)
    {
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 e = headCentre + new Vector3(s * spread, size * 0.6f, size * 0.9f);
            Kit.AddBox(visible, e - Vector3.up * size * 0.5f, Vector3.one * size, new Color(0.03f, 0.03f, 0.03f), 0f);
            Kit.AddGlow(p.eyes, e + new Vector3(0f, 0f, size * 0.15f), Vector3.one * size * 1.15f, 0f, new Color(1f, 0.08f, 0.04f), s);
        }
    }
    static void Legs(DinoParts p, float hipY, float halfX, float frontZ, float backZ, float len, float thick, Color col)
    {
        Vector3[] hips = { new Vector3(-halfX, hipY, frontZ), new Vector3(halfX, hipY, frontZ), new Vector3(-halfX, hipY, backZ), new Vector3(halfX, hipY, backZ) };
        for (int l = 0; l < 4; l++)
        {
            p.hips[l] = hips[l];
            float t = l < 2 ? thick : thick * 1.15f;
            Tube(p.leg[l], Vector3.zero, new Vector3(0f, -len + t, 0f), t, t * 0.9f, col);
            Blob(p.leg[l], new Vector3(0f, -len + t * 0.6f, t * 0.25f), new Vector3(t * 1.15f, t * 0.6f, t * 1.4f), col * 0.85f, col * 0.85f, 8, 4);      // the foot
        }
    }
    static Color scarf = new Color(200 / 255f, 30 / 255f, 35 / 255f).linear;      // (the fight club's blue fighter wears a blue one)
    static void Scarf(MeshBuilder mb, Vector3 at, Vector3 along, float r)
    {
        Tube(mb, at - along * 0.12f, at + along * 0.12f, r * 1.12f, r * 1.12f, scarf, 10);
        Tube(mb, at + Vector3.down * r * 0.5f + Vector3.right * r * 0.6f, at + Vector3.down * r * 2.2f + Vector3.right * r * 0.9f + Vector3.back * 0.1f, r * 0.25f, r * 0.2f, scarf, 6);
        for (int k = 0; k < 6; k++) Kit.AddBox(mb, at + Vector3.down * (r * 0.5f + k * 0.28f * r) + Vector3.right * r * 0.75f + Vector3.forward * (r * 0.26f), new Vector3(r * 0.3f, r * 0.08f, 0.02f), Color.white, 0f);
    }

    static DinoParts Longneck(Color skin, Color belly, Color dark)
    {
        var p = new DinoParts();
        Blob(p.body, new Vector3(0f, 2.9f, 0f), new Vector3(1.2f, 1.15f, 2.1f), skin, belly, 12, 8);
        for (int k = 0; k < 7; k++) Blob(p.body, new Vector3(0f, 3.9f, -1.4f + k * 0.5f), new Vector3(0.18f, 0.14f, 0.2f), dark, dark, 6, 4);      // spine ridge
        p.headPivot = new Vector3(0f, 3.4f, 1.6f);
        Tube(p.head, Vector3.zero, new Vector3(0f, 2.6f, 1.3f), 0.55f, 0.32f, skin);
        Blob(p.head, new Vector3(0f, 2.75f, 1.65f), new Vector3(0.38f, 0.33f, 0.62f), skin, belly);
        Eyes(p, new Vector3(0f, 2.75f, 1.65f), 0.3f, 0.12f, p.head);
        Scarf(p.head, new Vector3(0f, 0.9f, 0.45f), new Vector3(0f, 0.9f, 0.45f).normalized, 0.48f);
        Cone(p.head, new Vector3(0f, 3.02f, 1.55f), new Vector3(0f, 3.75f, 1.2f), 0.33f, B(205, 30, 35), 10);      // a Santa hat
        Blob(p.head, new Vector3(0f, 3.75f, 1.2f), Vector3.one * 0.12f, Color.white, Color.white, 6, 4);
        Tube(p.head, new Vector3(0f, 3.0f, 1.55f) + Vector3.left * 0.34f, new Vector3(0f, 3.0f, 1.55f) + Vector3.right * 0.34f, 0.08f, 0.08f, Color.white, 8);
        p.tailPivot = new Vector3(0f, 2.8f, -1.9f);
        Tube(p.tail, Vector3.zero, new Vector3(0f, -0.6f, -1.8f), 0.6f, 0.35f, skin);
        Tube(p.tail, new Vector3(0f, -0.6f, -1.8f), new Vector3(0f, -1.3f, -3.6f), 0.35f, 0.08f, skin);
        Legs(p, 2.4f, 0.75f, 1.2f, -1.2f, 2.4f, 0.36f, skin);
        return p;
    }

    static DinoParts Plated(Color skin, Color belly, Color dark)
    {
        var p = new DinoParts();
        Blob(p.body, new Vector3(0f, 1.75f, 0f), new Vector3(0.95f, 0.95f, 1.8f), skin, belly, 12, 8);
        for (int k = 0; k < 7; k++)
        {
            float z = -1.3f + k * 0.42f, h = 0.45f + 0.35f * Mathf.Sin(Mathf.PI * (k + 0.5f) / 7f);
            Vector3 foot = new Vector3(0f, 2.55f + 0.1f * Mathf.Sin(Mathf.PI * (k + 0.5f) / 7f), z);
            Quad(p.body, foot + new Vector3(0f, 0f, -0.22f), foot + new Vector3(0f, 0f, 0.22f), foot + new Vector3(0f, h, 0.05f), foot + new Vector3(0f, h, -0.05f), Vector3.right, B(196, 110, 60));
            Quad(p.body, foot + new Vector3(0f, 0f, -0.22f), foot + new Vector3(0f, 0f, 0.22f), foot + new Vector3(0f, h, 0.05f), foot + new Vector3(0f, h, -0.05f), Vector3.left, B(176, 96, 52));
        }
        p.headPivot = new Vector3(0f, 1.7f, 1.5f);
        Tube(p.head, Vector3.zero, new Vector3(0f, -0.5f, 0.75f), 0.4f, 0.3f, skin);
        Blob(p.head, new Vector3(0f, -0.55f, 1.0f), new Vector3(0.3f, 0.28f, 0.48f), skin, belly);
        Eyes(p, new Vector3(0f, -0.55f, 1.0f), 0.22f, 0.09f, p.head);
        Scarf(p.head, new Vector3(0f, -0.1f, 0.18f), new Vector3(0f, -0.5f, 0.75f).normalized, 0.4f);
        p.tailPivot = new Vector3(0f, 1.6f, -1.6f);
        Tube(p.tail, Vector3.zero, new Vector3(0f, -0.3f, -1.6f), 0.5f, 0.16f, skin);
        foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -1.2f, -1.5f }) Cone(p.tail, new Vector3(0.1f * s, -0.22f, z), new Vector3(0.55f * s, 0.05f, z - 0.2f), 0.07f, B(225, 215, 190), 6);
        Legs(p, 1.3f, 0.6f, 1.0f, -1.0f, 1.3f, 0.27f, skin);
        return p;
    }

    static DinoParts Horned(Color skin, Color belly, Color dark)
    {
        var p = new DinoParts();
        Blob(p.body, new Vector3(0f, 1.6f, 0f), new Vector3(1.0f, 0.95f, 1.65f), skin, belly, 12, 8);
        p.headPivot = new Vector3(0f, 1.75f, 1.45f);
        Blob(p.head, new Vector3(0f, -0.05f, 0.7f), new Vector3(0.45f, 0.42f, 0.62f), skin, belly);
        // the frill, a broad disc behind the head, and the three horns
        Vector3 frillC = new Vector3(0f, 0.35f, 0.25f);
        for (int k = 0; k < 12; k++)
        {
            float a0 = Mathf.PI * (0.05f + 0.9f * k / 12f), a1 = Mathf.PI * (0.05f + 0.9f * (k + 1) / 12f);
            Vector3 e0 = frillC + new Vector3(Mathf.Cos(a0) * 1.0f, Mathf.Sin(a0) * 0.85f, -0.1f), e1 = frillC + new Vector3(Mathf.Cos(a1) * 1.0f, Mathf.Sin(a1) * 0.85f, -0.1f);
            Quad(p.head, frillC, e0, e1, e1, Vector3.forward, dark);
            Quad(p.head, frillC, e0, e1, e1, Vector3.back, dark * 0.8f);
        }
        foreach (int s in new[] { -1, 1 }) Cone(p.head, new Vector3(0.22f * s, 0.25f, 0.85f), new Vector3(0.3f * s, 0.75f, 1.55f), 0.09f, B(235, 225, 200), 8);
        Cone(p.head, new Vector3(0f, -0.05f, 1.25f), new Vector3(0f, 0.25f, 1.6f), 0.08f, B(235, 225, 200), 8);
        Eyes(p, new Vector3(0f, 0.0f, 0.75f), 0.3f, 0.1f, p.head);
        Scarf(p.head, new Vector3(0f, -0.05f, 0.05f), Vector3.forward, 0.5f);
        p.tailPivot = new Vector3(0f, 1.5f, -1.5f);
        Tube(p.tail, Vector3.zero, new Vector3(0f, -0.4f, -1.4f), 0.48f, 0.12f, skin);
        Legs(p, 1.2f, 0.62f, 0.95f, -0.95f, 1.2f, 0.28f, skin);
        return p;
    }
    // ================= the Dino Fight Club (release S, 2026-11-29) =================
    // The user: "at the large area of the mine, add a 'dinosaur fight club' where players can bet on which dinosaur will
    // win in combat. If a player guesses correctly, they are rewarded with an item. The fights happen every 60s regardless
    // of player interaction." In the mine's hall (WinterIsleMine.Hub, its floor at WinterIsleMine.Floor), on the side
    // furthest from where the line comes in: a fenced ring of sand with two fighters in their corners, Red Horn (a
    // three-horned one in red) and Blue Plates (a plated one in blue), a pad of each colour beside the ring to stand on to
    // bet, a board, lamps, and a cabinet of golden dinosaur trophies (items "Fight Trophy n"). Winter Walk's FightClub runs
    // it from the network clock, the same on every PC with nothing sent: each minute bets are open for 40 s, then three
    // charges, and the loser is knocked over; the host counts who stands on each pad as betting closes and sends a trophy
    // to the winner's pad for each of them. Build WinterIsle first: the hall's ways in are read from WinterIsle.mineline.
    public const float FightRadius = 19.5f, ArenaRadius = 5.5f, Corner = 2.4f, PadRadius = 2f, PadBearing = 28f;
    const int Trophies = 8;
    static void FightClub(PuzzleBuilder b, Material bare, Material glowMat)
    {
        Vector2 hub = WinterIsleMine.Hub;
        float floor = WinterIsleMine.Floor;
        Vector3 root = b.Root.transform.position;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        // where the line comes into the hall: its points between the ring round the pillar and the hall's wall
        string file = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.mineline"));
        if (!System.IO.File.Exists(file)) throw new System.Exception("Dinosaurs: no WinterIsle.mineline: build WinterIsle first (the fight club stands in the mine's hall)");
        var ways = new List<float>();
        foreach (string row in System.IO.File.ReadAllLines(file))
        {
            string[] f = row.Split(' ');
            if (f.Length < 5 || f[0] == "L" || f[0].StartsWith("#")) continue;
            var at = new Vector2(float.Parse(f[0], inv), float.Parse(f[2], inv));
            float r = (at - hub).magnitude;
            if (r > WinterIsleMine.RingRadius + 2.5f && r < WinterIsleMine.HallRadius + 3f) ways.Add(Mathf.Atan2(at.y - hub.y, at.x - hub.x) * Mathf.Rad2Deg);
        }
        // the bearing furthest from all of them (the club spans about 50 degrees either way of it)
        float bearing = 0f, gap = -1f;
        for (int k = 0; k < 72; k++)
        {
            float a = k * 5f, least = 180f;
            foreach (float w in ways) least = Mathf.Min(least, Mathf.Abs(Mathf.DeltaAngle(a, w)));
            if (least > gap) { gap = least; bearing = a; }
        }
        if (gap < 60f) throw new System.Exception("Dinosaurs: no room in the mine's hall for the fight club (the line's ways in come within " + gap.ToString("0", inv) + " degrees of every bearing)");
        Vector2 Round(float offset, float r) { float a = (bearing + offset) * Mathf.Deg2Rad; return hub + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
        Vector2 arena = Round(0f, FightRadius), u = (arena - hub).normalized;
        Vector3 W(Vector2 q, float up) => new Vector3(q.x, floor + up, q.y);
        float FaceHub(Vector2 q) { Vector2 d = hub - q; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }      // a yaw facing the hub

        var club = new GameObject("Fight Club");
        club.transform.SetParent(b.Root.transform, false);
        club.transform.position = W(arena, 0f);
        // its frame: +x from Red's corner to Blue's (round the hall), +z towards the hub
        club.transform.rotation = Quaternion.LookRotation(new Vector3(-u.x, 0f, -u.y), Vector3.up);
        Vector3 L(Vector3 world) => club.transform.InverseTransformPoint(world);
        GameObject Put(string name, MeshBuilder mb, Material mat, bool collider, Transform parent = null)
        {
            Piece p = b.MeshPiece(name, mb.ToMesh(), mat, collider);
            p.Transform.SetParent(parent != null ? parent : club.transform, false);
            p.Transform.localPosition = Vector3.zero; p.Transform.localRotation = Quaternion.identity;
            return p.Go;
        }
        Color sand = B(196, 170, 120), wood = B(120, 82, 48), darkWood = B(74, 50, 30), red = B(196, 36, 32), blue = B(40, 76, 190), gold = B(250, 196, 70);

        // the ring: sand, a fence of boards (1.15 m: a player cannot jump in), posts with a rope of lights
        var ring = new MeshBuilder();
        Kit.AddDisc(ring, new Vector3(0f, 0f, 0f), ArenaRadius, 0.06f, sand, 40);
        const int Boards = 36;
        for (int k = 0; k < Boards; k++)
        {
            float a = 2f * Mathf.PI * (k + 0.5f) / Boards, yaw = -a * Mathf.Rad2Deg + 90f;
            var at = new Vector3(Mathf.Cos(a) * ArenaRadius, 0f, Mathf.Sin(a) * ArenaRadius);
            Kit.AddBox(ring, at, new Vector3(2f * Mathf.PI * ArenaRadius / Boards + 0.02f, 1.15f, 0.12f), k % 2 == 0 ? wood : wood * 0.88f, yaw);
            if (k % 3 == 0) Kit.AddBox(ring, at * (1f + 0.1f / ArenaRadius), new Vector3(0.16f, 1.35f, 0.16f), darkWood, yaw);
        }
        Put("Fight Ring", ring, bare, true);

        // the pads to stand on, a board behind each (on the wall's side), and a lamp over each board lit for the winner
        var signs = new List<Piece>();
        foreach (var (team, pad, colour) in new[] { ("Red", Round(-PadBearing, FightRadius), red), ("Blue", Round(PadBearing, FightRadius), blue) })
        {
            var mb = new MeshBuilder();
            Kit.AddDisc(mb, L(W(pad, 0f)), PadRadius, 0.05f, colour, 32);
            Kit.AddDisc(mb, L(W(pad, 0.05f)), PadRadius - 0.25f, 0.012f, colour * 1.25f, 32);
            Vector2 back = pad + (pad - hub).normalized * (PadRadius + 0.5f);
            Vector2 side = new Vector2(-(pad - hub).normalized.y, (pad - hub).normalized.x);
            foreach (int sg in new[] { -1, 1 }) Kit.AddBox(mb, L(W(back + side * (sg * 0.8f), 0f)), new Vector3(0.14f, 2.7f, 0.14f), darkWood);
            Kit.AddBox(mb, L(W(back, 1.5f)), new Vector3(1.9f, 0.75f, 0.06f), darkWood, FaceHub(back) - club.transform.eulerAngles.y);
            Put("Bet Pad " + team + " Mesh", mb, bare, true);
            signs.Add(IsleKit.PaintedWords(b, "Bet Words " + team, "Bet" + team, back.x + (hub - back).normalized.x * 0.05f - root.x, back.y + (hub - back).normalized.y * 0.05f - root.z, FaceHub(back), 1.75f, 1.53f, 0.6f, false, floor - root.y, true));
            var marker = new GameObject("Bet Pad " + team);
            marker.transform.SetParent(club.transform, false);
            marker.transform.position = W(pad, 0f);
            var lamp = new MeshBuilder();
            Kit.AddGlow(lamp, L(W(back, 2.55f)), new Vector3(0.5f, 0.3f, 0.3f), 0f, gold, 0.4f);
            Put("Win Lamp " + team, lamp, glowMat, false).SetActive(false);
            var light = new GameObject("Room Light FightClub " + team + " " + (team == "Red" ? "FF9A8A" : "9AB4FF") + " 8.0 1.1");
            light.transform.SetParent(club.transform, false);
            light.transform.position = W(pad, 3.2f);
        }
        // the club's board on the wall's side of the ring, with a lamp each side: green while bets are open, red while they fight
        {
            Vector2 back = Round(0f, FightRadius + ArenaRadius + 0.6f);
            Vector2 side = new Vector2(-u.y, u.x);
            var mb = new MeshBuilder();
            foreach (int sg in new[] { -1, 1 }) Kit.AddBox(mb, L(W(back + side * (sg * 1.35f), 0f)), new Vector3(0.16f, 3.6f, 0.16f), darkWood);
            Kit.AddBox(mb, L(W(back, 2.25f)), new Vector3(2.7f, 0.95f, 0.06f), darkWood, 0f);
            Put("Fight Board", mb, bare, true);
            signs.Add(IsleKit.PaintedWords(b, "Fight Club Words", "FightClub", back.x + u.x * -0.05f - root.x, back.y + u.y * -0.05f - root.z, FaceHub(back), 2.6f, 2.28f, 0.88f, false, floor - root.y, true));
            var open = new MeshBuilder(); var fight = new MeshBuilder();
            foreach (int sg in new[] { -1, 1 })
            {
                Kit.AddGlow(open, L(W(back + side * (sg * 1.35f), 3.75f)), new Vector3(0.36f, 0.36f, 0.36f), 0f, B(60, 230, 90), 0.2f);
                Kit.AddGlow(fight, L(W(back + side * (sg * 1.35f), 3.75f)), new Vector3(0.36f, 0.36f, 0.36f), 0f, B(255, 40, 30), 0.7f);
            }
            Put("Fight Lamp Open", open, glowMat, false);
            Put("Fight Lamp Fight", fight, glowMat, false).SetActive(false);
            var light = new GameObject("Room Light FightClub Ring FFD7A0 14.0 1.8");
            light.transform.SetParent(club.transform, false);
            light.transform.localPosition = new Vector3(0f, 6f, 0f);
        }
        foreach (Piece sign in signs) sign.Transform.SetParent(club.transform, true);

        // the fighters, in their corners facing each other (Winter Walk moves them; no colliders: the fence keeps players out)
        Color oldScarf = scarf;
        foreach (var (team, sx, kind, skin, cloth) in new[] { ("Red", -1f, 2, B(168, 78, 58), red), ("Blue", 1f, 1, B(78, 112, 150), blue) })
        {
            var dino = new GameObject("Fighter " + team);
            dino.transform.SetParent(club.transform, false);
            dino.transform.localPosition = new Vector3(sx * Corner, 0.06f, 0f);
            dino.transform.localRotation = Quaternion.Euler(0f, sx < 0f ? 90f : -90f, 0f);
            Color belly = Color.Lerp(skin, B(230, 220, 190), 0.55f), dark = skin * 0.6f; dark.a = 1f;
            scarf = cloth;
            DinoParts parts = kind == 1 ? Plated(skin, belly, dark) : Horned(skin, belly, dark);
            if (kind == 1) Blob(parts.body, new Vector3(0f, 2.3f, 0f), new Vector3(0.99f, 0.42f, 1.1f), cloth, cloth * 0.8f, 12, 6);      // the team's cloth over the back
            else Blob(parts.body, new Vector3(0f, 2.15f, -0.1f), new Vector3(1.04f, 0.42f, 1.05f), cloth, cloth * 0.8f, 12, 6);
            Part(b, dino, "Body", parts.body, Vector3.zero, bare);
            Part(b, dino, "Head", parts.head, parts.headPivot, bare);
            Part(b, dino, "Tail", parts.tail, parts.tailPivot, bare);
            string[] legs = { "Leg FL", "Leg FR", "Leg BL", "Leg BR" };
            for (int l = 0; l < 4; l++) Part(b, dino, legs[l], parts.leg[l], parts.hips[l], bare);
            Part(b, dino.transform.Find("Head").gameObject, "Angry Eyes", parts.eyes, Vector3.zero, glowMat).SetActive(false);
        }
        scarf = oldScarf;

        // the trophies, in a cabinet against the hall's wall beyond the blue pad: golden three-horned dinosaurs on a base
        {
            Vector2 at = Round(PadBearing + 17f, WinterIsleMine.HallRadius - 1.4f);
            Vector2 side = new Vector2(-(at - hub).normalized.y, (at - hub).normalized.x), outw = (at - hub).normalized;
            float yaw = FaceHub(at);
            var cab = new MeshBuilder();
            Kit.AddBox(cab, L(W(at + outw * 0.3f, 0f)), new Vector3(2.4f, 1.9f, 0.1f), darkWood, yaw - club.transform.eulerAngles.y);
            foreach (float h in new[] { 0f, 0.62f, 1.24f })
                Kit.AddBox(cab, L(W(at, h)), new Vector3(2.4f, 0.08f, 0.6f), wood, yaw - club.transform.eulerAngles.y);
            foreach (int sg in new[] { -1, 1 })
                Kit.AddBox(cab, L(W(at + side * (sg * 1.2f), 0f)), new Vector3(0.08f, 1.9f, 0.6f), darkWood, yaw - club.transform.eulerAngles.y);
            Put("Trophy Cabinet", cab, bare, true);
            var trophy = new MeshBuilder();
            Kit.AddBox(trophy, new Vector3(0f, -0.13f, 0f), new Vector3(0.2f, 0.05f, 0.28f), darkWood);
            Kit.AddBox(trophy, new Vector3(0f, -0.08f, 0f), new Vector3(0.16f, 0.025f, 0.24f), gold);
            Blob(trophy, new Vector3(0f, 0.02f, 0f), new Vector3(0.07f, 0.065f, 0.12f), gold, gold * 0.85f, 10, 6);
            Blob(trophy, new Vector3(0f, 0.03f, 0.13f), new Vector3(0.045f, 0.042f, 0.055f), gold, gold * 0.85f, 8, 5);
            foreach (int sg in new[] { -1, 1 }) Cone(trophy, new Vector3(0.018f * sg, 0.05f, 0.15f), new Vector3(0.026f * sg, 0.1f, 0.21f), 0.009f, gold * 1.1f, 6);
            Cone(trophy, new Vector3(0f, 0.03f, 0.17f), new Vector3(0f, 0.05f, 0.21f), 0.008f, gold * 1.1f, 6);
            Cone(trophy, new Vector3(0f, 0.02f, -0.1f), new Vector3(0f, -0.02f, -0.22f), 0.03f, gold, 8);
            foreach (int lx in new[] { -1, 1 }) foreach (int lz in new[] { -1, 1 })
                Tube(trophy, new Vector3(0.045f * lx, -0.01f, 0.07f * lz), new Vector3(0.045f * lx, -0.06f, 0.07f * lz), 0.018f, 0.016f, gold, 6);
            for (int n = 0; n < Trophies; n++)
            {
                Vector2 spot = at + side * (-0.9f + 0.6f * (n % 4));
                float h = n < 4 ? 0.62f : 1.24f;
                Piece item = b.Item("Fight Trophy " + (n + 1), trophy.ToMesh(), bare,      // (a mesh of its own: an item saves its mesh under its name)
                     spot.x - root.x, spot.y - root.z, floor - root.y + h + 0.28f, 0.6f, false);
                item.Transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                Component puzzleItem = item.Component("PuzzleItem");
                Sdk.Set(puzzleItem, "savesOnReload", false);
                Sdk.Set(puzzleItem, "canBelt", true);
                Sdk.Set(puzzleItem, "canBackpack", true);
            }
        }
        Debug.Log("[BWM] Dinosaurs: the fight club in the mine's hall at " + Sdk.F(arena.x) + ", " + Sdk.F(arena.y) + " (bearing " + Sdk.F(bearing) + " from the hall's middle, "
            + Sdk.F(gap) + " degrees from the line's ways in), " + Trophies + " trophies");
    }
}
