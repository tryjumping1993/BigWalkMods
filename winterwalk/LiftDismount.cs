// Getting off a lift chair (2026-12-11). A lift chair's seats are the SDK's PuzzleSeats (the game's chairlift poses), and
// the game stands a rider up where they sat: on a lift chair that is on the chair's own collider, between its safety bar
// and its back, on a steep face (grip 0), where neither jump nor walk does anything. Riders then carries them round the
// bullwheel and back down the line. Ridden with the test player on 2026-12-11: seated at the bottom, up the line, over the
// top deck at 2.5 m, jump stood them up on the chair, and walking and jumping forward left them on it (twice).
// So when this PC's player stands up out of a seat on a lift chair ("<lift> Chair n" under "<lift> Chairs"), they are set
// down on the station's deck beside the chair: 1.5 m to either side of it, then ahead or behind, the first spot whose
// nearest thing below (within 5 m, a cabin's 8: it climbs as it leaves the deck) is the lift's own collider ("<lift>": the stations' decks and steps) with room to
// stand. Standing up out on the line leaves them where they are. Nothing is sent: other PCs see the move as any other.
//
// The gondola's cabins too (2026-12-24, the user: "Players still can't get out of the gondola"; until then only the lift's
// chairs were looked for). A cabin has 1.33 m between its bench and its roof, less than a standing player's 1.5, so whoever
// stood up on the bench was wedged there, behind the front bar, and went round with it. Out on the line a rider who stands
// up is put on the cabin's floor before the bench, where there is room, and whoever got up too early (cabin or chair) is
// let out at a station by a press of jump: until then nothing would have asked for them again.
using System;
using UnityEngine;

namespace WinterWalk
{
    public class LiftDismount : MonoBehaviour
    {
        public LiftDismount(IntPtr ptr) : base(ptr) { }

        public static bool Off;
        public static string State = "watching", Last = "";
        public static int SetDowns;
        public static float Aside = 1.5f;       // metres from the chair's middle

        Transform chair;
        Transform left;                         // the cabin or chair they stood up in out on the line and are still aboard
        public static float AshoreAfter = 1.5f;
        float offSince = -1f;
        public static float Aboard = 2.2f;      // metres from the car's middle within which they still are
        // A gondola cabin's own measures, from its grip (WinterIslePuzzle's cabin: its floor's top, and the clear floor before the bench)
        const float CabinFloor = -3.48f, CabinAhead = 0.345f;
        const string CabinsName = "Gondola Cabins";
        static bool IsCabin(Transform c) => c.parent != null && c.parent.name == CabinsName;
        static Vector3 Middle(Transform c) => IsCabin(c) ? c.position + Vector3.up * (CabinFloor + 0.9f) : c.position + Vector3.down * 2.5f;

        int jumpAction = -2;
        bool JumpPressed()
        {
            try
            {
                if (jumpAction == -2)
                {
                    jumpAction = -1;
                    for (int id = 0; id < 256; id++) { Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id); if (a != null && a.name == "jump") { jumpAction = a.id; break; } }
                }
                Rewired.Player p = jumpAction >= 0 ? Rewired.ReInput.players.GetPlayer(0) : null;
                return p != null && p.GetButtonDown(jumpAction);
            }
            catch (Exception) { return false; }
        }
        float fallBackAt = -1f;

        void Update()
        {
            if (Off) { chair = left = null; return; }
            try
            {
                Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                PlayerCharacter pc = me != null ? me.GetComponent<PlayerCharacter>() : null;
                if (pc == null) { chair = left = null; return; }
                if (fallBackAt >= 0f && Time.unscaledTime >= fallBackAt)
                {
                    fallBackAt = -1f;
                    Falls.Spare(pc, "lift", false, true);
                }
                PlayerPose cur = null;
                try { cur = pc.poser != null ? pc.poser.currentPose : null; } catch (Exception) { }
                if (cur != null)
                {
                    Transform found = null;
                    for (Transform t = cur.transform; t != null && found == null; t = t.parent)
                        if (t.parent != null && (t.parent.name.EndsWith(" Lift Chairs") || t.parent.name == CabinsName)) found = t;
                    chair = found; left = null;
                    State = found != null ? "seated in " + found.name : "watching";
                    return;
                }
                if (chair == null)
                {
                    if (left == null && Riders.HeldIn != null && IsCabin(Riders.HeldIn)) { left = Riders.HeldIn; offSince = -1f; }      // (got in on foot: held as well)
                    if (left == null) return;
                    // (for AshoreAfter seconds on end: a slow frame at 19 m/s leaves the car metres ahead of its riders for a moment)
                    if ((pc.transform.position - Middle(left)).sqrMagnitude <= Aboard * Aboard) offSince = -1f;
                    else
                    {
                        if (offSince < 0f) offSince = Time.unscaledTime;
                        if (Time.unscaledTime - offSince > AshoreAfter) { left = null; State = "watching"; }
                        return;
                    }
                    State = "on foot in " + left.name;
                    if (JumpPressed() && SetDown(pc, left)) { left = null; State = "watching"; }
                    return;
                }
                Transform was = chair;
                chair = null;
                State = "watching";
                if (SetDown(pc, was)) return;
                left = was; offSince = -1f;
                if (IsCabin(was)) OntoFloor(pc, was);
            }
            catch (Exception e) { State = "error: " + e.GetType().Name + ": " + e.Message; chair = left = null; }
        }

