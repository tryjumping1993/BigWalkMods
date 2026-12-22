// Winter Walk: live numbers for the looks of the ice, the Crystal Cavern's rock and its crystals (2026-12-21, the final
// review of the edition's shaders). Each new look of those shaders has a strength here, so that it can be compared and
// tuned in the running game without a rebuild:
//   game 'set?path=WinterWalk.Looks.IceGlitter&value=2'
// Every number multiplies the material's own (1: as built). The shaders read a 0 as "not said" (a pack can be loaded
// before this has run, or without it), so nothing is sent below 0.001: set 0 for none.
// They go out once a second as four globals: _BwmIceTune (BWM/Ice), _BwmCaveTune (BWM/Mine in the cavern),
// _BwmCrystalTune (BWM/Crystal). The rooms' lamps have their own (RoomLights), the warehouse its own (PropHunt).
// Ticked by RoomLights' Update. Each PC for itself; nothing is sent to anyone.
using System;
using UnityEngine;

namespace WinterWalk
{
    public static class Looks
    {
        // BWM/Ice: the frozen lake and creek, the ice island and its puzzles
        public static float IceGlitter = 1f;       // the path of sparkles towards a low sun
        public static float IceShine = 1f;         // the island's lamps, the Christmas lights and the fireworks mirrored at night
        public static float IceFlaws = 1f;         // the fracture walls, hairlines and bubbles in the ice
        public static float IceDust = 0.35f;          // the wind-laid snow on the lake (how much of it lies)
        // BWM/Mine, the Crystal Cavern's rock
        public static float CaveRelief = 1f;       // the rock's relief
        public static float CaveSheen = 1f;        // its damp sheen and the flecks that catch the crystals' light
        public static float CaveRing = 1f;         // the ring of light from a lance's strike, on the rock
        // BWM/Crystal, the cavern's crystals
        public static float CrystalSparkle = 1f;   // flashes off the faces
        public static float CrystalVeil = 1f;      // flaws inside
        public static float CrystalRing = 1f;      // their answer to the ring
        public static string State = "not sent yet";

        static float next;
        static int idIce = -1, idCave, idCrystal;
        static bool failed;

        static float Said(float v) => v < 0.001f ? 0.001f : v;

        internal static void Tick()
        {
            float now = Time.unscaledTime;
            if (now < next || failed) return;
            next = now + 1f;
            try
            {
                if (idIce < 0)
                {
                    idIce = Shader.PropertyToID("_BwmIceTune"); idCave = Shader.PropertyToID("_BwmCaveTune"); idCrystal = Shader.PropertyToID("_BwmCrystalTune");
                }
                Shader.SetGlobalVector(idIce, new Vector4(Said(IceGlitter), Said(IceShine), Said(IceFlaws), Said(IceDust)));
                Shader.SetGlobalVector(idCave, new Vector4(Said(CaveRelief), Said(CaveSheen), Said(CaveRing), 0f));
                Shader.SetGlobalVector(idCrystal, new Vector4(Said(CrystalSparkle), Said(CrystalVeil), Said(CrystalRing), 0f));
                State = "ice " + IceGlitter.ToString("0.##") + " " + IceShine.ToString("0.##") + " " + IceFlaws.ToString("0.##") + " " + IceDust.ToString("0.##")
                    + "; cave " + CaveRelief.ToString("0.##") + " " + CaveSheen.ToString("0.##") + " " + CaveRing.ToString("0.##")
                    + "; crystals " + CrystalSparkle.ToString("0.##") + " " + CrystalVeil.ToString("0.##") + " " + CrystalRing.ToString("0.##");
            }
            catch (Exception e)
            {
                failed = true;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                WalkRuntime.Warn("the looks' live numbers", e);
            }
        }
    }
}
