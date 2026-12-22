// Winter Walk: the fireworks' big shells (2026-12-16; the user: "Add more firework stations at the various towers, and make
// them different colors depending on the region of the island").
//
// The game's flare launcher (the SDK's Firework Launcher: Island Gear's stations, Midnight Finale's show) sends up a flare
// that climbs for some seven seconds, tips over and, nine seconds after it was fired, bursts into a star of smoke about
// 12 m across. From another part of the island that is a few pixels, and its colour is what says where it was fired. So
// where each flare bursts, a real shell opens: 420 sparks in the launcher's own colour, some 85 m across, with a flash, light
// thrown on the snow below, and a bang that comes as much later as sound takes to get there.
//
// Nothing is sent: every PC sees the flare the host fired (the game syncs that), watches its one particle climb, and opens the
// shell where it died. The sparks are not simulated either: BWM/Firework works out where each is from the shell's age, so a
// shell is one draw and costs nothing a frame on the CPU; its mesh, material and sounds are in the Island Gear pack ("Firework
// Models", switched off).
//
// Tests and films: TestBurst k (a shell of kind k over the ground ahead of the camera, on this PC alone), TestShow (a whole
// display as text: "delay,x0,y0,z0,x1,y1,z1,climb,kind,radius,RRGGBB,RRGGBB;...": each launched from 0 and bursting at 1 after
// 'climb' seconds; 0: bursts at once; tools\trailer\film.py), State, Last, Bursts, Off; live: Radius, Gain, LightPower,
// BoomLevel, CrackleLevel. Kinds: 0 peony, 1 chrysanthemum, 2 willow, 3 ring, 4 crackle, 5 palm, 6 strobe, 7 brocade,
// 8 crossettes.
//
// 2026-12-21 (the final review of the lights: "every shell is the same ball ... there is no smoke, so a burst leaves nothing
// in the air and a second shell has nothing to light; one press is one shell"):
//  - three more kinds (BWM/Firework draws them): the strobe hangs and flashes, the brocade's gold tails fall to the ground,
//    crossettes break into crosses. A station's flare opens a peony, chrysanthemum, ring, crackle, palm, brocade or
//    crossettes; the strobe and the willow are for displays (TestShow);
//  - a bouquet a press: two or three smaller shells about the first, a third of a second to a second and a half after it,
//    in the launcher's colour, all from the flare's own seed (so every PC draws the same; nothing is sent). Bouquet 0: none;
//  - smoke: every burst is drawn once more as a dozen puffs (the shader's kind 20) that drift down the falling snow's wind
//    for eleven seconds, lit by their own shell's embers and by every later shell. Smoke 0: none; by default it follows the
//    snow effects' setting and the game's quality level;
//  - a shell whose colour is black no longer puts NaN into its real light's colour.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace WinterWalk
{
    public class Fireworks : MonoBehaviour
    {
        public Fireworks(IntPtr ptr) : base(ptr) { }

        public static bool Off;
        public static float Radius = 42f;          // a station's shell (m)
        public static float Gain = 1f;             // how bright the sparks are
        public static float SnowLight = 0.15f;    // the light a shell throws on our own surfaces a hundred metres off (BwmLamps.hlsl)
        public static float LightPower = 0.4f;     // ... and a real light's strength, for the game's own things (players, rocks): ten times this turned a rock 150 m off red, by day too
        public static float BoomLevel = 0.8f, CrackleLevel = 0.3f;
        public static int Bouquet = 3;             // live: the most smaller shells that follow a station's shell (0: one press, one shell, as before)
        public static float Smoke = -1f;           // live: the share of a burst's puffs of smoke that are drawn, 0 none .. 1 all; under 0: by the settings
        public static bool Alight;                 // a shell is throwing light now (IsleLamps: the players' shadows in it)
        public static bool Plain;                  // live, for comparing: the shells as before 2026-12-21 (each the same ball, stars of one weight, smooth trails)
        public static int TestBurst = -1;
        public static string TestShow;
        public static string State = "not started", Last = "";
        public static int Bursts;

        static readonly float[] Life = { 3.3f, 3.9f, 5.6f, 3.4f, 3.6f, 3.8f, 4.6f, 6.6f, 4.2f };
        const int Climb = 9;
        const int SmokeKind = 20;                  // the shader's kind for a burst's smoke
        const float SmokeLife = 11.5f;

        // ---- the shells being drawn ----
        sealed class Shell
        {
            public GameObject go; public MeshRenderer renderer; public MaterialPropertyBlock block;
            public bool live, climb, smoke;
            public float born, life, radius;
            public Vector3 at; public Color colour;      // (linear)
        }
        static readonly List<Shell> shells = new List<Shell>();
        // what is still to come: a burst, or a bang on its way
        struct Due { public float at; public int what, kind, seed; public float radius, climb; public Vector3 from, to; public Color a, b; }      // what: 0 a burst, 1 a climb, 2 a bang, 3 crackle
        static readonly List<Due> due = new List<Due>();

        static Transform models, holder;
        static GameObject proto;
        static AudioSource sliders;
        static int idAt, idTo, idShape, idA, idB, idNow, idGain, idFlareA, idFlareB, idFlareColA, idFlareColB, idSmoke, idWind, idPlain;
        static readonly List<AudioSource> voices = new List<AudioSource>();
        static Light lampA, lampB;
        static int generation = -1, nextBoom;
        static float nextBind, nextState;

        // ---- the launchers ----
        sealed class Launcher
        {
            public Transform t; public ParticleSystem ps; public bool own;
            public Color colour; public int hash;
            public bool flying; public float since, left; public Vector3 last, speed; public bool seen;
        }
        static readonly List<Launcher> launchers = new List<Launcher>();
        static bool looked; static float nextLook, nextPoll;
        static Il2CppStructArray<ParticleSystem.Particle> buffer;

        static void Clear()
        {
            foreach (Shell s in shells) if (s.go != null) Destroy(s.go);
            if (idFlareA != 0) { Shader.SetGlobalVector(idFlareA, Vector4.zero); Shader.SetGlobalVector(idFlareB, Vector4.zero); }
            shells.Clear(); due.Clear(); voices.Clear(); launchers.Clear();
            if (holder != null) Destroy(holder.gameObject);
            holder = null; models = null; proto = null; sliders = null; lampA = lampB = null; looked = false; nextLook = nextBind = 0f;
            Alight = false;
        }

        static bool Bind(float now)
        {
            if (proto != null && holder != null) return true;
            if (now < nextBind) return false;
            nextBind = now + 3f;
            models = WalkRuntime.PackChild("Firework Models");
            Transform shell = models != null ? models.Find("Firework Shell") : null;
            if (shell == null) { State = "no Firework Models (an older Island Gear pack, or none)"; return false; }
            proto = shell.gameObject;
            Transform boom = models.Find("Firework Sound Boom A");
            sliders = boom != null ? boom.GetComponent<AudioSource>() : null;
            holder = new GameObject("Winter Walk fireworks").transform;
            idAt = Shader.PropertyToID("_At"); idTo = Shader.PropertyToID("_To"); idShape = Shader.PropertyToID("_Shape");
            idA = Shader.PropertyToID("_ColA"); idB = Shader.PropertyToID("_ColB");
            idNow = Shader.PropertyToID("_BwmFireworkNow"); idGain = Shader.PropertyToID("_BwmFireworkGain");
            idFlareA = Shader.PropertyToID("_BwmFlareAtA"); idFlareB = Shader.PropertyToID("_BwmFlareAtB");
            idFlareColA = Shader.PropertyToID("_BwmFlareColA"); idFlareColB = Shader.PropertyToID("_BwmFlareColB");
            idSmoke = Shader.PropertyToID("_BwmFireworkSmoke"); idWind = Shader.PropertyToID("_BwmFireworkWind"); idPlain = Shader.PropertyToID("_BwmFireworkPlain");
            lampA = Lamp("Firework light A"); lampB = Lamp("Firework light B");
            return true;
        }

        static Light Lamp(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(holder, false);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point; l.shadows = LightShadows.None; l.range = 520f; l.intensity = 0f; l.enabled = false;
            l.cullingMask = ~(1 << 10);      // (not the packs' own meshes: theirs comes through the shader globals)
            return l;
        }

        static Vector4 V(Color c, float w) => new Vector4(c.r, c.g, c.b, w);

        // one shell: a burst at 'at', or (climb over 0) a comet from 'at' to 'to'
        static void Draw(Vector3 at, Vector3 to, float climb, int kind, float radius, Color a, Color b, int seed, float now)
        {
            Shell s = null;
            foreach (Shell k in shells) if (!k.live) { s = k; break; }
            if (s == null)
            {
                if (shells.Count >= 160) return;
                s = new Shell { go = Instantiate((UnityEngine.Object)proto, holder).Cast<GameObject>(), block = new MaterialPropertyBlock() };
                s.renderer = s.go.GetComponent<MeshRenderer>();
                s.renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                s.renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                shells.Add(s);
            }
            bool up = climb > 0f, smoke = !up && kind == SmokeKind;
            s.climb = up; s.smoke = smoke; s.born = now; s.life = up ? climb + 0.9f : smoke ? SmokeLife : Life[kind]; s.radius = radius; s.at = at; s.colour = a; s.live = true;
            s.go.transform.position = up ? (at + to) * 0.5f : at;      // (for the culling box only: the shader goes by _At)
            float own = (seed & 1023) / 1023f;
            s.block.SetVector(idAt, new Vector4(at.x, at.y, at.z, now));
            s.block.SetVector(idTo, new Vector4(to.x, to.y, to.z, Math.Max(climb, 0.01f)));
            s.block.SetVector(idShape, new Vector4(radius, up ? Climb : kind, own, s.life));
            s.block.SetVector(idA, V(a, 1f)); s.block.SetVector(idB, V(b, 1f));
            s.renderer.SetPropertyBlock(s.block);
            s.go.SetActive(true);
        }

        static void Open(Vector3 at, int kind, float radius, Color a, Color b, int seed, float now, Vector3 ear)
        {
            kind = kind < 0 ? 0 : kind > 8 ? 8 : kind;
            Draw(at, at, 0f, kind, radius, a, b, seed, now);
            if (SmokeShare() > 0.004f) Draw(at, at, 0f, SmokeKind, radius, a, b, seed, now);      // the smoke it leaves: the same mesh once more, a dozen puffs
            Bursts++;
            float far = (at - ear).magnitude;
            due.Add(new Due { at = now + far / 343f, what = 2, kind = kind, to = at, radius = radius, seed = seed });
            if (kind == 4 || kind == 2) due.Add(new Due { at = now + 1.2f + far / 343f, what = 3, kind = kind, to = at, radius = radius, seed = seed });
            Last = "a shell of kind " + kind + " at " + at.ToString("0") + ", " + far.ToString("0") + " m off";
        }

        // The share of a burst's puffs that are drawn: all of them unless the snow effects are set low or the game's quality is
        // (a puff is some hundreds of pixels across; under a bouquet they come to a few screens of a plain blend)
        static float SmokeShare()
        {
            if (Smoke >= 0f) return Smoke > 1f ? 1f : Smoke;
            int effects = Plugin.EffectsQuality != null ? Plugin.EffectsQuality.Value : 2;
            if (effects <= 0) return 0f;
            float share = effects == 1 ? 0.5f : 1f;
            if (QualitySettings.GetQualityLevel() <= 1) share *= 0.5f;
            return share;
        }

        // ---- the bang: the pack's sounds, as loud as the game's sliders say, a voice each ----
        static void Bang(string name, Vector3 at, float level, float pitch)
        {
            try
            {
                Transform p = models != null ? models.Find("Firework Sound " + name) : null;
                if (p == null) return;
                AudioSource v = null;
                for (int i = voices.Count - 1; i >= 0; i--) { if (voices[i] == null) { voices.RemoveAt(i); continue; } if (!voices[i].isPlaying && voices[i].gameObject.name == name) { v = voices[i]; break; } }
                if (v == null)
                {
                    if (voices.Count >= 14) return;
                    GameObject copy = Instantiate((UnityEngine.Object)p.gameObject, holder).Cast<GameObject>();
                    copy.name = name; copy.SetActive(true);
                    v = copy.GetComponent<AudioSource>();
                    v.playOnAwake = false; v.rolloffMode = AudioRolloffMode.Logarithmic; v.minDistance = 55f; v.maxDistance = 1600f;
                    voices.Add(v);
                }
                v.transform.position = at;
                v.pitch = pitch;
                v.volume = Mathf.Clamp01(level * (sliders != null ? Mathf.Clamp01(sliders.volume) : 1f));
                v.Play();
            }
            catch (Exception e) { WalkRuntime.Warn("firework sound", e); }
        }

        // ---- watching the launchers' flares ----
        static FieldInfo colourField;
        static void Look()
        {
            launchers.Clear();
            if (colourField == null) colourField = typeof(BigPuzzleSDK.PuzzleFireworkLauncher).GetField("color", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            foreach (BigPuzzleSDK.PuzzleFireworkLauncher l in UnityEngine.Object.FindObjectsOfType<BigPuzzleSDK.PuzzleFireworkLauncher>())
            {
                if (l == null) continue;
                try
                {
                    ParticleSystem ps = null;
                    foreach (Component c in l.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<PeckEffectParticleNetworked>(), true))
                    {
                        PeckEffectParticleNetworked fx = c != null ? c.TryCast<PeckEffectParticleNetworked>() : null;
                        if (fx != null && fx.targetParticleSystem != null) { ps = fx.targetParticleSystem; break; }
                    }
                    if (ps == null) continue;
                    Color c2 = colourField != null && colourField.GetValue(l) is Color got ? got : Color.white;
                    bool plain = c2.r > 0.985f && c2.g > 0.985f && c2.b > 0.985f;      // (white: the game's own flare, which all such launchers share)
                    int hash = 17;
                    foreach (char ch in l.gameObject.name) hash = (hash * 31 + ch) & 0xffffff;
                    launchers.Add(new Launcher { t = l.transform, ps = ps, own = !plain, colour = (plain ? new Color(0.25f, 0.95f, 0.65f) : c2).linear, hash = hash });
                }
                catch (Exception e) { WalkRuntime.Warn("firework launcher", e); }
            }
            looked = true;
            Plugin.L.LogInfo("Winter Walk: " + launchers.Count + " firework launchers watched");
        }

        static void Watch(float now, float dt, Vector3 ear)
        {
            bool poll = now >= nextPoll;
            if (poll) nextPoll = now + 0.2f;
            for (int i = 0; i < launchers.Count; i++)
            {
                Launcher l = launchers[i];
                if (!poll && !l.flying) continue;
                if (l.ps == null || l.t == null) { looked = false; nextLook = now + 2f; return; }
                int alive = l.ps.particleCount;
                if (!l.flying)
                {
                    if (alive == 0) continue;
                    if (!l.own && (l.ps.transform.position - l.t.position).sqrMagnitude > 9f) continue;      // (the shared flare, fired elsewhere)
                    l.flying = true; l.since = now; l.seen = false;
                }
                if (alive > 0)
                {
                    if (buffer == null) buffer = new Il2CppStructArray<ParticleSystem.Particle>(16);
                    int got = l.ps.GetParticles(buffer, buffer.Length);
                    if (got > 0)
                    {
                        ParticleSystem.Particle p = buffer[0];
                        Vector3 at = p.position;
                        if (l.ps.main.simulationSpace == ParticleSystemSimulationSpace.Local) at = l.ps.transform.TransformPoint(at);
                        if (l.seen && dt > 0f) l.speed = (at - l.last) / dt;
                        l.last = at; l.left = p.m_Lifetime; l.seen = true;
                    }
                    if (now - l.since > 30f) l.flying = false;
                    continue;
                }
                // gone: burst where it died (a flare cut short, by a reload or a puzzle's reset, had time left)
                l.flying = false;
                if (!l.seen || l.left > 0.5f || now - l.since < 3f) { Last = "a flare ended with " + l.left.ToString("0.0") + " s left: no shell"; continue; }
                int seed = l.hash + (int)(Mirror.NetworkTime.time / 25.0) * 7919;
                int[] kinds = { 0, 1, 3, 4, 5, 7, 8 };
                int kind = kinds[(seed & 0x7fffffff) % kinds.Length];
                Color heart = kind == 1 || kind == 5 ? Color.Lerp(l.colour, new Color(1f, 0.55f, 0.12f), 0.35f) : kind == 7 ? new Color(1f, 0.62f, 0.2f) : new Color(1f, 0.86f, 0.6f);
                Open(l.last, kind, Radius, l.colour, heart, seed, Time.time, ear);
                // a bouquet: two or three smaller shells about it, a little after, in the launcher's colour with white-gold
                // hearts. All from the flare's seed (the launcher's name and the shared clock's slot): the same on every PC
                int more = Math.Min(Bouquet, 2 + ((seed >> 5) & 1));
                int[] side = { 0, 1, 4, 8 };
                for (int k = 0; k < more; k++)
                {
                    int s2 = (seed * 31 + k * 977) & 0x7fffffff;
                    float around = (s2 & 1023) / 1023f * 6.2832f, off = 16f + ((s2 >> 10) & 255) / 255f * 18f;
                    var at2 = new Vector3(l.last.x + (float)Math.Cos(around) * off, l.last.y - 6f + ((s2 >> 18) & 63) / 63f * 16f, l.last.z + (float)Math.Sin(around) * off);
                    due.Add(new Due { at = Time.time + 0.35f + 0.4f * k + ((s2 >> 4) & 15) / 60f, what = 0, kind = side[(s2 >> 8) % side.Length],
                        radius = Radius * (0.45f + 0.2f * ((s2 >> 3) & 7) / 7f), to = at2, a = l.colour, b = new Color(1f, 0.86f, 0.6f), seed = s2 });
                }
                Diag.Event("firework: " + l.t.gameObject.name + " burst at " + l.last.ToString("0"));
            }
        }

        // ---- the light they throw: the two strongest colours, each from the middle of the shells that have it ----
        static void Lights(float now)
        {
            float bestW = 0f; Color best = Color.black;
            foreach (Shell s in shells)
            {
                if (!s.live || s.climb || s.smoke) continue;
                float w = Weight(s, now);
                if (w > bestW) { bestW = w; best = s.colour; }
            }
            Alight = bestW > 0.004f;
            if (bestW <= 0.004f) { Set(lampA, 0f, Vector3.zero, Color.black, idFlareA, idFlareColA); Set(lampB, 0f, Vector3.zero, Color.black, idFlareB, idFlareColB); return; }
            float wa = 0f, wb = 0f; Vector3 pa = Vector3.zero, pb = Vector3.zero; Color ca = Color.black, cb = Color.black;
            foreach (Shell s in shells)
            {
                if (!s.live || s.climb || s.smoke) continue;
                float w = Weight(s, now);
                if (w <= 0f) continue;
                float off = Math.Abs(s.colour.r - best.r) + Math.Abs(s.colour.g - best.g) + Math.Abs(s.colour.b - best.b);
                if (off < 0.5f) { wa += w; pa += s.at * w; ca += s.colour * w; } else { wb += w; pb += s.at * w; cb += s.colour * w; }
            }
            Set(lampA, wa, pa, ca, idFlareA, idFlareColA); Set(lampB, wb, pb, cb, idFlareB, idFlareColB);
        }
        static float Weight(Shell s, float now)
        {
            float age = now - s.born, p = age / s.life;
            if (age < 0f || p > 0.85f) return 0f;
            float size = s.radius / 42f;
            return size * size * (1.5f * (float)Math.Exp(-age * 8f) + 0.5f * (1f - p / 0.85f) * (1f - p / 0.85f));
        }
        static void Set(Light l, float w, Vector3 sum, Color c, int idWhere, int idColour)
        {
            bool on = w > 0.004f;
            // (a shell whose colour is black, a display's line of 000000, would divide by nothing below: NaN in the light's colour)
            if (on && Math.Max(c.r, Math.Max(c.g, c.b)) / w < 1e-4f) on = false;
            if (l.enabled != on) l.enabled = on;
            if (!on) { Shader.SetGlobalVector(idWhere, Vector4.zero); return; }
            Vector3 at = sum / w;
            Color m = c / w; float top = Math.Max(m.r, Math.Max(m.g, m.b));
            float strong = (float)Math.Sqrt(Math.Min(w, 9f)) * 1.1f;      // (many at once: more, but not as many times as bright)
            l.transform.position = at;
            l.color = new Color(m.r / top, m.g / top, m.b / top).gamma;
            l.intensity = LightPower * top * strong;
            Shader.SetGlobalVector(idWhere, new Vector4(at.x, at.y, at.z, 1f));
            float s = SnowLight * strong;
            Shader.SetGlobalVector(idColour, new Vector4(m.r * s, m.g * s, m.b * s, 1f));
        }

        static Color Hex(string s)
        {
            int v = int.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f).linear;
        }

        static void Show(string text, float now)
        {
            int n = 0;
            foreach (string one in text.Split(';'))
            {
                string[] f = one.Split(',');
                if (f.Length < 12) continue;
                float N(int i) => float.Parse(f[i], CultureInfo.InvariantCulture);
                var d = new Due { at = now + N(0), from = new Vector3(N(1), N(2), N(3)), to = new Vector3(N(4), N(5), N(6)), climb = N(7), kind = (int)N(8), radius = N(9), a = Hex(f[10]), b = Hex(f[11]), seed = 101 + 389 * n++ };
                d.what = d.climb > 0f ? 1 : 0;
                due.Add(d);
            }
            Last = "a display of " + n + " shells";
        }

        void Update()
        {
            using var diag = Diag.Time("fireworks");
            try
            {
                if (generation != WalkRuntime.Generation) { generation = WalkRuntime.Generation; Clear(); }
                float real = Time.unscaledTime, now = Time.time;
                if (Off) { if (shells.Count > 0) Clear(); State = "off"; return; }
                if (Mirror.NetworkClient.localPlayer == null) return;
                if (proto == null && !(real >= nextBind && Setup.Turn())) return;
                if (!Bind(real)) return;
                if (!looked && real >= nextLook && Setup.Turn()) { nextLook = real + 10f; Look(); }
                Camera cam = Camera.main;
                Vector3 ear = cam != null ? cam.transform.position : Vector3.zero;
                if (looked) Watch(real, Time.deltaTime, ear);
                if (TestBurst >= 0 && cam != null)
                {
                    int k = TestBurst; TestBurst = -1;
                    Vector3 ahead = cam.transform.forward; ahead.y = 0f; ahead.Normalize();
                    Open(ear + ahead * 160f + Vector3.up * 90f, k, Radius, new Color(1f, 0.13f, 0.09f).linear, new Color(0.1f, 0.95f, 0.25f).linear, Environment.TickCount, now, ear);
                }
                if (TestShow != null) { string t = TestShow; TestShow = null; Show(t, now); }
                for (int i = due.Count - 1; i >= 0; i--)
                {
                    Due d = due[i];
                    if (now < d.at) continue;
                    due.RemoveAt(i);
                    if (d.what == 0) Open(d.to, d.kind, d.radius, d.a, d.b, d.seed, now, ear);
                    else if (d.what == 1)
                    {
                        Draw(d.from, d.to, d.climb, d.kind, d.radius, d.a, Color.Lerp(d.b, new Color(1f, 0.6f, 0.2f), 0.6f), d.seed, now);
                        d.what = 0; d.at = now + d.climb; due.Add(d);
                    }
                    else if (d.what == 2)
                    {
                        string[] booms = { "Boom A", "Boom B", "Boom C" };
                        Bang(booms[nextBoom++ % 3], d.to, BoomLevel * Mathf.Clamp(d.radius / 42f, 0.5f, 1.2f), 0.93f + 0.14f * ((d.seed & 255) / 255f));
                    }
                    else Bang("Crackle", d.to, CrackleLevel, 0.95f + 0.1f * ((d.seed & 255) / 255f));
                }
                bool any = false;
                foreach (Shell s in shells)
                {
                    if (!s.live) continue;
                    if (now - s.born > s.life) { s.live = false; s.go.SetActive(false); continue; }
                    any = true;
                }
                if (any)
                {
                    Shader.SetGlobalFloat(idNow, now); Shader.SetGlobalFloat(idGain, Gain);
                    // the smoke: how many of its puffs, and the wind they drift down (the falling snow's)
                    Vector3 wind = SnowFall.WindNow;
                    Shader.SetGlobalFloat(idSmoke, Math.Max(SmokeShare(), 0.004f));
                    Shader.SetGlobalVector(idWind, new Vector4(wind.x, wind.y, wind.z, 1f));
                    Shader.SetGlobalFloat(idPlain, Plain ? 1f : 0f);
                }
                if (any || lampA.enabled || lampB.enabled) Lights(now);
                if (real >= nextState)
                {
                    nextState = real + 0.5f;
                    int live = 0, up = 0; foreach (Shell s in shells) if (s.live) live++;
                    foreach (Launcher l in launchers) if (l.flying) up++;
                    State = launchers.Count + " launchers, " + up + " flares up; " + live + " shells drawn, " + due.Count + " to come; " + Bursts + " burst so far";
                }
            }
            catch (Exception e)
            {
                WalkRuntime.Warn("fireworks", e);
                State = "error: " + e.GetType().Name + ": " + e.Message;
            }
        }
    }
}
