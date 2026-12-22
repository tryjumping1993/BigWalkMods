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
//
// 2026-12-21 (the final review of the edition's shaders), two things more:
//
// THE LAMPS AS GLOBALS. A mesh drawn forward takes four real lights, chosen for the whole mesh. La Carreta hangs over
// twenty lamps in one hall drawn as two meshes, the pizzeria has three room meshes: most lamps lit nothing of the rooms,
// which were lit by a flat "room light" and a highlight from a direction no lamp hangs in. So, as IsleLamps does for the
// island's lamps, the 24 lamps nearest the camera are handed to our shaders as globals (_BwmRoomA/C, _BwmRoomCount,
// _BwmRoomReach, _BwmRoomTune: unity/Assets/Shaders/BwmRooms.hlsl), and BWM/Picture lights itself from every one of them
// within reach, with a highlight from each, and leaves the same lamps' real lights out of its own list. Not the "baked"
// lamps (the warehouse's light is in its surfaces already). A lamp whose marker says "indoor" (the restaurants' builders
// say it of the lamps inside their walls) lights only what is drawn as a room: the lamps have no shadows, and twenty of
// them a metre inside a wall would lay warm pools on the outside of it. Where the lamps count, the room's flat light is cut
// to Fill of itself (it is only the fill now); beyond the reach, and with NoGlobals, everything is as it was. The real
// lights stay as they are for everything else (players, the game's things, our other shaders). Only materials that ask
// (BWM/Picture's _Lamps: the restaurants') take the lamps this way.
//
// DIM. Another driver can turn lamps down by the start of their marker's name: CrystalDriver dims the Crystal Cavern's
// "Room Light Cavern Great k" with the great crystal it stands for, so a crystal that has been shot out no longer colours
// the players and the altar beside it.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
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

        // ---- the lamps as globals (live, with the companion) ----
        public const int Most = 24;                 // (the shaders' arrays hold 24)
        public static bool NoGlobals;               // true: none handed over; BWM/Picture is lit as before 2026-12-21 (four real lights a mesh, the flat room light whole)
        public static int Count = Most;             // fewer, for tests
        public static float Reach = 70f;            // how far from the camera lamps are handed over (the real lights' own distance)
        public static float Fade = 8f;              // ... fading in over the last of it
        public static float LampShare = 1f;         // the handed lamps' strength on BWM/Picture
        public static float Fill = 0.65f;           // how much of a room's flat light stays where its lamps count (1: all of it, as before)
        public static float ShineCap = 1.2f;        // the hold on BWM/Picture's highlights (the bloom washed players out once: keep it low)
        public static float GlassMirror = 1f;       // how much sky the restaurants' window panes mirror, seen from outside
        public static string Handed = "none";       // what was handed over last
        // the summit's restaurants (each pack's own box, as Plugin.cs has them): their window panes mirror the sky only while
        // this PC's camera is outside them
        static readonly string[] Walled = { "Indoors Pizzeria", "Indoors Carreta" };

        // ---- dimming by name (other drivers) ----
        static readonly Dictionary<string, float> dims = new Dictionary<string, float>();
        static int dimVersion;
        // Lamps whose marker's name starts with 'prefix' at 'share' of their light (1: whole), until said otherwise
        public static void Dim(string prefix, float share)
        {
            if (dims.TryGetValue(prefix, out float was) ? Math.Abs(was - share) < 0.002f : Math.Abs(share - 1f) < 0.002f) return;
            dims[prefix] = share;
            dimVersion++;
        }

        readonly List<Light> lights = new List<Light>();
        readonly List<Vector3> places = new List<Vector3>();
        readonly List<float> ranges = new List<float>(), powers = new List<float>();
        readonly List<bool> byNight = new List<bool>(), baked = new List<bool>();
        readonly List<string> names = new List<string>();
        readonly List<Transform> rooms = new List<Transform>();
        // (plain numbers for the ten-times-a-second pass: where, the colour as linear numbers, whether its marker says "indoor", how dimmed)
        float[] ax = new float[0], ay, az, cr, cg, cb, dimOf;
        bool[] inRoom;
        float setIntensity = 1f, setRange = 1f, setNight = -1f, setBaked = -1f;
        float nextLook, nextCheck, nextHand, eyeIn;
        int dimSeen = -1;
        bool found, globalsSet;
        int idA, idC, idCount, idReach, idTune;
        Il2CppStructArray<Vector4> arrayA, arrayC;
        readonly int[] near = new int[Most + 1];
        readonly float[] nearD = new float[Most + 1];

        static float Linear(float v) => v <= 0.04045f ? v / 12.92f : (float)Math.Pow((v + 0.055f) / 1.055f, 2.4);
        static float Smooth(float t) { t = t < 0f ? 0f : t > 1f ? 1f : t; return t * t * (3f - 2f * t); }

        void Find()
        {
            foreach (Light l in lights) if (l != null) Destroy(l.gameObject);
            lights.Clear(); places.Clear(); ranges.Clear(); powers.Clear(); byNight.Clear(); baked.Clear(); names.Clear(); rooms.Clear();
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
                    if (m == null) continue;
                    string name = m.name;
                    if (name.StartsWith("Room Light")) marks.Add(m);
                    else if (name.StartsWith("Indoors ")) foreach (string walled in Walled) if (name == walled) rooms.Add(m);
                }
            }
            var linear = new List<Vector3>();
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
                names.Add(t.name);
                linear.Add(new Vector3(Linear(colour.r), Linear(colour.g), Linear(colour.b)));      // (a light's colour is asked for as sRGB; a shader's as it is used)
            }
            int count = lights.Count;
            ax = new float[count]; ay = new float[count]; az = new float[count]; cr = new float[count]; cg = new float[count]; cb = new float[count];
            dimOf = new float[count]; inRoom = new bool[count];
            int walledIn = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = places[i];
                ax[i] = p.x; ay[i] = p.y; az[i] = p.z; cr[i] = linear[i].x; cg[i] = linear[i].y; cb[i] = linear[i].z; dimOf[i] = 1f;
                if (names[i].EndsWith(" indoor", StringComparison.Ordinal) || names[i].Contains(" indoor ")) { inRoom[i] = true; walledIn++; }
            }
            dimSeen = -1;
            setIntensity = Intensity; setRange = Range; setBaked = Baked;
            found = count > 0;
            State = found ? count + " room lights" + (walledIn > 0 ? " (" + walledIn + " marked indoor)" : "") : "no room lights in the loaded packs";
            if (found) Plugin.L.LogInfo("Winter Walk: " + State);
        }

        static bool InBox(Transform box, Vector3 p)
        {
            Vector3 q = box.InverseTransformPoint(p);
            return Math.Abs(q.x) < 0.5f && Math.Abs(q.y) < 0.5f && Math.Abs(q.z) < 0.5f;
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

        float Bright(int i, float nightNow) => powers[i] * Intensity * (baked[i] ? Baked : 1f) * (byNight[i] ? nightNow : 1f) * dimOf[i];

        // the dims other drivers asked for, on the lamps whose names they fit (only those whose share has changed are touched)
        void ApplyDims()
        {
            dimSeen = dimVersion;
            float nightNow = WeatherDriver.Night;
            for (int i = 0; i < dimOf.Length; i++)
            {
                float share = 1f;
                foreach (KeyValuePair<string, float> kv in dims) if (names[i].StartsWith(kv.Key, StringComparison.Ordinal)) share *= kv.Value;
                if (Math.Abs(share - dimOf[i]) < 0.001f) continue;
                dimOf[i] = share;
                if (lights[i] != null) lights[i].intensity = Bright(i, nightNow);
            }
        }

        void Insert(int who, float d, int want, ref int have)
        {
            int at = have < want + 1 ? have : want + 1;
            while (at > 0 && nearD[at - 1] > d) at--;
            if (at > want) return;
            int last = have < want + 1 ? have : want;
            for (int k = last; k > at; k--) { near[k] = near[k - 1]; nearD[k] = nearD[k - 1]; }
            near[at] = who; nearD[at] = d;
            if (have < want + 1) have++;
        }

        void ClearGlobals()
        {
            if (!globalsSet) return;
            Shader.SetGlobalFloat(idCount, 0f);
            Shader.SetGlobalVector(idReach, new Vector4(0f, 1f, 0f, 0f));
            globalsSet = false;
            Handed = "none";
        }

        // The lamps nearest the camera, to our shaders (ten times a second)
        void Hand(Camera cam, float nightNow, float step)
        {
            if (arrayA == null)
            {
                idA = Shader.PropertyToID("_BwmRoomA"); idC = Shader.PropertyToID("_BwmRoomC"); idCount = Shader.PropertyToID("_BwmRoomCount");
                idReach = Shader.PropertyToID("_BwmRoomReach"); idTune = Shader.PropertyToID("_BwmRoomTune");
                arrayA = new Il2CppStructArray<Vector4>(Most); arrayC = new Il2CppStructArray<Vector4>(Most);
            }
            Shader.SetGlobalVector(idTune, new Vector4(LampShare, Fill, ShineCap, GlassMirror));
            if (NoGlobals || cam == null || !found) { ClearGlobals(); return; }
            Vector3 eye = cam.transform.position;
            float ex = eye.x, ey = eye.y, ez = eye.z;
            int want = Count < 0 ? 0 : Count > Most ? Most : Count, have = 0;
            float reach = Reach, reach2 = reach * reach;
            for (int i = 0; i < ax.Length; i++)
            {
                if (baked[i] || (byNight[i] && nightNow < 0.01f)) continue;
                float dx = ax[i] - ex, dz = az[i] - ez;
                if (dx > reach || dx < -reach || dz > reach || dz < -reach) continue;
                float dy = ay[i] - ey, d = dx * dx + dy * dy + dz * dz;
                if (d > reach2) continue;
                Insert(i, d, want, ref have);
            }
            // is this PC's camera in one of the walled rooms? (their window panes mirror the sky only seen from outside)
            float inside = 0f;
            foreach (Transform room in rooms) if (room != null && InBox(room, eye)) { inside = 1f; break; }
            float ease = step * 2.5f;
            eyeIn = inside > eyeIn ? Math.Min(inside, eyeIn + ease) : Math.Max(inside, eyeIn - ease);
            int chosen = have < want ? have : want;
            if (chosen == 0 && !globalsSet && eyeIn <= 0f) { Handed = "none within " + reach.ToString("0") + " m"; return; }
            // (with more than fit within reach, the first one left out sets where the light fades to nothing, as the Christmas lights')
            float cutoff = have > want ? (float)Math.Sqrt(nearD[want]) : reach, fade = Math.Max(Fade, 0.1f);
            var a = new Vector4(); var c = new Vector4();
            for (int k = 0; k < chosen; k++)
            {
                int i = near[k];
                float range = Math.Max(ranges[i] * Range, 0.1f);
                float strength = powers[i] * Intensity * (byNight[i] ? nightNow : 1f) * dimOf[i] * Smooth((cutoff - (float)Math.Sqrt(nearD[k])) / fade);
                a.x = ax[i]; a.y = ay[i]; a.z = az[i]; a.w = 1f / (range * range);
                c.x = cr[i] * strength; c.y = cg[i] * strength; c.z = cb[i] * strength; c.w = inRoom[i] ? 1f : 0f;
                arrayA[k] = a; arrayC[k] = c;
            }
            Shader.SetGlobalVectorArray(idA, arrayA);
            Shader.SetGlobalVectorArray(idC, arrayC);
            Shader.SetGlobalFloat(idCount, chosen);
            Shader.SetGlobalVector(idReach, new Vector4(chosen > 0 ? cutoff : 0f, fade, eyeIn, 0f));
            globalsSet = chosen > 0 || eyeIn > 0f;      // (with none left and the camera outside, that was the last word)
            Handed = chosen + " lamps within " + cutoff.ToString("0") + " m" + (eyeIn > 0.5f ? ", the camera in a walled room" : "");
        }

        void Update()
        {
            using var diag = Diag.Time("lights");
            try
            {
                Looks.Tick();      // (the other shaders' live numbers: Looks.cs)
                if (!found)
                {
                    if (globalsSet) ClearGlobals();
                    if (Time.unscaledTime < nextLook || !Setup.Turn()) return;
                    nextLook = Time.unscaledTime + 5f;
                    Find();
                    return;
                }
                if (dimSeen != dimVersion) ApplyDims();
                float now = Time.unscaledTime;
                if (now >= nextHand)
                {
                    float step = now - nextHand + 0.1f;
                    nextHand = now + 0.1f;
                    Hand(Camera.main, WeatherDriver.Night, step > 1f ? 1f : step);
                }
                if (now < nextCheck) return;
                nextCheck = now + 0.5f;
                Camera cam = Camera.main;
                Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;
                float nightNow = WeatherDriver.Night;
                bool rescale = setIntensity != Intensity || setRange != Range || setBaked != Baked, nightMoved = Math.Abs(nightNow - setNight) > 0.005f;
                for (int i = 0; i < lights.Count; i++)
                {
                    if (lights[i] == null) { found = false; return; }
                    bool on = cam != null && (places[i] - eye).sqrMagnitude < 70f * 70f && (!byNight[i] || nightNow > 0.01f);
                    if (lights[i].enabled != on) lights[i].enabled = on;
                    if (rescale || (byNight[i] && nightMoved)) { lights[i].intensity = Bright(i, nightNow); lights[i].range = ranges[i] * Range; }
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
