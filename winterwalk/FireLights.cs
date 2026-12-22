// Winter Walk: the light fires throw, and the fire's own driver (2026-12-21; the user: "the snow and fire effects can be
// made much more striking and believable").
//
// FireLights. Until then one real light glided to the fire nearest the camera: of nineteen fires burning one had a light,
// and the rest were bright pictures standing on unlit snow, most of all at night. Now whatever burns says so each frame
// (Add: a bonfire, a tree or a building alight, the monster's jaws and where its breath strikes, a missile, a jetpack's
// exhaust), and the six strongest near the camera are lit twice over, as the island's lamps are (IsleLamps.cs):
//  - as shader globals (_BwmFireAt, _BwmFireCol, _BwmFireCount; BwmLamps.hlsl's BwmFireLight, which every lit shader of
//    ours reaches through BwmLampLight): the snow, the firs, roofs, the smoke over the fire and the falling snow take it;
//  - as a real point light each, for the game's own surfaces (players, rocks, puzzle parts). They leave our layer (10)
//    alone, and all have one odd range (RealRange) by which our shaders know them and leave them out (_BwmFireReal,
//    BwmIsFireLight), so nothing is lit twice whatever its layer.
// Fires close together share a light (Merge); a light keeps its fire while that burns and fades in and out, so nothing
// jumps from fire to fire (set straight to the nearest fire each frame, the old single light "jumped between fires and
// ... made the snow for 40 m round flash at night"). What flickers is mostly the light's middle wandering inside the fire
// (Wander), which moves the shading beside the fire and hardly changes it 30 m off, with 8 % of strength (Flicker: 25 to
// 35 % flashed the snow). By day a fire throws DayShare of its light (at full strength it "turned the rocks round a
// daytime fire orange"). Its colour is a wood fire's, given LINEAR to the shaders and as the same colour to the lights.
//
// FireDriver. The fire used to be ticked by the monster's own update, and stopped with it: no monster found in the pack,
// no fire at all. It is now ticked last in the frame (GearLate, after every emitter has spoken) whether or not the
// monster is about, and also keeps: the chimneys' smoke (empties named "Chimney Smoke ..." in the packs: a thin grey
// wisp from each within ChimneyReach, leaning with the wind the snow falls on), the hearths' flicker (RoomLights hands
// over the lamps named "Hearth", "Flame" or "Candle": their strength moves a little, so a cabin's walls move with its
// fire), the scorch marks the ground shader chars and melts (BwmBurn.hlsl: the sixteen nearest) and the fire's clock.
//
// Tests: get?path=WinterWalk.FireLights.State / FireDriver.State ; live: FireLights.Power, DayShare, RealShare, Flicker,
// Wander, Merge, Red/Green/Blue, NoReal, NoGlobals, Off ; FireDriver.TestScorch (a scorch mark TestAhead metres before
// this player, now, on this PC alone), TestBurn (the same, and the trees there set alight), ChimneyRate, NoChimneys,
// HearthFlicker, Glow, MeltPace, Off.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace WinterWalk
{
    internal static class FireLights
    {
        public static bool Off, NoReal, NoGlobals;
        public static string State = "no fires";
        public static float Power = 3f;            // every fire's light (a 3.6 m bonfire is 4.4 a metre off: what its one light was)
        public static float DayShare = 0.25f;      // of it by day
        public static float RealShare = 0.3f;        // the real lights' strength against the globals'
        public static float Merge = 7f;            // fires this near each other (and their own radius) are one light
        public static float Flicker = 0.08f, Wander = 0.14f;
        public static float Red = 1f, Green = 0.38f, Blue = 0.05f;      // a wood fire's light (linear): the flames' own orange, a little paler
        public const float RealRange = 44.0731f;   // the real lights' range: an odd one, which our shaders know them by
        public static int Lit;

        const int Most = 6, Sources = 256;
        struct Src { public float x, y, z, r, p, range, score; public int key, state; }
        static readonly Src[] src = new Src[Sources]; static int n;
        sealed class Slot
        {
            public float x, y, z, r, range, p, want, seed; public int key; public bool taken, evicted;
            public float sumP, sumX, sumY, sumZ, top, score, rWant;
        }
        static readonly Slot[] slots = new Slot[Most];
        static readonly Light[] real = new Light[Most];
        static Il2CppStructArray<Vector4> at, col; static int idAt, idCol, idCount, idReal; static bool lit, realSaid;
        static float cx, cy, cz, colourSet = -1f, nextState;

        // Said each frame by whatever burns: the middle of its flames, its radius, its power (what it throws on a surface a
        // metre off, by night), how far it carries. 'key' (not 0) is a fire that moves (the monster's jaws, a missile, a
        // jetpack): its light is set where it is, not eased after it, and never shared.
        internal static void Add(float x, float y, float z, float radius, float power, float range, int key = 0)
        {
            if (Off || n >= Sources || power <= 0.01f) return;
            float dx = x - cx, dy = y - cy, dz = z - cz, d2 = dx * dx + dy * dy + dz * dz, far = range + 150f;
            if (d2 > far * far) return;
            src[n++] = new Src { x = x, y = y, z = z, r = radius < 0.2f ? 0.2f : radius, p = power, range = range, score = power / (1f + d2 / 900f), key = key };
        }

        static void Claim(Slot k, ref Src q)
        {
            k.sumP += q.p; k.sumX += q.p * q.x; k.sumY += q.p * q.y; k.sumZ += q.p * q.z;
            if (q.p > k.top) k.top = q.p;
            k.score += q.score;
            if (q.r > k.rWant) k.rWant = q.r;
            if (q.range > k.range) k.range = q.range;
            k.taken = true;
        }
        static bool Free(Slot k) => k.p <= 0.01f && !k.taken;
        static void Begin(Slot k, ref Src q)
        {
            k.x = q.x; k.y = q.y; k.z = q.z; k.r = q.r; k.range = q.range; k.key = q.key; k.evicted = false; k.p = 0f;
            k.seed = Math.Abs(q.x * 12.9898f + q.z * 78.233f) % 6.2832f;
        }

        // Once a frame, after every emitter (FireDriver.Late)
        internal static void Tick(bool camera, float eyeX, float eyeY, float eyeZ, float dt)
        {
            if (camera) { cx = eyeX; cy = eyeY; cz = eyeZ; }
            if (at == null)
            {
                at = new Il2CppStructArray<Vector4>(Most); col = new Il2CppStructArray<Vector4>(Most);
                idAt = Shader.PropertyToID("_BwmFireAt"); idCol = Shader.PropertyToID("_BwmFireCol"); idCount = Shader.PropertyToID("_BwmFireCount"); idReal = Shader.PropertyToID("_BwmFireReal");
                for (int s = 0; s < Most; s++) slots[s] = new Slot();
            }
            if (Off || !camera) n = 0;
            for (int s = 0; s < Most; s++)
            {
                Slot k = slots[s];
                k.taken = false; k.sumP = k.sumX = k.sumY = k.sumZ = k.top = k.score = k.rWant = 0f; k.want = 0f;
            }
            // 1. a fire that moves has a light of its own; a fire by a light already standing there joins it
            int waiting = 0;
            for (int i = 0; i < n; i++)
            {
                src[i].state = 0;
                Slot mine = null;
                if (src[i].key != 0)
                {
                    for (int s = 0; s < Most && mine == null; s++) if (slots[s].key == src[i].key && (slots[s].p > 0.01f || slots[s].taken)) mine = slots[s];
                    if (mine == null) for (int s = 0; s < Most && mine == null; s++) if (Free(slots[s])) { mine = slots[s]; Begin(mine, ref src[i]); }
                    if (mine == null) { src[i].state = 1; waiting++; continue; }
                    mine.x = src[i].x; mine.y = src[i].y; mine.z = src[i].z;
                    mine.r = src[i].r; mine.range = src[i].range; mine.top = mine.sumP = src[i].p; mine.score = src[i].score; mine.rWant = src[i].r; mine.taken = true;
                    continue;
                }
                bool dropped = false;
                for (int s = 0; s < Most && mine == null; s++)
                {
                    Slot k = slots[s];
                    if (k.key != 0 || Free(k)) continue;
                    float ex = k.x - src[i].x, ey = k.y - src[i].y, ez = k.z - src[i].z, reach = Merge + k.r;
                    if (ex * ex + ey * ey + ez * ez >= reach * reach) continue;
                    if (k.evicted) { dropped = true; break; }      // (that light is going out for a stronger fire: this one waits for none)
                    mine = k;
                }
                if (dropped) continue;
                if (mine != null) Claim(mine, ref src[i]);
                else { src[i].state = 1; waiting++; }
            }
            // 2. the rest, strongest first: a free light each (and what burns beside it with it); with none free, the weakest
            // light that a fire half as strong again would replace is told to go out (it fades; the place is free a moment later)
            bool told = false;
            for (int pass = 0; pass < Most + 1 && waiting > 0; pass++)
            {
                int best = -1; float top = 0f;
                for (int i = 0; i < n; i++) if (src[i].state == 1 && src[i].score > top) { top = src[i].score; best = i; }
                if (best < 0) break;
                Slot mine = null;
                for (int s = 0; s < Most && mine == null; s++) if (Free(slots[s]) && !slots[s].evicted) mine = slots[s];
                if (mine == null)
                {
                    if (!told)
                    {
                        Slot weakest = null;
                        for (int s = 0; s < Most; s++) if (slots[s].key == 0 && !slots[s].evicted && slots[s].taken && (weakest == null || slots[s].score < weakest.score)) weakest = slots[s];      // (a moving fire keeps its own)
                        if (weakest != null && src[best].score > weakest.score * 1.5f) { weakest.evicted = true; told = true; }
                    }
                    break;
                }
                Begin(mine, ref src[best]);
                if (src[best].key != 0)
                {
                    mine.top = mine.sumP = src[best].p; mine.score = src[best].score; mine.rWant = src[best].r; mine.taken = true;
                    src[best].state = 2; waiting--;
                    continue;
                }
                float reach = Merge + mine.r;
                for (int i = 0; i < n; i++)
                {
                    if (src[i].state != 1 || src[i].key != 0) continue;
                    float ex = mine.x - src[i].x, ey = mine.y - src[i].y, ez = mine.z - src[i].z;
                    if (ex * ex + ey * ey + ez * ez >= reach * reach) continue;
                    Claim(mine, ref src[i]); src[i].state = 2; waiting--;
                }
            }
            n = 0;

            // 3. each light towards its fires: its place is their middle by power (all of them added up first, then one
            // step: moved by each in turn it sat on the weakest of two fires, and elsewhere at another frame rate), its
            // strength the strongest's and six tenths of the others' (several as one: more, but not as many times as bright)
            float ease = 1f - (float)Math.Exp(-3.0 * dt);
            float day = DayShare + (1f - DayShare) * WeatherDriver.Night, t = Time.time;
            int count = 0; bool anyReal = false;
            for (int s = 0; s < Most; s++)
            {
                Slot k = slots[s];
                if (k.taken && !k.evicted)
                {
                    k.want = k.top + 0.6f * (k.sumP - k.top);
                    if (k.key == 0 && k.sumP > 0f)
                    {
                        float tx = k.sumX / k.sumP, ty = k.sumY / k.sumP, tz = k.sumZ / k.sumP;
                        k.x += (tx - k.x) * ease; k.y += (ty - k.y) * ease; k.z += (tz - k.z) * ease;
                    }
                    if (k.rWant > 0f) k.r += (k.rWant - k.r) * Math.Min(1f, dt * 3f);
                }
                k.p += (k.want - k.p) * Math.Min(1f, dt * (k.want > k.p ? 6f : 2.5f));      // up fast, down gently: no fire pops out
                if (k.p <= 0.01f)
                {
                    // (out: the light is free for another fire, unless its own is only just catching)
                    if (!k.taken || k.evicted) { k.p = 0f; k.key = 0; k.evicted = false; k.range = 0f; k.taken = false; }
                    Dark(s);
                    continue;
                }
                float ph = k.seed;
                float f = 1f + Flicker * (float)(Math.Sin(t * 10.7 + ph) * Math.Sin(t * 4.3 + ph * 1.7)) + Flicker * 0.5f * (float)Math.Sin(t * 23.3 + ph * 2.9);
                float wx = (float)Math.Sin(t * 3.1 + ph) * Wander * k.r, wy = (float)Math.Sin(t * 4.7 + ph * 0.6) * Wander * 0.7f * k.r, wz = (float)Math.Sin(t * 2.6 + ph * 1.3) * Wander * k.r;
                float P = k.p * f * day * Power, range = k.range < 4f ? 4f : k.range;
                at[count] = new Vector4(k.x + wx, k.y + wy, k.z + wz, 1f / (range * range));
                col[count] = new Vector4(P * Red, P * Green, P * Blue, k.r * k.r);
                count++;
                if (NoReal || RealShare <= 0f) Dark(s);
                else { Place(s, k.x + wx, k.y + wy, k.z + wz, P * RealShare); anyReal = true; }
            }
            try
            {
                if (count > 0 && !NoGlobals)
                {
                    Shader.SetGlobalVectorArray(idAt, at); Shader.SetGlobalVectorArray(idCol, col); Shader.SetGlobalFloat(idCount, count);
                    lit = true;
                }
                else if (lit) { Shader.SetGlobalFloat(idCount, 0f); lit = false; }
                if (anyReal != realSaid) { realSaid = anyReal; Shader.SetGlobalVector(idReal, new Vector4(anyReal ? 1f / (RealRange * RealRange) : 0f, 0f, 0f, 0f)); }
            }
            catch (Exception e) { WalkRuntime.Warn("fire lights", e); }
            Lit = count;
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.5f;
            State = count == 0 ? "no fires lit" : count + " fires lit" + (anyReal ? "" : " (no real lights)") + ", at " + day.ToString("0.00") + " of their night's strength";
        }

        static void Dark(int i)
        {
            try { if (real[i] != null && real[i].enabled) real[i].enabled = false; } catch (Exception) { }
        }

        // for the game's own surfaces (players, rocks): never our layer, and of the one range our shaders know them by
        static void Place(int i, float x, float y, float z, float power)
        {
            try
            {
                Light light = real[i];
                if (light == null)
                {
                    var go = new GameObject("Winter Walk fire light " + i);
                    light = go.AddComponent<Light>();
                    light.type = LightType.Point; light.shadows = LightShadows.None; light.cullingMask = ~(1 << 10);
                    light.range = RealRange;
                    light.enabled = false;
                    real[i] = light;
                    colourSet = -1f;
                }
                float colour = Red * 4f + Green * 2f + Blue;
                if (colour != colourSet)
                {
                    // (a Light's colour is taken as sRGB: this is the globals' linear colour)
                    Color c = new Color(Red, Green, Blue).gamma;
                    for (int s = 0; s < Most; s++) if (real[s] != null) real[s].color = c;
                    colourSet = colour;
                }
                light.transform.position = new Vector3(x, y, z);
                light.intensity = power;
                if (!light.enabled) light.enabled = true;
            }
            catch (Exception e) { WalkRuntime.Warn("a fire's light", e); }
        }

        // (screen-passes) Read-only, for the heat over the fires and their glow in the air (HeatHaze.cs, FireGlow.cs): light
        // i of Lights as it stands this frame: where, the radius of its body of flame, its power by night (eased, before the
        // day's share and the flicker), how far it carries, and whether it is a fire that moves (jaws, a missile, a jetpack).
        // False: that light is dark.
        internal const int Lights = Most;      // (screen-passes)
        internal static bool Standing(int i, out float x, out float y, out float z, out float radius, out float power, out float range, out bool moves)      // (screen-passes)
        {
            x = y = z = radius = power = range = 0f; moves = false;
            Slot k = i >= 0 && i < Most ? slots[i] : null;
            if (k == null || k.p <= 0.01f) return false;
            x = k.x; y = k.y; z = k.z; radius = k.r; power = k.p; range = k.range; moves = k.key != 0;
            return true;
        }

        internal static void AllOff()
        {
            n = 0;
            if (at == null) return;
            for (int s = 0; s < Most; s++) { Slot k = slots[s]; if (k != null) { k.p = 0f; k.want = 0f; k.key = 0; k.evicted = false; k.taken = false; } Dark(s); }
            try
            {
                if (lit) { Shader.SetGlobalFloat(idCount, 0f); lit = false; }
                if (realSaid) { realSaid = false; Shader.SetGlobalVector(idReal, Vector4.zero); }
            }
            catch (Exception) { }
            Lit = 0; State = "no fires lit";
        }
    }

    // The fire's own tick, last in the frame (GearLate): see the head of this file
    internal static class FireDriver
    {
        public static bool Off, NoChimneys, TestScorch, TestBurn;
        public static string State = "not started";
        public static float ChimneyRate = 2.2f, ChimneyReach = 180f;      // puffs a second a chimney; none drawn further off than this
        public static float HearthFlicker = 0.06f, HearthReach = 25f;     // how far a hearth's lamp moves (of 1), for those within this of the camera
        public static float Glow = 1f;             // BwmBurn.hlsl: the coals', the char's glowing edge (0: none)
        public static float MeltPace = 1f;         // ...and how fast a fire's melt runs out over the ground
        public static float MeltAfter = 4f;        // the snowpack's own map takes a burn this long after it (the shader melts the ground meanwhile)
        public static int Marks, Chimneys, Hearths;

        // ---- the clock the burnt things are timed on: the network's (with the film clock's offset), less where it stood when
        // first asked, so that a float holds it ----
        static double clockBase = double.NaN;
        internal static float OnClock(double time)
        {
            if (double.IsNaN(clockBase)) clockBase = Math.Floor(time) - 64.0;
            return (float)(time - clockBase);
        }

        // ---- scorch marks ----
        sealed class Mark { public float x, z, r, life, linger, own, d2; public double t; public bool melted; }
        static readonly List<Mark> marks = new List<Mark>();
        const int MostMarks = 16, KeptMarks = 96;
        static Il2CppStructArray<Vector4> scorchA, scorchB; static int idScorchA, idScorchB, idScorchCount, idNow, idTune;
        static bool scorchSaid; static float nextScorch, nextTune, tuneGlow = float.NaN, tunePace = float.NaN, nextSay;
        static readonly Mark[] nearest = new Mark[MostMarks + 1];

        // A place a fire burnt (DinoDriver.ApplyBurns, from the host's orders, so the same on every PC; a friend who joins is
        // told the old ones too): 'radius' the burn's own, 'at' when, on the fire's clock; it stays scorched 'life' seconds
        // and its flames last 'linger'
        internal static void Scorched(float x, float z, float radius, double at, float life, float linger)
        {
            for (int i = 0; i < marks.Count; i++) { Mark m = marks[i]; if (Math.Abs(m.t - at) < 0.05 && Math.Abs(m.x - x) < 0.5f && Math.Abs(m.z - z) < 0.5f) return; }
            if (marks.Count >= KeptMarks) { Melt(marks[0], double.MaxValue); marks.RemoveAt(0); }
            marks.Add(new Mark { x = x, z = z, r = radius, t = at, life = life, linger = linger, own = Math.Abs(x * 0.37f + z * 0.11f) % 1f });
            nextScorch = 0f;
        }
        static void Melt(Mark m, double now)
        {
            if (m.melted) return;
            m.melted = true;
            float left = now == double.MaxValue ? m.life : m.life - (float)(now - m.t);
            if (left > 0f) SnowClimate.Scorch(m.x, m.z, m.r * 1.5f, left);
        }

        static void ScorchTick(double now, bool walk)
        {
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                Mark m = marks[i];
                double age = now - m.t;
                if (!m.melted && age >= MeltAfter / Math.Max(0.25f, MeltPace)) Melt(m, now);      // (as the shader's front arrives at the rim)
                if (age > m.life || age < -120.0) marks.RemoveAt(i);
            }
            Marks = marks.Count;
            if (idScorchA == 0)
            {
                idScorchA = Shader.PropertyToID("_BwmScorchA"); idScorchB = Shader.PropertyToID("_BwmScorchB"); idScorchCount = Shader.PropertyToID("_BwmScorchCount");
                idNow = Shader.PropertyToID("_BwmFireNow"); idTune = Shader.PropertyToID("_BwmBurnTune");
                scorchA = new Il2CppStructArray<Vector4>(MostMarks); scorchB = new Il2CppStructArray<Vector4>(MostMarks);
            }
            float real = Time.unscaledTime;
            if (real >= nextTune)
            {
                nextTune = real + 1f;
                float glow = Glow > 0f ? Glow : -1f;
                if (glow != tuneGlow || MeltPace != tunePace) { tuneGlow = glow; tunePace = MeltPace; Shader.SetGlobalVector(idTune, new Vector4(glow, MeltPace, 0f, 0f)); }
            }
            // (every frame while anything is burnt: the melt's front, a fir's char and the coals' dying all run on it)
            if (marks.Count > 0 || Dresser.Burns.Count > 0 || scorchSaid) Shader.SetGlobalFloat(idNow, OnClock(now));
            if (real < nextScorch) return;
            nextScorch = real + 0.25f;
            if (marks.Count == 0 || !walk)
            {
                if (scorchSaid) { Shader.SetGlobalFloat(idScorchCount, 0f); scorchSaid = false; }
                return;
            }
            // the sixteen nearest the camera, and one more: the first left out sets where they fade to nothing (a mark that
            // became the sixteenth turned from thawed heath to char in one step)
            int found = 0;
            for (int i = 0; i < marks.Count; i++)
            {
                Mark m = marks[i];
                if (now < m.t) continue;
                float dx = m.x - camX, dz = m.z - camZ; m.d2 = dx * dx + dz * dz;
                if (m.d2 > 600f * 600f) continue;
                int at = found < MostMarks + 1 ? found : MostMarks + 1;
                while (at > 0 && nearest[at - 1].d2 > m.d2) at--;
                if (at > MostMarks) continue;
                int last = found < MostMarks + 1 ? found : MostMarks;
                for (int k = last; k > at; k--) nearest[k] = nearest[k - 1];
                nearest[at] = m;
                if (found < MostMarks + 1) found++;
            }
            float cutoff = found > MostMarks ? (float)Math.Sqrt(nearest[MostMarks].d2) : 600f;
            int chosen = found < MostMarks ? found : MostMarks;
            for (int k = 0; k < chosen; k++)
            {
                Mark m = nearest[k];
                float left = m.life - (float)(now - m.t);
                float strength = left >= SnowClimate.ScorchFade ? 1f : Math.Max(0f, left / SnowClimate.ScorchFade);
                float near = (cutoff - (float)Math.Sqrt(m.d2)) / Math.Max(12f, cutoff * 0.2f);
                strength *= near < 0f ? 0f : near > 1f ? 1f : near;
                scorchA[k] = new Vector4(m.x, m.z, m.r * 0.62f, strength);
                scorchB[k] = new Vector4(OnClock(m.t), m.own, m.linger, 0f);
            }
            for (int k = 0; k <= MostMarks; k++) nearest[k] = null;
            if (chosen > 0) { Shader.SetGlobalVectorArray(idScorchA, scorchA); Shader.SetGlobalVectorArray(idScorchB, scorchB); }
            Shader.SetGlobalFloat(idScorchCount, chosen);
            scorchSaid = chosen > 0;
        }

        // ---- hearths: the lamps RoomLights made for markers named "Hearth", "Flame" or "Candle" ----
        sealed class HearthLamp { public Light light; public float power, x, y, z, phase; public bool moved; }
        static readonly List<HearthLamp> hearths = new List<HearthLamp>();
        internal static void ForgetHearths() { hearths.Clear(); Hearths = 0; }
        internal static void Hearth(Light light, float power, Vector3 at)
        {
            if (light == null || hearths.Count >= 64) return;
            hearths.Add(new HearthLamp { light = light, power = power, x = at.x, y = at.y, z = at.z, phase = Math.Abs(at.x * 12.9898f + at.z * 78.233f) % 6.2832f });
            Hearths = hearths.Count;
        }
        static void HearthTick()
        {
            if (hearths.Count == 0) return;
            float t = Time.time, reach2 = HearthReach * HearthReach;
            for (int i = hearths.Count - 1; i >= 0; i--)
            {
                HearthLamp h = hearths[i];
                float dx = h.x - camX, dy = h.y - camY, dz = h.z - camZ;
                bool near = HearthFlicker > 0f && dx * dx + dy * dy + dz * dz < reach2;
                if (!near && !h.moved) continue;
                if (h.light == null) { hearths.RemoveAt(i); continue; }
                // (slow and small: the monster's lights at 25 % and 31 rad/s flashed the snow. This is a 5 m lamp in a room)
                float f = near ? 1f + HearthFlicker * (float)(Math.Sin(t * 9.7 + h.phase) * Math.Sin(t * 4.3 + h.phase * 1.7)) + HearthFlicker * 0.55f * (float)Math.Sin(t * 17.9 + h.phase * 2.3) : 1f;
                h.light.intensity = h.power * RoomLights.Intensity * f;
                h.moved = near;
            }
        }

        // ---- chimneys ----
        struct Chimney { public float x, y, z; public bool quiet; }
        static readonly List<Chimney> chimneys = new List<Chimney>();
        static int foundFor = -1; static float nextQuiet;

        static void FindChimneys()
        {
            chimneys.Clear();
            foreach (var sdk in WalkRuntime.Roots())
            {
                if (sdk == null) continue;
                Transform root = sdk.transform;
                int count = root.childCount;
                for (int i = 0; i < count; i++)
                {
                    Transform child = root.GetChild(i);
                    if (child == null || !child.name.StartsWith("Chimney Smoke", StringComparison.Ordinal)) continue;
                    Vector3 p = child.position;
                    chimneys.Add(new Chimney { x = p.x, y = p.y, z = p.z });
                }
            }
            Chimneys = chimneys.Count;
            if (Chimneys > 0) Plugin.L.LogInfo("Winter Walk: " + Chimneys + " chimneys smoke");
        }

        static void ChimneyTick(float dt)
        {
            if (NoChimneys || chimneys.Count == 0 || MineDriver.Underground) return;
            bool ask = Time.unscaledTime >= nextQuiet;
            if (ask) nextQuiet = Time.unscaledTime + 1f;
            float reach2 = ChimneyReach * ChimneyReach;
            for (int i = 0; i < chimneys.Count; i++)
            {
                Chimney c = chimneys[i];
                float dx = c.x - camX, dz = c.z - camZ, d2 = dx * dx + dz * dz;
                if (d2 > reach2) continue;
                // (a house alight, or burnt out, has other smoke than its hearth's)
                if (ask) { c.quiet = BuildingFire.Burnt(c.x, c.z); chimneys[i] = c; }
                if (c.quiet) continue;
                MonsterFire.Chimney(c.x, c.y, c.z, ChimneyRate * (d2 > 90f * 90f ? 0.6f : 1f), dt);
            }
        }

        // ---- what the particles are drawn with: the Dinosaurs pack's "Monster Store", found here and not by the monster ----
        static int boundFor = -1, marksFor = -1, binds; static float nextBind;
        static void Bind()
        {
            GameObject pack = WalkRuntime.Find("Dinosaurs");
            if (pack == null) return;
            Transform store = pack.transform.Find("Monster Store");
            Transform fire = store != null ? store.Find("Monster Fire") : null, snag = store != null ? store.Find("Burnt Tree") : null;
            if (fire != null) MonsterFire.Use(fire.GetComponent<MeshFilter>().sharedMesh, fire.GetComponent<MeshRenderer>().sharedMaterial);
            FireSound.Use(store, pack.transform);
            Dresser.SnagProto = snag != null ? snag.gameObject : null;
            boundFor = WalkRuntime.Generation;
        }

        static float camX, camY, camZ;

        // Once a frame, after everything that burns has said so (GearLate.LateUpdate)
        internal static void Late()
        {
            if (Off || WalkRuntime.Stage == WalkRuntime.Phase.Outside)
            {
                if (State != "idle") { State = "idle"; FireLights.AllOff(); MonsterFire.Clear(); marks.Clear(); try { if (scorchSaid) { Shader.SetGlobalFloat(idScorchCount, 0f); scorchSaid = false; } } catch (Exception) { } }
                return;
            }
            Camera cam = Camera.main;
            double now;
            try { now = Mirror.NetworkTime.time + DinoDriver.ClockOffset; } catch (Exception) { return; }
            float dt = Math.Min(Time.deltaTime, 0.1f);
            if (cam != null) { Vector3 c = cam.transform.position; camX = c.x; camY = c.y; camZ = c.z; }

            // (a new walk, or its packs loaded anew: the old one's scorch marks are not this one's; the monster's burns are told again)
            if (marksFor != WalkRuntime.Generation) { marksFor = WalkRuntime.Generation; marks.Clear(); nextScorch = 0f; }
            // set-up, a turn at a time: the chimneys, then the store (asked for less often once it has not been there a while:
            // a walk without the Dinosaurs pack has no fire to draw, and the look goes through the whole scene)
            if (foundFor != WalkRuntime.Generation)
            {
                if (WalkRuntime.CanDiscover && Setup.Turn())
                {
                    foundFor = WalkRuntime.Generation; binds = 0;
                    try { FindChimneys(); } catch (Exception e) { WalkRuntime.Warn("chimneys", e); }
                }
            }
            else if (boundFor != WalkRuntime.Generation && Time.unscaledTime >= nextBind && WalkRuntime.CanDiscover && Setup.Turn())
            {
                nextBind = Time.unscaledTime + (++binds > 8 ? 30f : 3f);
                try { Bind(); } catch (Exception e) { WalkRuntime.Warn("the fire's store", e); }
            }

            if (TestScorch || TestBurn)
            {
                // (tests, on this PC alone: a scorch mark TestAhead metres before the camera, as one burn of the breath leaves;
                // TestBurn also sets the trees there alight, as the burn does. With MonsterFire.TestBonfire: the fire itself)
                bool trees = TestBurn;
                TestScorch = false; TestBurn = false;
                if (cam != null)
                {
                    Vector3 f = cam.transform.forward; float flat = (float)Math.Sqrt(f.x * f.x + f.z * f.z);
                    if (flat < 1e-3f) { f = new Vector3(0f, 0f, 1f); flat = 1f; }
                    float tx = camX + f.x / flat * MonsterFire.TestAhead, tz = camZ + f.z / flat * MonsterFire.TestAhead;
                    Scorched(tx, tz, 13f, now, 540f, 26f);
                    if (trees) { int took = Dresser.Fire(tx, tz, 13f, now, now, false); Plugin.L.LogInfo("Winter Walk: test burn at " + tx.ToString("0") + ", " + tz.ToString("0") + ": " + took + " trees alight"); }
                }
            }
            try { if (cam != null) { ChimneyTick(dt); HearthTick(); } } catch (Exception e) { WalkRuntime.Warn("chimneys and hearths", e); }
            try { ScorchTick(now, cam != null); } catch (Exception e) { WalkRuntime.Warn("scorch marks", e); }
            try { MonsterFire.Tick(cam, now, dt); } catch (Exception e) { WalkRuntime.Warn("fire", e); }
            FireLights.Tick(cam != null, camX, camY, camZ, dt);
            if (Time.unscaledTime < nextSay) return;
            nextSay = Time.unscaledTime + 0.5f;
            State = FireLights.Lit + " lights, " + Marks + " scorch marks, " + Chimneys + " chimneys, " + Hearths + " hearths" + (boundFor != WalkRuntime.Generation ? "; no Monster Store found yet" : "");
        }
    }
}
