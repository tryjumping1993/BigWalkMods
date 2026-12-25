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
    //   P4|phase|t0|seeker|players|found|disguises|winner|seekSeconds|missMode|ping|deadline|pings
    // phase 0 idle, 1 hiding (HideSeconds), 2 seeking (until 'deadline' on the network clock), 3 over (OverSeconds, then
    // idle); players and found are net ids (comma), disguises "id:kind" (a test dummy "id:kind:x:z", ids from
    // DummyBase), pings "id:time" (each hider's last ping, on the network clock), winner 1 the seeker, 2 the hiders. The settings, which last for the walk and are set by the switches in
    // the warehouse between rounds: seekSeconds (300, 600, 900, 1200; 600 at first), missMode (what a wrong guess costs: 0
    // nothing, 1 MissSeconds off the clock; 0 at first), ping (1: a hider who
    // has kept within PingMove of one place gives a ping that everyone in the warehouse hears from where they are, every
    // PingEvery while seeking; moving further than that starts the wait again).
    // (The user, 2026-12-12: "Seekers in prop hunt have too little time. Should be ten minute rounds after the blind time
    // expires by default, with configurable switches within the warehouse to change how the game works"; "If hiders sit
    // for more than 120s, there should be a faint outline around them until they move 10m or more. This is also a
    // toggleable option"; they chose 30 s off the clock for a wrong guess, switches for the seek time, the wrong guess's
    // cost and the outline, and the outline seen by everyone through walls. Until then there was no clock: n + 1 tries.
    // 2026-12-16: "hiders should be highlighted after 30s of not moving by default. Once they move more than 5m, they are
    // hidden again for 30s", and "The button to initiate the game as the seeker should be in the hut, not clicking on the
    // 'seeker' logo": OutlineAfter 30, OutlineMove 5, and the button "Seeker Plate" on the hut's back wall;
    // 2026-12-24: "Change the prop hunt outline to a 'ping' sound every 60s if a player hasn't moved 10m": there is no outline
    // any more, but the ping, PingEvery 60, PingMove 10. Two hiders' pings are kept PingGap apart, or everyone who sat still
    // from the start would ping as one and the seeker could place none of them.
    // 2026-12-16 also: "Remove the limit on guesses": a wrong guess costs nothing unless the switch says 30 s, and the n + 1 tries are gone.)
    // Every PC reads it and:
    //  - the seeker's own PC holds its screen dark while hiding, and keeps its player in the booth;
    //  - every disguised player's model is hidden and a copy of their kind ("Hunt Kinds/<kind>") follows them, turned as they
    //    look (2026-12-13; their character turns with their view, and the game sends that to every PC) and bobbing as they
    //    walk; standing still 0.6 s it sits still, and settles square to the warehouse if they look within SquareWithin of
    //    it (until then it turned the way they went and always snapped to the nearest quarter turn);
    //  - the lamps over the booth are all lit when the seeker wins, dark otherwise.
    // A player's PC tells the host (PropHuntControl.Ask): "seek <id>" (use on the button inside the seeker's hut, in idle
    // or over), "set <id> seek|miss|ping" (use on a switch beside the booth, in idle or over: the setting goes on to its
    // next value), and "seek <id>" again from the seeker gives up (GiveUpAfter into seeking, never while hiding), "disguise <id> <kind>" (a hider, use on a warehouse thing
    // within DisguiseReach while hiding), "tag <seeker> <hider>" / "miss <seeker> <name>" (the seeker, use within GuessReach
    // while seeking: a disguise's box, else a warehouse thing's collider; nothing in reach costs nothing).
    // A hider who leaves the warehouse or the walk is out (counted found); the seeker leaving ends it for the hiders.
    // The warehouse's clock board (MM:SS, seven segments a digit, "Hunt Clock d s") shows the time left while seeking, the
    // hiding's while hiding, the seek time between rounds; the switches' lamps ("Hunt Set <switch> <k>") their settings.
    // Tests: TestSwitch 0|1|2 (as if this PC's player pressed the seek time's, the misses' or the ping's switch), PingEvery, PingMove,
    // MissSeconds (live), TestSeek (this PC's player signs up, alone allowed while TestSolo), TestDummyKind k (the host adds a dummy hider
    // of kind k at TestDummyX/Z, TestDummyY metres over the floor: then tag or miss it), TestHider k (this PC's player dressed as kind k through the others'
    // path), TestGuess (the seeker's use now), TestPing (a ping heard on this PC alone from TestDummyX/Z/Y), PingLevel, PingsHeard, State, Last.
    public class PropHunt : MonoBehaviour
    {
        public PropHunt(IntPtr ptr) : base(ptr) { }

        public static float HideSeconds = 60f, OverSeconds = 15f, DisguiseReach = 2.5f, GuessReach = 8f, PlateReach = 3f, SnapAfter = 0.6f;
        // a disguise turns with its player's view at up to TurnRate degrees a second (other players' turns arrive in steps);
        // standing still, a view within SquareWithin degrees of the warehouse's square settles square (0: never)
        public static float TurnRate = 900f, SquareWithin = 8f;
        public static float MissSeconds = 30f, PingEvery = 60f, PingMove = 10f, PingGap = 1.5f;
        public static float PingLevel = 1f;      // (the ping's own volume, times the game's sliders)
        public static bool TestPing; public static int PingsHeard;
        public static double GiveUpAfter = 5.0;      // (s into seeking before the hut's button gives up: the seeker comes out of the dark still facing it)
        public static int TestSwitch = -1;      // (an int: the companion cannot set a string)
        static readonly int[] SeekChoices = { 300, 600, 900, 1200 };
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
        // 2026-12-21, live as those: the contact shade under and between things (BWM/Warehouse's third volume) and how much its
        // highlights grow at a shallow angle, each times the material's (1 as built; 0: none)
        public static float ContactShade = 1f, FloorGlance = 1f;
        float shownContact = -1f, shownGlance = -1f;
        const uint DummyBase = 4000000000u;

        // (the pack's PropHuntPuzzle.Kinds, in the same order: the index goes over the network)
        static readonly string[] Kinds = { "Small Box", "Big Box", "Crate", "Drum", "Barrel", "Cone", "Pallets", "Extinguisher", "Bin", "Trolley", "Paint Tins", "Ladder",
            "Cable Reel", "Gas Bottle", "Tyres", "Toolbox", "Bucket", "Sacks", "Jerry Can", "Present", "Filing Cabinet", "Office Chair", "Pallet Jack", "Wrapped Pallet",
            "IBC Tank", "Roll Cage", "Bale", "Water Cooler", "Floor Fan", "Safety Barrier" };

        // ---- the round ----
        sealed class Round
        {
            public int phase; public double t0; public uint seeker; public int winner;
            public int seekSeconds = 600, missMode; public bool ping = true; public double deadline;
            public List<uint> players = new List<uint>(), found = new List<uint>();
            public SortedDictionary<uint, double> pings = new SortedDictionary<uint, double>();
            public Dictionary<uint, int> disguise = new Dictionary<uint, int>();
            public Dictionary<uint, Vector3> dummyAt = new Dictionary<uint, Vector3>();      // x, height over the floor, z
        }
        Round round = new Round();
        string published = ""; int seenVersion = -1;
        // a new round keeps the walk's settings
        static Round Next(Round was) => new Round { seekSeconds = was.seekSeconds, missMode = was.missMode, ping = was.ping };

        static string Encode(Round r)
        {
            var sb = new StringBuilder("P4|");
            sb.Append(r.phase).Append('|').Append(r.t0.ToString("0.000", CultureInfo.InvariantCulture)).Append('|').Append(r.seeker).Append('|');
            sb.Append(string.Join(",", r.players)).Append('|').Append(string.Join(",", r.found)).Append('|');
            var parts = new List<string>();
            foreach (var kv in r.disguise)
                parts.Add(kv.Key + ":" + kv.Value + (r.dummyAt.TryGetValue(kv.Key, out Vector3 at) ? ":" + at.x.ToString("0.00", CultureInfo.InvariantCulture) + ":" + at.z.ToString("0.00", CultureInfo.InvariantCulture)
                    + (at.y != 0f ? ":" + at.y.ToString("0.00", CultureInfo.InvariantCulture) : "") : ""));
            parts.Sort(StringComparer.Ordinal);
            sb.Append(string.Join(";", parts)).Append('|').Append(r.winner);
            sb.Append('|').Append(r.seekSeconds).Append('|').Append(r.missMode).Append('|').Append(r.ping ? 1 : 0).Append('|').Append(r.deadline.ToString("0.000", CultureInfo.InvariantCulture));
            var pings = new List<string>();
            foreach (var kv in r.pings) pings.Add(kv.Key + ":" + kv.Value.ToString("0.000", CultureInfo.InvariantCulture));
            sb.Append('|').Append(string.Join(",", pings));
            return sb.ToString();
        }

        static bool Decode(string text, Round r)
        {
            if (string.IsNullOrEmpty(text) || !text.StartsWith("P4|", StringComparison.Ordinal)) return false;
            string[] f = text.Split('|');
            if (f.Length < 13) return false;
            var inv = CultureInfo.InvariantCulture;
            r.phase = int.Parse(f[1], inv); r.t0 = double.Parse(f[2], inv); r.seeker = uint.Parse(f[3], inv);
            r.players.Clear(); foreach (string s in f[4].Split(',')) if (s.Length > 0) r.players.Add(uint.Parse(s, inv));
            r.found.Clear(); foreach (string s in f[5].Split(',')) if (s.Length > 0) r.found.Add(uint.Parse(s, inv));
            r.disguise.Clear(); r.dummyAt.Clear();
            foreach (string s in f[6].Split(';'))
            {
                if (s.Length == 0) continue;
                string[] w = s.Split(':');
                uint id = uint.Parse(w[0], inv);
                r.disguise[id] = int.Parse(w[1], inv);
                if (w.Length >= 4) r.dummyAt[id] = new Vector3(float.Parse(w[2], inv), w.Length >= 5 ? float.Parse(w[4], inv) : 0f, float.Parse(w[3], inv));
            }
            r.winner = int.Parse(f[7], inv);
            r.pings.Clear();
            r.seekSeconds = int.Parse(f[8], inv); r.missMode = int.Parse(f[9], inv); r.ping = f[10] == "1"; r.deadline = double.Parse(f[11], inv);
            foreach (string x in f[12].Split(',')) if (x.Length > 0) { string[] w = x.Split(':'); r.pings[uint.Parse(w[0], inv)] = double.Parse(w[1], inv); }
            return true;
        }

        // ---- the pack ----
        Transform packRoot, kindsRoot, plate, boothInside, boothRoom, indoors;
        readonly GameObject[] lampOn = new GameObject[10], lampOff = new GameObject[10];
        float nextLook;
        // the switches beside the booth (their boxes), their lamps, the clock board's segments, the ping
        static readonly string[] SwitchNames = { "seek", "miss", "ping" };
        readonly Transform[] switches = new Transform[3];
        readonly Dictionary<string, GameObject> setLamps = new Dictionary<string, GameObject>();
        readonly GameObject[,] clockSegs = new GameObject[4, 7];
        Transform pingSource;

        bool Find()
        {
            packRoot = null;
            GameObject root = GameObject.Find("PropHunt");
            if (root == null) { State = "no PropHunt pack loaded"; return false; }
            packRoot = root.transform;
            kindsRoot = packRoot.Find("Hunt Kinds"); plate = packRoot.Find("Seeker Plate"); boothInside = packRoot.Find("Seeker Booth Inside"); boothRoom = packRoot.Find("Seeker Booth Room"); indoors = packRoot.Find("Indoors Warehouse");
            for (int k = 1; k <= 9; k++)
            {
                Transform on = packRoot.Find("Hunt Lamp " + k + " On"), off = packRoot.Find("Hunt Lamp " + k + " Off");
                lampOn[k] = on != null ? on.gameObject : null; lampOff[k] = off != null ? off.gameObject : null;
            }
            if (kindsRoot == null || plate == null || indoors == null) { State = "the PropHunt pack lacks parts"; packRoot = null; return false; }
            // (a pack older than the switches has none of these: the round then runs on the settings it is given)
            switches[0] = packRoot.Find("Hunt Switch Seek"); switches[1] = packRoot.Find("Hunt Switch Miss"); switches[2] = packRoot.Find("Hunt Switch Ping");
            setLamps.Clear();
            foreach (string lamp in new[] { "Seek 1", "Seek 2", "Seek 3", "Seek 4", "Miss 0", "Miss 1", "Miss 2", "Ping 1" })
            {
                Transform t = packRoot.Find("Hunt Set " + lamp);
                if (t != null) setLamps[lamp] = t.gameObject;
            }
            for (int d = 0; d < 4; d++)
                for (int g = 0; g < 7; g++) { Transform t = packRoot.Find("Hunt Clock " + d + " " + "abcdefg"[g]); clockSegs[d, g] = t != null ? t.gameObject : null; }
            pingSource = packRoot.Find("Hunt Sounds/Hunt Sound Ping");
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
                if (me == null) { packRoot = null; round = new Round(); published = ""; seenVersion = -1; ClearDressed(); heard.Clear(); Indoor = 0f; State = "not in a walk"; return; }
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
                Displays(clock);
                Camera view = Camera.main;
                float inside = view != null && Inside(view.transform.position) ? 1f : 0f;
                Hear(clock, inside > 0f);
                Indoor = inside > Indoor ? Math.Min(inside, Indoor + Time.unscaledDeltaTime * 1.5f) : Math.Max(inside, Indoor - Time.unscaledDeltaTime * 1.5f);
                if (LightGain != shownGain || FillGain != shownFill || SkyGain != shownSky)
                {
                    shownGain = LightGain; shownFill = FillGain; shownSky = SkyGain;
                    Shader.SetGlobalFloat("_BwmHuntGain", Math.Max(0.001f, LightGain)); Shader.SetGlobalFloat("_BwmHuntFill", Math.Max(0.001f, FillGain)); Shader.SetGlobalFloat("_BwmHuntSky", Math.Max(0.001f, SkyGain));
                }
                if (ContactShade != shownContact || FloorGlance != shownGlance)
                {
                    shownContact = ContactShade; shownGlance = FloorGlance;
                    Shader.SetGlobalVector("_BwmHuntLook", new Vector4(Math.Max(0.001f, ContactShade), Math.Max(0.001f, FloorGlance), 0f, 0f));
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
                case 1: return "hiding (" + Math.Max(0.0, HideSeconds - (clock - r.t0)).ToString("0") + " s left), seeker " + r.seeker + ", " + (r.players.Count - 1) + " hiders, " + r.disguise.Count + " disguised";
                case 2: return "seeking: seeker " + r.seeker + ", " + r.found.Count + " of " + (r.players.Count - 1) + " found, " + Math.Max(0.0, r.deadline - clock).ToString("0") + " s left"
                    + (r.pings.Count > 0 ? ", " + r.pings.Count + " have pinged" : "") + "; " + Settings(r);
                case 3: return "over: " + (r.winner == 1 ? "the seeker" : "the hiders") + " won; " + Settings(r);
                default: return "idle (the warehouse is loaded); " + Settings(r);
            }
        }

        static string MissName(int mode) => mode == 0 ? "costs nothing" : "takes " + MissSeconds.ToString("0") + " s off the clock";
        static string Settings(Round r) => "seek " + (r.seekSeconds / 60) + " min, a wrong guess " + MissName(r.missMode) + ", pings " + (r.ping ? "on" : "off");

        // ---- the host ----
        void HostTick(double clock)
        {
            Round r = round;
            if (TestReset) { TestReset = false; round = r = Next(r); Last = "test: the round dropped"; }
            var asks = lnkAsks.GetValue(null) as Queue<string>;
            while (asks != null && asks.Count > 0) HostAsk(asks.Dequeue(), clock);
            if (TestDummyKind >= 0 && r.phase == 1)
            {
                uint id = DummyBase + (uint)r.dummyAt.Count + 1;
                r.players.Add(id); r.disguise[id] = Math.Min(Kinds.Length - 1, TestDummyKind); r.dummyAt[id] = new Vector3(TestDummyX, TestDummyY, TestDummyZ);
                Last = "test: a dummy " + Kinds[r.disguise[id]] + " at " + TestDummyX.ToString("0.0") + ", " + TestDummyZ.ToString("0.0") + (TestDummyY != 0f ? ", " + TestDummyY.ToString("0.0") + " m up" : "");
                TestDummyKind = -1;
            }
            if (r.phase == 1 && clock - r.t0 >= HideSeconds)
            {
                r.phase = 2; r.t0 = clock; r.deadline = clock + r.seekSeconds; r.pings.Clear(); rests.Clear();
                Event("the seeker is let out: " + (r.players.Count - 1) + " hiders, " + r.seekSeconds + " s; " + Settings(r));
            }
            if (r.phase == 2 && clock >= r.deadline) End(clock, 2, "the time ran out");
            if (r.phase == 3 && clock - r.t0 >= OverSeconds) { round = r = Next(r); }
            Pings(round, clock);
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
            r.disguise.Clear(); r.dummyAt.Clear(); r.pings.Clear(); rests.Clear();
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
                    // (a second press of the button just after signing up must not end the round)
                    if (r.phase == 1 || r.phase == 2) { if (id == r.seeker && r.phase == 2 && clock - r.t0 >= GiveUpAfter) End(clock, 2, "the seeker gave up"); return; }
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
                    round = r = Next(r);
                    r.phase = 1; r.t0 = clock; r.seeker = id;
                    r.players.AddRange(players);
                    Event("player " + id + " is the seeker: " + (players.Count - 1) + " hiders");
                    return;
                }
                case "set":
                {
                    uint id = U(1); string what = w.Length > 2 ? w[2] : "";
                    if (r.phase == 1 || r.phase == 2) return;      // (between rounds only)
                    PlayerCharacter pc = PlayerById(id);
                    if (pc == null || !Inside(pc.transform.position)) return;
                    if (what == "seek") { int k = Array.IndexOf(SeekChoices, r.seekSeconds); r.seekSeconds = SeekChoices[(k + 1) % SeekChoices.Length]; }
                    else if (what == "miss") r.missMode = (r.missMode + 1) % 2;
                    else if (what == "ping") r.ping = !r.ping;
                    else return;
                    Event("player " + id + " set the rules: " + Settings(r));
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
                    string guessed = w.Length > 2 ? string.Join(" ", w, 2, w.Length - 2) : "something";
                    if (r.missMode == 1)
                    {
                        r.deadline -= MissSeconds;
                        Event("the seeker guessed " + guessed + ": wrong, " + MissSeconds.ToString("0") + " s off the clock, " + Math.Max(0.0, r.deadline - clock).ToString("0") + " s left");
                        if (clock >= r.deadline) End(clock, 2, "the time ran out");
                    }
                    else Event("the seeker guessed " + guessed + ": wrong (it costs nothing)");
                    return;
                }
            }
        }

        // A hider who has kept within PingMove of one place pings every PingEvery while seeking; moving further starts them afresh
        sealed class Rest { public Vector3 at; public double since; public int pinged; }
        readonly Dictionary<uint, Rest> rests = new Dictionary<uint, Rest>();
        float nextRest; double lastPing = -1e9;
        void Pings(Round r, double clock)
        {
            if (r.phase != 2 || !r.ping) { r.pings.Clear(); rests.Clear(); lastPing = -1e9; return; }
            if (Time.unscaledTime < nextRest) return;
            nextRest = Time.unscaledTime + 0.25f;
            foreach (uint id in r.players)
            {
                if (id == r.seeker || r.found.Contains(id)) { rests.Remove(id); r.pings.Remove(id); continue; }
                if (!Where(id, out Vector3 at)) continue;
                if (!rests.TryGetValue(id, out Rest rest) || (at - rest.at).magnitude > PingMove) { rests[id] = new Rest { at = at, since = clock }; continue; }
                // (one that must wait for another's keeps its own minute)
                if (clock - rest.since < PingEvery * (rest.pinged + 1) || clock - lastPing < PingGap) continue;
                rest.pinged++; lastPing = clock; r.pings[id] = clock;
                Event((id >= DummyBase ? "a dummy" : "hider " + id) + " has kept within " + PingMove.ToString("0") + " m for " + (clock - rest.since).ToString("0") + " s: ping " + rest.pinged);
            }
        }

        // where a hider is: a test dummy's foot, or a player's middle
        bool Where(uint id, out Vector3 at)
        {
            at = Vector3.zero;
            if (round.dummyAt.TryGetValue(id, out Vector3 d)) { at = DummyWorld(d); return true; }
            PlayerCharacter pc = PlayerById(id);
            if (pc == null) return false;
            at = pc.transform.position;
            return true;
        }

        // Every PC: a ping not heard yet sounds from where its hider is, for whoever is in the warehouse. The round's text comes
        // again with every change in it and to whoever joins, so each is known by its time, and an old one is let pass.
        readonly Dictionary<uint, double> heard = new Dictionary<uint, double>();
        void Hear(double clock, bool inside)
        {
            if (TestPing) { TestPing = false; Ping(DummyWorld(new Vector3(TestDummyX, TestDummyY + 0.5f, TestDummyZ))); }
            foreach (var kv in round.pings)
            {
                if (heard.TryGetValue(kv.Key, out double last) && last == kv.Value) continue;
                heard[kv.Key] = kv.Value;
                if (inside && Math.Abs(clock - kv.Value) < 5.0 && Where(kv.Key, out Vector3 at)) Ping(at);
            }
        }

        void Ping(Vector3 at)
        {
            if (pingSource == null) return;
            AudioSource s0 = pingSource.GetComponent<AudioSource>();
            float gain = s0 != null ? Mathf.Clamp01(s0.volume) : 1f;      // (the SDK keeps the game's sliders in it)
            GameObject copy = Instantiate(pingSource.gameObject).Cast<GameObject>();
            copy.name = "Hunt Ping"; copy.transform.SetParent(null, false); copy.transform.position = at; copy.SetActive(true);
            AudioSource a = copy.GetComponent<AudioSource>();
            a.volume = Mathf.Clamp01(PingLevel * gain);
            a.Play();
            PingsHeard++;
            Destroy(copy, a.clip.length + 0.3f);
        }

        bool Near(uint seeker, uint hider)
        {
            PlayerCharacter s = PlayerById(seeker);
            if (s == null) return false;
            return Where(hider, out Vector3 at) && (s.transform.position - at).magnitude <= GuessReach + 2f;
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
            if (TestSwitch >= 0) { if (TestSwitch < SwitchNames.Length) Ask("set " + mine + " " + SwitchNames[TestSwitch]); TestSwitch = -1; }
            if (TestHider >= 0)
            {
                // (for tests alone: the host makes a round with a dummy seeker and this PC's player hiding)
                if (IsHost && (r.phase == 0 || r.phase == 3)) { round = r = Next(r); r.phase = 1; r.t0 = clock; r.seeker = DummyBase + 99; r.players.Add(r.seeker); r.players.Add(mine); }
                if (r.phase == 1 && r.players.Contains(mine) && mine != r.seeker) Ask("disguise " + mine + " " + TestHider); else Last = "test: not a hider in a round now";
                TestHider = -1;
            }
            if (use && cam != null && inside)
            {
                Vector3 eye = cam.transform.position, dir = cam.transform.forward;
                TestGuess = false;
                // the hut's button: sign up (idle, over) or give up (the seeker). RayBox asks nothing of walls, so only for a
                // player standing in the hut
                if (plate != null && InBox(boothRoom, me.transform.position) && RayBox(eye, dir, plate, PlateReach, out _)
                    && (r.phase == 0 || r.phase == 3 || (r.phase == 2 && mine == r.seeker))) { Ask("seek " + mine); return; }
                // the switches beside the booth, between rounds: each press moves its setting on (the host decides)
                if (r.phase == 0 || r.phase == 3)
                    for (int k = 0; k < switches.Length; k++)
                        if (switches[k] != null && RayBox(eye, dir, switches[k], PlateReach, out _)) { Ask("set " + mine + " " + SwitchNames[k]); return; }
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

        static bool InBox(Transform box, Vector3 p)
        {
            if (box == null) return false;
            Vector3 l = box.InverseTransformPoint(p);
            return Math.Abs(l.x) <= 0.5f && Math.Abs(l.y) <= 0.5f && Math.Abs(l.z) <= 0.5f;
        }

        static bool RayBox(Vector3 eye, Vector3 dir, Transform box, float reach, out float dist)
        {
            // an empty's box: its scale is the size, about its middle (tested in its own frame: a unit cube; the scale must go
            // into the ray's direction too: with InverseTransformDirection a look at the seek-time switches from a step aside
            // pressed the third one's, 0.95 m to its side, 2026-12-12)
            dist = (eye - box.position).magnitude;
            if (dist > reach + 1.5f) return false;
            return Slab(box.InverseTransformPoint(eye), box.InverseTransformVector(dir), new Bounds(Vector3.zero, Vector3.one), 1e4f, out _);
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
        internal static readonly HashSet<IntPtr> InDisguise = new HashSet<IntPtr>();      // the players dressed as things: their worn gear is not drawn either (GearFit)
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
                var dr = new Dressed { copy = copy, kind = kv.Value, pc = pc, yaw = pc != null ? pc.transform.eulerAngles.y : 0f };
                if (pc != null)
                    foreach (Component c in pc.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>(), true))
                    {
                        Renderer rend = c != null ? c.TryCast<Renderer>() : null;
                        if (rend != null && rend.enabled) { rend.enabled = false; dr.hidden.Add(rend); }
                    }
                dressed[kv.Key] = dr;
                if (dr.pc != null) InDisguise.Add(dr.pc.Pointer);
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
                if (moved > 0.02f) d.stillSince = now;
                d.lastPos = p;
                bool still = now - d.stillSince >= SnapAfter;
                // turned as its player looks (the user, 2026-12-13: "the prop models ... should rotate with the players'
                // viewport, so they can orient themselves realistically in the warehouse"): a player's character turns with
                // their view, which the game sends to every PC, so every PC turns the copy alike and nothing is sent
                float look = d.pc.transform.eulerAngles.y;
                if (still && SquareWithin > 0f)
                {
                    float square = yawRoom + Mathf.Round(Mathf.DeltaAngle(yawRoom, look) / 90f) * 90f;
                    if (Math.Abs(Mathf.DeltaAngle(square, look)) <= SquareWithin) look = square;      // (a box lines up with its shelf)
                }
                d.yaw = Mathf.MoveTowardsAngle(d.yaw, look, TurnRate * Time.unscaledDeltaTime);
                float bob = still ? 0f : 0.04f * Math.Abs((float)Math.Sin(now * 9f));
                d.copy.transform.SetPositionAndRotation(foot + Vector3.up * bob, Quaternion.Euler(0f, d.yaw, 0f));
            }
        }

        void Undress(uint id)
        {
            if (!dressed.TryGetValue(id, out Dressed d)) return;
            if (d.pc != null) InDisguise.Remove(d.pc.Pointer);
            foreach (Renderer rend in d.hidden) if (rend != null) rend.enabled = true;
            if (d.copy != null) Destroy(d.copy);
            dressed.Remove(id);
        }
        void ClearDressed() { foreach (uint id in new List<uint>(dressed.Keys)) Undress(id); InDisguise.Clear(); }

        // The clock board and the switches' lamps, from the round's state
        static readonly int[] Segments = { 0b0111111, 0b0000110, 0b1011011, 0b1001111, 0b1100110, 0b1101101, 0b1111101, 0b0000111, 0b1111111, 0b1101111 };      // (bit g..a)
        int shownSeconds = -1; string shownSettings = "";
        void Displays(double clock)
        {
            Round r = round;
            int seconds = r.phase == 2 ? (int)Math.Ceiling(Math.Max(0.0, r.deadline - clock))
                : r.phase == 1 ? (int)Math.Ceiling(Math.Max(0.0, HideSeconds - (clock - r.t0)))
                : r.seekSeconds;
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                int mm = Math.Min(99, seconds / 60), ss = seconds % 60;
                int[] digits = { mm / 10, mm % 10, ss / 10, ss % 10 };
                for (int d = 0; d < 4; d++)
                    for (int g = 0; g < 7; g++)
                    {
                        GameObject seg = clockSegs[d, g];
                        bool on = (Segments[digits[d]] & (1 << g)) != 0;
                        if (seg != null && seg.activeSelf != on) seg.SetActive(on);
                    }
            }
            string settings = r.seekSeconds + "|" + r.missMode + "|" + r.ping;
            if (settings != shownSettings)
            {
                shownSettings = settings;
                int seek = Array.IndexOf(SeekChoices, r.seekSeconds) + 1;
                foreach (var kv in setLamps)
                {
                    if (kv.Value == null) continue;
                    string[] w = kv.Key.Split(' ');
                    int k = int.Parse(w[1], CultureInfo.InvariantCulture);
                    bool on = w[0] == "Seek" ? k <= seek : w[0] == "Miss" ? k == r.missMode : r.ping;
                    if (kv.Value.activeSelf != on) kv.Value.SetActive(on);
                }
            }
        }

        void Lamps()
        {
            Round r = round;
            for (int k = 1; k <= 9; k++)
            {
                bool lit = r.phase == 3 && r.winner == 1;
                if (lampOn[k] != null && lampOn[k].activeSelf != lit) lampOn[k].SetActive(lit);
                if (lampOff[k] != null && lampOff[k].activeSelf == lit) lampOff[k].SetActive(!lit);
            }
        }
    }
}
