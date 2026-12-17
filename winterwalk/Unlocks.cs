using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace WinterWalk
{
    // What the towers have unlocked (2026-12-09; the user: "proper progression gates for the jetpacks (unlocked after
    // completing all of the islands towers) and planes and all other traversal mechanics. None should be usable at all by
    // the players until they unlock the appropriate towers"). The user chose that the gates follow the towers:
    //   airport tower: planes;  The Tree: gondola and ski lift;  mine tower: mantrips;  train tower: trains;
    //   the summit's tower half full: the hookshot;   every tower: jetpacks.
    // Skis, boards and the teleporters to Cast Iron Pizza are open from the start (the user, 2026-12-12: "ungate the cast iron
    // pizza teleporter", "ungate the skis and snowboards"; until then The Tree's).
    // A tower is complete when every plinth of it shown in this walk holds a gourd (the SDK shows one plinth per puzzle
    // loaded, first in its list first: the summit's are what is left after the other four's twenty). Every PC counts once a
    // second (Towers.Filled); the host publishes the mask through The Tree pack's SharedIds link ("unlocks") and every PC
    // goes by the host's once it has it, so a friend whose plinths are still loading is never ahead of or behind the host.
    // Locked gear (jetpacks, hookshots) is there to see and to pick up, and does nothing until its tower (the user, 2026-12-12:
    // "they should be visible to all players but unusable until the correct tower is unlocked"; until then it was hidden, its
    // renderers and colliders off). The drivers ask the flags below: JetpackDriver neither straps a locked jetpack on nor
    // fires it nor spares its wearer a fall, HookshotDriver does not fire a locked hookshot.
    // The host can hold any of them open, for their own walks (2026-12-16, the mod's row in the game's settings: [Host] OpenGates).
    // Tests: ForceAll, ForceMask (bits: 1 planes, 2 the Tree's, 4 mantrips, 8 trains, 16 hookshot, 32 jetpacks; -1 off),
    // State, Mask.
    public class Unlocks : MonoBehaviour
    {
        public Unlocks(IntPtr ptr) : base(ptr) { }

        public const int PlanesBit = 1, TreeBit = 2, MineBit = 4, TrainBit = 8, HookBit = 16, AllBit = 32;
        public const int HintsBit = 64;             // (no gate: the host's word whether the puzzles' hint posts stand, 2026-12-17; BoardReader.cs)
        public static bool Hints => (Mask & HintsBit) != 0;
        public static bool ForceAll;
        public static int ForceMask = -1;
        public static int Mask;                     // in force here (the host's, once heard)
        public static string State = "not in a walk";

        static int M => ForceAll ? 63 : ForceMask >= 0 ? ForceMask : Mask;
        public static bool Planes => (M & PlanesBit) != 0;
        public static bool Lifts => (M & TreeBit) != 0;
        public static bool Skis => true;          // (open from the start since 2026-12-12)
        public static bool Teleports => true;     // (the pads to Cast Iron Pizza: open from the start since 2026-12-12)
        public static bool Mantrips => (M & MineBit) != 0;
        public static bool Trains => (M & TrainBit) != 0;
        public static bool Hookshot => (M & HookBit) != 0;
        public static bool Jetpacks => (M & AllBit) != 0;

        readonly List<BigPuzzleSDK.PuzzleGourdPlinth> plinths = new List<BigPuzzleSDK.PuzzleGourdPlinth>();
        float nextCount, nextScan;
        int published = -1, seenVersion = -1, heard = -1, seenGeneration = -1;

        // ---- the link, by reflection ----
        static FieldInfo lnkText, lnkVersion, lnkGeneration; static PropertyInfo lnkPresent; static MethodInfo lnkPublish;
        static bool Bind()
        {
            if (lnkPublish != null) return true;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = asm.GetType("SharedIds"); } catch (Exception) { continue; }
                if (t == null) continue;
                lnkText = t.GetField("Unlocks"); lnkVersion = t.GetField("UnlocksVersion"); lnkPublish = t.GetMethod("PublishUnlocks"); lnkGeneration = t.GetField("Generation"); lnkPresent = t.GetProperty("Present");
                return lnkPublish != null;
            }
            return false;
        }
        static bool IsHost { get { try { return Mirror.NetworkServer.active; } catch (Exception) { return false; } } }

        void Update()
        {
            try
            {
                bool inWalk = false;
                try { inWalk = Mirror.NetworkClient.localPlayer != null; } catch (Exception) { }
                if (!inWalk) { plinths.Clear(); heard = -1; published = -1; Mask = 0; if (lnkVersion != null) seenVersion = (int)lnkVersion.GetValue(null);      // (what was heard or said in the last walk is not the next host's word)
                    State = "not in a walk"; return; }
                float now = Time.unscaledTime;
                if (now >= nextCount)
                {
                    nextCount = now + 1f;
                    int mine = Count(now, out string counts);
                    bool host = IsHost, linked = Bind();
                    if (host)
                    {
                        if (Plugin.OpenGates != null) mine |= Plugin.OpenGates.Value & 63;      // (what the host holds open: ModMenu.cs)
                        if (Plugin.HintPosts != null && Plugin.HintPosts.Value) mine |= HintsBit;
                        Mask = mine;
                        // (the link is in The Tree's pack, which is built some seconds after hosting begins, and anew at a reload: a word said before
                        // that is heard by nobody. Until 2026-12-16 it counted as said, and gates the host held open from the start never reached a friend)
                        int generation = linked && lnkGeneration != null ? (int)lnkGeneration.GetValue(null) : 0;
                        if (generation != seenGeneration) { seenGeneration = generation; published = -1; }
                        if (linked && mine != published && (lnkPresent == null || (bool)lnkPresent.GetValue(null)))
                            try { lnkPublish.Invoke(null, new object[] { "U1|" + mine + "|" + counts }); published = mine; } catch (Exception ex) { WalkRuntime.Warn("unlocks: telling the others", ex); }
                    }
                    else
                    {
                        int version = linked && lnkVersion != null ? (int)lnkVersion.GetValue(null) : 0;
                        if (linked && version != seenVersion)
                        {
                            seenVersion = version;
                            string text = lnkText.GetValue(null) as string;
                            string[] f = text != null ? text.Split('|') : null;
                            if (f != null && f.Length >= 2 && f[0] == "U1" && int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int m)) heard = m; else heard = -1;
                        }
                        Mask = heard >= 0 ? heard : mine;
                    }
                    if (Mask != lastMask) { if (lastMask >= 0) Diag.Event("unlocks: " + Describe(Mask) + " (was " + Describe(lastMask) + ")"); lastMask = Mask; }
                    State = Describe(M) + "; " + counts + (host ? " (host)" : heard >= 0 ? " (the host's)" : " (this PC's count, the host's not heard yet)") + (ForceAll || ForceMask >= 0 ? " FORCED" : "");
                }
            }
            catch (Exception e) { State = "stopped: " + e.GetType().Name + ": " + e.Message; }
        }
        int lastMask = -1;

        static string Describe(int m)
        {
            var on = new List<string>();
            if ((m & PlanesBit) != 0) on.Add("planes");
            if ((m & TreeBit) != 0) on.Add("lifts");
            if ((m & MineBit) != 0) on.Add("mantrips");
            if ((m & TrainBit) != 0) on.Add("trains");
            if ((m & HookBit) != 0) on.Add("hookshot");
            if ((m & AllBit) != 0) on.Add("jetpacks");
            return (on.Count == 0 ? "nothing unlocked" : "unlocked: " + string.Join(", ", on)) + ((m & HintsBit) != 0 ? ", hint posts" : "");
        }

        static int iceGourds, iceGeneration = -1;
        static int IceGourds()
        {
            if (iceGeneration == WalkRuntime.Generation && iceGourds > 0) return iceGourds;
            iceGeneration = WalkRuntime.Generation; iceGourds = 0;
            foreach (BigPuzzleSDK.PuzzleSDK p in WalkRuntime.Roots()) if (p != null && (p.name == "BlackIce" || p.name == "FrozenFreight" || p.name == "SnowballDrop")) iceGourds++;
            return iceGourds;
        }

        // every plinth shown in this walk, by tower; the mask they make
        int Count(float now, out string counts)
        {
            bool stale = plinths.Count == 0;
            foreach (var p in plinths) if (p == null) { stale = true; break; }
            if (stale && now >= nextScan)
            {
                nextScan = now + 5f;
                plinths.Clear();
                foreach (var p in FindObjectsOfType<BigPuzzleSDK.PuzzleGourdPlinth>()) if (p != null && p.gameObject.name.Contains(" Plinth ")) plinths.Add(p);
            }
            var shown = new Dictionary<string, int>(); var filled = new Dictionary<string, int>();
            foreach (var p in plinths)
            {
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                string n = p.gameObject.name;
                string tower = n.Substring(0, n.IndexOf(" Plinth ", StringComparison.Ordinal));
                shown.TryGetValue(tower, out int s); shown[tower] = s + 1;
                if (Towers.Filled(p)) { filled.TryGetValue(tower, out int f); filled[tower] = f + 1; }
            }
            int Of(string tower, out int size) { shown.TryGetValue(tower, out size); filled.TryGetValue(tower, out int f); return f; }
            bool Full(string tower) => Of(tower, out int size) == size && size > 0;
            int mask = 0;
            if (Full("Airport")) mask |= PlanesBit;
            if (Full("Tree")) mask |= TreeBit;
            if (Full("Mine")) mask |= MineBit;
            if (Full("Train")) mask |= TrainBit;
            // (the ice island's three puzzles add three plinths to the summit's, and are reached by plane or jetpack only: no gate asks for
            // their gourds, or the jetpacks would wait for puzzles that need them)
            int spare = IceGourds();
            int summit = Of("Summit", out int summitSize);
            summitSize = Math.Max(1, summitSize - spare) * (summitSize > 0 ? 1 : 0);
            if (summitSize > 0 && summit * 2 >= summitSize) mask |= HookBit;
            bool all = shown.Count > 0;
            foreach (var kv in shown) { filled.TryGetValue(kv.Key, out int f); if (f < kv.Value - (kv.Key == "Summit" ? spare : 0)) all = false; }
            if (all) mask |= AllBit;
            var parts = new List<string>();
            foreach (var kv in shown) { filled.TryGetValue(kv.Key, out int f); parts.Add(kv.Key + " " + f + "/" + kv.Value); }
            parts.Sort(StringComparer.Ordinal);
            counts = string.Join(", ", parts);
            return mask;
        }
    }
}
