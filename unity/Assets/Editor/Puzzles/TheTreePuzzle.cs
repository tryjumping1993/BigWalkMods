// The Tree: the winter edition's gourd tower, a great Christmas tree in the island's central plaza.
//
// Every puzzle on the island rewards a gourd. The first five go to the airfield's control tower by the bridge (its
// hangar's planes; Winter Walk's PlaneDriver watches "Airport Plinth 1".."5"), the next five round the tree's foot:
// five plinths, and holding the button opens the next empty one. When all five hold a gourd the gondola opens (Winter
// Walk's GondolaDriver watches "Tree Plinth 1".."5"). The next five go to the mine tower (the mine), five to the
// railway's water tower by the Plaza Halt (the trains), and the last twenty to the summit, where a ring of plinths
// stands round a great gold star with its own hold button. (Until 2026-11-29 the tree's came first and the airport's
// third.)
//
// All 45 plinths are in this one pack and in one Tower Button list (airport first), because the SDK puts gourds
// back from a save only into the plinths of a single Tower-type pack; a summit in a pack of its own would lose
// its gourds on every reload. The SDK shows only as many plinths as there are modded puzzles installed, first
// first, so the summit's plinths appear as puzzles are added. Lights wind up the tree and ring the plaza.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class TheTreePuzzle : PuzzleDef
{
    public override string Name => "TheTree";
    public override int PuzzleType => 1;                                             // Tower
    public override Vector2 Footprint => new Vector2(WinterIslePuzzle.PlazaRadius * 2f, WinterIslePuzzle.PlazaRadius * 2f);
    public override Vector2? FixedSite => WinterIslePuzzle.Plaza;

    const float TreeHeight = 19f;
    const int TreePlinths = 5, SummitPlinths = 20;
    const float SummitRing = 9f;
    const float RingRadius = 6.2f;
    static readonly Color Stone = new Color(0.50f, 0.52f, 0.56f);
    static readonly Color Wood = new Color(0.36f, 0.25f, 0.17f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.2f);
    // The base game's gourd towers (the lookouts: the blue tube, the red cone, the yellow zigzag, the green hourglass) stand
    // 16.5 m to their roof and 15 m across. Ours are each grown, keeping their own shape, to stand that high to the top of
    // their main body (the user, 2026-11-29: "convert the towers to be the same size as the ones in the base game"); being
    // slender, they are 7 to 10 m across. The tree is 19 m already.
    const float TowerHeight = 16.5f;

    const float MineGrow = TowerHeight / 10.65f, AirportGrow = TowerHeight / 12.95f, TrainGrow = TowerHeight / 13.38f;      // (over the cap's, the roof's and the tank's roof's top)
    const float MineOut = (MineGrow - 1f) * 2.2f;              // how much further out the mine tower's sides stand

    // The five towers as someone walks up to them, for what other packs stand before them (Island Gear's firework stations):
    // each one's middle (world x, z), the way its front looks, how far out its body reaches, the things standing round it
    // (plinths, the hold button's post, the radio, the light posts), and where a pair of things flanking it looks best:
    // 'ahead' of its middle and 'aside' of the line through it
    // ('open': places to be left clear round, with how far)
    public struct Front { public string name; public Vector2 spot, front; public float body, ahead, aside; public List<Vector2> parts; public List<(Vector2 at, float keep)> open; }
    public static List<Front> Fronts()
    {
        var all = new List<Front>();
        // an arc of plinths before a tower (PlinthArc, MineTower): its middle 'centre' ahead of the tower's
        Front Arc(string name, Vector2 spot, Vector2 front, float centre, float radius, float post, float postOut, float body)
        {
            Vector2 along = new Vector2(-front.y, front.x);
            var parts = new List<Vector2>();
            for (int i = 0; i < 5; i++) { float a = (i - 2f) * 0.5f; parts.Add(spot + front * (centre + Mathf.Cos(a) * radius) + along * (Mathf.Sin(a) * radius)); }
            Vector2 button = spot + front * post - along * postOut;
            parts.Add(button); parts.Add(button - along * 2.4f);
            for (int i = 0; i <= 6; i++) { float a = (i - 3) * 0.5f; parts.Add(spot + front * (centre + Mathf.Cos(a) * (radius + 1.3f)) + along * (Mathf.Sin(a) * (radius + 1.3f))); }
            return new Front { name = name, spot = spot, front = front, body = body, ahead = post, aside = postOut + 2.4f + 2.6f, parts = parts };
        }
        float airport = 1.2f + (AirportGrow - 1f) * 2.6f, train = 1.0f + (TrainGrow - 1f) * 2.8f;
        all.Add(Arc("Airport", WinterIsleAirport.TowerSpot, WinterIsleAirport.TowerFacing, airport, 5f, airport + 2.6f, 6.4f, 3.5f));
        {
            // The Tree: a ring of plinths round it, the button to the south where the path comes in, its radio beside it
            Vector2 spot = WinterIslePuzzle.Plaza;
            var parts = new List<Vector2> { spot + new Vector2(0f, -(RingRadius + 3.2f)), spot + new Vector2(2.4f, -(RingRadius + 3.4f)), spot + new Vector2(9f, 2f) };      // (the last: the light guns' bench)
            for (int i = 0; i < TreePlinths; i++) { float a = Mathf.PI * 1.5f - 2f * Mathf.PI * i / TreePlinths; parts.Add(spot + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * RingRadius); }
            all.Add(new Front { name = "Tree", spot = spot, front = new Vector2(0f, -1f), body = 6.5f, ahead = RingRadius + 4.2f, aside = 7.5f, parts = parts });
        }
        if (WinterIsleMine.Load())
        {
            Front mine = Arc("Mine", WinterIsleMine.Tower, WinterIsleMine.TowerFacing, -1.2f, 4.3f + MineOut, 1.4f + MineOut, 3.6f + MineOut, 3.8f);
            Vector2 looks = WinterIsleMine.TowerFacing.normalized;      // (the yard's sign, and before it whoever reads it: one of the first pair stood in front of its pick and hammer)
            mine.open = new List<(Vector2, float)> { (WinterIsleMine.YardSign, 2.8f), (WinterIsleMine.YardSign + looks * 2.5f, 2.8f), (WinterIsleMine.YardSign + looks * 5.5f, 3f) };
            all.Add(mine);
        }
        if (WinterIsleRail.Load())
        {
            Vector2 spot = WinterIsleRail.TowerSpot(out Vector2 toTrack);
            all.Add(Arc("Train", spot, -toTrack, train, 4.6f, train + 2.6f, 6f, 3.5f));
        }
        {
            Vector2 spot = WinterIslePuzzle.Summit, front = (WinterIslePuzzle.GondolaTop - spot).normalized;
            var parts = new List<Vector2> { WinterIslePuzzle.GondolaTop, WinterIslePuzzle.GondolaTop + front * 5f };
            for (int i = 0; i < 24; i++) { float a = 2f * Mathf.PI * i / 24f; parts.Add(spot + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (SummitRing + 1.6f)); }
            all.Add(new Front { name = "Summit", spot = spot, front = front, body = SummitRing + 2.2f, ahead = 6f, aside = SummitRing + 4f, parts = parts });
        }
        return all;
    }

    // A mesh grown by 's' about 'about' (a tower's foot)
    static Mesh Grown(Mesh m, Vector3 about, float s)
    {
        Vector3[] v = m.vertices;
        for (int i = 0; i < v.Length; i++) v[i] = about + (v[i] - about) * s;
        m.vertices = v;
        m.RecalculateBounds();
        return m;
    }

    static Material LanternGlow(PuzzleBuilder b) => b.ShaderMaterial("BWM/FairyLight", "Lantern Glow", m => { m.SetFloat("_Twinkle", 0.12f); m.SetFloat("_Glow", 2.2f); m.SetFloat("_Speed", 3.1f); });

    // A present: a box with rounded edges (its foot's middle at 'foot'), a ribbon both ways round it, a bow of two loops
    internal static void Present(MeshBuilder mb, Vector3 foot, Vector3 size, Color paper, Color ribbon, float yaw, bool bow)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 c = foot + Vector3.up * (size.y / 2f);
        Shapes.Bevel(mb, c, size, Mathf.Min(size.x, size.z) * 0.04f, paper, q);
        Shapes.Bevel(mb, c, new Vector3(size.x + 0.012f, size.y + 0.008f, Mathf.Max(0.05f, size.z * 0.12f)), 0f, ribbon, q);
        Shapes.Bevel(mb, c, new Vector3(Mathf.Max(0.05f, size.x * 0.12f), size.y + 0.008f, size.z + 0.012f), 0f, ribbon, q);
        if (!bow) return;
        Vector3 top = foot + Vector3.up * (size.y + 0.01f);
        float r = Mathf.Min(size.x, size.z) * 0.13f;
        foreach (int s in new[] { -1, 1 })
            Shapes.Torus(mb, top + q * new Vector3(s * r * 1.1f, r * 0.5f, 0f), q * new Vector3(0f, 0.35f, 1f), r, r * 0.3f, ribbon, 10, 4);
        Shapes.Ball(mb, top + Vector3.up * (r * 0.3f), r * 0.45f, ribbon, 6, 3);
    }

    // A radio by a tower (2026-11-29, the user: "add permanent radios near the towers"): a mark where Winter Walk puts a
    // copy of the game's own fixed radio, whole (its stand, its microphone, its 10 m antenna), tuned to the walkie-talkies'
    // channel (Radios), as the base game's towers have one on their roofs. The radio's foot is 0.23 m under the mark; it
    // faces 'yaw', its microphone towards whoever stands there
    static void TowerRadio(PuzzleBuilder b, string tower, Vector2 at, float yaw)
    {
        Piece mark = b.Empty("Fixed Radio Tower " + tower, at.x, at.y, 0.23f, true);
        mark.Transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, yaw, 0f);
    }

    public override void Build(PuzzleBuilder b)
    {
        b.DebugTeleport(0f, -14f);
        Material snowy = b.ShaderMaterial("BWM/Snowy", "Snowy");
        Material stone = b.ShaderMaterial("BWM/Snowy", "Stone", m => { m.SetFloat("_SnowLine", 0.93f); m.SetFloat("_SnowNoise", 0.5f); });
        Material bare = b.ShaderMaterial("BWM/Snowy", "Bare", m => m.SetFloat("_SnowLine", 2f));      // never takes snow
        // the link Winter Walk's network id check rides on (SharedIds.cs, winterwalk\SharedIds.cs)
        b.AddCustomScript(b.Empty("Shared Ids", 0f, 0f, 0f), "SharedIds");

        // ---- the tree, on a round stone step ----
        var step = new MeshBuilder();
        Kit.AddDisc(step, Vector3.zero, RingRadius + 1.6f, 0.3f, Stone, 32);
        Kit.AddDisc(step, Vector3.up * 0.3f, RingRadius - 1.4f, 0.3f, Stone * 0.92f, 32);
        b.MeshPiece("Step", step.ToMesh(), stone);

        // a great snow-laden fir, the same make as the island's (Kit.AddFir), decked with baubles
        Material fir = b.ShaderMaterial("BWM/Fir", "Fir", m => Kit.SetTreeMaps(m, "FirBark"));
        var tree = new MeshBuilder();
        Kit.AddFir(tree, Vector3.up * 0.6f, TreeHeight, 2026, 1.4f);
        Kit.AddFir(tree, Vector3.up * 0.6f, TreeHeight * 0.97f, 1225, 0.9f);      // a second set of boughs, for a full crown
        Piece pine = b.MeshPiece("Tree", tree.ToMesh(true), fir, false);

        var baubles = new MeshBuilder();
        var random = new System.Random(2512);
        Color[] colours = { new Color(0.85f, 0.08f, 0.1f), new Color(1f, 0.75f, 0.18f), new Color(0.82f, 0.85f, 0.9f), new Color(0.15f, 0.35f, 0.9f), new Color(0.75f, 0.1f, 0.12f) };
        for (int i = 0; i < 90; i++)
        {
            float t = 0.06f + 0.86f * (float)random.NextDouble();
            float y = 0.6f + TreeHeight * (0.14f + 0.79f * t);
            float r = (TreeHeight * 0.36f * Mathf.Pow(1f - t, 0.95f) + 0.25f) * (0.78f + 0.15f * (float)random.NextDouble());
            float a = (float)random.NextDouble() * Mathf.PI * 2f;
            var at = new Vector3(Mathf.Cos(a) * r, y - r * 0.42f, Mathf.Sin(a) * r);
            Kit.AddBall(baubles, at, 0.17f + 0.1f * (float)random.NextDouble() * (1f - t), colours[i % colours.Length]);
        }
        b.MeshPiece("Baubles", baubles.ToMesh(), bare, false);
        CapsuleCollider trunk = pine.Go.AddComponent<CapsuleCollider>();
        trunk.center = Vector3.up * (0.6f + TreeHeight * 0.2f);
        trunk.radius = 0.7f;
        trunk.height = TreeHeight * 0.45f;

        var star = new MeshBuilder();
        // (2026-12-21: the star shines, with a flare of rays at its middle that comes on after the last of the island's
        // bulbs at dusk. It was painted gold, lit only by what was near: at night the top of the Christmas tree was dark)
        Kit.AddStar(star, Vector3.up * (0.6f + TreeHeight + 0.55f), 0.9f, 0.22f, Gold, 0.37f);      // (lights-atmosphere)
        b.MeshPiece("Star", star.ToMesh(), Kit.StarGlow(b), false);      // (lights-atmosphere)
        Kit.StarFlare(b, "Star Flare", Vector3.up * (0.6f + TreeHeight + 0.55f), 0.9f, 3.5f);      // (lights-atmosphere)

        // ---- presents piled under the boughs, between the plinths: wrapped boxes of every size, tied with ribbon ----
        {
            var presents = new MeshBuilder();
            var pr = new System.Random(1224);
            float R(float lo, float hi) => lo + (hi - lo) * (float)pr.NextDouble();
            Color[] paper = { new Color(0.8f, 0.1f, 0.1f), new Color(0.1f, 0.42f, 0.2f), new Color(0.15f, 0.3f, 0.75f), new Color(0.95f, 0.75f, 0.2f), new Color(0.92f, 0.92f, 0.9f), new Color(0.55f, 0.15f, 0.55f) };
            Color[] ribbon = { new Color(0.95f, 0.8f, 0.3f), new Color(0.95f, 0.95f, 0.92f), new Color(0.8f, 0.1f, 0.1f) };
            for (int i = 0; i < 18; i++)
            {
                // in clusters between the plinths, out at the boughs' tips where they show (deep under them they were hidden)
                float a = Mathf.PI * 1.5f - 2f * Mathf.PI * (i % 5) / 5f - Mathf.PI / 5f + R(-0.22f, 0.22f), r = R(4.6f, 6.4f);
                float sx = R(0.4f, 0.95f), sy = R(0.3f, 0.75f), sz = R(0.4f, 0.95f), yaw = R(0f, 90f);
                var at = new Vector3(Mathf.Cos(a) * r, 0.6f, Mathf.Sin(a) * r);
                Color c = paper[pr.Next(paper.Length)], band = ribbon[pr.Next(ribbon.Length)];
                Present(presents, at, new Vector3(sx, sy, sz), c, band, yaw, true);
                if (pr.NextDouble() < 0.4)      // a smaller one on top
                {
                    float tx = sx * 0.55f, ty = sy * 0.6f, tz = sz * 0.55f;
                    Color c2 = paper[pr.Next(paper.Length)];
                    Present(presents, at + Vector3.up * sy, new Vector3(tx, ty, tz), c2, band, yaw + 25f, false);
                }
            }
            b.MeshPiece("Presents", presents.ToMesh(), bare, false);
        }

        // ---- jetpacks among the presents: two in each of three opened boxes, its lid leaning beside it, to pick up.
        //      Whoever holds one wears it (Winter Walk's JetpackDriver finds them by name: "Jetpack 1", "Jetpack 2", ...),
        //      and one left lying comes back to its box (DiscGolf). Until 2026-11-29 walking up to a box strapped one on
        //      (the user: "walk-up pickup should also be removed for skis and jetpacks"). The model Winter Walk hangs on a
        //      player's back is kept hidden here as "Jetpack Model" ----
        {
            var opened = new MeshBuilder();      // (since 2026-12-11 its collider; 'openedLook' is drawn)
            var openedLook = new MeshBuilder();
            var model = new MeshBuilder();
            ItemModels.Jetpack(model, Vector3.zero, 0f);      // (drawn in detail since 2026-12-16)
            int jetpacks = 0;
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.PI * 0.5f + 2f * Mathf.PI * i / 3f + 0.35f, r = 7.4f;
                var at = new Vector3(Mathf.Cos(a) * r, 0.6f, Mathf.Sin(a) * r);
                float facing = Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg;      // looking out from the tree
                Color paper = i == 0 ? new Color(0.8f, 0.1f, 0.1f) : i == 1 ? new Color(0.12f, 0.42f, 0.2f) : new Color(0.15f, 0.3f, 0.75f);
                Quaternion turn = Quaternion.Euler(0f, facing, 0f);
                Kit.AddBox(opened, at, new Vector3(1.0f, 0.35f, 0.8f), paper, facing);                                      // the box, opened
                Kit.AddBox(opened, at + turn * new Vector3(0f, 0f, 0f), new Vector3(1.02f, 0.36f, 0.1f), Gold, facing);    // its ribbon
                Kit.AddBox(opened, at + turn * new Vector3(0.85f, 0f, 0.1f), new Vector3(1.0f, 0.06f, 0.8f), paper, facing + 18f);      // the lid, on the snow beside it
                {
                    // drawn: an open box (its walls, a tissue lining), its ribbon, the lid leaning on the snow with its bow
                    Quaternion q = Quaternion.Euler(0f, facing, 0f);
                    foreach (int sgn in new[] { -1, 1 })
                    {
                        Shapes.Bevel(openedLook, at + q * new Vector3(sgn * 0.47f, 0.175f, 0f), new Vector3(0.06f, 0.35f, 0.8f), 0.01f, paper, q);
                        Shapes.Bevel(openedLook, at + q * new Vector3(0f, 0.175f, sgn * 0.37f), new Vector3(0.88f, 0.35f, 0.06f), 0.01f, paper, q);
                    }
                    Shapes.Bevel(openedLook, at + q * new Vector3(0f, 0.03f, 0f), new Vector3(0.9f, 0.06f, 0.7f), 0f, paper, q);
                    for (int k = 0; k < 6; k++)
                        Creature.Ellipsoid(openedLook, at + q * new Vector3(-0.35f + k * 0.14f, 0.33f, (k % 2 == 0 ? 0.3f : -0.3f)), new Vector3(0.09f, 0.05f, 0.07f), q, d => new Color(0.95f, 0.95f, 0.92f), 6, 3);
                    Shapes.Bevel(openedLook, at + q * new Vector3(0f, 0.18f, 0f), new Vector3(1.02f, 0.36f, 0.1f), 0f, Gold, q);
                    Quaternion lq = Quaternion.Euler(0f, facing + 18f, 0f);
                    Vector3 lid = at + turn * new Vector3(0.85f, 0f, 0.1f);
                    Shapes.Bevel(openedLook, lid + Vector3.up * 0.03f, new Vector3(1.0f, 0.06f, 0.8f), 0.012f, paper, lq);
                    Shapes.Bevel(openedLook, lid + Vector3.up * 0.031f, new Vector3(1.02f, 0.062f, 0.1f), 0f, Gold, lq);
                    Shapes.Bevel(openedLook, lid + Vector3.up * 0.031f, new Vector3(0.1f, 0.062f, 0.82f), 0f, Gold, lq);
                    foreach (int sgn in new[] { -1, 1 })
                        Shapes.Torus(openedLook, lid + Vector3.up * 0.1f + lq * new Vector3(sgn * 0.08f, 0f, 0f), lq * new Vector3(0f, 0.3f, 1f), 0.08f, 0.022f, Gold, 10, 4);
                    Shapes.Ball(openedLook, lid + Vector3.up * 0.08f, 0.035f, Gold, 6, 3);
                }
                foreach (float side in new[] { -0.25f, 0.25f })
                {
                    Vector3 p = at + turn * new Vector3(side, 0f, 0f) + Vector3.up * 0.3f;      // (the model's origin is its foot)
                    Piece jetItem = b.Item("Jetpack " + (++jetpacks), model.ToMesh(), bare, p.x, p.z, p.y, 4f, false).Set("PuzzleItem", "savesOnReload", false);      // (a mesh each: a piece's mesh is saved under its name)
                    jetItem.Transform.rotation = Quaternion.Euler(0f, facing, 0f);
                }
            }
            Piece jetPresents = b.MeshPiece("Jetpack Presents", openedLook.ToMesh(), bare, false);
            jetPresents.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Jetpack Presents Collider", opened.ToMesh());
            var models = new GameObject("Jetpack Models");
            models.transform.SetParent(b.Root.transform, false);
            var jet = new GameObject("Jetpack Model");
            jet.transform.SetParent(models.transform, false);
            jet.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Jetpack Model", model.ToMesh());
            jet.AddComponent<MeshRenderer>().sharedMaterial = bare;
            var flameGo = new GameObject("Flame");
            flameGo.transform.SetParent(jet.transform, false);
            flameGo.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Jetpack Flame", ItemModels.JetpackFlame());      // (under its nozzles, shown while it fires)
            flameGo.AddComponent<MeshRenderer>().sharedMaterial = b.ShaderMaterial("BWM/JetFlame", "Jet Flame");
            // its harness, worn round the player's body (GearFit.cs): the shoulder loops about the torso, the belt about the bottom
            foreach (var (name, strap) in new[] { ("Jetpack Harness Top", ItemModels.HarnessTop()), ("Jetpack Harness Belt", ItemModels.HarnessBelt()) })
            {
                var go = new GameObject(name);
                go.transform.SetParent(models.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh(name, strap);
                go.AddComponent<MeshRenderer>().sharedMaterial = bare;
            }
            ItemModels.CloseUps(bare);
            models.SetActive(false);
        }

        // ---- lights winding up the tree: five turns, hugging the boughs ----
        var spiral = new List<Vector3>();
        const int points = 60;
        for (int i = 0; i <= points; i++)
        {
            float t = (float)i / points;
            float y = 0.6f + TreeHeight * (0.17f + 0.78f * t);
            float r = TreeHeight * 0.31f * (1f - t * 0.93f) + 0.2f;
            float a = t * 5f * 2f * Mathf.PI;
            spiral.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
        }
        Kit.LightString(b, "Tree Lights", spiral, 0.06f, 0.42f, false, false, 5, null, 1);      // (lights-atmosphere) programme 1: a swell that climbs the spiral to the star

        // ---- the first five: a ring of plinths round the tree, facing outwards, filled clockwise from the south ----
        var treePlinths = new List<UnityEngine.Object>();
        for (int i = 0; i < TreePlinths; i++)
        {
            float a = Mathf.PI * 1.5f - 2f * Mathf.PI * i / TreePlinths;      // start at -z (south), go clockwise seen from above
            float x = Mathf.Cos(a) * RingRadius, z = Mathf.Sin(a) * RingRadius;
            Piece plinth = b.Empty("Tree Plinth " + (i + 1), x, z, 0.3f, false);
            plinth.Transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, Mathf.Atan2(x, z) * Mathf.Rad2Deg, 0f);
            treePlinths.Add(b.AddScript(plinth, "PuzzleGourdPlinth"));
        }
        // the list fills in this order: the airport tower's five (the hangar's planes; first since 2026-11-29, the user:
        // the airstrip "just closer to the beginning of the mod"), the tree's five (the gondola), the mine tower's five
        // (the mine), the train tower's five (the railway), the summit's twenty. A save fills them from the first,
        // whatever order they were filled in
        var plinths = new List<UnityEngine.Object>();
        plinths.AddRange(AirportTower(b, snowy));
        plinths.AddRange(treePlinths);
        plinths.AddRange(MineTower(b, snowy));
        plinths.AddRange(TrainTower(b, snowy));
        var summitPlinths = Summit(b, stone, bare, snowy);
        plinths.AddRange(summitPlinths);

        // ---- the button that opens the next plinth, on a post in front of the tree ----
        b.Box("Button Post", 0f, -(RingRadius + 3.2f), new Vector3(0.3f, 1.35f, 0.22f), Wood, 0f, 0f, false);
        Piece button = b.Part("Button Hold", 0f, -(RingRadius + 3.2f) - 0.11f, 1.15f, 180f, false);
        Sdk.Add(b.AddScript(button, "TowerButton"), "plinths", plinths.ToArray());
        TowerRadio(b, "Tree", new Vector2(2.4f, -(RingRadius + 3.4f)), 180f);

        // ---- lights round the plaza: a sixteen-sided ring, open to the south where the path comes in ----
        var ring = new List<Vector3>();
        float outer = WinterIslePuzzle.PlazaRadius - 2.5f;
        for (int i = 1; i <= 15; i++)
        {
            float a = Mathf.PI * 1.5f + 2f * Mathf.PI * i / 16f;
            ring.Add(new Vector3(Mathf.Cos(a) * outer, 3f, Mathf.Sin(a) * outer));
        }
        Kit.LightString(b, "Plaza Lights", ring, 0.3f, 0.5f, true, true, 9);
    }

    // The mine tower, beside the track at the mine's first station (WinterIsleMine.Tower): a timber headframe with a
    // lantern at its top, five plinths in an arc before it and a hold button that opens them while it is held.
    // When the five hold gourds, Winter Walk opens the mine (MineDriver). Local coordinates are from the plaza.
    const int MinePlinths = 5;
    static List<UnityEngine.Object> MineTower(PuzzleBuilder b, Material snowy)
    {
        var plinths = new List<UnityEngine.Object>();
        if (!WinterIsleMine.Load()) { Debug.LogWarning("[BWM] The Tree: no mine yet (build WinterIsle first); the mine tower is left out"); return plinths; }
        Vector2 c = WinterIsleMine.Tower - WinterIslePuzzle.Plaza;
        Vector2 toTrack = WinterIsleMine.TowerFacing;               // the tower stands beside the track at the first station
        Vector2 along = new Vector2(-toTrack.y, toTrack.x);
        float yaw = Mathf.Atan2(toTrack.x, toTrack.y) * Mathf.Rad2Deg;
        Vector3 Here(float x, float z, float up) => b.WorldPoint(c.x + x, c.y + z, up) - b.Root.transform.position;
        Vector3 At(float forward, float side, float up) { Vector2 p = toTrack * forward + along * side; return Here(p.x, p.y, up); }
        var frame = new MeshBuilder();
        Color timber = new Color(0.5f, 0.35f, 0.2f), iron = new Color(0.22f, 0.22f, 0.25f);
        Kit.AddBox(frame, At(-1.2f, 0f, -0.4f), new Vector3(4.4f, 0.6f, 4.4f), Stone, yaw);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Kit.AddBox(frame, At(-1.2f + sz * 1.5f, sx * 1.5f, 0.2f), new Vector3(0.36f, 8.2f, 0.36f), timber, yaw);
        foreach (float up in new[] { 2.6f, 5.2f, 8.1f })
        {
            foreach (int sgn in new[] { -1, 1 })
            {
                Kit.AddBox(frame, At(-1.2f + sgn * 1.5f, 0f, up), new Vector3(3.3f, 0.26f, 0.26f), timber * 0.9f, yaw);
                Kit.AddBox(frame, At(-1.2f, sgn * 1.5f, up), new Vector3(0.26f, 0.26f, 3.3f), timber * 0.9f, yaw);
            }
        }
        Kit.AddBox(frame, At(-1.2f, 0f, 8.4f), new Vector3(4.2f, 0.3f, 4.2f), timber * 0.8f, yaw);             // the top deck
        Kit.AddBox(frame, At(-1.2f, 0f, 8.7f), new Vector3(0.3f, 1.7f, 2.2f), iron, yaw);                      // the winding wheel, edge on
        Kit.AddBox(frame, At(-1.2f, 0f, 9.15f), new Vector3(0.5f, 0.8f, 0.8f), iron * 1.3f, yaw);
        Kit.AddBox(frame, At(-1.2f, 0f, 10.4f), new Vector3(3.2f, 0.25f, 3.2f), new Color(0.55f, 0.16f, 0.13f), yaw);      // a red cap
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Kit.AddBox(frame, At(-1.2f + sz * 1.3f, sx * 1.3f, 8.7f), new Vector3(0.2f, 1.7f, 0.2f), timber, yaw);
        const float out1 = MineOut;
        // (2026-12-11: drawn by Buildings.MineHeadframe; the blocks above stay as its collider)
        var mineLook = new MeshBuilder(); var mineGlow = new MeshBuilder();
        Buildings.MineHeadframe(mineLook, mineGlow, At, Stone, timber, iron, new Color(0.55f, 0.16f, 0.13f));
        Piece mineTower = b.MeshPiece("Mine Tower", Grown(mineLook.ToMesh(), At(-1.2f, 0f, 0f), MineGrow), snowy, false);
        mineTower.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Mine Tower Collider", Grown(frame.ToMesh(), At(-1.2f, 0f, 0f), MineGrow));
        Preview.CloseUpsAloft(mineTower.Go, "Tower-Mine");
        b.MeshPiece("Mine Tower Lamp", Grown(mineGlow.ToMesh(), At(-1.2f, 0f, 0f), MineGrow), LanternGlow(b), false);

        for (int i = 0; i < MinePlinths; i++)
        {
            float a = (i - (MinePlinths - 1) / 2f) * 0.5f;
            Vector2 p = toTrack * (-1.2f + Mathf.Cos(a) * (4.3f + out1)) + along * (Mathf.Sin(a) * (4.3f + out1));
            Vector2 facing = (toTrack * Mathf.Cos(a) + along * Mathf.Sin(a)).normalized;
            Piece plinth = b.Empty("Mine Plinth " + (i + 1), c.x + p.x, c.y + p.y, 0.15f, true);
            plinth.Transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, Mathf.Atan2(facing.x, facing.y) * Mathf.Rad2Deg, 0f);
            plinths.Add(b.AddScript(plinth, "PuzzleGourdPlinth"));
        }
        Vector2 post = toTrack * (1.4f + out1) - along * (3.6f + out1);
        b.Box("Mine Button Post", c.x + post.x, c.y + post.y, new Vector3(0.3f, 1.35f, 0.22f), Wood, 0f, yaw, true);
        Vector2 face = post + toTrack * 0.11f;
        Piece button = b.Part("Button Hold", c.x + face.x, c.y + face.y, 1.15f, yaw, true);
        foreach (UnityEngine.Object p in plinths) button.On("PuzzleButton", "onPressed", p, "HoldToOpen");
        TowerRadio(b, "Mine", c + post - along * 2.4f, yaw);
        var lights = new List<Vector3>();
        for (int i = 0; i <= 6; i++)
        {
            float a = (i - 3) * 0.5f;
            Vector2 p = toTrack * (-1.2f + Mathf.Cos(a) * (5.6f + out1)) + along * (Mathf.Sin(a) * (5.6f + out1));
            lights.Add(new Vector3(c.x + p.x, 2.2f, c.y + p.y));
        }
        Kit.LightString(b, "Mine Tower Lights", lights, 0.3f, 0.5f, true, true, 31);
        return plinths;
    }

    // Five plinths in an arc before a tower at 'spot' (world x, z), the arc's middle 'centre' metres along 'toFront'
    // from the spot; a hold button on a post beside them that opens them while it is held; lights round the arc.
    // Local coordinates are from the plaza (this pack's root)
    static List<UnityEngine.Object> PlinthArc(PuzzleBuilder b, string prefix, Vector2 spot, Vector2 toFront, float centre, float radius, int seed)
    {
        var plinths = new List<UnityEngine.Object>();
        Vector2 c = spot - WinterIslePuzzle.Plaza;
        Vector2 along = new Vector2(-toFront.y, toFront.x);
        float yaw = Mathf.Atan2(toFront.x, toFront.y) * Mathf.Rad2Deg;
        for (int i = 0; i < 5; i++)
        {
            float a = (i - 2f) * 0.5f;
            Vector2 p = toFront * (centre + Mathf.Cos(a) * radius) + along * (Mathf.Sin(a) * radius);
            Vector2 facing = (toFront * Mathf.Cos(a) + along * Mathf.Sin(a)).normalized;
            Piece plinth = b.Empty(prefix + " Plinth " + (i + 1), c.x + p.x, c.y + p.y, 0.15f, true);
            plinth.Transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, Mathf.Atan2(facing.x, facing.y) * Mathf.Rad2Deg, 0f);
            plinths.Add(b.AddScript(plinth, "PuzzleGourdPlinth"));
        }
        Vector2 post = toFront * (centre + 2.6f) - along * (radius + 1.4f);
        b.Box(prefix + " Button Post", c.x + post.x, c.y + post.y, new Vector3(0.3f, 1.35f, 0.22f), Wood, 0f, yaw, true);
        Vector2 face = post + toFront * 0.11f;
        Piece button = b.Part("Button Hold", c.x + face.x, c.y + face.y, 1.15f, yaw, true);
        foreach (UnityEngine.Object p in plinths) button.On("PuzzleButton", "onPressed", p, "HoldToOpen");
        TowerRadio(b, prefix, c + post - along * 2.4f, yaw);
        var lights = new List<Vector3>();
        for (int i = 0; i <= 6; i++)
        {
            float a = (i - 3) * 0.5f;
            Vector2 p = toFront * (centre + Mathf.Cos(a) * (radius + 1.3f)) + along * (Mathf.Sin(a) * (radius + 1.3f));
            lights.Add(new Vector3(c.x + p.x, 2.2f, c.y + p.y));
        }
        Kit.LightString(b, prefix + " Tower Lights", lights, 0.3f, 0.5f, true, true, seed);
        return plinths;
    }

    // The airport's control tower, on its apron (WinterIsleAirport.TowerSpot): a stone foot, a steel frame, a glazed
    // cab lit from inside with a red beacon on its roof. Its five plinths open the airport (Winter Walk's PlaneDriver
    // takes the hangar's doors away and lets the biplanes be flown)
    static List<UnityEngine.Object> AirportTower(PuzzleBuilder b, Material snowy)
    {
        Vector2 spot = WinterIsleAirport.TowerSpot, toFront = WinterIsleAirport.TowerFacing;
        Vector2 c = spot - WinterIslePuzzle.Plaza, along = new Vector2(-toFront.y, toFront.x);
        float yaw = Mathf.Atan2(toFront.x, toFront.y) * Mathf.Rad2Deg;
        Vector3 At(float forward, float side, float up) { Vector2 p = c + toFront * forward + along * side; return b.WorldPoint(p.x, p.y, up) - b.Root.transform.position; }
        var frame = new MeshBuilder();
        var glow = new MeshBuilder();
        Color steel = new Color(0.55f, 0.57f, 0.6f), red = new Color(0.7f, 0.12f, 0.1f), cream = new Color(0.9f, 0.86f, 0.76f);
        Kit.AddBox(frame, At(0f, 0f, -0.5f), new Vector3(5.2f, 1.1f, 5.2f), Stone, yaw);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Kit.AddBox(frame, At(sz * 1.7f, sx * 1.7f, 0.5f), new Vector3(0.34f, 9.6f, 0.34f), steel, yaw);
        foreach (float up in new[] { 3.4f, 6.8f })
            foreach (int sgn in new[] { -1, 1 })
            {
                Kit.AddBox(frame, At(sgn * 1.7f, 0f, up), new Vector3(3.6f, 0.22f, 0.22f), steel * 0.9f, yaw);
                Kit.AddBox(frame, At(0f, sgn * 1.7f, up), new Vector3(0.22f, 0.22f, 3.6f), steel * 0.9f, yaw);
            }
        Kit.AddBox(frame, At(0f, 0f, 10f), new Vector3(6.4f, 0.3f, 6.4f), cream, yaw);                // the cab's floor and balcony
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Kit.AddBox(frame, At(sz * 2.3f, sx * 2.3f, 10.3f), new Vector3(0.2f, 2.3f, 0.2f), cream, yaw);      // the cab's corners
        Kit.AddBox(frame, At(0f, 0f, 10.3f), new Vector3(4.8f, 0.8f, 4.8f), red, yaw);                 // under the windows
        Kit.AddBox(frame, At(0f, 0f, 12.6f), new Vector3(6f, 0.35f, 6f), red * 0.8f, yaw);             // the roof
        Kit.AddBox(frame, At(0f, 0f, 12.95f), new Vector3(0.15f, 1.6f, 0.15f), steel, yaw);            // the beacon's mast
        Kit.AddGlow(glow, At(0f, 0f, 11.75f), new Vector3(4.7f, 1.3f, 4.7f), yaw, new Color(1f, 0.85f, 0.55f), 0.2f);      // the lit windows
        Kit.AddGlow(glow, At(0f, 0f, 14.7f), new Vector3(0.4f, 0.4f, 0.4f), yaw, new Color(1f, 0.15f, 0.1f), 0.7f);        // the beacon
        // (2026-12-11: drawn by Buildings.AirportTower; the blocks above stay as its collider)
        var look = new MeshBuilder();
        Buildings.AirportTower(look, glow, At, Stone, steel, red, cream, Gold);
        Piece tower = b.MeshPiece("Airport Tower", Grown(look.ToMesh(), At(0f, 0f, 0f), AirportGrow), snowy, false);
        tower.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Airport Tower Collider", Grown(frame.ToMesh(), At(0f, 0f, 0f), AirportGrow));
        Preview.CloseUpsAloft(tower.Go, "Tower-Airport");
        b.MeshPiece("Airport Tower Windows", Grown(glow.ToMesh(), At(0f, 0f, 0f), AirportGrow), LanternGlow(b), false);
        return PlinthArc(b, "Airport", spot, toFront, 1.2f + (AirportGrow - 1f) * 2.6f, 5f, 41);
    }

    // The railway's water tower, beside the Plaza Halt (WinterIsleRail.TowerSpot): a timber tank with iron hoops and
    // a pointed roof on four braced legs, its spout swung out towards the track. Its five plinths start the trains
    // (Winter Walk's TrainDriver)
    static List<UnityEngine.Object> TrainTower(PuzzleBuilder b, Material snowy)
    {
        var plinths = new List<UnityEngine.Object>();
        if (!WinterIsleRail.Load()) { Debug.LogWarning("[BWM] The Tree: no railway (unity/Land/WinterIsle.rail); the train tower is left out"); return plinths; }
        Vector2 spot = WinterIsleRail.TowerSpot(out Vector2 toTrack);
        Vector2 toFront = -toTrack;      // the plinths on the side away from the track, where the path comes in
        Vector2 c = spot - WinterIslePuzzle.Plaza, along = new Vector2(-toFront.y, toFront.x);
        float yaw = Mathf.Atan2(toFront.x, toFront.y) * Mathf.Rad2Deg;
        Vector3 At(float forward, float side, float up) { Vector2 p = c + toFront * forward + along * side; return b.WorldPoint(p.x, p.y, up) - b.Root.transform.position; }
        var mb = new MeshBuilder();
        Color timber = new Color(0.48f, 0.33f, 0.2f), iron = new Color(0.22f, 0.22f, 0.25f), red = new Color(0.68f, 0.12f, 0.1f), green = new Color(0.12f, 0.36f, 0.2f);
        Kit.AddBox(mb, At(0f, 0f, -0.4f), new Vector3(5f, 0.8f, 5f), Stone, yaw);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Kit.AddBox(mb, At(sz * 1.8f, sx * 1.8f, 0.4f), new Vector3(0.4f, 7f, 0.4f), timber, yaw);
        foreach (float up in new[] { 2.4f, 4.8f })
            foreach (int sgn in new[] { -1, 1 })
            {
                Kit.AddBox(mb, At(sgn * 1.8f, 0f, up), new Vector3(3.8f, 0.25f, 0.25f), timber * 0.9f, yaw);
                Kit.AddBox(mb, At(0f, sgn * 1.8f, up), new Vector3(0.25f, 0.25f, 3.8f), timber * 0.9f, yaw);
            }
        Kit.AddBox(mb, At(0f, 0f, 7.2f), new Vector3(5.6f, 0.3f, 5.6f), timber * 0.8f, yaw);
        Kit.AddDisc(mb, At(0f, 0f, 7.5f), 2.7f, 3.6f, timber * 1.05f, 18);                                // the tank
        foreach (float up in new[] { 7.9f, 9.1f, 10.4f }) Kit.AddDisc(mb, At(0f, 0f, up), 2.78f, 0.14f, iron, 18);      // hoops
        for (int k = 0; k < 6; k++) Kit.AddDisc(mb, At(0f, 0f, 11.1f + k * 0.38f), 3.0f - k * 0.5f, 0.38f, k % 2 == 0 ? red : red * 0.85f, 18);      // the roof
        Kit.AddStar(mb, At(0f, 0f, 13.9f), 0.45f, 0.08f, Gold);
        Kit.AddBox(mb, At(-2.6f, 0f, 8.2f), new Vector3(0.45f, 0.45f, 2.6f), iron, yaw);                  // the spout, towards the track
        Kit.AddBox(mb, At(2.74f, 0f, 8.5f), new Vector3(1.3f, 1.3f, 0.12f), green, yaw);                 // a wreath on the tank's front
        // (2026-12-11: drawn by Buildings.WaterTower; the blocks above stay as its collider)
        var look = new MeshBuilder(); var lights = new MeshBuilder();
        Buildings.WaterTower(look, lights, At, Stone, timber, iron, red);
        Piece tower = b.MeshPiece("Train Tower", Grown(look.ToMesh(), At(0f, 0f, 0f), TrainGrow), snowy, false);
        tower.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Train Tower Collider", Grown(mb.ToMesh(), At(0f, 0f, 0f), TrainGrow));
        Preview.CloseUpsAloft(tower.Go, "Tower-Water");
        b.MeshPiece("Train Tower Lights", Grown(lights.ToMesh(), At(0f, 0f, 0f), TrainGrow), LanternGlow(b), false);
        return PlinthArc(b, "Train", spot, toFront, 1.0f + (TrainGrow - 1f) * 2.8f, 4.6f, 51);
    }

    // The summit sanctuary, at WinterIslePuzzle.Summit: twenty plinths in a ring round a great gold star on a
    // stone column, a hold button that opens every summit plinth while it is held, lanterns and a ring of lights.
    // Local coordinates here are from the plaza (this pack's root).
    static List<UnityEngine.Object> Summit(PuzzleBuilder b, Material stone, Material bare, Material snowy)
    {
        Vector2 c = WinterIslePuzzle.Summit - WinterIslePuzzle.Plaza;
        var built = new MeshBuilder();
        Vector3 Here(float x, float z, float up) => b.WorldPoint(c.x + x, c.y + z, up) - b.Root.transform.position;
        // a round stone floor, two steps, the column and the star
        Kit.AddDisc(built, Here(0f, 0f, -0.3f), SummitRing + 2.2f, 0.52f, Stone, 40);      // (its top 0.22 m up: at 0.15 the plateau's snow came through it at its edge, the clipping check of 2026-12-11)
        Kit.AddDisc(built, Here(0f, 0f, 0.15f), 3.2f, 0.35f, Stone * 0.92f, 28);
        Kit.AddDisc(built, Here(0f, 0f, 0.5f), 1.6f, 4.5f, Stone * 0.85f, 16);
        b.MeshPiece("Summit Floor", built.ToMesh(), stone);
        // the pavilion over the middle: eight slender pillars round the column, and a tall red roof rising to a spire,
        // the great star on top, so the summit has a tower that reads from the slopes and the plaza far below (it keeps
        // inside the plinths' ring, clear of the gondola's top station, which reaches in to 5.5 m)
        const int Pillars = 8;
        const float PillarRing = 3.2f, Eave = 4.6f, Apex = 11.5f, Overhang = 1.1f;
        var pavilion = new MeshBuilder();
        for (int i = 0; i < Pillars; i++)
        {
            float a = 2f * Mathf.PI * (i + 0.5f) / Pillars;
            Kit.AddBox(pavilion, Here(Mathf.Cos(a) * PillarRing, Mathf.Sin(a) * PillarRing, 0f), new Vector3(0.42f, Eave, 0.42f), new Color(0.9f, 0.86f, 0.76f), -a * Mathf.Rad2Deg);
            Kit.AddBox(pavilion, Here(Mathf.Cos(a) * PillarRing, Mathf.Sin(a) * PillarRing, Eave - 0.4f), new Vector3(0.6f, 0.4f, 0.6f), Gold, -a * Mathf.Rad2Deg);      // capitals
        }
        const int RoofSegments = 24;
        Vector3 apex = Here(0f, 0f, Apex);
        for (int i = 0; i < RoofSegments; i++)
        {
            float a0 = 2f * Mathf.PI * i / RoofSegments, a1 = 2f * Mathf.PI * (i + 1) / RoofSegments;
            float rr = PillarRing + Overhang;
            Vector3 e0 = Here(Mathf.Cos(a0) * rr, Mathf.Sin(a0) * rr, Eave), e1 = Here(Mathf.Cos(a1) * rr, Mathf.Sin(a1) * rr, Eave);
            Vector3 i0 = Here(Mathf.Cos(a0) * PillarRing, Mathf.Sin(a0) * PillarRing, Eave - 0.3f), i1 = Here(Mathf.Cos(a1) * PillarRing, Mathf.Sin(a1) * PillarRing, Eave - 0.3f);
            Color roof = i % 2 == 0 ? new Color(0.62f, 0.1f, 0.09f) : new Color(0.55f, 0.08f, 0.08f);
            pavilion.Tri(e0, apex, e1, roof);           // the roof, outside
            pavilion.Tri(e0, e1, apex, roof * 0.7f);    // and its underside
            pavilion.Quad(i0, i1, e1, e0, Gold);        // a gold band round the eave
            pavilion.Quad(i0, e0, e1, i1, Gold);
        }
        // (grown towards the base game's towers' height, but its eave kept inside 5.4 m: the gondola's top station
        // reaches in to 5.5 m; with the star the summit stands about 17 m)
        const float SummitGrow = 1.25f;
        // (2026-12-11: drawn by Buildings.Pavilion; the old one stays as its collider)
        var pavilionLook = new MeshBuilder(); var pavilionLights = new MeshBuilder();
        Buildings.Pavilion(pavilionLook, pavilionLights, Here, Pillars, PillarRing, Eave, Apex, Overhang);
        Piece pav = b.MeshPiece("Summit Pavilion", Grown(pavilionLook.ToMesh(), Here(0f, 0f, 0f), SummitGrow), snowy, false);
        pav.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Summit Pavilion Collider", Grown(pavilion.ToMesh(), Here(0f, 0f, 0f), SummitGrow));
        Preview.CloseUpsAloft(pav.Go, "Tower-Pavilion");
        b.MeshPiece("Summit Pavilion Lights", Grown(pavilionLights.ToMesh(), Here(0f, 0f, 0f), SummitGrow), LanternGlow(b), false);
        var star = new MeshBuilder();
        // (2026-12-21: the summit's star shines: the mountain is strung like a Christmas tree, and this is its star, the
        // highest thing on the island and the last of its lights to come on at dusk; seen from everywhere, the mainland too)
        Kit.AddStar(star, Here(0f, 0f, (Apex + 2.1f) * SummitGrow), 2.0f * SummitGrow, 0.45f * SummitGrow, Gold, 0.61f);      // (lights-atmosphere)
        b.MeshPiece("Summit Star", star.ToMesh(), Kit.StarGlow(b), false);      // (lights-atmosphere)
        Kit.StarFlare(b, "Summit Star Flare", Here(0f, 0f, (Apex + 2.1f) * SummitGrow), 2.0f * SummitGrow, 11f);      // (lights-atmosphere)
        // a second star crossing the first, so it reads from every side
        var star2 = new MeshBuilder();
        Kit.AddStar(star2, Vector3.zero, 2.0f * SummitGrow, 0.45f * SummitGrow, Gold, 0.61f);      // (lights-atmosphere)
        Piece cross = b.MeshPiece("Summit Star Cross", star2.ToMesh(), Kit.StarGlow(b), false);      // (lights-atmosphere)
        cross.Transform.position = b.Root.transform.position + Here(0f, 0f, (Apex + 2.1f) * SummitGrow);
        cross.Transform.rotation = Quaternion.Euler(0f, 90f, 0f);

        var plinths = new List<UnityEngine.Object>();
        for (int i = 0; i < SummitPlinths; i++)
        {
            float a = Mathf.PI * 0.5f + 2f * Mathf.PI * i / SummitPlinths;      // from the east (the gondola's side), clockwise
            float x = Mathf.Cos(a) * SummitRing, z = Mathf.Sin(a) * SummitRing;
            Piece plinth = b.Empty("Summit Plinth " + (i + 1), c.x + x, c.y + z, 0.15f, true);
            plinth.Transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, Mathf.Atan2(x, z) * Mathf.Rad2Deg, 0f);
            plinths.Add(b.AddScript(plinth, "PuzzleGourdPlinth"));
        }
        // the hold button, on a post on the gondola's side, just inside the ring
        Vector2 toGondola = (WinterIslePuzzle.GondolaTop - WinterIslePuzzle.Summit).normalized;
        Vector2 post = toGondola * (SummitRing - 3f);
        b.Box("Summit Button Post", c.x + post.x, c.y + post.y, new Vector3(0.3f, 1.35f, 0.22f), Wood, 0f, Mathf.Atan2(toGondola.x, toGondola.y) * Mathf.Rad2Deg, true);
        Vector2 face = post + toGondola * 0.11f;
        Piece button = b.Part("Button Hold", c.x + face.x, c.y + face.y, 1.15f, Mathf.Atan2(toGondola.x, toGondola.y) * Mathf.Rad2Deg, true);
        foreach (UnityEngine.Object p in plinths) button.On("PuzzleButton", "onPressed", p, "HoldToOpen");
        TowerRadio(b, "Summit", c + post + new Vector2(toGondola.y, -toGondola.x) * 2.4f, Mathf.Atan2(toGondola.x, toGondola.y) * Mathf.Rad2Deg);

        // lights: a ring round the sanctuary on short posts
        var ring = new List<Vector3>();
        for (int i = 0; i < 24; i++)
        {
            float a = 2f * Mathf.PI * i / 24f;
            ring.Add(new Vector3(c.x + Mathf.Cos(a) * (SummitRing + 1.6f), 1.8f, c.y + Mathf.Sin(a) * (SummitRing + 1.6f)));
        }
        ring.Add(ring[0]);
        Kit.LightString(b, "Summit Lights", ring, 0.3f, 0.5f, true, true, 24);
        return plinths;
    }
}
