// Winter Walk: the puzzles' telescopes look wherever their user looks.
//
// The SDK's Telescope is a copy of one of the game's fixed telescopes, and it keeps the original's settings: the
// viewer's head held about one direction (PeckEffectTelescope.setHeadFixed, fixedYCenter, fixedHeadRange) and the
// tube aimed at the original's target, a place on the base island (TelescopeRotator.target). So Bauble Hunt's and
// Blind Sculptor's looked at a fixed patch that had nothing to do with their puzzle (players, 2026-12-07:
// "telescopes should be free to look in all directions"). Every PC frees the head of each telescope in our packs.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace WinterWalk
{
    public class Telescopes : MonoBehaviour
    {
        public Telescopes(IntPtr ptr) : base(ptr) { }
        public static bool Off;
        public static bool Free = true;         // the head is free (false: as the game made them, for comparing)
        public static bool NoTarget = true;     // the tube follows the view, not the original's target
        // The game's telescopes magnify sixty times (zoomLevel 0.05: a 3 degree view, for reading a station half a
        // kilometre off) and their view turns as slowly as it is narrow, 2 degrees a second; and the copy's view starts
        // where the original's did, 9 degrees up (fixedYCenter 0.21). On a puzzle's own ground, 10 to 60 m from what
        // it is for, that was a disc of sky that hardly moved. Ours magnify five times and start a little below level.
        public static float Zoom = 0.2f, Centre = -0.08f, Tilt = -22f;      // (Tilt: the swivel's own pitch; -22 opens the view about 8 degrees below level)
        public static string State = "";
        readonly List<PeckEffectTelescope> effects = new List<PeckEffectTelescope>();
        readonly List<TelescopeRotator> rotators = new List<TelescopeRotator>();
        float next;
        bool wasFree, wasNoTarget; float wasZoom, wasCentre, wasTilt;

        void Update()
        {
            if (Off) return;
            float now = Time.unscaledTime;
            if (now < next) return;
            next = now + 4f;
            try
            {
                bool gone = effects.Count == 0;
                foreach (PeckEffectTelescope e in effects) if (e == null) gone = true;
                if (gone) { if (!Setup.Turn()) { next = now; return; } Scan(); next = now + (effects.Count == 0 ? 8f : 4f); }
                if (wasFree == Free && wasNoTarget == NoTarget && wasZoom == Zoom && wasCentre == Centre && wasTilt == Tilt && !gone) return;
                wasFree = Free; wasNoTarget = NoTarget; wasZoom = Zoom; wasCentre = Centre; wasTilt = Tilt;
                foreach (PeckEffectTelescope e in effects) if (e != null) { e.setHeadFixed = !Free; if (Zoom > 0f) e.zoomLevel = Zoom; e.fixedYCenter = Centre; }
                foreach (TelescopeRotator r in rotators)
                {
                    if (r == null) continue;
                    if (NoTarget) r.target = null;
                    // the view opens the way the part faces, a little below level (the copy kept the original's aim: 11
                    // degrees to one side and 9 up, into the sky)
                    Transform swivel = r.swivlerTransform;
                    if (swivel != null && swivel.parent != null) swivel.localRotation = Quaternion.Euler(Tilt, 0f, 0f);
                }
                State = effects.Count + " telescopes, " + (Free ? "free to look anywhere" : "as the game made them");
                if (gone && effects.Count > 0) Plugin.L.LogInfo("Winter Walk: " + State);
            }
            catch (Exception e) { State = "error: " + e.GetType().Name + ": " + e.Message; next = now + 20f; }
        }

        void Scan()
        {
            effects.Clear(); rotators.Clear();
            foreach (BigPuzzleSDK.PuzzleTelescope scope in FindObjectsOfType<BigPuzzleSDK.PuzzleTelescope>())
            {
                if (scope == null) continue;
                foreach (Component c in scope.GetComponentsInChildren(Il2CppType.Of<PeckEffectTelescope>(), true)) { PeckEffectTelescope e = c != null ? c.TryCast<PeckEffectTelescope>() : null; if (e != null) effects.Add(e); }
                foreach (Component c in scope.GetComponentsInChildren(Il2CppType.Of<TelescopeRotator>(), true)) { TelescopeRotator r = c != null ? c.TryCast<TelescopeRotator>() : null; if (r != null) rotators.Add(r); }
            }
        }
    }
}
