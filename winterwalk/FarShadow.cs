// Winter Walk: the mountain's shadow at any distance (2026-12-21).
//
// The game's sun shadows end 50 to 100 m from the camera (the shadow distance of the quality level in use). Beyond that
// nothing of ours was shaded at all: with a low sun behind the mountain the lowland was blue near the camera and sunlit
// beyond, the two meeting in a ring, and the mountain seen from afar had no cast shadows, only the lie of each slope. A
// mountain 580 m high throws a shadow 2 km long at 15 degrees of sun, right across the lowland where the puzzles are.
//
// The land does not move, so how high it stands against the sky from any point is a constant. Once a game, on a worker,
// from the snow climate's own 8 m map of heights (SnowClimate.Land), this works out for every point and each of 32
// bearings the highest tangent of the land between 48 m and 2.6 km out along that bearing (nearer than 48 m is the real
// shadow map's business, and a point's own slope is the lighting's), and hands the lot to the shaders as one texture of 8
// by 4 tiles. There (BwmSunShadow.hlsl, BwmFarShadow) BwmSun asks whether the sun, on its bearing, clears the land's
// horizon at the point: so every shader of ours that takes the sun through BwmSun is in the mountain's shadow when the
// ground under it is, as far as the eye goes. The texture's second channel is the land's own height, so that what stands
// high over it (a fir's top, a gondola cabin, the ice island 600 m up) is not shaded as the ground below is.
//
// What it does not do: the game's own surfaces (its rocks, plants, the players, the SDK's parts) are lit deferred and
// take none of it. Beyond the shadow distance a game rock stays in sunset light on snow that is now in shade; the rocks
// are dark and wear our caps, which follow. Strength 0 switches it off, live.
// Each PC for itself; nothing is sent.
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace WinterWalk
{
    public static class FarShadow
    {
        public static float Strength = 0.5f;      // 0 none .. 1 the land's whole shadow (live). Half as built (2026-12-21): at 1 the east lowland lost every sunlit slope for the last hour and a half of each day, while the game's own rocks and players stayed sunlit
        public static float Soft = 0.025f;        // half the shadow edge's width, as a tangent (about a degree and a half: 25 m of edge a kilometre from the ridge)
        public static float From = 48f, To = 2600f;      // metres along a bearing that count (read once, when the map is worked out)
        public static string State = "not started";
        public static double WorkMs;              // what the working out took, on its worker

        const int Bearings = 32, Across = 8, Down = 4;
        const float MaxTan = 1.5f;                // the tangent a full texel stands for (56 degrees)
        const float Lean = 400f;                  // a point this far over the land sees its horizon a tangent of 1 lower (BwmSunShadow.hlsl has the same number)
        static volatile int stage;                // 0 not started, 1 working, 2 worked out, 3 with the shaders, -1 failed
        static byte[] atlas;                      // two bytes a texel: the horizon, the land's height
        static string problem;
        static Texture2D texture;
        static int tileW, tileD;
        static float mapX0, mapZ0, mapCell, mapTop;
        static float shownStrength = -1f, shownSoft = -1f;
        static bool heights;                      // the texture carries the land's height (false on a card that makes only the one-channel texture)
        static int idHorizon;

        // every frame, from SnowTrails.LateUpdate
        public static void Tick()
        {
            if (stage == 3)
            {
                if (Strength == shownStrength && Soft == shownSoft) return;
                try { Give(); } catch (Exception e) { shownStrength = Strength; shownSoft = Soft; WalkRuntime.Warn("the far shadow's strength was not handed to the shaders", e); }
                return;
            }
            if (stage < 0)
            {
                // (a failure on the worker is said here, once)
                if (problem != null) { Plugin.L.LogWarning("Winter Walk: the mountain's far shadow is off (" + problem + ")"); problem = null; }
                return;
            }
            try
            {
                if (stage == 0)
                {
                    if (!SnowClimate.Land(out mapX0, out mapZ0, out mapCell, out tileW, out tileD, out ushort[] land, out mapTop)) return;
                    stage = 1;
                    int w = tileW, d = tileD; float size = mapCell, top = mapTop, from = Math.Max(8f, From), to = Math.Max(From + 100f, To);
                    System.Threading.Tasks.Task.Run(() => Work(land, w, d, size, top, from, to));
                    State = "working out the land's horizons";
                    return;
                }
                if (stage != 2) return;
                // the hand-over: one texture, made once
                int aw = tileW * Across, ad = tileD * Down;
                heights = false;
                try
                {
                    texture = new Texture2D(aw, ad, TextureFormat.RG16, false, true);
                    heights = texture.format == TextureFormat.RG16;
                    if (!heights) { UnityEngine.Object.Destroy(texture); texture = null; }
                }
                catch (Exception) { texture = null; heights = false; }
                byte[] send = atlas;
                if (texture == null)
                {
                    texture = new Texture2D(aw, ad, TextureFormat.R8, false, true);
                    send = new byte[aw * ad];
                    for (int k = 0; k < send.Length; k++) send[k] = atlas[k * 2];
                }
                texture.name = "Winter Walk horizons";
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                texture.hideFlags = HideFlags.HideAndDontSave;
                bool sent = false;
                try
                {
                    GCHandle pin = GCHandle.Alloc(send, GCHandleType.Pinned);
                    try { texture.LoadRawTextureData(pin.AddrOfPinnedObject(), send.Length); sent = true; }
                    finally { pin.Free(); }
                }
                catch (Exception) { sent = false; }
                if (!sent) texture.LoadRawTextureData(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(send));
                texture.Apply(false, false);
                atlas = null;
                float su = 1f / (mapCell * tileW), sv = 1f / (mapCell * tileD);
                Shader.SetGlobalTexture("_BwmHorizonTex", texture);
                Shader.SetGlobalVector("_BwmHorizonParams", new Vector4(su, 0.5f / tileW - mapX0 * su, sv, 0.5f / tileD - mapZ0 * sv));      // (as _BwmCoverParams)
                Shader.SetGlobalVector("_BwmHorizonEdge", new Vector4(0.5f / tileW, 0.5f / tileD, 0f, 0f));
                stage = 3;
                Give();
                Plugin.L.LogInfo("Winter Walk: the land's horizons on " + Bearings + " bearings worked out in " + WorkMs.ToString("0") + " ms on a worker (" + aw + " x " + ad + (heights ? ", with the land's height" : ", one channel") + "): the mountain's shadow reaches as far as the eye goes");
            }
            catch (Exception e)
            {
                stage = -1;
                State = "failed: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: the mountain's far shadow is off (" + e.GetType().Name + ": " + e.Message + ")");
                try { Shader.SetGlobalVector("_BwmHorizon", new Vector4(0f, 0f, 0f, 0f)); } catch (Exception) { }
            }
        }

        // x: the strength; y: the tangent a full texel stands for; z: half the edge's width; w: the metres a full texel of height stands for (0: none kept)
        static void Give()
        {
            if (idHorizon == 0) idHorizon = Shader.PropertyToID("_BwmHorizon");
            float strength = Strength < 0f ? 0f : Strength > 1f ? 1f : Strength;
            float soft = Soft < 0.002f ? 0.002f : Soft;
            Shader.SetGlobalVector(idHorizon, new Vector4(strength, MaxTan, soft, heights ? mapTop : 0f));
            shownStrength = Strength; shownSoft = Soft;
            State = (strength > 0f ? "on, strength " + strength.ToString("0.##") : "off") + ", edge " + soft.ToString("0.###") + (heights ? "" : ", no heights") + "; worked out in " + WorkMs.ToString("0") + " ms";
        }

        // On a worker: plain arrays and arithmetic only. Tile k (column k % 8, row k / 8) is bearing (k + 0.5) / 32 of a
        // turn, counted from +x towards +z (the shader's atan2(z, x)).
        static void Work(ushort[] land, int w, int d, float size, float top, float from, float to)
        {
            try
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                int aw = w * Across;
                var a = new byte[aw * d * Down * 2];
                float inv = 1f / size, toByte = 255f / Math.Max(1f, top);
                for (int k = 0; k < Bearings; k++)
                {
                    double angle = (k + 0.5) / Bearings * 2.0 * Math.PI;
                    float ax = (float)Math.Cos(angle) * inv, az = (float)Math.Sin(angle) * inv;
                    int column = k % Across, row = k / Across;
                    for (int j = 0; j < d; j++)
                    {
                        int line = ((row * d + j) * aw + column * w) * 2;
                        for (int i = 0; i < w; i++)
                        {
                            float h0 = land[j * w + i] * 0.1f, best = 0f;
                            for (float run = from; run < to; run += run < 600f ? 12f : 24f)
                            {
                                if (top - h0 < best * run) break;                                    // nothing ahead is high enough
                                float fx = i + ax * run, fz = j + az * run;
                                if (fx < 0f || fz < 0f || fx >= w - 1 || fz >= d - 1) break;         // out over the sea
                                int ix = (int)fx, iz = (int)fz, c = iz * w + ix;
                                float tx = fx - ix, tz = fz - iz;
                                float e = ((land[c] * (1f - tx) + land[c + 1] * tx) * (1f - tz) + (land[c + w] * (1f - tx) + land[c + w + 1] * tx) * tz) * 0.1f;
                                float t = (e - h0) / run;
                                if (t > best) best = t;
                            }
                            int v = (int)(best / MaxTan * 255f + 0.5f), g = (int)(h0 * toByte + 0.5f);
                            a[line + i * 2] = (byte)(v > 255 ? 255 : v);
                            a[line + i * 2 + 1] = (byte)(g > 255 ? 255 : g);
                        }
                    }
                }
                WorkMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                atlas = a;
                stage = 2;
            }
            catch (Exception e) { problem = e.GetType().Name + ": " + e.Message; State = "failed on its worker: " + problem; stage = -1; }
        }
    }
}
