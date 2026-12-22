// Winter Walk: the picture's colours by the hour, and blue shade where things stand in the snow (2026-12-21; the review
// of every effect: the picture "is graded the same at every hour", and the game's ambient occlusion "darkens towards
// black: on white snow every crease and the foot of every trunk goes grey, which reads as dirt").
//
// No pass and no shader. The game colours its picture through Unity's Volumes (its PostProcessingManager holds a base
// volume and one each for sleep, dreams, the blindfold ...), and every grading setting of every volume is baked into the
// one table the renderer builds each frame anyway. So this is one more global Volume, ours, just above the game's base one
// and below all its others (asleep or blindfolded the game's own look wins; should one of them not stand above ours, ours
// steps back by that one's weight while it is up, and State names it), whose weight is how far the camera is on the
// Winter Isle and under the open sky, and whose few settings follow the sun:
//
//                         midday    golden (sun 0-15 deg up)   blue (sun 0-8 deg under)   night    blizzard
//   shade's tone          blue      bluer                      bluest                     blue     none
//   highlights' tone      none      a touch warm               a touch cold               none     none
//   colour temperature    0         +2                         -9                         -5       -6
//   contrast              +7        +7                         +4                         +4       0
//   saturation            0         +6                         -3                         -6       -14
//   occlusion's colour    dark blue instead of the game's (HBAO's base colour) at every hour
//
// The numbers are gentle on purpose. The user "chose bright white snow in sun, blue in shade" (2026-11-22), and snow that
// went cream or beige was a fault twice: so the warmth of a low sun is put almost wholly into the SHADE's blue and hardly
// into the highlights (the review's first numbers, highlights (0.60, 0.52, 0.42) and +5 of temperature, would have turned
// sunlit snow cream). The night's bloom is left as the game has it (NightBloom 1: the glow at night was cut back on
// purpose, twice); it is here to be tried. Exposure is never touched.
// Not under a roof or in the mine, the cavern, the warehouse: those are lit and coloured by their own lamps.
// Each PC for itself. Config [Graphics] HourGrade, under [Graphics] Atmosphere.
//
// What had to be found out, and how it is done so that a stripped engine method cannot break it: a setting is written
// straight into its parameter's fields (m_Value, m_OverrideState), not through Override(), which the game may never have
// called; the profile is the Volume's own (its getter makes one); each of the five components is added in a try of its
// own, so one that is not in the game leaves the others working. When it is made it writes the game's own post stack
// into the log once (bloom's threshold and strength, the tone mapping, the occlusion's numbers): what "reaches the bloom"
// is a question the other effects keep asking.
//
// Tests: get?path=WinterWalk.IsleGrade.State / Stack ; live: Off, Amount (0..1, the whole of it), Tone (the shade's and
// highlights' tones), Temperature, Contrast, Saturation (1: as the table), OcclusionBlue (0: black, as the game's; 1 ours),
// NightBloom (the game's bloom times this after dark), TestGolden / TestBlue (0..1 holds that hour's share; -1 lets go).
using System;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WinterWalk
{
    internal static class IsleGrade
    {
        public static bool Off;
        public static float Amount = 1f, Tone = 1f, Temperature = 1f, Contrast = 1f, Saturation = 1f, OcclusionBlue = 1f, NightBloom = 1f;
        public static float TestGolden = -1f, TestBlue = -1f;
        public static string State = "not made", Stack = "";

        static GameObject holder; static Volume volume; static VolumeProfile baseProfile;
        static bool made, failed;
        static SplitToning split; static WhiteBalance white; static ColorAdjustments adjust; static Bloom bloom;
        static HorizonBasedAmbientOcclusion.Universal.HBAO hbao;
        static float lastSig = -9f, bloom0 = -1f, nextBase, nextTry;
        static int tries;
        static readonly System.Collections.Generic.List<Volume> watched = new System.Collections.Generic.List<Volume>();
        static readonly System.Collections.Generic.List<string> watchedNames = new System.Collections.Generic.List<string>();
        static string steppedBack = "";

        static T Add<T>(VolumeProfile p, string what) where T : VolumeComponent
        {
            try { VolumeComponent c = p.Add(Il2CppType.Of<T>(), false); return c != null ? c.TryCast<T>() : null; }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: the hour's grade does without " + what + ": " + e.GetType().Name + ": " + e.Message); return null; }
        }
        // (the fields themselves: see the head)
        static void Set(VolumeParameter<float> p, float v, float lo, float hi) { if (p == null) return; p.m_Value = v < lo ? lo : v > hi ? hi : v; p.m_OverrideState = true; }
        static void Set(VolumeParameter<Color> p, Color v) { if (p == null) return; p.m_Value = v; p.m_OverrideState = true; }
        static void Free(VolumeParameter p) { if (p != null) p.m_OverrideState = false; }
        static float S(float x, float a, float b) { float t = (x - a) / (b - a); t = t < 0f ? 0f : t > 1f ? 1f : t; return t * t * (3f - 2f * t); }

        // false: the game's own volumes are not there yet (asked again in a moment, a few times; then it goes by guesses)
        static bool Make()
        {
            float priority = 0.5f; int layer = 0;
            try
            {
                // the game's own base volume says which layer the cameras look for volumes on and where ours goes: above it,
                // below the lowest of the game's others (sleep, dreams, blinking, the blindfold, x-ray ...)
                PostProcessingManager ppm = PostProcessingManager.instance;
                Volume basis = ppm != null ? ppm.basePPVolume : null;
                if (basis == null && ++tries < 8) return false;
                if (basis != null)
                {
                    layer = basis.gameObject.layer;
                    float b = basis.priority, low = float.MaxValue;
                    Volume[] others = { ppm.sleepingPPVolume, ppm.dreamingPPVolume, ppm.dreamClearnessPPVolume, ppm.blinkingPPVolume, ppm.blindfoldPPVolume, ppm.xRayPPVolume, ppm.speechlessPPVolume, ppm.lobbyVisionPPVolume };
                    string[] names = { "sleep", "dreaming", "dream clearness", "blinking", "the blindfold", "x-ray", "speechless", "the lobby's view" };
                    foreach (Volume v in others)
                    {
                        if (v == null) continue;
                        float q = v.priority;
                        if (q > b && q < low) low = q;
                    }
                    priority = low < float.MaxValue ? b + (low - b) * 0.5f : b + 0.5f;
                    // (one of the game's that is not above ours cannot win by its place: while it is up, ours steps back by its weight)
                    for (int i = 0; i < others.Length; i++)
                        if (others[i] != null && others[i].priority <= priority) { watched.Add(others[i]); watchedNames.Add(names[i]); }
                    baseProfile = basis.sharedProfile;
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: the hour's grade could not read the game's volumes (" + e.GetType().Name + ": " + e.Message + "): it sits at priority " + priority); }
            try { if (baseProfile == null) { PostProcessingQualityManger q = PostProcessingQualityManger.Instance; if (q != null) baseProfile = q.baseVolumeProfile; } } catch (Exception) { }

            made = true;
            holder = new GameObject("Winter Walk grade");
            holder.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.Object.DontDestroyOnLoad(holder);
            holder.layer = layer;
            volume = holder.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = priority; volume.weight = 0f;
            VolumeProfile profile = volume.profile;      // (its getter makes one of its own)
            split = Add<SplitToning>(profile, "the shade's tone"); white = Add<WhiteBalance>(profile, "the colour temperature"); adjust = Add<ColorAdjustments>(profile, "contrast and saturation");
            hbao = Add<HorizonBasedAmbientOcclusion.Universal.HBAO>(profile, "the occlusion's colour"); bloom = Add<Bloom>(profile, "the night's bloom");
            ReadStack();
            State = "made";
            Plugin.L.LogInfo("Winter Walk: the hour's grade is a volume at priority " + priority.ToString("0.###") + " on layer " + layer
                + " (" + (split != null ? "tone " : "") + (white != null ? "temperature " : "") + (adjust != null ? "contrast " : "") + (hbao != null ? "occlusion " : "") + (bloom != null ? "bloom" : "") + ")"
                + (Stack != "" ? "; the game's own post stack: " + Stack : ""));
            return true;
        }

        // during a walk's set-up, behind its black screen (Atmosphere): made there rather than at the isle's edge
        internal static void Prepare()
        {
            if (made || failed || Off || Atmosphere.Asked < 1 || (Atmosphere.GradeOn != null && !Atmosphere.GradeOn.Value)) return;
            try { Make(); }
            catch (Exception e) { failed = true; State = "failed: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: the hour's grade is switched off: " + e); }
        }

        // the game's own numbers, for the log (once) and the bloom's base (now and then: the quality level changes it)
        static void ReadStack()
        {
            var s = new System.Text.StringBuilder();
            bloom0 = -1f;
            try
            {
                if (baseProfile == null) return;
                var list = baseProfile.components;
                for (int i = 0, n = list.Count; i < n; i++)
                {
                    VolumeComponent c = list[i];
                    if (c == null) continue;
                    try
                    {
                        Bloom b = c.TryCast<Bloom>();
                        if (b != null) { bloom0 = b.active && b.intensity.m_OverrideState ? b.intensity.m_Value : 0f; s.Append("bloom threshold ").Append(b.threshold.m_Value.ToString("0.##")).Append(" intensity ").Append(b.intensity.m_Value.ToString("0.##")).Append(" scatter ").Append(b.scatter.m_Value.ToString("0.##")).Append(b.active ? "; " : " (off); "); continue; }
                        Tonemapping t = c.TryCast<Tonemapping>();
                        if (t != null) { s.Append("tone mapping ").Append(t.mode.m_Value.ToString()).Append(t.active ? "; " : " (off); "); continue; }
                        ColorAdjustments a = c.TryCast<ColorAdjustments>();
                        if (a != null) { s.Append("exposure ").Append(a.postExposure.m_Value.ToString("0.##")).Append(" contrast ").Append(a.contrast.m_Value.ToString("0.#")).Append(" saturation ").Append(a.saturation.m_Value.ToString("0.#")).Append("; "); continue; }
                        var h = c.TryCast<HorizonBasedAmbientOcclusion.Universal.HBAO>();
                        if (h != null) { Color k = h.baseColor.m_Value; s.Append("occlusion intensity ").Append(h.intensity.m_Value.ToString("0.##")).Append(" radius ").Append(h.radius.m_Value.ToString("0.##")).Append(" base (").Append(k.r.ToString("0.##")).Append(", ").Append(k.g.ToString("0.##")).Append(", ").Append(k.b.ToString("0.##")).Append(h.active ? "); " : ") (off); "); continue; }
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception e) { s.Append("not read: ").Append(e.GetType().Name); }
            if (s.Length > 0) Stack = s.ToString();
        }

        // five times a second (Atmosphere): how far on the isle, the sine of the sun's height, the night, the storm, how far under a roof
        internal static void Tick(float isle, float sunUp, float night, float blizzard, float roofed)
        {
            if (failed) return;
            try
            {
                bool on = !Off && Atmosphere.Asked > 0 && (Atmosphere.GradeOn == null || Atmosphere.GradeOn.Value);
                float weight = on ? isle * Math.Max(0f, Math.Min(1f, Amount)) * (1f - roofed) : 0f;
                float now = Time.unscaledTime;
                if (!made)
                {
                    if (weight < 0.01f || now < nextTry) return;
                    if (!Make()) { nextTry = now + 2f; return; }
                }
                if (volume == null) { failed = true; State = "its volume is gone"; return; }
                if (weight > 0f && now >= nextBase) { nextBase = now + 2f; ReadBloom(); }
                steppedBack = "";
                if (weight > 0f)
                    for (int i = 0; i < watched.Count; i++)
                    {
                        Volume v = watched[i];
                        if (v == null || !v.isActiveAndEnabled) continue;
                        float w = v.weight;
                        if (w <= 0.02f) continue;
                        weight *= 1f - Math.Min(1f, w); steppedBack = watchedNames[i];
                    }

                float calm = 1f - blizzard;
                float golden = TestGolden >= 0f ? TestGolden : Atmosphere.SunKnown ? S(sunUp, 0f, 0.05f) * (1f - S(sunUp, 0.17f, 0.34f)) * calm : 0f;
                float blue = TestBlue >= 0f ? TestBlue : Atmosphere.SunKnown ? S(sunUp, -0.16f, -0.03f) * (1f - S(sunUp, -0.01f, 0.06f)) * calm : 0f;
                float dark = night * (1f - blue);
                float sig = golden * 3.1f + blue * 5.3f + dark * 1.7f + blizzard * 2.3f + weight * 7.9f + Tone * 0.31f + Temperature * 0.17f + Contrast * 0.13f + Saturation * 0.11f + OcclusionBlue * 0.19f + NightBloom * 0.23f + bloom0 * 0.07f;
                if (Math.Abs(sig - lastSig) < 0.003f) return;
                lastSig = sig;
                volume.weight = weight;
                if (weight <= 0f) { State = !on ? "off" : steppedBack != "" ? "the game's own look has the screen (" + steppedBack + ")" : isle < 0.01f ? "off the isle" : "under a roof"; return; }

                if (split != null)
                {
                    // (a tone is told as a colour about mid grey: grey itself is none. The hour goes into the shade; the
                    // highlights move a few thousandths, so that sunlit snow stays white)
                    float t = Tone * calm;
                    Set(split.shadows, new Color(0.5f + t * (-0.03f - 0.05f * golden - 0.07f * blue - 0.03f * dark), 0.5f + t * (-0.02f * golden - 0.03f * blue - 0.02f * dark), 0.5f + t * (0.06f + 0.04f * golden + 0.08f * blue + 0.02f * dark), 1f));
                    Set(split.highlights, new Color(0.5f + Tone * 0.03f * golden, 0.5f + Tone * 0.005f * golden, 0.5f + Tone * (-0.03f * golden + 0.04f * blue), 1f));
                }
                if (white != null) Set(white.temperature, Temperature * (2f * golden - 9f * blue - 5f * dark - 6f * blizzard), -100f, 100f);
                if (adjust != null)
                {
                    Set(adjust.contrast, Contrast * calm * (7f - 3f * Math.Max(blue, dark)), -100f, 100f);
                    Set(adjust.saturation, Saturation * (6f * golden - 3f * blue - 6f * dark - 14f * blizzard), -100f, 100f);
                }
                // (a dark blue, not a pale one: the occlusion is the picture times a colour between this and white, and a pale
                // base would also make it 40 % weaker)
                if (hbao != null) Set(hbao.baseColor, new Color(0.10f * OcclusionBlue, 0.16f * OcclusionBlue, 0.34f * OcclusionBlue, 1f));
                if (bloom != null)
                {
                    // (never where the game's own bloom is off or 0, and only when asked to differ from it)
                    if (bloom0 > 0f && Math.Abs(NightBloom - 1f) > 0.001f) Set(bloom.intensity, bloom0 * (1f + (NightBloom - 1f) * Math.Max(dark, 0.4f * blue)), 0f, 1000f);
                    else Free(bloom.intensity);
                }
                State = "weight " + weight.ToString("0.00") + (steppedBack != "" ? " (stepping back for " + steppedBack + ")" : "") + ": golden " + golden.ToString("0.00") + ", blue " + blue.ToString("0.00") + ", dark " + dark.ToString("0.00") + ", storm " + blizzard.ToString("0.00");
            }
            catch (Exception e)
            {
                failed = true; State = "failed: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: the hour's grade is switched off: " + e);
                try { if (volume != null) volume.weight = 0f; } catch (Exception) { }
            }
        }

        // the game's bloom as it is now (its quality manager rewrites the base profile with the quality level)
        static void ReadBloom()
        {
            float found = -1f;
            try
            {
                if (baseProfile == null) return;
                var list = baseProfile.components;
                for (int i = 0, n = list.Count; i < n; i++)
                {
                    VolumeComponent c = list[i];
                    Bloom b = c != null ? c.TryCast<Bloom>() : null;
                    if (b != null) { found = b.active && b.intensity.m_OverrideState ? b.intensity.m_Value : 0f; break; }
                }
            }
            catch (Exception) { found = -1f; }
            bloom0 = found;
        }
    }
}
