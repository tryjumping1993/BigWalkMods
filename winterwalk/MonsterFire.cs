// Winter Walk: fire (the monster's breath, the ground it burns, the trees it sets alight), as SnowSpray draws snow:
// every flame, puff of smoke and ember is a particle this PC simulates itself (plain arrays) and draws instanced with the
// Dinosaurs pack's "Monster Fire" quad (BWM/Fire: the matrix is the particle, its first column's direction the heat).
// DinoDriver.Monster.cs says where the breath goes; the burning trees are Dresser's (Dresser.Fire.cs). All of it is this
// PC's own picture: what burns is the same everywhere (the host's orders), each flame is not.
//
// Tests: get?path=WinterWalk.MonsterFire.State ; set ...Amount=2 ; set ...TestBurnHere=true (a fire where this player
// stands, 60 m ahead: trees alight, snow scorched, on this PC alone).
using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace WinterWalk
{
    public static class MonsterFire
    {
        public static float Amount = 1f;
        public static bool Off;
        public static string State = "not started";
        public static int Made;
        public static float SeeFar = 700f;      // no fire is simulated further from the camera than this

        const int Max = 7000, Batch = 1023;
        const byte Jet = 0, Flame = 1, Smoke = 2, Ember = 3;
        static readonly float[] px = new float[Max], py = new float[Max], pz = new float[Max], vx = new float[Max], vy = new float[Max], vz = new float[Max];
        static readonly float[] age = new float[Max], life = new float[Max], s0 = new float[Max], s1 = new float[Max], h0 = new float[Max], h1 = new float[Max], alpha = new float[Max];
        static readonly byte[] kind = new byte[Max];
        static int count;
        static readonly System.Random random = new System.Random();
        static float R() => (float)random.NextDouble();
        static float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        static int N(float rate, float dt) { float n = rate * dt * Amount * much; int whole = (int)n; return whole + (R() < n - whole ? 1 : 0); }

        static Mesh mesh; static Material material;
        static Il2CppStructArray<Matrix4x4>[] batches;
        static float cx, cy, cz, much = 1f, nextState; static bool haveCamera;
        static Light treeLight; static float treeLightUntil;

        internal static void Use(Mesh quad, Material fire) { mesh = quad; material = fire; }
        internal static bool Near(float x, float z, float within) { float dx = x - cx, dz = z - cz; return haveCamera && dx * dx + dz * dz < within * within; }

        static void Add(byte what, float x, float y, float z, float ux, float uy, float uz, float lifetime, float from, float to, float heatFrom, float heatTo, float a)
        {
            if (count >= Max) return;
            int k = count++;
            px[k] = x; py[k] = y; pz[k] = z; vx[k] = ux; vy[k] = uy; vz[k] = uz;
            age[k] = 0f; life[k] = lifetime; s0[k] = from; s1[k] = to; h0[k] = heatFrom; h1[k] = heatTo; alpha[k] = a; kind[k] = what;
            Made++;
        }

        // The breath: a jet from the mouth to where it strikes, widening and cooling as it goes
        internal static void Breath(Vector3 mouth, Vector3 target, float dt)
        {
            if (Off || !Near(mouth.x, mouth.z, SeeFar)) return;
            float dx = target.x - mouth.x, dy = target.y - mouth.y, dz = target.z - mouth.z;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (dist < 1f) return;
            dx /= dist; dy /= dist; dz /= dist;
            int n = N(260f, dt);
            for (int i = 0; i < n; i++)
            {
                float speed = R(48f, 66f), spread = 0.075f;
                float ux = dx + R(-spread, spread), uy = dy + R(-spread, spread), uz = dz + R(-spread, spread);
                float back = R() * dt * speed;      // (spread along this frame's length of jet)
                Add(Jet, mouth.x + ux * back, mouth.y + uy * back, mouth.z + uz * back, ux * speed, uy * speed, uz * speed,
                    dist / speed * R(0.92f, 1.12f), R(1.2f, 2.0f), 3.5f + dist * R(0.05f, 0.09f), 1f, R(0.42f, 0.6f), 0.85f);
            }
            n = N(26f, dt);
            for (int i = 0; i < n; i++)
            {
                float along = R(0.25f, 1f) * dist;
                Add(Smoke, mouth.x + dx * along + R(-2f, 2f), mouth.y + dy * along + R(1f, 4f), mouth.z + dz * along + R(-2f, 2f), dx * 6f, R(2f, 5f), dz * 6f, R(2.5f, 4.5f), R(2.5f, 4f), R(7f, 11f), 0f, 0f, R(0.25f, 0.4f));
            }
        }

        // The mouth while it draws breath: flames licking round the jaws
        internal static void Kindle(Vector3 mouth, float dt, float strength)
        {
            if (Off || !Near(mouth.x, mouth.z, SeeFar)) return;
            int n = N(40f * strength, dt);
            for (int i = 0; i < n; i++)
                Add(Flame, mouth.x + R(-1.2f, 1.2f), mouth.y + R(-0.8f, 0.8f), mouth.z + R(-1.2f, 1.2f), R(-1.5f, 1.5f), R(1f, 4f), R(-1.5f, 1.5f), R(0.3f, 0.6f), R(0.8f, 1.6f), 0.4f, 1f, 0.3f, 0.8f);
        }

        // Where the breath strikes the ground: fire all over it, smoke going up, embers thrown out
        internal static void Ground(Vector3 at, float radius, float dt)
        {
            if (Off || !Near(at.x, at.z, SeeFar)) return;
            int n = N(110f, dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), r = radius * (float)Math.Sqrt(R());
                Add(Flame, at.x + (float)Math.Cos(a) * r, at.y + R(0f, 1.5f), at.z + (float)Math.Sin(a) * r, R(-2.5f, 2.5f), R(3f, 10f), R(-2.5f, 2.5f), R(0.55f, 1.3f), R(2f, 4.2f), R(0.8f, 1.6f), R(0.8f, 1f), 0.12f, 0.8f);
            }
            n = N(16f, dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), r = radius * R();
                Add(Smoke, at.x + (float)Math.Cos(a) * r, at.y + R(2f, 5f), at.z + (float)Math.Sin(a) * r, R(-1f, 1f), R(4f, 7f), R(-1f, 1f), R(3.5f, 6.5f), R(3f, 5f), R(9f, 15f), 0f, 0f, R(0.3f, 0.5f));
            }
            n = N(36f, dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), r = radius * R(), fling = R(3f, 12f);
                Add(Ember, at.x + (float)Math.Cos(a) * r, at.y + R(0.3f, 2f), at.z + (float)Math.Sin(a) * r, (float)Math.Cos(a) * fling, R(5f, 16f), (float)Math.Sin(a) * fling, R(1.2f, 2.8f), R(0.08f, 0.2f), 0.05f, 1f, 0.35f, 1f);
            }
        }

        // A tree alight (strength 1 at its fiercest, falling as it burns out)
        static void Tree(float x, float y, float z, float height, float radius, float dt, float strength)
        {
            int n = N((5f + height * 1.1f) * strength, dt);
            for (int i = 0; i < n; i++)
            {
                float up = R(0.1f, 1f), a = R(0f, 6.2832f), r = radius * (1.1f - up) * R(0.2f, 1f);      // (a crown is widest low down)
                float size = (0.5f + height * 0.11f) * R(0.7f, 1.3f);
                Add(Flame, x + (float)Math.Cos(a) * r, y + height * up, z + (float)Math.Sin(a) * r, R(-0.8f, 0.8f), R(1.5f, 4.5f), R(-0.8f, 0.8f), R(0.5f, 1.1f), size, size * 0.35f, R(0.75f, 1f), 0.1f, 0.75f);
            }
            n = N((0.5f + height * 0.06f) * (0.4f + strength), dt);
            for (int i = 0; i < n; i++)
                Add(Smoke, x + R(-1f, 1f) * radius * 0.5f, y + height * R(0.6f, 1.1f), z + R(-1f, 1f) * radius * 0.5f, R(-0.6f, 0.6f), R(2.5f, 5f), R(-0.6f, 0.6f), R(3f, 6f), 1f + height * 0.15f, 3f + height * 0.5f, 0f, 0f, R(0.25f, 0.45f));
            n = N(1.5f * strength, dt);
            for (int i = 0; i < n; i++)
                Add(Ember, x + R(-1f, 1f) * radius, y + height * R(0.3f, 1f), z + R(-1f, 1f) * radius, R(-3f, 3f), R(2f, 8f), R(-3f, 3f), R(1.5f, 3f), R(0.06f, 0.14f), 0.04f, 1f, 0.3f, 1f);
        }

        // Once a frame (DinoDriver): the trees alight throw their flames, every particle flies, and all are drawn
        internal static void Tick(Camera cam, double now, float dt)
        {
            haveCamera = cam != null;
            if (cam != null) { Vector3 c = cam.transform.position; cx = c.x; cy = c.y; cz = c.z; }
            int quality = Plugin.EffectsQuality != null ? Plugin.EffectsQuality.Value : 2;
            much = quality <= 1 ? 0.55f : quality >= 3 ? 1.4f : 1f;      // (never none: where the fire is matters to who stands there)
            if (Off || !haveCamera) { count = 0; State = Off ? "off" : "no camera"; return; }

            // the trees alight near the camera, and a light on the nearest
            int alight = 0; float nearest = 1e12f, lx = 0f, ly = 0f, lz = 0f, lh = 0f;
            var burns = Dresser.Burns;
            for (int i = 0; i < burns.Count; i++)
            {
                Dresser.Burn b = burns[i];
                if (b.flatten || now < b.from || now > b.flamesTo) continue;
                float dx = b.x - cx, dz = b.z - cz, d2 = dx * dx + dz * dz;
                if (d2 > 320f * 320f) continue;
                float done = (float)((now - b.from) / (b.flamesTo - b.from));
                float strength = done < 0.15f ? done / 0.15f : done > 0.6f ? (1f - done) / 0.4f : 1f;
                if (d2 > 150f * 150f && (i & 1) == 0) continue;      // (far off, every other tree's flames stand for both)
                Tree(b.x, b.y, b.z, now >= b.charAt ? b.height * 0.75f : b.height, b.radius, dt, Math.Max(0.15f, strength));
                alight++;
                if (d2 < nearest) { nearest = d2; lx = b.x; ly = b.y; lz = b.z; lh = b.height; }
            }
            try
            {
                if (alight > 0)
                {
                    if (treeLight == null)
                    {
                        var go = new GameObject("Winter Walk burning trees' light");
                        treeLight = go.AddComponent<Light>();
                        treeLight.type = LightType.Point; treeLight.shadows = LightShadows.None; treeLight.color = new Color(1f, 0.5f, 0.16f);
                    }
                    treeLight.transform.position = new Vector3(lx, ly + lh * 0.6f, lz);
                    treeLight.range = 22f + lh * 1.5f;
                    treeLight.intensity = 3.2f + 1.2f * (float)Math.Sin(now * 13.0) * (float)Math.Sin(now * 7.3);
                    treeLight.enabled = true;
                    treeLightUntil = Time.unscaledTime + 0.5f;
                }
                else if (treeLight != null && treeLight.enabled && Time.unscaledTime > treeLightUntil) treeLight.enabled = false;
            }
            catch (Exception) { }

            float wind = WeatherDriver.Blizzard * 5f;
            for (int k = count - 1; k >= 0; k--)
            {
                age[k] += dt;
                if (age[k] >= life[k])
                {
                    int last = --count;
                    px[k] = px[last]; py[k] = py[last]; pz[k] = pz[last]; vx[k] = vx[last]; vy[k] = vy[last]; vz[k] = vz[last];
                    age[k] = age[last]; life[k] = life[last]; s0[k] = s0[last]; s1[k] = s1[last]; h0[k] = h0[last]; h1[k] = h1[last]; alpha[k] = alpha[last]; kind[k] = kind[last];
                    continue;
                }
                switch (kind[k])
                {
                    case Jet: { float keep = (float)Math.Exp(-0.25f * dt); vx[k] *= keep; vy[k] = vy[k] * keep + 1.5f * dt; vz[k] *= keep; break; }
                    case Flame: { float keep = (float)Math.Exp(-1.2f * dt); vx[k] *= keep; vz[k] *= keep; vy[k] += 3.5f * dt; break; }
                    case Smoke: { float keep = (float)Math.Exp(-0.7f * dt); vx[k] = (vx[k] - wind) * keep + wind; vz[k] = (vz[k] + wind) * keep - wind; vy[k] += (4.5f - vy[k]) * Math.Min(1f, dt); break; }
                    default: { float keep = (float)Math.Exp(-0.6f * dt); vx[k] = vx[k] * keep + R(-6f, 6f) * dt; vz[k] = vz[k] * keep + R(-6f, 6f) * dt; vy[k] = vy[k] * keep - 3.5f * dt; break; }
                }
                px[k] += vx[k] * dt; py[k] += vy[k] * dt; pz[k] += vz[k] * dt;
            }
            if (count > 0 && mesh != null && material != null)
            {
                if (batches == null) { batches = new Il2CppStructArray<Matrix4x4>[(Max + Batch - 1) / Batch]; for (int b = 0; b < batches.Length; b++) batches[b] = new Il2CppStructArray<Matrix4x4>(Batch); }
                for (int b = 0, k = 0; k < count; b++)
                {
                    int n = 0;
                    Il2CppStructArray<Matrix4x4> array = batches[b];
                    for (; k < count && n < Batch; k++, n++)
                    {
                        float t = age[k] / life[k];
                        float width = s0[k] + (s1[k] - s0[k]) * t, heat = h0[k] + (h1[k] - h0[k]) * t;
                        float a = alpha[k] * Math.Min(1f, age[k] / 0.07f) * (kind[k] == Smoke ? (1f - t) * (float)Math.Sqrt(1f - t) : 1f - t * t);
                        heat = heat < 0f ? 0f : heat > 1f ? 1f : heat;
                        float ax = 0f, ay = width, az = 0f;
                        if (kind[k] == Ember) { ax = vx[k] * 0.04f; ay = vy[k] * 0.04f; az = vz[k] * 0.04f; if (ax * ax + ay * ay + az * az < width * width) { ax = 0f; ay = width; az = 0f; } }
                        var mtx = new Matrix4x4();
                        mtx.m00 = width * heat; mtx.m10 = width * (float)Math.Sqrt(1f - heat * heat);
                        mtx.m01 = ax; mtx.m11 = ay; mtx.m21 = az; mtx.m22 = Math.Max(a, 0.0001f);
                        mtx.m03 = px[k]; mtx.m13 = py[k]; mtx.m23 = pz[k]; mtx.m33 = 1f;
                        array[n] = mtx;
                    }
                    Graphics.DrawMeshInstanced(mesh, 0, material, array, n, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off, null);
                }
            }
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.5f;
            State = count + " particles (" + Made + " made), " + alight + " trees' flames drawn of " + Dresser.Burning + " alight" + (mesh == null ? "; no Monster Fire in the Dinosaurs pack" : "");
        }
    }
}
