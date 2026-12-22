// Winter Walk: real light for rooms in the packs.
//
// A pack marks where its lamps hang with empty objects named "Room Light <anything>" (the summit pizzeria's pendant
// lamps, its kitchen tubes). This puts a point light at each, lit only while this player's camera is within 70 m, so
// a room is lit from its own lamps rather than only by its glowing shades. The pack's BWM/Picture and BWM/Snowy
// materials take the lights. The marker's name says what light: a six-digit hex colour (sRGB), then its range and its
// intensity, as in "Room Light 3 FFBE78 4.5 1.6"; without them it is warm (or "cold": a cool white tube light; "red":
// an exit sign's glow) at the default range and intensity. Intensity and Range scale every light live. A marker with
// "Night" in its name is an outdoor lamp: lit only as far as it is night (WeatherDriver.Night), as the island's
// lamps are (the gear stations' lamps).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    public class RoomLights : MonoBehaviour
    {
        public RoomLights(IntPtr ptr) : base(ptr) { }

        public static string State = "not loaded";
        public static float Intensity = 1f, Range = 1f;      // multipliers, can be set live with the companion
        // a "baked" lamp's real light (it lights the players and the game's things, not our surfaces, which have its light
        // baked in) at this share of its marker's intensity (2026-12-12, the user: "The bloom is too strong on characters,
        // washing them out"; in the prop hunt warehouse a player's hands glowed white-yellow with a halo under the tube lamps
        // over the pick modules' aisles, and looked as they do outdoors at a quarter: the warehouse's own surfaces, lit by the
        // bake, were not changed by it either way); live
        public static float Baked = 0.25f;

        readonly List<Light> lights = new List<Light>();
        readonly List<Vector3> places = new List<Vector3>();
        readonly List<float> ranges = new List<float>(), powers = new List<float>();
        readonly List<bool> byNight = new List<bool>(), baked = new List<bool>();
        float setIntensity = 1f, setRange = 1f, setNight = -1f, setBaked = -1f;
        float nextLook, nextCheck;
        bool found;

        void Find()
        {
            foreach (Light l in lights) if (l != null) Destroy(l.gameObject);
            lights.Clear(); places.Clear(); ranges.Clear(); powers.Clear(); byNight.Clear(); baked.Clear();
            FireDriver.ForgetHearths();      // (fire)
            // the packs' objects only (the markers are in the puzzles), not every object in the world: that took 145 ms of
            // the frame after joining a walk, and with the island dressed the world holds half a million more
            var marks = new List<Transform>();
            foreach (BigPuzzleSDK.PuzzleSDK sdk in WalkRuntime.Roots())
            {
                if (sdk == null) continue;
                foreach (Component c in sdk.transform.root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Transform>(), false))
                {
                    Transform m = c != null ? c.TryCast<Transform>() : null;
                    if (m != null && m.name.StartsWith("Room Light")) marks.Add(m);
                }
            }
            foreach (Transform t in marks)
            {
                if (t == null) continue;
                var go = new GameObject("Lamp for " + t.name);
                go.transform.position = t.position;
                Light light = go.AddComponent<Light>();
                light.type = LightType.Point;
                string n = t.name.ToLowerInvariant();
                Color colour = n.Contains("cold") ? new Color(0.88f, 0.93f, 1f) : n.Contains("red") ? new Color(1f, 0.2f, 0.15f) : new Color(1f, 0.78f, 0.5f);
                float range = n.Contains("red") ? 3f : 7.5f, power = n.Contains("red") ? 0.8f : 2.2f;
                int numbers = 0;
                string[] words = t.name.Split(' ');
                for (int w = 2; w < words.Length; w++)
                {
                    string word = words[w];
                    if (word.Length == 6 && IsHex(word))
                        colour = new Color(Convert.ToInt32(word.Substring(0, 2), 16) / 255f, Convert.ToInt32(word.Substring(2, 2), 16) / 255f, Convert.ToInt32(word.Substring(4, 2), 16) / 255f);
                    else if (word.IndexOf('.') >= 0 && float.TryParse(word, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f))
                    {
                        if (numbers == 0) range = f; else power = f;
                        numbers++;
                    }
                }
                light.color = colour;
                light.range = range * Range;
                bool night = n.Contains("night"), isBaked = n.Contains(" baked");
                light.intensity = power * Intensity * (isBaked ? Baked : 1f) * (night ? WeatherDriver.Night : 1f);
                ranges.Add(range); powers.Add(power); byNight.Add(night); baked.Add(isBaked);
                light.shadows = LightShadows.None;
                // "baked": the pack has this lamp's light baked into its own surfaces (Prop Hunt's warehouse, BWM/Warehouse):
                // the real light leaves our layer out (as IsleLamps' do) and lights only the game's own things, players first
                if (isBaked) light.cullingMask = ~(1 << 10);
                light.enabled = false;
                lights.Add(light);
                places.Add(t.position);
                if (!night && !isBaked && (n.Contains("hearth") || n.Contains("flame") || n.Contains("candle"))) FireDriver.Hearth(light, power, t.position);      // (fire) a fire's lamp flickers (FireLights.cs)
            }
            setIntensity = Intensity; setRange = Range; setBaked = Baked;
            found = lights.Count > 0;
            State = found ? lights.Count + " room lights" : "no room lights in the loaded packs";
            if (found) Plugin.L.LogInfo("Winter Walk: " + State);
        }

        static bool IsHex(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex) return false;
            }
            return true;
        }

        void Update()
        {
            using var diag = Diag.Time("lights");
            try
            {
                if (!found)
                {
                    if (Time.unscaledTime < nextLook || !Setup.Turn()) return;
                    nextLook = Time.unscaledTime + 5f;
                    Find();
                    return;
                }
                if (Time.unscaledTime < nextCheck) return;
                nextCheck = Time.unscaledTime + 0.5f;
                Camera cam = Camera.main;
                Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;
                float nightNow = WeatherDriver.Night;
                bool rescale = setIntensity != Intensity || setRange != Range || setBaked != Baked, nightMoved = Math.Abs(nightNow - setNight) > 0.005f;
                for (int i = 0; i < lights.Count; i++)
                {
                    if (lights[i] == null) { found = false; return; }
                    bool on = cam != null && (places[i] - eye).sqrMagnitude < 70f * 70f && (!byNight[i] || nightNow > 0.01f);
                    if (lights[i].enabled != on) lights[i].enabled = on;
                    if (rescale || (byNight[i] && nightMoved)) { lights[i].intensity = powers[i] * Intensity * (baked[i] ? Baked : 1f) * (byNight[i] ? nightNow : 1f); lights[i].range = ranges[i] * Range; }
                }
                setIntensity = Intensity; setRange = Range; setNight = nightNow; setBaked = Baked;
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                found = false;
                nextLook = Time.unscaledTime + 30f;
            }
        }
    }
}
