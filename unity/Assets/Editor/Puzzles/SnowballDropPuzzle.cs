// Snowball Drop (the ice island, 2026-12-16): "rolling snowballs of proper symbol down an ice ramp into the proper slots, sort of like peggle".
//
// A ramp of ice 12 m wide and 26 m long, falling 22 degrees, set with posts of ice; half way down three bars, each of which a lever at the foot tips left or
// right, and below them one that slides to and fro for ever. At the foot six slots, each with a symbol that can only be read from the
// foot. At the top the next snowball, its symbol on it: whoever stands on the deck behind it aims by looking and lets it go with use, from where they
// stand. So the one at the foot has to say where each symbol lies and tip the bars, and the one at the top has to find the line and the moment.
// The right slot keeps its ball, and the symbols of the open slots change places; a ball in a wrong slot is lost, and one that lands on a ball already there
// knocks it out again. Six right win. (Tuned in tools/tests/Ice.cs: a pair that knows a few lines needs about 16 balls, a new one 30 to 50. The first ramp, with
// five rows of posts and harder knocks, was a lottery: 150 balls.) Two to four players; alone it can be tried, with a long walk for every ball. No clock.
//
// Winter Walk's IcePuzzles.Drop.cs plays it: the ball's run is worked out alike on every PC from how it was let go (winterwalk\IceRules.cs DropRun; tuned in
// tools\tests\Ice.cs, which holds the same posts). Names: "Drop Ramp" (its frame: x across, y off the ice, z down the slope from the top edge), "Drop Peg r n" (r its radius, mm), "Drop Bar i",
// "Drop Slider", "Drop Ball s", "Drop Symbol s", "Drop Slot i" (where slot i's plaque hangs), "Drop Catch i" (where its ball lies), "Drop Lit i", "Drop Lever i" (a box), "Drop Arm i", "Drop Deck" (a box), "Drop Aim".
using Bwm;
using UnityEngine;

public sealed class SnowballDropPuzzle : PuzzleDef
{
    public override string Name => "SnowballDrop";
    public override bool Underground => true;
    public override float? FixedHeight => IceIsle.Level;
    public override Vector2? FixedSite => IceIsle.Middle + IceIsle.Drop;
    public override Vector2 Footprint => new Vector2(42f, 68f);

    const float Half = 6f, Long = 26f, Slope = 22f, TopY = 10.6f, TopZ = 14f;

