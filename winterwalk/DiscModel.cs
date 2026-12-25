// How a disc flies, apart from the game (no Unity in here: tools/tests/Discs.cs throws it offline).
//
// A straight, stable putter (2026-12-24, the user: "The disc golf discs don't fly like actual frisbees. Make them straight
// shot putters that fly like actual stable putters"). It holds the line it is thrown on, glides, and as it slows finishes a
// little to the left (a right hand's backhand): 1 to 4 m on a full throw of 60 to 90 m, nothing to see on a putt.
//
// Before that day the same wing was twisted left four times as hard as it slowed, with nothing to end it: a tilted disc turns,
// and turning fell away faster and tilted further. That evening's log: 26 m/s, nearly flat, came down 197 m left of its line
// after circling for 20 s; 24 m/s at 15 degrees, 22 m left in 51 m. (The offline model, given the old numbers and those two
// throws, says 199 and 21.5.)
//
// A spinning wing: lift and drag by its speed and the angle it meets the air at; the air's twist on it rolls it, slowly, about
// the way it flies, since it spins. Two things are ours, not a disc's: its roll dies out at FadeTilt (a stable putter fades, it
// does not dive), and a flight that goes on past any throw's length, off the mountain, settles level and nose to its fall, so
// that it glides on straight instead of circling or stalling.
using System;
using N3 = System.Numerics.Vector3;

namespace WinterWalk
{
    internal struct DiscModel
    {
        internal const float Rho = 1.25f, Area = 0.0346f, Mass = 0.175f, Inertia = 0.0012f, Diameter = 0.21f;
        // lift and drag by the angle of attack (radians), a putter's: more of both than a driver's; stalled past Stall
        internal static float CL0 = 0.15f, CLa = 2.0f, CD0 = 0.065f, CDa = 1.4f, AlphaZero = -0.06f, Stall = 0.35f;
        internal static float Turn = -0.001f;       // the air's twist at no angle (more negative: drifts right while fast)
        internal static float Fade = 0.05f;         // and how it grows with the angle (more: finishes further left)
        internal static float FadeTilt = 6f, TurnTilt = 4f;     // degrees left and right the air can tilt a disc to
        internal static float LongFrom = 5f, LongOver = 1f, LevelRate = 16f;      // seconds after which a flight is a long one, over which it settles, and degrees a second it levels at
        internal static float NoseFrom = 0.5f, NoseRate = 0.6f;     // the nose follows the fall past this angle of attack (radians), so fast (radians a second)
        // Drag a long flight gains over 4 s, as the disc spins down and wobbles: held clean and nose down it is a good glider, and
        // off the summit it floated 700 m in a minute (thrown in the game on 2026-12-25)
        internal static float LongDrag = 0.3f, LongLift = 0.5f;      // (and the lift it loses)
        const float Deg = 57.29578f;

        internal N3 N;                  // the disc's upper face
        internal float Spin, Flown;     // radians a second; seconds

        static float Clamp(float x, float a, float b) => x < a ? a : x > b ? b : x;
        static N3 LevelRight(N3 vh)
        {
            var r = new N3(vh.Z, 0f, -vh.X);
            return r.LengthSquared() > 1e-6f ? N3.Normalize(r) : new N3(1f, 0f, 0f);
        }
        // degrees the disc is tilted, right positive, for something flying along vh
        internal float Tilt(N3 vh) => (float)Math.Asin(Clamp(N3.Dot(N, LevelRight(vh)), -1f, 1f)) * Deg;

        // flat to the way it is thrown (the launch angle is the climb, not an attack), tilted bank degrees (right positive)
        internal static DiscModel Release(N3 v, float bank)
        {
            float speed = Math.Max(v.Length(), 0.01f);
            N3 vh = v / speed, up = new N3(0f, 1f, 0f), n = up - N3.Dot(up, vh) * vh;
            n = n.LengthSquared() < 1e-4f ? new N3(1f, 0f, 0f) : N3.Normalize(n);       // (thrown straight up)
            N3 right = N3.Normalize(N3.Cross(n, vh));
            float b = bank / Deg;
            return new DiscModel { N = N3.Normalize(n * (float)Math.Cos(b) + right * (float)Math.Sin(b)), Spin = 0.55f * speed / (Diameter * 0.5f) };
        }

        // the speed the air alone leaves it after dt (gravity is the caller's: in the game, the body's own)
        internal N3 Step(N3 v, float dt)
        {
            Flown += dt;
            float speed = v.Length();
            if (speed < 0.01f) return v;
            N3 vh = v / speed;
            float c = N3.Dot(vh, N), alpha = -(float)Math.Asin(Clamp(c, -1f, 1f));
            float q = 0.5f * Rho * speed * speed * Area, aa = Math.Abs(alpha), cl, cd;
            if (aa <= Stall) { cl = CL0 + CLa * alpha; cd = CD0 + CDa * (alpha - AlphaZero) * (alpha - AlphaZero); }
            else
            {
                // stalled: lift falls towards that of a flat plate side-on, drag towards a plate's broadside (1.1)
                float k = Math.Min(1f, (aa - Stall) / 0.35f), sign = alpha >= 0f ? 1f : -1f, edge = Stall - AlphaZero * sign;
                cl = (CL0 + CLa * Stall * sign) * (1f - k) + 0.9f * (float)Math.Sin(2f * alpha) * k * 0.5f;
                cd = (CD0 + CDa * edge * edge) * (1f - k) + 1.1f * (float)Math.Abs(Math.Sin(alpha)) * k;
            }
            float tired = Clamp((Flown - LongFrom) / 4f, 0f, 1f);
            cd += LongDrag * tired; cl *= 1f - LongLift * tired;
            N3 l = N - c * vh, a = -cd * vh;
            if (l.LengthSquared() > 1e-6f) a += cl * N3.Normalize(l);
            a *= q / Mass;

            N3 right = N3.Cross(N, vh);
            if (right.LengthSquared() > 1e-6f)
            {
                right = N3.Normalize(right);
                float tilt = Tilt(vh);
                float roll = q * Diameter * (Turn + Fade * alpha) / (Inertia * Math.Max(Spin, 20f));      // left positive, radians a second
                roll *= roll > 0f ? Clamp((FadeTilt + tilt) / FadeTilt, 0f, 1f) : Clamp((TurnTilt - tilt) / TurnTilt, 0f, 1f);
                float far = Clamp((Flown - LongFrom) / LongOver, 0f, 1f);
                roll = roll * (1f - far) + Clamp(tilt * 2f, -LevelRate, LevelRate) / Deg * far;
                N -= right * (roll * dt);
                if (alpha > NoseFrom) { float follow = Math.Min(alpha - NoseFrom, NoseRate * dt); N += vh * follow; }
                N = N3.Normalize(N);
            }
            Spin -= Spin * 0.03f * dt;
            return v + a * dt;
        }
    }
}
