// The fir boughs' simulation (winterwalk\BoughSim.cs) without the game: a bough of 2.4 m a metre and a half up a trunk, and
// a player's capsule walking by it, at several frame rates. 'trace <file>' writes the tip's track of each run.
using WinterWalk;
using V3 = System.Numerics.Vector3;

static class Boughs
{
    static void Check(bool ok, string what) { if (!ok) throw new Exception("boughs: " + what); }
    static readonly float[] Upright = { 1, 0, 0, 0, 1, 0, 0, 0, 1 };

    // a bough along +x from the trunk at (0, high, 0)
    static BoughModel One(float len, float high, float droop)
    {
        var list = new List<(int, BoughModel.Spray)>();
        V3 Along(V3 from, float yaw, float l, float d, out V3 mid)
        {
            V3 flat = new V3(MathF.Cos(yaw), 0, MathF.Sin(yaw));
            mid = from + (flat * MathF.Cos(d) - V3.UnitY * MathF.Sin(d)) * l * 0.5f;
            return mid + (flat * MathF.Cos(d + 0.32f) - V3.UnitY * MathF.Sin(d + 0.32f)) * l * 0.5f;
        }
        V3 root = new V3(0.2f, high, 0), tip = Along(root, 0, len * 0.72f, droop, out V3 joint);
        list.Add((1, new BoughModel.Spray { bough = 0, part = 0, code = 1, start = root, middle = joint, tip = tip }));
        V3 under = root - V3.UnitY * len * 0.07f; tip = Along(under, 0.1f, len * 0.62f, droop + 0.14f, out V3 m);
        list.Add((2, new BoughModel.Spray { bough = 0, part = 1, code = 1, start = under, middle = m, tip = tip }));
        for (int side = -1; side <= 1; side += 2)
        {
            tip = Along(joint, 0.55f * side, len * 0.53f, droop + 0.2f, out m);
            list.Add((side < 0 ? 3 : 4, new BoughModel.Spray { bough = 0, part = side < 0 ? 2 : 3, code = 1, start = joint, middle = m, tip = tip }));
        }
        return BoughModel.From(list);
    }

    static BoughSim Make(BoughModel m) { var s = new BoughSim(); s.Reset(m, Upright, 1f); return s; }

    static float Gap(BoughSim s, TouchBody b)
    {
        float least = 9f;
        int[] parent = { -1, 0, 1, -1, 3, 4, 1, 6, 1, 8 };
        for (int k = 1; k < BoughSim.N; k++)
        {
            if (parent[k] < 0) continue;
            for (int i = 0; i <= 20; i++)
            {
                V3 p = V3.Lerp(s.at[parent[k]], s.at[k], i / 20f), ax = b.b - b.a;
                float t = Math.Clamp(V3.Dot(p - b.a, ax) / V3.Dot(ax, ax), 0, 1);
                least = MathF.Min(least, (p - (b.a + ax * t)).Length() - (b.radius + (b.radiusB - b.radius) * t));
            }
        }
        return least;
    }

    sealed class Result { public float first = -1, firstGap, most, deepest = 9, over, calm = -1, fastest; public List<string> track = new(); }