    public override void Build(PuzzleBuilder b)
    {
        var k = new IceKit(b, "drop"); b.DebugTeleport(3f, -20f, 1.5f);
        Vector3 top = new Vector3(0f, TopY, TopZ), down = Quaternion.Euler(Slope, 180f, 0f) * Vector3.forward, up = Quaternion.Euler(Slope, 180f, 0f) * Vector3.up, right = Vector3.Cross(up, down); Quaternion turn = Quaternion.LookRotation(down, up);
        Vector3 R(float u, float v, float h = 0f) => top + right * u + down * v + up * h;
        Piece ramp = k.Mark("Drop Ramp", top, turn, Vector3.one); float footY = R(0f, Long).y, footZ = R(0f, Long).z;

        // the ramp: a wedge of ice, its face clear, kerbs along both sides
        var body = new MeshBuilder(); Color c = IceKit.Pale, f = new Color(0.82f, 1f, 1.08f, 0f);
        Vector3 a = R(-Half - 0.5f, 0f, -0.02f), a2 = R(Half + 0.5f, 0f, -0.02f), e = R(-Half - 0.5f, Long, -0.02f), e2 = R(Half + 0.5f, Long, -0.02f); Vector3 G(Vector3 p) => new Vector3(p.x, -0.8f, p.z);
        void Q(MeshBuilder mb, Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 o, Color col) { IceIsle.Face(mb, p, q, r, o, col); IceIsle.Face(mb, p, r, s, o, col); }
        Q(body, a, G(a), G(e), e, -right, c); Q(body, a2, G(a2), G(e2), e2, right, c); Q(body, e, G(e), G(e2), e2, Vector3.back, c); k.Put("Drop Body", body, k.ice);
        var face = new MeshBuilder(); for (int i = 0; i < 13; i++) for (int j = 0; j < 6; j++) Q(face, R(-Half + 2f * j, 2f * i), R(-Half + 2f * j + 2f, 2f * i), R(-Half + 2f * j + 2f, 2f * i + 2f), R(-Half + 2f * j, 2f * i + 2f), up, f); k.Put("Drop Face", face, k.deep);
        var kerb = new MeshBuilder(); foreach (float s in new[] { -1f, 1f }) { Vector3 w0 = R(s * Half, -0.2f), w1 = R(s * Half, Long + 0.2f), x = right * s * 0.5f, h = up * 0.75f; Q(kerb, w0, w1, w1 + h, w0 + h, -right * s, c); Q(kerb, w0 + h, w1 + h, w1 + h + x, w0 + h + x, up, c); Q(kerb, w0 + x, w1 + x, w1 + x + h, w0 + x + h, right * s, c); Q(kerb, w1, w1 + x, w1 + x + h, w1 + h, down, c); }
        k.Put("Drop Kerbs", kerb, k.ice);

        // the posts (tools/tests/Ice.cs, Ramp: the same), the dividers of the slots, the bars, the slider
        double[] rows = { 5.0, 14.0, 21.6 }; int n = 0, row = 0; Quaternion Up = Quaternion.FromToRotation(Vector3.up, up);
        Mesh Post(string name, float r, float h, Color col) { var mb = new MeshBuilder(); Kit.AddDisc(mb, new Vector3(0f, -0.1f, 0f), r, h, col, 14); Kit.AddDisc(mb, new Vector3(0f, h - 0.1f, 0f), r * 0.72f, 0.1f, new Color(1f, 1f, 1f, 1f), 14); return b.SaveMesh(name, mb.ToMesh()); }
        Mesh peg = Post("Drop Post", 0.2f, 1.05f, new Color(0.75f, 1f, 1.12f, 0f)), divider = Post("Drop Divider Post", 0.12f, 1.05f, new Color(0.75f, 1f, 1.12f, 0f));
        foreach (double v in rows) { bool odd = row++ % 2 == 1; for (double u = odd ? -4.4 : -5.5 + 1.1; u <= 4.6; u += 2.2) k.Thing("Drop Peg 200 " + n++, peg, k.ice, R((float)(u + (odd ? 1.1 : 0)), (float)v), Up, true); }
        for (int i = 1; i < 6; i++) k.Thing("Drop Peg 120 " + n++, divider, k.ice, R(-6f + 2f * i, 24.6f), Up, true);
        var split = new MeshBuilder(); for (int i = 1; i < 6; i++) { Vector3 p = R(-6f + 2f * i, 24.6f), q = R(-6f + 2f * i, Long + 0.1f), t = right * 0.1f, h = up * 0.95f; Q(split, p - t, q - t, q - t + h, p - t + h, -right, f); Q(split, p + t, q + t, q + t + h, p + t + h, right, f); Q(split, p - t + h, q - t + h, q + t + h, p + t + h, up, f); }
        k.Put("Drop Dividers", split, k.deep);
        Mesh Bar(string name, float half, float r, Color col) { var mb = new MeshBuilder(); Kit.AddBox(mb, new Vector3(0f, 0.04f, 0f), new Vector3(2f * half, 0.85f, 2f * r), col); foreach (float s in new[] { -1f, 1f }) Kit.AddDisc(mb, new Vector3(s * half, 0.04f, 0f), r, 0.85f, col, 12); Kit.AddDisc(mb, Vector3.zero, r * 1.5f, 1.05f, IsleKit.Gold, 14); return b.SaveMesh(name, mb.ToMesh()); }
        Mesh bar = Bar("Drop Bar", 0.95f, 0.14f, IsleKit.Red), slide = Bar("Drop Slider", 1.1f, 0.16f, new Color(0.12f, 0.4f, 0.75f));
        for (int i = 0; i < 3; i++) k.Thing("Drop Bar " + i, bar, k.bare, R(-3.6f + 3.6f * i, 10.2f), turn, true);
        k.Thing("Drop Slider", slide, k.bare, R(0f, 18.8f), turn, true);
        var track = new MeshBuilder(); Q(track, R(-5.2f, 18.75f, 0.012f), R(5.2f, 18.75f, 0.012f), R(5.2f, 18.85f, 0.012f), R(-5.2f, 18.85f, 0.012f), up, new Color(0.1f, 0.2f, 0.35f)); k.Put("Drop Track", track, k.bare, false);

        // the deck at the top, its low sill, and the stairs up to it on the east side
        var deck = new MeshBuilder(); var look = new MeshBuilder(); var solid = new MeshBuilder(); const float DeckLong = 4.6f; float dz = TopZ + DeckLong, sx = Half + 1.9f;
        IceKit.Block(deck, -Half - 0.5f, Half + 0.5f, -0.8f, TopY, TopZ, dz, c); IceKit.Block(deck, Half + 0.5f, sx + 1.1f, TopY - 0.4f, TopY, dz - 2.4f, dz, c); IceKit.Block(deck, -Half - 0.5f, Half + 0.5f, TopY, TopY + 0.28f, TopZ, TopZ + 0.25f, c); k.Put("Drop Deck Body", deck, k.ice);
        Vector3 P(float x, float z) => new Vector3(x, TopY, z); Color rc = IceKit.Clear; IceKit.Rail(look, solid, P(-Half - 0.4f, TopZ), P(-Half - 0.4f, dz - 0.1f), 1.1f, rc); IceKit.Rail(look, solid, P(-Half - 0.4f, dz - 0.1f), P(sx + 1f, dz - 0.1f), 1.1f, rc); IceKit.Rail(look, solid, P(sx + 1f, dz - 0.1f), P(sx + 1f, dz - 2.4f), 1.1f, rc); IceKit.Rail(look, solid, P(Half + 0.4f, TopZ), P(Half + 0.4f, dz - 2.4f), 1.1f, rc); IceKit.Rail(look, solid, P(Half + 0.4f, dz - 2.35f), P(sx - 0.95f, dz - 2.35f), 1.1f, rc);
        var steps = new MeshBuilder(); k.Stairs("Drop Stairs", steps, new Vector3(sx, 0f, dz - 2.4f - 18f), P(sx, dz - 2.4f), 1.9f, c); k.Put("Drop Steps", steps, k.ice, false);
        k.Put("Drop Rails", look, k.deep, false); k.Put("Drop Rails Solid", solid, k.ice).Go.GetComponent<MeshRenderer>().enabled = false;
        k.Mark("Drop Deck", new Vector3(0f, TopY + 1.2f, TopZ + DeckLong / 2f), Quaternion.identity, new Vector3(2f * Half + 1f, 3.4f, DeckLong));
        var aim = new MeshBuilder(); for (int i = 0; i < 7; i++) Kit.AddGlow(aim, new Vector3(0f, 0.12f, 1.1f + i * 0.62f), new Vector3(0.12f, 0.05f, 0.3f), 0f, new Color(1f, 0.8f, 0.3f), 0f); k.Thing("Drop Aim", b.SaveMesh("Drop Aim", aim.ToMesh()), k.glow, R(0f, 0.6f), turn, false).Go.SetActive(false);

        // the foot: six pens for the balls, a plaque over the front of each that looks away from the ramp, a light for a ball that is right
        var pens = new MeshBuilder(); float penZ = footZ - 2.2f; IceKit.Block(pens, -Half - 0.5f, Half + 0.5f, -0.8f, footY - 0.3f, penZ, footZ, f); IceKit.Block(pens, -Half - 0.5f, Half + 0.5f, -0.8f, footY + 1.5f, penZ - 0.35f, penZ, c);
        for (int i = 0; i <= 6; i++) IceKit.Block(pens, -Half + 2f * i - 0.12f, -Half + 2f * i + 0.12f, footY - 0.4f, footY + 0.75f, penZ, footZ, c); k.Put("Drop Pens", pens, k.ice);
        for (int i = 0; i < 6; i++)
        {
            float x = R(-Half + 1f + 2f * i, 0f).x; k.Mark("Drop Slot " + i, new Vector3(x, footY + 0.72f, penZ - 0.365f), Quaternion.Euler(0f, 180f, 0f), Vector3.one); k.Mark("Drop Catch " + i, new Vector3(x, footY - 0.3f + 0.5f, penZ + 1.0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
            var lit = new MeshBuilder(); Kit.AddGlow(lit, new Vector3(0f, 0.86f, 0f), new Vector3(1.3f, 0.1f, 0.06f), 0f, new Color(0.25f, 1f, 0.35f), 0f); Kit.AddGlow(lit, new Vector3(0f, -0.66f, 0f), new Vector3(1.3f, 0.1f, 0.06f), 0f, new Color(0.25f, 1f, 0.35f), 0f); k.Thing("Drop Lit " + i, b.SaveMesh("Drop Lit " + i, lit.ToMesh()), k.glow, new Vector3(x, footY + 0.6f, penZ - 0.38f), Quaternion.identity, false).Go.SetActive(false);
            var sym = new MeshBuilder(); IceKit.Symbol(sym, i, Vector3.zero, Quaternion.identity, 1.5f); k.Thing("Drop Symbol " + i, b.SaveMesh("Drop Symbol " + i, sym.ToMesh()), k.symbols, new Vector3(x, footY + 0.72f, penZ - 0.365f), Quaternion.Euler(0f, 180f, 0f), false);
        }
        // the snowballs, their symbols on six sides
        // (each wraps its symbol round itself: BWM/SymbolBall. The user, 2026-12-16: "Make the symbols map onto the snowballs smoothly rather than tacking on squares")
        Mesh ball = b.SaveMesh("Drop Ball", Kit.Ball(0.5f, 26, 36, 0.009f, 3));
        for (int i = 0; i < 6; i++)
        {
            int s = i; Material snow = b.ShaderMaterial("BWM/SymbolBall", "Snowball " + i, m => { m.SetColor("_Dye", IceKit.Dyes[s]); m.SetVector("_Cell", new Vector4(IceKit.Cells[s].x, IceKit.Cells[s].y, 0f, 0f)); });
            k.Thing("Drop Ball " + i, ball, snow, new Vector3(-9f, 0.5f, -12f + 1.3f * i), Quaternion.identity, false);
        }

        // the levers at the foot, one a bar, in the bars' order as seen from here
        var desk = new MeshBuilder(); float lz = penZ - 5.2f; Kit.AddBox(desk, new Vector3(0f, -0.2f, lz), new Vector3(4.6f, 1.1f, 0.6f), IsleKit.DarkWood); Kit.AddBox(desk, new Vector3(0f, 0.9f, lz), new Vector3(4.8f, 0.08f, 0.8f), IsleKit.Red); k.Put("Drop Desk", desk, k.bare);
        var arm = new MeshBuilder(); Kit.AddBox(arm, Vector3.zero, new Vector3(0.07f, 0.55f, 0.07f), new Color(0.75f, 0.78f, 0.82f)); Kit.AddBall(arm, new Vector3(0f, 0.6f, 0f), 0.1f, IsleKit.Gold); Mesh armMesh = b.SaveMesh("Drop Arm", arm.ToMesh());
        for (int i = 0; i < 3; i++) { float x = R(-3.6f + 3.6f * i, 0f).x * 0.42f; k.Thing("Drop Arm " + i, armMesh, k.bare, new Vector3(x, 0.96f, lz), Quaternion.identity, false); k.Mark("Drop Lever " + i, new Vector3(x, 1.25f, lz), Quaternion.identity, new Vector3(0.9f, 0.9f, 0.9f)); }

        b.Empty("Room Light Night Drop Top A8DCFF 9.0 1.2", 0f, TopZ + 2.4f, TopY + 2.8f, false); b.Empty("Room Light Night Drop Foot FFD9A8 9.0 1.2", 0f, lz + 1.5f, 2.8f, false);
        IsleKit.StartCorner(b, 8f, -21f, 0f, true, 0f, false);
        Kit.LightString(b, "Ramp Lights West", new System.Collections.Generic.List<Vector3> { R(-Half - 0.3f, 0f, 1.5f), R(-Half - 0.3f, 13f, 1.5f), R(-Half - 0.3f, Long, 1.5f) }, 0.4f, 0.5f, false, false, 521); Kit.LightString(b, "Ramp Lights East", new System.Collections.Generic.List<Vector3> { R(Half + 0.3f, 0f, 1.5f), R(Half + 0.3f, 13f, 1.5f), R(Half + 0.3f, Long, 1.5f) }, 0.4f, 0.5f, false, false, 522);
    }
}
