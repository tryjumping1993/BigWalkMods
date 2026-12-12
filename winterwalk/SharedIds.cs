using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace WinterWalk
{
    // Every network id of every puzzle part, checked against the host's (2026-12-09; the user, after Light the Tree's lamps
    // lit only for the host: "generalize the shared state system so that bugs like this do not happen as a rule").
    //
    // The game keeps a moving or switching thing in step between PCs through objects that carry a network id (a "ticket":
    // PeckSwitch, TrackedPeckState, PlayerPose, StickyPlatform, PropHome), registered in its TicketOffice. A message names
    // the id, and each PC applies it to whatever it has under that id. The SDK numbers its parts on each PC separately, and
    // so do our radios; anything that differs between PCs (what the game has loaded, a vanilla copy made from another
    // original, a game object that loads later with an id one of ours took: "Duplicate ticket 2583" on the joiner's PC that
    // night) leaves a part answering to another id than on the host, and it silently stops syncing there.
    //
    // So, after each build: every PC lists the ticketed components under every puzzle's root
    // (not our radios: Radios takes the host's ids for those itself), each named by its path (names with an ordinal among same-named siblings), its type and its ordinal
    // on that path. The host publishes, by puzzle, a count and a hash of (name, id) through The Tree pack's SharedIds
    // script. A joiner whose hash for a puzzle differs asks for that puzzle's list and moves each of its parts to the
    // host's id (re-registered in the TicketOffice, as Radios does). A game object that arrives with an id one of ours holds
    // (TicketOffice.AddTicket, patched) keeps it; ours is moved: on the host to a free id at once, on a joiner by telling
    // the host, whose next summary carries the move to everyone.
    // The log says "shared ids: ..." for every outcome; State says where it stands. TestShift k (host or joiner) moves k
    // of this PC's parts to wrong ids, as a drift would, to see them put right.
    public class SharedIds : MonoBehaviour
    {
        public SharedIds(IntPtr ptr) : base(ptr) { }

        public static string State = "not in a walk", Last = "";
        public static bool Off;
        public static int TestShift;
        public static int TestSelf;
        public static bool TestDump;      // writes Z:\Temp\claude\BigWalkMods\ids-dump.txt: every part, its id and what the TicketOffice holds there      // host alone: k parts moved to wrong ids, then put right through the joiner's path from the host's own list
        static bool selfTesting;
        public static int Moved, Clashes;

        sealed class Part
        {
            public string puzzle, name;
            public ulong key;
            public Component comp;
            public LobbyNetworking.ITicketed tick;
            public IntPtr ptr;
            public ushort Ticket { get { try { return tick.ticket; } catch (Exception) { return 0; } } }
        }
        static readonly List<Part> parts = new List<Part>();
        static readonly Dictionary<IntPtr, Part> byPtr = new Dictionary<IntPtr, Part>();
        static readonly Dictionary<string, List<Part>> byPuzzle = new Dictionary<string, List<Part>>();
        static readonly Dictionary<ulong, Part> byKey = new Dictionary<ulong, Part>();
        static readonly HashSet<ushort> gameIds = new HashSet<ushort>();      // ids of the game's own objects seen on this PC

        int seenBuilds = -1; float scanAt = -1f, nextSummary, nextAskCheck, nextDetail;
        int seenSummary = -1;
        readonly Dictionary<string, float> asked = new Dictionary<string, float>();
        readonly Dictionary<string, string> settled = new Dictionary<string, string>();      // joiner: puzzles put right as far as they can be, by the host's hash then
        readonly Queue<string> detailOut = new Queue<string>();
        readonly Dictionary<string, string[]> chunks = new Dictionary<string, string[]>();
        readonly Dictionary<string, string> lastSummaryHash = new Dictionary<string, string>();
        string published = "";
        static bool dirty;
        static readonly Queue<(ulong key, ushort id)> clashOut = new Queue<(ulong, ushort)>();

        // ---- the pack's link, by reflection ----
        static FieldInfo lnkSummary, lnkSummaryVersion, lnkDetails, lnkAsks; static MethodInfo lnkPublishSummary, lnkPublishDetail, lnkAsk; static PropertyInfo lnkPresent;
        static bool Bind()
        {
            if (lnkAsk != null) return true;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = asm.GetType("SharedIds"); } catch (Exception) { continue; }
                if (t == null) continue;
                lnkSummary = t.GetField("Summary"); lnkSummaryVersion = t.GetField("SummaryVersion"); lnkDetails = t.GetField("Details"); lnkAsks = t.GetField("Asks");
                lnkPublishSummary = t.GetMethod("PublishSummary"); lnkPublishDetail = t.GetMethod("PublishDetail"); lnkAsk = t.GetMethod("Ask"); lnkPresent = t.GetProperty("Present");
                return lnkAsk != null;
            }
            return false;
        }
        static bool Present { get { try { return lnkPresent != null && (bool)lnkPresent.GetValue(null); } catch (Exception) { return false; } } }
        static bool IsHost { get { try { return Mirror.NetworkServer.active; } catch (Exception) { return false; } } }
        static void Ask(string text) { try { lnkAsk.Invoke(null, new object[] { text }); } catch (Exception e) { WalkRuntime.Warn("shared ids: asking the host", e); } }

        // ---- the guard: a game object arriving with an id one of ours holds ----
        static bool patched;
        internal static void Apply()
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(LobbyNetworking.TicketOffice), "AddTicket");
                if (target == null) { Plugin.L.LogWarning("Winter Walk: shared ids: TicketOffice.AddTicket not found: clashes with the game's objects will not be caught"); return; }
                new Harmony("bwm.winterwalk.sharedids").Patch(target, prefix: new HarmonyMethod(typeof(SharedIds), nameof(AddPrefix)));
                patched = true;
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: shared ids: the clash guard was not installed: " + e.GetType().Name + ": " + e.Message); }
        }

        static bool AddPrefix(LobbyNetworking.TicketOffice __instance, LobbyNetworking.ITicketed ticketed)
        {
            try
            {
                if (Off || ticketed == null || __instance == null || parts.Count == 0) return true;
                ushort id = ticketed.ticket;
                var tickets = __instance.tickets;
                if (!tickets.TryGetValue(id, out LobbyNetworking.ITicketed there) || there == null || there.Pointer == ticketed.Pointer) return true;
                bool newOurs = byPtr.TryGetValue(ticketed.Pointer, out Part mine), oldOurs = byPtr.TryGetValue(there.Pointer, out Part held);
                if (newOurs && oldOurs) return true;      // two of ours: left to the game's own message
                if (!newOurs && !oldOurs) return true;
                Part ours = newOurs ? mine : held;
                LobbyNetworking.ITicketed game = newOurs ? there : ticketed;
                gameIds.Add(id);
                Clashes++;
                Component gc = game.TryCast<Component>();
                Last = "the game's " + (gc != null ? PathOf(gc.transform) + " (" + gc.GetIl2CppType().Name + ")" : "object") + " holds network id " + id + ", which " + ours.name + " had";
                Plugin.L.LogWarning("Winter Walk: shared ids: " + Last + ": ours moves");
                if (oldOurs) tickets.Remove(id);      // the game's object takes its own id
                clashOut.Enqueue((ours.key, id));
                return !newOurs;
            }
            catch (Exception) { return true; }
        }

        void Update()
        {
            try
            {
                if (Off || (Plugin.SharedIdsOn != null && !Plugin.SharedIdsOn.Value)) { State = "off"; return; }
                bool inWalk = false;
                try { inWalk = Mirror.NetworkClient.localPlayer != null; } catch (Exception) { }
                if (!inWalk) { if (parts.Count > 0) Clear(); seenBuilds = -1; State = "not in a walk"; return; }
                float now = Time.unscaledTime;
                int builds = StartFade.Builds;
                if (builds != seenBuilds) { seenBuilds = builds; scanAt = now + 2.5f; }
                if (scanAt > 0f && now >= scanAt) { scanAt = -1f; Scan(); }
                if (parts.Count == 0) return;
                if (!Bind() || !Present) { State = parts.Count + " parts listed; no SharedIds link in the loaded packs (The Tree pack older than the plugin?): not checked"; return; }
                if (TestShift > 0) { int k = TestShift; TestShift = 0; Shift(k); }
                if (TestSelf > 0) { int k = TestSelf; TestSelf = 0; SelfTest(k); }
                if (TestDump) { TestDump = false; Dump(@"Z:\Temp\claude\BigWalkMods\ids-dump.txt"); }
                bool host = IsHost;
                while (clashOut.Count > 0)
                {
                    var (key, id) = clashOut.Dequeue();
                    if (host) MoveFree(key); else Ask("clash " + id + " " + key.ToString("x16"));
                }
                if (host) HostTick(now); else JoinerTick(now);
            }
            catch (Exception e) { State = "stopped: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: shared ids: " + State + "\n" + e.StackTrace); Off = true; }
        }

        static void Clear() { parts.Clear(); byPtr.Clear(); byPuzzle.Clear(); byKey.Clear(); gameIds.Clear(); }

        // ---- the list ----
        static readonly string[] Kinds = { "PeckSwitch", "TrackedPeckState", "PlayerPose", "StickyPlatform", "PropHome" };
        void Scan()
        {
            Clear();
            var started = DateTime.UtcNow;
            // every puzzle's root (the SDK builds each under a holder, then sets it at the top of the scene); our radios
            // are left to Radios, which takes the host's ids itself and may still be making them now
            var roots = new List<Transform>();
            var seenRoots = new HashSet<IntPtr>();
            foreach (BigPuzzleSDK.PuzzleSDK sdk in WalkRuntime.Roots())
            {
                if (sdk == null) continue;
                Transform r = sdk.transform.root;
                if (seenRoots.Add(r.Pointer)) roots.Add(r);
            }
            roots.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (Transform root in roots)
            {
                var ordinal = new Dictionary<string, int>();
                string puzzle = root.name;
                foreach (Il2CppSystem.Type type in new[] { Il2CppType.Of<PeckSwitch>(), Il2CppType.Of<TrackedPeckState>(), Il2CppType.Of<PlayerPose>(), Il2CppType.Of<StickyPlatform>(), Il2CppType.Of<PropHome>() })
                {
                    string kind = type.Name;
                    foreach (Component c in root.GetComponentsInChildren(type, true))
                    {
                        if (c == null) continue;
                        var tick = c.TryCast<LobbyNetworking.ITicketed>();
                        if (tick == null) continue;
                        bool radio = false;
                        for (Transform t = c.transform; t != null && t != root && !radio; t = t.parent) radio = t.name == "Radio Set";
                        if (radio) continue;
                        string name = puzzle + "/" + Named(c.transform, root, out _) + "|" + kind;
                        ordinal.TryGetValue(name, out int n); ordinal[name] = n + 1;
                        if (n > 0) name += "|" + n;
                        var p = new Part { puzzle = puzzle, name = name, key = Fnv(name), comp = c, tick = tick, ptr = tick.Pointer };
                        if (byKey.ContainsKey(p.key)) continue;      // (a 64-bit clash of names: never seen)
                        parts.Add(p); byPtr[p.ptr] = p; byKey[p.key] = p;
                        if (!byPuzzle.TryGetValue(puzzle, out var list)) byPuzzle[puzzle] = list = new List<Part>();
                        list.Add(p);
                    }
                }
            }
            // parts already sharing an id with one of the game's own objects (the SDK's copy of a game object can keep its
            // original's id: Hold the Star's gourd box answered to the spawn's gourd box, 1478, until 2026-12-09)
            try
            {
                var office = LobbyNetworking.TicketOffice.instance.tickets;
                foreach (Part p in parts)
                {
                    ushort id = p.Ticket;
                    if (id == 0 || !office.TryGetValue(id, out var there) || there == null || there.Pointer == p.ptr || byPtr.ContainsKey(there.Pointer)) continue;
                    Component gc = there.TryCast<Component>();
                    gameIds.Add(id); Clashes++;
                    Plugin.L.LogWarning("Winter Walk: shared ids: " + p.name + " has network id " + id + ", the game's " + (gc != null ? PathOf(gc.transform) : "object") + "'s: ours moves");
                    clashOut.Enqueue((p.key, id));
                }
            }
            catch (Exception e) { WalkRuntime.Warn("shared ids: looking for parts on the game's own ids", e); }
            seenSummary = -1; published = ""; asked.Clear(); chunks.Clear(); settled.Clear(); lastSummaryHash.Clear(); dirty = true;
            State = parts.Count + " parts in " + byPuzzle.Count + " puzzles listed";
            Plugin.L.LogInfo("Winter Walk: shared ids: " + State + " in " + (DateTime.UtcNow - started).TotalMilliseconds.ToString("0") + " ms" + (patched ? "" : " (no clash guard)"));
        }

        // a part's name: its path under the root, each step with its ordinal among same-named siblings
        static string Named(Transform t, Transform root, out string puzzle)
        {
            var steps = new List<string>();
            puzzle = "";
            for (Transform at = t; at != null && at != root; at = at.parent)
            {
                Transform parent = at.parent;
                string n = at.name;
                int same = 0;
                if (parent != null)
                    for (int i = 0, count = parent.childCount; i < count; i++)
                    {
                        Transform s = parent.GetChild(i);
                        if (s == at) break;
                        if (s.name == n) same++;
                    }
                steps.Add(same > 0 ? n + "~" + same : n);
                if (parent == root) puzzle = n;
            }
            steps.Reverse();
            return string.Join("/", steps);
        }

        static ulong Fnv(string s)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 1099511628211UL; }
            return h;
        }

        static string PuzzleHash(List<Part> list)
        {
            var pairs = new List<(ulong, ushort)>(list.Count);
            foreach (Part p in list) pairs.Add((p.key, p.Ticket));
            pairs.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            ulong h = 14695981039346656037UL;
            foreach (var (k, id) in pairs) { h ^= k; h *= 1099511628211UL; h ^= id; h *= 1099511628211UL; }
            return list.Count + ":" + h.ToString("x16");
        }

        // ---- the host ----
        void HostTick(float now)
        {
            var asks = lnkAsks != null ? lnkAsks.GetValue(null) as Queue<string> : null;
            while (asks != null && asks.Count > 0)
            {
                string a = asks.Dequeue();
                if (a.StartsWith("need ", StringComparison.Ordinal)) QueueDetail(a.Substring(5));
                else if (a == "resend") JoinFlood.AskResend();
                else if (a.StartsWith("clash ", StringComparison.Ordinal))
                {
                    string[] w = a.Split(' ');
                    if (w.Length >= 3 && ushort.TryParse(w[1], out ushort id) && ulong.TryParse(w[2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong key))
                    {
                        gameIds.Add(id);
                        if (byKey.TryGetValue(key, out Part p) && p.Ticket == id) { Clashes++; Plugin.L.LogWarning("Winter Walk: shared ids: a joiner's game holds network id " + id + ", which " + p.name + " had: ours moves"); MoveFree(key); }
                    }
                }
            }
            if (detailOut.Count > 0 && now >= nextDetail) { nextDetail = now + 0.3f; try { lnkPublishDetail.Invoke(null, new object[] { detailOut.Dequeue() }); } catch (Exception e) { WalkRuntime.Warn("shared ids: publishing a puzzle's list", e); } }
            if (!dirty && now < nextSummary) return;
            dirty = false; nextSummary = now + 10f;
            var names = new List<string>(byPuzzle.Keys); names.Sort(StringComparer.Ordinal);
            var sb = new StringBuilder("S1|").Append(parts.Count).Append('|');
            for (int i = 0; i < names.Count; i++) { if (i > 0) sb.Append(';'); sb.Append(names[i]).Append(':').Append(PuzzleHash(byPuzzle[names[i]])); }
            string text = sb.ToString();
            if (text == published) return;
            published = text;
            try { lnkPublishSummary.Invoke(null, new object[] { text }); } catch (Exception e) { WalkRuntime.Warn("shared ids: publishing the summary", e); }
            State = "host: " + parts.Count + " parts in " + byPuzzle.Count + " puzzles published" + (Moved > 0 ? "; " + Moved + " moved off the game's ids" : "");
        }

        void QueueDetail(string puzzle)
        {
            if (!byPuzzle.TryGetValue(puzzle, out var list)) return;
            const int PerChunk = 600;
            int n = (list.Count + PerChunk - 1) / PerChunk;
            for (int c = 0; c < n; c++)
            {
                var sb = new StringBuilder("D1|").Append(puzzle).Append('|').Append(c + 1).Append('/').Append(n).Append('|');
                for (int i = c * PerChunk, end = Math.Min(list.Count, (c + 1) * PerChunk); i < end; i++)
                {
                    if (i > c * PerChunk) sb.Append(',');
                    sb.Append(list[i].key.ToString("x16")).Append(':').Append(list[i].Ticket);
                }
                detailOut.Enqueue(sb.ToString());
            }
            Plugin.L.LogInfo("Winter Walk: shared ids: a joiner asked for " + puzzle + "'s " + list.Count + " ids (" + n + " part" + (n == 1 ? "" : "s") + ")");
        }

        // host: a part of ours moved to the lowest id nothing here uses, from 63000 up
        void MoveFree(ulong key)
        {
            if (!byKey.TryGetValue(key, out Part p)) return;
            var office = LobbyNetworking.TicketOffice.instance;
            var used = new HashSet<ushort>(gameIds);
            foreach (Part q in parts) used.Add(q.Ticket);
            for (int id = 63000; id <= ushort.MaxValue; id++)
            {
                ushort u = (ushort)id;
                if (used.Contains(u)) continue;
                try { if (office != null && office.tickets.TryGetValue(u, out var there) && there != null) continue; } catch (Exception) { }
                Retick(new List<(Part, ushort)> { (p, u) }, office);
                Moved++; dirty = true;
                Last = p.name + " moved to network id " + u;
                Plugin.L.LogInfo("Winter Walk: shared ids: " + Last);
                return;
            }
        }

        // ---- a joiner ----
        void JoinerTick(float now)
        {
            var details = lnkDetails != null ? lnkDetails.GetValue(null) as Queue<string> : null;
            while (details != null && details.Count > 0) TakeDetail(details.Dequeue());
            int version = lnkSummaryVersion != null ? (int)lnkSummaryVersion.GetValue(null) : 0;
            if (version == seenSummary && now < nextAskCheck) return;
            seenSummary = version; nextAskCheck = now + 5f;
            string text = lnkSummary != null ? lnkSummary.GetValue(null) as string : null;
            if (string.IsNullOrEmpty(text) || !text.StartsWith("S1|", StringComparison.Ordinal)) { State = parts.Count + " parts listed; waiting for the host's list"; return; }
            string[] f = text.Split('|');
            if (f.Length < 3) return;
            int same = 0, differ = 0, missing = 0, uneven = 0;
            var wrong = new List<string>();
            foreach (string entry in f[2].Split(';'))
            {
                int colon = entry.IndexOf(':');
                if (colon <= 0) continue;
                string puzzle = entry.Substring(0, colon), theirs = entry.Substring(colon + 1);
                lastSummaryHash[puzzle] = theirs;
                if (!byPuzzle.TryGetValue(puzzle, out var list)) { missing++; continue; }
                if (PuzzleHash(list) == theirs) { same++; continue; }
                // (taken already, as far as it goes: parts that are on one PC only make the hashes differ for good)
                if (settled.TryGetValue(puzzle, out string was) && was == theirs) { same++; uneven++; continue; }
                differ++; wrong.Add(puzzle);
                if (!asked.TryGetValue(puzzle, out float at) || now - at > 8f) { asked[puzzle] = now; Ask("need " + puzzle); }
            }
            State = "joiner: " + same + " puzzles the same as the host" + (uneven > 0 ? " (" + uneven + " with parts on one PC only)" : "") + (differ > 0 ? ", " + differ + " being put right (" + string.Join(", ", wrong) + ")" : "") + (missing > 0 ? ", " + missing + " not here" : "") + (Moved > 0 ? "; " + Moved + " parts moved to the host's ids" : "");
            if (differ == 0 && same > 0 && Last.IndexOf("same as the host", StringComparison.Ordinal) < 0)
            {
                Last = "every part of " + same + " puzzles has the same network id as on the host";
                Plugin.L.LogInfo("Winter Walk: shared ids: " + Last + " (" + parts.Count + " parts)");
            }
        }

        void TakeDetail(string text)
        {
            string[] f = text.Split('|');
            if (f.Length < 4 || f[0] != "D1") return;
            string puzzle = f[1];
            string[] pn = f[2].Split('/');
            if (pn.Length != 2 || !int.TryParse(pn[0], out int part) || !int.TryParse(pn[1], out int count) || part < 1 || part > count) return;
            if (!chunks.TryGetValue(puzzle, out var got) || got.Length != count) chunks[puzzle] = got = new string[count];
            got[part - 1] = f[3];
            foreach (string s in got) if (s == null) return;
            chunks.Remove(puzzle);
            if (!byPuzzle.TryGetValue(puzzle, out var list)) return;
            var theirs = new Dictionary<ulong, ushort>();
            foreach (string s in got)
                foreach (string pair in s.Split(','))
                {
                    int colon = pair.IndexOf(':');
                    if (colon <= 0) continue;
                    if (ulong.TryParse(pair.Substring(0, colon), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong k) && ushort.TryParse(pair.Substring(colon + 1), out ushort id)) theirs[k] = id;
                }
            var changes = new List<(Part, ushort)>();
            int onlyHere = 0;
            foreach (Part p in list)
            {
                if (!theirs.TryGetValue(p.key, out ushort id)) { onlyHere++; continue; }
                if (p.Ticket != id) changes.Add((p, id));
            }
            int onlyThere = 0;
            foreach (ulong k in theirs.Keys) if (!byKey.ContainsKey(k)) onlyThere++;
            Retick(changes, LobbyNetworking.TicketOffice.instance);
            Moved += changes.Count;
            if (lastSummaryHash.TryGetValue(puzzle, out string hostHash)) settled[puzzle] = hostHash;
            Last = puzzle + ": " + changes.Count + " parts took the host's network ids" + (onlyHere > 0 ? "; " + onlyHere + " parts only on this PC" : "") + (onlyThere > 0 ? "; " + onlyThere + " only on the host's" : "");
            if (changes.Count > 0 || onlyHere > 0 || onlyThere > 0) Plugin.L.LogWarning("Winter Walk: shared ids: " + Last);
            if (changes.Count > 0 && !selfTesting) Ask("resend");
            nextAskCheck = 0f;
        }

        // ---- moving parts to other ids, in two steps (so two parts can swap) ----
        static void Retick(List<(Part p, ushort id)> changes, LobbyNetworking.TicketOffice office)
        {
            if (changes.Count == 0) return;
            Il2CppSystem.Collections.Generic.Dictionary<ushort, LobbyNetworking.ITicketed> tickets = null;
            try { tickets = office != null ? office.tickets : null; } catch (Exception) { }
            foreach (var (p, _) in changes)
            {
                ushort old = p.Ticket;
                try { if (tickets != null && tickets.TryGetValue(old, out var there) && there != null && there.Pointer == p.ptr) tickets.Remove(old); } catch (Exception) { }
            }
            foreach (var (p, id) in changes)
            {
                SetTicket(p, id);
                if (tickets == null) continue;
                try
                {
                    if (tickets.TryGetValue(id, out var there) && there != null && there.Pointer != p.ptr)
                    {
                        if (byPtr.ContainsKey(there.Pointer)) tickets[id] = p.tick;      // one of ours that is moving on too
                        else { Plugin.L.LogWarning("Winter Walk: shared ids: network id " + id + " is the game's own here, so " + p.name + " cannot take it"); gameIds.Add(id); clashOut.Enqueue((p.key, id)); }
                    }
                    else tickets[id] = p.tick;
                }
                catch (Exception e) { WalkRuntime.Warn("shared ids: registering a moved id", e); }
            }
        }

        static void SetTicket(Part p, ushort id)
        {
            Component c = p.comp;
            PeckSwitch ps = c.TryCast<PeckSwitch>();
            if (ps != null) { ps.useTicket = true; ps.ticket = id; ps.shellReference = new SeaShell.ShellReference(id); return; }
            TrackedPeckState ts = c.TryCast<TrackedPeckState>();
            if (ts != null) { ts.ticket = id; ts.shellReference = new SeaShell.ShellReference(id); return; }
            PlayerPose pp = c.TryCast<PlayerPose>();
            if (pp != null) { pp.ticket = id; pp.shellReference = new SeaShell.ShellReference(id); return; }
            StickyPlatform sp = c.TryCast<StickyPlatform>();
            if (sp != null) { sp.ticket = id; return; }
            PropHome ph = c.TryCast<PropHome>();
            if (ph != null) { ph.ticket = id; ph.shellReference = new SeaShell.ShellReference(id); }
        }

        // for tests: move k of this PC's parts (from the middle of the list) to other parts' ids, as a drift would
        void Shift(int k)
        {
            if (parts.Count < 4) return;
            var changes = new List<(Part, ushort)>();
            int start = parts.Count / 2;
            for (int i = 0; i < k && start + i + 1 < parts.Count; i++) changes.Add((parts[start + i], parts[start + i + 1].Ticket));
            var office = LobbyNetworking.TicketOffice.instance;
            // (a rotation: each takes the next one's id; the last takes the first's)
            if (changes.Count > 0) changes[changes.Count - 1] = (changes[changes.Count - 1].Item1, parts[start].Ticket);
            Retick(changes, office);
            Last = "test: " + changes.Count + " parts moved to wrong ids, from " + parts[start].name;
            Plugin.L.LogInfo("Winter Walk: shared ids: " + Last);
            dirty = true; seenSummary = -1; nextAskCheck = 0f;
        }

        // the joiner's path on one PC: this PC's own lists as the host would send them, a drift, then each list taken
        void SelfTest(int k)
        {
            var before = new Dictionary<string, string>();
            foreach (var kv in byPuzzle) before[kv.Key] = PuzzleHash(kv.Value);
            var saved = new List<string>(detailOut); detailOut.Clear();
            foreach (string puzzle in byPuzzle.Keys) QueueDetail(puzzle);
            var lists = new List<string>(detailOut); detailOut.Clear();
            foreach (string d in saved) detailOut.Enqueue(d);
            Shift(k);
            int wrong = 0; foreach (var kv in byPuzzle) if (PuzzleHash(kv.Value) != before[kv.Key]) wrong++;
            int movedBefore = Moved;
            selfTesting = true;
            try { foreach (string d in lists) TakeDetail(d); } finally { selfTesting = false; }
            int still = 0; foreach (var kv in byPuzzle) if (PuzzleHash(kv.Value) != before[kv.Key]) still++;
            int office = 0;
            try { var t = LobbyNetworking.TicketOffice.instance.tickets; foreach (Part p in parts) if (t.TryGetValue(p.Ticket, out var there) && there != null && there.Pointer == p.ptr) office++; } catch (Exception) { }
            Last = "self test: " + k + " parts shifted made " + wrong + " puzzles differ; the host's lists moved " + (Moved - movedBefore) + " back; " + still + " still differ; " + office + " of " + parts.Count + " parts registered under their id";
            Plugin.L.LogInfo("Winter Walk: shared ids: " + Last);
            dirty = true;
        }

        static void Dump(string file)
        {
            var lines = new List<string>();
            int none = 0, other = 0, zero = 0;
            Il2CppSystem.Collections.Generic.Dictionary<ushort, LobbyNetworking.ITicketed> t = null;
            try { t = LobbyNetworking.TicketOffice.instance.tickets; } catch (Exception) { }
            foreach (Part p in parts)
            {
                ushort id = p.Ticket; string where;
                if (id == 0) { where = "no id"; zero++; }
                else if (t == null || !t.TryGetValue(id, out var there) || there == null) { where = "not registered" + (p.comp.gameObject.activeInHierarchy ? "" : " (inactive)"); none++; }
                else if (there.Pointer == p.ptr) where = "ok";
                else { Component oc = there.TryCast<Component>(); where = "HELD BY " + (oc != null ? PathOf(oc.transform) : "?"); other++; }
                lines.Add(id + "	" + where + "	" + p.name);
            }
            lines.Sort(StringComparer.Ordinal);
            lines.Insert(0, parts.Count + " parts: " + zero + " with no id, " + none + " not registered, " + other + " held by something else");
            System.IO.File.WriteAllLines(file, lines);
            Last = "dump: " + lines[0];
        }

        static string PathOf(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (Transform at = t.parent; at != null; at = at.parent) sb.Insert(0, at.name + "/");
            return sb.ToString();
        }
    }
}
