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
        public static float Gain = 0.8f;      // (2026-12-13: at 1 the steps measured 0.9 dB under the game's own moss step; the user found the first set "a bit loud")
        public static bool TestMeter;
        public static int TestStep;            // 1 walk, 2 run, 3 jump, 4 land, 5 stop, 6 sit, 7 stand: one played at the camera
        public static int TestTemplate;        // the same, from the set ours is copied from ("audio moss"): to compare levels
        public static bool TestSync;           // a landing's thump at the camera and the screen white for two frames, in the same frame (lines up a clip's sound and picture)
        // For tests: a block of our own (a box with friction 0.6 and a body: no game prop, so the game never pins it) set down
        // on the ground at TestSlideX/Z and left to slide 1.5 s; Last says how far it went. Run with Off and without: the same
        // distance means the snow's material has the friction the ground had with none
        public static bool TestSlide;
        public static float TestSlideX, TestSlideZ;
        // For tests: makes the snow's set again now, as after a pack whose clips were unloaded (repointing every player's
        // footsteps from the old set to the new one)
        public static bool TestRebuild;
        internal static int Flash;             // frames of white still to draw (SnowCoatDriver.OnGUI)
        public static string Template = "audio moss";
        public static string State = "not set up", Last = "", Meter = "";
        public static int Colliders, Builds;

        static PhysicsMaterial snow;
        static FootstepAudioReferences refs;
        static FootstepAudioReferences.FootstepSoundData data, template;
        static AudioClip firstClip;      // one of the pack's clips the set holds: gone (== null) once the island's pack is loaded anew
        static readonly List<AudioRandomContainer> made = new List<AudioRandomContainer>();
        static readonly List<float> baseMin = new List<float>(), baseMax = new List<float>();
        static readonly List<Collider> given = new List<Collider>();
        static float appliedGain = -1f, nextLook, nextCheck, nextState;
        static bool failed, assigned;

        static readonly string[] Kinds = { "SnowWalk", "SnowRun", "SnowJump", "SnowLand", "SnowStop", "SnowSit", "SnowStand" };

        static GameObject slideBlock; static Vector3 slideFrom; static float slideUntil;
        static void Slide()
        {
            if (slideBlock != null)
            {
                if (Time.time < slideUntil) return;
                Vector3 p = slideBlock.transform.position;
                float d = new Vector2(p.x - slideFrom.x, p.z - slideFrom.z).magnitude;
                Collider under = null;
                if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 3f, 1 << 10, QueryTriggerInteraction.Ignore)) under = hit.collider;
                Last = "slide test: the block went " + d.ToString("0.000") + " m in 1.5 s on " + (under != null ? under.name + " (" + (under.sharedMaterial != null ? under.sharedMaterial.name : "no material") + ")" : "nothing");
                UnityEngine.Object.Destroy(slideBlock); slideBlock = null;
                return;
            }
            if (!TestSlide) return;
            TestSlide = false;
            if (!Physics.Raycast(new Vector3(TestSlideX, 2000f, TestSlideZ), Vector3.down, out RaycastHit g, 4000f, 1 << 10, QueryTriggerInteraction.Ignore)) { Last = "slide test: no ground there"; return; }
            slideBlock = new GameObject("Winter Walk Slide Test");
            slideBlock.layer = 8;      // (the game items' layer: the packs' own, 10, and the default, 0, do not touch the ground, and the block fell through)
            var box = slideBlock.AddComponent<BoxCollider>();
            box.size = new Vector3(0.3f, 0.15f, 0.3f);
            var m = new PhysicsMaterial(); m.dynamicFriction = 0.6f; m.staticFriction = 0.6f; m.bounciness = 0f; m.frictionCombine = PhysicsMaterialCombine.Average; m.bounceCombine = PhysicsMaterialCombine.Average;
            box.sharedMaterial = m;
            var body = slideBlock.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.constraints = RigidbodyConstraints.FreezeRotation;      // (it slides, never tumbles)
            slideFrom = g.point + Vector3.up * 0.09f;
            slideBlock.transform.SetPositionAndRotation(slideFrom, Quaternion.FromToRotation(Vector3.up, g.normal));
            slideUntil = Time.time + 1.5f;
            Last = "slide test: set down on " + g.collider.name;
        }

        internal static void Tick()
        {
            try { Slide(); } catch (Exception e) { Last = "slide test: " + e.GetType().Name + ": " + e.Message; slideBlock = null; }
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
                if (TestRebuild) { TestRebuild = false; firstClip = null; nextLook = 0f; }
                // (the set is made again when the island's pack has been loaded anew: a reload, the next walk. Its cues held the
                // old pack's clips, and the game would look the set up and play nothing)
                if (data == null || snow == null || firstClip == null)
                {
                    if (now < nextLook || !WalkRuntime.CanDiscover || !Setup.Turn()) return;
                    nextLook = now + 5f;
                    Build();
                    return;
                }
                if (appliedGain != Gain * Share()) ApplyGain();
                Board(now);
                if (!assigned || now >= nextCheck)
                {
                    nextCheck = now + 5f;
                    if (!assigned || Stale()) { if (Setup.Turn()) Assign(); }
                }
                if (TestStep > 0) { int k = TestStep; TestStep = 0; PlayTest(data, k); }
                if (TestTemplate > 0) { int k = TestTemplate; TestTemplate = 0; PlayTest(template, k); }
                if (TestSync) { TestSync = false; Sync(); }
                if (now >= nextState)
                {
                    nextState = now + 0.5f;
                    State = "snow steps on " + Colliders + " colliders (" + made.Count + " containers from \"" + Template + "\", gain " + Gain.ToString("0.00") + "; made " + Builds + " times; " + Held + " clips held loaded)";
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
                    if (d != null && d.Material != null && d.Material.name == want && d.WalkSound != null) { t = d; Template = want; template = d; break; }
                if (t != null) break;
            }
            if (t == null) { State = "no soft footstep set in the game to copy"; failed = true; return; }

            // the snow's own physics material: what a collider with none has (nothing moves any differently on it); made once
            // a game, kept through reloads
            if (snow == null)
            {
                try { snow = new PhysicsMaterial(); }
                catch (Exception) { snow = UnityEngine.Object.Instantiate((UnityEngine.Object)t.Material).Cast<PhysicsMaterial>(); }
                snow.name = "audio snow";
                snow.dynamicFriction = 0.6f; snow.staticFriction = 0.6f; snow.bounciness = 0f;
                snow.frictionCombine = PhysicsMaterialCombine.Average; snow.bounceCombine = PhysicsMaterialCombine.Average;
                snow.hideFlags = HideFlags.HideAndDontSave;
            }

            // a set made before (the pack was loaded anew): the new set takes its place (its copies are left be: a player's
            // footsteps may hold them this frame)
            FootstepAudioReferences.FootstepSoundData before = data;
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
            // into the game's table (what it looks the set up in) and its list (what it fills the table from): in place of the
            // one made before, if any
            refs._footstepSoundLookup[snow] = set;
            var old = refs.FootstepSounds;
            int at = -1;
            for (int i = 0; i < old.Length; i++) if (old[i] != null && (old[i] == before || old[i].Material == snow)) { at = i; break; }
            if (at >= 0) old[at] = set;
            else
            {
                var list2 = new Il2CppReferenceArray<FootstepAudioReferences.FootstepSoundData>(old.Length + 1);
                for (int i = 0; i < old.Length; i++) list2[i] = old[i];
                list2[old.Length] = set;
                refs.FootstepSounds = list2;
            }
            data = set;
            firstClip = clips["SnowWalk"][0];
            try { Hold(clips); } catch (Exception e) { Plugin.L.LogWarning("Winter Walk: footsteps: could not hold the snow's clips loaded (" + e.GetType().Name + ": " + e.Message + "): each will fall silent a minute after it last plays"); }
            // a player's footsteps keep the set they last found while the material underfoot stays the same: theirs too
            if (before != null)
                foreach (FootstepSound f in UnityEngine.Object.FindObjectsOfType<FootstepSound>())
                {
                    if (f == null) continue;
                    if (f._1stSoundSet == before) f._1stSoundSet = set;
                    if (f._2ndSoundSet == before) f._2ndSoundSet = set;
                }
            appliedGain = -1f;
            Builds++;
            Last = (before != null ? "made the snow's footstep set again (the island's pack was loaded anew)" : "made the snow's footstep set") + " from \"" + Template + "\": " + made.Count + " containers, " + CountClips(clips) + " clips";
            Plugin.L.LogInfo("Winter Walk: footsteps: " + Last);
        }
        static int CountClips(Dictionary<string, List<AudioClip>> clips) { int n = 0; foreach (var kv in clips) n += kv.Value.Count; return n; }

        // A copy of one of the game's containers holding copies of its first cue, one for each of our clips
        // The game's audio manager frees a clip's data a minute after it last played (AudioReferenceManager, UnLoadThreshold
        // 60 s) and loads it again from its file when it is next wanted. A pack's file is shut once the SDK has built the
        // pack, so each of our clips went silent for good a minute after it last played ("Cannot create FMOD::Sound
        // instance for clip ... File not found" in the log; found 2026-12-13: in a walk the steps fell silent one variation
        // after another within minutes). A clip that a sound bank holds is never freed, so ours are counted as held by one
        // (IncreaseClipSoundBankCount: the game's own way of keeping a clip loaded). Copies made in memory with
        // AudioClip.Create were tried first: the manager's unloading silenced those too, with no error.
        static readonly List<AudioClip> held = new List<AudioClip>();
        public static int Held;
        static void Hold(Dictionary<string, List<AudioClip>> clips)
        {
            AudioManager am = AudioManager.Instance;
            AudioReferenceManager arm = am != null ? am.AudioReferenceManager : null;
            if (arm == null) { Plugin.L.LogWarning("Winter Walk: footsteps: the game's audio manager is not there to hold the snow's clips: each will fall silent a minute after it last plays"); return; }
            foreach (AudioClip c in held) if (c != null) { try { arm.DecreaseClipSoundBankCount(c); } catch (Exception) { } }
            held.Clear();
            foreach (var kv in clips)
                foreach (AudioClip c in kv.Value)
                {
                    if (c == null || held.Contains(c)) continue;
                    if (c.loadState != AudioDataLoadState.Loaded) c.LoadAudioData();
                    arm.IncreaseClipSoundBankCount(c);
                    held.Add(c);
                }
            Held = held.Count;
        }

        // ---- the board by the plaza's gear stand: each player's own volume for the snow steps ----
        // (the user, 2026-12-13: "make the snow step sounds configurable for the user in the world similar to how prop hunt
        // is configured"). The Island Gear pack's "Snow Steps Switch" (an empty whose scale is the button's box) and "Snow
        // Steps Lamp 1..3". Use, looking at the button within Reach, turns this PC's setting on: off, quiet, normal, loud
        // (config [General] SnowStepsVolume 0..3, kept), plays a step at the new level, and lights the lamps up to it. Nothing
        // is sent: it is this player's own hearing.
        static readonly float[] Shares = { 0f, 0.5f, 1f, 1.6f };
        public static float Reach = 3f;
        public static bool TestSwitch;
        static float Share() { int v = Plugin.SnowStepsVolume != null ? Plugin.SnowStepsVolume.Value : 2; return Shares[v < 0 ? 0 : v > 3 ? 3 : v]; }
        static Transform boardSwitch; static readonly GameObject[] boardLamps = new GameObject[3];
        static float nextBoardLook; static int boardGen = -1, litLevel = -1, useAction = -1; static float nextAction;
        static void Board(float now)
        {
            if (boardSwitch == null || boardGen != WalkRuntime.Generation)
            {
                if (now < nextBoardLook) return;
                nextBoardLook = now + 5f;
                boardSwitch = WalkRuntime.PackChild("Snow Steps Switch");
                for (int j = 0; j < 3; j++) { Transform l = WalkRuntime.PackChild("Snow Steps Lamp " + (j + 1)); boardLamps[j] = l != null ? l.gameObject : null; }
                boardGen = WalkRuntime.Generation; litLevel = -1;
                if (boardSwitch == null) return;
            }
            int level = Plugin.SnowStepsVolume != null ? Plugin.SnowStepsVolume.Value : 2;
            if (level != litLevel)
            {
                for (int j = 0; j < 3; j++) if (boardLamps[j] != null && boardLamps[j].activeSelf != (j < level)) boardLamps[j].SetActive(j < level);
                litLevel = level;
            }
            bool press = TestSwitch || UseDown();
            TestSwitch = false;
            if (!press) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Transform ct = cam.transform;
            Vector3 eye = ct.position, dir = ct.forward;
            if ((eye - boardSwitch.position).sqrMagnitude > (Reach + 1f) * (Reach + 1f)) return;
            // (its box in its own frame, a unit cube: the scale goes into the ray's direction too)
            if (!HitsUnitBox(boardSwitch.InverseTransformPoint(eye), boardSwitch.InverseTransformVector(dir), Reach)) return;
            if (Plugin.SnowStepsVolume == null) return;
            int next = (level + 1) % 4;
            Plugin.SnowStepsVolume.Value = next;
            ApplyGain();
            if (next > 0) PlayTest(data, 1);
            Last = "the snow steps' board: " + (next == 0 ? "off" : next == 1 ? "quiet" : next == 2 ? "normal" : "loud");
            Plugin.L.LogInfo("Winter Walk: " + Last);
        }
        static bool HitsUnitBox(Vector3 o, Vector3 d, float reachWorld)
        {
            float t0 = 0f, t1 = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                float oi = i == 0 ? o.x : i == 1 ? o.y : o.z, di = i == 0 ? d.x : i == 1 ? d.y : d.z;
                if (Math.Abs(di) < 1e-7f) { if (oi < -0.5f || oi > 0.5f) return false; continue; }
                float a = (-0.5f - oi) / di, c = (0.5f - oi) / di;
                if (a > c) { float x = a; a = c; c = x; }
                if (a > t0) t0 = a;
                if (c < t1) t1 = c;
                if (t0 > t1) return false;
            }
            return t0 <= reachWorld;      // (t is in world metres: the direction was taken through the same frame)
        }
        static bool UseDown()
        {
            if (useAction < 0 && Time.unscaledTime >= nextAction)
            {
                nextAction = Time.unscaledTime + 5f;
                try
                {
                    for (int id = 0; id < 256; id++)
                    {
                        Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                        if (a != null && a.name == "use") { useAction = a.id; break; }
                    }
                }
                catch (Exception) { }
            }
            if (useAction < 0) return false;
            try { Rewired.Player p = Rewired.ReInput.players.GetPlayer(0); return p != null && p.GetButtonDown(useAction); }
            catch (Exception) { return false; }
        }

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
                made[i]._minVolume = Math.Min(1f, baseMin[i] * Gain * Share());
                made[i]._maxVolume = Math.Min(1f, baseMax[i] * Gain * Share());
            }
            appliedGain = Gain * Share();
        }

        // ---- the island's snow ----
        static bool IsSnow(string n) => n.StartsWith("Island ", StringComparison.Ordinal) || n.StartsWith("Piste Sheet", StringComparison.Ordinal) || n == "Shed Lids"
            || n.StartsWith("Ice Isle Ground", StringComparison.Ordinal);      // (the floating island's)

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
        static void PlayTest(FootstepAudioReferences.FootstepSoundData set, int k)
        {
            if (set == null) return;
            AudioRandomContainer c = k == 1 ? set.WalkSound : k == 2 ? set.RunSound : k == 3 ? set.JumpSound : k == 4 ? set.LandSound : k == 5 ? set.StopSound : k == 6 ? set.SitSound : set.StandSound;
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
            if (syncSource != null && syncSource.clip == null) { UnityEngine.Object.Destroy(syncSource.gameObject); syncSource = null; }      // (its clip went with the old pack)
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
