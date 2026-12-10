// Winter Walk's radios: the game's own fixed radio (the set on every lookout tower's roof: a speaker and a microphone
// on a stand with a tall antenna; hold its switch to talk) in the planes, the mantrips, the trains and beside the towers
// (the user, 2026-11-29: "Add permanent radios to planes, mantrips, and planes so that players can click them during
// travel and communicate with others. Also add permanent radios near the towers").
//
// The packs only mark the places: empty objects named "Fixed Radio <where>" (only that: other puzzles have "Radio Hush" boxes) (children of a vehicle ride with it). Here every
// PC copies the blue lookout's radio from the world onto each mark, the game's own object with all its parts:
//   - Its switches and states carry network ids ("tickets"), which tell the host's game and the others' which object a
//     press belongs to. A copy carries its original's, so before it wakes each gets a new one: from 60000 up, in the
//     order of the marks' paths, skipping every id the game's own objects use (the same world and the same packs on
//     every PC hand out the same ids; the SDK's copies take theirs from 1000 up). As the SDK does for its copies.
//   - Its save and culling parts are taken out (the save would claim the original's place in the save file).
//   - It is tuned to the walkie-talkies' channel (a RadioVoiceAssigner's roomName is the channel): whoever holds a radio's
//     switch is heard on every walkie-talkie and radio on it, and hears them.
//   - A vehicle's is trimmed to its speaker and microphone (stand, antenna and broadcast light switched off, half size,
//     the microphone's colliders off: a collider moved with a vehicle every frame shoves its riders). A tower's
//     ("Fixed Radio Tower ...") is whole, antenna and all. Each is turned so its microphone faces the mark's +z.
//
// Separately: the SDK's Intercom Mic (other puzzles' microphones, Midnight Finale's) copies the ring room's radio, which
// is loaded only in a lobby of four, so in smaller walks they were missing. Apply gives it the lookouts' radios first.
using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace WinterWalk
{
    public class Radios : MonoBehaviour
    {
        public Radios(IntPtr ptr) : base(ptr) { }

        public static bool Off;
        public static string State = "not started";
        public static string Channel = "";          // the walkie-talkies' channel (read from the game: see LogChannels)
        public static float Trim = 0.5f;            // a vehicle's radio's size against the game's
        public static string Last = "";             // the radios talking or hearing now

        const string Model = "LandmarksNonChallenge/Lookouts/Lookout_BlueTube/RoofStuff/FixedRadio";
        static readonly string[] LookoutRadios =
        {
            Model,
            "LandmarksNonChallenge/Lookouts/Lookout_RedCone/RoofStuff/FixedRadio",
            "LandmarksNonChallenge/Lookouts/Lookout_YellowZigzag/RoofStuff/FixedRadio",
            "LandmarksNonChallenge/Lookouts/Lookout_GreenHourglass/RoofStuff/FixedRadio",
        };
        const int FirstTicket = 60000, Block = 8, SecondRange = 62000;
        static readonly HashSet<string> Removed = new HashSet<string>
        {
            "SaveIdentity", "BuoySaver", "PeckEffectSavableHome", "PeckEffectGourdMap", "LandmarkSaveSetter", "CullingLocation", "TerrainAligner", "ClearStamp",
        };

        // the SDK's Intercom Mic: the lookouts' radios as its first models (see the head of the file)
        internal static void Apply()
        {
            try
            {
                Type copies = AccessTools.TypeByName("BigPuzzleSDK.GameRefs+Copies");
                var field = copies != null ? AccessTools.Field(copies, "TemplatePaths") : null;
                var paths = field != null ? field.GetValue(null) as Dictionary<string, string[]> : null;
                if (paths == null || !paths.TryGetValue("PuzzleIntercom", out string[] old)) { Plugin.L.LogWarning("Winter Walk: radios: the SDK's intercom model was not found (another SDK version?)"); return; }
                var list = new List<string>(LookoutRadios);
                foreach (string p in old) if (!list.Contains(p)) list.Add(p);
                paths["PuzzleIntercom"] = list.ToArray();
                Plugin.L.LogInfo("Winter Walk: radios: the SDK's Intercom Mic copies the lookouts' fixed radio, which every lobby has");
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: radios: the intercom's model was not changed: " + e.GetType().Name + ": " + e.Message); }
        }

        sealed class Radio
        {
            public Transform mark, copy;
            public bool tower;
            public readonly List<PeckSwitch> switches = new List<PeckSwitch>();
            public readonly List<TrackedPeckState> states = new List<TrackedPeckState>();
            public readonly List<ushort> ids = new List<ushort>();
            public readonly List<RadioVoiceAssigner> voices = new List<RadioVoiceAssigner>();
        }
        readonly List<Radio> radios = new List<Radio>();
        float nextScan, nextCheck;
        bool loggedChannels;
        static Radios live;

        void Awake() { live = this; }

        void Update()
        {
            if (Off) return;
            using var diag = Diag.Time("radios");
            float now = Time.unscaledTime;
            try
            {
                if (now >= nextScan && Setup.Turn()) { nextScan = now + (radios.Count == 0 ? (StartFade.Holding ? 0.5f : 6f) : 20f); Scan(); }
                if (now >= nextCheck) { nextCheck = now + 3f; Check(); }
            }
            catch (Exception e) { State = "error: " + e.GetType().Name + ": " + e.Message; nextScan = now + 10f; }
        }

        static Transform Find(Transform under, string name)
        {
            if (under == null) return null;
            if (under.name == name) return under;
            for (int i = 0; i < under.childCount; i++) { Transform f = Find(under.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        static string PathOf(Transform t)
        {
            string p = t.name;
            for (Transform u = t.parent; u != null; u = u.parent) p = u.name + "/" + p;
            return p;
        }

        // The object at a path from a root of any loaded scene (the one with the radio's switch: the world has the lookout
        // in two scenes, one with only the antenna)
        static Transform AtPath(string path)
        {
            int slash = path.IndexOf('/');
            string rootName = path.Substring(0, slash), rest = path.Substring(slash + 1);
            for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name != rootName) continue;
                    Transform t = root.transform.Find(rest);
                    if (t != null && Find(t, "SwitchCollider") != null) return t;
                }
            }
            return null;
        }

        void Scan()
        {
            // Every radio made still stands (its mark and copy alive, and a joiner's ids still the host's): nothing to do. Going
            // through every object of every puzzle for the marks took 36 ms every 20 s (the start-up trace, 2026-12-09); a pack
            // reload destroys the marks, so it is still noticed.
            if (radios.Count > 0)
            {
                bool alive = true;
                foreach (Radio r in radios) if (r.mark == null || r.copy == null) { alive = false; break; }
                if (alive && (IsHost || builtFor == HostIds())) return;
            }
            // the marks, in the order of their paths (the same on every PC)
            var marks = new List<(string path, Transform t)>();
            var seen = new HashSet<IntPtr>();
            foreach (BigPuzzleSDK.PuzzleSDK sdk in FindObjectsOfType<BigPuzzleSDK.PuzzleSDK>())
            {
                if (sdk == null) continue;
                foreach (Component c in sdk.transform.root.GetComponentsInChildren(Il2CppType.Of<Transform>(), true))
                {
                    Transform t = c != null ? c.TryCast<Transform>() : null;
                    if (t == null || !t.name.StartsWith("Fixed Radio ", StringComparison.Ordinal) || !seen.Add(t.Pointer)) continue;
                    if (t.GetComponent(Il2CppType.Of<BigPuzzleSDK.PuzzleIntercom>()) != null) continue;      // (not an SDK intercom)
                    marks.Add((PathOf(t), t));
                }
            }
            marks.Sort((a, b) => string.CompareOrdinal(a.path, b.path));
            bool same = marks.Count == radios.Count;
            for (int i = 0; same && i < marks.Count; i++) same = radios[i].mark != null && radios[i].mark.Pointer == marks[i].t.Pointer && radios[i].copy != null;
            if (same && !IsHost && builtFor != HostIds() && HostIds().StartsWith("v1;", StringComparison.Ordinal)) same = false;      // (the host made its radios again)
            if (same || marks.Count == 0) return;

            Transform model = AtPath(Model);
            if (model == null) { State = "the lookout's radio is not loaded"; return; }
            if (!loggedChannels) LogChannels();
            radios.Clear();
            // Which ids: the game's own objects hold ids all through the range (about one in ten, at random), and which
            // of them are loaded differs between PCs and lobbies. Until 2026-12-07 every PC counted up from 60000 passing
            // over the ones in use on that PC: a host who began alone had 60000-60174 and a joiner in the same walk
            // 60000-60175, so most radios had other ids on a joiner's PC than on the host's and their switches reached
            // nothing (players: the vehicles' radios did not work). Now the host says which ids it passed over (through
            // the island pack's MineControl script) and every PC passes over exactly those.
            HashSet<ushort> used = GameTickets();
            bool host = IsHost;
            HashSet<ushort> pass = used;
            if (!host)
            {
                string told = HostIds();
                if (told.StartsWith("v1;", StringComparison.Ordinal))
                {
                    pass = new HashSet<ushort>();
                    foreach (string part in told.Substring(3).Split(',')) if (ushort.TryParse(part, out ushort id)) pass.Add(id);
                    builtFor = told; waitSince = 0f;
                }
                else
                {
                    if (waitSince == 0f) waitSince = Time.unscaledTime;
                    if (Time.unscaledTime - waitSince < 90f) { State = "waiting for the host's radio ids"; nextScan = Time.unscaledTime + 2f; return; }
                    Plugin.L.LogWarning("Winter Walk: radios: the host has not said which network ids its radios have (an older Big Christmas Walk?): this PC works them out itself, and they may not match");
                    builtFor = told;
                }
            }
            int next = FirstTicket, clashes = 0;
            var passed = new List<ushort>();
            var holder = new GameObject("Radio Copies");
            holder.SetActive(false);      // nothing in a copy wakes before it has its own tickets
            foreach (var (path, mark) in marks)
            {
                var r = new Radio { mark = mark, tower = mark.name.StartsWith("Fixed Radio Tower", StringComparison.Ordinal) };
                Transform old = mark.Find("Radio Set");
                if (old != null) Destroy(old.gameObject);
                GameObject copy = UnityEngine.Object.Instantiate((UnityEngine.Object)model.gameObject, holder.transform).Cast<GameObject>();
                copy.name = "Radio Set";
                var doomed = new List<Component>();
                foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Component>(), true))
                    if (c != null && Removed.Contains(c.GetIl2CppType().Name)) doomed.Add(c);
                foreach (Component c in doomed) DestroyImmediate(c);
                foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<PeckSwitch>(), true)) { PeckSwitch s = c != null ? c.TryCast<PeckSwitch>() : null; if (s != null) r.switches.Add(s); }
                foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<TrackedPeckState>(), true)) { TrackedPeckState s = c != null ? c.TryCast<TrackedPeckState>() : null; if (s != null) r.states.Add(s); }
                foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<RadioVoiceAssigner>(), true)) { RadioVoiceAssigner a = c != null ? c.TryCast<RadioVoiceAssigner>() : null; if (a != null) r.voices.Add(a); }
                while (r.ids.Count < r.switches.Count + r.states.Count && next <= ushort.MaxValue)
                {
                    ushort id = (ushort)next++;
                    if (pass.Contains(id)) { passed.Add(id); continue; }
                    if (used.Contains(id)) clashes++;      // (the game uses it on this PC and not on the host's: Put leaves the game's object alone)
                    r.ids.Add(id);
                }
                int slot = 0;
                foreach (PeckSwitch s in r.switches) { s.useTicket = true; s.ticket = r.ids[slot]; s.shellReference = new SeaShell.ShellReference(r.ids[slot]); slot++; }
                foreach (TrackedPeckState s in r.states) { s.ticket = r.ids[slot]; s.shellReference = new SeaShell.ShellReference(r.ids[slot]); slot++; }
                if (Channel != "") foreach (RadioVoiceAssigner a in r.voices) a.roomName = Channel;
                foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Renderer>(), true)) { Renderer rr = c != null ? c.TryCast<Renderer>() : null; if (rr != null) rr.enabled = true; }      // (the original may be culled)
                // turned so its microphone faces the mark's +z; a vehicle's trimmed
                Transform click = Find(copy.transform, "SwitchCollider");
                Vector3 at = click != null ? copy.transform.InverseTransformPoint(click.position) : Vector3.forward;
                copy.transform.SetParent(mark, false);
                copy.transform.localRotation = Quaternion.Euler(0f, -Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg, 0f);
                if (r.tower) { copy.transform.localPosition = Vector3.zero; copy.transform.localScale = Vector3.one; }
                else
                {
                    foreach (string part in new[] { "FixedRadio_antenna", "FixedRadio_stand", "FixedRadio_stand_side", "broadcastLight" })
                    {
                        Transform t = Find(copy.transform, part);
                        if (t != null) t.gameObject.SetActive(false);
                    }
                    Transform mic = Find(copy.transform, "microphone");
                    if (mic != null)
                        foreach (Component c in mic.GetComponents(Il2CppType.Of<Collider>())) { Collider col = c != null ? c.TryCast<Collider>() : null; if (col != null) col.enabled = false; }
                    copy.transform.localScale = Vector3.one * Trim;
                    copy.transform.localPosition = new Vector3(0f, -0.49f * Trim, 0f);      // its speaker's foot (0.49 m up the stand) on the mark
                    // its switch's click box bigger than the switch (half size it was 12 cm across: a seated test player aimed
                    // within 3 degrees went past it in a mantrip)
                    BoxCollider box = click != null ? click.GetComponent<BoxCollider>() : null;
                    if (box != null) box.size *= 2.5f;
                    // ...and a second, taller box reaching down and back towards the seats: a seated rider's view trails a moving
                    // vehicle (0.9 m behind at a mantrip's 20 m/s, measured 2026-12-09), so a look aimed down at the radio
                    // passed under its switch while it ran ("no one can use the radio in the mantrip while it's tramming")
                    if (box != null)
                    {
                        Transform frame = copy.transform;
                        BoxCollider reach = click.gameObject.AddComponent<BoxCollider>();
                        reach.isTrigger = box.isTrigger;
                        Vector3 worldCentre = click.position - frame.up * 0.45f + frame.forward * 0.35f;
                        reach.center = click.InverseTransformPoint(worldCentre);
                        Vector3 size = Vector3.zero;
                        foreach (var (axis, metres) in new[] { (frame.right, 0.45f), (frame.up, 1.2f), (frame.forward, 0.9f) })
                        {
                            Vector3 local = click.InverseTransformVector(axis * metres);
                            size += new Vector3(Math.Abs(local.x), Math.Abs(local.y), Math.Abs(local.z));
                        }
                        reach.size = size;
                    }
                }
                r.copy = copy.transform;      // (it woke with its own tickets as it came under the mark, and registers them itself)
                radios.Add(r);
            }
            Destroy(holder);
            string range = radios.Count > 0 && radios[0].ids.Count > 0 ? radios[0].ids[0] + "-" + radios[radios.Count - 1].ids[radios[radios.Count - 1].ids.Count - 1] : "none";
