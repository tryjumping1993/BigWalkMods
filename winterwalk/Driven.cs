// While Winter Walk drives this PC's player (skis, a board, a biplane), the game's own mover is held off.
//
// The game's PlayerMover sets a standing player's speed itself every physics step, from the stick: whatever a driver
// wrote into the Rigidbody was gone a step later. Skiing and flying were only ever tried with the test player, who had
// been teleported, and a teleported player is one the game takes for sitting (PlayerSitter.isSittingLocal), whom the
// mover leaves to the physics. So for the test player the skis ran and the planes flew, and for every real player,
// who walks up on their feet, the skis did nothing and the plane was left behind at once ("skis and snowboards don't
// work at all", "players immediately fall out of planes when they try to fly them": the user, 2026-11-25).
//
// A driver calls Take every step it drives and Give when it stops. Take switches the mover's own fixed step off
// (PlayerMover.bypassFixedUpdate, a switch of the game's) and, for a pilot, sits the player down, which is also
// how a pilot should look; Give puts both back.
//
// For tests: get?path=WinterWalk.Driven.By ; NoBypass (leave the mover running), SkiSit (sit skiers down too, the
// state all the old tests ran in).
using System;

namespace WinterWalk
{
    // The game's fall daze (PlayerFaller: 4 m under where they last stood sits a player down for 2.75 s and takes what is in
    // their hands) spared for as long as anyone here asks for it. One place owns PlayerFaller.ignoreFalling (2026-12-24): the
    // jetpack, the hookshot, the lifts and the dinosaurs each saved it and put it back for themselves, and two of them at once,
    // let go in the order they came, would have left it on for good; with the skis there would have been five.
    internal static class Falls
    {
        static readonly System.Collections.Generic.HashSet<string> by = new System.Collections.Generic.HashSet<string>();
        static IntPtr whose = IntPtr.Zero;
        static bool before;
        public static string By => string.Join(", ", by);

        // called again and again while 'on' (it keeps the switch on if the game puts it back); 'clear' as it is let go: the
        // fall counted so far is forgotten, for someone who has come down with their feet off the ground
        internal static void Spare(PlayerCharacter pc, string who, bool on, bool clear = false)
        {
            PlayerFaller faller = pc != null ? pc.faller : null;
            if (faller == null) { if (!on) by.Remove(who); return; }
            try
            {
                if (faller.Pointer != whose) { whose = faller.Pointer; by.Clear(); }
                if (on)
                {
                    if (by.Count == 0) before = faller.ignoreFalling;
                    by.Add(who);
                    if (!faller.ignoreFalling) faller.ignoreFalling = true;
                }
                else if (by.Remove(who))
                {
                    if (clear) faller.ClearNextFall();
                    if (by.Count == 0) faller.ignoreFalling = before;
                }
            }
            catch (Exception e) { WalkRuntime.Warn("falls " + who, e); }
        }
    }

    internal static class Driven
    {
        public static string By = "";
        public static bool NoBypass, SkiSit;

        static PlayerCharacter held;
        static bool sat;

        internal static void Reset()
        {
            if (By != "") Give(By);
            Riders.MovingAt = -1f;
            JetpackDriver.Firing = HookshotDriver.Pulling = false;
        }

        internal static bool Available(string driver)
        {
            if (PlaneDriver.Flying) return false;
            if (driver == "riding") return true;
            if (By == "riding" || UnityEngine.Time.unscaledTime - Riders.MovingAt < 0.4f) return false;
            if (driver == "hookshot") return true;
            if (HookshotDriver.Pulling || By == "hookshot") return false;
            return driver != "ski" || !JetpackDriver.Firing;
        }

        internal static void Take(PlayerCharacter pc, string who, bool sit)
        {
            if (pc == null) return;
            if (By != who || held == null || held.Pointer != pc.Pointer)
            {
                if (By != "") Give(By);
                By = who; held = pc; sat = false;
                Diag.Event(who + ": the game's mover is held off while Winter Walk moves the player");
            }
            try
            {
                PlayerMover mover = pc.mover;
                if (mover != null && mover.bypassFixedUpdate == NoBypass) mover.bypassFixedUpdate = !NoBypass;
            }
            catch (Exception e) { WalkRuntime.Warn("movement " + who, e); }
            if (!sit) return;
            try
            {
                PlayerSitter sitter = pc.sitter;
                if (sitter != null && !sitter.isSittingLocal) { sitter.SetSittingLocal(true); sat = true; }
            }
            catch (Exception e) { WalkRuntime.Warn("movement " + who, e); }
        }

        internal static void Give(string who)
        {
            if (By != who) return;
            By = "";
            PlayerCharacter pc = held;
            held = null;
            if (pc == null) return;
            try { if (pc.mover != null) pc.mover.bypassFixedUpdate = false; } catch (Exception e) { WalkRuntime.Warn("movement " + who, e); }
            if (sat) try { if (pc.sitter != null && pc.sitter.isSittingLocal) pc.sitter.SetSittingLocal(false); } catch (Exception e) { WalkRuntime.Warn("movement " + who, e); }
            sat = false;
            Diag.Event(who + ": the player's movement is the game's again");
        }
    }
}
