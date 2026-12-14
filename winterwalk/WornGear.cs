// Winter Walk: worn gear as its wearer sees it (the user, 2026-12-14: "In the basegame, players viewing themselves with a
// backpack or belt on could look and see the belt properly placed on their body. In the mod, when wearing a belt, the
// player can no longer see themselves and just sees the beltstrap floating in space").
//
// The game draws a player's own body for them from a separate first-person copy (PlayerRegistry.localBum, the
// "localBottom_mesh" with its "local bottom" balls; the real body is drawn as shadows only), and a belt worn by this PC's
// player is shown on that copy as a fake belt (PlayerRegistry.fakeHolster) while the real one is drawn for them as shadows
// only. Two things of ours got in the way:
//
// 1. The SDK's copies of the game's things keep the look of the thing they were copied from while their states start
//    afresh: the belts and backpacks at Island Gear's stations are copies of ones hanging on the pavilions' hangers, so
//    each kept its "hung" model switched on ("belt_hung", "backpack_straps_hung", which the game shows only while
//    'placed on hanger' is 1) whatever it was doing, and a worn belt showed its hung strap loop floating in front of the
//    wearer's legs; two FM radios (copies of playing ones, silent themselves) showed their switch on.
//    A model switch (PeckEffectToggle) acts only when its state changes, so nothing ever put them right. So once each
//    walk's packs are built (and a few times after, for things that wake later), every switch of the SDK's copies (any
//    object under one named "Vanilla...") is applied for its state's
//    value now through its own Peck, a slice of the game's toggles a frame (in one frame a pass took 46 to 65 ms, after
//    the start fade). The radios' microphone buttons are left alone (state 'stationary radio': the game's own lookout
//    radios start with no desk button shown, as the copies do; applied, 29 copies gained one). The copied belts and
//    backpacks are left out of that: on Island Gear's hooks (not the game's hangers) all their states stay 0, and applied
//    they showed only a buckle or a frame, so which of their three looks shows is decided here from where each one is
//    (worn in a player's pocket, hung in any other home, closed in a hand or on the ground), as the game's own look.
// 2. The jetpack is worn in the belt's slot (JetpackDriver), and the game shows its fake belt on the wearer's body for
//    whatever is in that slot: a jetpack wearer saw a belt round their middle. The fake belt is kept off while the slot
//    holds anything but a belt (a prop with no "holster" model under its kernal).
// Every PC does both for itself; nothing is sent (where a prop is, is the game's own sync).
//
// Tests: NoResync, NoFakeBeltFix (the old behaviour); Resyncs, LastResync, LooksManaged, LooksChanged, FakeBeltHidden.
// TestWear (the held item into the pocket it fits: the belt's slot, else the back), TestWearNear 1 / 2 / 3 (the nearest
// belt / backpack / blindfold within 8 m picked up and pocketed with the game's own actions), TestHold (the prop nearest
// TestHoldX/Y/Z picked up), TestDrop, TestEmpty (the pockets emptied), TestReport (Report: this player's pockets, the fake
// belt, the first-person body and every renderer of what is worn: enabled, shadows, layer, active, and their peck states
// and switches), TestResync (Resynced lists what changed), TestCensus (Census: the copies' effects whose state or prop
// lies outside their own copy; none on 2026-12-14).
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace WinterWalk
{
    public class WornGear : MonoBehaviour
    {
        public WornGear(IntPtr ptr) : base(ptr) { }

        public static bool TestWear, TestEmpty, TestReport;
        public static bool NoResync, NoFakeBeltFix;      // for tests: the old behaviour
        public static int Resyncs, FakeBeltHidden;        // how many times the switches were applied, and the fake belt kept off
        public static string LastResync = "";
        static int resyncGen = -1, resyncLeft; static float resyncAt;
        static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.Object> pass;
        static int passAt, passToggles, passChanged;
        static readonly List<string> passList = new List<string>();
        public static int Slice = 120;      // toggles looked at a frame

        // The SDK's copies of the belt and the backpack: which of their three looks shows (worn, hung, closed) is decided
        // here from where each is, as the game's own do: worn in a player's pocket, hung while in any other home (Island
        // Gear's hooks: the game sets its 'placed on hanger' state only on its own hangers, so on a hook every state of a
        // copy stays 0 and it showed only its buckle), closed in a hand or on the ground
        sealed class Look { public Prop prop; public GameObject worn, closed, hung; }
        static readonly List<Look> looks = new List<Look>();
        static readonly HashSet<IntPtr> lookOf = new HashSet<IntPtr>();
        static readonly string[] Managed = { "belt", "belt_closed", "belt_hung", "backpack_straps_open", "backpack_straps_closed", "backpack_straps_hung" };
        public static int LooksManaged, LooksChanged;
        static readonly HashSet<IntPtr> heldNow = new HashSet<IntPtr>();
        static PlayerCharacter me; static float meAt;
        public static bool TestCensus;      // the SDK copies' peck effects whose state or prop is not their own copy's: Census
        public static string Census = "";
        public static bool TestResync;      // every SDK copy's toggles applied for their state now: Resynced lists what changed
        public static string Resynced = "";
        static Prop pending; static PropHome pendingHome; static float pendingAt;
        public static int TestWearNear;
        public static bool TestHold, TestDrop, TestSounds;      // TestSounds: every sound within 3 m of TestHoldX/Y/Z into Sounds
        public static string Sounds = "";      // pick up the prop nearest TestHoldX/Y/Z (within 1.5 m) with the game's own action; drop what is held
        public static float TestHoldX, TestHoldY, TestHoldZ;      // 1: the nearest belt within 8 m into the belt's slot; 2: the nearest backpack onto the back
        public static string Report = "", State = "";

        static bool Set(GameObject g, bool on)
        {
            if (g == null || g.activeSelf == on) return false;
            g.SetActive(on);
            return true;
        }

        // A belt: a prop with a "holster" model under its kernal (the game's belt and the SDK's copies of it)
        static readonly Dictionary<IntPtr, bool> beltOf = new Dictionary<IntPtr, bool>();
        static bool IsBelt(Prop p)
        {
            if (beltOf.TryGetValue(p.Pointer, out bool known)) return known;
            Transform kernal = null;
            try { kernal = p.kernal; } catch (Exception) { }
            bool belt = (kernal != null && kernal.Find("holster") != null) || p.transform.Find("Kernal/holster") != null;
            if (beltOf.Count > 256) beltOf.Clear();
            beltOf[p.Pointer] = belt;
            return belt;
        }

        static PlayerCharacter Me()
        {
            var all = PlayerCharacter.allPlayerCharacters;
            for (int i = 0; all != null && i < all.Count; i++) { PlayerCharacter pc = all[i]; if (pc != null && pc.isLocalPlayer) return pc; }
            return null;
        }

        void Update()
        {
            float now = Time.unscaledTime;
            // 1. the SDK's copies' model switches, a few times as each walk begins (3, 15 and 45 s after its packs change)
            if (!NoResync)
            {
                if (WalkRuntime.Generation != resyncGen) { resyncGen = WalkRuntime.Generation; resyncLeft = 2; resyncAt = now + 3f; looks.Clear(); lookOf.Clear(); pass = null; }
                // a pass in slices (one in one frame took 46 to 65 ms over some 3,000 toggles of the whole game): the list
                // in one frame, then Slice toggles a frame
                if (pass == null && resyncLeft > 0 && now >= resyncAt)
                {
                    resyncLeft--; resyncAt = now + 12f;
                    try { using (Diag.Time("worn gear find")) { pass = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<PeckEffectToggle>()); passAt = 0; passToggles = 0; passChanged = 0; passList.Clear(); } }
                    catch (Exception e) { WalkRuntime.Warn("worn gear: the switches", e); }
                }
                else if (pass != null)
                {
                    try
                    {
                        using (Diag.Time("worn gear"))
                        {
                            int end = Math.Min(pass.Length, passAt + Slice);
                            for (; passAt < end; passAt++) Resync(pass[passAt], true);
                            if (passAt >= pass.Length)
                            {
                                pass = null; Resyncs++;
                                LastResync = passToggles + " toggles of the SDK's copies, " + passChanged + " targets changed" + string.Join("", passList);
                                if (passChanged > 0) Plugin.L.LogInfo("Winter Walk: worn gear: " + LastResync.Replace("\n", " |"));
                            }
                        }
                    }
                    catch (Exception e) { pass = null; WalkRuntime.Warn("worn gear: the switches", e); }
                }
            }
            // 1b. the copied belts' and backpacks' looks by where they are
            if (!NoResync && looks.Count > 0)
            {
                heldNow.Clear();
                var all = PlayerCharacter.allPlayerCharacters;
                for (int i = 0; all != null && i < all.Count; i++)
                {
                    try { PlayerCharacter one = all[i]; Prop hp = one != null && one.hands != null ? one.hands.heldProp : null; if (hp != null) heldNow.Add(hp.Pointer); } catch (Exception) { }
                }
                for (int i = looks.Count - 1; i >= 0; i--)
                {
                    Look l = looks[i];
                    if (l.prop == null || l.hung == null) { looks.RemoveAt(i); continue; }
                    int where = 2;      // 0 worn, 1 hung, 2 closed
                    try
                    {
                        PropHome h = l.prop.currentHome;
                        if (!heldNow.Contains(l.prop.Pointer) && h != null) where = h.parentCharacter != null ? 0 : 1;
                    }
                    catch (Exception) { }
                    if (Set(l.worn, where == 0) | Set(l.closed, where == 2) | Set(l.hung, where == 1)) LooksChanged++;
                }
                LooksManaged = looks.Count;
            }
            // 2. the fake belt only for a belt
            if (!NoFakeBeltFix)
            {
                if (me == null || now >= meAt) { me = Me(); meAt = now + 1f; }
                if (me != null)
                {
                    try
                    {
                        PlayerRegistry reg = me.registry;
                        MeshRenderer fake = reg != null ? reg.fakeHolster : null;
                        if (fake != null && fake.gameObject.activeSelf)
                        {
                            Prop worn = reg.holsterPocket != null ? reg.holsterPocket.pinnedProp : null;
                            if (worn != null && !IsBelt(worn)) { fake.gameObject.SetActive(false); FakeBeltHidden++; }
                        }
                    }
                    catch (Exception) { me = null; }
                }
            }
            if (pending != null && Time.time >= pendingAt)
            {
                PlayerCharacter me = Me();
                Prop p = pending; pending = null;
                try
                {
                    if (me != null && me.hands != null && me.hands.heldProp != null && me.hands.heldProp.Pointer == p.Pointer)
                    { me.actions.ActionPlaceInHome(p, pendingHome); State = p.gameObject.name + " into " + pendingHome.gameObject.name; }
                    else State = "the pick-up did not take " + p.gameObject.name;
                }
                catch (Exception e) { State = "failed: " + e.GetType().Name + ": " + e.Message; }
            }
            if (TestResync) { TestResync = false; Resynced = ResyncAll(true); }
            if (TestSounds)
            {
                TestSounds = false;
                var sb = new StringBuilder();
                var at = new Vector3(TestHoldX, TestHoldY, TestHoldZ);
                foreach (AudioSource a in UnityEngine.Object.FindObjectsOfType<AudioSource>())
                {
                    if (a == null) continue;
                    Vector3 d = a.transform.position - at;
                    if (d.x * d.x + d.y * d.y + d.z * d.z > 9f) continue;
                    sb.Append(Path(a.transform)).Append(": ").Append(a.isPlaying ? "playing " : "silent ").Append(a.clip != null ? a.clip.name : "no clip").Append(", volume ").Append(a.volume.ToString("0.00")).Append(a.enabled ? "" : ", disabled").Append('\n');
                }
                Sounds = sb.Length > 0 ? sb.ToString() : "no sound within 3 m";
            }
            if (TestCensus) { TestCensus = false; Census = CensusAll(); }
            if (!TestWear && !TestEmpty && !TestReport && TestWearNear == 0 && !TestHold && !TestDrop) return;
            PlayerCharacter pc = Me();
            if (pc == null) { State = "no player"; TestWear = TestEmpty = TestReport = TestHold = TestDrop = false; TestWearNear = 0; return; }
            try
            {
                if (TestDrop) { TestDrop = false; pc.actions.ActionDropPropOrPlayer(); State = "dropped"; }
                if (TestHold)
                {
                    TestHold = false;
                    var at = new Vector3(TestHoldX, TestHoldY, TestHoldZ);
                    Prop best = null; float bestD = 2.25f;
                    foreach (Prop p in UnityEngine.Object.FindObjectsOfType<Prop>())
                    {
                        if (p == null || !p.gameObject.activeInHierarchy) continue;
                        Vector3 d = p.transform.position - at;
                        float d2 = d.x * d.x + d.y * d.y + d.z * d.z;
                        if (d2 < bestD) { best = p; bestD = d2; }
                    }
                    if (best == null) State = "no prop within 1.5 m";
                    else { pc.actions.ActionPickUpProp(best, pc.transform.position); State = "picking up " + best.gameObject.name + " (" + Groups(best) + ")"; }
                }
            }
            catch (Exception e) { State = "failed: " + e.GetType().Name + ": " + e.Message; }
            try
            {
                if (TestWear)
                {
                    TestWear = false;
                    Prop held = pc.hands != null ? pc.hands.heldProp : null;
                    PlayerRegistry reg = pc.registry;
                    if (held == null) State = "nothing held";
                    else
                    {
                        State = "no pocket takes " + held.gameObject.name;
                        foreach (var (name, home) in new[] { ("the belt's slot", reg.holsterPocket), ("the back", reg.backpackPocket) })
                        {
                            if (home == null || home.pinnedProp != null || !home.IsSafeToPlace(held)) continue;
                            pc.actions.ActionPlaceInHome(held, home);
                            State = held.gameObject.name + " into " + name;
                            break;
                        }
                    }
                }
                if (TestWearNear != 0)
                {
                    int want = TestWearNear; TestWearNear = 0;
                    PlayerRegistry reg = pc.registry;
                    PropHome home = want == 1 ? reg.holsterPocket : want == 3 ? reg.blindfoldPocket : reg.backpackPocket;
                    Vector3 at = pc.transform.position;
                    Prop best = null; float bestD = 64f;
                    foreach (Prop p in UnityEngine.Object.FindObjectsOfType<Prop>())
                    {
                        if (p == null || !p.gameObject.activeInHierarchy) continue;
                        Vector3 d = p.transform.position - at;
                        float d2 = d.x * d.x + d.y * d.y + d.z * d.z;
                        if (d2 >= bestD) continue;
                        if (!home.IsSafeToPlace(p)) continue;
                        best = p; bestD = d2;
                    }
                    if (best == null) State = "no prop within 8 m fits " + home.gameObject.name + " (pin " + home.pinGroup + ")";
                    else
                    {
                        // picked up first (the game places only a held prop in a home), then into the pocket a moment later
                        pc.actions.ActionPickUpProp(best, pc.transform.position);
                        pending = best; pendingHome = home; pendingAt = Time.time + 0.6f;
                        State = "picking up " + best.gameObject.name + " (" + Groups(best) + ")";
                    }
                }
                if (TestEmpty)
                {
                    TestEmpty = false;
                    PlayerRegistry reg = pc.registry;
                    int n = 0;
                    foreach (PropHome home in new[] { reg.holsterPocket, reg.backpackPocket })
                        if (home != null && home.pinnedProp != null) { pc.misc.EmptyPocket(home); n++; }
                    State = n + " pockets emptied";
                }
                if (TestReport) { TestReport = false; Report = Describe(pc); }
            }
            catch (Exception e) { State = "failed: " + e.GetType().Name + ": " + e.Message; }
        }

        // Every PeckEffectToggle of the SDK's copies of the game's things (under a "Vanilla..." object) applied for its state's
        // value now, through the toggle's own Peck: a copy of a thing in another state (a belt hung on a hanger) keeps that
        // state's look while its states start afresh, and a toggle acts only when its state changes
        static string ResyncAll(bool list)
        {
            passToggles = 0; passChanged = 0; passList.Clear();
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<PeckEffectToggle>())) Resync(o, list);
            return passToggles + " toggles of the SDK's copies, " + passChanged + " targets changed" + string.Join("", passList);
        }

        // One toggle: if it belongs to a copy of the SDK's, applied for its state now (a copied belt's or backpack's taken
        // into 'looks' instead). Left alone: the radios' microphone buttons (state 'stationary radio'): the game's own lookout
        // radios start with neither desk button shown, as the copies do, and show one only once used
        static void Resync(UnityEngine.Object o, bool list)
        {
            PeckEffectToggle t = o != null ? o.TryCast<PeckEffectToggle>() : null;
            if (t == null || !t.gameObject.scene.IsValid() || !UnderVanilla(t.transform)) return;
            TrackedPeckState st = null;
            try { var sys = t.peckSystemReference != null ? t.peckSystemReference.peckSystem : null; st = sys != null ? sys.TryCast<TrackedPeckState>() : null; } catch (Exception) { }
            if (st == null) return;
            if (st.label == "stationary radio") return;
            string tn = t.target != null ? t.target.name : "";
            if (Array.IndexOf(Managed, tn) >= 0)
            {
                // a copied belt or backpack: its looks are decided by where it is (1b), not by its states
                Prop pr = st.GetComponent<Prop>();
                if (pr != null && lookOf.Add(pr.Pointer))
                {
                    Transform k = null; try { k = pr.kernal; } catch (Exception) { }
                    if (k != null)
                    {
                        Transform belt = k.Find("holster"), pack = k.Find("backpack");
                        if (belt != null) looks.Add(new Look { prop = pr, worn = Child(belt, "belt"), closed = Child(belt, "belt_closed"), hung = Child(belt, "belt_hung") });
                        else if (pack != null) looks.Add(new Look { prop = pr, worn = Child(pack, "backpack_straps_open"), closed = Child(pack, "backpack_straps_closed"), hung = Child(pack, "backpack_straps_hung") });
                    }
                }
                return;
            }
            passToggles++;
            var before = new List<bool>(); var objs = new List<GameObject>();
            if (t.target != null) objs.Add(t.target.gameObject);
            try { var ts = t.targets; if (ts != null) for (int i = 0; i < ts.Length; i++) if (ts[i] != null) objs.Add(ts[i].gameObject); } catch (Exception) { }
            foreach (GameObject g in objs) before.Add(g.activeSelf);
            try { t.Peck(st.currentPeckContext); } catch (Exception e) { if (list && passList.Count < 80) passList.Add("\n  " + Path(t.transform) + ": " + e.GetType().Name); return; }
            for (int i = 0; i < objs.Count; i++)
                if (objs[i].activeSelf != before[i])
                {
                    passChanged++;
                    if (list && passList.Count < 80) passList.Add("\n  " + Path(objs[i].transform) + ": " + (before[i] ? "on" : "off") + " -> " + (objs[i].activeSelf ? "on" : "off") + " ('" + st.label + "' = " + st.currentPeckContext.state + ")");
                }
        }

        static Transform VanillaRoot(Transform t)
        {
            for (Transform x = t; x != null; x = x.parent) if (x.name.StartsWith("Vanilla", StringComparison.Ordinal) || x.name == "Radio Set") return x;
            return null;
        }
        static string CensusAll()
        {
            var sb = new StringBuilder();
            var kinds = new Dictionary<string, int>();
            int outside = 0;
            void Check(Component c, string kind, PeckSystemReference sysRef, Prop prop)
            {
                kinds[kind] = kinds.TryGetValue(kind, out int k) ? k + 1 : 1;
                Transform mine = VanillaRoot(c.transform);
                try
                {
                    var sys = sysRef != null ? sysRef.peckSystem : null;
                    Component sc = sys != null ? sys.TryCast<Component>() : null;
                    if (sc != null && VanillaRoot(sc.transform) == null) { outside++; if (outside <= 40) sb.Append("\n  ").Append(kind).Append(" on ").Append(Path(c.transform)).Append(": its state is on ").Append(Path(sc.transform)); }
                    else if (sc != null && mine != null && VanillaRoot(sc.transform) != mine && !sc.transform.IsChildOf(mine) && !mine.IsChildOf(sc.transform)) { outside++; if (outside <= 40) sb.Append("\n  ").Append(kind).Append(" on ").Append(Path(c.transform)).Append(": its state is another copy's, ").Append(Path(sc.transform)); }
                }
                catch (Exception) { }
                if (prop != null && VanillaRoot(prop.transform) == null) { outside++; if (outside <= 40) sb.Append("\n  ").Append(kind).Append(" on ").Append(Path(c.transform)).Append(": its prop is ").Append(Path(prop.transform)); }
            }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<PeckEffectToggle>()))
            { PeckEffectToggle t = o != null ? o.TryCast<PeckEffectToggle>() : null; if (t != null && t.gameObject.scene.IsValid() && UnderVanilla(t.transform)) Check(t, "toggle", t.peckSystemReference, null); }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<PeckEffectLocalify>()))
            {
                PeckEffectLocalify t = o != null ? o.TryCast<PeckEffectLocalify>() : null;
                if (t == null || !t.gameObject.scene.IsValid() || !UnderVanilla(t.transform)) continue;
                Prop pr = null; try { var pref = t.propReference; pr = pref != null ? pref.specificProp : null; } catch (Exception) { }
                Check(t, "localify" + (t.hideLocalTorso ? " (hides the torso)" : ""), t.systemReference, pr);
            }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<PeckEffectPropHomeSettings>()))
            { PeckEffectPropHomeSettings t = o != null ? o.TryCast<PeckEffectPropHomeSettings>() : null; if (t != null && t.gameObject.scene.IsValid() && UnderVanilla(t.transform)) Check(t, "home settings", t.systemReference, null); }
            var ks = new List<string>(); foreach (var kv in kinds) ks.Add(kv.Value + " " + kv.Key);
            return string.Join(", ", ks) + "; " + outside + " not their own copy's" + sb.ToString();
        }

        static GameObject Child(Transform t, string name) { Transform c = t.Find(name); return c != null ? c.gameObject : null; }

        static bool UnderVanilla(Transform t)
        {
            for (Transform x = t; x != null; x = x.parent) if (x.name.StartsWith("Vanilla", StringComparison.Ordinal)) return true;
            return false;
        }
        static string Path(Transform t)
        {
            string p = t.name;
            for (Transform x = t.parent; x != null && p.Length < 160; x = x.parent) p = x.name + "/" + p;
            return p;
        }

        public static bool Pecks = true;      // the report also lists the worn props' peck states and toggles

        // A prop's peck states (label, state) and every PeckEffectToggle under it (its targets, whose state drives it,
        // only for the local player or not, and its settings by state)
        static string DescribePecks(Prop p, Transform kernal)
        {
            var sb = new StringBuilder();
            var seen = new HashSet<IntPtr>();
            foreach (Transform root in new[] { p.transform, kernal })
            {
                if (root == null) continue;
                foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<TrackedPeckState>(), true))
                {
                    TrackedPeckState st = c != null ? c.TryCast<TrackedPeckState>() : null;
                    if (st == null || !seen.Add(st.Pointer)) continue;
                    int v = -1; try { v = st.currentPeckContext.state; } catch (Exception) { }
                    sb.Append("\n  state '").Append(st.label).Append("' on ").Append(st.gameObject.name).Append(" = ").Append(v);
                }
                foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<PeckEffectToggle>(), true))
                {
                    PeckEffectToggle t = c != null ? c.TryCast<PeckEffectToggle>() : null;
                    if (t == null || !seen.Add(t.Pointer)) continue;
                    sb.Append("\n  toggle on ").Append(t.gameObject.name).Append(": target ").Append(t.target != null ? t.target.name : "none");
                    try { var ts = t.targets; if (ts != null) for (int i = 0; i < ts.Length; i++) sb.Append(i == 0 ? ", targets " : " ").Append(ts[i] != null ? ts[i].name : "none"); } catch (Exception) { }
                    sb.Append(", local only ").Append(t.onlyForLocalPlayer);
                    try
                    {
                        var sys = t.peckSystemReference != null ? t.peckSystemReference.peckSystem : null;
                        TrackedPeckState ts2 = sys != null ? sys.TryCast<TrackedPeckState>() : null;
                        sb.Append(", driven by ").Append(ts2 != null ? "'" + ts2.label + "' on " + ts2.gameObject.name + (ts2.transform.IsChildOf(p.transform) || (kernal != null && ts2.transform.IsChildOf(kernal)) ? "" : " (NOT this prop's: " + ts2.transform.root.name + ")") : sys != null ? sys.ToString() : "nothing");
                    }
                    catch (Exception e) { sb.Append(", driven by ? ").Append(e.GetType().Name); }
                    try
                    {
                        var set = t.settingsPerState;
                        if (set != null)
                            for (int i = 0; i < set.Length; i++)
                            {
                                object o = set[i];
                                var parts = new List<string>();
                                if (o != null) foreach (var pi in o.GetType().GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                                    { if (pi.GetIndexParameters().Length > 0 || pi.Name == "Pointer" || pi.Name == "ObjectClass" || pi.Name == "WasCollected") continue; try { parts.Add(pi.Name + "=" + pi.GetValue(o)); } catch (Exception) { } }
                                sb.Append(i == 0 ? ", by state: " : "; ").Append(i).Append(": ").Append(string.Join(" ", parts));
                            }
                    }
                    catch (Exception e) { sb.Append(", settings ? ").Append(e.GetType().Name); }
                }
            }
            return sb.ToString();
        }

        static string Groups(Prop p)
        {
            var sb = new StringBuilder();
            try { var g = p.propGroups; if (g != null) for (int i = 0; i < g.Count; i++) sb.Append(i > 0 ? " " : "").Append(g[i].ToString()); } catch (Exception) { }
            return sb.ToString();
        }

        static string Describe(PlayerCharacter pc)
        {
            var sb = new StringBuilder();
            PlayerRegistry reg = pc.registry;
            Prop held = pc.hands != null ? pc.hands.heldProp : null;
            sb.Append("held ").Append(held != null ? held.gameObject.name + " (" + Groups(held) + ")" : "nothing").Append(" | ");
            MeshRenderer fake = reg.fakeHolster;
            sb.Append("fake belt ").Append(fake == null ? "none" : (fake.gameObject.activeInHierarchy ? "active" : "inactive") + ", " + (fake.enabled ? "enabled" : "disabled") + ", shadows " + fake.shadowCastingMode);
            Transform bum = reg.localBum;
            if (bum != null)
            {
                sb.Append(" | first-person body:");
                foreach (Component c in bum.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>(), true))
                {
                    Renderer r = c != null ? c.TryCast<Renderer>() : null;
                    if (r == null) continue;
                    sb.Append(' ').Append(r.name).Append('=').Append(r.gameObject.activeInHierarchy ? (r.enabled ? "on" : "off") : "inactive");
                }
            }
            foreach (var (name, home) in new[] { ("belt", reg.holsterPocket), ("back", reg.backpackPocket) })
            {
                sb.Append("\n").Append(name).Append(home != null ? " (pin " + home.pinGroup + ")" : "").Append(": ");
                Prop p = home != null ? home.pinnedProp : null;
                if (p == null) { sb.Append("empty"); continue; }
                sb.Append(p.gameObject.name);
                var seen = new HashSet<IntPtr>();
                Transform kernal = null;
                try { kernal = p.kernal; } catch (Exception) { }
                foreach (Transform root in new[] { p.transform, kernal })
                {
                    if (root == null) continue;
                    foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>(), true))
                    {
                        Renderer r = c != null ? c.TryCast<Renderer>() : null;
                        if (r == null || !seen.Add(r.Pointer)) continue;
                        sb.Append("\n  ").Append(r.name).Append(": ").Append(r.gameObject.activeInHierarchy ? "active" : "inactive")
                          .Append(", ").Append(r.enabled ? "enabled" : "disabled").Append(", shadows ").Append(r.shadowCastingMode.ToString())
                          .Append(", layer ").Append(r.gameObject.layer).Append(", under ").Append(r.transform.parent != null ? r.transform.parent.name : "-");
                    }
                }
                if (Pecks) sb.Append(DescribePecks(p, kernal));
            }
            return sb.ToString();
        }
    }
}
