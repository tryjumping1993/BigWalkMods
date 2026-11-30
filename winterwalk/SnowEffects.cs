// Winter Walk: the snow's local effects (docs/winter-isle-snow-plan.md, stage 4), on this PC only.
//
//   - Firs shed their snow. A gust (a blizzard's wind) or a thaw (sun on snow that melts) now and then shakes one of the
//     firs within Reach of the camera, at most MaxActive at once: its branches dip and spring back (the fir shader moves
//     them, in its shadow and depth too, from the globals _BwmShedA/B), powder falls out of the crown and puffs up where
//     it lands (on the ground's height the island's build baked), and the tree keeps less snow until snowfall loads it
//     again (minutes of snow; a long time without). The firs come from the island's dressing list, so nothing runs per
//     tree: the last Most releases are two arrays of numbers.
//   - Spindrift: in a wind (a blizzard, or always a little up high) snow streams low over the ground round the camera,
//     down the prevailing wind, less among the trees.
//   - Powder from boots in deep fresh snow and from skis and boards, where a player moves over the island's snow
//     (SnowTrails tells this driver of every movement it presses into the snow).
// The particles are copies of switched-off prototypes the island's pack carries ("Snow Effects": Shed Fall, Snow Puff,
// Spindrift), in small pools; none of it is sent to anyone. Nothing airborne shows where no snow falls
// (MineDriver.Sheltered: underground, in a railway tunnel, a room, under a roof), and a teleport clears the falling snow
// so it starts afresh where the camera is now. Config SnowEffectsQuality: 0 off, 1 low, 2 normal, 3 high.
//
// Tests (the companion): get?path=WinterWalk.SnowEffects.State ; set ...TestRelease=3 (the nearest firs in front shed
// now) ; set ...ForceGust=1 (a gale: releases and spindrift; -1 lets go).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace WinterWalk
{
    public class SnowEffects : MonoBehaviour
    {
        public SnowEffects(IntPtr ptr) : base(ptr) { }

        const int Most = 12;                       // releases remembered (the fir shader's BWM_SHED_MOST)
        public static int MaxActive = 8;           // falling at once
        public static float Reach = 35f;           // metres from the camera
        public static float RechargeMinutes = 2f;  // a shed tree's snow back in this many minutes of full snowfall
        public static float DryMinutes = 3f;       // ...and in this many with none (frost: it is only a little less snow)
        public static int TestRelease;
        public static float ForceGust = -1f;
        public static string State = "not started";
        public static string Last = "";              // the last release (tests)
        public static float KeptAfter = 0.6f;        // the share of its snow a tree keeps when it sheds
        public static float Dip = 1f;                // how far branches dip (x0.25 + 0.075 a metre of the tree's height)
        public static int Releases, Puffs;
        static SnowEffects live;

        // ---- the firs (from WinterIsle.dressing) ----
        static float[] fx, fy, fz, fh, fr;         // trunk foot, height, crown radius
        static int firs;
        static Dictionary<long, List<int>> grid;   // 16 m squares
        static volatile int loadState;             // 0 not asked, 1 reading, 2 read, 3 failed
        static string loadError = "";
        const float Square = 16f;
        static long Cell(int i, int j) => ((long)i << 32) ^ (uint)j;

        // The island's tree models (WinterIsleDressing.Models): index -> height, crown radius as a share of it (0: no snow, a birch)
        static void Model(int index, out float height, out float radius)
        {
            if (index < 20) { height = 4.5f + index / 2; radius = 0.3f; }
            else if (index < 30) { height = 7f + (index - 20) / 2 * 2.5f; radius = 0.19f; }
            else if (index < 38) { height = 5.5f + (index - 30) / 2 * 1.5f; radius = 0f; }
            else { height = 9f + (index - 38) / 2 * 2.5f; radius = 0.22f; }
        }

        static void LoadFirs(string file)
        {
            try
            {
                var inv = CultureInfo.InvariantCulture;
                var x = new List<float>(); var y = new List<float>(); var z = new List<float>(); var h = new List<float>(); var r = new List<float>();
                foreach (string line in File.ReadLines(file))
                {
                    if (!line.StartsWith("fir:", StringComparison.Ordinal)) continue;
                    string[] f = line.Split('\t');
                    if (f.Length < 8) continue;
                    if (!int.TryParse(f[0].Substring(4), NumberStyles.Integer, inv, out int kind)) continue;
                    Model(kind, out float tall, out float crown);
                    if (crown <= 0f) continue;
                    if (!float.TryParse(f[1], NumberStyles.Float, inv, out float px) || !float.TryParse(f[2], NumberStyles.Float, inv, out float py)
                        || !float.TryParse(f[3], NumberStyles.Float, inv, out float pz) || !float.TryParse(f[7], NumberStyles.Float, inv, out float scale)) continue;
                    float height = tall * scale;
                    x.Add(px); y.Add(py); z.Add(pz); h.Add(height); r.Add(Math.Max(0.8f, height * crown));
                }
                var g = new Dictionary<long, List<int>>();
                for (int i = 0; i < x.Count; i++)
                {
                    long key = Cell((int)Math.Floor(x[i] / Square), (int)Math.Floor(z[i] / Square));
                    if (!g.TryGetValue(key, out List<int> list)) g[key] = list = new List<int>();
                    list.Add(i);
                }
                fx = x.ToArray(); fy = y.ToArray(); fz = z.ToArray(); fh = h.ToArray(); fr = r.ToArray(); grid = g; firs = x.Count;
                loadState = 2;
            }
            catch (Exception e) { loadError = e.GetType().Name + ": " + e.Message; loadState = 3; }
        }

        // ---- the releases ----
        struct Shed { public bool used; public int tree; public float start, kept; }
        readonly Shed[] sheds = new Shed[Most];
        Il2CppStructArray<Vector4> arrayA, arrayB;
        int idA, idB, idCount;
        bool shedShown;
        float gustDue;
        readonly System.Random random = new System.Random();

        // ---- the particles ----
        Transform protos, holder;
        readonly List<ParticleSystem> falls = new List<ParticleSystem>(), puffs = new List<ParticleSystem>();
        ParticleSystem spindrift;
        int nextFall, nextPuff;
        bool spinOn, rateFailed;
        struct Pending { public float at; public Vector3 where; public float scale; }
        readonly List<Pending> pending = new List<Pending>();
        readonly Dictionary<IntPtr, float> lastKick = new Dictionary<IntPtr, float>();
        Vector3 lastCamera;
        bool haveCamera;

        void Awake() { live = this; }

        static int Quality => Plugin.EffectsQuality == null ? 2 : Math.Max(0, Math.Min(3, Plugin.EffectsQuality.Value));

        // The island's prototypes, copied into pools (again after the island's pack is loaded anew)
        float nextBind;
        bool Bind()
        {
            if (protos != null) return true;      // (a destroyed object is == null: the pack was loaded anew)
            if (Time.unscaledTime < nextBind) return false;
            nextBind = Time.unscaledTime + 3f;
            foreach (var ps in falls) if (ps != null) Destroy(ps.gameObject);
            foreach (var ps in puffs) if (ps != null) Destroy(ps.gameObject);
            if (spindrift != null) Destroy(spindrift.gameObject);
            falls.Clear(); puffs.Clear(); spindrift = null; protos = null; spinOn = false;
            GameObject snowfall = GameObject.Find("Snowfall");
            Transform pack = snowfall != null ? snowfall.transform.parent : null;
            Transform found = pack != null ? pack.Find("Snow Effects") : null;
            if (found == null) return false;
            if (holder == null)
            {
                var go = new GameObject("Winter Walk Snow Effects");
                go.transform.SetParent(transform, false);
                holder = go.transform;
            }
            Transform fall = found.Find("Shed Fall"), puff = found.Find("Snow Puff"), drift = found.Find("Spindrift");
            for (int i = 0; fall != null && i < 8; i++) falls.Add(Copy(fall));
            for (int i = 0; puff != null && i < 14; i++) puffs.Add(Copy(puff));
            if (drift != null) { spindrift = Copy(drift); spindrift.gameObject.SetActive(false); }
            protos = found;
            Plugin.L.LogInfo("Winter Walk: snow effects ready (" + falls.Count + " falls, " + puffs.Count + " puffs, spindrift " + (spindrift != null) + ")");
            return true;
        }
        ParticleSystem Copy(Transform proto)
        {
            GameObject copy = Instantiate((UnityEngine.Object)proto.gameObject, holder).Cast<GameObject>();
            return copy.GetComponent<ParticleSystem>();
        }

        void Play(List<ParticleSystem> pool, ref int next, Vector3 where, float scale)
        {
            if (pool.Count == 0) return;
            ParticleSystem ps = pool[next];
            next = (next + 1) % pool.Count;
            Transform t = ps.transform;
            t.position = where;
            t.localScale = new Vector3(scale, scale, scale);
            ps.Play(true);
        }

        // SnowTrails: someone moved over the island's snow at this speed (metres a second)
        internal static void Moved(IntPtr who, Vector3 p, float speed)
        {
            SnowEffects me = live;
            if (me == null || !me.haveCamera || Quality == 0 || MineDriver.Sheltered) return;
            float dx = p.x - me.lastCamera.x, dz = p.z - me.lastCamera.z;
            if (dx * dx + dz * dz > 40f * 40f) return;
            float now = Time.time;
            me.lastKick.TryGetValue(who, out float last);
            float fresh = SnowClimate.FreshAt(p.x, p.z), cover = SnowClimate.CoverAt(p.x, p.z);
            Vector3 feet = new Vector3(p.x, p.y - 0.7f, p.z);
            if (speed > 4.2f)
            {
                // skis and boards throw powder from the turn: more in loose snow, more the faster
                float loose = fresh + (cover > 120f ? 15f : 0f);
                if (loose < 8f || now - last < (Quality >= 3 ? 0.09f : 0.14f)) return;
                me.lastKick[who] = now;
                me.Play(me.puffs, ref me.nextPuff, feet, Math.Min(0.45f, 0.16f + speed / 60f));      // (the puff is made for a tree's load landing: at a skier's feet, scaled up with speed to 1.3, it was a cotton-wool cloud over a metre across)
                Puffs++;
            }
            else if (Quality >= 2 && fresh > 40f && speed > 0.6f)
            {
                // boots in deep fresh powder
                if (now - last < 0.5f) return;
                me.lastKick[who] = now;
                me.Play(me.puffs, ref me.nextPuff, feet, 0.2f);
                Puffs++;
            }
        }

        void LateUpdate()
        {
            using var diag = Diag.Time("snow effects");
            try
            {
                Camera cam = Camera.main;
                bool walk = SnowClimate.Loaded && !SnowClimate.Paused && cam != null;
                Vector3 c = walk ? cam.transform.position : Vector3.zero;
                bool isle = walk && c.x > Dresser.X0 - 60f && c.x < Dresser.X1 + 60f && c.z > Dresser.Z0 - 60f && c.z < Dresser.Z1 + 60f;
                // a teleport: the falling snow starts afresh at the new place (the drivers switch it back on next frame)
                if (walk && haveCamera && (c - lastCamera).sqrMagnitude > 25f * 25f) Teleported();
                haveCamera = walk; lastCamera = c;
                int q = Quality;
                if (!isle || q == 0)
                {
                    if (spinOn && spindrift != null) { spindrift.gameObject.SetActive(false); spinOn = false; }
                    if (shedShown) { Shader.SetGlobalFloat("_BwmShedCount", 0f); Shader.SetGlobalFloat("_BwmShedActive", 0f); shedShown = false; }
                    State = !walk ? "no walk" : q == 0 ? "off (SnowEffectsQuality 0)" : "off the island";
                    return;
                }
                if (loadState == 0)
                {
                    loadState = 1;
                    string file = Path.Combine(Path.GetDirectoryName(typeof(SnowEffects).Assembly.Location) ?? "", "WinterIsle.dressing");
                    ThreadPool.QueueUserWorkItem(_ => LoadFirs(file));
                }
                bool bound = Bind();
                float now = Time.time, dt = Time.deltaTime;      // (game time: a slowed recording shows the branches dip)
                bool sheltered = MineDriver.Sheltered;
                int maxActive = q == 1 ? Math.Min(4, MaxActive) : MaxActive;

                // gusts and thaws shake the firs
                float gust = ForceGust >= 0f ? ForceGust : WeatherDriver.Blizzard;
                float thaw = SnowClimate.Sun * Math.Max(0f, 1f - c.y / 320f);
                float rate = (0.015f + 0.5f * gust + 0.05f * thaw) * (q == 1 ? 0.5f : q == 3 ? 1.3f : 1f);      // (a release a minute in calm cold, one in 15 s in full sun, two a second in a gale)
                if (loadState == 2 && !sheltered)
                {
                    gustDue += rate * dt;
                    int tests = TestRelease, want = tests; TestRelease = 0;
                    if (gustDue >= 1f) { gustDue -= 1f; want++; }
                    if (gustDue > 2f) gustDue = 2f;
                    for (int n = 0; n < want; n++) Release(cam, c, now, maxActive, n < tests);
                }
                // falling powder lands
                for (int i = pending.Count - 1; i >= 0; i--)
                    if (now >= pending[i].at) { Play(puffs, ref nextPuff, pending[i].where, pending[i].scale); Puffs++; pending.RemoveAt(i); }
                Recharge(dt, now);
                Spindrift(c, gust, sheltered, q);
                if (Time.unscaledTime >= nextState) nextState = Time.unscaledTime + 0.5f; else return;      // (a new string every frame is garbage)
                State = (loadState == 2 ? firs + " firs" : loadState == 3 ? "the firs would not read: " + loadError : "reading the firs") + (bound ? "" : ", no effects in the island's pack")
                    + "; " + Releases + " releases (" + Falling(now) + " falling, " + Used() + " remembered), " + Puffs + " puffs; spindrift " + (spinOn ? "on" : "off")
                    + "; gust " + gust.ToString("0.00") + ", thaw " + thaw.ToString("0.00") + (sheltered ? "; sheltered" : "") + "; quality " + q;
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                if (!told) { told = true; Plugin.L.LogWarning("Winter Walk: snow effects stopped: " + e.GetType().Name + ": " + e.Message); }
            }
        }
        bool told;
        float nextState;

        int Falling(float now) { int n = 0; for (int k = 0; k < Most; k++) if (sheds[k].used && now - sheds[k].start < 2f) n++; return n; }
        int Used() { int n = 0; for (int k = 0; k < Most; k++) if (sheds[k].used) n++; return n; }

        // One fir within reach, in view, still holding snow, shakes
        void Release(Camera cam, Vector3 c, float now, int maxActive, bool test)
        {
            if (Falling(now) >= maxActive) return;
            Vector3 f = cam.transform.forward; f.y = 0f;
            float fl = (float)Math.Sqrt(f.x * f.x + f.z * f.z);
            if (fl < 1e-3f) return;
            float fxn = f.x / fl, fzn = f.z / fl;
            int i0 = (int)Math.Floor((c.x - Reach) / Square), i1 = (int)Math.Floor((c.x + Reach) / Square);
            int j0 = (int)Math.Floor((c.z - Reach) / Square), j1 = (int)Math.Floor((c.z + Reach) / Square);
            var pick = new List<int>();
            int best = -1; float bestD = float.MaxValue;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    if (!grid.TryGetValue(Cell(i, j), out List<int> list)) continue;
                    foreach (int t in list)
                    {
                        float dx = fx[t] - c.x, dz = fz[t] - c.z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                        if (d > Reach || d < 3f || fh[t] < 3f) continue;      // (not saplings: too little snow to see go)
                        if ((dx * fxn + dz * fzn) / d < 0.35f) continue;      // in front of the camera
                        if (Holding(t)) continue;
                        if (SnowClimate.CoverAt(fx[t], fz[t]) < 25f && SnowClimate.FreshAt(fx[t], fz[t]) < 10f) continue;      // nothing on it to shed
                        pick.Add(t);
                        if (d < bestD) { bestD = d; best = t; }
                    }
                }
            if (pick.Count == 0) return;
            int tree = test ? best : pick[random.Next(pick.Count)];
            float toTree = Math.Max(1f, (float)Math.Sqrt((fx[tree] - c.x) * (fx[tree] - c.x) + (fz[tree] - c.z) * (fz[tree] - c.z)));
            // a slot: a free one, else the one whose tree has its snow most nearly back
            int slot = -1; float most = -1f;
            for (int k = 0; k < Most; k++)
            {
                if (!sheds[k].used) { slot = k; break; }
                if (now - sheds[k].start > 2f && sheds[k].kept > most) { most = sheds[k].kept; slot = k; }
            }
            if (slot < 0) return;
            sheds[slot] = new Shed { used = true, tree = tree, start = now, kept = KeptAfter };
            Releases++;
            Last = "fir at " + fx[tree].ToString("0.00") + ", " + fy[tree].ToString("0.00") + ", " + fz[tree].ToString("0.00") + ", " + fh[tree].ToString("0.0") + " m tall";
            // powder out of the crown, on the side towards the camera, and its puff on the ground a moment later
            float h = fh[tree], r = fr[tree];
            float side = (float)(random.NextDouble() * 2.0 - 1.0);
            Vector3 from = new Vector3(fx[tree] - (fx[tree] - c.x) / toTree * r * 0.3f + side * r * 0.3f, fy[tree] + h * 0.55f, fz[tree] - (fz[tree] - c.z) / toTree * r * 0.3f);
            Play(falls, ref nextFall, from, Math.Max(0.6f, r * 0.75f));
            float drop = h * 0.55f;
            pending.Add(new Pending { at = Time.time + (float)Math.Sqrt(2f * drop / (9.81f * 0.5f)) * 0.7f, where = new Vector3(from.x, fy[tree] + 0.15f, from.z), scale = Math.Max(0.6f, r * 0.45f) });
        }
        bool Holding(int tree) { for (int k = 0; k < Most; k++) if (sheds[k].used && sheds[k].tree == tree && sheds[k].kept < 0.9f) return true; return false; }

        // Snowfall loads the shed trees again; the shader is told where they are and how much they hold
        void Recharge(float dt, float now)
        {
            float back = dt * Math.Max(0.05f, SnowClimate.Rate) * (SnowClimate.Snowing / (RechargeMinutes * 60f) + 1f / (DryMinutes * 60f));
            if (arrayA == null)
            {
                arrayA = new Il2CppStructArray<Vector4>(Most); arrayB = new Il2CppStructArray<Vector4>(Most);
                idA = Shader.PropertyToID("_BwmShedA"); idB = Shader.PropertyToID("_BwmShedB"); idCount = Shader.PropertyToID("_BwmShedCount"); idActive = Shader.PropertyToID("_BwmShedActive");
            }
            int n = 0, active = 0;
            for (int k = 0; k < Most; k++)
            {
                if (!sheds[k].used) continue;
                if (now - sheds[k].start > 2f) sheds[k].kept += back;
                if (sheds[k].kept >= 1f) sheds[k].used = false;
                else if (now - sheds[k].start <= 2f) active++;
            }
            // (sent every frame while a tree dips, else four times a second: the snow comes back slowly)
            if (active == 0 && !shedShown && Used() == 0) return;
            if (active == 0 && now < nextSend) return;
            nextSend = now + 0.25f;
            // the dipping trees first: the shader moves vertices for those alone
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < Most; k++)
                {
                    if (!sheds[k].used || (now - sheds[k].start <= 2f) != (pass == 0)) continue;
                    int t = sheds[k].tree;
                    arrayA[n] = new Vector4(fx[t], fz[t], fr[t], Math.Min(99f, now - sheds[k].start));
                    arrayB[n] = new Vector4(fy[t], fh[t], sheds[k].kept, Dip * (0.25f + 0.075f * fh[t]));
                    n++;
                }
            if (n > 0)
            {
                Shader.SetGlobalVectorArray(idA, arrayA);
                Shader.SetGlobalVectorArray(idB, arrayB);
                shedShown = true;
            }
            else shedShown = false;
            Shader.SetGlobalFloat(idCount, n);
            Shader.SetGlobalFloat(idActive, active);
        }
        int idActive; float nextSend;

        // Snow streaming low over open ground in a wind
        void Spindrift(Vector3 c, float gust, bool sheltered, int q)
        {
            if (spindrift == null) return;
            float strength = Math.Max(gust, c.y > 250f ? 0.3f : 0f);
            if (SnowClimate.FlagsAt(c.x, c.z) == 0) strength = 0f;      // (over the sea or off the map)
            if (SnowClimate.ShelterAt(c.x, c.z) > 128) strength *= 0.25f;     // among the trees
            bool on = !sheltered && strength > 0.12f;
            if (on != spinOn) { spindrift.gameObject.SetActive(on); if (on) spindrift.Play(true); spinOn = on; }      // (the prototypes do not play on waking)
            if (!on) return;
            Transform t = spindrift.transform;
            t.position = new Vector3(c.x, c.y - 1.2f, c.z);
            t.rotation = Quaternion.Euler(0f, 45f, 0f);      // local +x down the prevailing wind, from the north-west (as the climate map's lee slopes)
            if (rateFailed) return;
            try
            {
                ParticleSystem.EmissionModule e = spindrift.emission;
                // (the rate's multiplier and the curve's float constructor are stripped from the game: a constant curve by hand)
                var curve = new ParticleSystem.MinMaxCurve();
                curve.m_Mode = ParticleSystemCurveMode.Constant;
                curve.m_ConstantMin = curve.m_ConstantMax = 650f * Math.Min(1f, strength) * (q == 1 ? 0.4f : q == 3 ? 1.6f : 1f);
                curve.m_CurveMultiplier = 1f;
                e.rateOverTime = curve;
            }
            catch (Exception) { rateFailed = true; }
        }

        void Teleported()
        {
            // the snowfall and the driving snow off: MineDriver and WeatherDriver switch them on again at once, prewarmed
            // where the camera is now (the old flakes would stay behind, and the new place stand clear for seconds)
            Transform pack = protos != null ? protos.parent : null;
            foreach (string name in new[] { "Snowfall", "Blizzard Snowfall" })
            {
                Transform t = pack != null ? pack.Find(name) : null;
                if (t != null && t.gameObject.activeSelf) t.gameObject.SetActive(false);
            }
            if (spinOn && spindrift != null) { spindrift.gameObject.SetActive(false); spinOn = false; }
            pending.Clear();
        }
    }
}
