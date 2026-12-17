// What the ice island's three puzzles share (2026-12-16): pieces laid in the root's own frame, stairs, towers, sealed rooms, the six
// symbols, the sounds and the link to Winter Walk. The game of each is played by winterwalk\IcePuzzles.*.cs, which finds the pieces by name.
using System;
using System.Collections.Generic;
using System.Globalization;
using Bwm;
using UnityEngine;

public sealed class IceKit
{
    public readonly PuzzleBuilder b;
    // ('ice' and 'deep' are clear as glass; 'firm' and 'plate' are solid ice, for what must not be seen through or must be seen)
    public readonly Material ice, deep, firm, plate, snowy, bare, glow, crystal, symbols;
    public static readonly Color Pale = new Color(0.95f, 1.03f, 1.06f, 1f), Clear = new Color(0.95f, 1.03f, 1.06f, 0f), Dark = new Color(0.45f, 0.62f, 0.78f, 0f);
    public static readonly Color[] Rows = { IsleKit.Red, new Color(0.15f, 0.6f, 0.25f), IsleKit.Gold, new Color(0.2f, 0.4f, 0.9f), new Color(0.95f, 0.95f, 0.95f) };

    public IceKit(PuzzleBuilder b, string kind)
    {
        this.b = b;
        ice = IceIsle.Glass(b, "Glass", m => { m.SetFloat("_Thick", 0.9f); m.SetFloat("_Prism", 0.6f); m.SetFloat("_Frost", 0.45f); m.SetFloat("_FrostSize", 1.4f); m.SetFloat("_Light", 0.2f); });
        deep = IceIsle.Glass(b, "Glass Clear", m => { m.SetFloat("_Thick", 0.25f); m.SetFloat("_Frost", 0f); m.SetFloat("_Light", 0.25f); });
        firm = IceIsle.Ice(b, "Ice", 0.72f, 1.2f, false, m => m.SetFloat("_Light", 0.06f)); plate = IceIsle.Ice(b, "Ice Clear", 2f, 1f, false, m => { m.SetFloat("_Cracks", 1.3f); m.SetFloat("_Light", 0.12f); });
        snowy = IsleKit.Snowy(b); bare = IsleKit.Bare(b); glow = b.ShaderMaterial("BWM/FairyLight", "Ice Glow");
        crystal = b.ShaderMaterial("BWM/Crystal", "Ice Mark", m => { m.SetFloat("_Glow", 2.2f); m.SetFloat("_Pulse", 0.1f); });
        symbols = b.ShaderMaterial("BWM/Symbol", "Ice Symbols");

        Piece link = b.Empty("Ice Control", 0f, 0f, 0f, false);
        Sdk.Set(b.AddCustomScript(link, "IceControl"), "kind", kind);
        var store = new GameObject("Ice Sounds"); store.transform.SetParent(b.Root.transform, false);
        foreach (string name in new[] { "Crack", "Slide", "Knock", "Chime", "Wrong", "Roll" })
        {
            var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/IcePuzzles/Ice" + name + ".wav");
            if (clip == null) throw new Exception("Assets/Audio/IcePuzzles/Ice" + name + ".wav is missing (python tools/icesound.py makes it)");
            var go = new GameObject("Ice Sound " + name); go.transform.SetParent(store.transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip; source.loop = name == "Roll"; source.playOnAwake = false; source.volume = 1f; source.spatialBlend = 1f; source.dopplerLevel = 0f; source.spread = 40f; source.priority = 90;
            source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 6f; source.maxDistance = 120f;
        }
        store.SetActive(false);
    }

    // a mesh built in the root's frame
    public Piece Put(string name, MeshBuilder mb, Material m, bool solid = true) { Piece p = b.MeshPiece(name, mb.ToMesh(), m, solid); p.Transform.position = b.WorldPoint(0f, 0f, 0f, false); return p; }
    public static void Block(MeshBuilder mb, float x0, float x1, float y0, float y1, float z0, float z1, Color c) => Kit.AddBox(mb, new Vector3((x0 + x1) / 2f, y0, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), c);
    // an object of its own at a place in the root's frame, its mesh made about its own middle
    public Piece Thing(string name, Mesh mesh, Material m, Vector3 at, Quaternion turn, bool solid, Transform under = null)
    {
        var go = new GameObject(name); go.transform.SetParent(under != null ? under : b.Root.transform, false); go.transform.localPosition = at; go.transform.localRotation = turn;
        go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m;
        if (solid) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return new Piece(go);
    }
    public Piece Mark(string name, Vector3 at, Quaternion turn, Vector3 scale) { var go = new GameObject(name); go.transform.SetParent(b.Root.transform, false); go.transform.localPosition = at; go.transform.localRotation = turn; go.transform.localScale = scale; return new Piece(go); }

    // The six symbols: the base game's own (the user, 2026-12-16: "The symbols should also reuse symbols from the base game rather than generating
    // new ones"), from its sheet of peg pictures, where they lie column by row: a triangle, a burst, a dot and a bar, three balls, a squiggle, a spiral, chosen to
    // be told apart whichever way up a ball comes to rest; each with a dye of its own. Winter Walk hands the sheet over in the game: none of it is in our packs.
    public static readonly Vector2Int[] Cells = { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(0, 2), new Vector2Int(1, 2) };
    public static readonly Color[] Dyes = { new Color(0.62f, 0.03f, 0.05f), new Color(0.75f, 0.28f, 0.0f), new Color(0.02f, 0.34f, 0.12f), new Color(0.03f, 0.13f, 0.55f), new Color(0.38f, 0.03f, 0.42f), new Color(0.02f, 0.02f, 0.04f) };

    // symbol k, 'size' across, about its middle, facing +z
    public static void Symbol(MeshBuilder mb, int k, Vector3 at, Quaternion turn, float size)
    {
        float h = size / 2f, u0 = (Cells[k].x + 0.015f) / 6f, v0 = 1f - (Cells[k].y + 0.985f) / 6f, u1 = u0 + 0.97f / 6f, v1 = v0 + 0.97f / 6f; Color w = Dyes[k];
        mb.QuadUV(at + turn * new Vector3(h, -h, 0f), at + turn * new Vector3(-h, -h, 0f), at + turn * new Vector3(-h, h, 0f), at + turn * new Vector3(h, h, 0f), new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1), w, w, w, w);
    }