        void Put(PlayerCharacter pc, Vector3 at)
        {
            // (ClearNextFall: the game's faller keeps where the player last stood; off a saddle or a chair that was metres up, and
            // once the 1.5 s of ignoring falls ran out it sat them down, for good until a jump: tried on 2026-12-12)
            if (pc.faller != null) { Falls.Spare(pc, "lift", true); fallBackAt = Time.unscaledTime + 1.5f; }
            try { if (pc.faller != null) pc.faller.ClearNextFall(); } catch (Exception) { }
            Diag.Touched("lift dismount");
            pc.transform.position = at;
            if (pc.rb != null) { pc.rb.position = at; pc.rb.linearVelocity = Vector3.zero; pc.rb.angularVelocity = Vector3.zero; }
        }

        // out on the line: onto the cabin's floor before the bench, on the side they sat
        void OntoFloor(PlayerCharacter pc, Transform c)
        {
            float x = Mathf.Clamp(c.InverseTransformPoint(pc.transform.position).x, -0.42f, 0.42f);
            var at = new Vector3(x, CabinFloor + 0.78f, CabinAhead);
            Put(pc, c.TransformPoint(at));
            Riders.Board(c, at);
            Last = "stood up in " + c.name + " away from a station: on its floor";
            Diag.Event("lift: " + Last);
        }

        // whether there was a deck beside it to set them down on
        bool SetDown(PlayerCharacter pc, Transform c)
        {
            string chairs = c.parent.name, lift = chairs.Substring(0, chairs.LastIndexOf(' '));      // ("Ski Lift", "Gondola": the stations' own collider)
            Transform self = pc.transform;
            Vector3 p = IsCabin(c) ? Middle(c) : self.position;      // (a cabin's 1.9 m wide: from its middle, not from either seat)
            Vector3 right = c.right, ahead = c.forward;
            right.y = 0f; ahead.y = 0f;
            if (right.sqrMagnitude < 1e-4f || ahead.sqrMagnitude < 1e-4f) { Last = "stood up in " + c.name + ": the chair's facing is not level"; return false; }
            right.Normalize(); ahead.Normalize();
            foreach (Vector3 way in new[] { right, -right, ahead, -ahead })
            {
                Vector3 from = p + way * Aside + Vector3.up * 0.5f;
                float best = float.MaxValue; RaycastHit nearest = default; bool any = false;
                foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, IsCabin(c) ? 8f : 5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider == null || h.collider.transform.IsChildOf(self)) continue;
                    if (h.distance < best) { best = h.distance; nearest = h; any = true; }
                }
                if (!any || nearest.collider.name != lift) continue;
                Vector3 foot = nearest.point;
                // room to stand: nothing solid (a chair, a post) where the body would be
                bool clear = true;
                foreach (Collider o in Physics.OverlapCapsule(foot + Vector3.up * 0.4f, foot + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore))
                    if (o != null && !o.transform.IsChildOf(self)) { clear = false; break; }
                if (!clear) continue;
                Vector3 at = foot + Vector3.up * 1.0f;
                Riders.LetGo();
                Put(pc, at);
                SetDowns++;
                Last = "off " + c.name + " onto the " + lift + "'s deck at " + Diag.V(foot);
                Diag.Event("lift: " + Last);
                return true;
            }
            Last = "stood up in " + c.name + " away from a station: left on the chair";
            return false;
        }
    }
}
