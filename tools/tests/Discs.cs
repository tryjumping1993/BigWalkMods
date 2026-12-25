using WinterWalk;
using V = System.Numerics.Vector3;

// Winter Walk's discs thrown offline (winterwalk/DiscModel.cs). "dotnet run --project tools/tests/Models.csproj -- disc" prints the flights.
static class Discs
{
    internal struct Flight { internal float Far, Side, ThreeQuarters, Top, Time, Speed, Widest; }

    // thrown along +z from 1.2 m up, down to 'ground' metres under the hand
    internal static Flight Throw(float speed, float pitch, float bank = 0, float ground = -1.2f, float dt = .02f)
    {
        float a = pitch * MathF.PI / 180;
        var v = new V(0, MathF.Sin(a), MathF.Cos(a)) * speed;
        var d = DiscModel.Release(v, bank);
        V x = default; var path = new List<V>(); var f = new Flight();
        while (x.Y > ground && f.Time < 60)
        {
            v = d.Step(v, dt) + new V(0, -9.81f * dt, 0);
            x += v * dt; f.Time += dt; path.Add(x);
            f.Top = MathF.Max(f.Top, x.Y);
            if (MathF.Abs(x.X) > MathF.Abs(f.Widest)) f.Widest = x.X;
            if (!float.IsFinite(x.X + x.Y + x.Z) || v.Length() > 60) throw new Exception("disc: unstable");
        }
        f.Far = x.Z; f.Side = x.X; f.Speed = v.Length();
        f.ThreeQuarters = path.Find(p => p.Z >= .75f * x.Z).X;
        return f;
    }

    static void Check(bool ok, string what, Flight f)
    {
        if (!ok) throw new Exception($"disc: {what}: {f.Far:0.0} m, side {f.Side:0.0} (at 3/4 {f.ThreeQuarters:0.0}), top {f.Top:0.0}, {f.Time:0.0} s");
    }

    internal static void Run(bool print)
    {
        if (print)
            foreach (var (s, p, b, g) in new[] { (5f, 10f, 0f, -1.2f), (8, 8, 0, -1.2f), (12, 6, 0, -1.2f), (16, 6, 0, -1.2f), (20, 0, 0, -1.2f), (20, 6, 0, -1.2f), (25, 4, 0, -1.2f), (25, 10, 0, -1.2f), (25, 15, 0, -1.2f), (25, 22, 0, -1.2f), (20, 6, -15, -1.2f), (20, 6, 15, -1.2f), (25, 15, 0, -38), (16, 6, 0, -296), (20, 6, 0, -296), (25, 4, 0, -296), (25, 12, 0, -296) })
            {
                var f = Throw(s, p, b, g);
                Console.WriteLine($"{s,3} m/s {p,3} deg up, tilted {b,3}, ground {g,6}: {f.Far,6:0.0} m, side {f.Side,6:0.0} (at 3/4 {f.ThreeQuarters,5:0.0}, widest {f.Widest,6:0.0}), top {f.Top,4:0.0}, {f.Time,4:0.0} s, lands at {f.Speed,4:0.0} m/s");
            }
        // a putt goes where it is pointed
        foreach (float s in new[] { 5f, 8, 10, 12 }) { var f = Throw(s, 8); Check(MathF.Abs(f.Side) < .25f, "a putt drifts", f); }
        // a flat throw is straight for three quarters of its way and finishes a little left, never right
        foreach (float s in new[] { 16f, 18, 20, 22, 25 })
            foreach (float p in new[] { 4f, 6, 8, 10, 15 })
            {
                var f = Throw(s, p);
                Check(MathF.Abs(f.ThreeQuarters) < .015f * f.Far + .3f, "a flat throw is not straight", f);
                Check(f.Side < .3f && f.Side > -.06f * f.Far, "a flat throw's finish", f);
            }
        var full = Throw(25, 8); Check(full.Far > 70 && full.Far < 100, "a full throw's length", full);
        // tilted throws curve the way they are tilted, as much one way as the other
        var left = Throw(20, 6, -15); var right = Throw(20, 6, 15);
        Check(left.Side < -3 && left.Side > -14, "tilted left", left); Check(right.Side > 3 && right.Side < 14, "tilted right", right);
        // off the mountain: on along its line, not round in circles, and no brick
        // (in the game on 2026-12-25 the first try floated for a minute, 700 m, 289 of them left: a disc sinks some 8 m/s)
        foreach (float s in new[] { 16f, 20, 25 }) { var off = Throw(s, 6, 0, -296); Check(off.Far > 120 && off.Far < 450 && MathF.Abs(off.Side) < .4f * off.Far && off.Time < 50, "off the summit", off); }
        // the same at another step
        var fine = Throw(22, 8, 0, -1.2f, .01f); var coarse = Throw(22, 8);
        Check(MathF.Abs(fine.Far - coarse.Far) < 2 && MathF.Abs(fine.Side - coarse.Side) < .5f, "step independence", coarse);
        Console.WriteLine("discs: straight, a small finish left, no spirals");
    }
}
