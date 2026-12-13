// The mark key's flight recorder (2026-12-12; the user, of three F8 marks whose screenshots did not show what they had
// seen, circles of light that came and went while they moved: "the F8 logs should capture enough detail *before* and
// *after* the press to be able to capture details I'm describing even if the screenshot itself didn't capture the bug").
//
// While a walk runs, every Every (0.25 s) the screen is copied on the graphics card into a ring of small frames (Width
// pixels across) and a line is noted: the time, where the camera is and how it moves, and how much of each moving effect
// is about (the snowfall, the spray, the trees' lumps, the fire). Nothing is read back or written meanwhile: a copy and a
// shrink on the card, a fraction of a millisecond. When the mark key is pressed the recorder keeps going for After (5 s),
// then writes beside the log "<session>-mark<n>-flight.png": every small frame from Before (10 s) before the press to After
// after it, left to right and top to bottom, the frame of the press framed in red; and into the log the noted lines with
// each frame's time.
//
// At the press and again at its end it probes what is on the screen (OnScreen): the biggest particles in view of every
// particle system in the world and of Winter Walk's own drawn-by-hand effects (which have no renderer, so the mark's
// crosshair probe never names them), with their size on the screen in pixels, where on the screen and how far off; and
// every light in view within 150 m.
//
// Tests: set?path=WinterWalk.DiagDriver.TestMark&value=true (a mark without a keyboard); Flight.State; config
// [Debug] FlightRecorder.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace WinterWalk
{
    internal static class Flight
    {
        public static float Every = 0.25f, Before = 10f, After = 5f;
        public static int Width = 480;
        public static bool Off;
        public static string State = "not started";

        const int Slots = 68;      // (Before + After) / Every and a few over
        static RenderTexture full;
        static readonly RenderTexture[] ring = new RenderTexture[Slots];
        static readonly float[] ringAt = new float[Slots];
        static readonly string[] ringLine = new string[Slots];
        static int head, frames, w, h;
        static float next;
        static bool broken;
        static Vector3 lastCam; static float lastCamAt;
        static ParticleSystem snowfall, blizzard; static float nextFind;

        // a mark waiting for its After
        static int markN; static float markAt, markUntil;

        static float Now => Time.unscaledTime;
        static string F1(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        static string F2(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);

        // DiagDriver, each frame
        internal static void Tick(bool inWalk)
        {
            float now = Now;
            if (markN > 0 && now >= markUntil) Finish();
            if (Off || broken || !inWalk || !Diag.FlightRecorder.Value) return;
            if (now < next) return;
            next = now + Every;
            Sample(now);
        }

        static void Sample(float now)
        {
            int sw = Screen.width, sh = Screen.height;
            if (sw < 64 || sh < 64) return;
            try
            {
                if (full == null || full.width != sw || full.height != sh)
                {
                    Release();
                    w = Width; h = Math.Max(16, (int)Math.Round(Width * (double)sh / sw));
                    full = new RenderTexture(sw, sh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    full.Create();
                    for (int i = 0; i < Slots; i++) { ring[i] = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); ring[i].Create(); ringAt[i] = -1f; }
                    head = 0;
                }
                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                Graphics.Blit(full, ring[head]);
                ringAt[head] = now;
                ringLine[head] = Line(now);
                head = (head + 1) % Slots;
                frames++;
                State = "recording: " + frames + " frames of " + w + " x " + h + " every " + F2(Every) + " s";
            }
            catch (Exception e)
            {
                broken = true;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Diag.Warn("the mark key's flight recorder stopped: " + e.GetType().Name + ": " + e.Message);
            }
        }

        static void Release()
        {
            if (full != null) { full.Release(); UnityEngine.Object.Destroy(full); full = null; }
            for (int i = 0; i < Slots; i++) if (ring[i] != null) { ring[i].Release(); UnityEngine.Object.Destroy(ring[i]); ring[i] = null; }
        }

        // what is noted with each frame: the camera and the moving effects near it
        static string Line(float now)
        {
            var sb = new StringBuilder();
            Camera cam = Camera.main;
            if (cam != null)
            {
                Transform t = cam.transform;
                Vector3 p = t.position, f = t.forward;
                float speed = lastCamAt > 0f && now > lastCamAt ? Vector3.Distance(p, lastCam) / (now - lastCamAt) : 0f;
                lastCam = p; lastCamAt = now;
                sb.Append("camera ").Append(Diag.V(p)).Append(" yaw ").Append(((float)(Math.Atan2(f.x, f.z) * 180.0 / Math.PI)).ToString("0", CultureInfo.InvariantCulture))
                  .Append(" pitch ").Append(((float)(Math.Asin(Math.Max(-1f, Math.Min(1f, f.y))) * 180.0 / Math.PI)).ToString("0", CultureInfo.InvariantCulture))
                  .Append(", moving ").Append(F1(speed)).Append(" m/s");
            }
            if (now >= nextFind && (snowfall == null || blizzard == null))
            {
                nextFind = now + 5f;
                try
                {
                    Transform s = WalkRuntime.PackChild("Snowfall"); if (s != null) snowfall = s.GetComponent<ParticleSystem>();
                    Transform b = WalkRuntime.PackChild("Blizzard Snowfall"); if (b != null) blizzard = b.GetComponent<ParticleSystem>();
                }
                catch (Exception) { }
            }
            try
            {
                if (snowfall != null) sb.Append(" | snowfall ").Append(snowfall.gameObject.activeInHierarchy ? snowfall.particleCount + " flakes" : "off");
                if (blizzard != null && blizzard.gameObject.activeInHierarchy) sb.Append(", blizzard ").Append(blizzard.particleCount);
            }
            catch (Exception) { }
            if (cam != null)
            {
                Vector3 c = cam.transform.position;
                int spray = 0, fire = 0, lumps = 0;
                float r2 = 30f * 30f;
                try { SnowSpray.Each((x, y, z, s) => { float dx = x - c.x, dy = y - c.y, dz = z - c.z; if (dx * dx + dy * dy + dz * dz < r2) spray++; }); } catch (Exception) { }
                try { MonsterFire.Each((x, y, z, s) => { float dx = x - c.x, dy = y - c.y, dz = z - c.z; if (dx * dx + dy * dy + dz * dz < 150f * 150f) fire++; }); } catch (Exception) { }
                try { TreeSnow.EachLump((x, y, z, s) => { float dx = x - c.x, dy = y - c.y, dz = z - c.z; if (dx * dx + dy * dy + dz * dz < r2) lumps++; }); } catch (Exception) { }
                sb.Append(" | within 30 m: ").Append(spray).Append(" spray, ").Append(lumps).Append(" tree lumps; fire within 150 m ").Append(fire);
            }
            return sb.ToString();
        }

        // ---- the mark ----

        internal static void Mark(int n)
        {
            if (markN > 0) Finish();
            markN = n; markAt = Now; markUntil = Now + After;
            try { Diag.Write("[mark " + n + "] on the screen at the press:\n" + OnScreen()); }
            catch (Exception e) { Diag.Write("[mark " + n + "] the screen probe failed: " + e.GetType().Name + ": " + e.Message); }
            if (!Diag.FlightRecorder.Value || Off) Diag.Write("[mark " + n + "] no flight recording (config [Debug] FlightRecorder is off)");
            else if (broken) Diag.Write("[mark " + n + "] no flight recording: " + State);
            else Diag.Write("[mark " + n + "] the flight recording goes on " + F1(After) + " s more, then is written");
        }

        static void Finish()
        {
            int n = markN; markN = 0;
            try { Diag.Write("[mark " + n + "] on the screen " + F1(Now - markAt) + " s after the press:\n" + OnScreen()); }
            catch (Exception e) { Diag.Write("[mark " + n + "] the screen probe failed: " + e.GetType().Name + ": " + e.Message); }
            if (broken || frames == 0) return;
            // the frames of the window, oldest first
            var pick = new List<int>();
            for (int k = 0; k < Slots; k++)
            {
                int i = (head + k) % Slots;
                if (ring[i] == null || ringAt[i] < 0f) continue;
                if (ringAt[i] >= markAt - Before - 0.01f && ringAt[i] <= markAt + After + 0.3f) pick.Add(i);
            }
            if (pick.Count == 0) { Diag.Write("[mark " + n + "] no frames were recorded round the press"); return; }
            int pressed = 0;
            for (int k = 0; k < pick.Count; k++) if (ringAt[pick[k]] <= markAt) pressed = k;
            var lines = new StringBuilder("[mark " + n + "] the flight recording, frame by frame (time from the press):");
            for (int k = 0; k < pick.Count; k++)
            {
                int i = pick[k];
                lines.Append("\n  ").Append(k + 1).Append(k == pressed ? "*" : " ").Append(" ").Append((ringAt[i] - markAt).ToString("+0.00;-0.00", CultureInfo.InvariantCulture)).Append(" s  ").Append(ringLine[i]);
            }
            string file = null;
            try { file = Sheet(n, pick, pressed); }
            catch (Exception e) { lines.Append("\n  (the contact sheet failed: ").Append(e.GetType().Name).Append(": ").Append(e.Message).Append(')'); }
            if (file != null) lines.Append("\n  contact sheet (").Append(pick.Count).Append(" frames, left to right, top to bottom; the press framed in red): ").Append(file);
            Diag.Write(lines.ToString());
            Diag.HardFlush();
        }

        // the frames read back from the card into one picture
        static string Sheet(int n, List<int> pick, int pressed)
        {
            const int cols = 8, gap = 4;
            int rows = (pick.Count + cols - 1) / cols;
            int W = cols * w + (cols + 1) * gap, H = rows * h + (rows + 1) * gap;
            byte[] img = new byte[W * H * 3];
            for (int i = 0; i < img.Length; i++) img[i] = 24;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            RenderTexture was = RenderTexture.active;
            try
            {
                for (int k = 0; k < pick.Count; k++)
                {
                    RenderTexture.active = ring[pick[k]];
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                    Il2CppStructArray<byte> raw = tex.GetRawTextureData();
                    byte[] px = raw;
                    int ox = gap + (k % cols) * (w + gap), oy = gap + (k / cols) * (h + gap);
                    for (int y = 0; y < h; y++)
                    {
                        int src = y * w * 4, dst = ((oy + y) * W + ox) * 3;      // (the screen's copy comes top row first)
                        for (int x = 0; x < w; x++, src += 4, dst += 3) { img[dst] = px[src]; img[dst + 1] = px[src + 1]; img[dst + 2] = px[src + 2]; }
                    }
                    if (k == pressed)
                        for (int y = -3; y < h + 3; y++)
                            for (int x = -3; x < w + 3; x++)
                            {
                                if (x >= 0 && x < w && y >= 0 && y < h) continue;
                                int X = ox + x, Y = oy + y;
                                if (X < 0 || Y < 0 || X >= W || Y >= H) continue;
                                int d = (Y * W + X) * 3; img[d] = 230; img[d + 1] = 30; img[d + 2] = 30;
                            }
                }
            }
            finally { RenderTexture.active = was; UnityEngine.Object.Destroy(tex); }
            string file = System.IO.Path.Combine(Diag.Dir, System.IO.Path.GetFileNameWithoutExtension(Diag.FilePath) + "-mark" + n + "-flight.png");
            // (packed and written on a worker: well packed it takes a second or two)
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try { File.WriteAllBytes(file, Png(img, W, H)); }
                catch (Exception e) { Diag.Warn("the mark's contact sheet was not written: " + e.Message); }
            });
            return file;
        }

        // ---- what is on the screen ----

        struct Seen { public float px, sx, sy, dist; public string what; }

        internal static string OnScreen()
        {
            Camera cam = Camera.main;
            if (cam == null) return "  (no camera)";
            Matrix4x4 view = cam.worldToCameraMatrix, proj = cam.projectionMatrix;
            float sw = Screen.width, sh = Screen.height, scale = proj.m11 * sh * 0.5f;      // pixels across of one metre at one metre
            Vector3 eye = cam.transform.position;
            var seen = new List<Seen>();
            int counted = 0;
            void Consider(float x, float y, float z, float size, string what)
            {
                counted++;
                float vx = view.m00 * x + view.m01 * y + view.m02 * z + view.m03;
                float vy = view.m10 * x + view.m11 * y + view.m12 * z + view.m13;
                float vz = view.m20 * x + view.m21 * y + view.m22 * z + view.m23;
                float depth = -vz;
                if (depth < 0.05f) return;
                float cx = proj.m00 * vx / depth, cy = proj.m11 * vy / depth;      // -1..1 across the screen
                float r = size * 0.5f * scale / depth;                               // its radius in pixels
                if (cx < -1f - r * 2f / sw || cx > 1f + r * 2f / sw || cy < -1f - r * 2f / sh || cy > 1f + r * 2f / sh) return;
                float px = 2f * r;
                if (px < 6f) return;
                seen.Add(new Seen { px = px, sx = (cx + 1f) * 0.5f * sw, sy = (1f - cy) * 0.5f * sh, dist = (float)Math.Sqrt((x - eye.x) * (x - eye.x) + (y - eye.y) * (y - eye.y) + (z - eye.z) * (z - eye.z)), what = what });
            }
            var sb = new StringBuilder();
            // every particle system with live particles
            int systems = 0;
            var buffer = new Il2CppStructArray<ParticleSystem.Particle>(1024);
            foreach (ParticleSystem ps in UnityEngine.Object.FindObjectsOfType<ParticleSystem>())
            {
                if (ps == null) continue;
                int alive = ps.particleCount;
                if (alive == 0) continue;
                ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
                if (pr == null || !pr.enabled) continue;
                systems++;
                if (buffer.Length < alive) buffer = new Il2CppStructArray<ParticleSystem.Particle>(Math.Min(alive, 20000));
                int got = ps.GetParticles(buffer, buffer.Length);
                bool local = ps.main.simulationSpace == ParticleSystemSimulationSpace.Local;
                Transform t = ps.transform;
                string name = DiagDriver.Path(t) + " (" + Shader(pr) + ")";
                float scaleT = local ? t.lossyScale.x : 1f;
                for (int i = 0; i < got; i++)
                {
                    ParticleSystem.Particle p = buffer[i];
                    Vector3 at = local ? t.TransformPoint(p.position) : p.position;
                    Consider(at.x, at.y, at.z, p.m_StartSize.x * scaleT, name);
                }
            }
            try { SnowSpray.Each((x, y, z, s) => Consider(x, y, z, s, "Winter Walk's snow spray")); } catch (Exception) { }
            try { MonsterFire.Each((x, y, z, s) => Consider(x, y, z, s, "Winter Walk's fire")); } catch (Exception) { }
            try { TreeSnow.EachLump((x, y, z, s) => Consider(x, y, z, s, "Winter Walk's lumps of snow off the trees")); } catch (Exception) { }
            seen.Sort((a, b) => b.px.CompareTo(a.px));
            sb.Append("  particles: ").Append(counted).Append(" in ").Append(systems).Append(" systems and Winter Walk's own; ").Append(seen.Count).Append(" in view 6 px or more across");
            for (int i = 0; i < seen.Count && i < 15; i++)
                sb.Append("\n    ").Append(seen[i].px.ToString("0", CultureInfo.InvariantCulture)).Append(" px at screen (").Append(seen[i].sx.ToString("0", CultureInfo.InvariantCulture)).Append(", ").Append(seen[i].sy.ToString("0", CultureInfo.InvariantCulture))
                  .Append(") ").Append(F1(seen[i].dist)).Append(" m off: ").Append(seen[i].what);
            // the lights in view
            var lights = new List<KeyValuePair<float, string>>();
            foreach (Light l in UnityEngine.Object.FindObjectsOfType<Light>())
            {
                if (l == null || !l.isActiveAndEnabled || l.intensity <= 0f) continue;
                if (l.type == LightType.Directional) { lights.Add(new KeyValuePair<float, string>(-1f, "directional " + l.name + " intensity " + F2(l.intensity))); continue; }
                Vector3 p = l.transform.position;
                float d = Vector3.Distance(p, eye);
                if (d > 150f) continue;
                Vector3 v = cam.WorldToViewportPoint(p);
                if (v.z <= 0f || v.x < -0.1f || v.x > 1.1f || v.y < -0.1f || v.y > 1.1f) continue;
                lights.Add(new KeyValuePair<float, string>(d, F1(d) + " m off at screen (" + (v.x * sw).ToString("0", CultureInfo.InvariantCulture) + ", " + ((1f - v.y) * sh).ToString("0", CultureInfo.InvariantCulture) + ") " + l.type + " intensity " + F2(l.intensity) + " range " + F1(l.range) + "  " + DiagDriver.Path(l.transform)));
            }
            lights.Sort((a, b) => a.Key.CompareTo(b.Key));
            sb.Append("\n  lights in view within 150 m (").Append(lights.Count).Append("):");
            for (int i = 0; i < lights.Count && i < 12; i++) sb.Append("\n    ").Append(lights[i].Value);
            return sb.ToString();
        }

        static string Shader(Renderer r)
        {
            try { Material m = r.sharedMaterial; return m != null ? m.name + ", " + (m.shader != null ? m.shader.name : "?") : "no material"; }
            catch (Exception) { return "?"; }
        }

        // ---- a PNG, written here (the game's own encoder may not be in it) ----

        static byte[] Png(byte[] rgb, int W, int H)
        {
            using var raw = new MemoryStream();
            using (var z = new ZLibStream(raw, System.IO.Compression.CompressionLevel.Optimal, true))
            {
                byte[] row = new byte[W * 3 + 1];
                for (int y = 0; y < H; y++)
                {
                    row[0] = 0;
                    Buffer.BlockCopy(rgb, y * W * 3, row, 1, W * 3);
                    z.Write(row, 0, row.Length);
                }
            }
            using var o = new MemoryStream();
            o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            byte[] ihdr = new byte[13];
            Big(ihdr, 0, W); Big(ihdr, 4, H); ihdr[8] = 8; ihdr[9] = 2; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
            Chunk(o, "IHDR", ihdr);
            Chunk(o, "IDAT", raw.ToArray());
            Chunk(o, "IEND", new byte[0]);
            return o.ToArray();
        }

        static void Big(byte[] b, int at, int v) { b[at] = (byte)(v >> 24); b[at + 1] = (byte)(v >> 16); b[at + 2] = (byte)(v >> 8); b[at + 3] = (byte)v; }

        static uint[] crcTable;
        static void Chunk(Stream o, string type, byte[] data)
        {
            if (crcTable == null)
            {
                crcTable = new uint[256];
                for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; crcTable[n] = c; }
            }
            byte[] len = new byte[4]; Big(len, 0, data.Length);
            o.Write(len, 0, 4);
            byte[] t = Encoding.ASCII.GetBytes(type);
            o.Write(t, 0, 4);
            o.Write(data, 0, data.Length);
            uint crc = 0xFFFFFFFFu;
            foreach (byte b in t) crc = crcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
            foreach (byte b in data) crc = crcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
            crc ^= 0xFFFFFFFFu;
            byte[] c4 = new byte[4]; Big(c4, 0, (int)crc);
            o.Write(c4, 0, 4);
        }
    }
}
