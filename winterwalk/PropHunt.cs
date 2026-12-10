using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace WinterWalk
{
    // Prop hunt in the summit's warehouse (the PropHunt pack; the user, 2026-12-09: "one player signs up as the seeker (and is
    // blinded for 60s) while the other players assume the appearance of common warehouse objects ... The hunter gets n + 1
    // tries to guess, where n is the number of players. If he fails, hiders win"; they chose hiders who move as their object
    // and line up when they stand still, a disguise copied from the object looked at, and no clock).
    //
    // Only the host decides, and publishes one line through the pack's PropHuntControl ("prop hunt"):
    //   P1|phase|t0|seeker|tries|total|players|found|disguises|winner
    // phase 0 idle, 1 hiding (HideSeconds), 2 seeking, 3 over (OverSeconds, then idle); players and found are net ids
    // (comma), disguises "id:kind" (a test dummy "id:kind:x:z", ids from DummyBase), winner 1 the seeker, 2 the hiders.
    // Every PC reads it and:
    //  - the seeker's own PC holds its screen dark while hiding, and keeps its player in the booth;
    //  - every disguised player's model is hidden and a copy of their kind ("Hunt Kinds/<kind>") follows them, turned the way
    //    they go and bobbing as they walk; standing still 0.6 s it snaps square to the warehouse and sits still;
    //  - the tries lamps over the booth show the tries left (all lit when the seeker wins, all dark when the hiders do).
    // A player's PC tells the host (PropHuntControl.Ask): "seek <id>" (use on the SEEKER plate inside the warehouse, in idle
    // or over), "giveup <id>" (the seeker, on the plate again), "disguise <id> <kind>" (a hider, use on a warehouse thing
    // within DisguiseReach while hiding), "tag <seeker> <hider>" / "miss <seeker> <name>" (the seeker, use within GuessReach
    // while seeking: a disguise's box, else a warehouse thing's collider; nothing in reach costs nothing).
    // A hider who leaves the warehouse or the walk is out (counted found); the seeker leaving ends it for the hiders.
    // Tests: TestSeek (this PC's player signs up, alone allowed while TestSolo), TestDummyKind k (the host adds a dummy hider
    // of kind k at TestDummyX/Z, TestDummyY metres over the floor: then tag or miss it), TestHider k (this PC's player dressed as kind k through the others'
    // path), TestGuess (the seeker's use now), State, Last.
    public class PropHunt : MonoBehaviour
    {
        public PropHunt(IntPtr ptr) : base(ptr) { }

        public static float HideSeconds = 60f, OverSeconds = 15f, DisguiseReach = 2.5f, GuessReach = 8f, PlateReach = 3f, SnapAfter = 0.6f;
        public static bool Off, TestSolo, TestSeek, TestGuess, TestReset;      // TestReset: the host drops the round (back to idle)
        public static int TestDummyKind = -1, TestHider = -1;
        public static float TestDummyX, TestDummyZ, TestDummyY;      // (Y: over the warehouse's floor, for a dummy on a deck)
        public static string State = "not loaded", Last = "";
        // how far this PC's camera is inside the warehouse (0..1, eased): the game's fog is taken away by it (Plugin.cs, as in
        // the Crystal Cavern), or the hall's far end, 50 m off, stood in a blue haze as if outdoors
        public static float Indoor;
        // the warehouse's baked light, live (BWM/Warehouse: the lamps', the fill's and the daylight's strengths; 1 as built)
        public static float LightGain = 1f, FillGain = 1f, SkyGain = 1f;
        float shownGain = -1f, shownFill = -1f, shownSky = -1f;
        const uint DummyBase = 4000000000u;

        // (the pack's PropHuntPuzzle.Kinds, in the same order: the index goes over the network)
        static readonly string[] Kinds = { "Small Box", "Big Box", "Crate", "Drum", "Barrel", "Cone", "Pallets", "Extinguisher", "Bin", "Trolley", "Paint Tins", "Ladder",
            "Cable Reel", "Gas Bottle", "Tyres", "Toolbox", "Bucket", "Sacks", "Jerry Can", "Present", "Filing Cabinet", "Office Chair", "Pallet Jack", "Wrapped Pallet",
            "IBC Tank", "Roll Cage", "Bale", "Water Cooler", "Floor Fan", "Safety Barrier" };

        // ---- the round ----
        sealed class Round
        {
            public int phase; public double t0; public uint seeker; public int tries, total, winner;
            public List<uint> players = new List<uint>(), found = new List<uint>();
            public Dictionary<uint, int> disguise = new Dictionary<uint, int>();
            public Dictionary<uint, Vector3> dummyAt = new Dictionary<uint, Vector3>();      // x, height over the floor, z
        }
        Round round = new Round();
        string published = ""; int seenVersion = -1;

        static string Encode(Round r)
        {
            var sb = new StringBuilder("P1|");
            sb.Append(r.phase).Append('|').Append(r.t0.ToString("0.000", CultureInfo.InvariantCulture)).Append('|').Append(r.seeker).Append('|').Append(r.tries).Append('|').Append(r.total).Append('|');
            sb.Append(string.Join(",", r.players)).Append('|').Append(string.Join(",", r.found)).Append('|');
            var parts = new List<string>();
            foreach (var kv in r.disguise)
                parts.Add(kv.Key + ":" + kv.Value + (r.dummyAt.TryGetValue(kv.Key, out Vector3 at) ? ":" + at.x.ToString("0.00", CultureInfo.InvariantCulture) + ":" + at.z.ToString("0.00", CultureInfo.InvariantCulture)
                    + (at.y != 0f ? ":" + at.y.ToString("0.00", CultureInfo.InvariantCulture) : "") : ""));
            parts.Sort(StringComparer.Ordinal);
            sb.Append(string.Join(";", parts)).Append('|').Append(r.winner);
            return sb.ToString();
        }

        static bool Decode(string text, Round r)
        {
            if (string.IsNullOrEmpty(text) || !text.StartsWith("P1|", StringComparison.Ordinal)) return false;
            string[] f = text.Split('|');
            if (f.Length < 10) return false;
            var inv = CultureInfo.InvariantCulture;
            r.phase = int.Parse(f[1], inv); r.t0 = double.Parse(f[2], inv); r.seeker = uint.Parse(f[3], inv); r.tries = int.Parse(f[4], inv); r.total = int.Parse(f[5], inv);
            r.players.Clear(); foreach (string s in f[6].Split(',')) if (s.Length > 0) r.players.Add(uint.Parse(s, inv));
            r.found.Clear(); foreach (string s in f[7].Split(',')) if (s.Length > 0) r.found.Add(uint.Parse(s, inv));
            r.disguise.Clear(); r.dummyAt.Clear();
            foreach (string s in f[8].Split(';'))
            {
                if (s.Length == 0) continue;
                string[] w = s.Split(':');
                uint id = uint.Parse(w[0], inv);
                r.disguise[id] = int.Parse(w[1], inv);
                if (w.Length >= 4) r.dummyAt[id] = new Vector3(float.Parse(w[2], inv), w.Length >= 5 ? float.Parse(w[4], inv) : 0f, float.Parse(w[3], inv));
            }
            r.winner = int.Parse(f[9], inv);
            return true;
        }

        // ---- the pack ----
        Transform packRoot, kindsRoot, plate, boothInside, indoors;
        readonly GameObject[] lampOn = new GameObject[10], lampOff = new GameObject[10];
        float nextLook;

        bool Find()
        {
            packRoot = null;
            GameObject root = GameObject.Find("PropHunt");
            if (root == null) { State = "no PropHunt pack loaded"; return false; }
            packRoot = root.transform;
            kindsRoot = packRoot.Find("Hunt Kinds"); plate = packRoot.Find("Seeker Plate"); boothInside = packRoot.Find("Seeker Booth Inside"); indoors = packRoot.Find("Indoors Warehouse");
            for (int k = 1; k <= 9; k++)
            {
                Transform on = packRoot.Find("Hunt Lamp " + k + " On"), off = packRoot.Find("Hunt Lamp " + k + " Off");
                lampOn[k] = on != null ? on.gameObject : null; lampOff[k] = off != null ? off.gameObject : null;
            }
            if (kindsRoot == null || plate == null || indoors == null) { State = "the PropHunt pack lacks parts"; packRoot = null; return false; }
            Plugin.L.LogInfo("Winter Walk: prop hunt: the warehouse is loaded (" + kindsRoot.childCount + " kinds)");
            return true;
        }

        // ---- the link, by reflection ----
        static FieldInfo lnkState, lnkVersion, lnkAsks; static MethodInfo lnkPublish, lnkAsk;
        static bool Bind()
        {
            if (lnkAsk != null) return true;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = asm.GetType("PropHuntControl"); } catch (Exception) { continue; }
                if (t == null) continue;
                lnkState = t.GetField("State"); lnkVersion = t.GetField("Version"); lnkAsks = t.GetField("Asks");
                lnkPublish = t.GetMethod("Publish"); lnkAsk = t.GetMethod("Ask");
                return lnkAsk != null;
            }
            return false;
        }
        static void Ask(string text) { try { lnkAsk.Invoke(null, new object[] { text }); } catch (Exception) { } }
        static bool IsHost { get { try { return Mirror.NetworkServer.active; } catch (Exception) { return false; } } }
        static uint NetId(PlayerCharacter pc) { try { return pc.netId; } catch (Exception) { return 0; } }
        static PlayerCharacter PlayerById(uint id)
        {
            try
            {
                var all = PlayerCharacter.allPlayerCharacters;
                for (int i = 0; all != null && i < all.Count; i++) { PlayerCharacter pc = all[i]; if (pc != null && pc.netId == id) return pc; }
            }
            catch (Exception) { }
            return null;
        }
        bool Inside(Vector3 p)
        {
            if (indoors == null) return false;
            Vector3 l = indoors.InverseTransformPoint(p);
            return Math.Abs(l.x) <= 0.5f && l.y >= -0.6f && l.y <= 0.5f && Math.Abs(l.z) <= 0.5f;
        }

        int useAction = -1; float nextAction;
        bool UseDown()
        {
            if (useAction < 0 && Time.unscaledTime >= nextAction)
            {
                nextAction = Time.unscaledTime + 5f;
                try { for (int id = 0; id < 256; id++) { Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id); if (a != null && a.name == "use") { useAction = a.id; break; } } } catch (Exception) { }
            }
            if (useAction < 0) return false;
            try { Rewired.Player p = Rewired.ReInput.players.GetPlayer(0); return p != null && p.GetButtonDown(useAction); } catch (Exception) { return false; }
        }

        void Update()
        {
            try
            {
                if (Off) { State = "off"; return; }
                PlayerCharacter me = null;
                try { var id = Mirror.NetworkClient.localPlayer; me = id != null ? id.GetComponent<PlayerCharacter>() : null; } catch (Exception) { }
                if (me == null) { packRoot = null; round = new Round(); published = ""; seenVersion = -1; ClearDressed(); Indoor = 0f; State = "not in a walk"; return; }
                float now = Time.unscaledTime;
                if (packRoot == null)
                {
                    if (now < nextLook || !Setup.Turn()) return;
                    nextLook = now + 5f;
                    if (!Find()) return;
                }
                if (!Bind()) { State = "no PropHuntControl in the pack (older than the plugin?)"; return; }
                double clock = Mirror.NetworkTime.time;
                bool host = IsHost;
                if (host) HostTick(clock);
                else
                {
                    int version = lnkVersion != null ? (int)lnkVersion.GetValue(null) : 0;
                    if (version != seenVersion) { seenVersion = version; var r = new Round(); if (Decode(lnkState.GetValue(null) as string, r)) round = r; else Warn("a round state this PC cannot read"); }
                }
                Local(me, clock, now);
                Dress(now);
                Lamps();
                Camera view = Camera.main;
                float inside = view != null && Inside(view.transform.position) ? 1f : 0f;
                Indoor = inside > Indoor ? Math.Min(inside, Indoor + Time.unscaledDeltaTime * 1.5f) : Math.Max(inside, Indoor - Time.unscaledDeltaTime * 1.5f);
                if (LightGain != shownGain || FillGain != shownFill || SkyGain != shownSky)
                {
                    shownGain = LightGain; shownFill = FillGain; shownSky = SkyGain;
                    Shader.SetGlobalFloat("_BwmHuntGain", Math.Max(0.001f, LightGain)); Shader.SetGlobalFloat("_BwmHuntFill", Math.Max(0.001f, FillGain)); Shader.SetGlobalFloat("_BwmHuntSky", Math.Max(0.001f, SkyGain));
                }
                State = Describe(clock);
            }
            catch (Exception e) { State = "stopped: " + e.GetType().Name + ": " + e.Message; Warn(State + "\n" + e.StackTrace); }
        }

        bool warned;
        void Warn(string what) { if (warned) return; warned = true; Plugin.L.LogWarning("Winter Walk: prop hunt: " + what); }

        string Describe(double clock)
        {
            Round r = round;
            switch (r.phase)
            {
                case 1: return "hiding (" + Math.Max(0.0, HideSeconds - (clock - r.t0)).ToString("0") + " s left), seeker " + r.seeker + ", " + (r.players.Count - 1) + " hiders, " + r.disguise.Count + " disguised, " + r.tries + " tries";
                case 2: return "seeking: seeker " + r.seeker + ", " + r.found.Count + " of " + (r.players.Count - 1) + " found, " + r.tries + " of " + r.total + " tries left";
                case 3: return "over: " + (r.winner == 1 ? "the seeker" : "the hiders") + " won";
                default: return "idle (the warehouse is loaded)";
            }
        }

        // ---- the host ----
        void HostTick(double clock)
        {
            Round r = round;
            if (TestReset) { TestReset = false; round = r = new Round(); Last = "test: the round dropped"; }
            var asks = lnkAsks.GetValue(null) as Queue<string>;
            while (asks != null && asks.Count > 0) HostAsk(asks.Dequeue(), clock);
            if (TestDummyKind >= 0 && r.phase == 1)
            {
                uint id = DummyBase + (uint)r.dummyAt.Count + 1;
                r.players.Add(id); r.disguise[id] = Math.Min(Kinds.Length - 1, TestDummyKind); r.dummyAt[id] = new Vector3(TestDummyX, TestDummyY, TestDummyZ);
                r.total = r.players.Count + 1; r.tries = r.total;
                Last = "test: a dummy " + Kinds[r.disguise[id]] + " at " + TestDummyX.ToString("0.0") + ", " + TestDummyZ.ToString("0.0") + (TestDummyY != 0f ? ", " + TestDummyY.ToString("0.0") + " m up" : "");
                TestDummyKind = -1;
            }
            if (r.phase == 1 && clock - r.t0 >= HideSeconds) { r.phase = 2; r.t0 = clock; Event("the seeker is let out: " + (r.players.Count - 1) + " hiders, " + r.tries + " tries"); }
            if (r.phase == 3 && clock - r.t0 >= OverSeconds) { round = r = new Round(); }
            if (r.phase == 1 || r.phase == 2)
            {
                // who has left the warehouse or the walk
                PlayerCharacter seeker = r.seeker >= DummyBase ? null : PlayerById(r.seeker);
                if (r.seeker < DummyBase && (seeker == null || !Inside(seeker.transform.position))) End(clock, 2, "the seeker left the warehouse");
                else
                    foreach (uint id in r.players.ToArray())
                    {
                        if (id == r.seeker || id >= DummyBase || r.found.Contains(id)) continue;
                        PlayerCharacter pc = PlayerById(id);
                        if (pc == null || !Inside(pc.transform.position)) { r.found.Add(id); r.disguise.Remove(id); Event("hider " + id + " left the warehouse: out"); }
                    }
                if (round.phase == 2 && AllFound(round)) End(clock, 1, "every hider found");
            }
            string text = Encode(round);
            if (text != published)
            {
                published = text;
                var check = new Round();
                OrdersCheck.Sent("prop hunt", text, Decode(text, check) && Encode(check) == text);
                try { lnkPublish.Invoke(null, new object[] { text }); } catch (Exception) { }
            }
        }

        static bool AllFound(Round r) { foreach (uint id in r.players) if (id != r.seeker && !r.found.Contains(id)) return false; return true; }

        void End(double clock, int winner, string why)
        {
            Round r = round;
            r.phase = 3; r.t0 = clock; r.winner = winner;
            r.disguise.Clear(); r.dummyAt.Clear();
            Event((winner == 1 ? "the seeker wins" : "the hiders win") + ": " + why);
        }

        void HostAsk(string a, double clock)
        {
            Round r = round;
            string[] w = a.Split(' ');
            var inv = CultureInfo.InvariantCulture;
            uint U(int i) => w.Length > i && uint.TryParse(w[i], NumberStyles.Integer, inv, out uint v) ? v : 0;
            switch (w[0])
            {
                case "seek":
                {
                    uint id = U(1);
                    if (r.phase == 1 || r.phase == 2) { if (id == r.seeker) End(clock, 2, "the seeker gave up"); return; }
                    PlayerCharacter pc = PlayerById(id);
                    if (pc == null || !Inside(pc.transform.position)) return;
                    var players = new List<uint> { id };
                    var all = PlayerCharacter.allPlayerCharacters;
                    for (int i = 0; all != null && i < all.Count; i++)
                    {
                        PlayerCharacter o = all[i];
                        if (o == null || NetId(o) == id) continue;
                        bool ghost = false; try { ghost = o.playerNetworking != null && o.playerNetworking.isGhost; } catch (Exception) { }
                        if (!ghost && Inside(o.transform.position)) players.Add(NetId(o));
                    }
                    if (players.Count < 2 && !TestSolo) { Last = "player " + id + " signed up, but nobody else is in the warehouse to hide"; return; }
                    round = r = new Round { phase = 1, t0 = clock, seeker = id };
                    r.players.AddRange(players);
                    r.total = r.tries = players.Count + 1;      // n + 1, n the players in the round (the seeker too)
                    Event("player " + id + " is the seeker: " + (players.Count - 1) + " hiders, " + r.tries + " tries");
                    return;
                }
                case "disguise":
                {
                    uint id = U(1); int kind = w.Length > 2 && int.TryParse(w[2], NumberStyles.Integer, inv, out int k) ? k : -1;
                    if (r.phase != 1 || id == r.seeker || !r.players.Contains(id) || kind < 0 || kind >= Kinds.Length) return;
                    r.disguise[id] = kind;
                    Last = "player " + id + " hides as a " + Kinds[kind];
                    return;
                }
                case "tag":
                {
                    uint seeker = U(1), hider = U(2);
                    if (r.phase != 2 || seeker != r.seeker || !r.players.Contains(hider) || hider == r.seeker || r.found.Contains(hider)) return;
                    if (!Near(seeker, hider)) return;
                    r.found.Add(hider); r.disguise.Remove(hider); r.dummyAt.Remove(hider);
                    Event("the seeker found " + (hider >= DummyBase ? "a dummy" : "player " + hider) + " (" + r.found.Count + " of " + (r.players.Count - 1) + ")");
                    if (AllFound(r)) End(clock, 1, "every hider found");
                    return;
                }
                case "miss":
                {
                    uint seeker = U(1);
                    if (r.phase != 2 || seeker != r.seeker) return;
                    r.tries--;
                    Event("the seeker guessed " + (w.Length > 2 ? string.Join(" ", w, 2, w.Length - 2) : "something") + ": wrong, " + r.tries + " tries left");
                    if (r.tries <= 0) End(clock, 2, "the seeker ran out of tries");
                    return;
                }
            }
        }

        bool Near(uint seeker, uint hider)
        {
            PlayerCharacter s = PlayerById(seeker);
            if (s == null) return false;
            Vector3 at;
            if (round.dummyAt.TryGetValue(hider, out Vector3 d)) at = DummyWorld(d);
            else { PlayerCharacter h = PlayerById(hider); if (h == null) return false; at = h.transform.position; }
            return (s.transform.position - at).magnitude <= GuessReach + 2f;
        }

        Vector3 DummyWorld(Vector3 local) => indoors.TransformPoint(new Vector3(local.x / indoors.localScale.x, -0.5f + local.y / indoors.localScale.y, local.z / indoors.localScale.z));

        void Event(string what) { Last = what; Diag.Event("prop hunt: " + what); }

        // ---- this PC: its player's presses, the seeker's dark screen and booth ----
        float darkAlpha; Texture2D black; bool guiFailed;

        void Local(PlayerCharacter me, double clock, float now)
        {
            Round r = round;
            uint mine = NetId(me);
            Camera cam = Camera.main;
            bool use = UseDown() || TestGuess;
            bool inside = Inside(me.transform.position);
            if (TestSeek) { TestSeek = false; Ask("seek " + mine); }
            if (TestHider >= 0)
            {
                // (for tests alone: the host makes a round with a dummy seeker and this PC's player hiding)
                if (IsHost && (r.phase == 0 || r.phase == 3)) { round = r = new Round { phase = 1, t0 = clock, seeker = DummyBase + 99, total = 3, tries = 3 }; r.players.Add(r.seeker); r.players.Add(mine); }
                if (r.phase == 1 && r.players.Contains(mine) && mine != r.seeker) Ask("disguise " + mine + " " + TestHider); else Last = "test: not a hider in a round now";
                TestHider = -1;
            }
            if (use && cam != null && inside)
            {
                Vector3 eye = cam.transform.position, dir = cam.transform.forward;
                TestGuess = false;
                // the plate: sign up (idle, over) or give up (the seeker)
                if (plate != null && RayBox(eye, dir, plate, PlateReach, out _) && (r.phase == 0 || r.phase == 3 || mine == r.seeker)) { Ask("seek " + mine); return; }
                if (r.phase == 1 && mine != r.seeker && r.players.Contains(mine))
                {
                    if (Physics.Raycast(eye, dir, out RaycastHit hit, DisguiseReach, ~0, QueryTriggerInteraction.Ignore) && hit.collider != null)
                    {
                        int kind = KindOf(hit.collider.name);
                        if (kind >= 0) Ask("disguise " + mine + " " + kind);
                    }
                }
                else if (r.phase == 2 && mine == r.seeker) Guess(mine, eye, dir);
            }
            TestGuess = false;
            // the seeker while hiding: a dark screen, and kept in the booth
            bool blind = r.phase == 1 && mine == r.seeker;
            darkAlpha = Mathf.MoveTowards(darkAlpha, blind ? 1f : 0f, Time.unscaledDeltaTime * (blind ? 4f : 1.5f));
            if (blind && boothInside != null && (me.transform.position - boothInside.position).sqrMagnitude > 2.2f * 2.2f)
            {
                Vector3 to = boothInside.position + Vector3.up * 0.8f;
                Diag.Touched("prop hunt");
                me.transform.position = to;
                if (me.rb != null) { me.rb.position = to; me.rb.linearVelocity = Vector3.zero; }
            }
        }

        static int KindOf(string colliderName)
        {
            if (colliderName == null || !colliderName.StartsWith("Hunt Prop ", StringComparison.Ordinal)) return -1;
            for (int k = 0; k < Kinds.Length; k++) if (colliderName.StartsWith("Hunt Prop " + Kinds[k] + " ", StringComparison.Ordinal)) return k;
            return -1;
        }

        void Guess(uint mine, Vector3 eye, Vector3 dir)
        {
            float best = GuessReach; uint who = 0; string what = null;
            foreach (var kv in dressed)
            {
                if (kv.Value.copy == null) continue;
                MeshFilter mf = kv.Value.copy.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                if (RayMesh(eye, dir, kv.Value.copy.transform, mf.sharedMesh.bounds, best, out float d) && d < best) { best = d; who = kv.Key; }
            }
            foreach (RaycastHit hit in Physics.RaycastAll(eye, dir, best, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == null || hit.distance >= best) continue;
                if (hit.collider.name.StartsWith("Hunt Clear", StringComparison.Ordinal)) continue;      // (the railings' tall walls, which the eye sees past)
                if (KindOf(hit.collider.name) >= 0) { best = hit.distance; who = 0; what = hit.collider.name; }
                else if (hit.rigidbody == null) { best = hit.distance; who = 0; what = null; }      // (a wall or shelf in the way: nothing)
            }
            if (who != 0) Ask("tag " + mine + " " + who);
            else if (what != null) Ask("miss " + mine + " " + what);
        }

        static bool RayBox(Vector3 eye, Vector3 dir, Transform box, float reach, out float dist)
        {
            // an empty's box: its scale is the size, about its middle (tested in its own frame: a unit cube)
            dist = (eye - box.position).magnitude;
            if (dist > reach + 1.5f) return false;
            return Slab(box.InverseTransformPoint(eye), box.InverseTransformDirection(dir), new Bounds(Vector3.zero, Vector3.one), 1e4f, out _);
        }

        static bool RayMesh(Vector3 eye, Vector3 dir, Transform t, Bounds b, float reach, out float dist)
        {
            // a disguise is drawn at scale 1, so its frame's distances are the world's
            return Slab(t.InverseTransformPoint(eye), t.InverseTransformDirection(dir), b, reach, out dist);
        }

        static bool Slab(Vector3 o, Vector3 d, Bounds b, float reach, out float t0)
        {
            t0 = 0f; float t1 = reach;
            for (int i = 0; i < 3; i++)
            {
                float oi = i == 0 ? o.x : i == 1 ? o.y : o.z, di = i == 0 ? d.x : i == 1 ? d.y : d.z;
                float mn = i == 0 ? b.min.x : i == 1 ? b.min.y : b.min.z, mx = i == 0 ? b.max.x : i == 1 ? b.max.y : b.max.z;
                if (Math.Abs(di) < 1e-7f) { if (oi < mn || oi > mx) return false; continue; }
                float a = (mn - oi) / di, c = (mx - oi) / di;
                if (a > c) { float tmp = a; a = c; c = tmp; }
                if (a > t0) t0 = a;
                if (c < t1) t1 = c;
                if (t0 > t1) return false;
            }
            return true;
        }

        void OnGUI()
        {
            if (guiFailed || darkAlpha <= 0f) return;
            try
            {
                if (black == null) { black = new Texture2D(1, 1); black.SetPixel(0, 0, Color.black); black.Apply(); black.hideFlags = HideFlags.HideAndDontSave; }
                GUI.depth = -9000;
                Color was = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, darkAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), black);
                GUI.color = was;
            }
            catch (Exception) { guiFailed = true; }
        }

        // ---- dressing the hiders, on every PC ----
        sealed class Dressed
        {
            public GameObject copy; public int kind; public PlayerCharacter pc;
            public List<Renderer> hidden = new List<Renderer>();
            public Vector3 lastPos; public float stillSince, yaw;
        }
        readonly Dictionary<uint, Dressed> dressed = new Dictionary<uint, Dressed>();
        Transform holder;

        void Dress(float now)
        {
            Round r = round;
            // gone or changed
            foreach (uint id in new List<uint>(dressed.Keys))
                if (!r.disguise.TryGetValue(id, out int k) || k != dressed[id].kind || (id < DummyBase && dressed[id].pc == null)) Undress(id);
            foreach (var kv in r.disguise)
            {
                if (dressed.ContainsKey(kv.Key)) continue;
                PlayerCharacter pc = kv.Key < DummyBase ? PlayerById(kv.Key) : null;
                if (kv.Key < DummyBase && pc == null) continue;
                Transform proto = kindsRoot != null && kv.Value < Kinds.Length ? kindsRoot.Find(Kinds[kv.Value]) : null;
                if (proto == null) continue;
                if (holder == null) { var h = new GameObject("Prop Hunt Disguises"); DontDestroyOnLoad(h); holder = h.transform; }
                var copy = Instantiate(proto.gameObject).Cast<GameObject>();
                copy.transform.SetParent(holder, false);
                copy.SetActive(true);
                var dr = new Dressed { copy = copy, kind = kv.Value, pc = pc };
                if (pc != null)
                    foreach (Component c in pc.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>(), true))
                    {
                        Renderer rend = c != null ? c.TryCast<Renderer>() : null;
                        if (rend != null && rend.enabled) { rend.enabled = false; dr.hidden.Add(rend); }
                    }
                dressed[kv.Key] = dr;
            }
            // follow
            float yawRoom = packRoot != null ? packRoot.eulerAngles.y : 0f;
            foreach (var kv in dressed)
            {
                Dressed d = kv.Value;
                if (d.copy == null) continue;
                Vector3 foot; float want;
                if (d.pc == null)
                {
                    foot = round.dummyAt.TryGetValue(kv.Key, out Vector3 at) ? DummyWorld(at) : d.copy.transform.position;
                    want = yawRoom;
                    d.copy.transform.SetPositionAndRotation(foot, Quaternion.Euler(0f, want, 0f));
                    continue;
                }
                foreach (Renderer rend in d.hidden) if (rend != null && rend.enabled) rend.enabled = false;      // (the game switches some on again)
                Vector3 p = d.pc.transform.position;
                foot = p - Vector3.up * 0.75f;
                float moved = (p - d.lastPos).magnitude;
                if (moved > 0.02f) { d.stillSince = now; Vector3 v = p - d.lastPos; v.y = 0f; if (v.sqrMagnitude > 1e-4f) d.yaw = Mathf.MoveTowardsAngle(d.yaw, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, 360f * Time.unscaledDeltaTime); }
                d.lastPos = p;
                bool still = now - d.stillSince >= SnapAfter;
                if (still) { float rel = Mathf.DeltaAngle(yawRoom, d.yaw); d.yaw = Mathf.MoveTowardsAngle(d.yaw, yawRoom + Mathf.Round(rel / 90f) * 90f, 400f * Time.unscaledDeltaTime); }
                float bob = still ? 0f : 0.04f * Math.Abs((float)Math.Sin(now * 9f));
                d.copy.transform.SetPositionAndRotation(foot + Vector3.up * bob, Quaternion.Euler(0f, d.yaw, 0f));
            }
        }

        void Undress(uint id)
        {
            if (!dressed.TryGetValue(id, out Dressed d)) return;
            foreach (Renderer rend in d.hidden) if (rend != null) rend.enabled = true;
            if (d.copy != null) Destroy(d.copy);
            dressed.Remove(id);
        }
        void ClearDressed() { foreach (uint id in new List<uint>(dressed.Keys)) Undress(id); }

        void Lamps()
        {
            Round r = round;
            for (int k = 1; k <= 9; k++)
            {
                bool lit = r.phase == 1 || r.phase == 2 ? k <= r.tries : r.phase == 3 && r.winner == 1;
                if (lampOn[k] != null && lampOn[k].activeSelf != lit) lampOn[k].SetActive(lit);
                if (lampOff[k] != null && lampOff[k].activeSelf == lit) lampOff[k].SetActive(!lit);
            }
        }
    }
}
