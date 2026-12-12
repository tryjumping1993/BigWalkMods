// What the monster's fire sounds like (the user, 2026-12-07: "there should also be accompanying fiery sound effects
// associated with the fire, burning trees, and a firebreath's impact on the ground").
//
// The base game has no fire in it, so the sounds are our own (tools\firesound.py: noise shaped into the lapping, hiss
// and crackle of a fire). The Dinosaurs pack holds each on a switched-off AudioSource in its "Monster Store", named
// "Fire Sound <name>"; this plays copies of those, at distances it sets itself. Nothing is sent: MonsterFire tells it
// every frame what fire it is drawing on this PC, so every PC hears the fire it sees.
//
//   Breath   a loop at the jet (the point of it nearest the listener), low and rising while the monster's plates
//            glow, full while it breathes; a burst at the mouth as the breath starts
//   Strike   a loop where the jet meets the ground (a roar, and snow hissing to steam), and a burst as it first lands
//   Burn     crackling loops on the fires burning near the listener: each place the breath struck, each tree alight.
//            Five voices at most; fires within Group metres share one; the loudest at the listener get them
//   Catch    a rush as a tree near the listener catches
//
// Loudness: the game's Master and Sound Effects sliders reach our sounds through the SDK, which sets every source in
// a pack to its own volume times both (PuzzleAudio); the pack's sources are built at volume 1, so what the SDK left
// on them is the sliders' product, read once a second. The monster is loud, not deafening: players talk to each
// other by voice in this game, and fighting it takes minutes.
//
// For tests: FireSound.State, Last, Off, Volume, and the kinds' levels; TestBurst (a burst 12 m ahead), and
// MonsterFire.TestBonfire for a fire to listen to. Claude cannot hear: what was checked is that each voice plays
// when it should, where it should, at the level meant (tools\record\firesound_check.py records the PC's output).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    internal static class FireSound
    {
        public static bool Off;
        public static float Volume = 1f;
        public static float BreathLevel = 0.8f, StrikeLevel = 0.8f, BurnLevel = 0.9f, BurstLevel = 0.9f, CatchLevel = 0.8f;
        public static float Group = 9f;            // fires this near each other share a voice
        public static bool TestBurst;
        public static bool TestMeter;              // State then says what each sounding voice is putting out, and what the listener hears in all
        public static string Meter = "";
        public static string State = "not set up", Last = "";

        sealed class Voice
        {
            public AudioSource source; public Transform at;
            public float level, want, pitch = 1f, reach;
            public float x, y, z;
            public bool claimed, playing;
            public double startedAt;
        }
        struct Emitter { public float x, y, z, strength, loud; public bool tree, fresh; }

        static Transform holder;
        static AudioSource sliders;                // a source of the pack's: its volume is Master x Sound Effects
        static Voice breath, strike;
        static readonly List<Voice> burns = new List<Voice>(), bursts = new List<Voice>(), catches = new List<Voice>();
        static readonly List<Emitter> emitters = new List<Emitter>();
        static readonly Dictionary<long, double> caught = new Dictionary<long, double>();
        static float gain = 1f, nextGain, lx, ly, lz;
        internal static float SliderLevel = 1f;     // Master x Sound Effects, as the SDK leaves it on the pack's sources (RideAudio's level too)
        static double lastJet = -1e9, lastHit = -1e9, lastCatch = -1e9;
        static int nextBurst, nextCatch, plays;
        static bool failed, meterFailed;
        static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float> meterBuffer;
        static float nextMeter;

        // The pack's sources (DinoDriver, when it finds the monster): copies of them are made under the pack's root, so
        // they go when the walk does
        internal static void Use(Transform store, Transform packRoot)
        {
            try
            {
                if (holder != null) UnityEngine.Object.Destroy(holder.gameObject);
                breath = strike = null; burns.Clear(); bursts.Clear(); catches.Clear(); sliders = null; failed = false;
                if (store == null) { State = "the pack has no Monster Store"; return; }
                var go = new GameObject("Winter Walk fire sounds");
                holder = go.transform; holder.SetParent(packRoot, false);
                // (name, as loud as it gets within this many metres, silent by this many: measured beside the game's own
                // ambience, about -37 dB at the listener on the isle: a bonfire at 5 m and 0.7 was -37 dB from 16 m and under
                // -45 from 40, lost in it; the breath from 70 m is -20 to -25 dB)
                breath = Copy(store, "Breath", 34f, 700f);
                strike = Copy(store, "Strike", 20f, 500f);
                for (int i = 0; i < 5; i++) { Voice v = Copy(store, i % 2 == 0 ? "Burn A" : "Burn B", 10f, 150f); if (v != null) { v.pitch = 0.92f + 0.045f * i; burns.Add(v); } }
                for (int i = 0; i < 3; i++) { Voice v = Copy(store, "Burst", 24f, 600f); if (v != null) bursts.Add(v); }
                for (int i = 0; i < 3; i++) { Voice v = Copy(store, "Catch", 12f, 170f); if (v != null) catches.Add(v); }
                Transform first = store.Find("Fire Sound Breath");
                sliders = first != null ? first.GetComponent<AudioSource>() : null;
                State = breath == null ? "the pack has no fire sounds (an older Dinosaurs pack)" : "ready: " + (2 + burns.Count + bursts.Count + catches.Count) + " voices";
            }
            catch (Exception e) { failed = true; State = "failed: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("fire sounds: " + State); }
        }

        static Voice Copy(Transform store, string name, float full, float reach)
        {
            Transform proto = store.Find("Fire Sound " + name);
            if (proto == null) return null;
            GameObject copy = UnityEngine.Object.Instantiate((UnityEngine.Object)proto.gameObject, holder).Cast<GameObject>();
            copy.name = "Fire Voice " + name;
            AudioSource source = copy.GetComponent<AudioSource>();
            if (source == null) return null;
            source.playOnAwake = false; source.volume = 0f;
            // (the distances are ours, not the pack's: the SDK's checks fail a pack's sound that carries over 500 m)
            source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = full; source.maxDistance = reach;
            return new Voice { source = source, at = copy.transform, reach = reach };
        }

        static bool Ready => !Off && !failed && holder != null && breath != null;

        // ---- what MonsterFire is drawing this frame ----
        // The plates glow: the breath gathering in the throat (rise 0..1)
        internal static void Charge(Vector3 mouth, float rise)
        {
            if (!Ready) return;
            breath.want = Math.Max(breath.want, 0.32f * rise); breath.pitch = 0.62f + 0.3f * rise;
            breath.x = mouth.x; breath.y = mouth.y; breath.z = mouth.z;
        }

        // The jet from the mouth to where it lands
        internal static void Jet(Vector3 mouth, Vector3 target)
        {
            if (!Ready) return;
            double now = Time.realtimeSinceStartup;
            if (now - lastJet > 1.5) Burst(mouth.x, mouth.y, mouth.z, 0.72f, 1f);      // the breath starting: deeper than a strike
            lastJet = now;
            // a jet is a line of sound 30 to 100 m long: the voice is at the point of it nearest the listener (not the last of it,
            // which the strike's voice has)
            float dx = target.x - mouth.x, dy = target.y - mouth.y, dz = target.z - mouth.z, len2 = dx * dx + dy * dy + dz * dz;
            float t = len2 > 1f ? ((lx - mouth.x) * dx + (ly - mouth.y) * dy + (lz - mouth.z) * dz) / len2 : 0f;
            t = t < 0f ? 0f : t > 0.8f ? 0.8f : t;
            breath.want = 1f; breath.pitch = 1f;
            breath.x = mouth.x + dx * t; breath.y = mouth.y + dy * t; breath.z = mouth.z + dz * t;
        }

        // Where the jet meets the ground
        internal static void Hit(Vector3 at)
        {
            if (!Ready || strike == null) return;
            double now = Time.realtimeSinceStartup;
            if (now - lastHit > 1.5) Burst(at.x, at.y + 1f, at.z, 1f, 1f);
            lastHit = now;
            strike.want = 1f; strike.x = at.x; strike.y = at.y + 1f; strike.z = at.z;
        }

        // A fire burning on (strength 0..1; size about 1 for a bonfire 3 m across or a 10 m tree)
        internal static void Burning(float x, float y, float z, float strength, float size, bool tree, bool fresh)
        {
            if (!Ready || strength <= 0.02f || emitters.Count >= 96) return;
            float dx = x - lx, dy = y - ly, dz = z - lz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d > 150f) return;
            float s = strength * (0.6f + 0.4f * Math.Min(size, 1.6f));
            emitters.Add(new Emitter { x = x, y = y, z = z, strength = s > 1f ? 1f : s, loud = s / (1f + d / 6f), tree = tree, fresh = fresh });
        }

        static void Burst(float x, float y, float z, float pitch, float level)
        {
            if (bursts.Count == 0) return;
            Voice v = bursts[nextBurst++ % bursts.Count];
            Shoot(v, x, y, z, pitch, level * BurstLevel);
            Last = "burst at " + x.ToString("0") + ", " + y.ToString("0") + ", " + z.ToString("0") + " (pitch " + pitch.ToString("0.00") + ")";
        }

        static void Shoot(Voice v, float x, float y, float z, float pitch, float level)
        {
            try
            {
                v.at.position = new Vector3(x, y, z);
                v.source.pitch = pitch; v.source.volume = Mathf.Clamp01(level * gain * Volume);
                v.source.Play(); plays++;
            }
            catch (Exception e) { Fail(e); }
        }

        static void Fail(Exception e)
        {
            failed = true; State = "failed: " + e.GetType().Name + ": " + e.Message;
            Plugin.L.LogWarning("fire sounds: " + State);
        }

        // ---- once a frame, after MonsterFire has said what burns (listener: the camera) ----
        internal static void Tick(float cx, float cy, float cz)
        {
            lx = cx; ly = cy; lz = cz;
            if (holder == null || breath == null || failed) { emitters.Clear(); return; }
            float dt = Time.unscaledDeltaTime; if (dt > 0.1f) dt = 0.1f;
            double now = Time.realtimeSinceStartup;
            try
            {
                if (Time.unscaledTime >= nextGain)
                {
                    nextGain = Time.unscaledTime + 1f;
                    gain = SliderLevel = sliders != null ? Mathf.Clamp01(sliders.volume) : 1f;
                    if (Plugin.MonsterVolume != null) gain *= Mathf.Clamp01(Plugin.MonsterVolume.Value);
                }
                if (TestBurst) { TestBurst = false; Burst(cx, cy, cz + 12f, 1f, 1f); }
                if (Off) { emitters.Clear(); breath.want = 0f; if (strike != null) strike.want = 0f; }

                // the burning fires: the loudest at the listener first; one that a voice already stands by keeps it
                for (int i = 0; i < burns.Count; i++) { burns[i].claimed = false; burns[i].want = 0f; }
                emitters.Sort((a, b) => b.loud.CompareTo(a.loud));
                for (int i = 0; i < emitters.Count; i++)
                {
                    Emitter e = emitters[i];
                    Voice mine = null;
                    for (int k = 0; k < burns.Count; k++)
                    {
                        Voice v = burns[k];
                        if (!v.claimed && v.level < 0.02f) continue;
                        float dx = v.x - e.x, dy = v.y - e.y, dz = v.z - e.z;
                        if (dx * dx + dy * dy + dz * dz < Group * Group) { mine = v; break; }
                    }
                    if (mine == null)
                    {
                        // a new fire: a silent voice, or failing that the quietest nobody has claimed yet (it moves at once)
                        float least = 1e9f;
                        for (int k = 0; k < burns.Count; k++) { Voice v = burns[k]; if (!v.claimed && v.level < least) { least = v.level; mine = v; } }
                        if (mine == null) continue;      // all five are on louder fires
                        mine.x = e.x; mine.y = e.y; mine.z = e.z;
                        if (least > 0.02f) mine.level *= 0.3f;
                    }
                    mine.claimed = true;
                    // (a voice that stands for several fires is a little louder than one fire's: half as much again at most)
                    mine.want = mine.want <= 0f ? e.strength : Math.Min(1.5f, mine.want + 0.18f * e.strength);
                    // a tree catching, near by: a rush, once a tree
                    if (e.tree && e.fresh && now - lastCatch > 0.3 && catches.Count > 0)
                    {
                        long key = ((long)Math.Round(e.x * 4f) << 24) ^ ((long)Math.Round(e.z * 4f) & 0xFFFFFF);
                        if (!caught.TryGetValue(key, out double when) || now - when > 40.0)
                        {
                            if (caught.Count > 400) caught.Clear();
                            caught[key] = now; lastCatch = now;
                            Shoot(catches[nextCatch++ % catches.Count], e.x, e.y, e.z, 0.85f + 0.3f * (float)((key & 15) / 15.0), CatchLevel * (0.6f + 0.4f * e.strength));
                            Last = "a tree catching at " + e.x.ToString("0") + ", " + e.z.ToString("0");
                        }
                    }
                }
                int fires = emitters.Count;
                emitters.Clear();

                Run(breath, BreathLevel, dt, 7f, 2.2f, now);
                if (strike != null) Run(strike, StrikeLevel, dt, 9f, 1.6f, now);
                int sounding = 0;
                for (int i = 0; i < burns.Count; i++) { Run(burns[i], BurnLevel, dt, 2.5f, 0.7f, now); if (burns[i].playing) sounding++; }
                breath.want = 0f; if (strike != null) strike.want = 0f;      // (said again every frame the fire is drawn)

                if (TestMeter && !meterFailed && Time.unscaledTime >= nextMeter)
                {
                    // (for tests, since nobody here can listen: each voice's own output, and the listener's whole mix)
                    nextMeter = Time.unscaledTime + 0.25f;
                    try
                    {
                        if (meterBuffer == null) meterBuffer = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float>(1024);
                        var sb = new System.Text.StringBuilder();
                        void Say(string name, Voice v)
                        {
                            if (v == null || !v.source.isPlaying) return;
                            v.source.GetOutputData(meterBuffer, 0);
                            sb.Append(name).Append(' ').Append(Db(meterBuffer)).Append(" dB at vol ").Append(v.source.volume.ToString("0.00")).Append("; ");
                        }
                        Say("breath", breath); Say("strike", strike);
                        for (int i = 0; i < burns.Count; i++) Say("burn" + i, burns[i]);
                        for (int i = 0; i < bursts.Count; i++) Say("burst" + i, bursts[i]);
                        for (int i = 0; i < catches.Count; i++) Say("catch" + i, catches[i]);
                        AudioListener.GetOutputData(meterBuffer, 0);
                        sb.Append("listener ").Append(Db(meterBuffer)).Append(" dB");
                        Meter = sb.ToString();
                    }
                    catch (Exception e) { meterFailed = true; Meter = "no meter: " + e.GetType().Name + ": " + e.Message; }
                }

                State = (Off ? "off; " : "") + "breath " + breath.level.ToString("0.00") + ", strike " + (strike != null ? strike.level.ToString("0.00") : "-")
                    + ", " + sounding + " of " + burns.Count + " burn voices for " + fires + " fires; sliders " + gain.ToString("0.00") + "; " + plays + " bursts";
            }
            catch (Exception e) { Fail(e); }
        }

        static string Db(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float> samples)
        {
            double sum = 0; int n = samples.Length;
            for (int i = 0; i < n; i++) { float v = samples[i]; sum += v * v; }
            double rms = Math.Sqrt(sum / Math.Max(1, n));
            return rms < 1e-6 ? "-inf" : (20.0 * Math.Log10(rms)).ToString("0.0");
        }

        // A looping voice glides to what is wanted of it, starts when it is first heard and stops when it has died away
        static void Run(Voice v, float kind, float dt, float up, float down, double now)
        {
            float rate = v.want > v.level ? up : down;
            v.level += (v.want - v.level) * (1f - (float)Math.Exp(-rate * dt));
            if (v.want <= 0f && v.level < 0.004f) v.level = 0f;
            if (v.level > 0f)
            {
                // our own fade to nothing at the voice's reach (a logarithmic rolloff never quite gets there)
                float dx = v.x - lx, dy = v.y - ly, dz = v.z - lz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                float far = (v.reach - d) / (0.35f * v.reach); far = far < 0f ? 0f : far > 1f ? 1f : far;
                v.at.position = new Vector3(v.x, v.y, v.z);
                v.source.pitch = v.pitch;
                v.source.volume = Mathf.Clamp01(v.level * kind * far * gain * Volume);
                if (!v.playing) { v.source.Play(); v.playing = true; v.startedAt = now; }
            }
            else if (v.playing) { v.source.Stop(); v.playing = false; }
        }
    }
}
