// Winter Walk: the snow's local effects (docs/winter-isle-snow-plan.md, stage 4), on this PC only.
//
//   - Spindrift: in a wind (a blizzard, or always a little up high) snow streams low over the ground round the camera,
//     down the prevailing wind, less among the trees.
//   - Powder from boots in deep fresh snow and from skis and boards, where a player moves over the island's snow
//     (SnowTrails tells this driver of every movement it presses into the snow).
//   - The powder and puffs of the snow that falls from the firs (TreeSnow asks for them: Powder and Puff).
// The particles are copies of switched-off prototypes the island's pack carries ("Snow Effects": Shed Fall, Snow Puff,
// Spindrift), in small pools; none of it is sent to anyone. Nothing airborne shows where no snow falls
// (MineDriver.Sheltered: underground, in a railway tunnel, a room, under a roof), and a teleport clears the falling snow
// so it starts afresh where the camera is now. Config SnowEffectsQuality: 0 off, 1 low, 2 normal, 3 high.
//
// Tests (the companion): get?path=WinterWalk.SnowEffects.State ; set ...ForceGust=1 (a gale's spindrift; -1 lets go).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    public class SnowEffects : MonoBehaviour
    {
        public SnowEffects(IntPtr ptr) : base(ptr) { }

        public static float ForceGust = -1f;
        public static string State = "not started";
        public static int Puffs, Powders;
        static SnowEffects live;

        // ---- the particles ----
        Transform protos, holder;
        readonly List<ParticleSystem> falls = new List<ParticleSystem>(), puffs = new List<ParticleSystem>();
        ParticleSystem spindrift;
        int nextFall, nextPuff;
        bool spinOn, rateFailed;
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
            for (int i = 0; fall != null && i < 28; i++) falls.Add(Copy(fall));
            for (int i = 0; puff != null && i < 32; i++) puffs.Add(Copy(puff));
            if (drift != null) { spindrift = Copy(drift); spindrift.gameObject.SetActive(false); }
            protos = found;
            Plugin.L.LogInfo("Winter Walk: snow effects ready (" + falls.Count + " falls, " + puffs.Count + " puffs, spindrift " + (spindrift != null) + ")");
            return true;
        }
        ParticleSystem Copy(Transform proto)
        {
            GameObject copy = Instantiate((UnityEngine.Object)proto.gameObject, holder).Cast<GameObject>();
            // lit by the sky, not the base island's far-off light probes: some puffs came out dark smudges, others cream
            var renderer = copy.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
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

        // TreeSnow: powder off a bough as its snow goes, and the puff where a lump lands
        internal static void Powder(Vector3 where, float scale)
        {
            SnowEffects me = live;
            if (me == null || Quality == 0 || MineDriver.Sheltered) return;
            me.Play(me.falls, ref me.nextFall, where, scale);
            Powders++;
        }
        internal static void Puff(Vector3 where, float scale)
        {
            SnowEffects me = live;
            if (me == null || Quality == 0 || MineDriver.Sheltered) return;
            me.Play(me.puffs, ref me.nextPuff, where, scale);
            Puffs++;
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
                    State = !walk ? "no walk" : q == 0 ? "off (SnowEffectsQuality 0)" : "off the island";
                    return;
                }
                bool bound = Bind();
                bool sheltered = MineDriver.Sheltered;
                float gust = ForceGust >= 0f ? ForceGust : WeatherDriver.Blizzard;
                Spindrift(c, gust, sheltered, q);
                if (Time.unscaledTime >= nextState) nextState = Time.unscaledTime + 0.5f; else return;      // (a new string every frame is garbage)
                State = (bound ? "" : "no effects in the island's pack; ") + Powders + " powders, " + Puffs + " puffs; spindrift " + (spinOn ? "on" : "off")
                    + "; gust " + gust.ToString("0.00") + (sheltered ? "; sheltered" : "") + "; quality " + q;
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                if (!told) { told = true; Plugin.L.LogWarning("Winter Walk: snow effects stopped: " + e.GetType().Name + ": " + e.Message); }
            }
        }
        bool told;
        float nextState;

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
        }
    }
}