    // a block with its edges cut off (about its middle, or standing on 'foot')
    public static void Cut(MeshBuilder mb, Vector3 foot, Vector3 size, float cut, Color c)
    {
        Vector3 h = size / 2f, m = foot + Vector3.up * h.y; Vector3 i = h - Vector3.one * cut;
        for (int ax = 0; ax < 3; ax++)
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero; n[ax] = s; u[(ax + 1) % 3] = 1f; v[(ax + 2) % 3] = 1f;
                Vector3 f = m + Vector3.Scale(n, h), a = Vector3.Scale(u, i), d = Vector3.Scale(v, i);
                IceIsle.Face(mb, f - a - d, f + a - d, f + a + d, n, c); IceIsle.Face(mb, f - a - d, f + a + d, f - a + d, n, c);
                foreach (float t in new[] { -1f, 1f })      // the cut edge between this face and the next axis's
                {
                    Vector3 n2 = u * t, g = m + Vector3.Scale(n2, h), o = n + n2; Vector3 p0 = f + Vector3.Scale(n2, i) , p1 = g + Vector3.Scale(n, i);
                    IceIsle.Face(mb, p0 - d, p0 + d, p1 + d, o, c); IceIsle.Face(mb, p0 - d, p1 + d, p1 - d, o, c);
                    if (ax == 0) foreach (float w in new[] { -1f, 1f }) { Vector3 q = v * w; IceIsle.Face(mb, f + Vector3.Scale(n2, i) + Vector3.Scale(q, i), g + Vector3.Scale(n, i) + Vector3.Scale(q, i), m + Vector3.Scale(q, h) + Vector3.Scale(n, i) + Vector3.Scale(n2, i), o + q, c); }
                }
            }
    }

    // stairs from the foot to the head of a flight (the middle of each end's edge): cut steps to see, a smooth slope to walk on, a rail of ice each side
    public void Stairs(string name, MeshBuilder look, Vector3 foot, Vector3 head, float width, Color c)
    {
        Vector3 run = head - foot; float rise = run.y; run.y = 0f; float length = run.magnitude; Vector3 d = run / length, side = Vector3.Cross(Vector3.up, d) * (width / 2f); int n = Mathf.Max(2, Mathf.RoundToInt(rise / 0.24f)); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        for (int k = 0; k < n; k++) { float y = rise * (k + 1) / n; Kit.AddBox(look, foot + d * (length * (k + 0.5f) / n) - Vector3.up * 0.5f, new Vector3(width, y + 0.5f, length / n + 0.002f), k % 2 == 0 ? c : c * 0.96f, yaw); }
        var slope = new MeshBuilder(); Vector3 up = Vector3.Cross(head - foot, side).normalized; if (up.y < 0f) up = -up;
        Vector3 f2 = foot - d * 0.25f + Vector3.up * 0.02f, h2 = head + Vector3.up * 0.02f;
        IceIsle.Face(slope, f2 - side, f2 + side, h2 + side, up, c); IceIsle.Face(slope, f2 - side, h2 + side, h2 - side, up, c);
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 e = side * s, o = Vector3.up * 1.05f;
            foreach (float w in new[] { -1f, 1f }) { Vector3 t = e.normalized * 0.06f * w; IceIsle.Face(slope, foot + e + t - Vector3.up * 0.4f, head + e + t - Vector3.up * 0.4f, head + e + t + o, e * w * s, c); IceIsle.Face(slope, foot + e + t - Vector3.up * 0.4f, head + e + t + o, foot + e + t + o, e * w * s, c); }
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.6f));
            for (int k = 0; k <= posts; k++) { Vector3 p = Vector3.Lerp(foot, head, k / (float)posts) + e; IceIsle.Spire(look, p - Vector3.up * 0.15f, Vector3.up, 1.35f, 0.075f, k + (int)(foot.x * 7f), c, 0f); if (k < posts) { Vector3 q = Vector3.Lerp(foot, head, (k + 1) / (float)posts) + e; Beam(look, p + Vector3.up * 1.0f, q + Vector3.up * 1.0f, 0.07f, c); } }
        }
        Put(name + " Walk", slope, ice).Go.GetComponent<MeshRenderer>().enabled = false;
    }
    public static void Beam(MeshBuilder mb, Vector3 a, Vector3 b2, float w, Color c)
    {
        Vector3 d = (b2 - a).normalized, s = Vector3.Cross(d, Mathf.Abs(d.y) < 0.95f ? Vector3.up : Vector3.right).normalized * (w / 2f), u = Vector3.Cross(s, d).normalized * (w / 2f);
        Vector3[] r = { s + u, s - u, -s - u, -s + u };
        for (int k = 0; k < 4; k++) { Vector3 p = r[k], q = r[(k + 1) % 4]; IceIsle.Face(mb, a + p, b2 + p, b2 + q, p + q, c); IceIsle.Face(mb, a + p, b2 + q, a + q, p + q, c); }
    }
    // a railing between two points: posts of ice and two rails to see, a thin wall to lean on ('tall')
    public static void Rail(MeshBuilder look, MeshBuilder solid, Vector3 a, Vector3 b2, float tall, Color c)
    {
        Vector3 d = b2 - a; float l = d.magnitude; if (l < 0.05f) return; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; int n = Mathf.Max(1, Mathf.RoundToInt(l / 1.3f));
        for (int k = 0; k <= n; k++) IceIsle.Spire(look, a + d * (k / (float)n) - Vector3.up * 0.1f, Vector3.up, tall + 0.25f, 0.085f, k * 3 + (int)(a.x * 11f + a.z * 5f), c, 0f);
        foreach (float h in new[] { 0.35f, 0.68f, 1f }) Beam(look, a + Vector3.up * tall * h * 0.92f, b2 + Vector3.up * tall * h * 0.92f, 0.06f, c);
        Kit.AddBox(solid, (a + b2) / 2f, new Vector3(0.1f, tall, l), c, yaw);
    }

    // A sealed room of ice blocks, its inside (2 hx by 2 hz, 2.7 m high) about (cx, cz), its door in the south wall, shut while the puzzle runs: no voice passes
    public const float RoomHigh = 2.7f;
    public void Room(string name, float cx, float cz, float hx, float hz, string hue)
    {
        Piece seal = b.Empty(name, cx, cz, 0f, false); Sdk.Set(b.AddScript(seal, "PuzzleSoundProof"), "material", 0);
        var s = new MeshBuilder(); const float T = 0.3f, D = 0.62f; Color c = new Color(0.9f, 1f, 1.05f, 1f);
        Block(s, cx - hx - T, cx - hx, -0.6f, RoomHigh, cz - hz - T, cz + hz + T, c); Block(s, cx + hx, cx + hx + T, -0.6f, RoomHigh, cz - hz - T, cz + hz + T, c); Block(s, cx - hx, cx + hx, -0.6f, RoomHigh, cz + hz, cz + hz + T, c);
        Block(s, cx - hx, cx - D, -0.6f, RoomHigh, cz - hz - T, cz - hz, c); Block(s, cx + D, cx + hx, -0.6f, RoomHigh, cz - hz - T, cz - hz, c); Block(s, cx - D, cx + D, 2.02f, RoomHigh, cz - hz - T, cz - hz, c);
        Block(s, cx - hx - T - 0.15f, cx + hx + T + 0.15f, RoomHigh, RoomHigh + 0.35f, cz - hz - T - 0.15f, cz + hz + T + 0.15f, c); Block(s, cx - hx, cx + hx, -0.6f, 0.04f, cz - hz - T, cz + hz, Clear);
        Put(name + " Shell", s, firm).Under(seal);
        // (a sealed wall is on the game's voice-blocking layer, where Winter Walk's look for a roof does not see it, and it snowed inside: a lid of its own)
        var lid = new MeshBuilder(); Block(lid, cx - hx - T - 0.1f, cx + hx + T + 0.1f, RoomHigh + 0.3f, RoomHigh + 0.42f, cz - hz - T - 0.1f, cz + hz + T + 0.1f, c); Put(name + " Lid", lid, firm);
        b.Part("Door", cx, cz - hz - T / 2f, 0.04f, 0f, false).Named(name + " Door").Set("PuzzleDoor", "mode", 1).Set("PuzzleDoor", "soundproof", true);
        b.Part("Switch Start", cx + hx - 0.08f, cz - hz + 0.55f, 1.3f, -90f, false).Named(name + " Switch"); b.Part("Live Light", cx + hx - 0.02f, cz - hz + 0.55f, 1.55f, -90f, false).Named(name + " Live");
        b.Empty("Room Light " + name + " " + hue + " 5 1.1", cx, cz, 2.35f, false);
        b.Empty(string.Format(CultureInfo.InvariantCulture, "Radio Hush {0:0.##} {1:0.##} {2:0.##}", 2f * hx + 1f, 4f, 2f * hz + 1f), cx, cz, 1.5f, false);
        var roof = new MeshBuilder(); var r = new System.Random(name.Length * 31);
        for (int k = 0; k < 9; k++) IceIsle.Spire(roof, new Vector3(cx - hx + (float)r.NextDouble() * 2f * hx, RoomHigh + 0.2f, cz + hz - (float)r.NextDouble() * 0.9f), Vector3.up + new Vector3((float)r.NextDouble() - 0.5f, 0f, (float)r.NextDouble() - 0.2f) * 0.5f, 0.8f + 1.8f * (float)r.NextDouble(), 0.22f + 0.2f * (float)r.NextDouble(), k, Pale);
        for (int k = 0; k < 24; k++) { float side = k % 2 == 0 ? -1f : 1f; IceIsle.Icicle(roof, new Vector3(cx + side * (hx + T + 0.08f), RoomHigh + 0.02f, cz - hz + (k / 2) * (2f * hz / 11f)), 0.25f + 0.5f * (float)r.NextDouble(), 0.05f, k, Clear); }
        Put(name + " Crest", roof, firm, false);
    }
}
