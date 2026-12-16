// Dinosaurs (a scenery pack): friendly walking dinosaurs on the Winter Isle, built in code, that Winter Walk's
// DinoDriver walks about their homes. They stay friendly until a player makes enough noise near them (voice, sprinting,
// jumping, waving, a megaphone or cowbell); then they chase that player at 95 % of a player's sprinting speed, and a
// player they catch drops everything they carry where they stand and wakes at the last tower they visited.
// Each dinosaur is "Dino <n> <Species>" with child parts that the driver animates: "Body", "Head" (neck and head,
// pivoting at the shoulders), "Tail" (pivoting at the hips), "Leg FL/FR/BL/BR" (pivoting at the hip), and "Angry Eyes"
// (glowing red, hidden until it chases), "Saddle" (a seat for a rider: see Saddle below). "Dino Control" carries the
// DinoControl script (host orders, players' reports); "Dino Sounds" (switched off) the snort and bellow.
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
        Color[] accents = { B(206, 104, 50), B(196, 64, 58), B(226, 150, 40), B(60, 120, 170) };
        var shot = new bool[3];
        for (int i = 0; i < Homes.Length; i++)
        {
            var (at, _, kind) = Homes[i];
            var dino = new GameObject("Dino " + i + " " + Species[kind]);
            dino.transform.SetParent(b.Root.transform, false);
            float y = b.Ground.At(at.x, at.y, out float gy) ? gy : root.y;
            dino.transform.position = new Vector3(at.x, y, at.y);
            dino.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
            Color skin = skins[(i + kind) % skins.Length], belly = Color.Lerp(skin, B(232, 222, 192), 0.55f), dark = skin * 0.55f;
            dark.a = 1f;
            var look = new Look { skin = skin, belly = belly, dark = dark, accent = accents[(i * 3 + kind) % accents.Length], scarf = scarf, hat = kind == 0, rideable = true, seed = 100 + i * 17 };
            Made made = BuildDino(b, dino.transform, kind, "Dino " + i + " " + Species[kind] + " Skin", look, bare, glowMat, kind == 0 ? 0.08f : 0.065f);
            Saddle(b, dino, made.seat, made.built.body);
            if (!shot[kind]) { shot[kind] = true; Preview.CloseUps(dino, "Dino-" + Species[kind]); }
        }
        var control = new Piece(new GameObject("Dino Control"));
        control.Transform.SetParent(b.Root.transform, false);
        Component script = b.AddCustomScript(control, "DinoControl");
        CrossbowRack(b, bare, script);
        DinoSounds(b);
        Debug.Log("[BWM] Dinosaurs: " + Homes.Length + " at their homes");
        Monster(b, bare, glowMat);
        Moth(b, bare, glowMat);
    }

    // Riding (2026-12-10; the user: "make the wild dinosaurs rideable by players who sneak up to them and use the action
    // button"). Each dinosaur carries one of the game's seats, "Saddle", on its back, in the carousel pony's pose (the
    // game's own straddling pose). Nobody clicks it: its click box is a speck inside the body, and Winter Walk
    // (DinoDriver.Ride.cs) sits a player in it when they press use looking at a dinosaur that has not noticed them. No
    // saddle is drawn: they are wild. Where it goes comes from each body (BuildDino's seat, on the top of its back: the
    // long-neck's over its shoulders behind the neck, the plated one's ahead of its plates, the three-horned one's in the
    // middle of its back); Winter Walk keeps it on the spine bone as the body moves, so a rider bobs with the walk.
    // the sitting point over the back's top. (It was 0.45, as every chair of ours then: but a chair's rider sits on its
    // seat with the legs hanging ahead, and astride a back that left them hovering 0.25 m over it, as the trailer showed:
    // measured on all three on 2026-12-16)
    public static float RideUp = 0.2f;

    static void Saddle(PuzzleBuilder b, GameObject dino, Vector3 at, GameObject skin)
    {
        var seat = new Piece(new GameObject("Saddle"));
        seat.Transform.SetParent(dino.transform, false);
        seat.Transform.localPosition = at;
        seat.Transform.localRotation = Quaternion.identity;
        b.AddScript(seat, "PuzzleSeat");
        seat.Set("PuzzleSeat", "pose", (int)BigPuzzleSDK.PuzzleSeatPose.CarouselPony);
        seat.Set("PuzzleSeat", "seatOffset", new Vector3(0f, RideUp, 0f));
        seat.Set("PuzzleSeat", "clickCenter", new Vector3(0f, -0.6f, 0f));      // (inside the body: not clicked)
        seat.Set("PuzzleSeat", "clickSize", new Vector3(0.02f, 0.02f, 0.02f));
        // where the rider's feet go ("Stirrup L", "Stirrup R"; nothing is drawn): either side of the back, on the skin, the toes
        // ahead and a little out. The pose's own feet hang straight down, inside the animal (Winter Walk's GearFit.Straddle)
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 over = at + new Vector3(side * 0.47f, 0f, 0.17f);
            if (!OnSkin(skin, over, out Vector3 point, out Vector3 normal)) { Debug.LogWarning("[BWM] Dinosaurs: no skin under a rider's foot on " + dino.name); continue; }
            var stirrup = new GameObject(side < 0 ? "Stirrup L" : "Stirrup R");
            stirrup.transform.SetParent(seat.Transform, false);
            stirrup.transform.localPosition = point - at + normal * 0.012f;
            stirrup.transform.localRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(new Vector3(side * 0.45f, 0f, 1f), normal).normalized, normal);
            if (!stirrupsLogged) Debug.Log("[BWM] Dinosaurs: " + dino.name + "'s " + stirrup.name + " " + Sdk.F(at.y - point.y) + " m below the seat");
        }
        if (dino.name.Contains("Plated")) stirrupsLogged = true;
    }
    static bool stirrupsLogged;

    // the skin's highest point under a place (the dinosaur's own space, as built: its bones at rest)
    static bool OnSkin(GameObject skin, Vector3 over, out Vector3 point, out Vector3 normal)
    {
        point = over; normal = Vector3.up;
        Mesh m = skin.GetComponent<SkinnedMeshRenderer>().sharedMesh;
        Vector3[] v = m.vertices; int[] t = m.triangles;
        float best = float.NegativeInfinity;
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Mathf.Abs(d) < 1e-9f) continue;
            float u = ((b.z - c.z) * (over.x - c.x) + (c.x - b.x) * (over.z - c.z)) / d, w = ((c.z - a.z) * (over.x - c.x) + (a.x - c.x) * (over.z - c.z)) / d, q = 1f - u - w;
            if (u < 0f || w < 0f || q < 0f) continue;
            float y = a.y * u + b.y * w + c.y * q;
            if (y <= best || y > over.y + 0.6f) continue;      // (not a scarf or a plate standing over the back)
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            best = y; point = new Vector3(over.x, y, over.z); normal = n.y < 0f ? -n : n;
        }
        return best > float.NegativeInfinity;
    }

    // a dinosaur's snort when it notices someone creeping up, and its bellow (tools\fightsound.py's, the fight club's too),
    // on sources Winter Walk copies and plays at the level the game's sliders give
    static void DinoSounds(PuzzleBuilder b)
    {
        var store = new GameObject("Dino Sounds");
        store.transform.SetParent(b.Root.transform, false);
        foreach (string name in new[] { "Snort", "Bellow" })
        {
            var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Fight/Fight" + name + ".wav");
            if (clip == null) throw new System.Exception("Dinosaurs: Assets/Audio/Fight/Fight" + name + ".wav is missing (python tools/fightsound.py makes it)");
            var go = new GameObject("Dino Sound " + name);
            go.transform.SetParent(store.transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip; source.loop = false; source.playOnAwake = false; source.volume = 1f;
            source.spatialBlend = 1f; source.dopplerLevel = 0f; source.spread = 40f; source.priority = 100;
            source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 5f; source.maxDistance = 120f;
        }
        store.SetActive(false);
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

    // ---- shapes, each part built about its own pivot ----
    internal static void Quad(MeshBuilder mb, Vector3 a, Vector3 bq, Vector3 c, Vector3 d, Vector3 outward, Color col)
    {
        if (Vector3.Dot(Vector3.Cross(d - a, bq - a), outward) >= 0f) mb.Quad(a, bq, c, d, col);
        else mb.Quad(a, d, c, bq, col);
    }
    // an ellipsoid, lighter underneath
    internal static void Blob(MeshBuilder mb, Vector3 c, Vector3 r, Color top, Color under, int seg = 10, int rings = 7)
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
    internal static void Tube(MeshBuilder mb, Vector3 a, Vector3 bEnd, float ra, float rb, Color col, int seg = 8)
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
    internal static void Cone(MeshBuilder mb, Vector3 foot, Vector3 tip, float r, Color col, int seg = 8)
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
    internal static Color scarf = new Color(200 / 255f, 30 / 255f, 35 / 255f).linear;      // (the fight club's fighters wear their team's: FightClubPuzzle)
}
