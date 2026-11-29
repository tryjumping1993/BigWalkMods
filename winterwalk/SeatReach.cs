// A seated player can reach what is in front of them (2026-11-29). A seat of our packs (the SDK's PuzzleSeat, a copy of
// the game's chair) is clicked on an unseen box over it, its "trigger" (Kit.SeatClick: 0.1 to 1.0 m above the seat). A
// seated player's camera is just behind that box at its height, so the game's reach, looking ahead or down, met their own
// seat's box 8 cm from the eye, took nothing there (a seat one sits in is not a target) and went no further: from a
// seat nothing in front could be clicked (the radios, the mantrips' stop buttons, the coaches' throttles), found by
// Radios' test and a debug mark's crosshair probe ("0.08 m BoxCollider (trigger) ... Seat 3R/trigger"). So while this
// PC's player sits in one of our seats (the game makes the player's body, its "kernal", a child of the seat's "pose"), that seat's box is
// switched off on this PC alone, and on again once they are up. Other PCs keep theirs (nobody else sits there anyway).
using System;
using UnityEngine;

namespace WinterWalk
{
    public class SeatReach : MonoBehaviour
    {
        public SeatReach(IntPtr ptr) : base(ptr) { }

        public static bool Off;
        public static string State = "not seated";
        Collider box;
        float next;

        void Update()
        {
            float now = Time.unscaledTime;
            if (now < next) return;
            next = now + 0.25f;
            try
            {
                Collider want = null;
                if (!Off)
                {
                    Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                    PlayerCharacter pc = me != null ? me.GetComponent<PlayerCharacter>() : null;
                    // the seat: the nearest ancestor with a child "trigger", one of our packs' (a PuzzleSeat). The game moves the
                    // player's body (its "kernal") into the seat's pose, not the player's own object
                    Transform seat = null;
                    for (Transform t = pc != null && pc.kernal != null ? pc.kernal.parent : null; t != null && seat == null; t = t.parent)
                        if (t.Find("trigger") != null) seat = t;
                    if (seat != null && seat.GetComponent(Il2CppInterop.Runtime.Il2CppType.Of<BigPuzzleSDK.PuzzleSeat>()) != null)
                    {
                        Transform trigger = seat.Find("trigger");
                        want = trigger.GetComponent<Collider>();
                    }
                }
                if (box != null && (want == null || want.Pointer != box.Pointer)) { box.enabled = true; box = null; State = "not seated"; }
                if (want != null && box == null) { box = want; box.enabled = false; State = "seated in " + want.transform.parent.name + ": its box is off here"; }
            }
            catch (Exception e) { State = "error: " + e.GetType().Name + ": " + e.Message; box = null; }
        }
    }
}
