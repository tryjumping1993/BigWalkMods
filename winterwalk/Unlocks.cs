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
    //   airport tower: planes;  The Tree: gondola, ski lift, skis and boards, the teleporters to Cast Iron Pizza;
    //   mine tower: mantrips;   train tower: trains;   the summit's tower half full: the hookshot;   every tower: jetpacks.
    // A tower is complete when every plinth of it shown in this walk holds a gourd (the SDK shows one plinth per puzzle
    // loaded, first in its list first: the summit's are what is left after the other four's twenty). Every PC counts once a
    // second (Towers.Filled); the host publishes the mask through The Tree pack's SharedIds link ("unlocks") and every PC
    // goes by the host's once it has it, so a friend whose plinths are still loading is never ahead of or behind the host.
    // Locked gear (skis, boards, jetpacks, hookshots) is not there to pick up: its renderers and colliders are off and its
    // body held still, on every PC. The drivers ask the flags below.
    // Tests: ForceAll, ForceMask (bits: 1 planes, 2 the Tree's, 4 mantrips, 8 trains, 16 hookshot, 32 jetpacks; -1 off),
    // State, Mask.
    public class Unlocks : MonoBehaviour
    {
        public Unlocks(IntPtr ptr) : base(ptr) { }

        public const int PlanesBit = 1, TreeBit = 2, MineBit = 4, TrainBit = 8, HookBit = 16, AllBit = 32;
        public static bool ForceAll;
        public static int ForceMask = -1;
        public static int Mask;                     // in force here (the host's, once heard)
        public static string State = "not in a walk";

        static int M => ForceAll ? 63 : ForceMask >= 0 ? ForceMask : Mask;
        public static bool Planes => (M & PlanesBit) != 0;
        public static bool Lifts => (M & TreeBit) != 0;
        public static bool Skis => (M & TreeBit) != 0;
        public static bool Teleports => (M & TreeBit) != 0;
        public static bool Dinos => (M & TreeBit) != 0;      // riding the dinosaurs (DinoDriver.Ride.cs)
        public static bool Mantrips => (M & MineBit) != 0;
        public static bool Trains => (M & TrainBit) != 0;
        public static bool Hookshot => (M & HookBit) != 0;
        public static bool Jetpacks => (M & AllBit) != 0;

        readonly List<BigPuzzleSDK.PuzzleGourdPlinth> plinths = new List<BigPuzzleSDK.PuzzleGourdPlinth>();
        float nextCount, nextScan, nextItems;
        int published = -1, seenVersion = -1, heard = -1;

        // ---- the link, by reflection ----
        static FieldInfo lnkText, lnkVersion; static MethodInfo lnkPublish;
        static bool Bind()
        {
            if (lnkPublish != null) return true;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = asm.GetType("SharedIds"); } catch (Exception) { continue; }
                if (t == null) continue;
                lnkText = t.GetField("Unlocks"); lnkVersion = t.GetField("UnlocksVersion"); lnkPublish = t.GetMethod("PublishUnlocks");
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
                if (!inWalk) { plinths.Clear(); heard = -1; published = -1; Mask = 0; State = "not in a walk"; Items.Clear(); return; }
                float now = Time.unscaledTime;
                if (now >= nextCount)
                {
                    nextCount = now + 1f;
                    int mine = Count(now, out string counts);
                    bool host = IsHost, linked = Bind();
                    if (host)
                    {
                        Mask = mine;
                        if (linked && mine != published) { published = mine; try { lnkPublish.Invoke(null, new object[] { "U1|" + mine + "|" + counts }); } catch (Exception) { } }
                    }
                    else
                    {
                        int version = linked && lnkVersion != null ? (int)lnkVersion.GetValue(null) : 0;
                        if (linked && version != seenVersion)
                        {
                            seenVersion = version;
                            string text = lnkText.GetValue(null) as string;
                            string[] f = text != null ? text.Split('|') : null;
                            if (f != null && f.Length >= 2 && f[0] == "U1" && int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int m)) heard = m;
                        }
                        Mask = heard >= 0 ? heard : mine;
                    }
                    if (Mask != lastMask) { if (lastMask >= 0) Diag.Event("unlocks: " + Describe(Mask) + " (was " + Describe(lastMask) + ")"); lastMask = Mask; }
                    State = Describe(M) + "; " + counts + (host ? " (host)" : heard >= 0 ? " (the host's)" : " (this PC's count, the host's not heard yet)") + (ForceAll || ForceMask >= 0 ? " FORCED" : "");
                }
                if (now >= nextItems) { nextItems = now + 0.5f; Items.Apply(now); }
            }
            catch (Exception e) { State = "stopped: " + e.GetType().Name + ": " + e.Message; }
        }
        int lastMask = -1;

        static string Describe(int m)
        {
            var on = new List<string>();
            if ((m & PlanesBit) != 0) on.Add("planes");
            if ((m & TreeBit) != 0) on.Add("lifts, skis, teleporters");
            if ((m & MineBit) != 0) on.Add("mantrips");
            if ((m & TrainBit) != 0) on.Add("trains");
            if ((m & HookBit) != 0) on.Add("hookshot");
            if ((m & AllBit) != 0) on.Add("jetpacks");
            return on.Count == 0 ? "nothing unlocked" : "unlocked: " + string.Join(", ", on);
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
            int summit = Of("Summit", out int summitSize);
            if (summitSize > 0 && summit * 2 >= summitSize) mask |= HookBit;
            bool all = shown.Count > 0;
            foreach (var kv in shown) { filled.TryGetValue(kv.Key, out int f); if (f < kv.Value) all = false; }
            if (all) mask |= AllBit;
            var parts = new List<string>();
            foreach (var kv in shown) { filled.TryGetValue(kv.Key, out int f); parts.Add(kv.Key + " " + f + "/" + kv.Value); }
            parts.Sort(StringComparer.Ordinal);
            counts = string.Join(", ", parts);
            return mask;
        }

        // ---- locked gear: not there to pick up ----
        internal static class Items
        {
            sealed class Held { public Prop prop; public int bit; public bool locked; public List<Renderer> renderers = new List<Renderer>(); public List<Collider> colliders = new List<Collider>(); public bool wasKinematic; }
            static readonly List<Held> items = new List<Held>();
            static float nextLook;
            internal static void Clear() { items.Clear(); }

            static int BitOf(string n)
            {
                if (n.StartsWith("Skis ", StringComparison.Ordinal) || n.StartsWith("Snowboard ", StringComparison.Ordinal)) return TreeBit;
                if (n.StartsWith("Jetpack ", StringComparison.Ordinal)) return AllBit;
                if (n.StartsWith("Hookshot ", StringComparison.Ordinal)) return HookBit;
                return 0;
            }

            internal static void Apply(float now)
            {
                bool stale = items.Count == 0;
                foreach (Held h in items) if (h.prop == null) { stale = true; break; }
                if (stale && now >= nextLook)
                {
                    nextLook = now + 5f;
                    foreach (Held h in items) if (h.prop != null && h.locked) Set(h, false);
                    items.Clear();
                    foreach (BigPuzzleSDK.PuzzleItem item in FindObjectsOfType<BigPuzzleSDK.PuzzleItem>())
                    {
                        if (item == null) continue;
                        int bit = BitOf(item.gameObject.name);
                        if (bit == 0) continue;
                        Prop prop = DiscGolf.PropOf(item);
                        if (prop != null) items.Add(new Held { prop = prop, bit = bit });
                    }
                }
                int m = M;
                foreach (Held h in items)
                {
                    if (h.prop == null) continue;
                    bool locked = (m & h.bit) == 0;
                    if (locked != h.locked) Set(h, locked);
                }
            }

            static void Set(Held h, bool locked)
            {
                h.locked = locked;
                try
                {
                    if (locked)
                    {
                        h.renderers.Clear(); h.colliders.Clear();
                        Transform kernal = null;
                        try { kernal = h.prop.kernal; } catch (Exception) { }
                        foreach (Transform root in new[] { h.prop.transform, kernal })
                        {
                            if (root == null) continue;
                            foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>(), true)) { Renderer r = c != null ? c.TryCast<Renderer>() : null; if (r != null && r.enabled) { r.enabled = false; h.renderers.Add(r); } }
                            foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Collider>(), true)) { Collider col = c != null ? c.TryCast<Collider>() : null; if (col != null && col.enabled) { col.enabled = false; h.colliders.Add(col); } }
                        }
                        Rigidbody rb = h.prop.rb;
                        if (rb != null) { h.wasKinematic = rb.isKinematic; rb.isKinematic = true; }
                    }
                    else
                    {
                        foreach (Renderer r in h.renderers) if (r != null) r.enabled = true;
                        foreach (Collider c in h.colliders) if (c != null) c.enabled = true;
                        h.renderers.Clear(); h.colliders.Clear();
                        Rigidbody rb = h.prop.rb;
                        if (rb != null) rb.isKinematic = h.wasKinematic;
                    }
                }
                catch (Exception) { }
            }
        }
    }
}
