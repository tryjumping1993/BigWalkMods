// Winter Walk: skis, boards and jetpacks drawn on the players who wear them, as every PC sees them.
//
// Since 2026-11-29 gear is a thing players carry (the user: "walk-up pickup should also be removed for skis and
// jetpacks", "skis and jetpacks worn by other players should be drawn"): items named "Skis n", "Snowboard n" and
// "Jetpack n". The game already tells every PC what each player holds, so nothing new is sent: this looks at every
// PlayerCharacter's hands (and, for a jetpack, the pockets: a belt or backpack holding one counts as wearing it), hides
// the held prop and draws the gear on that player instead: skis or a board under the feet, turned the way they move,
// a jetpack on the back, with flames while that player climbs as only a firing jetpack climbs (from their motion:
// rising faster than a jump can, or speeding up upwards).
//
// This PC's own player is drawn by SkiDriver and JetpackDriver as before; GearItems is the list of gear items all three
// share. For tests: TestSelf draws this PC's player through the others' path (the drivers' own models are switched off
// meanwhile), State says who wears what.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    // The gear items in the loaded packs: their game props and kinds (1 skis, 2 board, 3 jetpack)
    internal static class GearItems
    {
        internal static readonly List<Prop> Props = new List<Prop>();
        internal static readonly List<int> Kinds = new List<int>();
        internal static readonly List<string> Names = new List<string>();
        static float nextLook;

        internal static int KindOf(string n)
        {
            if (n.StartsWith("Skis", StringComparison.Ordinal)) return 1;
            if (n.StartsWith("Snowboard", StringComparison.Ordinal)) return 2;
            if (n.StartsWith("Jetpack ", StringComparison.Ordinal)) return 3;
            return 0;
        }

        // Finds them again when none are known or one has gone (a pack reload); one look every 5 s at most, on the set-up turn
        internal static void Keep(float now)
        {
            bool stale = Props.Count == 0;
            for (int i = 0; !stale && i < Props.Count; i++) if (Props[i] == null) stale = true;
            if (!stale || now < nextLook || !Setup.Turn()) return;
            nextLook = now + 5f;
            Props.Clear(); Kinds.Clear(); Names.Clear();
            foreach (BigPuzzleSDK.PuzzleItem item in UnityEngine.Object.FindObjectsOfType<BigPuzzleSDK.PuzzleItem>())
            {
                if (item == null) continue;
                string n = item.gameObject.name;
                int kind = KindOf(n);
                if (kind == 0) continue;
                Prop prop = DiscGolf.PropOf(item);
                if (prop == null) continue;
                Props.Add(prop); Kinds.Add(kind); Names.Add(n);
            }
            if (Props.Count > 0) Plugin.L.LogInfo("Winter Walk: gear items: " + Props.Count);
        }

        // The kind of gear this prop is (0 none)
        internal static int Kind(Prop held)
        {
            if (held == null) return 0;
            IntPtr p = held.Pointer;
            for (int i = 0; i < Props.Count; i++) if (Props[i] != null && Props[i].Pointer == p) return Kinds[i];
            return 0;
        }

        // The player character whose pocket (belt, backpack) holds this prop, or null
        internal static PlayerCharacter Pocket(Prop prop)
        {
            try
            {
                PropHome home = prop.currentHome;
                return home != null ? home.parentCharacter : null;
            }
            catch (Exception) { return null; }
        }

        // What a player wears: the gear in their hand, else a jetpack in a pocket. kind 0: nothing
        internal static Prop Worn(PlayerCharacter pc, out int kind)
        {
            kind = 0;
            if (pc == null) return null;
            Prop held = pc.hands != null ? pc.hands.heldProp : null;
            int k = Kind(held);
            if (k != 0) { kind = k; return held; }
            IntPtr me = pc.Pointer;
            for (int i = 0; i < Props.Count; i++)
            {
                if (Kinds[i] != 3 || Props[i] == null) continue;
                PlayerCharacter owner = Pocket(Props[i]);
                if (owner != null && owner.Pointer == me) { kind = 3; return Props[i]; }
            }
            return null;
        }

        // Hides a worn item where it is (in a hand, on a belt), or shows it again. Switching its renderers off once was
        // not enough: the held jetpack was still drawn in the hands (2026-11-29; the game switches a prop's renderers back
        // on itself), so the hidden ones are switched off again every frame (Enforce, from OtherGear.LateUpdate).
        static readonly List<IntPtr> hiddenProps = new List<IntPtr>();
        static readonly List<List<Renderer>> hiddenRenderers = new List<List<Renderer>>();
        internal static int Reenabled;          // how many times a hidden renderer was found switched back on

        internal static void Show(Prop prop, bool on)
        {
            if (prop == null) return;
            IntPtr id = prop.Pointer;
            int k = hiddenProps.IndexOf(id);
            if (on)
            {
                if (k < 0) return;
                foreach (Renderer r in hiddenRenderers[k]) if (r != null) r.enabled = true;
                hiddenProps.RemoveAt(k); hiddenRenderers.RemoveAt(k);
                return;
            }
            if (k >= 0) return;
            var list = new List<Renderer>();
            var seen = new List<IntPtr>();
            // the model is under the prop's "Kernal", which the game moves into the holder's hand while it is held (out
            // from under the prop: hiding the prop's own children left the held jetpack in view, 2026-11-29)
            Transform kernal = null;
            try { kernal = prop.kernal; } catch (Exception) { }
            foreach (Transform root in new[] { prop.transform, kernal })
            {
                if (root == null) continue;
                foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>(), true))
                {
                    Renderer r = c != null ? c.TryCast<Renderer>() : null;
                    if (r == null || seen.Contains(r.Pointer)) continue;
                    seen.Add(r.Pointer);
                    r.enabled = false; list.Add(r);
                }
            }
            hiddenProps.Add(id); hiddenRenderers.Add(list);
        }

        internal static void Enforce()
        {
            for (int k = hiddenRenderers.Count - 1; k >= 0; k--)
            {
                List<Renderer> list = hiddenRenderers[k];
                bool gone = true;
                for (int i = 0; i < list.Count; i++)
                {
                    Renderer r = list[i];
                    if (r == null) continue;
                    gone = false;
                    if (r.enabled) { r.enabled = false; Reenabled++; }
                }
                if (gone) { hiddenProps.RemoveAt(k); hiddenRenderers.RemoveAt(k); }
            }
        }
    }

    public class OtherGear : MonoBehaviour
    {
        public OtherGear(IntPtr ptr) : base(ptr) { }

        public static bool Off;
        public static bool TestSelf;            // draw this PC's own player through the others' path (for tests)
        public static string State = "not started";
        // flames: rising faster than this (m/s), or speeding up upwards by more than this (m/s squared) for FlameHold s
        public static float FlameRise = 5.5f, FlameAccel = 3f, FlameHold = 0.2f;

        const float BodyHeight = 0.75f;

        sealed class Wearer
        {
            public PlayerCharacter pc; public IntPtr id;
            public int kind; public Prop prop; public GameObject model, flame;
            public Transform anchor;
            public Vector3 last, vel; public float lastT = -1f, accelSince = -1f; public bool burning, self;
            public bool seen;
        }
        readonly List<Wearer> wearers = new List<Wearer>();
        GameObject ski, board, jet;
        float nextCheck, nextModels;

        void Models()
        {
            if (ski == null || board == null)
            {
                GameObject models = GameObject.Find("Gear Models");
                if (models != null)
                {
                    Transform s = models.transform.Find("Ski Model"), b = models.transform.Find("Board Model");
                    ski = s != null ? s.gameObject : null;
                    board = b != null ? b.gameObject : null;
                }
            }
            if (jet == null) jet = JetpackDriver.FindModel();
        }

        static Transform FindBelow(Transform t, string name)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                if (c.name == name) return c;
                Transform deeper = FindBelow(c, name);
                if (deeper != null) return deeper;
            }
            return null;
        }

        void Drop(Wearer w)
        {
            if (w.model != null) Destroy(w.model);
            w.model = null; w.flame = null;
            if (!w.self) { try { GearItems.Show(w.prop, true); } catch (Exception) { } }
            w.prop = null; w.kind = 0;
        }

        // Who wears what (four times a second)
        void Check(float now)
        {
            GearItems.Keep(now);
            foreach (Wearer w in wearers) w.seen = false;
            Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
            IntPtr mine = me != null ? me.GetComponent<PlayerCharacter>()?.Pointer ?? IntPtr.Zero : IntPtr.Zero;
            var all = PlayerCharacter.allPlayerCharacters;
            int drawn = 0;
            if (all != null && GearItems.Props.Count > 0)
                for (int i = 0; i < all.Count; i++)
                {
                    PlayerCharacter pc = all[i];
                    if (pc == null) continue;
                    bool self = pc.Pointer == mine;
                    if (self && !TestSelf) continue;
                    Prop prop = GearItems.Worn(pc, out int kind);
                    Wearer w = wearers.Find(x => x.id == pc.Pointer);
                    if (kind == 0) { if (w != null) Drop(w); continue; }
                    if (w == null) { w = new Wearer { pc = pc, id = pc.Pointer }; wearers.Add(w); }
                    w.seen = true; w.self = self;
                    if (w.kind != kind || w.prop == null || w.prop.Pointer != prop.Pointer || w.model == null)
                    {
                        Drop(w);
                        GameObject model = kind == 1 ? ski : kind == 2 ? board : jet;
                        if (model == null) continue;
                        w.kind = kind; w.prop = prop;
                        w.model = Instantiate((UnityEngine.Object)model).Cast<GameObject>();
                        w.model.name = "Other Gear " + kind;
                        w.model.SetActive(true);
                        Transform f = kind == 3 ? w.model.transform.Find("Flame") : null;
                        w.flame = f != null ? f.gameObject : null;
                        if (w.flame != null) w.flame.SetActive(false);
                        w.burning = false;
                        if (!self) GearItems.Show(prop, false);
                        Diag.Event("other gear: a player " + (self ? "(this PC's, for a test) " : "") + "wears " + (kind == 1 ? "skis" : kind == 2 ? "a snowboard" : "a jetpack"));
                    }
                    drawn++;
                }
            for (int i = wearers.Count - 1; i >= 0; i--)
                if (!wearers[i].seen || wearers[i].pc == null) { Drop(wearers[i]); wearers.RemoveAt(i); }
            State = GearItems.Props.Count + " gear items; " + drawn + " worn by " + (TestSelf ? "players (this one included, for a test)" : "other players")
                + "; hidden renderers switched back on " + GearItems.Reenabled + " times";
        }

        void LateUpdate()
        {
            try { GearItems.Enforce(); } catch (Exception) { }      // (this PC's own worn items too)
            if (Off) { if (wearers.Count > 0) { foreach (Wearer w in wearers) Drop(w); wearers.Clear(); } return; }
            using var diag = Diag.Time("other gear");
            try
            {
                float now = Time.unscaledTime;
                if ((ski == null || jet == null) && now >= nextModels && Setup.Turn()) { nextModels = now + 3f; Models(); }
                if (now >= nextCheck) { nextCheck = now + 0.25f; Check(now); }
                float dt = Time.deltaTime;
                if (dt <= 0f) return;
                foreach (Wearer w in wearers)
                {
                    if (w.model == null || w.pc == null) continue;
                    Transform t = w.pc.transform;
                    Vector3 p = t.position;
                    // their motion, from where the game shows them (smoothed: other players' places arrive in steps)
                    if (w.lastT >= 0f)
                    {
                        Vector3 v = (p - w.last) / dt;
                        float k = Math.Min(1f, dt / 0.2f);
                        float oldVy = w.vel.y;
                        w.vel += (v - w.vel) * k;
                        float accel = (w.vel.y - oldVy) / dt;
                        if (accel > FlameAccel && w.vel.y > -1f) { if (w.accelSince < 0f) w.accelSince = now; }
                        else w.accelSince = -1f;
                    }
                    w.last = p; w.lastT = now;
                    if (w.kind == 3)
                    {
                        if (w.anchor == null) w.anchor = FindBelow(t, "localBottom_mesh") ?? FindBelow(t, "torso_mesh");
                        Vector3 forward = t.forward; forward.y = 0f;
                        if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
                        forward.Normalize();
                        Vector3 centre = w.anchor != null ? w.anchor.position : p + Vector3.up * -0.5f;
                        w.model.transform.position = centre - forward * JetpackDriver.Back + Vector3.up * JetpackDriver.Up;
                        w.model.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
                        w.model.transform.localScale = Vector3.one * JetpackDriver.Scale;
                        bool burn = w.vel.y > FlameRise || (w.accelSince >= 0f && now - w.accelSince > FlameHold);
                        if (w.flame != null && burn != w.burning) { w.flame.SetActive(burn); w.burning = burn; }
                    }
                    else
                    {
                        // under the feet, turned the way they move (along the slope they move on), else the way they face
                        w.model.transform.position = p + Vector3.up * (-BodyHeight + 0.03f);
                        Vector3 along = w.vel;
                        float flat = (float)Math.Sqrt(along.x * along.x + along.z * along.z);
                        if (flat > 1f) w.model.transform.rotation = Quaternion.LookRotation(along / along.magnitude, Vector3.up);
                        else
                        {
                            Vector3 f = t.forward; f.y = 0f;
                            if (f.sqrMagnitude > 1e-4f) w.model.transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: other gear stopped: " + e.GetType().Name + ": " + e.Message);
                Off = true;
            }
        }
    }
}
