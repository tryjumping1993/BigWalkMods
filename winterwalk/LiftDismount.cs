// Getting off a lift chair (2026-12-11). A lift chair's seats are the SDK's PuzzleSeats (the game's chairlift poses), and
// the game stands a rider up where they sat: on a lift chair that is on the chair's own collider, between its safety bar
// and its back, on a steep face (grip 0), where neither jump nor walk does anything. Riders then carries them round the
// bullwheel and back down the line. Ridden with the test player on 2026-12-11: seated at the bottom, up the line, over the
// top deck at 2.5 m, jump stood them up on the chair, and walking and jumping forward left them on it (twice).
// So when this PC's player stands up out of a seat on a lift chair ("<lift> Chair n" under "<lift> Chairs"), they are set
// down on the station's deck beside the chair: 1.5 m to either side of it, then ahead or behind, the first spot whose
// nearest thing below (within 5 m) is the lift's own collider ("<lift>": the stations' decks and steps) with room to
// stand. Standing up out on the line leaves them where they are. Nothing is sent: other PCs see the move as any other.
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
        float fallBackAt = -1f;
        bool fallWas, fallSaved;

        void Update()
        {
            if (Off) { chair = null; return; }
            try
            {
                Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                PlayerCharacter pc = me != null ? me.GetComponent<PlayerCharacter>() : null;
                if (pc == null) { chair = null; return; }
                if (fallBackAt >= 0f && Time.unscaledTime >= fallBackAt)
                {
                    fallBackAt = -1f;
                    try { if (pc.faller != null && fallSaved) { pc.faller.ClearNextFall(); pc.faller.ignoreFalling = JetpackDriver.Worn || HookshotDriver.Pulling ? pc.faller.ignoreFalling : fallWas; } } catch (Exception) { }
                    fallSaved = false;
                }
                PlayerPose cur = null;
                try { cur = pc.poser != null ? pc.poser.currentPose : null; } catch (Exception) { }
                if (cur != null)
                {
                    Transform found = null;
                    for (Transform t = cur.transform; t != null && found == null; t = t.parent)
                        if (t.parent != null && t.parent.name.EndsWith(" Lift Chairs")) found = t;
                    chair = found;
                    State = found != null ? "seated in " + found.name : "watching";
                    return;
                }
                if (chair == null) return;
                Transform was = chair;
                chair = null;
                State = "watching";
                SetDown(pc, was);
            }
            catch (Exception e) { State = "error: " + e.GetType().Name + ": " + e.Message; chair = null; }
        }

        void SetDown(PlayerCharacter pc, Transform c)
        {
            string chairs = c.parent.name, lift = chairs.Substring(0, chairs.Length - " Chairs".Length);
            Transform self = pc.transform;
            Vector3 p = self.position;
            Vector3 right = c.right, ahead = c.forward;
            right.y = 0f; ahead.y = 0f;
            if (right.sqrMagnitude < 1e-4f || ahead.sqrMagnitude < 1e-4f) { Last = "stood up in " + c.name + ": the chair's facing is not level"; return; }
            right.Normalize(); ahead.Normalize();
            foreach (Vector3 way in new[] { right, -right, ahead, -ahead })
            {
                Vector3 from = p + way * Aside + Vector3.up * 0.5f;
                float best = float.MaxValue; RaycastHit nearest = default; bool any = false;
                foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore))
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
        // (ClearNextFall: the game's faller keeps where the player last stood; off a saddle or a chair that was metres up, and
        // once the 1.5 s of ignoring falls ran out it sat them down, for good until a jump: tried on 2026-12-12)
                if (pc.faller != null) { if (!fallSaved) { fallWas = pc.faller.ignoreFalling; fallSaved = true; } pc.faller.ignoreFalling = true; fallBackAt = Time.unscaledTime + 1.5f; }
                try { if (pc.faller != null) pc.faller.ClearNextFall(); } catch (Exception) { }
                Diag.Touched("lift dismount");
                self.position = at;
                if (pc.rb != null) { pc.rb.position = at; pc.rb.linearVelocity = Vector3.zero; pc.rb.angularVelocity = Vector3.zero; }
                SetDowns++;
                Last = "off " + c.name + " onto the " + lift + "'s deck at " + Diag.V(foot);
                Diag.Event("lift: " + Last);
                return;
            }
            Last = "stood up in " + c.name + " away from a station: left on the chair";
        }
    }
}