if (host) { mine = "v1;" + string.Join(",", passed); Publish(mine); }
            Plugin.L.LogInfo("Winter Walk: radios: " + radios.Count + " made from the lookout's (network ids " + range + ", passing over " + passed.Count + (host ? " the game uses here; joiners are told which" : " as the host said" + (clashes > 0 ? "; " + clashes + " of ours are in use by the game on this PC and will not sync" : "")) + "), on '" + Channel + "'");
        }

        // Every network id the game's own objects use (not the SDK's copies, nor ours)
        static HashSet<ushort> GameTickets()
        {
            var used = new HashSet<ushort>();
            // (every kind of the game's that carries one: platforms and seats' poses too, or two of ours clashed with them)
            foreach (Il2CppSystem.Type type in new[] { Il2CppType.Of<PeckSwitch>(), Il2CppType.Of<TrackedPeckState>(), Il2CppType.Of<PropHome>(), Il2CppType.Of<StickyPlatform>(), Il2CppType.Of<PlayerPose>() })
                foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(type))
                {
                    try
                    {
                        Component c = o.TryCast<Component>();
                        if (c == null) continue;
                        string root = c.transform.root.name;
                        if (root == "PuzzleLoadHolder" || root == "Radio Copies") continue;
                        bool ours = false;
                        for (Transform t = c.transform; t != null && !ours; t = t.parent) ours = t.name == "Radio Set";
                        if (ours) continue;
                        var ticketed = o.TryCast<LobbyNetworking.ITicketed>();
                        if (ticketed != null) used.Add(ticketed.ticket);
                    }
                    catch (Exception) { }
                }
            return used;
        }

        static void Register(Radio r)
        {
            var office = LobbyNetworking.TicketOffice.instance;
            if (office == null) return;
            int slot = 0;
            foreach (PeckSwitch s in r.switches) Put(office, s.Cast<LobbyNetworking.ITicketed>(), r.ids[slot++]);
            foreach (TrackedPeckState s in r.states) Put(office, s.Cast<LobbyNetworking.ITicketed>(), r.ids[slot++]);
        }

        // Registers a copy's id where it is missing; never over another object's (that would cut the other off: it is logged)
        static readonly HashSet<ushort> clashes = new HashSet<ushort>();
        static void Put(LobbyNetworking.TicketOffice office, LobbyNetworking.ITicketed item, ushort id)
        {
            try
            {
                var tickets = office.tickets;
                LobbyNetworking.ITicketed there;
                if (!tickets.TryGetValue(id, out there) || there == null) { tickets[id] = item; return; }
                if (there.Pointer == item.Pointer || !clashes.Add(id)) return;
                Component owner = there.TryCast<Component>();
                Plugin.L.LogWarning("Winter Walk: radios: network id " + id + " is taken by " + (owner != null ? PathOf(owner.transform) + " (" + owner.GetIl2CppType().Name + ")" : "something") + ": that radio part will not sync");
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: radios: ticket " + id + " not registered: " + e.GetType().Name + ": " + e.Message); }
        }

        // Which channels the game's radios use: the walkie-talkies' is the one ours join
        void LogChannels()
        {
            loggedChannels = true;
            var seen = new Dictionary<string, string>();
            string walkie = null, lookout = null;
            foreach (RadioVoiceAssigner a in FindObjectsOfType<RadioVoiceAssigner>())
            {
                if (a == null) continue;
                string room = a.roomName ?? "";
                string path = PathOf(a.transform);
                if (!seen.ContainsKey(room)) seen[room] = path;
                if (room.StartsWith("BPSDK:", StringComparison.Ordinal)) continue;
                if (walkie == null && path.IndexOf("Walkie", StringComparison.OrdinalIgnoreCase) >= 0) walkie = room;
                if (lookout == null && path.IndexOf("Lookout_", StringComparison.Ordinal) >= 0) lookout = room;
            }
            Channel = walkie ?? lookout ?? "";
            var list = new List<string>();
            foreach (var kv in seen) list.Add("'" + kv.Key + "' (" + kv.Value + ")");
            Plugin.L.LogInfo("Winter Walk: radios: the game's channels: " + string.Join("; ", list) + "; the walkie-talkies' '" + (walkie ?? "?") + "', the lookouts' '" + (lookout ?? "?") + "': ours join '" + Channel + "'");
        }

        // ---- the host's ids, through the island pack's MineControl script ----
        static string mine = "", builtFor = "";
        static float waitSince;
        static Type control; static System.Reflection.FieldInfo controlIds; static System.Reflection.MethodInfo controlPublish;
        static bool IsHost { get { try { return Mirror.NetworkServer.active; } catch (Exception) { return false; } } }
        static bool Bind()
        {
            if (control != null) return true;
            foreach (System.Reflection.Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = asm.GetType("MineControl"); } catch (Exception) { continue; }
                if (t == null) continue;
                controlIds = t.GetField("RadioIds", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                controlPublish = t.GetMethod("PublishRadios", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (controlIds == null || controlPublish == null) return false;
                control = t;
                return true;
            }
            return false;
        }
        static string HostIds() { try { return Bind() ? (controlIds.GetValue(null) as string ?? "") : ""; } catch (Exception) { return ""; } }
        static void Publish(string text) { try { if (Bind()) controlPublish.Invoke(null, new object[] { text }); } catch (Exception) { } }

        void Check()
        {
            if (IsHost && mine != "" && radios.Count > 0 && HostIds() != mine) Publish(mine);      // (the script woke after the radios were made, or again)
            int made = 0, tuned = 0, talking = 0, hearing = 0;
            var sb = new System.Text.StringBuilder();
            foreach (Radio r in radios)
            {
                if (r.mark == null || r.copy == null) continue;
                made++;
                bool all = true;
                foreach (RadioVoiceAssigner a in r.voices) if (a != null && Channel != "" && a.roomName != Channel) { a.roomName = Channel; all = false; }
                if (all) tuned++;
                Register(r);
                bool b = false, h = false;
                foreach (RadioVoiceAssigner a in r.voices) { if (a == null) continue; b |= a.isBroadcasting; h |= a.isReceiveing; }
                if (b) talking++;
                if (h) hearing++;
                if (b || h) sb.Append(r.mark.name).Append(b ? " talking" : "").Append(h ? " hearing" : "").Append("; ");
            }
            Last = sb.ToString();
            State = made + " radios (" + tuned + " on '" + Channel + "'); " + talking + " talking, " + hearing + " hearing";
            if (made < radios.Count) nextScan = 0f;      // (a reload took some away: make them again)
        }

        // Whether a radio under 'vehicle' whose name has 'which' in it is sending now (PlaneDriver holds its course
        // while the pilot talks: the pilot steers by looking, and the radio is below the view)
        public static bool Talking(Transform vehicle, string which)
        {
            if (vehicle == null || live == null) return false;
            foreach (Radio r in live.radios)
            {
                if (r.mark == null || r.mark.name.IndexOf(which, StringComparison.Ordinal) < 0 || !r.mark.IsChildOf(vehicle)) continue;
                foreach (RadioVoiceAssigner a in r.voices) if (a != null && a.isBroadcasting) return true;
            }
            return false;
        }
    }
}
