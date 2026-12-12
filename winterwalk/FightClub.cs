// Winter Walk: the Dino Fight Club in the mine's hall (the FightClub pack; release S 2026-11-29, reworked 2026-12-10; the
// user: "re-work the fight club so that the dinosaurs have actually combat animations, damage indicators, and interact in a
// semi-realistic fashion rather than just ramming into each other repeatedly. You can make the arena bigger, and make the
// betting more intuitive with actual rewards i.e. items, and if a player wins three times in a row, they get a gourd!").
//
// A fight every minute of the network clock, the same on every PC with nothing sent: who fights how is made from the
// minute's number and the walk's seed (Make; Session.cs: the host picks a seed as each walk starts, or every walk would
// play the same bouts in the same order, the clock starting from 0). Red Horn (three-horned) and Blue Plates (plated, a spiked tail) each get a form of one to five
// (shown on the scoreboard while bets are open: the better form wins more often). 0-30 s bets are open (green lamps, the
// clock lamps going out, the fighters snorting and pawing in their corners), 30 s the bell, they walk out, and from 32 s
// they fight: exchanges of a few seconds, each a circling for position and one attack (Red: a charge, a gore, a horn lock
// and shove; Blue: a tail swipe, a spinning tail whip, a headbutt) that hits (the other is thrown back or knocked down),
// is blocked (braced, a little life lost) or dodged (a hop aside; a charger skids past). Life bars hang over them and on
// the scoreboard, a number jumps off every hit, sparks and sand fly. The winner's last blow knocks the loser out (by about
// 52 s); it roars and rears, the bell rings, at 55.5 s the loser gets up and both walk back to their corners by 60.
//
// Betting: press use on a bet post's button (the camera's ray against the box "Fight Bet Red" / "Fight Bet Blue", within
// BetReach) while bets are open; pressing the other changes the bet. The player's PC tells the host (FightClubControl.Ask:
// "bet <netId> <minute> <side>"); the host keeps the bets and publishes them ("C1|minute|red|blue|streaks|awards|won"), so
// every PC lights the posts' pips (how many back each), its own player's ring round the button they backed and its own
// player's streak on the scoreboard. At Prize (54 s) the host gives every backer of the winner a prize: one of the game's
// tools from the prize wall ("Fight Club Gear n"), or a golden trophy if none is left, sent to their feet (or to the post's
// tray if they are not near). Three right in a row (a wrong bet ends a streak; sitting a fight out does not) wins the
// puzzle: the gourd's vice opens, the first time in a save (the SDK's Win() does nothing again); later streaks win a golden
// trophy. Streaks last for the walk. DiscGolf lays prizes left lying back on the wall after its RestSeconds.
// Tests: Shift (seconds added to the clock), TestBet (0 red, 1 blue: this PC's player bets now), TestStreak n (host: this
// PC's player's streak), TestPrize (host: 0 a tool, 1 a trophy, 2 the gourd, to this PC's player now), Upcoming (this
// minute's and the next's forms and winners), State, Last, Prizes, TestMeter / Meter (the sounds' dB).
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace WinterWalk
{
    public class FightClub : MonoBehaviour
    {
        public FightClub(IntPtr ptr) : base(ptr) { }

        public const float Minute = 60f, BetsClose = 30f, WalkOut = 32f, Prize = 54f, Home = 55.5f;
        const float CornerX = 7.8f, RangeX = 8.4f, RangeZ = 3.2f;      // FightClubPuzzle.CornerX; how far a fighter's middle may go (inside the fence, its length and tail clear)
        public static float Shift, BetReach = 3.2f, NearPrize = 45f, SoundVolume = 1f;
        public static bool Off, TestMeter;
        public static int TestBet = -1, TestStreak = -1, TestPrize = -1;
        public static string State = "not loaded", Last = "", Prizes = "", Upcoming = "", Meter = "";
        public static float PeakDb = -99f;

        // ================= the bout: made from the minute's number =================
        enum K { Idle, Walk, Strafe, Windup, Charge, Skid, Gore, Swipe, Spin, Butt, Lock, Stagger, Down, Block, Dodge, Recoil, KO, Victory, GetUp }
        sealed class Seg { public float t0, t1, x0, z0, x1, z1, y0, y1, a, ox, oz; public K k; public bool face; public int ease; }      // ease 0 smooth, 1 speeding up, 2 slowing, 3 even
        sealed class Hit { public float t, x, y, z; public int target, dmg; public bool blocked; }
        sealed class Cue { public float t, x, y, z, level; public string sound; public int dust, sparks; }
        sealed class Bout
        {
            public long minute; public uint seed; public int winner; public readonly int[] form = new int[2];
            public readonly List<Seg>[] track = { new List<Seg>(), new List<Seg>() };
            public readonly List<Hit> hits = new List<Hit>();
            public readonly List<Cue> cues = new List<Cue>();
            public float ko;
        }
        sealed class Rng
        {
            ulong s;
            public Rng(long seed) { unchecked { s = (ulong)seed * 0x9E3779B97F4A7C15UL ^ 0xD1B54A32D192ED03UL; } }
            public float F() { unchecked { s += 0x9E3779B97F4A7C15UL; ulong z = s; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; z ^= z >> 31; return (float)((z >> 40) / 16777216.0); } }
            public float R(float a, float b) => a + (b - a) * F();
            public int I(int n) => Math.Min(n - 1, (int)(F() * n));
            public int Sign() => F() < 0.5f ? -1 : 1;
        }

        static float Heading(float dx, float dz) => (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
        static void Clamp(ref float x, ref float z)
        {
            double q = (x / RangeX) * (x / RangeX) + (z / RangeZ) * (z / RangeZ);
            if (q > 1.0) { float s = (float)(1.0 / Math.Sqrt(q)); x *= s; z *= s; }
        }

        // who wins the minute: 0 Red, 1 Blue (the same on every PC)
        public static int Winner(long minute) => Get(minute).winner;
        static Bout cached, cachedPrev;
        static Bout Get(long minute)
        {
            uint seed = Session.Seed;
            if (cached != null && cached.minute == minute && cached.seed == seed) return cached;
            if (cachedPrev != null && cachedPrev.minute == minute && cachedPrev.seed == seed) return cachedPrev;
            cachedPrev = cached; cached = Make(minute);
            return cached;
        }

        static Bout Make(long minute)
        {
            var b = new Bout { minute = minute, seed = Session.Seed };
            var r = new Rng(minute ^ ((long)Session.Mix(77) << 32));      // (the walk's seed: the clock's minutes start from 0 every walk)
            b.form[0] = 1 + r.I(5); b.form[1] = 1 + r.I(5);
            float pRed = (b.form[0] + 1f) / (b.form[0] + b.form[1] + 2f);
            b.winner = r.F() < pRed ? 0 : 1;
            int win = b.winner, lose = 1 - win;
            var px = new float[] { -CornerX, CornerX }; var pz = new float[2];
            var yaw = new float[] { 90f, -90f };
            var hp = new int[] { 100, 100 };
            var end = new float[2];      // where each track has got to

            Seg Add(int f, K k, float t0, float t1, float x1, float z1, bool face, int ease = 0, float a = 0f, float yaw1 = float.NaN)
            {
                // (a gap since the track's last segment is filled by standing where it is, facing the other)
                if (t0 > end[f] + 0.001f) b.track[f].Add(new Seg { t0 = end[f], t1 = t0, x0 = px[f], z0 = pz[f], x1 = px[f], z1 = pz[f], k = K.Strafe, face = true, y0 = yaw[f], y1 = yaw[f] });
                var s = new Seg { t0 = t0, t1 = t1, x0 = px[f], z0 = pz[f], x1 = x1, z1 = z1, k = k, face = face, ease = ease, a = a, y0 = yaw[f], y1 = float.IsNaN(yaw1) ? yaw[f] : yaw1 };
                b.track[f].Add(s);
                px[f] = x1; pz[f] = z1; end[f] = t1;
                if (!face) yaw[f] = s.y1;
                return s;
            }
            void Cue(float t, string sound, float x, float y, float z, float level = 1f, int dust = 0, int sparks = 0) => b.cues.Add(new Cue { t = t, sound = sound, x = x, y = y, z = z, level = level, dust = dust, sparks = sparks });
            void HitAt(float t, int target, int dmg, bool blocked, float x, float y, float z)
            {
                hp[target] -= dmg;
                b.hits.Add(new Hit { t = t, target = target, dmg = dmg, blocked = blocked, x = x, y = y, z = z });
            }

            // ---- in the corners while bets are open: standing, snorting, pawing the sand ----
            for (int f = 0; f < 2; f++)
            {
                float t = 0f;
                while (t < BetsClose - 0.01f)
                {
                    float d = Math.Min(r.R(2.6f, 5.2f), BetsClose - t);
                    int v = t < 1f ? 0 : r.I(3);
                    Add(f, K.Idle, t, t + d, px[f], pz[f], false, 3, v);
                    if (v == 1) Cue(t + 0.1f, "Snort", px[f], 2f, pz[f], 0.7f);
                    if (v == 2) Cue(t + 0.3f, null, px[f] + (f == 0 ? 1.4f : -1.4f), 0.1f, pz[f], 0f, 1);
                    t += d;
                }
            }
            Cue(0.05f, "Bell", 0f, 3f, -4f, 0.8f);
            Cue(BetsClose, "Bell", 0f, 3f, -4f, 1f);
            Cue(BetsClose + 0.45f, "Bell", 0f, 3f, -4f, 1f);
            // ---- the walk out ----
            for (int f = 0; f < 2; f++) Add(f, K.Walk, BetsClose + 0.6f, WalkOut, f == 0 ? -4.2f : 4.2f, 0f, true);
            Cue(WalkOut - 0.4f, "Bellow", -4.2f, 2.4f, 0f, 0.8f);

            // ---- the exchanges ----
            float T = WalkOut;
            for (int n = 0; ; n++)
            {
                bool final = T > 45.5f || n >= 6;
                int att = final ? win : (r.F() < 0.58f ? win : lose), def = 1 - att;
                bool horned = att == 0;
                // the move: Red charges, gores or locks horns; Blue swipes, spins or butts
                float roll = r.F();
                string move = horned ? (final || roll < 0.45f ? "charge" : roll < 0.72f ? "gore" : "lock") : (final ? (Math.Abs(px[att]) < 5.5f ? "spin" : "swipe") : roll < 0.45f ? "swipe" : roll < 0.68f ? "spin" : "butt");
                float want = move == "charge" ? r.R(8.4f, 9.4f) : r.R(7.3f, 8.1f);      // (their heads reach 3.6 m before their middles: head to head is about 7 m)
                // circling for position: the pair turns about its middle, which drifts towards the ring's middle
                {
                    float mx = (px[0] + px[1]) / 2f, mz = (pz[0] + pz[1]) / 2f;
                    double th = Math.Atan2(pz[1] - pz[0], px[1] - px[0]) + r.R(-0.55f, 0.55f);
                    th = Math.Max(-0.6, Math.Min(0.6, th));
                    float nx = mx * 0.45f + r.R(-1.6f, 1.6f), nz = mz * 0.45f + r.R(-0.7f, 0.7f);
                    float hx = (float)Math.Cos(th) * want / 2f, hz = (float)Math.Sin(th) * want / 2f;
                    for (int tries = 0; tries < 8; tries++)
                    {
                        float ax = nx - hx, az = nz - hz, bx = nx + hx, bz = nz + hz, ax2 = ax, az2 = az, bx2 = bx, bz2 = bz;
                        Clamp(ref ax2, ref az2); Clamp(ref bx2, ref bz2);
                        if (Math.Abs(ax2 - ax) + Math.Abs(az2 - az) + Math.Abs(bx2 - bx) + Math.Abs(bz2 - bz) < 0.01f) break;
                        nx *= 0.6f; nz *= 0.6f; if (tries > 4) { hx *= 0.9f; hz *= 0.9f; }
                    }
                    float dc = r.R(0.8f, 1.3f);
                    float ex0 = nx - hx, ez0 = nz - hz, ex1 = nx + hx, ez1 = nz + hz;
                    Clamp(ref ex0, ref ez0); Clamp(ref ex1, ref ez1);
                    Add(0, K.Strafe, T, T + dc, ex0, ez0, true);
                    Add(1, K.Strafe, T, T + dc, ex1, ez1, true);
                    T += dc;
                }
                float dx = px[def] - px[att], dz = pz[def] - pz[att], dist = (float)Math.Sqrt(dx * dx + dz * dz);
                float ux = dx / dist, uz = dz / dist, vx = -uz, vz = ux;
                float h = Heading(ux, uz);
                yaw[att] = h; yaw[def] = Heading(-ux, -uz);
                // the outcome: the winner lands more, and is never brought too low; the loser keeps something for the last blow
                float hitP = att == win ? 0.55f + Math.Max(0f, (hp[lose] - 50) / 120f) : 0.42f;
                float o = r.F();
                int outcome = final ? 0 : o < hitP ? 0 : o < hitP + 0.27f ? 1 : 2;      // 0 hit, 1 blocked, 2 dodged
                int baseDmg = move == "charge" ? 22 : move == "spin" ? 25 : move == "swipe" ? 19 : move == "gore" ? 16 : move == "lock" ? 13 : 10;
                int dmg = (int)Math.Round(baseDmg * (0.8f + 0.08f * b.form[att]) * r.R(0.85f, 1.15f));
                if (outcome == 1) dmg = Math.Max(2, dmg / 4);
                if (outcome == 2) dmg = 0;
                if (!final && att == win) dmg = Math.Min(dmg, hp[lose] - 18);
                if (!final && att == lose && hp[win] - dmg < 22) { outcome = outcome == 0 ? 1 : outcome; dmg = outcome == 1 ? Math.Min(3, Math.Max(0, hp[win] - 22)) : 0; }
                if (final) dmg = hp[lose];
                if (dmg < 0) dmg = 0;
                bool knock = outcome == 0 && !final && baseDmg >= 19 && r.F() < 0.3f;
                int side = r.Sign();
                float sc = 1.2f;      // FightClubPuzzle.FighterScale

                // where a blow lands (between them, at head height), and the defender thrown along (kx, kz)
                void Land(float t, float cx, float cz, float kx, float kz, float kb, string thud, bool heavy)
                {
                    float hx = cx, hz = cz, hy = 1.7f * sc;
                    if (outcome == 2) return;
                    HitAt(t, def, dmg, outcome == 1, hx, hy, hz);
                    Cue(t, outcome == 0 ? thud : "Clash", hx, hy, hz, outcome == 0 ? 1f : 0.8f, outcome == 0 ? 3 : 1, outcome == 0 ? 16 : 7);
                    if (outcome == 0 && thud != "Clash") Cue(t + 0.03f, "Clash", hx, hy, hz, 0.8f);
                    float tx = px[def] + kx * kb, tz = pz[def] + kz * kb, cx0 = tx, cz0 = tz;
                    Clamp(ref tx, ref tz);
                    bool fence = Math.Abs(cx0 - tx) + Math.Abs(cz0 - tz) > 0.4f;
                    if (final) { Add(def, K.KO, t, Home, tx, tz, false, 2, side); Cue(t + 0.45f, "Thud", tx, 0.5f, tz, 0.9f, 4); }
                    else if (outcome == 1) Add(def, K.Block, t, t + 0.55f, px[def] + kx * 0.7f, pz[def] + kz * 0.7f, false, 2, side);
                    else if (knock || heavy && r.F() < 0.25f) { Add(def, K.Down, t, t + 1.7f, tx, tz, false, 2, side); Cue(t + 0.4f, "Thud", tx, 0.5f, tz, 0.8f, 4); }
                    else Add(def, K.Stagger, t, t + 0.8f, tx, tz, false, 2, side);
                    if (fence) Cue(t + 0.35f, "Thud", tx + kx * 1.2f, 0.8f, tz + kz * 1.2f, 0.7f, 2);
                }
                void Dodge(float t, float kx, float kz, float far)
                {
                    float tx = px[def] + kx * far, tz = pz[def] + kz * far;
                    Clamp(ref tx, ref tz);
                    Add(def, K.Dodge, t - 0.22f, t + 0.25f, tx, tz, false, 0, side);
                    Cue(t - 0.2f, null, px[def], 0.1f, pz[def], 0f, 2);
                }

                if (move == "charge")
                {
                    Add(att, K.Windup, T, T + 0.65f, px[att] - ux * 1.0f, pz[att] - uz * 1.0f, true, 0);
                    Cue(T + 0.1f, "Snort", px[att], 2f, pz[att], 0.9f, 1);
                    float t1 = T + 0.65f;
                    float ix = px[def] - ux * 6.0f, iz = pz[def] - uz * 6.0f;
                    float run = (float)Math.Sqrt((ix - px[att]) * (ix - px[att]) + (iz - pz[att]) * (iz - pz[att]));
                    float ti = t1 + Math.Max(0.35f, Math.Min(0.8f, run / 7.5f));
                    Add(att, K.Charge, t1, ti, ix, iz, false, 1, 0f, h);
                    Cue(t1 + 0.1f, null, px[att], 0.1f, pz[att], 0f, 2);
                    if (outcome == 2)
                    {
                        Dodge(ti, vx * side, vz * side, 3.1f);
                        float sx = ix + ux * 2.4f, sz = iz + uz * 2.4f; Clamp(ref sx, ref sz);
                        Add(att, K.Skid, ti, ti + 0.7f, sx, sz, false, 2);
                        Cue(ti + 0.1f, null, sx, 0.1f, sz, 0f, 3);
                        T = ti + 0.8f;
                    }
                    else
                    {
                        Land(ti, ix + ux * 3.4f, iz + uz * 3.4f, ux, uz, r.R(2.2f, 3.0f), "Thud", true);
                        Add(att, K.Recoil, ti, ti + 0.55f, px[att] - ux * (outcome == 1 ? 1.0f : 0.4f), pz[att] - uz * (outcome == 1 ? 1.0f : 0.4f), true);
                        T = ti + (final ? 0.6f : 0.85f);
                    }
                }
                else if (move == "gore")
                {
                    float ax = px[def] - ux * 5.7f, az = pz[def] - uz * 5.7f;
                    Add(att, K.Walk, T, T + 0.7f, ax, az, true);
                    float ti = T + 0.7f + 0.27f;
                    Add(att, K.Gore, T + 0.7f, T + 1.3f, ax + ux * 0.35f, az + uz * 0.35f, true, 0, side);
                    if (outcome == 2) Dodge(ti, ux, uz, 2.0f);
                    else
                    {
                        float kx = ux + vx * side * 0.8f, kz = uz + vz * side * 0.8f, kl = (float)Math.Sqrt(kx * kx + kz * kz);
                        Land(ti, ax + ux * 3.7f, az + uz * 3.7f, kx / kl, kz / kl, 1.7f, "Thud", false);
                    }
                    T += 1.3f + 0.35f;
                }
                else if (move == "lock")
                {
                    float mx = (px[0] + px[1]) / 2f, mz = (pz[0] + pz[1]) / 2f;
                    Add(att, K.Walk, T, T + 0.7f, mx - ux * 3.2f, mz - uz * 3.2f, true);
                    Add(def, K.Walk, T, T + 0.7f, mx + ux * 3.2f, mz + uz * 3.2f, true);
                    Cue(T + 0.7f, "Clash", mx, 1.6f * sc, mz, 1f, 1, 8);
                    float tl = T + 0.7f, te = tl + r.R(1.2f, 1.6f);
                    Seg la = Add(att, K.Lock, tl, te, px[att], pz[att], true); la.ox = ux * 0.32f; la.oz = uz * 0.32f;
                    Seg ld = Add(def, K.Lock, tl, te, px[def], pz[def], true); ld.ox = ux * 0.32f; ld.oz = uz * 0.32f;
                    if (outcome == 0)
                    {
                        Land(te, mx, mz, ux, uz, 2.4f, "Thud", false);
                        Add(att, K.Walk, te, te + 0.6f, px[att] + ux * 0.9f, pz[att] + uz * 0.9f, true);
                    }
                    else
                    {
                        if (outcome == 1) { outcome = 1; Land(te, mx, mz, ux, uz, 0.9f, "Clash", false); }
                        else { Add(def, K.Recoil, te, te + 0.6f, px[def] + ux * 1.0f, pz[def] + uz * 1.0f, true); }
                        Add(att, K.Recoil, te, te + 0.6f, px[att] - ux * 1.0f, pz[att] - uz * 1.0f, true);
                    }
                    T = te + 0.8f;
                }
                else if (move == "swipe")
                {
                    float ax = px[def] - ux * 5.8f, az = pz[def] - uz * 5.8f;
                    Add(att, K.Walk, T, T + 0.6f, ax, az, true);
                    float turned = h + side * 135f;
                    Add(att, K.Windup, T + 0.6f, T + 1.1f, ax, az, false, 0, side, turned);
                    float ti = T + 1.1f + 0.22f;
                    Add(att, K.Swipe, T + 1.1f, T + 1.55f, ax, az, false, 0, side);
                    Cue(ti - 0.12f, "Whoosh", ax + ux * 3f, 1.2f, az + uz * 3f, 0.9f);
                    if (outcome == 2) Dodge(ti, ux, uz, 1.8f);
                    else Land(ti, px[def] - ux * 2.4f, pz[def] - uz * 2.4f, vx * -side, vz * -side, 2.0f, "Thud", true);
                    Add(att, K.Walk, T + 1.55f, T + 2.05f, ax, az, false, 0, 0f, h);
                    T += 2.15f;
                }
                else if (move == "spin")
                {
                    float ax = px[def] - ux * 5.9f, az = pz[def] - uz * 5.9f;
                    Add(att, K.Walk, T, T + 0.6f, ax, az, true);
                    Add(att, K.Spin, T + 0.6f, T + 1.6f, ax, az, false, 0, side, h + side * 360f);
                    float ti = T + 1.1f;
                    Cue(ti - 0.15f, "Whoosh", ax, 1.2f, az, 1f);
                    if (outcome == 2) Dodge(ti, ux, uz, 1.9f);
                    else Land(ti, px[def] - ux * 2.4f, pz[def] - uz * 2.4f, ux * 0.7f + vx * side * 0.7f, uz * 0.7f + vz * side * 0.7f, 2.6f, "Thud", true);
                    yaw[att] = h;
                    T += 1.75f;
                }
                else      // butt
                {
                    float ax = px[def] - ux * 6.6f, az = pz[def] - uz * 6.6f;
                    Add(att, K.Walk, T, T + 0.6f, ax, az, true);
                    float ti = T + 0.6f + 0.3f;
                    Add(att, K.Butt, T + 0.6f, T + 1.1f, ax + ux * 0.8f, az + uz * 0.8f, true, 0);
                    if (outcome == 2) Dodge(ti, ux, uz, 1.5f);
                    else Land(ti, ax + ux * 4.0f, az + uz * 4.0f, ux, uz, 1.3f, "Clash", false);
                    Add(att, K.Recoil, T + 1.1f, T + 1.5f, px[att] - ux * 0.6f, pz[att] - uz * 0.6f, true);
                    T += 1.6f;
                }
                if (final)
                {
                    b.ko = b.hits.Count > 0 ? b.hits[b.hits.Count - 1].t : T;
                    Add(win, K.Victory, Math.Max(end[win], b.ko + 0.7f), Home, px[win], pz[win], false);
                    Cue(b.ko + 0.85f, "Bellow", px[win], 2.6f, pz[win], 1f);
                    Cue(b.ko + 1.3f, "Bell", 0f, 3f, -4f, 1f);
                    Cue(b.ko + 1.75f, "Bell", 0f, 3f, -4f, 1f);
                    Cue(b.ko + 2.2f, "Bell", 0f, 3f, -4f, 1f);
                    break;
                }
                T = Math.Max(T, Math.Max(end[0], end[1])) + r.R(0.1f, 0.35f);
            }

            // ---- the loser's earlier hits scaled so that the last blow takes about the last 20 to 40 (a last blow of 57, the
            // winner having landed little before it, looked like a fluke) ----
            {
                Hit last = b.hits[b.hits.Count - 1];
                int sum = 0;
                for (int i = 0; i < b.hits.Count - 1; i++) if (b.hits[i].target == lose) sum += b.hits[i].dmg;
                if (sum > 0 && 100 - sum > 40)
                {
                    float k = r.R(60f, 78f) / sum;
                    int tot = 0;
                    for (int i = 0; i < b.hits.Count - 1; i++)
                    {
                        Hit h = b.hits[i];
                        if (h.target != lose) continue;
                        h.dmg = Math.Max(1, Math.Min(h.blocked ? 8 : 40, (int)Math.Round(h.dmg * k)));
                        tot += h.dmg;
                    }
                    if (tot > 82) tot = 82;
                    last.dmg = 100 - tot;
                    if (tot == 82) { int over = 0; for (int i = 0; i < b.hits.Count - 1; i++) if (b.hits[i].target == lose) over += b.hits[i].dmg; last.dmg = Math.Max(18, 100 - over); }
                }
            }

            // ---- home again: the loser gets up, both walk back to their corners and turn to face each other ----
            Add(lose, K.GetUp, Home, Home + 0.9f, px[lose], pz[lose], false, 0, b.track[lose][b.track[lose].Count - 1].a);
            for (int f = 0; f < 2; f++)
            {
                float start = f == lose ? Home + 0.9f : Home + 0.2f;
                float cx = f == 0 ? -CornerX : CornerX;
                float go = Heading(cx - px[f], 0f - pz[f]);
                Add(f, K.Walk, start, start + 0.5f, px[f], pz[f], false, 0, 0f, go);
                Add(f, K.Walk, start + 0.5f, 59.1f, cx, 0f, false, 0, 0f, go);
                Add(f, K.Walk, 59.1f, 59.9f, cx, 0f, false, 0, 0f, f == 0 ? 90f : -90f);
                Add(f, K.Idle, 59.9f, 60.01f, cx, 0f, false, 3);
            }
            return b;
        }

        // ================= a fighter at a moment =================
        struct Pose { public float x, z, yaw, nod, hyaw, tyaw, tpitch, legAmp, legHz, paw, roll, rear, lift; }
        static float Smooth(float t) { t = t < 0f ? 0f : t > 1f ? 1f : t; return t * t * (3f - 2f * t); }
        static float Ramp(float u, float a, float b) => Smooth((u - a) / (b - a));
        static float Bump(float u, float a, float m, float b) => u < m ? Ramp(u, a, m) : 1f - Ramp(u, m, b);
        static float LerpAngle(float a, float b, float t) { float d = (b - a) % 360f; if (d > 180f) d -= 360f; if (d < -180f) d += 360f; return a + d * t; }
        static float Ease(int ease, float u) => ease == 1 ? u * u : ease == 2 ? 1f - (1f - u) * (1f - u) : ease == 3 ? u : Smooth(u);

        static int Find(List<Seg> track, float t)
        {
            int lo = 0, hi = track.Count - 1;
            while (lo < hi) { int mid = (lo + hi + 1) / 2; if (track[mid].t0 <= t) lo = mid; else hi = mid - 1; }
            return lo;
        }
        static void Place(Seg s, float t, out float x, out float z)
        {
            float u = s.t1 > s.t0 ? (t - s.t0) / (s.t1 - s.t0) : 1f;
            u = u < 0f ? 0f : u > 1f ? 1f : u;
            float e = Ease(s.ease, u);
            x = s.x0 + (s.x1 - s.x0) * e; z = s.z0 + (s.z1 - s.z0) * e;
            if (s.k == K.Lock) { float w = (float)Math.Sin((t - s.t0) * 2.0 * Math.PI * 1.25) * Smooth(u * 4f) * (1f - Ramp(u, 0.85f, 1f)); x += s.ox * w; z += s.oz * w; }
        }
        static Pose Shape(Seg s, float t, int f)
        {
            var p = new Pose();
            float u = s.t1 > s.t0 ? (t - s.t0) / (s.t1 - s.t0) : 1f; u = u < 0f ? 0f : u > 1f ? 1f : u;
            float sec = t - s.t0, side = s.a;
            p.nod = 6f * (float)Math.Sin(t * 1.7 + f * 2.1); p.tyaw = 12f * (float)Math.Sin(t * 1.3 + f);
            bool moving = Math.Abs(s.x1 - s.x0) + Math.Abs(s.z1 - s.z0) > 0.05f;
            switch (s.k)
            {
                case K.Idle:
                    if (side == 1f) p.nod += -18f * Bump(sec, 0.05f, 0.25f, 0.6f) + 8f * Bump(sec, 0.4f, 0.65f, 1.0f);      // a snort
                    if (side == 2f) p.paw = sec < 1.8f ? 1f : 0f;                                                        // pawing the sand
                    break;
                case K.Walk: p.legAmp = moving ? 22f : 10f; p.legHz = 1.9f; p.nod = 10f + 4f * (float)Math.Sin(t * 7.0); break;
                case K.Strafe: p.legAmp = moving ? 18f : 0f; p.legHz = 1.7f; p.nod = 16f + 4f * (float)Math.Sin(t * 2.3 + f); p.tyaw = 9f * (float)Math.Sin(t * 2.6 + f); break;
                case K.Windup:
                    p.nod = 28f; p.tyaw = f == 1 ? -side * 45f * Ramp(u, 0f, 0.7f) : 22f * (float)Math.Sin(t * 9.0);
                    p.paw = f == 0 ? 1f : 0f; p.legAmp = f == 1 ? 14f : 0f; p.legHz = 2f; p.rear = f == 0 ? 3f : 0f; break;
                case K.Charge: p.legAmp = 34f; p.legHz = 3.4f; p.nod = 32f; p.rear = 5f; p.tyaw = 0f; break;
                case K.Skid: p.legAmp = 10f * (1f - u); p.legHz = 3f; p.nod = 12f * (1f - u); p.rear = -7f * Bump(u, 0f, 0.3f, 1f); break;
                case K.Gore:
                    p.nod = 30f - 58f * Ramp(u, 0.25f, 0.48f) + 40f * Ramp(u, 0.6f, 1f); p.hyaw = side * 30f * Bump(u, 0.3f, 0.5f, 0.95f); p.rear = -7f * Bump(u, 0.3f, 0.5f, 0.9f); break;
                case K.Swipe:
                    p.tyaw = -side * 50f + side * 110f * Ramp(u, 0.2f, 0.55f) - side * 60f * Ramp(u, 0.7f, 1f); p.tpitch = 10f; p.roll = side * 6f * Bump(u, 0.2f, 0.5f, 0.9f); p.nod = 14f; break;
                case K.Spin: p.tyaw = -side * 24f; p.tpitch = -6f; p.legAmp = 26f; p.legHz = 3f; p.nod = 12f; break;
                case K.Butt: p.nod = 26f - 32f * Ramp(u, 0.35f, 0.6f) + 20f * Ramp(u, 0.7f, 1f); p.rear = 5f * Bump(u, 0.3f, 0.6f, 0.9f); p.legAmp = 16f * (1f - u); p.legHz = 3f; break;
                case K.Lock: p.nod = 27f; p.legAmp = 12f; p.legHz = 1.25f; p.rear = 2f; p.tyaw = 18f * (float)Math.Sin(t * 5.0 + f); break;
                case K.Stagger:
                    p.roll = side * 16f * (float)Math.Sin(u * Math.PI * 2.0) * (1f - u); p.nod = -20f + 30f * u; p.legAmp = 22f * (1f - u); p.legHz = 3.2f;
                    p.rear = -9f * Bump(u, 0f, 0.15f, 0.6f); break;
                case K.Down:
                    p.roll = side * 72f * (Ramp(u, 0f, 0.18f) - Ramp(u, 0.62f, 0.95f)); p.lift = Math.Abs(p.roll) / 72f * 0.95f;
                    p.legAmp = Math.Abs(p.roll) > 40f ? 18f : 8f; p.legHz = 4f; p.nod = 10f; break;
                case K.Block: p.nod = 34f; p.roll = side * 5f; p.rear = 3f; p.lift = -0.04f; break;
                case K.Dodge: p.legAmp = 30f; p.legHz = 4f; p.lift = 0.32f * (float)Math.Sin(u * Math.PI); p.roll = side * 9f * (float)Math.Sin(u * Math.PI); p.nod = 8f; break;
                case K.Recoil: p.nod = -10f + 25f * u; p.rear = -5f * (1f - u); p.legAmp = 14f * (1f - u); p.legHz = 2.4f; break;
                case K.KO:
                    p.roll = side * 86f * Ramp(sec, 0f, 0.55f); p.lift = Math.Abs(p.roll) / 86f * 1.0f;
                    p.legAmp = 16f * (float)Math.Exp(-sec / 1.6f); p.legHz = 3f; p.nod = 22f * Ramp(sec, 0.2f, 0.8f); p.tyaw = 0f; break;
                case K.Victory:
                    p.rear = -16f * Ramp(sec, 0f, 0.5f) * (1f - Ramp(u, 0.8f, 1f)) - 3f * (float)Math.Sin(t * 6.0); p.nod = -24f * Ramp(sec, 0f, 0.6f) * (1f - Ramp(u, 0.8f, 1f));
                    p.tyaw = 30f * (float)Math.Sin(t * 8.0); break;
                case K.GetUp: p.roll = side * 86f * (1f - Ramp(u, 0f, 0.8f)); p.lift = Math.Abs(p.roll) / 86f * 1.0f; p.legAmp = 15f; p.legHz = 3f; break;
            }
            return p;
        }
        // a fighter's whole pose at t, blending in from the segment before over its first 0.18 s
        static Pose PoseAt(Bout b, int f, float t, out bool eyes)
        {
            List<Seg> tr = b.track[f];
            int i = Find(tr, t);
            Seg s = tr[i];
            Pose p = Shape(s, t, f);
            Place(s, t, out p.x, out p.z);
            eyes = t >= BetsClose && t < b.ko + 1.5f && !(f != b.winner && t >= b.ko);
            if (i > 0 && t - s.t0 < 0.18f)
            {
                Seg q = tr[i - 1];
                Pose o = Shape(q, q.t1, f);
                float w = Smooth((t - s.t0) / 0.18f);
                p.nod = o.nod + (p.nod - o.nod) * w; p.hyaw = o.hyaw + (p.hyaw - o.hyaw) * w; p.tyaw = o.tyaw + (p.tyaw - o.tyaw) * w; p.tpitch = o.tpitch + (p.tpitch - o.tpitch) * w;
                p.roll = o.roll + (p.roll - o.roll) * w; p.rear = o.rear + (p.rear - o.rear) * w; p.lift = o.lift + (p.lift - o.lift) * w; p.legAmp = o.legAmp + (p.legAmp - o.legAmp) * w;
            }
            return p;
        }
        static float YawAt(Bout b, int f, float t, float ox, float oz, float x, float z)
        {
            Seg s = b.track[f][Find(b.track[f], t)];
            if (s.face) return Heading(ox - x, oz - z);
            float u = s.t1 > s.t0 ? (t - s.t0) / (s.t1 - s.t0) : 1f; u = u < 0f ? 0f : u > 1f ? 1f : u;
            return s.k == K.Spin ? s.y0 + (s.y1 - s.y0) * Smooth(u) : LerpAngle(s.y0, s.y1, Smooth(u));
        }
        static int Life(Bout b, int f, float t)
        {
            if (t < BetsClose || t >= Home + 1.5f) return 100;
            int hp = 100;
            foreach (Hit h in b.hits) if (h.target == f && h.t <= t) hp -= h.dmg;
            return Math.Max(0, hp);
        }

        // ================= the pack =================
        Transform club, store;
        readonly Transform[] fighter = new Transform[2];
        readonly Transform[][] parts = new Transform[2][];
        // (since 2026-12-10 the fighters are skinned bodies moved by QuadRig: CreatureRig.cs; parts are left for packs
        // built before that)
        readonly QuadRig[] rigs = new QuadRig[2];
        readonly float[] lastX = new float[2], lastZ = new float[2], lastYaw = new float[2];
        readonly GameObject[] eyes = new GameObject[2];
        readonly Transform[] bar = new Transform[2], barFill = new Transform[2], barTrail = new Transform[2];
        readonly Transform[] boardFill = new Transform[2], boardTrail = new Transform[2];
        readonly Transform[] betBox = new Transform[2], tray = new Transform[2], buttonOn = new Transform[2];
        readonly GameObject[] buttonOff = new GameObject[2], ring = new GameObject[2], winLamp = new GameObject[2];
        readonly GameObject[][] pips = new GameObject[2][], form = new GameObject[2][];
        readonly Transform[][] numberSlot = new Transform[2][];
        readonly GameObject[] streak = new GameObject[3], clock = new GameObject[12];
        GameObject lampOpen, lampFight;
        readonly GameObject[] digit = new GameObject[10], hitDigit = new GameObject[10];
        GameObject sparkProto, dustProto;
        float nextLook;
        static readonly string[] Teams = { "Red", "Blue" };

        static GameObject Child(Transform t, string name) { Transform c = t.Find(name); return c != null ? c.gameObject : null; }

        bool FindPack()
        {
            GameObject root = WalkRuntime.Find("FightClub");
            if (root == null) { State = "no FightClub pack loaded"; return false; }
            club = root.transform;
            store = club.Find("Fight Store");
            if (store == null) { State = "the FightClub pack lacks its store"; club = null; return false; }
            string[] names = { "Body", "Head", "Tail", "Leg FL", "Leg FR", "Leg BL", "Leg BR" };
            for (int k = 0; k < 2; k++)
            {
                string tm = Teams[k];
                fighter[k] = club.Find("Fighter " + tm);
                if (fighter[k] == null) { State = "the FightClub pack lacks its fighters"; club = null; return false; }
                parts[k] = new Transform[names.Length];
                for (int i = 0; i < names.Length; i++) parts[k][i] = fighter[k].Find(names[i]);
                rigs[k] = QuadRig.Find(fighter[k]);
                eyes[k] = rigs[k] != null && rigs[k].Skull != null ? Child(rigs[k].Skull, "Angry Eyes") : Child(fighter[k], "Head/Angry Eyes");
                Transform proto = store.Find("Fight Bar " + tm);
                if (proto != null)
                {
                    GameObject copy = UnityEngine.Object.Instantiate((UnityEngine.Object)proto.gameObject).Cast<GameObject>();
                    copy.transform.SetParent(club, false); copy.name = "Fight Bar " + tm + " (shown)"; copy.SetActive(false);
                    bar[k] = copy.transform; barFill[k] = copy.transform.Find("Fill"); barTrail[k] = copy.transform.Find("Trail");
                }
                boardFill[k] = club.Find("Board Fill " + tm); boardTrail[k] = club.Find("Board Trail " + tm);
                betBox[k] = club.Find("Fight Bet " + tm); tray[k] = club.Find("Prize Tray " + tm);
                buttonOn[k] = club.Find("Bet Button " + tm + " On"); buttonOff[k] = Child(club, "Bet Button " + tm + " Off");
                ring[k] = Child(club, "Your Bet " + tm); winLamp[k] = Child(club, "Win Lamp " + tm);
                pips[k] = new GameObject[4]; for (int i = 0; i < 4; i++) pips[k][i] = Child(club, "Bet Pip " + tm + " " + (i + 1));
                form[k] = new GameObject[5]; for (int i = 0; i < 5; i++) form[k][i] = Child(club, "Form " + tm + " " + (i + 1));
                numberSlot[k] = new Transform[3]; for (int i = 0; i < 3; i++) numberSlot[k][i] = club.Find("Board Number " + tm + " " + (i + 1));
            }
            for (int i = 0; i < 3; i++) streak[i] = Child(club, "Streak Lamp " + (i + 1));
            for (int i = 0; i < 12; i++) clock[i] = Child(club, "Clock Lamp " + (i + 1));
            lampOpen = Child(club, "Fight Lamp Open"); lampFight = Child(club, "Fight Lamp Fight");
            for (int d = 0; d < 10; d++) { digit[d] = Child(store, "Digit " + d); hitDigit[d] = Child(store, "Hit Digit " + d); }
            sparkProto = Child(store, "Fight Spark"); dustProto = Child(store, "Fight Dust");
            foreach (DigitView v in views) v.Drop();
            views.Clear(); flying.Clear(); boardViews = null; numberViews = null;
            FindPrizes();
            lastP = -1f; lastMinute = long.MinValue;
            Plugin.L.LogInfo("Winter Walk: fight club found: " + tools.Count + " tools and " + trophies.Count + " trophies to win");
            return true;
        }

        // ---- digits: a copy of the right digit's model, swapped when the digit changes ----
        sealed class DigitView
        {
            public GameObject go; public int d = -1; public bool hit;
            public void Drop() { if (go != null) UnityEngine.Object.Destroy(go); go = null; d = -1; }
        }
        readonly List<DigitView> views = new List<DigitView>();
        DigitView[][] boardViews;          // [team][slot]
        DigitView[][] numberViews;         // the numbers that jump off hits: [slot][digit]
        void SetDigit(DigitView v, int d, Vector3 at, Quaternion turn, float scale)
        {
            if (d < 0) { if (v.go != null && v.go.activeSelf) v.go.SetActive(false); return; }
            if (v.d != d || v.go == null)
            {
                v.Drop();
                GameObject proto = v.hit ? hitDigit[d] : digit[d];
                if (proto == null) return;
                v.go = UnityEngine.Object.Instantiate((UnityEngine.Object)proto).Cast<GameObject>();
                v.go.transform.SetParent(club, false); v.d = d;
            }
            if (!v.go.activeSelf) v.go.SetActive(true);
            v.go.transform.position = at; v.go.transform.rotation = turn; v.go.transform.localScale = new Vector3(scale, scale, scale);
        }
        DigitView NewView(bool hit) { var v = new DigitView { hit = hit }; views.Add(v); return v; }

        // ---- sparks and sand ----
        sealed class Bit { public GameObject go; public Vector3 at, v; public float age, life, size; public bool dust; }
        readonly List<Bit> flying = new List<Bit>();
        readonly Queue<Bit> spare = new Queue<Bit>();
        void Throw(bool dust, Vector3 at, Vector3 v, float life, float size)
        {
            Bit bit = spare.Count > 0 ? spare.Dequeue() : null;
            if (bit != null && (bit.go == null || bit.dust != dust)) { if (bit.go != null) UnityEngine.Object.Destroy(bit.go); bit = null; }
            if (bit == null)
            {
                if (flying.Count > 90) return;
                GameObject proto = dust ? dustProto : sparkProto;
                if (proto == null) return;
                bit = new Bit { dust = dust, go = UnityEngine.Object.Instantiate((UnityEngine.Object)proto).Cast<GameObject>() };
                bit.go.transform.SetParent(club, false);
            }
            bit.at = at; bit.v = v; bit.age = 0f; bit.life = life; bit.size = size;
            bit.go.SetActive(true);
            flying.Add(bit);
        }
        void Fly(float dt)
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                Bit b = flying[i];
                b.age += dt;
                if (b.age >= b.life || b.go == null) { if (b.go != null) b.go.SetActive(false); flying.RemoveAt(i); spare.Enqueue(b); continue; }
                float k = b.age / b.life;
                if (b.dust) { b.v *= (float)Math.Exp(-2.5 * dt); b.v.y += 0.3f * dt; }
                else { b.v.y -= 9.8f * dt; b.v *= (float)Math.Exp(-0.8 * dt); }
                b.at += b.v * dt;
                float s = b.dust ? b.size * (0.8f + 1.6f * k) * (1f - Smooth((k - 0.7f) / 0.3f)) : b.size * (1f - k);
                b.go.transform.position = b.at;
                b.go.transform.localScale = new Vector3(s, s, s);
            }
        }
        void Burst(Vector3 at, int sparks, int dust, uint seed)
        {
            var r = new Rng(seed);
            for (int i = 0; i < sparks; i++)
                Throw(false, at, new Vector3(r.R(-4f, 4f), r.R(1.5f, 6f), r.R(-4f, 4f)), r.R(0.35f, 0.75f), r.R(0.6f, 1.3f));
            for (int i = 0; i < dust; i++)
            {
                Vector3 foot = new Vector3(at.x + r.R(-0.8f, 0.8f), club.position.y + 0.15f, at.z + r.R(-0.8f, 0.8f));
                Throw(true, foot, new Vector3(r.R(-1.2f, 1.2f), r.R(0.3f, 1.0f), r.R(-1.2f, 1.2f)), r.R(0.8f, 1.3f), r.R(0.9f, 1.4f));
            }
        }

        // ---- sounds: copies of the pack's sources at the level the game's sliders give ----
        float gain = 1f, nextGain, nextMeter;
        readonly List<AudioSource> sounding = new List<AudioSource>();
        Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float> meterBuffer;
        // each sound's own share, from the meter on 2026-12-10 (the hall's ambience is -47 to -50 dB; listener 6 m from the ring):
        // before these the bellow was -16 dB, the whoosh -21, a hit's thud -15, the bell -31, the clash -46; after, -27 to -32
        public static float BellLevel = 0.55f, ThudLevel = 0.2f, ClashLevel = 1f, WhooshLevel = 0.14f, BellowLevel = 0.17f, SnortLevel = 0.15f, ChimeLevel = 0.55f, FanfareLevel = 0.7f;
        void Sound(string name, Vector3 at, float level, float pitch = 1f)
        {
            try
            {
                if (store == null || level <= 0f) return;
                Transform proto = store.Find("Fight Sound " + name);
                if (proto == null) return;
                float now = Time.realtimeSinceStartup;
                if (now >= nextGain) { nextGain = now + 1f; AudioSource s0 = proto.GetComponent<AudioSource>(); gain = s0 != null ? Mathf.Clamp01(s0.volume) : 1f; }
                GameObject copy = UnityEngine.Object.Instantiate((UnityEngine.Object)proto.gameObject).Cast<GameObject>();
                copy.name = "Fight Voice " + name; copy.SetActive(true);
                copy.transform.position = at;
                AudioSource source = copy.GetComponent<AudioSource>();
                if (source == null) { UnityEngine.Object.Destroy(copy); return; }
                float own = name == "Bell" ? BellLevel : name == "Thud" ? ThudLevel : name == "Clash" ? ClashLevel : name == "Whoosh" ? WhooshLevel : name == "Bellow" ? BellowLevel
                    : name == "Snort" ? SnortLevel : name == "Chime" ? ChimeLevel : FanfareLevel;
                source.playOnAwake = false; source.loop = false; source.pitch = pitch;
                source.volume = Mathf.Clamp01(level * own * gain * SoundVolume);
                source.Play();
                if (TestMeter) { sounding.Add(source); if (sounding.Count > 24) sounding.RemoveAt(0); }
                UnityEngine.Object.Destroy(copy, (source.clip != null ? source.clip.length : 2f) / Mathf.Max(0.3f, pitch) + 0.3f);
            }
            catch (Exception) { }
        }
        static double DbOf(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float> s)
        {
            double sum = 0; int n = s.Length;
            for (int i = 0; i < n; i++) { float v = s[i]; sum += v * v; }
            double rms = Math.Sqrt(sum / Math.Max(1, n));
            return rms < 1e-6 ? -99.0 : 20.0 * Math.Log10(rms);
        }
        void Meters()
        {
            if (!TestMeter || Time.unscaledTime < nextMeter) return;
            nextMeter = Time.unscaledTime + 0.1f;
            try
            {
                if (meterBuffer == null) meterBuffer = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float>(1024);
                var sb = new StringBuilder();
                for (int i = sounding.Count - 1; i >= 0; i--)
                {
                    AudioSource a = sounding[i];
                    if (a == null) { sounding.RemoveAt(i); continue; }
                    if (!a.isPlaying) continue;
                    a.GetOutputData(meterBuffer, 0);
                    sb.Append(a.gameObject.name.Replace("Fight Voice ", "")).Append(' ').Append(DbOf(meterBuffer).ToString("0.0")).Append(" dB; ");
                }
                AudioListener.GetOutputData(meterBuffer, 0);
                double mix = DbOf(meterBuffer);
                if (mix > PeakDb) PeakDb = (float)mix;
                sb.Append("listener ").Append(mix.ToString("0.0")).Append(" dB");
                Meter = sb.ToString();
            }
            catch (Exception) { TestMeter = false; Meter = "the meter failed"; }
        }

        // ================= the host's word =================
        sealed class Word
        {
            public long minute = long.MinValue;
            public readonly List<uint> red = new List<uint>(), blue = new List<uint>();
            public readonly Dictionary<uint, int> streak = new Dictionary<uint, int>();
            public readonly List<KeyValuePair<uint, char>> awards = new List<KeyValuePair<uint, char>>();      // t a tool, T a trophy, G the gourd
            public bool won;
        }
        static string Encode(Word w)
        {
            var sb = new StringBuilder("C1|");
            sb.Append(w.minute).Append('|');
            for (int i = 0; i < w.red.Count; i++) { if (i > 0) sb.Append(','); sb.Append(w.red[i]); }
            sb.Append('|');
            for (int i = 0; i < w.blue.Count; i++) { if (i > 0) sb.Append(','); sb.Append(w.blue[i]); }
            sb.Append('|');
            bool first = true;
            var keys = new List<uint>(w.streak.Keys); keys.Sort();
            foreach (uint id in keys) { if (!first) sb.Append(','); first = false; sb.Append(id).Append(':').Append(w.streak[id]); }
            sb.Append('|');
            for (int i = 0; i < w.awards.Count; i++) { if (i > 0) sb.Append(','); sb.Append(w.awards[i].Key).Append(':').Append(w.awards[i].Value); }
            sb.Append('|').Append(w.won ? '1' : '0');
            return sb.ToString();
        }
        static bool Decode(string text, Word w)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string[] f = text.Split('|');
            if (f.Length != 7 || f[0] != "C1") return false;
            if (!long.TryParse(f[1], out long m)) return false;
            w.minute = m; w.red.Clear(); w.blue.Clear(); w.streak.Clear(); w.awards.Clear();
            foreach (string s in f[2].Split(',')) if (uint.TryParse(s, out uint id)) w.red.Add(id);
            foreach (string s in f[3].Split(',')) if (uint.TryParse(s, out uint id)) w.blue.Add(id);
            foreach (string s in f[4].Split(','))
            {
                int c = s.IndexOf(':');
                if (c > 0 && uint.TryParse(s.Substring(0, c), out uint id) && int.TryParse(s.Substring(c + 1), out int n)) w.streak[id] = n;
            }
            foreach (string s in f[5].Split(','))
            {
                int c = s.IndexOf(':');
                if (c > 0 && c + 1 < s.Length && uint.TryParse(s.Substring(0, c), out uint id)) w.awards.Add(new KeyValuePair<uint, char>(id, s[c + 1]));
            }
            w.won = f[6] == "1";
            return true;
        }

        // ---- the link, by reflection (FightClubControl is in another assembly) ----
        static FieldInfo lnkState, lnkVersion, lnkAsks; static MethodInfo lnkPublish, lnkAsk, lnkAward, lnkWon;
        static bool Bind()
        {
            if (lnkAsk != null) return true;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = asm.GetType("FightClubControl"); } catch (Exception) { continue; }
                if (t == null) continue;
                lnkState = t.GetField("State"); lnkVersion = t.GetField("Version"); lnkAsks = t.GetField("Asks");
                lnkPublish = t.GetMethod("Publish"); lnkAsk = t.GetMethod("Ask"); lnkAward = t.GetMethod("Award"); lnkWon = t.GetMethod("Won");
                return lnkAsk != null;
            }
            return false;
        }
        static bool IsHost { get { try { return Mirror.NetworkServer.active; } catch (Exception) { return false; } } }
        static uint NetId(PlayerCharacter pc) { try { return pc.netId; } catch (Exception) { return 0; } }
        static PlayerCharacter PlayerById(uint id)
        {
            try
            {
                var all = PlayerCharacter.allPlayerCharacters;
                for (int i = 0; all != null && i < all.Count; i++) { PlayerCharacter pc = all[i]; if (pc != null && pc.netId == id) return pc; }
            }
            catch (Exception) { }
            return null;
        }
        static PlayerCharacter Me()
        {
            try
            {
                var all = PlayerCharacter.allPlayerCharacters;
                for (int i = 0; all != null && i < all.Count; i++) { PlayerCharacter pc = all[i]; if (pc != null && pc.isLocalPlayer) return pc; }
            }
            catch (Exception) { }
            return null;
        }

        // host
        readonly Word mine = new Word();          // what the host has decided
        readonly Word heard = new Word();         // what this PC last heard (the host: its own)
        int heardVersion = -1;
        long rewarded = long.MinValue;
        sealed class Gift { public BigPuzzleSDK.PuzzleItem item; public BigPuzzleSDK.PuzzleVanillaItem vitem; public Prop prop; public Vector3 home; }
        readonly List<Gift> tools = new List<Gift>(), trophies = new List<Gift>();
        void FindPrizes()
        {
            tools.Clear(); trophies.Clear();
            foreach (BigPuzzleSDK.PuzzleItem item in FindObjectsOfType<BigPuzzleSDK.PuzzleItem>())
            {
                if (item == null || !item.gameObject.name.StartsWith("Fight Trophy", StringComparison.Ordinal)) continue;
                Prop prop = DiscGolf.PropOf(item);
                if (prop != null && prop.rb != null) trophies.Add(new Gift { item = item, prop = prop, home = prop.rb.position });
            }
            foreach (BigPuzzleSDK.PuzzleVanillaItem item in FindObjectsOfType<BigPuzzleSDK.PuzzleVanillaItem>())
            {
                if (item == null || !item.gameObject.name.StartsWith("Fight Club Gear", StringComparison.Ordinal)) continue;
                Prop prop = DiscGolf.PropOf(item);
                if (prop != null && prop.rb != null) tools.Add(new Gift { vitem = item, prop = prop, home = prop.rb.position });
            }
        }
        static bool Free(Gift p)
        {
            if (p.prop == null || p.prop.rb == null) return false;
            bool held = false;
            try { held = p.prop._collidersAreHeld || p.prop._isInInventory; } catch (Exception) { }
            return !held && (p.prop.rb.position - p.home).sqrMagnitude < 1.5f * 1.5f;
        }
        bool Give(List<Gift> from, Vector3 to, uint seed)
        {
            var free = new List<Gift>();
            foreach (Gift p in from) if (Free(p)) free.Add(p);
            if (free.Count == 0) return false;
            Gift pick = free[(int)(seed % (uint)free.Count)];
            if (pick.item != null) pick.item.SendTo(to); else pick.vitem.SendTo(to);
            return true;
        }
        Vector3 PrizeSpot(uint id, int side, int n)
        {
            PlayerCharacter pc = PlayerById(id);
            if (pc != null)
            {
                Vector3 at = pc.transform.position;
                if ((at - club.position).sqrMagnitude < NearPrize * NearPrize && Math.Abs(at.y - club.position.y) < 6f)
                {
                    // (beside them and a little behind: in front of them was the podium they had just pressed)
                    Vector3 fw = pc.transform.forward; fw.y = 0f;
                    if (fw.sqrMagnitude < 0.01f) fw = Vector3.forward;
                    fw = fw.normalized;
                    var right = new Vector3(fw.z, 0f, -fw.x);
                    return at + right * (n % 2 == 0 ? 0.75f : -0.75f) - fw * 0.35f + Vector3.up * 0.3f;
                }
            }
            Transform t = tray[side];
            float a = n * 2.4f;
            return (t != null ? t.position : club.position) + new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)) * 0.3f + Vector3.up * 0.2f;
        }
        // host: hand out what the minute won ('kind' -1: as the streak says; 0 a tool, 1 a trophy, 2 the gourd)
        char Reward(uint id, int side, int n, int kind, uint seed)
        {
            int s = 0; mine.streak.TryGetValue(id, out s);
            if (kind < 0) { s++; kind = s >= 3 ? 2 : 0; }
            char got = 't';
            if (kind == 2)
            {
                s = 0;
                bool gourd = false;
                try { gourd = lnkAward != null && (bool)lnkAward.Invoke(null, null); } catch (Exception) { }
                if (gourd) got = 'G';
                else { kind = 1; }
            }
            Vector3 to = PrizeSpot(id, side, n);
            if (kind == 1) got = Give(trophies, to, seed) ? 'T' : (Give(tools, to, seed) ? 't' : '-');
            else if (kind == 0) got = Give(tools, to, seed) ? 't' : (Give(trophies, to, seed) ? 'T' : '-');
            mine.streak[id] = s;
            return got;
        }
        void Publish()
        {
            try { mine.won = lnkWon != null && (bool)lnkWon.Invoke(null, null); } catch (Exception) { }
            string text = Encode(mine);
            var check = new Word();
            OrdersCheck.Sent("fight club", text, Decode(text, check) && Encode(check) == text);
            try { lnkPublish.Invoke(null, new object[] { text }); } catch (Exception) { }
        }
        void HostTick(long minute, float p)
        {
            bool changed = false;
            if (mine.minute != minute) { mine.minute = minute; mine.red.Clear(); mine.blue.Clear(); mine.awards.Clear(); changed = true; }
            try
            {
                var asks = lnkAsks != null ? lnkAsks.GetValue(null) as Queue<string> : null;
                while (asks != null && asks.Count > 0)
                {
                    string a = asks.Dequeue();
                    string[] f = a.Split(' ');
                    if (f.Length == 4 && f[0] == "bet" && uint.TryParse(f[1], out uint id) && long.TryParse(f[2], out long m) && int.TryParse(f[3], out int side) && (side == 0 || side == 1))
                    {
                        if (m != minute || p > BetsClose + 0.6f) continue;      // (a little grace for the message's way)
                        mine.red.Remove(id); mine.blue.Remove(id);
                        (side == 0 ? mine.red : mine.blue).Add(id);
                        changed = true;
                    }
                }
            }
            catch (Exception) { }
            if (TestStreak >= 0) { PlayerCharacter me = Me(); if (me != null) mine.streak[NetId(me)] = TestStreak; TestStreak = -1; changed = true; }
            if (TestPrize >= 0)
            {
                PlayerCharacter me = Me();
                if (me != null) { uint id = NetId(me); char got = Reward(id, 0, 0, TestPrize, (uint)(minute * 7 + 3)); mine.awards.Add(new KeyValuePair<uint, char>(id, got)); Event("test prize: " + got); }
                TestPrize = -1; changed = true;
            }
            if (p >= Prize && rewarded != minute)
            {
                rewarded = minute;
                Bout b = Get(minute);
                List<uint> right = b.winner == 0 ? mine.red : mine.blue, wrong = b.winner == 0 ? mine.blue : mine.red;
                var given = new StringBuilder();
                for (int n = 0; n < right.Count; n++)
                {
                    char got = Reward(right[n], b.winner, n, -1, (uint)(minute * 31 + n));
                    mine.awards.Add(new KeyValuePair<uint, char>(right[n], got));
                    given.Append(got);
                }
                foreach (uint id in wrong) mine.streak[id] = 0;
                if (right.Count + wrong.Count > 0)
                    Event("minute " + minute + ": " + Teams[b.winner] + " won (form " + b.form[0] + " v " + b.form[1] + "); " + mine.red.Count + " backed red, " + mine.blue.Count + " blue; prizes " + (given.Length > 0 ? given.ToString() : "none"));
                changed = true;
            }
            if (changed) Publish();
        }
        void Event(string what) { Last = what; Diag.Event("fight club: " + what); }

        // ================= every frame =================
        float lastP = -1f; long lastMinute = long.MinValue;
        int myBetSide = -1; long myBetMinute = long.MinValue; float pressAt = -9f; int pressSide = -1;
        readonly HashSet<string> chimed = new HashSet<string>();

        int useAction = -1; float nextAction;
        bool UseDown()
        {
            if (useAction < 0 && Time.unscaledTime >= nextAction)
            {
                nextAction = Time.unscaledTime + 5f;
                try { for (int id = 0; id < 256; id++) { Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id); if (a != null && a.name == "use") { useAction = a.id; break; } } } catch (Exception) { }
            }
            if (useAction < 0) return false;
            try { Rewired.Player pl = Rewired.ReInput.players.GetPlayer(0); return pl != null && pl.GetButtonDown(useAction); } catch (Exception) { return false; }
        }
        // where the ray enters the unit box of t (its scale is the box), or -1
        static float Enter(Transform t, Vector3 eye, Vector3 dir)
        {
            Vector3 o = t.InverseTransformPoint(eye), d = t.InverseTransformVector(dir);
            float near = 0f, far = float.MaxValue;
            for (int axis = 0; axis < 3; axis++)
            {
                float oo = axis == 0 ? o.x : axis == 1 ? o.y : o.z, dd = axis == 0 ? d.x : axis == 1 ? d.y : d.z;
                if (Math.Abs(dd) < 1e-6f) { if (Math.Abs(oo) > 0.5f) return -1f; continue; }
                float t1 = (-0.5f - oo) / dd, t2 = (0.5f - oo) / dd;
                if (t1 > t2) { float s = t1; t1 = t2; t2 = s; }
                if (t1 > near) near = t1;
                if (t2 < far) far = t2;
                if (near > far) return -1f;
            }
            return near;
        }

        static void Show(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }

        void Update()
        {
            using var diag = Diag.Time("fight club");
            try
            {
                float now = Time.unscaledTime;
                if (club == null)
                {
                    if (now < nextLook || !Setup.Turn()) return;
                    nextLook = now + 5f;
                    if (!FindPack()) return;
                }
                if (Off) { State = "off"; return; }
                bool linked = Bind();
                double clockNow = Mirror.NetworkTime.time + Shift + DinoDriver.ClockOffset;      // (the film clock: DinoDriver.TestClockRate)
                long minute = (long)Math.Floor(clockNow / Minute);
                float p = (float)(clockNow - minute * (double)Minute), t = (float)(clockNow % 1000.0);
                Bout b = Get(minute);
                if (linked && IsHost) HostTick(minute, p);
                // what this PC has heard
                if (linked)
                {
                    int v = 0; try { v = (int)lnkVersion.GetValue(null); } catch (Exception) { }
                    if (v != heardVersion) { heardVersion = v; string text = null; try { text = lnkState.GetValue(null) as string; } catch (Exception) { } Decode(text, heard); }
                }
                PlayerCharacter me = Me();
                uint myId = me != null ? NetId(me) : 0;
                Camera cam = Camera.main;
                bool near = cam != null && (cam.transform.position - club.position).sqrMagnitude < 90f * 90f;

                // a bet: use on a button while bets are open
                if (cam != null && me != null && p < BetsClose && linked)
                {
                    int side = -1;
                    if (TestBet == 0 || TestBet == 1) { side = TestBet; TestBet = -1; }
                    else if (near && UseDown())
                    {
                        Vector3 eye = cam.transform.position, dir = cam.transform.forward;
                        for (int k = 0; k < 2; k++)
                        {
                            if (betBox[k] == null) continue;
                            float d = Enter(betBox[k], eye, dir);
                            if (d >= 0f && d <= BetReach) { side = k; break; }
                        }
                    }
                    if (side >= 0)
                    {
                        try { lnkAsk.Invoke(null, new object[] { "bet " + myId + " " + minute + " " + side }); } catch (Exception) { }
                        myBetSide = side; myBetMinute = minute; pressAt = now; pressSide = side;
                        if (near && betBox[side] != null) Sound("Bell", betBox[side].position, 0.35f, 1.6f);
                        Last = "bet on " + Teams[side] + " in minute " + minute;
                    }
                }
                if (heard.minute == minute && myId != 0)
                {
                    if (heard.red.Contains(myId)) { myBetSide = 0; myBetMinute = minute; }
                    else if (heard.blue.Contains(myId)) { myBetSide = 1; myBetMinute = minute; }
                }

                if (near) Draw(b, minute, p, t, cam, myId);
                else if (lastMinute != minute) { lastMinute = minute; lastP = p; }
                Meters();

                int myStreak = 0; if (myId != 0) heard.streak.TryGetValue(myId, out myStreak);
                State = (p < BetsClose ? "bets open (" + (BetsClose - p).ToString("0") + " s left)" : p < b.ko ? "fighting" : Teams[b.winner] + " won")
                    + "; form red " + b.form[0] + " blue " + b.form[1] + (myBetMinute == minute && myBetSide >= 0 ? "; you backed " + Teams[myBetSide] : "") + "; your streak " + myStreak
                    + (linked ? "" : "; no FightClubControl") + (IsHost ? "; backers red " + mine.red.Count + " blue " + mine.blue.Count : "");
                if (Time.frameCount % 60 == 0)
                {
                    Bout nx = Get(minute + 1); Bout cur = Get(minute);
                    Upcoming = "minute " + minute + ": form " + cur.form[0] + " v " + cur.form[1] + ", " + Teams[cur.winner] + " wins at " + cur.ko.ToString("0.0") + " s (" + cur.hits.Count + " blows, the last " + (cur.hits.Count > 0 ? cur.hits[cur.hits.Count - 1].dmg : 0) + "); minute " + (minute + 1) + ": form " + nx.form[0] + " v " + nx.form[1] + ", " + Teams[nx.winner] + " wins";
                    int ft = 0, fr = 0; foreach (Gift pr in tools) if (Free(pr)) ft++; foreach (Gift pr in trophies) if (Free(pr)) fr++;
                    Prizes = ft + " of " + tools.Count + " tools and " + fr + " of " + trophies.Count + " trophies on the wall";
                }
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: fight club stopped: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
                club = null; nextLook = Time.unscaledTime + 30f;
            }
        }

        void Draw(Bout b, long minute, float p, float t, Camera cam, uint myId)
        {
            // the fighters
            var pose = new Pose[2]; var eyesOn = new bool[2];
            for (int f = 0; f < 2; f++) pose[f] = PoseAt(b, f, p, out eyesOn[f]);
            for (int f = 0; f < 2; f++) pose[f].yaw = YawAt(b, f, p, pose[1 - f].x, pose[1 - f].z, pose[f].x, pose[f].z);
            for (int f = 0; f < 2; f++)
            {
                Pose q = pose[f];
                Transform fr = fighter[f];
                if (rigs[f] != null)
                {
                    // the rig walks it, from where the bout puts it: the stride from its pace, the rear, the swipe, the head and
                    // the tail from the bout's pose
                    float dtr = Mathf.Max(Time.deltaTime, 1e-4f);
                    float dx = q.x - lastX[f], dz = q.z - lastZ[f];
                    float fwdx = (float)Math.Sin(q.yaw * Mathf.Deg2Rad), fwdz = (float)Math.Cos(q.yaw * Mathf.Deg2Rad);
                    float speed = (dx * fwdx + dz * fwdz) / dtr;
                    if (Math.Abs(dx) + Math.Abs(dz) > 3f) speed = 0f;      // (a jump to a new bout)
                    float turn = Mathf.DeltaAngle(lastYaw[f], q.yaw) / dtr;
                    lastX[f] = q.x; lastZ[f] = q.z; lastYaw[f] = q.yaw;
                    fr.localPosition = new Vector3(q.x, 0.06f + q.lift, q.z);
                    fr.localRotation = Quaternion.Euler(0f, q.yaw, 0f) * Quaternion.Euler(0f, 0f, q.roll);
                    var drive = new Drive { time = t, seed = 11 + f * 5, speed = speed, turn = Math.Abs(turn) > 2000f ? 0f : turn, act = q.roll > 40f ? Act.Out : Act.Walk,
                                            headPitch = q.nod, headYaw = q.hyaw, tailPitch = q.tpitch * 3f, tailYaw = q.tyaw * 3f, rear = q.rear, paw = q.paw, alert = 0.6f,
                                            jaw = q.nod < -8f ? 0.6f : 0f };
                    rigs[f].Animate(drive, dtr, cam.transform.position);
                    Show(eyes[f], eyesOn[f]);
                    continue;
                }
                float bob = q.legAmp > 0f ? 0.035f * (float)Math.Abs(Math.Sin(t * Math.PI * 2.0 * q.legHz)) * q.legAmp / 20f : 0.02f * (float)Math.Sin(t * 2.0 + f);
                fr.localPosition = new Vector3(q.x, 0.06f + q.lift + bob, q.z);
                fr.localRotation = Quaternion.Euler(0f, q.yaw, 0f) * Quaternion.Euler(q.rear, 0f, q.roll);
                Transform[] ps = parts[f];
                if (ps[1] != null) ps[1].localRotation = Quaternion.Euler(q.nod, q.hyaw, 0f);
                if (ps[2] != null) ps[2].localRotation = Quaternion.Euler(q.tpitch, q.tyaw, 0f);
                float swing = q.legAmp * (float)Math.Sin(t * Math.PI * 2.0 * q.legHz + f);
                for (int l = 3; l < 7; l++)
                {
                    if (ps[l] == null) continue;
                    float a = (l == 3 || l == 6 ? 1f : -1f) * swing;
                    if (l == 3 && q.paw > 0f) a = -38f * q.paw * (float)Math.Max(0.0, Math.Sin((p % 10f) * Math.PI * 2.0 * 1.3));
                    ps[l].localRotation = Quaternion.Euler(a, 0f, 0f);
                }
                Show(eyes[f], eyesOn[f]);
            }

            // the life bars over them, turned to the camera
            Vector3 camAt = cam.transform.position;
            bool fight = p >= BetsClose && p < Home + 1f;
            for (int f = 0; f < 2; f++)
            {
                if (bar[f] == null) continue;
                Show(bar[f].gameObject, fight);
                if (!fight) continue;
                int life = Life(b, f, p), lag = Life(b, f, p - 0.7f);
                Vector3 at = fighter[f].position + Vector3.up * ((f == 0 ? 3.9f : 4.7f) + pose[f].lift);
                Vector3 look = at - camAt; look.y = 0f;
                bar[f].position = at;
                if (look.sqrMagnitude > 0.01f) bar[f].rotation = Quaternion.LookRotation(look);
                if (barFill[f] != null) barFill[f].localScale = new Vector3(Math.Max(0.001f, 1.6f * life / 100f), 1f, 1f);
                if (barTrail[f] != null) barTrail[f].localScale = new Vector3(Math.Max(0.001f, 1.6f * Math.Max(life, lag) / 100f), 1f, 1f);
            }
            // the scoreboard
            if (boardViews == null)
            {
                boardViews = new DigitView[2][];
                for (int f = 0; f < 2; f++) { boardViews[f] = new DigitView[3]; for (int i = 0; i < 3; i++) boardViews[f][i] = NewView(false); }
                numberViews = new DigitView[4][];
                for (int s = 0; s < 4; s++) { numberViews[s] = new DigitView[3]; for (int i = 0; i < 3; i++) numberViews[s][i] = NewView(true); }
            }
            for (int f = 0; f < 2; f++)
            {
                int life = Life(b, f, p), lag = Life(b, f, p - 0.7f);
                if (boardFill[f] != null) boardFill[f].localScale = new Vector3(Math.Max(0.001f, 2.05f * life / 100f), 1f, 1f);
                if (boardTrail[f] != null) boardTrail[f].localScale = new Vector3(Math.Max(0.001f, 2.05f * Math.Max(life, lag) / 100f), 1f, 1f);
                // the number read left to right by someone facing the board (its slots run the other way: slot 3 the hundreds)
                int[] ds = { life >= 100 ? life / 100 : -1, life >= 10 ? life / 10 % 10 : -1, life % 10 };
                for (int i = 0; i < 3; i++)
                {
                    Transform slot = numberSlot[f][2 - i];
                    if (slot == null) continue;
                    SetDigit(boardViews[f][i], ds[i], slot.position, slot.rotation * Quaternion.Euler(0f, 180f, 0f), 1f);
                }
                for (int i = 0; i < 5; i++) Show(form[f][i], i < b.form[f]);
                int backers = heard.minute == minute ? (f == 0 ? heard.red.Count : heard.blue.Count) : 0;
                for (int i = 0; i < 4; i++) Show(pips[f][i], i < backers);
                Show(ring[f], myBetMinute == minute && myBetSide == f && p < Prize + 3f);
                Show(winLamp[f], p >= b.ko + 0.6f && b.winner == f);
                bool open = p < BetsClose;
                if (buttonOn[f] != null)
                {
                    Show(buttonOn[f].gameObject, open);
                    float press = pressSide == f ? Bump(Time.unscaledTime - pressAt, 0f, 0.06f, 0.3f) : 0f;
                    buttonOn[f].localPosition = new Vector3(0f, -0.05f * press, 0f);
                }
                Show(buttonOff[f], !open);
            }
            int myStreak = 0; if (myId != 0) heard.streak.TryGetValue(myId, out myStreak);
            for (int i = 0; i < 3; i++) Show(streak[i], i < myStreak);
            int lit = p < BetsClose ? (int)Math.Ceiling(12f * (BetsClose - p) / BetsClose) : 0;
            for (int i = 0; i < 12; i++) Show(clock[i], i < lit);
            Show(lampOpen, p < BetsClose);
            Show(lampFight, p >= BetsClose && p < b.ko + 1f);

            // the numbers that jump off hits (the four latest within 1.3 s)
            int slotN = 0;
            for (int i = b.hits.Count - 1; i >= 0 && slotN < 4; i--)
            {
                Hit h = b.hits[i];
                float age = p - h.t;
                if (age < 0f) continue;
                if (age > 1.3f) break;
                Vector3 at = club.TransformPoint(new Vector3(h.x, h.y + 0.5f + 1.1f * Smooth(age / 1.3f), h.z));
                Vector3 look = at - camAt; look.y = 0f;
                Quaternion turn = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : club.rotation;
                float scale = (h.blocked ? 0.62f : 1f) * (0.6f + 0.4f * Smooth(age / 0.12f)) * (1f - 0.5f * Smooth((age - 1.0f) / 0.3f));
                string text = h.dmg.ToString();
                for (int k = 0; k < 3; k++)
                {
                    int d = k < text.Length ? text[k] - '0' : -1;
                    Vector3 off = turn * new Vector3((k - (text.Length - 1) / 2f) * 0.42f * scale, 0f, 0f);
                    SetDigit(numberViews[slotN][k], d, at + off, turn, scale);
                }
                slotN++;
            }
            for (int s = slotN; s < 4; s++) for (int k = 0; k < 3; k++) SetDigit(numberViews[s][k], -1, Vector3.zero, Quaternion.identity, 1f);

            // what happens between the last frame and this: sounds, sparks, sand
            if (lastMinute != minute) { lastMinute = minute; lastP = p - 0.05f; }
            if (p - lastP > 1.5f || p < lastP) lastP = p - 0.05f;      // (a jump of the clock: nothing old is played)
            foreach (Cue c in b.cues)
            {
                if (c.t <= lastP || c.t > p) continue;
                Vector3 at = club.TransformPoint(new Vector3(c.x, c.y, c.z));
                if (c.sound != null) Sound(c.sound, at, c.level, c.sound == "Bellow" || c.sound == "Snort" ? (b.track[0].Count % 2 == 0 ? 1f : 0.92f) * (c.x < 0f ? 1f : 1.12f) : 1f);
                if (c.sparks + c.dust > 0) Burst(at, c.sparks, c.dust, (uint)(minute * 131 + (long)(c.t * 100f)) ^ Session.Seed);
            }
            lastP = p;
            Fly(Time.deltaTime);

            // the prizes this minute: a chime (a tool) or a fanfare (a trophy or the gourd) where each winner stands
            if (heard.minute == minute)
                for (int i = 0; i < heard.awards.Count; i++)
                {
                    var aw = heard.awards[i];
                    string key = minute + ":" + i + ":" + aw.Key + ":" + aw.Value;
                    if (!chimed.Add(key) || aw.Value == '-') continue;      // ('-': the wall and the trophies were all taken: nothing was given)
                    if (chimed.Count > 200) chimed.Clear();
                    PlayerCharacter pc = PlayerById(aw.Key);
                    Vector3 at = pc != null ? pc.transform.position : club.position;
                    Sound(aw.Value == 't' ? "Chime" : "Fanfare", at, 1f);
                }
        }
    }
}
