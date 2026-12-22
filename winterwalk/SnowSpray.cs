// Winter Walk: the snow that skis, boards and boots throw up (2026-11-30; the user, of the puffs in the skiing film:
// "more canned and repetitive. The snow should kick up realistically as the player skis"). Until then a pooled burst was
// played at a skier's feet every 0.14 s, the same whatever they did.
//
// Now every particle is thrown from what the player does, for every player this PC sees on the island's snow
// (SnowTrails.Follow tells this of each, every frame):
//   - the speed and the turning are worked out from the player's own movement; a turn's sideways pull (speed x turn rate)
//     is how hard the edges cut;
//   - gliding straight, a low wake trails behind each ski; in a turn a sheet of snow fans off the outside edge, thrown
//     outwards and up, the harder the turn the further; braking (losing speed fast) throws it forwards; landing from a
//     jump bursts it all round; boots kick a little up in fresh snow;
//   - how much and how it flies goes by the snow there (SnowClimate): deep fresh powder throws most and hangs as a cloud
//     behind; old, wet snow throws heavy crumbs that drop at once and hardly any cloud; a groomed piste throws less than
//     open powder; bare ground none. The surface's own unevenness makes it come in pulses, never evenly.
//   - crumbs fly as things thrown do (gravity, the air's drag, slower for the fine ones) and die on the slope they were
//     thrown from; the fine cloud drifts, spreads and thins, and goes down the wind in a blizzard.
// All of it is this PC's own picture (nothing is sent). Drawn instanced with the island pack's "Snow Spray" quad
// (BWM/SnowSpray: the matrix is the particle). Config SnowEffectsQuality scales it; 0 is none.
//
// Tests (the companion): get?path=WinterWalk.SnowSpray.State ; set ...Amount=2 (twice as much) ; set ...Off=true ;
// SkiDriver.TestWeave=35 makes the test skier carve turns.
//
// 2026-12-21 (the review of the snow in the air):
//  - one wind: the clouds go down SnowFall.WindNow (WeatherDriver's wind, the flakes' own), where they had (5, -5) times
//    the blizzard, 25 degrees across the flakes' streaks; in calm air they now drift a little too;
//  - a crumb's ground is the slope itself (one ray down a tenth of a second under a skier, for its lean): it was a plane
//    along the skier's heading only, so on a side slope snow thrown downhill died in the air and snow thrown uphill flew
//    into the hill;
//  - room for 8,192 particles (it was 4,000 for everyone: two hard carvers passed it and the rest was dropped unseen), and
//    the skis throw less as the room runs out, shared between them;
//  - a cloud says it is one (the matrix's first column tipped up: BWM/SnowSpray), so small clouds are clouds from the start;
//  - Mist: a small cloud with no ground that fades in the air, for a breath (Breath.cs) and the veil a falling lump of
//    snow trails (TreeSnow); Thump: the wall of snow a giant's footfall throws, big enough to see from 150 m;
//  - the look, live: Wisps, Through, Meet (BWM/SnowSpray's _BwmSprayTune: how wispy a cloud is, how much the sun shines
//    through it, how soft it is where it meets the snow).
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace WinterWalk
{
    public static class SnowSpray
    {
        public static float Amount = 1f;
        public static float Wisps = 1f, Through = 1f, Meet = 1f;      // BWM/SnowSpray's _BwmSprayTune (1 each: the look as made; 0 the plain discs of before)
        public static bool Off;
        public static string State = "not started";
        public static int Thrown, Landings;

        const int Max = 8192, Batch = 1023;
        const float SlideSpeed = 4.2f;      // (SnowTrails': faster than this is a slide, not a walk)
        // the particles (plain numbers: every method of a game type is a call into the game)
        static readonly float[] px = new float[Max], py = new float[Max], pz = new float[Max], vx = new float[Max], vy = new float[Max], vz = new float[Max];
        static readonly float[] age = new float[Max], life = new float[Max], size = new float[Max], alpha = new float[Max];
        static readonly float[] ga = new float[Max], gb = new float[Max], gc = new float[Max];      // the slope it was thrown from: y = ga x + gb z + gc
        static readonly bool[] cloud = new bool[Max];
        // a crumb kicked by a foot lies where it lands for rest seconds (lain: its age then; -1 in the air), sinking away;
        // own is its own number (its ragged outline, BWM/SnowSpray)
        static readonly float[] rest = new float[Max], lain = new float[Max], own = new float[Max];
        static readonly float[] lift = new float[Max];      // a cloud's own rise (m/s2): 0 sinks as powder does, a breath's warm air rises a little
        static int count;
        // for the debug log's mark: every particle's place and size
        internal static void Each(Action<float, float, float, float> f) { for (int i = 0; i < count; i++) f(px[i], py[i], pz[i], size[i]); }

        struct Mover
        {
            public float x, y, z, vx, vy, vz, t, turn, speedWas, slowing, air, fallSpeed, crumbs, clouds;
            public float pa, pb, nextSlope;      // the snow's own lean under a slider (y = pa x + pb z + ...), looked at ten times a second
            public bool seen, onSnow, sloped;
        }
        static readonly Dictionary<IntPtr, Mover> movers = new Dictionary<IntPtr, Mover>();
        static readonly System.Random random = new System.Random();
        static float R() => (float)random.NextDouble();
        static float R(float a, float b) => a + (b - a) * (float)random.NextDouble();

        static Vector3 camera; static bool haveCamera, sheltered; static int quality = 2;
        static Mesh mesh; static Material material; static float nextBind, nextState;
        static Il2CppStructArray<Matrix4x4>[] batches;

        // a value that wanders smoothly with place (the snow's unevenness): 0..1
        static float Hash(int i, int j) { unchecked { uint n = (uint)(i * 73856093) ^ (uint)(j * 19349663); n ^= n >> 13; n *= 0x5bd1e995u; n ^= n >> 15; return (n & 0xFFFF) / 65535f; } }
        static float Wander(float x, float z)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(z);
            float fx = x - i, fz = z - j; fx = fx * fx * (3f - 2f * fx); fz = fz * fz * (3f - 2f * fz);
            return (Hash(i, j) * (1f - fx) + Hash(i + 1, j) * fx) * (1f - fz) + (Hash(i, j + 1) * (1f - fx) + Hash(i + 1, j + 1) * fx) * fz;
        }

        static void Add(bool isCloud, float x, float y, float z, float ux, float uy, float uz, float lifetime, float s, float a, float planeA, float planeB, float planeC, float lie = 0f)
        {
            if (count >= Max) return;
            int k = count++;
            px[k] = x; py[k] = y; pz[k] = z; vx[k] = ux; vy[k] = uy; vz[k] = uz;
            age[k] = 0f; life[k] = lifetime; size[k] = s; alpha[k] = a; cloud[k] = isCloud;
            ga[k] = planeA; gb[k] = planeB; gc[k] = planeC;
            rest[k] = isCloud ? 0f : lie; lain[k] = -1f; own[k] = (float)random.NextDouble(); lift[k] = 0f;
            if (rest[k] > 0f && life[k] < 1.2f) life[k] = 1.2f;      // (time to come down: it fades as it lies, not in the air)
            Thrown++;
        }

        // SnowTrails, every frame for every player on the island: where they are and whether on its snow
        internal static void Seen(IntPtr who, Vector3 p, bool onSnow)
        {
            float now = Time.time;
            movers.TryGetValue(who, out Mover m);
            float dt = now - m.t;
            if (!m.seen || dt > 0.5f || dt <= 0f)
            {
                if (dt <= 0f && m.seen) return;
                m = new Mover { x = p.x, y = p.y, z = p.z, t = now, seen = true, onSnow = onSnow };
                movers[who] = m;
                return;
            }
            float rx = (p.x - m.x) / dt, ry = (p.y - m.y) / dt, rz = (p.z - m.z) / dt;
            if (rx * rx + rz * rz > 45f * 45f) { m = new Mover { x = p.x, y = p.y, z = p.z, t = now, seen = true, onSnow = onSnow }; movers[who] = m; return; }      // (put somewhere else)
            // the movement smoothed over a tenth of a second, and from its change of heading the turning
            float k = 1f - (float)Math.Exp(-dt / 0.09f);
            float oldVx = m.vx, oldVz = m.vz;
            m.vx += (rx - m.vx) * k; m.vy += (ry - m.vy) * k; m.vz += (rz - m.vz) * k;
            float speed = (float)Math.Sqrt(m.vx * m.vx + m.vz * m.vz), oldSpeed = (float)Math.Sqrt(oldVx * oldVx + oldVz * oldVz);
            float turnNow = 0f;
            if (speed > 1.5f && oldSpeed > 1.5f)
            {
                float cross = oldVx * m.vz - oldVz * m.vx, dot = oldVx * m.vx + oldVz * m.vz;
                turnNow = (float)Math.Atan2(cross, dot) / dt;      // radians a second; positive turns from +x towards +z
            }
            float kt = 1f - (float)Math.Exp(-dt / 0.15f);
            m.turn += (turnNow - m.turn) * kt;
            m.slowing += ((m.speedWas - speed) / dt - m.slowing) * kt;
            m.speedWas = speed;
            bool landed = onSnow && !m.onSnow && m.air > 0.25f;
            if (!onSnow) { m.air += dt; m.fallSpeed = Math.Max(0f, -ry); } else if (!landed) m.air = 0f;
            m.x = p.x; m.y = p.y; m.z = p.z; m.t = now; m.onSnow = onSnow;

            float cdx = p.x - camera.x, cdz = p.z - camera.z;
            bool near = haveCamera && cdx * cdx + cdz * cdz < 70f * 70f;
            if (onSnow && near && !Off && quality > 0 && !sheltered)
            {
                // the snow's own lean under a slider, for where what it throws comes down (one ray, ten times a second)
                if (speed <= SlideSpeed) m.sloped = false;
                else if (now >= m.nextSlope)
                {
                    m.nextSlope = now + 0.1f;
                    m.sloped = false;
                    try
                    {
                        if (Physics.Raycast(new Vector3(p.x, p.y + 0.3f, p.z), Vector3.down, out RaycastHit under, 2.6f, 1 << 10, QueryTriggerInteraction.Ignore))
                        {
                            Vector3 lean = under.normal;
                            float ly = lean.y;
                            if (ly > 0.5f) { m.pa = -lean.x / ly; m.pb = -lean.z / ly; m.sloped = true; }
                        }
                    }
                    catch (Exception) { }
                }
                try
                {
                    // (a landing throws snow at any speed across: until 2026-12-13 only movers faster than 0.5 m/s threw any,
                    // so a jump straight up and down threw none)
                    if (landed) Burst(ref m, p);
                    if (speed > 0.5f) Throw(ref m, who, p, speed, dt, who == SkiDriver.LocalRider ? SkiDriver.Cut : 0f);
                }
                catch (Exception) { }
            }
            if (landed) m.air = 0f;
            movers[who] = m;
        }

        // A foot set down (lift false) or lifted (true) at a point of the snow's surface, pointing hx, hz, its body going at
        // 'speed' (SnowSteps, 2026-12-13; the user, of the first clip: "I just want the steps to subtly and realistically/
        // dynamically kick up small amounts of snow when walking, and a little more when running"). Set down, loose snow is
        // squeezed out round the foot, splashed forward when running, with a puff in powder. Lifted, the toe flicks a little
        // forward and up as it leaves; running, the push-off throws snow back and up behind the foot, and a faint cloud. How
        // much goes by the snow (settled snow a little, fresh powder most, a groomed run half, none on bare ground), the pace
        // (a crouched shuffle least, a sprint most) and each step's own luck (some steps kick more): 'Kick' scales it all.
        internal static int StepKicks, Lying;
        public static float Kick = 1f;
        static float LiftSpeed, LiftRun, DownSpeed; static int LiftThrown, DownThrown;
        internal static void Step(float x, float y, float z, float hx, float hz, bool lift, float speed)
        {
            if (Off || quality <= 0 || sheltered || !haveCamera) return;
            float cdx = x - camera.x, cdz = z - camera.z;
            if (cdx * cdx + cdz * cdz > 40f * 40f) return;
            float cover = SnowClimate.CoverAt(x, z);
            if (cover < 8f) return;
            float fresh = SnowClimate.FreshAt(x, z), old = SnowClimate.AgeAt(x, z);
            bool piste = (SnowClimate.FlagsAt(x, z) & 16) != 0;
            float powder = Math.Min(1f, fresh / 60f) * (1f - 0.6f * old);
            float much = (0.45f + 0.9f * powder) * (1f - 0.35f * old) * (piste ? 0.5f : 1f) * Math.Min(1f, cover / 30f) * Amount * Kick * (quality == 1 ? 0.5f : quality == 3 ? 1.5f : 1f);
            float floor = y - 0.02f, sx = -hz, sz = hx;
            // the snow's slope here (one ray at the foot): kicked crumbs land on it and lie there (on a flat plane at the
            // foot's height they floated or sank a few metres off on a slope)
            float pa = 0f, pb = 0f, pc = floor;
            if (Physics.Raycast(new Vector3(x, y + 0.5f, z), Vector3.down, out RaycastHit hit, 1.5f, 1 << 10, QueryTriggerInteraction.Ignore))
            {
                Vector3 nn = hit.normal, hp = hit.point;
                if (nn.y > 0.5f) { pa = -nn.x / nn.y; pb = -nn.z / nn.y; pc = hp.y - pa * hp.x - pb * hp.z; }
            }
            float pace = Math.Max(0.35f, Math.Min(speed / 2f, 1.9f));      // (how hard the foot moves: a walk 1, a sprint 1.75, a crouched shuffle half)
            float more = 0.6f + 0.4f * pace;                                // (how much more of the snow it moves: a sprint 1.3)
            float run = speed <= 2.6f ? 0f : speed >= 3.3f ? 1f : (speed - 2.6f) / 0.7f;
            float luck = R(0.55f, 1.5f);      // (no two steps alike)
            int thrown = count;
            if (lift)
            {
                // the toe's flick: a few crumbs forward and up
                int n = (int)((10f + 6f * powder) * much * more * luck + R());
                for (int i = 0; i < n; i++)
                {
                    float side = R(-0.035f, 0.035f), fling = R(0.4f, 1.3f) * pace, spread = R(-0.3f, 0.3f);
                    Add(false, x + hx * R(-0.02f, 0.03f) + sx * side, y + 0.015f, z + hz * R(-0.02f, 0.03f) + sz * side,
                        hx * fling + sx * spread, R(0.6f, 1.5f) * pace, hz * fling + sz * spread,
                        R(0.3f, 0.55f), 0.010f + 0.022f * R() * R(), 0.9f, pa, pb, pc, R(2.5f, 5f));      // (1 to 3 cm: finer vanish against the snow)
                }
                // running: the push-off throws snow back and up behind the foot
                int b = (int)(run * (5f + 8f * powder) * much * luck + R());
                for (int i = 0; i < b; i++)
                {
                    float side = R(-0.05f, 0.05f), back = R(0.9f, 2.4f) * (0.7f + 0.3f * pace), spread = R(-0.5f, 0.5f);
                    Add(false, x - hx * R(0.02f, 0.08f) + sx * side, y + 0.02f, z - hz * R(0.02f, 0.08f) + sz * side,
                        -hx * back + sx * spread, R(1.0f, 2.4f), -hz * back + sz * spread,
                        R(0.35f, 0.7f), Math.Min(0.05f, 0.010f + 0.026f * R() * R() * (1f + powder)), 0.9f, pa, pb, pc, R(2.5f, 5f));
                }
                // a breath of powder: in fresh snow, or kicked by a run
                float clouds = powder * 1.3f + run * 0.9f;
                if (clouds > 0.15f && R() < Math.Min(1f, clouds) * much)
                    Add(true, x - hx * 0.05f * run + hx * 0.06f * (1f - run), y + 0.05f, z - hz * 0.05f * run + hz * 0.06f * (1f - run),
                        hx * R(0.2f, 0.6f) * (1f - 2f * run), R(0.15f, 0.45f), hz * R(0.2f, 0.6f) * (1f - 2f * run),
                        R(0.7f, 1.3f), R(0.12f, 0.24f) * (0.8f + 0.4f * run), (0.06f + 0.08f * powder + 0.06f * run) * R(0.6f, 1f), pa, pb, pc);
            }
            else
            {
                // set down: crumbs squeezed out round the foot, splashed forward by a running foot
                int n = (int)((4f + 4f * powder) * much * more * luck + R());
                for (int i = 0; i < n; i++)
                {
                    float a = R(0f, 6.2832f), cs = (float)Math.Cos(a), sn = (float)Math.Sin(a), out_ = R(0.2f, 0.6f) * pace;
                    Add(false, x + cs * 0.06f, y + 0.01f, z + sn * 0.05f, cs * out_ + hx * run * R(0.3f, 1.0f), R(0.25f, 0.8f) * (0.8f + 0.4f * run), sn * out_ + hz * run * R(0.3f, 1.0f),
                        R(0.25f, 0.45f), 0.008f + 0.02f * R() * R(), 0.85f, pa, pb, pc, R(2.5f, 5f));
                }
                if (powder > 0.25f && R() < powder)
                {
                    float a = R(0f, 6.2832f);
                    Add(true, x + (float)Math.Cos(a) * 0.1f, y + 0.04f, z + (float)Math.Sin(a) * 0.1f, (float)Math.Cos(a) * R(0.2f, 0.5f), R(0.1f, 0.3f), (float)Math.Sin(a) * R(0.2f, 0.5f),
                        R(0.8f, 1.4f), R(0.12f, 0.22f), (0.06f + 0.08f * powder) * R(0.6f, 1f), pa, pb, pc);
                }
            }
            StepKicks++;
            if (lift) { LiftSpeed = speed; LiftRun = run; LiftThrown = count - thrown; } else { DownSpeed = speed; DownThrown = count - thrown; }
        }

        // How loose the snow is at a point, for what is thrown from it: 'much' scales the count (0: none to throw)
        static float Loose(float x, float z, out float powder, out float old)
        {
            powder = old = 0f;
            float cover = SnowClimate.CoverAt(x, z);
            if (cover < 8f) return 0f;
            float fresh = SnowClimate.FreshAt(x, z);
            old = SnowClimate.AgeAt(x, z);
            bool piste = (SnowClimate.FlagsAt(x, z) & 16) != 0;
            powder = Math.Min(1f, fresh / 60f) * (1f - 0.6f * old);
            float loose = Math.Min(1.5f, 0.8f + 0.7f * powder) * (1f - 0.4f * old) * (piste ? 0.8f : 1f) * Math.Min(1f, cover / 40f);
            return loose * Amount * (quality == 1 ? 0.5f : quality == 3 ? 1.5f : 1f);
        }

        // Down from a jump: snow bursts out all round, the more the harder they came down (no division by the speed across:
        // a NaN particle blooms into a disc)
        static void Burst(ref Mover m, Vector3 p)
        {
            float much = Loose(p.x, p.z, out float powder, out _);
            if (much <= 0f) return;
            float feet = p.y - 0.75f;
            float hit = Math.Min(1f, m.fallSpeed / 9f);
            // (the slope's own plane where it is known: a slider's landing; level otherwise)
            float pa = m.sloped ? m.pa : 0f, pb = m.sloped ? m.pb : 0f, pc = feet - pa * p.x - pb * p.z;
            int n = (int)((40f + 160f * hit) * much);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), out_ = R(1.5f, 5f) * (0.5f + hit), cs = (float)Math.Cos(a), sn = (float)Math.Sin(a);
                Add(false, p.x + cs * 0.3f, feet + 0.05f, p.z + sn * 0.3f, m.vx * 0.5f + cs * out_, R(1f, 4.5f) * (0.5f + hit), m.vz * 0.5f + sn * out_,
                    R(0.5f, 1.1f), 0.015f + 0.06f * R() * R() * R(), 0.9f, pa, pb, pc);
            }
            int c = (int)((6f + 22f * hit) * much * (0.3f + powder));
            for (int i = 0; i < c; i++)
            {
                float a = R(0f, 6.2832f);
                Add(true, p.x + (float)Math.Cos(a) * 0.5f, feet + 0.25f, p.z + (float)Math.Sin(a) * 0.5f, m.vx * 0.3f + (float)Math.Cos(a) * R(0.5f, 2.5f), R(0.3f, 1.6f), m.vz * 0.3f + (float)Math.Sin(a) * R(0.5f, 2.5f),
                    R(1.2f, 2.6f), R(0.35f, 0.7f), (0.1f + 0.14f * powder) * R(0.6f, 1f), pa, pb, pc);
            }
            Landings++;
        }

        // SnowCoat: a ball of the body (a seat, a hand, a head) put down in the snow 'depth' millimetres, 'impact' 0..1.5 by
        // how hard it came down: loose snow squeezed out round it, and in powder a puff
        internal static void Plop(float x, float y, float z, float radius, float depth, float impact, float vx, float vz)
        {
            if (Off || quality <= 0 || sheltered || !haveCamera) return;
            float cdx = x - camera.x, cdz = z - camera.z;
            if (cdx * cdx + cdz * cdz > 40f * 40f) return;
            float much = Loose(x, z, out float powder, out _);
            if (much <= 0f) return;
            float size = Math.Min(1f, radius / 0.22f), hit = 0.3f + impact;
            int n = (int)((6f + 30f * size) * much * (0.4f + 0.6f * powder + 0.5f * impact) * Math.Min(1f, depth / 25f) + R());
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), cs = (float)Math.Cos(a), sn = (float)Math.Sin(a), out_ = R(0.3f, 1.2f) * hit;
                Add(false, x + cs * radius * 0.6f, y + 0.01f, z + sn * radius * 0.6f, vx * 0.4f + cs * out_, R(0.4f, 1.3f) * hit, vz * 0.4f + sn * out_,
                    R(0.3f, 0.6f), 0.008f + 0.025f * R() * R(), 0.85f, 0f, 0f, y - 0.02f);
            }
            if (powder > 0.2f)
            {
                int c = 1 + (int)(powder * (2f + 4f * size) * much * hit);
                for (int i = 0; i < c; i++)
                {
                    float a = R(0f, 6.2832f);
                    Add(true, x + (float)Math.Cos(a) * radius * 0.7f, y + 0.05f, z + (float)Math.Sin(a) * radius * 0.7f, (float)Math.Cos(a) * R(0.2f, 0.7f) * hit, R(0.1f, 0.4f), (float)Math.Sin(a) * R(0.2f, 0.7f) * hit,
                        R(0.9f, 1.8f), R(0.16f, 0.3f) * (0.5f + size), (0.08f + 0.12f * powder) * R(0.6f, 1f), 0f, 0f, y - 0.02f);
                }
            }
            Plops++;
        }
        public static int Plops, ShedBits;

        // SnowCoat: snow coming off a player's part (shaken, slid or blown off): crumbs and clods from a point on it, carried
        // a little with the body, falling to the ground at 'ground' (the feet's height); 'amount' 0..1.5 by how much went
        internal static void Shed(float x, float y, float z, float vx, float vy, float vz, float amount, float ground, float radius)
        {
            if (Off || quality <= 0 || !haveCamera) return;
            float cdx = x - camera.x, cdz = z - camera.z;
            if (cdx * cdx + cdz * cdz > 50f * 50f) return;
            float q = quality == 1 ? 0.5f : quality == 3 ? 1.5f : 1f;
            int n = (int)(amount * 55f * q * Amount + R());
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), cs = (float)Math.Cos(a), sn = (float)Math.Sin(a), out_ = R(0.15f, 0.9f);
                float fine = R() * R();
                Add(false, x + cs * radius * R(0f, 0.4f), y + R(-0.02f, 0.03f), z + sn * radius * R(0f, 0.4f),
                    vx * R(0.3f, 0.8f) + cs * out_, vy * R(0.2f, 0.5f) + R(0.2f, 1.2f), vz * R(0.3f, 0.8f) + sn * out_,
                    R(0.6f, 1.2f), 0.01f + 0.035f * fine, 0.92f, 0f, 0f, ground);
            }
            if (amount > 0.08f)
            {
                int c = 1 + (int)(amount * 3f * q);
                for (int i = 0; i < c; i++)
                    Add(true, x, y, z, vx * 0.3f + R(-0.4f, 0.4f), R(0f, 0.4f), vz * 0.3f + R(-0.4f, 0.4f), R(0.8f, 1.6f), R(0.12f, 0.24f), 0.1f * R(0.6f, 1f) * Math.Min(1f, amount * 3f), 0f, 0f, ground);
            }
            ShedBits += n;
        }

        static void Throw(ref Mover m, IntPtr who, Vector3 p, float speed, float dt, float cut)
        {
            // the snow here: how loose (fresh powder most, old wet snow least, a groomed run less than open snow), none on bare ground
            float cover = SnowClimate.CoverAt(p.x, p.z);
            if (cover < 8f) return;
            float fresh = SnowClimate.FreshAt(p.x, p.z), old = SnowClimate.AgeAt(p.x, p.z);
            bool piste = (SnowClimate.FlagsAt(p.x, p.z) & 16) != 0;
            float powder = Math.Min(1f, fresh / 60f) * (1f - 0.6f * old);                       // 0 none .. 1 deep and dry
            float loose = Math.Min(1.5f, 0.8f + 0.7f * powder) * (1f - 0.4f * old) * (piste ? 0.8f : 1f) * Math.Min(1f, cover / 40f);
            float much = loose * Amount * (quality == 1 ? 0.5f : quality == 3 ? 1.5f : 1f);
            // its unevenness: it comes in pulses as the skis meet ripples and soft pockets
            float pulse = 0.35f + 1.3f * Wander(p.x * 0.8f, p.z * 0.8f) * Wander(p.x * 2.7f + 31f, p.z * 2.7f + 7f) * 2f;

            float hx = m.vx / speed, hz = m.vz / speed;          // the way they go
            float sx = -hz, sz = hx;                             // to their side (+: the way a positive turn turns to)
            float feet = p.y - 0.75f;
            float slope = Math.Max(-1.2f, Math.Min(1.2f, m.vy / Math.Max(speed, 1f)));      // the ground along their way
            // what is thrown comes down on the snow's own plane (a slider's: one ray under them), or, not knowing it, on one
            // that leans along their way only
            float planeA = m.sloped ? m.pa : slope * hx, planeB = m.sloped ? m.pb : slope * hz, planeC = feet - planeA * p.x - planeB * p.z;
            float windX = SnowFall.WindNow.x * 0.2f, windZ = SnowFall.WindNow.z * 0.2f;      // (the cloud leaves down the wind)

            if (speed <= SlideSpeed)
            {
                // boots: a little kicked forward and up from each step in loose snow (a walker whose feet are followed kicks
                // it at each step instead: Step)
                if (SnowSteps.FeetSeen(who)) return;
                if (powder < 0.12f && !(cover > 100f && old < 0.4f)) return;
                m.crumbs += dt * speed * 9f * much * pulse;
                while (m.crumbs >= 1f)
                {
                    m.crumbs -= 1f;
                    float side = R(-0.2f, 0.2f);
                    Add(false, p.x + sx * side + hx * 0.15f, feet + 0.04f, p.z + sz * side + hz * 0.15f, m.vx * 0.9f + hx * R(0f, 0.9f) + sx * R(-0.5f, 0.5f), R(0.4f, 1.5f), m.vz * 0.9f + hz * R(0f, 0.9f) + sz * R(-0.5f, 0.5f),
                        R(0.3f, 0.6f), 0.012f + 0.035f * R() * R(), 0.85f, planeA, planeB, planeC);
                }
                return;
            }

            // skis and boards. How hard the edges cut: the turn's sideways pull (9.8 is the skier's own weight), and braking
            float pull = Math.Abs(m.turn) * speed;
            float carve = Math.Min(1f, pull / 11f), brake = Math.Min(1f, Math.Max(0f, m.slowing) / 6f);
            carve = Math.Max(carve,cut);
            float outside = m.turn > 0f ? -1f : 1f;      // the snow goes to the outside of the turn
            // (as the room runs out every slider throws less: past half of it, down to a seventh at the end)
            float room = count <= Max / 2 ? 1f : Math.Max(0.15f, 1f - (count - Max / 2) / (float)(Max / 2));
            float crumbRate = speed * (14f + 180f * carve * carve + 50f * carve + 110f * brake) * much * pulse * room;
            float cloudRate = speed * (1.5f + 16f * carve + 12f * brake) * much * pulse * (0.45f + powder) * (1f - 0.7f * old) * room;
            m.crumbs += Math.Min(2400f, crumbRate) * dt;
            m.clouds += Math.Min(220f, cloudRate) * dt;
            int crumbs = (int)m.crumbs; m.crumbs -= crumbs;
            for (int i = 0; i < crumbs; i++)
            {
                bool edge = R() < carve * 0.85f + brake * 0.5f;      // off the cutting edge, or the wake behind a ski
                float back = R(), when = R() * dt;                   // where along the ski, and when within this frame
                float side = edge ? outside * R(0.12f, 0.38f) : (R() < 0.5f ? -1f : 1f) * R(0.1f, 0.3f);
                float x = p.x - m.vx * when - hx * back * 1.1f + sx * side, z = p.z - m.vz * when - hz * back * 1.1f + sz * side;
                float y = feet + 0.03f - m.vy * when + slope * (-back * 1.1f);
                float ux, uy, uz;
                if (edge)
                {
                    // a sheet off the edge: outwards and up, fanned; the harder the cut the faster. Braking throws it ahead too
                    float fling = (1.5f + 6.5f * carve) * (0.35f + 0.65f * R()), lift = (0.8f + 3.6f * carve + 2f * brake) * (0.25f + 0.75f * R());
                    float carry = 0.3f + 0.3f * R() + 0.25f * brake;
                    ux = m.vx * carry + sx * outside * fling; uz = m.vz * carry + sz * outside * fling; uy = lift + Math.Max(0f, m.vy) * 0.4f;
                }
                else
                {
                    // the wake: dragged along a little, lifted a little, to either side
                    float carry = 0.25f + 0.35f * R();
                    float spread = R(-0.9f, 0.9f);
                    ux = m.vx * carry + sx * spread; uz = m.vz * carry + sz * spread; uy = R(0.3f, 1.4f) * (0.6f + 0.6f * powder);
                }
                float fine = R() * R();      // (most are fine; a few clods)
                float s = old > 0.5f ? 0.014f + 0.05f * fine : 0.012f + 0.04f * fine;      // (one to five centimetres: bigger read as confetti, finer vanished against the snow)
                Add(false, x, y, z, ux + R(-0.4f, 0.4f), uy, uz + R(-0.4f, 0.4f), R(0.45f, 1.05f), s, 0.92f, planeA, planeB, planeC);
            }
            int clouds = (int)m.clouds; m.clouds -= clouds;
            for (int i = 0; i < clouds; i++)
            {
                float back = R() * 1.2f, side = (carve > 0.15f ? outside * R(0.1f, 0.6f) : R(-0.35f, 0.35f));
                float fling = (0.4f + 2.6f * carve) * R(0.3f, 1f);
                Add(true, p.x - hx * back + sx * side, feet + R(0.1f, 0.35f), p.z - hz * back + sz * side,
                    m.vx * R(0.25f, 0.45f) + sx * outside * fling * (carve > 0.15f ? 1f : 0f) + windX, R(0.3f, 1.2f + 1.5f * carve), m.vz * R(0.25f, 0.45f) + sz * outside * fling * (carve > 0.15f ? 1f : 0f) + windZ,
                    R(1.1f, 2.4f) * (0.6f + 0.6f * powder), R(0.22f, 0.45f), (0.22f + 0.2f * powder) * R(0.6f, 1f), planeA, planeB, planeC);
            }
        }

        // A small cloud with no ground under it, which fades in the air where it hangs: a breath (Breath.cs), the veil of
        // powder a falling lump of snow trails (TreeSnow). 'rise' m/s2 against the powder's own slow sinking (0.5 hangs; a
        // breath's warm air a little more). False: not made (off, far from the camera, no room).
        internal static bool Mist(float x, float y, float z, float ux, float uy, float uz, float s, float a, float lifetime, float rise)
        {
            if (Off || quality <= 0 || !haveCamera || count >= Max) return false;
            float cdx = x - camera.x, cdz = z - camera.z;
            if (cdx * cdx + cdz * cdz > 60f * 60f) return false;
            Add(true, x, y, z, ux, uy, uz, lifetime, s, a, 0f, 0f, -100000f);
            lift[count - 1] = rise;
            return true;
        }

        // A giant's footfall in the snow (the monster's; a foot of 'radius' metres at the snow's height y): a wall of it thrown
        // out and up all round, in clods and rolling clouds big enough to be seen from where it is watched, 50 to 150 m off
        // (SnowSpray's own crumbs, 1 to 6 cm, are under a pixel there, and its clouds too faint). 'power' 0..1.
        public static int Thumps;
        public static float Thumping = 1f;      // live: how much snow a giant's footfall throws (0: none)
        internal static void Thump(float x, float y, float z, float radius, float power)
        {
            if (Off || quality <= 0 || !haveCamera) return;
            float cdx = x - camera.x, cdz = z - camera.z;
            if (cdx * cdx + cdz * cdz > 260f * 260f) return;
            float much = Loose(x, z, out float powder, out _);
            if (much <= 0f) return;
            much = Math.Min(much, 1.5f) * Math.Max(0.2f, Math.Min(1f, power)) * Thumping;
            if (much <= 0f) return;
            // (less of it the fuller the room: a footfall is never all of it)
            float room = count <= Max / 2 ? 1f : Math.Max(0.2f, 1f - (count - Max / 2) / (float)(Max / 2));
            int clods = (int)(140f * much * room);
            for (int i = 0; i < clods; i++)
            {
                float a = R(0f, 6.2832f), cs = (float)Math.Cos(a), sn = (float)Math.Sin(a), out_ = R(3f, 9f), from = radius * R(0.7f, 1.1f);
                float big = R() * R();
                Add(false, x + cs * from, y + 0.1f, z + sn * from, cs * out_, R(3f, 9.5f), sn * out_, R(1.2f, 2.2f), 0.15f + 0.35f * big, 0.9f, 0f, 0f, y);
            }
            int clouds = (int)(26f * much * room * (0.6f + 0.4f * powder));
            for (int i = 0; i < clouds; i++)
            {
                float a = R(0f, 6.2832f), cs = (float)Math.Cos(a), sn = (float)Math.Sin(a), from = radius * R(0.5f, 1.2f);
                Add(true, x + cs * from, y + R(0.4f, 1.6f), z + sn * from, cs * R(2f, 6.5f), R(0.6f, 2.4f), sn * R(2f, 6.5f), R(2.2f, 4.2f), R(1.2f, 2.6f) * Math.Max(0.5f, radius / 2.3f), R(0.3f, 0.5f), 0f, 0f, y);
            }
            Thumps++;
        }

        static bool Bind()
        {
            if (mesh != null && material != null) return true;
            if (Time.unscaledTime < nextBind) return false;
            nextBind = Time.unscaledTime + 3f;
            Transform found = WalkRuntime.PackChild("Snow Effects");      // (not through "Snowfall", which is off while the simulated snow runs)
            Transform quad = found != null ? found.Find("Snow Spray") : null;
            if (quad == null) return false;
            mesh = quad.GetComponent<MeshFilter>().sharedMesh; material = quad.GetComponent<MeshRenderer>().sharedMaterial;
            return mesh != null && material != null;
        }

        // SnowEffects, once a frame: the particles fly, and are drawn
        internal static void Tick(Camera cam, bool isle, int q, bool underRoof)
        {
            haveCamera = cam != null && isle; sheltered = underRoof; quality = q;
            if (cam != null) camera = cam.transform.position;
            float dt = Math.Min(Time.deltaTime, 0.1f);
            if (!isle || q == 0 || Off) { count = 0; State = Off ? "off" : q == 0 ? "off (SnowEffectsQuality 0)" : "off the island"; return; }
            // (the fine snow goes down the wind, the flakes' own: WeatherDriver's, a little slower than the air)
            float windX = SnowFall.WindNow.x * 0.6f, windZ = SnowFall.WindNow.z * 0.6f;
            for (int k = count - 1; k >= 0; k--)
            {
                age[k] += dt;
                bool dead = age[k] >= life[k];
                if (!dead)
                {
                    if (cloud[k])
                    {
                        // fine snow in the air: stopped by it within a second, sinking slowly, spreading, carried by the wind
                        float keep = (float)Math.Exp(-2.4f * dt);
                        vx[k] = (vx[k] - windX) * keep + windX; vz[k] = (vz[k] - windZ) * keep + windZ; vy[k] = vy[k] * keep + (lift[k] - 0.5f) * dt;
                        size[k] += dt * (0.25f + 0.5f * size[k]);
                    }
                    else if (lain[k] < 0f)
                    {
                        float drag = (float)Math.Exp(-(0.6f + 0.035f / size[k]) * dt);      // (the finer the sooner the air stops it)
                        vx[k] *= drag; vz[k] *= drag; vy[k] = vy[k] * drag - 9.81f * dt;
                    }
                    if (lain[k] < 0f) { px[k] += vx[k] * dt; py[k] += vy[k] * dt; pz[k] += vz[k] * dt; }
                    float ground = ga[k] * px[k] + gb[k] * pz[k] + gc[k];
                    if (cloud[k]) { if (py[k] < ground + size[k] * 0.3f) { py[k] = ground + size[k] * 0.3f; if (vy[k] < 0f) vy[k] = 0f; } }
                    else if (lain[k] < 0f && py[k] < ground && age[k] > 0.05f)
                    {
                        if (rest[k] > 0f)
                        {
                            // a foot's crumb lies where it lands: on the snow's surface as drawn there (down in a print or a
                            // trough), a third sunk in, for its rest
                            float under = Math.Min(0f, SnowSteps.SurfaceMm(px[k], pz[k]) * 0.001f);
                            py[k] = ground + under + size[k] * 0.3f; vx[k] = 0f; vy[k] = 0f; vz[k] = 0f;
                            lain[k] = age[k]; life[k] = age[k] + rest[k]; Lying++;
                        }
                        else dead = true;      // back in the snow it came from
                    }
                }
                if (dead)
                {
                    int last = --count;
                    px[k] = px[last]; py[k] = py[last]; pz[k] = pz[last]; vx[k] = vx[last]; vy[k] = vy[last]; vz[k] = vz[last];
                    age[k] = age[last]; life[k] = life[last]; size[k] = size[last]; alpha[k] = alpha[last]; cloud[k] = cloud[last];
                    ga[k] = ga[last]; gb[k] = gb[last]; gc[k] = gc[last];
                    rest[k] = rest[last]; lain[k] = lain[last]; own[k] = own[last]; lift[k] = lift[last];
                }
            }
            if (count > 0 && Bind())
            {
                if (batches == null) { batches = new Il2CppStructArray<Matrix4x4>[(Max + Batch - 1) / Batch]; for (int b = 0; b < batches.Length; b++) batches[b] = new Il2CppStructArray<Matrix4x4>(Batch); }
                for (int b = 0, k = 0; k < count; b++)
                {
                    int n = 0;
                    Il2CppStructArray<Matrix4x4> array = batches[b];
                    for (; k < count && n < Batch; k++, n++)
                    {
                        float t = age[k] / life[k], a, width = size[k], ax, ay, az;
                        if (cloud[k])
                        {
                            a = alpha[k] * Math.Min(1f, age[k] / 0.12f) * (1f - t) * (float)Math.Sqrt(1f - t);
                            ax = 0f; ay = width; az = 0f;
                        }
                        else if (lain[k] >= 0f)
                        {
                            // lying: round, sinking into the snow over its rest (smaller and fainter towards the end)
                            float u = (age[k] - lain[k]) / Math.Max(rest[k], 0.01f);
                            float sink = u < 0.35f ? 0f : (u - 0.35f) / 0.65f;
                            width *= 1f - 0.5f * sink;
                            a = alpha[k] * (1f - sink * sink);
                            ax = 0f; ay = width; az = 0f;
                        }
                        else
                        {
                            a = rest[k] > 0f ? alpha[k] : alpha[k] * (1f - t * t * t);
                            // drawn along its flight, as long as it goes in a fortieth of a second (never shorter than it is wide)
                            ax = vx[k] * 0.025f; ay = vy[k] * 0.025f; az = vz[k] * 0.025f;
                            float len = (float)Math.Sqrt(ax * ax + ay * ay + az * az);
                            if (len < width) { float up = width / Math.Max(len, 1e-4f); if (len < 1e-4f) { ax = 0f; ay = width; az = 0f; } else { ax *= up; ay *= up; az *= up; } }
                            else if (len > 0.3f) { float down = 0.3f / len; ax *= down; ay *= down; az *= down; }
                        }
                        var mtx = new Matrix4x4();
                        // (column 0 is as long as the width and points the particle's own way in x and z: BWM/SnowSpray reads its
                        // number from it)
                        // (and says what it is by that column's tip: up, its length kept (0.83 across, 0.56 up), a cloud; a touch
                        // down, a crumb or a clod, however wide. Level, as Winter Walk made it before 2026-12-21, the shader went
                        // by the width, and anything over a hand across was drawn as a cloud.)
                        double turn = (own[k] - 0.5) * 2.0 * Math.PI;
                        float across = cloud[k] ? width * 0.83f : width;
                        mtx.m00 = across * (float)Math.Cos(turn); mtx.m20 = across * (float)Math.Sin(turn);
                        mtx.m10 = cloud[k] ? width * 0.56f : width * -0.05f;
                        mtx.m01 = ax; mtx.m11 = ay; mtx.m21 = az; mtx.m22 = Math.Max(a, 0.0001f);
                        mtx.m03 = px[k]; mtx.m13 = py[k]; mtx.m23 = pz[k]; mtx.m33 = 1f;
                        array[n] = mtx;
                    }
                    Graphics.DrawMeshInstanced(mesh, 0, material, array, n, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off, null);
                }
            }
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.5f;
            if (movers.Count > 64) movers.Clear();      // (players who left)
            // (0 is the shader's "not told": the least that is still "off" instead)
            Shader.SetGlobalVector("_BwmSprayTune", new Vector4(Math.Max(Wisps, 0.001f), Math.Max(Through, 0.001f), Math.Max(Meet, 0.001f), 0f));
            State = count + " in the air (" + Thrown + " thrown, " + Landings + " landings)" + (mesh == null ? "; no Snow Spray in the island's pack" : "") + "; amount " + Amount.ToString("0.0") + ", kick " + Kick.ToString("0.0") + ", quality " + q
                + "; " + Lying + " crumbs have lain; last step: lifted at " + LiftSpeed.ToString("0.0") + " m/s (run " + LiftRun.ToString("0.00") + ") threw " + LiftThrown + ", set down at " + DownSpeed.ToString("0.0") + " m/s threw " + DownThrown;
        }
    }
}
