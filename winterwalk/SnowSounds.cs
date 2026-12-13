// Winter Walk: footsteps in the snow (2026-12-13; the user, of the Winter Isle's footsteps, which were the game's concrete:
// "It should sound slightly muddled and bassy, like walking on soft powder").
//
// The game picks every player's footstep sounds by the physics material of the collider under them: its
// FootstepAudioReferences ("default footstep sound references") holds 47 sets, from sand to marble, each a material and
// seven containers (walk, run, jump, land, stop, sit, stand) and a slide, and plays DefaultFootstepSounds, concrete, on a
// collider with no material, which is what the island's ground had. It looks the set up in _footstepSoundLookup, a table it
// fills from its list when it loads, so a set has to go into that table to be found.
//
// This gives the island's snow ("Island ..." tiles, "Piste Sheet"s, "Shed Lids") a physics material of its own, "audio
// snow", with Unity's default friction and bounce (0.6, 0.6, 0, averaged): what a collider with none has, so nothing slides
// or bounces any differently on it. And it adds a set for it made of the game's own kinds of things: copies of a soft set's
// containers ("audio moss", else "audio grass", "audio sands dry": their volume ranges, voice limits and cooldowns) holding
// copies of that set's cues (its "footstep" bus, attenuation and the rest, so the game's sliders and mixing apply), each
// with one of our clips (tools\snowstepsound.py; the island's pack carries them on switched-off AudioSources under "Snow
// Effects/Snow Steps"). The slide and the hand's slide stay the template's. The game then plays them itself, with its own
// step timing, for every player on the island's snow, on every PC; nothing is sent.
//
// Tests (the companion): SnowSounds.State, Last; Gain (the steps' volume against the template's, live); TestMeter (Meter:
// what the listener hears, now and the loudest of the last second, in dB); TestStep (a step played at the camera);
// Off (the island's colliders back to no material: concrete again). The companion's footsteps command names the set a
// player is using. Config [General] SnowFootsteps.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace WinterWalk
{
    internal static class SnowSounds
    {
        public static bool Off;
        public static float Gain = 1f;
        public static bool TestMeter;
        public static int TestStep;            // 1 walk, 2 run, 3 jump, 4 land, 5 stop, 6 sit, 7 stand: one played at the camera
        public static bool TestSync;           // a landing's thump at the camera and the screen white for two frames, in the same frame (lines up a clip's sound and picture)
        internal static int Flash;             // frames of white still to draw (SnowCoatDriver.OnGUI)
        public static string Template = "audio moss";
        public static string State = "not set up", Last = "", Meter = "";
        public static int Colliders;

        static PhysicsMaterial snow;
        static FootstepAudioReferences refs;
        static FootstepAudioReferences.FootstepSoundData data;
        static readonly List<AudioRandomContainer> made = new List<AudioRandomContainer>();
        static readonly List<float> baseMin = new List<float>(), baseMax = new List<float>();
        static readonly List<Collider> given = new List<Collider>();
        static float appliedGain = -1f, nextLook, nextCheck, nextState;
        static bool failed, assigned;

        static readonly string[] Kinds = { "SnowWalk", "SnowRun", "SnowJump", "SnowLand", "SnowStop", "SnowSit", "SnowStand" };

        internal static void Tick()
        {
            if (TestMeter) { try { Metering(Time.unscaledTime); } catch (Exception e) { TestMeter = false; Meter = "no meter: " + e.Message; } }      // (whether the steps are ours or not: the game's own to compare)
            bool want = !Off && !failed && (Plugin.SnowFootsteps == null || Plugin.SnowFootsteps.Value) && SnowTrails.InWalk;
            if (!want)
            {
                if (assigned) Unassign();
                if (Time.unscaledTime >= nextState) { nextState = Time.unscaledTime + 0.5f; State = Off ? "off" : failed ? State : !SnowTrails.InWalk ? "no walk" : "off (config: [General] SnowFootsteps)"; }
                return;
            }
            try
            {
                float now = Time.unscaledTime;
                if (data == null || snow == null)
                {
                    if (now < nextLook || !WalkRuntime.CanDiscover || !Setup.Turn()) return;
                    nextLook = now + 5f;
                    Build();
                    return;
                }
                if (appliedGain != Gain) ApplyGain();
                if (!assigned || now >= nextCheck)
                {
                    nextCheck = now + 5f;
                    if (!assigned || Stale()) { if (Setup.Turn()) Assign(); }
                }
                if (TestStep > 0) { int k = TestStep; TestStep = 0; PlayTest(k); }
                if (TestSync) { TestSync = false; Sync(); }
                if (now >= nextState)
                {
                    nextState = now + 0.5f;
                    State = "snow steps on " + Colliders + " colliders (" + made.Count + " containers from \"" + Template + "\", gain " + Gain.ToString("0.00") + ")";
                }
            }
            catch (Exception e)
            {
                failed = true;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: snow footsteps " + State);
                try { Unassign(); } catch (Exception) { }
            }
        }

        // ---- the set ----
        static void Build()
        {
            // our clips, by kind
            Transform holder = WalkRuntime.PackChild("Snow Effects");
            Transform steps = holder != null ? holder.Find("Snow Steps") : null;
            if (steps == null) { State = "waiting for the island's pack (Snow Effects/Snow Steps)"; return; }
            var clips = new Dictionary<string, List<AudioClip>>();
            for (int i = 0; i < steps.childCount; i++)
            {
                Transform c = steps.GetChild(i);
                AudioSource src = c.GetComponent<AudioSource>();
                if (src == null || src.clip == null) continue;
                string name = c.name;
                int cut = name.Length; while (cut > 0 && char.IsDigit(name[cut - 1])) cut--;
                string kind = name.Substring(0, cut);
                if (!clips.TryGetValue(kind, out List<AudioClip> list)) clips[kind] = list = new List<AudioClip>();
                list.Add(src.clip);
            }
            foreach (string kind in Kinds) if (!clips.ContainsKey(kind)) { State = "the island's pack has no " + kind + " sounds"; failed = true; return; }

            // the game's footstep references and a soft set to copy
            FootstepSound fs = UnityEngine.Object.FindObjectOfType<FootstepSound>();
            if (fs == null || fs.AssetReferences == null) { State = "waiting for a player's footsteps"; return; }
            refs = fs.AssetReferences;
            FootstepAudioReferences.FootstepSoundData t = null;
            foreach (string want in new[] { Template, "audio grass", "audio sands dry" })
            {
                foreach (FootstepAudioReferences.FootstepSoundData d in refs.FootstepSounds)
                    if (d != null && d.Material != null && d.Material.name == want && d.WalkSound != null) { t = d; Template = want; break; }
                if (t != null) break;
            }
            if (t == null) { State = "no soft footstep set in the game to copy"; failed = true; return; }

            // the snow's own physics material: what a collider with none has (nothing moves any differently on it)
            try { snow = new PhysicsMaterial(); }
            catch (Exception) { snow = UnityEngine.Object.Instantiate((UnityEngine.Object)t.Material).Cast<PhysicsMaterial>(); }
            snow.name = "audio snow";
            snow.dynamicFriction = 0.6f; snow.staticFriction = 0.6f; snow.bounciness = 0f;
            snow.frictionCombine = PhysicsMaterialCombine.Average; snow.bounceCombine = PhysicsMaterialCombine.Average;
            snow.hideFlags = HideFlags.HideAndDontSave;

            made.Clear(); baseMin.Clear(); baseMax.Clear();
            var set = new FootstepAudioReferences.FootstepSoundData();
            set.Material = snow;
            set.WalkSound = Make(t.WalkSound, clips["SnowWalk"], "walk", 0.94f, 1.06f);
            set.RunSound = Make(t.RunSound ?? t.WalkSound, clips["SnowRun"], "run", 0.94f, 1.06f);
            set.JumpSound = Make(t.JumpSound ?? t.WalkSound, clips["SnowJump"], "jump", 0.95f, 1.05f);
            set.LandSound = Make(t.LandSound ?? t.WalkSound, clips["SnowLand"], "land", 0.95f, 1.05f);
            set.StopSound = Make(t.StopSound ?? t.WalkSound, clips["SnowStop"], "stop", 0.95f, 1.05f);
            set.SitSound = Make(t.SitSound ?? t.WalkSound, clips["SnowSit"], "sit", 0.96f, 1.04f);
            set.StandSound = Make(t.StandSound ?? t.WalkSound, clips["SnowStand"], "stand", 0.96f, 1.04f);
            set.SlidingSound = t.SlidingSound;
            set.HandSlideSound = t.HandSlideSound;
            // into the game's table (what it looks the set up in) and its list (what it fills the table from)
            refs._footstepSoundLookup[snow] = set;
            var old = refs.FootstepSounds;
            var list2 = new Il2CppReferenceArray<FootstepAudioReferences.FootstepSoundData>(old.Length + 1);
            for (int i = 0; i < old.Length; i++) list2[i] = old[i];
            list2[old.Length] = set;
            refs.FootstepSounds = list2;
            data = set;
            appliedGain = -1f;
            Last = "made the snow's footstep set from \"" + Template + "\": " + made.Count + " containers, " + CountClips(clips) + " clips";
            Plugin.L.LogInfo("Winter Walk: footsteps: " + Last);
        }
        static int CountClips(Dictionary<string, List<AudioClip>> clips) { int n = 0; foreach (var kv in clips) n += kv.Value.Count; return n; }

        // A copy of one of the game's containers holding copies of its first cue, one for each of our clips
        static AudioRandomContainer Make(AudioRandomContainer template, List<AudioClip> clips, string kind, float minPitch, float maxPitch)
        {
            if (template == null || template.Cues == null || template.Cues.Length == 0) throw new InvalidOperationException("the template's " + kind + " container has no cues");
            AudioRandomContainer c = UnityEngine.Object.Instantiate((UnityEngine.Object)template).Cast<AudioRandomContainer>();
            c.name = "snow_" + kind + "_random";
            c.hideFlags = HideFlags.HideAndDontSave;
            SoundCue cue0 = template.Cues[0];
            var cues = new Il2CppReferenceArray<SoundCue>(clips.Count);
            for (int i = 0; i < clips.Count; i++)
            {
                SoundCue cue = UnityEngine.Object.Instantiate((UnityEngine.Object)cue0).Cast<SoundCue>();
                cue.name = clips[i].name + "_cue";
                cue.hideFlags = HideFlags.HideAndDontSave;
                cue._clip = clips[i];
                cue._loop = false;
                cues[i] = cue;
            }
            c.Cues = cues;
            c._lastIndex = -1;
            c._minPitch = minPitch; c._maxPitch = maxPitch;
            made.Add(c); baseMin.Add(template._minVolume); baseMax.Add(template._maxVolume);
            return c;
        }

        static void ApplyGain()
        {
            for (int i = 0; i < made.Count; i++)
            {
                if (made[i] == null) continue;
                made[i]._minVolume = Math.Min(1f, baseMin[i] * Gain);
                made[i]._maxVolume = Math.Min(1f, baseMax[i] * Gain);
            }
            appliedGain = Gain;
        }

        // ---- the island's snow ----
        static bool IsSnow(string n) => n.StartsWith("Island ", StringComparison.Ordinal) || n.StartsWith("Piste Sheet", StringComparison.Ordinal) || n == "Shed Lids";

        static void Assign()
        {
            given.Clear();
            foreach (var sdk in WalkRuntime.Roots())
            {
                Transform root = sdk != null ? sdk.transform.root : null;
                if (root == null) continue;
                foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<MeshCollider>(), true))
                {
                    MeshCollider mc = c != null ? c.TryCast<MeshCollider>() : null;
                    if (mc == null || !IsSnow(mc.name)) continue;
                    if (mc.sharedMaterial != null && mc.sharedMaterial != snow) continue;      // (one with a material of its own keeps it)
                    if (mc.sharedMaterial != snow) mc.sharedMaterial = snow;
                    given.Add(mc);
                }
            }
            Colliders = given.Count;
            assigned = given.Count > 0;
            Last = "the snow's material on " + given.Count + " colliders";
        }

        static bool Stale()
        {
            if (given.Count == 0) return true;
            for (int i = 0; i < given.Count; i += Math.Max(1, given.Count / 8)) { Collider c = given[i]; if (c == null || c.sharedMaterial != snow) return true; }
            return false;
        }

        static void Unassign()
        {
            foreach (Collider c in given) if (c != null && c.sharedMaterial == snow) c.sharedMaterial = null;
            given.Clear(); Colliders = 0; assigned = false;
        }

        // A walk is over: its colliders are gone with it (the set stays with the game's references)
        internal static void Clear() { given.Clear(); Colliders = 0; assigned = false; }

        // ---- tests ----
        static void PlayTest(int k)
        {
            if (data == null) return;
            AudioRandomContainer c = k == 1 ? data.WalkSound : k == 2 ? data.RunSound : k == 3 ? data.JumpSound : k == 4 ? data.LandSound : k == 5 ? data.StopSound : k == 6 ? data.SitSound : data.StandSound;
            Camera cam = Camera.main;
            if (c == null || cam == null) return;
            Vector3 at = cam.transform.position + cam.transform.forward * 1.2f - Vector3.up * 1.2f;
            c.Play(at, null, null, false, null, -1.0, -1f, null, null, null, null);
            Last = "played " + c.name + " at the camera's feet";
        }

        // A landing's thump at full volume, flat (no mixer group, no distance: the game's own containers randomise their volume
        // and the bus can all but hide it), and two white frames: a clip's sound and picture line up by it
        static AudioSource syncSource;
        static void Sync()
        {
            Flash = 2;
            if (syncSource == null)
            {
                Transform steps = WalkRuntime.PackChild("Snow Effects")?.Find("Snow Steps");
                Transform land = steps != null ? steps.Find("SnowLand01") : null;
                AudioClip clip = land != null ? land.GetComponent<AudioSource>().clip : null;
                if (clip == null) { Last = "sync: no SnowLand01 in the island's pack"; return; }
                var go = new GameObject("Winter Walk Sync Thump");
                UnityEngine.Object.DontDestroyOnLoad(go);
                syncSource = go.AddComponent<AudioSource>();
                syncSource.clip = clip; syncSource.playOnAwake = false; syncSource.spatialBlend = 0f; syncSource.volume = 1f; syncSource.priority = 0;
            }
            syncSource.Play();
            Last = "sync: a thump and a white frame at " + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + " (Unix ms)";
        }

        static Il2CppStructArray<float> meterBuffer;
        static float loudest = -200f, loudestAt;
        static void Metering(float now)
        {
            if (meterBuffer == null) meterBuffer = new Il2CppStructArray<float>(2048);
            AudioListener.GetOutputData(meterBuffer, 0);
            double sum = 0; int n = meterBuffer.Length;
            for (int i = 0; i < n; i++) { float v = meterBuffer[i]; sum += v * v; }
            float db = (float)(20.0 * Math.Log10(Math.Max(1e-9, Math.Sqrt(sum / n))));
            if (db > loudest || now - loudestAt > 1f) { loudest = db; loudestAt = now; }
            Meter = "listener " + db.ToString("0.0") + " dB now, " + loudest.ToString("0.0") + " dB the loudest of the last second";
        }
    }
}