    // a body walking along +z past the trunk at 'x' from it, at 'speed', stopping nowhere
    static Result Walk(float x, float speed, float fps, float len = 2.4f, float high = 1.5f, float seconds = 7f)
    {
        var s = Make(One(len, high, 0.35f)); var r = new Result();
        float z = -2.5f, dt = 1 / fps; V3 rest = s.rest[2], wasTip = rest;
        for (float t = 0; t < seconds; t += dt)
        {
            float to = z + speed * dt;
            var b = new TouchBody { radius = 0.25f, radiusB = 0.19f, wasA = new V3(x, 0.66f, z), wasB = new V3(x, 1.35f, z), a = new V3(x, 0.66f, to), b = new V3(x, 1.35f, to) };
            float gapBefore = Gap(s, b);
            s.Advance(dt, new[] { b }, 1, null);
            z = to;
            V3 off = s.at[2] - rest; float moved = 0;
            for (int k = 1; k < BoughSim.N; k++) if (s.has[k]) moved = MathF.Max(moved, (s.at[k] - s.rest[k]).Length());
            if (moved > 0.004f && r.first < 0) { r.first = t; r.firstGap = gapBefore; }
            r.most = MathF.Max(r.most, moved);
            r.deepest = MathF.Min(r.deepest, Gap(s, b));
            r.fastest = MathF.Max(r.fastest, (s.at[2] - wasTip).Length() / dt); wasTip = s.at[2];
            if (r.most > 0.1f && z > 0) r.over = MathF.Min(r.over, off.Z);
            if (z > 1.5f && r.calm < 0 && !s.awake[0]) r.calm = t;
            r.track.Add(FormattableString.Invariant($"{t:0.000},{z:0.000},{off.X:0.000},{off.Y:0.000},{off.Z:0.000},{moved:0.000}"));
            Check(float.IsFinite(off.X + off.Y + off.Z), "a point is not finite");
        }
        for (int k = 1; k < BoughSim.N; k++) if (s.length[k] > 0) Check(MathF.Abs((s.at[k] - s.at[new[] { -1, 0, 1, -1, 3, 4, 1, 6, 1, 8 }[k]]).Length() - s.length[k]) < 0.02f, "a rod has stretched");
        return r;
    }

    public static void Run(string[] args)
    {
        string trace = args.Length > 1 && args[0] == "trace" ? args[1] : null;
        var lines = new List<string> { "run,t,z,dx,dy,dz,moved" };
        foreach (float x in new[] { 0.7f, 1.3f, 1.9f })
            foreach (float speed in new[] { 2f, 3.5f })
            {
                float[] most = new float[3]; int f = 0;
                foreach (float fps in new[] { 30f, 60f, 144f })
                {
                    var r = Walk(x, speed, fps);
                    string name = FormattableString.Invariant($"x{x} v{speed} {fps}");
                    if (trace != null) { foreach (string l in r.track) lines.Add(name + "," + l); Console.WriteLine(FormattableString.Invariant($"{name}: first moved at {r.first:0.00} s with {r.firstGap * 100:0} cm between, most {r.most * 100:0} cm, body {-Math.Min(0, r.deepest) * 100:0.0} cm into a stem, swings back {-r.over * 100:0} cm past rest, tip at most {r.fastest:0.0} m/s, still at {r.calm:0.0} s")); }
                    if (trace == null) Check(r.firstGap < 0.05f + speed / fps + 0.02f, name + ": moved before it was touched (" + r.firstGap + " m)");
                    if (trace == null) Check(r.calm > 0 && r.calm < 6f, name + ": did not come to rest");
                    most[f++] = r.most;
                }
                if (trace == null) Check(MathF.Abs(most[0] - most[2]) < 0.12f, "the frame rate changes how far it goes: " + most[0] + " " + most[1] + " " + most[2]);
            }
        // lying on ground that stands over its tip
        var g = Make(One(2.4f, 1.0f, 0.4f));
        V3 up = V3.Normalize(new V3(-0.3f, 1, 0));
        for (int k = 1; k < BoughSim.N; k++) if (g.has[k] && k != 3) { g.n1[k] = up; g.d1[k] = 0.15f; }
        g.surfaced[0] = true; g.Settle(0);
        for (int k = 1; k < BoughSim.N; k++) if (g.has[k] && k != 3) Check(V3.Dot(up, g.settled[k]) > 0.149f, "a settled bough is in the ground");
        Check((g.settled[2] - g.rest[2]).Length() > 0.1f && (g.settled[1] - g.rest[1]).Length() < (g.settled[2] - g.rest[2]).Length(), "it bends most at its tip");
        for (int i = 0; i < 300; i++) g.Advance(1 / 60f, Array.Empty<TouchBody>(), 0, null);
        Check(!g.awake[0], "a settled bough sleeps");
        if (trace != null) File.WriteAllLines(trace, lines);
        Console.WriteLine("Bough tests passed");
    }
}
