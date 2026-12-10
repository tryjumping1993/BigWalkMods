// Ready-made things for puzzle definitions: shapes built in code, and the winter edition's decorations.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bwm
{
    public static class Kit
    {
        // The Christmas palette for bulbs: red, green, gold, blue, warm white
        public static readonly Color[] BulbColors =
        {
            new Color(1f, 0.16f, 0.12f), new Color(0.15f, 0.9f, 0.25f), new Color(1f, 0.72f, 0.15f),
            new Color(0.2f, 0.45f, 1f), new Color(1f, 0.93f, 0.8f),
        };

        static readonly Color WireColor = new Color(0.05f, 0.16f, 0.08f);
        static readonly Color PostColor = new Color(0.36f, 0.25f, 0.17f);

        // ---- meshes ----

        // Loose snow drawn by the ground's own shader (BWM/Snow: snowballs, snow blocks). That shader reads a vertex's
        // colour as the state of the ground (red: fresh snow, green: bare ground, blue: sand, alpha: the land's form)
        // and a mesh with no colours as white, which is bare, sandy ground with rock on every steep face: Snowman's
        // balls were dark boulders with white caps. This colour says fresh snow lying in a hollow, where the shader
        // lays snow down steep faces too.
        public static readonly Color LooseSnow = new Color(1f, 0f, 0f, 0.25f);

        public static Mesh AsLooseSnow(Mesh mesh)
        {
            var colours = new Color[mesh.vertexCount];
            for (int k = 0; k < colours.Length; k++) colours[k] = LooseSnow;
            mesh.colors = colours;
            return mesh;
        }

        // A ball: a sphere of latitude rings, optionally lumpy (0 = perfect, 0.15 = hand-rolled snowball)
        public static Mesh Ball(float radius, int rings = 10, int segments = 14, float lumpy = 0f, int seed = 1)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= segments; s++)
                {
                    float v = (float)r / rings, u = (float)s / segments;
                    float lat = Mathf.PI * (v - 0.5f), lon = 2f * Mathf.PI * u;
                    var dir = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    // lumps from noise on the direction, wrapped so the seam matches
                    float n = Mathf.PerlinNoise(dir.x * 2.3f + seed * 7.1f + 10f, dir.y * 2.3f + dir.z * 2.3f + seed * 3.3f + 10f) - 0.5f;
                    verts.Add(dir * radius * (1f + lumpy * 2f * n));
                    uvs.Add(new Vector2(u, v));
                }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    int a = r * (segments + 1) + s, b = a + segments + 1;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A snow drift: a soft uneven mound sitting on the ground (origin at the centre of its base)
        public static Mesh Mound(float radius, float height, int seed = 1, int rings = 8, int segments = 20)
        {
            var verts = new List<Vector3> { new Vector3(0f, height, 0f) };
            var tris = new List<int>();
            for (int r = 1; r <= rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    float t = (float)r / rings, a = 2f * Mathf.PI * s / segments;
                    float wobble = 1f + 0.25f * (Mathf.PerlinNoise(Mathf.Cos(a) * 1.3f + seed * 5.7f + 20f, Mathf.Sin(a) * 1.3f + seed * 2.9f + 20f) - 0.5f);
                    float rad = radius * t * wobble;
                    float y = height * Mathf.Cos(t * Mathf.PI * 0.5f) * Mathf.Cos(t * Mathf.PI * 0.5f) - (r == rings ? 0.15f : 0f);
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad));
                }
            for (int s = 0; s < segments; s++)
            {
                tris.Add(0); tris.Add(1 + (s + 1) % segments); tris.Add(1 + s);
            }
            for (int r = 1; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    int a = 1 + (r - 1) * segments + s, b = 1 + (r - 1) * segments + (s + 1) % segments;
                    int c = a + segments, d = b + segments;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---- scenery ----

        // A snow-laden pine added to a mesh being built: a trunk and four drooping tiers. Flat-shaded, so each
        // face takes snow by how much it faces up (the Snowy shader does that).
        public static void AddPine(MeshBuilder mb, Vector3 foot, float height, int seed)
        {
            var random = new System.Random(seed * 2654435 + 11);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            float yaw = R(0f, Mathf.PI * 2f);
            var bark = new Color(R(0.24f, 0.30f), R(0.16f, 0.20f), R(0.10f, 0.13f));
            var needles = new Color(R(0.07f, 0.11f), R(0.24f, 0.33f), R(0.14f, 0.20f));
            var under = needles * 0.6f; under.a = 1f;

            const int sides = 6;
            float trunkR = height * 0.035f, trunkH = height * 0.32f;
            for (int s = 0; s < sides; s++)
            {
                float a0 = yaw + 2f * Mathf.PI * s / sides, a1 = yaw + 2f * Mathf.PI * (s + 1) / sides;
                Vector3 p0 = foot + new Vector3(Mathf.Cos(a0) * trunkR, -0.3f, Mathf.Sin(a0) * trunkR), p1 = foot + new Vector3(Mathf.Cos(a1) * trunkR, -0.3f, Mathf.Sin(a1) * trunkR);
                Vector3 up = Vector3.up * (trunkH + 0.3f);
                mb.Quad(p0, p1, p1 + up, p0 + up, bark);
            }

            const int tiers = 4, segments = 9;
            for (int k = 0; k < tiers; k++)
            {
                float baseY = height * (0.16f + 0.19f * k);
                float tierH = height * (0.36f - 0.02f * k);
                float radius = height * 0.27f * (1f - 0.21f * k) * R(0.92f, 1.08f);
                Vector3 apex = foot + new Vector3(R(-0.04f, 0.04f) * height * 0.1f, baseY + tierH, R(-0.04f, 0.04f) * height * 0.1f);
                Vector3 centre = foot + Vector3.up * (baseY + tierH * 0.12f);
                var ring = new Vector3[segments];
                for (int s = 0; s < segments; s++)
                {
                    float a = yaw + k * 0.7f + 2f * Mathf.PI * s / segments;
                    float r = radius * R(0.86f, 1.12f);
                    ring[s] = foot + new Vector3(Mathf.Cos(a) * r, baseY - R(0f, 0.12f) * tierH, Mathf.Sin(a) * r);
                }
                for (int s = 0; s < segments; s++)
                {
                    Vector3 a = ring[s], b2 = ring[(s + 1) % segments];
                    mb.Tri(apex, b2, a, needles);          // the bough's upper face
                    mb.Tri(centre, a, b2, under);          // its underside
                }
            }
        }

        // A boulder added to a mesh being built: a lumpy, squashed, flat-shaded ball, half sunk in the ground
        public static void AddRock(MeshBuilder mb, Vector3 foot, Vector3 size, int seed)
        {
            var random = new System.Random(seed * 40503 + 7);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            float grey = R(0.34f, 0.46f);
            var colour = new Color(grey, grey * 1.02f, grey * 1.08f);
            float yaw = R(0f, 360f);
            Quaternion turn = Quaternion.Euler(R(-12f, 12f), yaw, R(-12f, 12f));
            const int rings = 5, segments = 8;
            var points = new Vector3[(rings + 1) * segments];
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    float lat = Mathf.PI * ((float)r / rings - 0.5f), lon = 2f * Mathf.PI * s / segments;
                    var dir = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    float lump = (r == 0 || r == rings) ? 1f : R(0.78f, 1.15f);
                    points[r * segments + s] = foot + Vector3.up * size.y * 0.25f + turn * Vector3.Scale(dir * lump, size * 0.5f);
                }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    Vector3 a = points[r * segments + s], b2 = points[r * segments + (s + 1) % segments];
                    Vector3 c = points[(r + 1) * segments + s], d = points[(r + 1) * segments + (s + 1) % segments];
                    mb.Tri(a, c, b2, colour);
                    mb.Tri(b2, c, d, colour);
                }
        }

        // A block of crag added to a mesh being built: a squat prism with flat, faceted faces (a bevel round its top,
        // the top tilted a little), its front ('facing', on the level) a near-vertical face. Grey, a shade of its own on
        // each face; drawn with BWM/Snowy, snow lies on its top and ledges and the faces stay bare.
        // 'ground': instead of its own greys, every corner carries this colour, for a block drawn with the island's
        // ground material (BWM/Snow), which then gives its steep faces the cliffs' own rock and its top lying snow.
        public static void AddCragBlock(MeshBuilder mb, Vector3 foot, Vector3 size, Vector2 facing, int seed, Color? ground = null)
        {
            var random = new System.Random(seed * 92821 + 5);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            var fwd = new Vector3(facing.x, 0f, facing.y).normalized;
            var right = new Vector3(fwd.z, 0f, -fwd.x);
            float grey = R(0.2f, 0.28f);      // dark: the cliff rock's own grey (lighter read as sugar cubes)
            Color Face() { if (ground.HasValue) return ground.Value; float g = grey * R(0.82f, 1.15f); return new Color(g * 1.02f, g, g * 1.03f); }
            float hx = size.x * 0.5f, hz = size.z * 0.5f, h = size.y;
            // the base corners, and the top corners drawn in (more at the back, so the front is the steep face)
            var low = new Vector3[4];
            var high = new Vector3[4];
            Vector2[] c = { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
            float tilt = R(-0.12f, 0.08f) * h;
            for (int k = 0; k < 4; k++)
            {
                float jx = R(0.85f, 1.15f), jz = R(0.85f, 1.15f);
                low[k] = foot + right * (c[k].x * hx * jx) + fwd * (c[k].y * hz * jz);
                float inset = c[k].y > 0 ? R(0.85f, 0.97f) : R(0.55f, 0.8f);      // c.y > 0 is the front
                high[k] = foot + right * (c[k].x * hx * jx * R(0.7f, 0.92f)) + fwd * (c[k].y * hz * jz * inset) + Vector3.up * (h * R(0.85f, 1.1f) + c[k].y * tilt);
            }
            // a bevel: each top edge cut back, so the block has more than six faces
            var bevel = new Vector3[4];
            Vector3 topMid = (high[0] + high[1] + high[2] + high[3]) * 0.25f;
            for (int k = 0; k < 4; k++) bevel[k] = Vector3.Lerp(high[k], topMid, R(0.18f, 0.32f)) + Vector3.up * R(0.05f, 0.18f) * h;
            for (int k = 0; k < 4; k++)
            {
                int n = (k + 1) % 4;
                Color f = Face();
                mb.Tri(low[k], high[k], low[n], f); mb.Tri(low[n], high[k], high[n], f);
                Color b2 = Face();
                mb.Tri(high[k], bevel[k], high[n], b2); mb.Tri(high[n], bevel[k], bevel[n], b2);
            }
            Color top = Face();
            mb.Tri(bevel[0], bevel[3], bevel[2], top); mb.Tri(bevel[0], bevel[2], bevel[1], top);
        }

        // A glowing box for windows and lantern lights (into a mesh drawn with BWM/FairyLight: uv.x 1 = lit, uv.y = phase)
        public static void AddGlow(MeshBuilder mb, Vector3 centre, Vector3 size, float yaw, Color color, float phase)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 h = size * 0.5f;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++) p[i] = centre + turn * new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            var uv = new Vector2(1f, phase);
            int[][] faces = { new[] { 0, 2, 3, 1 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 5, 4 }, new[] { 2, 6, 7, 3 }, new[] { 0, 4, 6, 2 }, new[] { 1, 3, 7, 5 } };
            foreach (int[] f in faces) mb.QuadUV(p[f[0]], p[f[1]], p[f[2]], p[f[3]], uv, uv, uv, uv, color, color, color, color);
        }

        // A solid part of a cabin, for whoever builds it to make a collider of: a box (middle, size, turn), as 'foot' is given
        public struct CabinBox { public Vector3 centre, size; public Quaternion turn; }
        // What a cabin has inside, for whoever builds it: its solid parts, where to sit (point on the seat's top, yaw)
        // and where its lamp hangs
        public sealed class CabinInside
        {
            public readonly List<CabinBox> boxes = new List<CabinBox>();
            public readonly List<(Vector3 at, float yaw)> seats = new List<(Vector3, float)>();
            public Vector3 lamp, fire;
            public readonly List<Vector3> more = new List<Vector3>();      // a big house's other lamps
        }

        // A log cabin that can be walked into (the user, 2026-11-28: "all of the houses around the winter isle can be
        // entered and they feature cozy christmas decorations and a few pieces of furniture one might expect to find in a
        // cabin"): stone footing, log walls 0.22 m thick with an open doorway and a ramp up to it, a plank floor, a steep
        // gable roof that takes snow, a stone fireplace and chimney, warm lit windows (into 'glow', both faces of the
        // wall), and inside a bed, a table with two stools, an armchair by the fire, a rug, a shelf, a Christmas tree
        // with presents, stockings on the mantel, garlands and a string of lights on the tie beams. 'foot' is the middle
        // of its floor at ground level (the floor is 0.3 m above it); size is width (x) by depth (z); it faces +z by
        // yaw. Until that day a cabin was a solid block with a door painted on. Everything under the roof is Kit.Dry:
        // no snow indoors. Returns what the builder needs to make it solid (Kit.FitCabin).
        public static CabinInside AddCabin(MeshBuilder mb, MeshBuilder glow, Vector3 foot, Vector2 size, float yaw, int seed)
        {
            var inside = new CabinInside();
            var random = new System.Random(seed * 131 + 7);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 P(float x, float y, float z) => foot + turn * new Vector3(x, y, z);
            var logs = new Color(R(0.32f, 0.42f), R(0.21f, 0.27f), R(0.12f, 0.16f));
            var stone = new Color(0.45f, 0.46f, 0.48f);
            var roofColour = random.NextDouble() < 0.5 ? new Color(0.45f, 0.12f, 0.1f) : new Color(0.2f, 0.27f, 0.2f);
            float w = size.x, d = size.y, wallH = 2.6f, ridge = wallH + w * 0.55f;
            const float T = 0.22f, FloorY = 0.3f, DoorHalf = 0.6f, DoorTop = 2.3f;
            float doorX = -w * 0.18f;
            // a box in the cabin's own frame (x, y of its foot, z), drawn, and solid if asked
            void Box(float x, float y, float z, float sx, float sy, float sz, Color c, bool solid = false, float spin = 0f)
            {
                AddBox(mb, P(x, y, z), new Vector3(sx, sy, sz), c, yaw + spin);
                if (solid) inside.boxes.Add(new CabinBox { centre = P(x, y + sy / 2f, z), size = new Vector3(sx, sy, sz), turn = Quaternion.Euler(0f, yaw + spin, 0f) });
            }
            void Solid(float x, float y, float z, float sx, float sy, float sz)
                => inside.boxes.Add(new CabinBox { centre = P(x, y + sy / 2f, z), size = new Vector3(sx, sy, sz), turn = turn });
            AddBox(mb, foot + Vector3.down * 2f, new Vector3(w + 0.4f, 2.3f - 0.02f, d + 0.4f), stone, yaw);        // footing, sunk into the slope
            Solid(0f, -2f, 0f, w + 0.4f, 2.28f, d + 0.4f);
            var planks = Dry(new Color(0.46f, 0.33f, 0.2f));
            Box(0f, FloorY - 0.04f, 0f, w - 0.02f, 0.04f, d - 0.02f, planks);                                    // the floor
            for (int k = 1; k < Mathf.RoundToInt(w / 0.5f); k++)                                                 // its boards' joints
                Box(-w / 2f + k * (w / Mathf.RoundToInt(w / 0.5f)), FloorY, 0f, 0.02f, 0.004f, d - 2f * T, planks * 0.7f);
            // log walls in courses, alternating shade; the front wall leaves the doorway open
            float course = (wallH - FloorY) / 8f;
            for (int c = 0; c < 8; c++)
            {
                float y0 = FloorY + c * course;
                var shade = Dry(logs * (c % 2 == 0 ? 1f : 0.86f));
                Box(0f, y0, -d / 2f + T / 2f, w, course, T, shade);                                                // back
                Box(-w / 2f + T / 2f, y0, 0f, T, course, d - 2f * T, shade);                                       // left
                Box(w / 2f - T / 2f, y0, 0f, T, course, d - 2f * T, shade);                                        // right
                if (y0 + course * 0.5f > DoorTop) Box(0f, y0, d / 2f - T / 2f, w, course, T, shade);               // front, over the door
                else
                {
                    float l0 = -w / 2f, l1 = doorX - DoorHalf, r0 = doorX + DoorHalf, r1 = w / 2f;
                    Box((l0 + l1) / 2f, y0, d / 2f - T / 2f, l1 - l0, course, T, shade);
                    Box((r0 + r1) / 2f, y0, d / 2f - T / 2f, r1 - r0, course, T, shade);
                }
            }
            float lintel = FloorY + 7f * course;
            Solid(0f, FloorY, -d / 2f + T / 2f, w, wallH - FloorY, T);
            Solid(-w / 2f + T / 2f, FloorY, 0f, T, wallH - FloorY, d);
            Solid(w / 2f - T / 2f, FloorY, 0f, T, wallH - FloorY, d);
            Solid((-w / 2f + doorX - DoorHalf) / 2f, FloorY, d / 2f - T / 2f, doorX - DoorHalf + w / 2f, wallH - FloorY, T);
            Solid((doorX + DoorHalf + w / 2f) / 2f, FloorY, d / 2f - T / 2f, w / 2f - doorX - DoorHalf, wallH - FloorY, T);
            Solid(doorX, lintel, d / 2f - T / 2f, 2f * DoorHalf, wallH - lintel, T);
            // the door's frame, and the door standing open against the wall inside
            var frame = Dry(logs * 0.6f);
            Box(doorX - DoorHalf - 0.04f, FloorY, d / 2f - T / 2f, 0.08f, lintel - FloorY, T + 0.06f, frame);
            Box(doorX + DoorHalf + 0.04f, FloorY, d / 2f - T / 2f, 0.08f, lintel - FloorY, T + 0.06f, frame);
            Box(doorX - DoorHalf - 0.5f, FloorY, d / 2f - T - 0.06f, 1.1f, lintel - FloorY - 0.05f, 0.06f, frame);
            // a ramp of boards up to the doorway (the floor is a step above the ground, and the ground may fall away)
            {
                const float Run = 2.8f, Rise = 0.7f;
                Vector3 a = P(doorX - 0.75f, FloorY, d / 2f), bb = P(doorX + 0.75f, FloorY, d / 2f), c2 = P(doorX + 0.75f, FloorY - Rise, d / 2f + Run), d2 = P(doorX - 0.75f, FloorY - Rise, d / 2f + Run);
                mb.Quad(a, d2, c2, bb, planks * 0.9f);
                mb.Quad(a + Vector3.down * 0.08f, bb + Vector3.down * 0.08f, c2 + Vector3.down * 0.08f, d2 + Vector3.down * 0.08f, planks * 0.6f);
                float len = Mathf.Sqrt(Run * Run + Rise * Rise);
                inside.boxes.Add(new CabinBox { centre = P(doorX, FloorY - Rise / 2f - 0.05f, d / 2f + Run / 2f), size = new Vector3(1.5f, 0.1f, len), turn = turn * Quaternion.Euler(Mathf.Atan2(Rise, Run) * Mathf.Rad2Deg, 0f, 0f) });
            }
            // gables, seen from outside and from inside
            mb.Tri(P(-w / 2f, wallH, d / 2f), P(w / 2f, wallH, d / 2f), P(0f, ridge, d / 2f), logs);
            mb.Tri(P(w / 2f, wallH, -d / 2f), P(-w / 2f, wallH, -d / 2f), P(0f, ridge, -d / 2f), logs);
            mb.Tri(P(w / 2f, wallH, d / 2f - T), P(-w / 2f, wallH, d / 2f - T), P(0f, ridge, d / 2f - T), Dry(logs * 0.9f));
            mb.Tri(P(-w / 2f, wallH, -d / 2f + T), P(w / 2f, wallH, -d / 2f + T), P(0f, ridge, -d / 2f + T), Dry(logs * 0.9f));
            foreach (int sg in new[] { -1, 1 })
            {
                Solid(0f, wallH, sg * (d / 2f - T / 2f), w * 0.72f, (ridge - wallH) * 0.5f, T);
                Solid(0f, wallH + (ridge - wallH) * 0.5f, sg * (d / 2f - T / 2f), w * 0.34f, (ridge - wallH) * 0.5f, T);
            }
            // roof: two slabs overhanging the walls (their undersides are the ceiling)
            float o = 0.5f;
            Vector3 eaveL = P(-w / 2f - o, wallH - o * 0.9f, 0f), eaveR = P(w / 2f + o, wallH - o * 0.9f, 0f), top = P(0f, ridge + 0.15f, 0f);
            Vector3 along = turn * Vector3.forward * (d / 2f + o);
            Vector3 thick = Vector3.up * 0.18f;
            mb.Quad(eaveL - along, top - along, top + along, eaveL + along, roofColour);
            mb.Quad(top - along, eaveR - along, eaveR + along, top + along, roofColour);
            mb.Quad(eaveL + along - thick, top + along - thick, top - along - thick, eaveL - along - thick, Dry(logs * 0.75f));
            mb.Quad(top + along - thick, eaveR + along - thick, eaveR - along - thick, top - along - thick, Dry(logs * 0.75f));
            {
                float run = w / 2f + o, rise = ridge + 0.15f - (wallH - o * 0.9f), len = Mathf.Sqrt(run * run + rise * rise), tilt = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
                foreach (int sg in new[] { -1, 1 })
                    inside.boxes.Add(new CabinBox { centre = P(sg * run / 2f, wallH - o * 0.9f + rise / 2f - 0.09f, 0f), size = new Vector3(len, 0.18f, d + 2f * o), turn = turn * Quaternion.Euler(0f, 0f, -sg * tilt) });
            }
            // tie beams across at the walls' top, a string of coloured lights along each
            var beam = Dry(logs * 0.7f);
            Color[] bulbs = { new Color(1f, 0.25f, 0.2f), new Color(0.3f, 1f, 0.4f), new Color(1f, 0.8f, 0.3f), new Color(0.4f, 0.6f, 1f) };
            int beams = Mathf.Max(2, Mathf.RoundToInt(d / 3f));
            for (int k = 0; k < beams; k++)
            {
                float z = -d / 2f + (k + 0.5f) * d / beams;
                Box(0f, wallH - 0.16f, z, w - 2f * T, 0.16f, 0.16f, beam);
                for (int j = 0; j < Mathf.RoundToInt((w - 1f) / 0.45f); j++)
                    AddGlow(glow, P(-w / 2f + 0.6f + j * 0.45f, wallH - 0.22f, z + 0.1f), new Vector3(0.07f, 0.09f, 0.07f), yaw, bulbs[(j + k) % 4], (j * 0.37f + k * 0.21f) % 1f);
            }
            inside.lamp = P(0f, wallH - 0.5f, 0f);
            // windows: warm panes on both faces of the wall, a dark frame round each inside
            var warm = new Color(1f, 0.72f, 0.36f);
            float frontX = w * 0.22f, leftZ = d * 0.15f;
            AddGlow(glow, P(frontX, 1.55f, d / 2f + 0.03f), new Vector3(1.0f, 0.85f, 0.06f), yaw, warm, R(0f, 1f));
            AddGlow(glow, P(w / 2f + 0.03f, 1.55f, 0f), new Vector3(0.06f, 0.85f, 1.1f), yaw, warm, R(0f, 1f));
            AddGlow(glow, P(-w / 2f - 0.03f, 1.55f, leftZ), new Vector3(0.06f, 0.85f, 1.1f), yaw, warm, R(0f, 1f));
            var pane = new Color(0.16f, 0.22f, 0.32f);      // (daylight through frosted glass, not a lamp: the glow material brightens it)
            AddGlow(glow, P(frontX, 1.55f, d / 2f - T - 0.02f), new Vector3(1.0f, 0.85f, 0.04f), yaw, pane, 0.3f);
            AddGlow(glow, P(-w / 2f + T + 0.02f, 1.55f, leftZ), new Vector3(0.04f, 0.85f, 1.1f), yaw, pane, 0.6f);
            Box(frontX, 1.07f, d / 2f - T - 0.05f, 1.16f, 0.06f, 0.1f, frame); Box(frontX, 1.98f, d / 2f - T - 0.03f, 1.16f, 0.06f, 0.06f, frame);
            Box(-w / 2f + T + 0.05f, 1.07f, leftZ, 0.1f, 0.06f, 1.26f, frame); Box(-w / 2f + T + 0.03f, 1.98f, leftZ, 0.06f, 0.06f, 1.26f, frame);
            // a wreath over the door outside: a ring of greenery with a red bow at its foot
            var green = new Color(0.1f, 0.34f, 0.16f); var red = new Color(0.8f, 0.1f, 0.1f); var gold = new Color(0.95f, 0.75f, 0.2f); var white = new Color(0.93f, 0.92f, 0.88f);
            for (int k = 0; k < 12; k++)
            {
                float a = 2f * Mathf.PI * k / 12f;
                AddBall(mb, P(doorX + Mathf.Cos(a) * 0.17f, lintel + 0.12f + Mathf.Sin(a) * 0.17f, d / 2f + 0.08f), 0.065f, green);
            }
            AddBall(mb, P(doorX, lintel - 0.05f, d / 2f + 0.12f), 0.055f, red);

            // ---- inside ----
            float inL = -w / 2f + T, inR = w / 2f - T, inB = -d / 2f + T, inF = d / 2f - T;
            // the fireplace on the right wall, under the chimney: a stone surround, a dark mouth with a fire in it, a mantel
            float fz = -d * 0.2f, fx = inR - 0.3f;
            var hearth = Dry(stone * 0.9f); var soot = Dry(new Color(0.06f, 0.05f, 0.05f));
            Box(fx, FloorY, fz - 0.6f, 0.6f, 1.25f, 0.3f, hearth); Box(fx, FloorY, fz + 0.6f, 0.6f, 1.25f, 0.3f, hearth);
            Box(fx, FloorY + 0.85f, fz, 0.6f, 0.4f, 0.9f, hearth);
            Box(fx + 0.2f, FloorY, fz, 0.2f, 0.85f, 0.9f, soot);
            Box(fx - 0.1f, FloorY, fz, 0.8f, 0.06f, 1.7f, hearth);                                                 // the hearth stone
            Box(fx - 0.05f, FloorY + 1.25f, fz, 0.75f, 0.08f, 1.7f, Dry(logs * 0.7f));                              // the mantel
            Box(fx + 0.05f, FloorY + 1.33f, fz, 0.5f, ridge - FloorY - 1.0f, 0.7f, hearth);                         // the flue, up through the roof
            Solid(fx, FloorY, fz, 0.6f, 1.33f, 1.5f);
            inside.fire = P(fx - 0.7f, FloorY + 0.55f, fz);
            AddBox(mb, P(w / 2f - 0.55f, wallH, fz), new Vector3(0.7f, ridge - wallH + 0.9f, 0.7f), stone, yaw);    // the chimney outside
            Box(fx - 0.05f, FloorY + 0.06f, fz - 0.12f, 0.12f, 0.1f, 0.5f, Dry(new Color(0.25f, 0.16f, 0.1f)), false, 20f);   // logs on the fire
            Box(fx - 0.05f, FloorY + 0.06f, fz + 0.12f, 0.12f, 0.1f, 0.5f, Dry(new Color(0.22f, 0.14f, 0.09f)), false, -25f);
            AddGlow(glow, P(fx - 0.02f, FloorY + 0.3f, fz), new Vector3(0.2f, 0.34f, 0.5f), yaw, new Color(1f, 0.5f, 0.12f), 0.1f);
            AddGlow(glow, P(fx - 0.02f, FloorY + 0.22f, fz + 0.1f), new Vector3(0.24f, 0.2f, 0.3f), yaw, new Color(1f, 0.8f, 0.3f), 0.55f);
            for (int k = 0; k < 3; k++)                                                                            // stockings on the mantel
            {
                float z = fz - 0.5f + k * 0.5f;
                Box(fx - 0.44f, FloorY + 0.95f, z, 0.04f, 0.3f, 0.14f, Dry(k == 1 ? green : red));
                Box(fx - 0.44f, FloorY + 0.9f, z + 0.06f, 0.04f, 0.1f, 0.2f, Dry(k == 1 ? green : red));
                Box(fx - 0.45f, FloorY + 1.2f, z, 0.05f, 0.07f, 0.16f, Dry(white));
            }
            for (int k = 0; k < 9; k++)                                                                            // a garland along the mantel
                AddBall(mb, P(fx - 0.42f, FloorY + 1.36f + (k % 2) * 0.03f, fz - 0.76f + k * 0.19f), k % 3 == 1 ? 0.05f : 0.075f, Dry(k % 3 == 1 ? red : green));
            Box(fx - 0.2f, FloorY + 1.33f, fz - 0.55f, 0.07f, 0.26f, 0.07f, Dry(white)); AddGlow(glow, P(fx - 0.2f, FloorY + 1.64f, fz - 0.55f), new Vector3(0.04f, 0.08f, 0.04f), yaw, new Color(1f, 0.8f, 0.4f), 0.8f);   // a candle
            // a rug before the fire, an armchair beside it
            Box(fx - 1.35f, FloorY, fz, 1.5f, 0.02f, 1.9f, Dry(new Color(0.55f, 0.1f, 0.1f))); Box(fx - 1.35f, FloorY + 0.02f, fz, 1.2f, 0.005f, 1.6f, Dry(new Color(0.85f, 0.75f, 0.55f)));
            float ax = Mathf.Max(inL + 1.2f, fx - 1.5f), az = Mathf.Min(inF - 0.9f, fz + 1.55f);
            var cloth = Dry(new Color(0.16f, 0.3f, 0.2f));
            Box(ax, FloorY, az, 0.75f, 0.42f, 0.7f, cloth, true, 200f); Box(ax - 0.1f, FloorY + 0.42f, az + 0.3f, 0.75f, 0.55f, 0.16f, cloth, false, 200f);
            inside.seats.Add((P(ax, FloorY + 0.42f, az), yaw + 200f));
            // the bed in the back left corner: a log frame, a mattress, a red blanket turned down, a pillow
            float bx = inL + 0.62f, bz = inB + 1.08f;
            Box(bx, FloorY, bz, 1.1f, 0.34f, 2.05f, Dry(logs * 0.8f), true);
            Box(bx, FloorY + 0.34f, bz, 1.0f, 0.14f, 1.95f, Dry(white));
            Box(bx, FloorY + 0.48f, bz + 0.3f, 1.04f, 0.05f, 1.35f, Dry(red)); Box(bx, FloorY + 0.53f, bz - 0.34f, 1.04f, 0.02f, 0.12f, Dry(white));
            Box(bx, FloorY + 0.48f, bz - 0.68f, 0.7f, 0.1f, 0.38f, Dry(white));
            Box(bx, FloorY, inB + 0.06f, 1.1f, 0.95f, 0.1f, Dry(logs * 0.7f));                                      // the headboard
            // a shelf over the bed with a few things on it
            Box(inL + 0.13f, FloorY + 1.5f, bz, 0.24f, 0.04f, 1.3f, Dry(logs * 0.7f));
            Box(inL + 0.13f, FloorY + 1.54f, bz - 0.4f, 0.14f, 0.2f, 0.05f, Dry(red)); Box(inL + 0.13f, FloorY + 1.54f, bz - 0.33f, 0.14f, 0.24f, 0.05f, Dry(green)); Box(inL + 0.13f, FloorY + 1.54f, bz - 0.26f, 0.14f, 0.18f, 0.05f, Dry(gold));
            AddBall(mb, P(inL + 0.13f, FloorY + 1.62f, bz + 0.3f), 0.08f, Dry(white)); AddBall(mb, P(inL + 0.13f, FloorY + 1.74f, bz + 0.3f), 0.055f, Dry(white));   // a little snowman
            // the table and two stools, towards the front left, clear of the door
            float tx = Mathf.Min(doorX + 1.9f, inR - 2.2f), tz = inF - 1.3f;
            if (w < 6.2f) { tx = inL + 1.0f; tz = 0.35f; }
            var wood = Dry(new Color(0.4f, 0.27f, 0.16f));
            Box(tx, FloorY + 0.7f, tz, 1.1f, 0.06f, 0.75f, wood, false);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Box(tx + sx * 0.47f, FloorY, tz + sz * 0.3f, 0.07f, 0.7f, 0.07f, wood);
            Solid(tx, FloorY, tz, 1.1f, 0.76f, 0.75f);
            Box(tx, FloorY + 0.76f, tz, 0.5f, 0.01f, 0.75f, Dry(red));                                             // a runner
            AddDisc(mb, P(tx - 0.25f, FloorY + 0.77f, tz), 0.13f, 0.02f, Dry(white), 10); AddDisc(mb, P(tx + 0.3f, FloorY + 0.77f, tz + 0.1f), 0.05f, 0.1f, Dry(red), 8);      // a plate, a mug
            Box(tx + 0.05f, FloorY + 0.77f, tz - 0.2f, 0.07f, 0.2f, 0.07f, Dry(white)); AddGlow(glow, P(tx + 0.05f, FloorY + 1.02f, tz - 0.2f), new Vector3(0.04f, 0.08f, 0.04f), yaw, new Color(1f, 0.8f, 0.4f), 0.4f);
            foreach (int sg in new[] { -1, 1 })
            {
                AddDisc(mb, P(tx + sg * 0.95f, FloorY + 0.4f, tz), 0.2f, 0.05f, wood, 10); AddDisc(mb, P(tx + sg * 0.95f, FloorY, tz), 0.05f, 0.4f, wood, 6);
                Solid(tx + sg * 0.95f, FloorY, tz, 0.36f, 0.45f, 0.36f);
                inside.seats.Add((P(tx + sg * 0.95f, FloorY + 0.45f, tz), yaw - sg * 90f));
            }
            // the Christmas tree in the back right corner: tiers of green, a trunk, a star, baubles, presents round its foot
            float cx = inR - 0.85f, cz = inB + 0.85f;
            AddDisc(mb, P(cx, FloorY, cz), 0.07f, 0.3f, Dry(new Color(0.3f, 0.2f, 0.12f)), 6);
            float[] tiers = { 0.62f, 0.5f, 0.38f, 0.26f, 0.14f };
            for (int k = 0; k < tiers.Length; k++)
            {
                float y = FloorY + 0.3f + k * 0.3f;
                AddDisc(mb, P(cx, y, cz), tiers[k], 0.12f, Dry(green * (0.9f + 0.1f * (k % 2))), 9);
                AddDisc(mb, P(cx, y + 0.12f, cz), tiers[k] * 0.6f, 0.18f, Dry(green * 1.1f), 9);
                for (int j = 0; j < 5; j++)
                {
                    float a = j * 1.2566f + k * 0.7f;
                    Vector3 at = P(cx + Mathf.Cos(a) * tiers[k] * 0.95f, y + 0.04f, cz + Mathf.Sin(a) * tiers[k] * 0.95f);
                    if ((j + k) % 2 == 0) AddBall(mb, at, 0.045f, Dry(j % 2 == 0 ? red : gold));
                    else AddGlow(glow, at, new Vector3(0.05f, 0.06f, 0.05f), yaw, bulbs[(j + k) % 4], (j * 0.3f + k * 0.17f) % 1f);
                }
            }
            AddStar(mb, P(cx, FloorY + 0.3f + tiers.Length * 0.3f + 0.12f, cz), 0.13f, 0.04f, Dry(gold));
            Solid(cx, FloorY, cz, 0.7f, 1.7f, 0.7f);
            (float x, float z, float s, Color c)[] gifts = { (-0.75f, 0.15f, 0.3f, red), (-0.55f, 0.6f, 0.24f, new Color(0.2f, 0.35f, 0.7f)), (0.05f, 0.8f, 0.34f, green), (-0.95f, 0.65f, 0.2f, gold) };
            foreach (var gift in gifts)
            {
                Box(cx + gift.x, FloorY, cz + gift.z, gift.s, gift.s * 0.8f, gift.s, Dry(gift.c), false, gift.x * 40f);
                Box(cx + gift.x, FloorY + gift.s * 0.8f, cz + gift.z, gift.s * 1.02f, 0.012f, gift.s * 0.16f, Dry(gift.c == gold ? red : gold), false, gift.x * 40f);
                Box(cx + gift.x, FloorY + gift.s * 0.8f, cz + gift.z, gift.s * 0.16f, 0.014f, gift.s * 1.02f, Dry(gift.c == gold ? red : gold), false, gift.x * 40f);
            }
            // a garland with red bows along the back wall, and a wreath inside over the bed
            int swags = Mathf.Max(6, Mathf.RoundToInt((w - 2f * T) / 0.22f));
            for (int k = 0; k <= swags; k++)
            {
                float u = (float)k / swags, x = Mathf.Lerp(inL + 0.15f, inR - 0.15f, u);
                float sag = Mathf.Abs(Mathf.Sin(u * Mathf.PI * Mathf.Max(2, Mathf.RoundToInt(w / 1.8f)))) * 0.22f;
                AddBall(mb, P(x, FloorY + 2.05f - sag, inB + 0.07f), 0.07f, Dry(green * (0.9f + 0.2f * (k % 2))));
                if (sag < 0.03f) AddBall(mb, P(x, FloorY + 2.0f, inB + 0.12f), 0.06f, Dry(red));
            }
            // bigger houses (the lodge, the terminal): a long table with benches down the middle, and a second tree
            if (w > 9f || d > 11f)
            {
                // two more lamps along the longer way: one lamp's 7 m left the far half of the lodge grey
                if (w >= d) { inside.more.Add(P(-w * 0.3f, wallH - 0.5f, 0f)); inside.more.Add(P(w * 0.3f, wallH - 0.5f, 0f)); }
                else { inside.more.Add(P(0f, wallH - 0.5f, -d * 0.3f)); inside.more.Add(P(0f, wallH - 0.5f, d * 0.3f)); }
                float lz = Mathf.Min(0f, inF - 4.5f) - (d > 11f ? 1.5f : 0f), ll = Mathf.Min(4.5f, w - 5f);
                Box(-0.5f, FloorY + 0.7f, lz, ll, 0.07f, 0.9f, wood); Solid(-0.5f, FloorY, lz, ll, 0.77f, 0.9f);
                foreach (int sx in new[] { -1, 1 }) Box(-0.5f + sx * (ll / 2f - 0.2f), FloorY, lz, 0.12f, 0.7f, 0.7f, wood);
                Box(-0.5f, FloorY + 0.77f, lz, ll * 0.9f, 0.01f, 0.3f, Dry(red));
                foreach (int sg in new[] { -1, 1 })
                {
                    Box(-0.5f, FloorY + 0.38f, lz + sg * 0.8f, ll, 0.06f, 0.32f, wood); Solid(-0.5f, FloorY, lz + sg * 0.8f, ll, 0.44f, 0.32f);
                    foreach (int sx in new[] { -1, 1 }) Box(-0.5f + sx * (ll / 2f - 0.3f), FloorY, lz + sg * 0.8f, 0.1f, 0.38f, 0.28f, wood);
                    for (int k = -1; k <= 1; k++) inside.seats.Add((P(-0.5f + k * ll * 0.3f, FloorY + 0.44f, lz + sg * 0.8f), yaw + (sg > 0 ? 180f : 0f)));
                }
            }
            return inside;
        }

        // Makes a cabin solid and usable: box colliders named "Cabin ..." under 'parent' (whose place and turn are the
        // pack's root's), a PuzzleSeat on each seat, and a warm lamp for Winter Walk's RoomLights. 'rootPos' is the
        // pack root's world position ('foot' was given to AddCabin less that).
        public static void FitCabin(PuzzleBuilder b, CabinInside inside, string name, Vector3 rootPos)
        {
            var holder = new GameObject("Cabin Walls " + name);
            holder.transform.SetParent(b.Root.transform, false);
            holder.transform.position = rootPos;
            int n = 0;
            foreach (CabinBox box in inside.boxes)
            {
                var go = new GameObject("Cabin " + name + " " + (++n));
                go.transform.SetParent(holder.transform, false);
                go.transform.localPosition = box.centre;
                go.transform.localRotation = box.turn;
                go.AddComponent<BoxCollider>().size = box.size;
            }
            int s = 0;
            foreach (var (at, yaw) in inside.seats)
            {
                var seat = new Piece(new GameObject("Cabin Seat " + name + " " + (++s)));
                seat.Transform.SetParent(b.Root.transform, false);
                seat.Transform.position = rootPos + at;
                seat.Transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                b.AddScript(seat, "PuzzleSeat");
                seat.Set("PuzzleSeat", "pose", 0);
                SeatClick(seat, 0.6f, 0.6f);
                seat.Set("PuzzleSeat", "seatOffset", new Vector3(0f, SeatUp, 0f));
            }
            var lamp = new GameObject("Room Light Cabin " + name + " FFC98A 7.0 1.7");
            lamp.transform.SetParent(b.Root.transform, false);
            lamp.transform.position = rootPos + inside.lamp;
            var fire = new GameObject("Room Light Cabin " + name + " Hearth FF8A3C 5.0 1.6");
            fire.transform.SetParent(b.Root.transform, false);
            fire.transform.position = rootPos + inside.fire;
            for (int k = 0; k < inside.more.Count; k++)
            {
                var also = new GameObject("Room Light Cabin " + name + " " + (char)('B' + k) + " FFC98A 7.5 1.6");
                also.transform.SetParent(b.Root.transform, false);
                also.transform.position = rootPos + inside.more[k];
            }
        }

        // A lantern on a post beside a trail: a dark iron post with a warm glowing lamp under a little snow-capped hood
        public static void AddLantern(MeshBuilder mb, MeshBuilder glow, Vector3 foot, int seed)
        {
            var iron = new Color(0.12f, 0.12f, 0.13f);
            AddBox(mb, foot + Vector3.down * 0.4f, new Vector3(0.11f, 2.4f, 0.11f), iron);
            AddBox(mb, foot + Vector3.up * 2.42f, new Vector3(0.42f, 0.08f, 0.42f), iron);       // hood, takes snow
            AddBox(mb, foot + Vector3.up * 1.92f, new Vector3(0.34f, 0.05f, 0.34f), iron);
            AddGlow(glow, foot + Vector3.up * 2.18f, new Vector3(0.26f, 0.42f, 0.26f), 0f, new Color(1f, 0.78f, 0.42f), (seed * 0.618f) % 1f);
        }

        // A lamp on a cabin's front wall beside its door (AddCabin's door): an iron bracket and cap over a small lit
        // glass. Returns where its light is (as 'foot' is given), for the caller to make a lamp of.
        public static Vector3 AddPorchLamp(MeshBuilder mb, MeshBuilder glow, Vector3 foot, Vector2 size, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 at = foot + turn * new Vector3(-size.x * 0.18f + 0.85f, 2.2f, size.y / 2f + 0.22f);
            var iron = new Color(0.12f, 0.12f, 0.13f);
            AddBox(mb, at + turn * new Vector3(0f, 0.15f, -0.12f), new Vector3(0.05f, 0.05f, 0.26f), iron, yaw);      // the bracket
            AddBox(mb, at + Vector3.up * 0.12f, new Vector3(0.24f, 0.04f, 0.24f), iron, yaw);                           // its cap
            AddGlow(glow, at, new Vector3(0.15f, 0.22f, 0.15f), yaw, new Color(1f, 0.78f, 0.42f), Mathf.Abs(foot.x * 0.37f + foot.z * 0.11f) % 1f);
            return at;
        }

        // A trail marker: a thin wooden snow pole with a painted top, leaning a little, as set out along winter
        // trails so they can be followed when the path is drifted over
        public static void AddSnowPole(MeshBuilder mb, Vector3 foot, int seed)
        {
            var random = new System.Random(seed * 92821 + 5);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            float tall = R(1.5f, 2.1f), spin = R(0f, 6.28f), radius = 0.04f;
            var wood = new Color(R(0.42f, 0.5f), R(0.31f, 0.37f), R(0.2f, 0.25f));
            Color paint = random.Next(3) == 0 ? new Color(0.92f, 0.76f, 0.14f) : new Color(0.8f, 0.12f, 0.1f), white = new Color(0.93f, 0.92f, 0.88f);
            // a round post (six sides), tapering a little, its top third painted in bands so it shows against snow
            float[] levels = { -0.3f, tall * 0.62f, tall * 0.72f, tall * 0.8f, tall * 0.9f, tall };
            Color[] bands = { wood, paint, white, paint, white };
            for (int level = 0; level + 1 < levels.Length; level++)
                for (int sd = 0; sd < 6; sd++)
                {
                    float a0 = spin + sd * Mathf.PI / 3f, a1 = spin + (sd + 1) * Mathf.PI / 3f;
                    float r0 = radius * (1f - 0.25f * Mathf.Clamp01(levels[level] / tall)), r1 = radius * (1f - 0.25f * Mathf.Clamp01(levels[level + 1] / tall));
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    mb.Quad(foot + Vector3.up * levels[level] + d0 * r0, foot + Vector3.up * levels[level] + d1 * r0,
                        foot + Vector3.up * levels[level + 1] + d1 * r1, foot + Vector3.up * levels[level + 1] + d0 * r1, bands[level]);
                }
            // a little cap, which takes the snow
            Vector3 top = foot + Vector3.up * tall;
            for (int sd = 0; sd < 6; sd++)
            {
                float a0 = spin + sd * Mathf.PI / 3f, a1 = spin + (sd + 1) * Mathf.PI / 3f;
                mb.Tri(top + Vector3.up * 0.03f, top + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius * 0.75f, top + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius * 0.75f, white);
            }
        }

        // A small round ball (a bauble) added to a mesh being built, flat-shaded
        public static void AddBall(MeshBuilder mb, Vector3 centre, float radius, Color color)
        {
            const int rings = 5, segments = 8;
            var points = new Vector3[(rings + 1) * segments];
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    float lat = Mathf.PI * ((float)r / rings - 0.5f), lon = 2f * Mathf.PI * s / segments;
                    points[r * segments + s] = centre + new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon)) * radius;
                }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    Vector3 a = points[r * segments + s], b2 = points[r * segments + (s + 1) % segments];
                    Vector3 c = points[(r + 1) * segments + s], d = points[(r + 1) * segments + (s + 1) % segments];
                    float shine = 0.85f + 0.3f * Mathf.Clamp01(((float)r / rings) - 0.2f);
                    mb.Tri(a, c, b2, color * shine);
                    mb.Tri(b2, c, d, color * shine);
                }
        }

        // A solid block added to a mesh being built: 'foot' is the centre of its underside, yaw turns it about that.
        // Build a puzzle's posts, walls, roofs and plinths this way into one mesh with the Snowy shader, and snow
        // settles on their tops by itself.
        // How far above a seat's top a PuzzleSeat's sitting point has to be: the game sits a player with the middle of
        // their round body about 0.2 m below that point, so with the point on the seat's top the body was inside the
        // seat (every seat of ours until 2026-11-28: coach benches, cabins, the pizzeria's chairs and stools). Tried
        // live at 0.45: the body rests on the seat, legs over its edge, with both the chair and the chairlift pose.
        public const float SeatUp = 0.45f;

        // A colour for a face under cover: BWM/Snowy puts no snow where the vertex colour's alpha is 0
        public static Color Dry(Color c) => new Color(c.r, c.g, c.b, 0f);

        // A seat's click box (the SDK's PuzzleSeat clickCenter and clickSize, in the seat's own space, its top at 0):
        // standing clear over the seat's own solid parts, from 0.1 m to 1 m over its top, where a player looking at the
        // seat aims. A 0.6 m box about the seat's top lay half inside the seat's collider, and the game's reach found it
        // only in a narrow band of steep looks down (players could not sit, 2026-11-25; Winter Walk's SeatAssist, which
        // sat whoever pressed use near a seat, covered for it until 2026-11-29)
        public static void SeatClick(Piece seat, float width = 0.8f, float depth = 0.8f)
        {
            seat.Set("PuzzleSeat", "clickCenter", new Vector3(0f, 0.55f, 0f));
            seat.Set("PuzzleSeat", "clickSize", new Vector3(width, 0.9f, depth));
        }

        // A box swept along a run of points (a shed's walls, a hood's roof): across from x0 to x1 along each point's
        // level right, and from bottom[k] to top[k] at point k. Each point's right is the mitre of the two segments that
        // meet there, so the faces either side of a bend share their corners: boxes laid one per segment left a wedge
        // open on the outside of every bend (WinterIsleSeams L3; a player's F8 mark at a rail portal). 'caps' closes the
        // run's two ends.
        public static void SweepBox(MeshBuilder mb, IList<Vector3> points, float x0, float x1, IList<float> bottom, IList<float> top, Color color, bool caps = true)
        {
            int n = points.Count;
            if (n < 2) return;
            var right = new Vector3[n];
            for (int k = 0; k < n; k++)
            {
                Vector3 a = points[Mathf.Max(k - 1, 0)], z = points[Mathf.Min(k + 1, n - 1)];
                Vector3 seg = k + 1 < n ? points[k + 1] - points[k] : points[k] - points[k - 1];
                Vector3 avg = new Vector3(z.x - a.x, 0f, z.z - a.z).normalized, s = new Vector3(seg.x, 0f, seg.z).normalized;
                Vector3 r = Vector3.Cross(Vector3.up, avg).normalized, rs = Vector3.Cross(Vector3.up, s).normalized;
                right[k] = r / Mathf.Max(0.67f, Vector3.Dot(r, rs));      // the mitre keeps the walls' thickness on a bend
            }
            Vector3 P(int k, float x, float y) => new Vector3(points[k].x, y, points[k].z) + right[k] * x;
            for (int k = 0; k + 1 < n; k++)
            {
                var low = new[] { P(k, x0, bottom[k]), P(k, x1, bottom[k]), P(k + 1, x1, bottom[k + 1]), P(k + 1, x0, bottom[k + 1]) };
                var high = new[] { P(k, x0, top[k]), P(k, x1, top[k]), P(k + 1, x1, top[k + 1]), P(k + 1, x0, top[k + 1]) };
                for (int i = 0; i < 4; i++)
                {
                    if (i == 0 && (k > 0 || !caps)) continue;          // the face at point k: only at the run's start
                    if (i == 2 && (k + 2 < n || !caps)) continue;      // the face at point k + 1: only at its end
                    mb.Quad(low[i], low[(i + 1) % 4], high[(i + 1) % 4], high[i], color);
                }
                mb.Tri(high[0], high[3], high[2], color); mb.Tri(high[0], high[2], high[1], color);
                mb.Tri(low[0], low[1], low[2], color); mb.Tri(low[0], low[2], low[3], color);
            }
        }

        public static void AddBox(MeshBuilder mb, Vector3 foot, Vector3 size, Color color, float yaw = 0f)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            float hx = size.x / 2f, hz = size.z / 2f;
            var low = new[]
            {
                foot + turn * new Vector3(-hx, 0f, -hz), foot + turn * new Vector3(hx, 0f, -hz),
                foot + turn * new Vector3(hx, 0f, hz), foot + turn * new Vector3(-hx, 0f, hz),
            };
            var high = new Vector3[4];
            for (int i = 0; i < 4; i++) high[i] = low[i] + Vector3.up * size.y;
            for (int i = 0; i < 4; i++) mb.Quad(low[i], low[(i + 1) % 4], high[(i + 1) % 4], high[i], color);
            mb.Tri(high[0], high[3], high[2], color); mb.Tri(high[0], high[2], high[1], color);
            mb.Tri(low[0], low[1], low[2], color); mb.Tri(low[0], low[2], low[3], color);
        }

        // A flat round slab (a step, a pad, a table top) added to a mesh being built; 'foot' is the centre of its underside
        public static void AddDisc(MeshBuilder mb, Vector3 foot, float radius, float height, Color color, int segments = 24)
        {
            Vector3 top = foot + Vector3.up * height;
            for (int s = 0; s < segments; s++)
            {
                float a0 = 2f * Mathf.PI * s / segments, a1 = 2f * Mathf.PI * (s + 1) / segments;
                var d0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                var d1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                mb.Tri(top, top + d1, top + d0, color);
                mb.Quad(foot + d0, foot + d1, top + d1, top + d0, color);
            }
        }

        // A flat plate with an uneven edge (an ice floe): like AddDisc, each corner at its own distance
        public static void AddPlate(MeshBuilder mb, Vector3 foot, float radius, float height, Color color, int segments, int seed)
        {
            var random = new System.Random(seed * 2741 + 1);
            float spin = (float)random.NextDouble() * 6.28f;
            var corner = new Vector3[segments];
            for (int s = 0; s < segments; s++)
            {
                float a = spin + 2f * Mathf.PI * (s + 0.5f * (float)random.NextDouble()) / segments;
                corner[s] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * (0.6f + 0.6f * (float)random.NextDouble());
            }
            Vector3 top = foot + Vector3.up * height;
            for (int s = 0; s < segments; s++)
            {
                Vector3 d0 = corner[s], d1 = corner[(s + 1) % segments];
                mb.Tri(top, top + d1, top + d0, color);
                mb.Quad(foot + d0, foot + d1, top + d1, top + d0, color * 0.85f);
            }
        }

        // A floe: a cake of sea ice floating with 'foot' at the waterline. An uneven outline with bites out of it, sides
        // dropping well below the water (so it floats rather than lies on it), a rim of bare blue-white ice and a
        // domed cap of snow inset from the edge; tilted by 'tilt' (degrees about x and z), as the swell rocks it.
        public static void AddFloe(MeshBuilder mb, Vector3 foot, float radius, float freeboard, Vector2 tilt, int seed, Color ice, Color snow)
        {
            var random = new System.Random(seed * 5167 + 9);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            // a broken plate: seven to ten straight edges at uneven angles (a smooth round outline read as a disc)
            int n = random.Next(7, 11);
            var r = new float[n];
            var at = new float[n + 1];
            for (int k = 0; k < n; k++) { r[k] = R(0.58f, 1.1f); at[k] = 2f * Mathf.PI * (k + R(-0.32f, 0.32f)) / n; }
            at[n] = at[0] + 2f * Mathf.PI;
            float spin = R(0f, Mathf.PI * 2f);
            Quaternion turn = Quaternion.Euler(tilt.x, 0f, tilt.y);
            Vector3 P(float a, float rr, float y) => foot + turn * new Vector3(Mathf.Cos(a) * rr * radius, y, Mathf.Sin(a) * rr * radius);
            float draft = freeboard * 4f, cap = R(0.06f, 0.16f);
            // (sea ice is greyish white, its broken edges a dull grey that is darker under the water: pale blue sides
            // glowed against the sea)
            Color side = Color.Lerp(ice, new Color(0.52f, 0.57f, 0.61f, 1f), 0.8f), under = Color.Lerp(ice, new Color(0.26f, 0.32f, 0.37f, 1f), 0.8f), rim = Color.Lerp(ice, new Color(0.86f, 0.88f, 0.9f, 1f), 0.7f);
            Vector3 middle = P(0f, 0f, freeboard + cap * 2.6f);      // (above the ring of lumps round it, or the cap dips in the middle like a hole)
            for (int k = 0; k < n; k++)
            {
                float a0 = spin + at[k], a1 = spin + at[k + 1];
                float r0 = r[k], r1 = r[(k + 1) % n];
                Vector3 e0 = P(a0, r0, freeboard), e1 = P(a1, r1, freeboard);
                Vector3 w0 = P(a0, r0 * 0.97f, 0f), w1 = P(a1, r1 * 0.97f, 0f);
                Vector3 b0 = P(a0, r0 * 0.85f, -draft), b1 = P(a1, r1 * 0.85f, -draft);
                mb.Quad(w0, w1, e1, e0, side);                    // the edge above the water
                mb.Quad(b0, b1, w1, w0, under);                   // and below it, darker and bluer
                float l0 = cap * (0.6f + 0.8f * (float)((k * 7919 + seed) % 13) / 13f), l1 = cap * (0.6f + 0.8f * (float)((((k + 1) % n) * 7919 + seed) % 13) / 13f);
                Vector3 c0 = P(a0, r0 * 0.8f, freeboard + l0), c1 = P(a1, r1 * 0.8f, freeboard + l1);
                Vector3 m0 = P(a0, r0 * 0.42f, freeboard + l0 * 1.5f + cap * 0.3f), m1 = P(a1, r1 * 0.42f, freeboard + l1 * 1.5f + cap * 0.3f);
                mb.Quad(e0, e1, c1, c0, rim);                     // the bare rim, rising to the snow
                mb.Quad(c0, c1, m1, m0, snow);                    // the snow cap, lumpy
                mb.Tri(m0, m1, middle, snow);
            }
        }

        // A five-pointed star standing upright, facing along z (a tree-topper)
        public static void AddStar(MeshBuilder mb, Vector3 centre, float radius, float thickness, Color color)
        {
            var rim = new Vector3[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + 2f * Mathf.PI * i / 10f, r = i % 2 == 0 ? radius : radius * 0.42f;
                rim[i] = centre + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            }
            Vector3 front = centre + Vector3.back * thickness, back = centre + Vector3.forward * thickness;
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = rim[i], c = rim[(i + 1) % 10];
                mb.Tri(front, a, c, color);
                mb.Tri(back, c, a, color * 0.85f);
            }
        }

        // A snow-laden fir added to a mesh being built (use with the BWM/Fir shader and SetTreeMaps; build its mesh
        // with ToMesh(true), for the tangents its normal maps need): a trunk
        // and whorls of drooping branch fronds, each frond a shallow roof of two cards so it has a top for snow to
        // lie on and an underside that stays dark. Vertex colour: rgb tints the tree, alpha is 1 at the crown's
        // surface and 0 deep inside it. uv.x below 0 marks bark. girth below 1 makes a slim spruce: a narrow crown of
        // fewer, more drooping boughs. clear above 0 makes a pine: that share of the height is bare trunk, with a
        // shorter, broader crown above it that a walker passes under.
        public const int FirSectors = 5, FirTiers = 6;
        public struct FirBough { public int code; public Vector3 middle; public float length; }

        public static void AddFir(MeshBuilder mb, Vector3 foot, float height, int seed, float detail = 1f, float girth = 1f, float clear = 0f, List<FirBough> boughs = null)
        {
            // With 'boughs' given, the tree's snow falls clump by clump (the island's firs; BwmFir.shader and Winter
            // Walk's TreeSnow): the boughs are divided into FirSectors ways round the trunk and FirTiers up it, and in
            // each such clump four ranks from its top down, which let go one after another. Each bough's vertices carry
            // 1 + rank + 4 x (sector + FirSectors x tier), and the list gets each spray's middle and length. The
            // same division in the near and the far version, so both lose the same snow.
            int Clump(float upCrown, float around)
            {
                float level = Mathf.Clamp(upCrown, 0f, 0.999f) * FirTiers;
                int cTier = (int)level, cRank = Mathf.Clamp((int)((1f - (level - cTier)) * 4f), 0, 3);
                int cSector = Mathf.Min(FirSectors - 1, (int)(Mathf.Repeat(around / (2f * Mathf.PI), 1f) * FirSectors));
                return 1 + cRank + 4 * (cSector + FirSectors * cTier);
            }
            var random = new System.Random(seed * 7919 + 3);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            var tint = new Color(R(0.82f, 1.05f), R(0.85f, 1.08f), R(0.8f, 1.0f), 1f);
            float spin = R(0f, Mathf.PI * 2f);

            // trunk: a smooth round column with a flared, buttressed foot, its bark mapped in metres (uv.x -10 minus
            // the way round, in repeats of the bark texture; uv.y up the trunk, a repeat every 1.1 m)
            float trunkR = height * 0.022f + 0.06f;
            const int sides = 16;
            const float barkRepeat = 1.1f;
            int round = Mathf.Max(1, Mathf.RoundToInt(2f * Mathf.PI * trunkR / barkRepeat));
            var bark = new Color(R(0.85f, 1.05f), R(0.85f, 1.0f), R(0.85f, 1.0f), 1f);
            float[] ringY = { -0.4f, 0f, 0.18f, 0.45f, 0.9f, height * 0.25f, height * 0.5f, height * 0.72f, height * 0.86f };      // (it ends inside the top whorls: no bare stick above the crown)
            float RingR(int ring, float a)
            {
                float y = ringY[ring], t = Mathf.Clamp01(y / (height * 0.93f));      // (tapering as if to the very top)
                float r = trunkR * Mathf.Lerp(1f, 0.15f, Mathf.Pow(t, 1.1f));
                float flare = Mathf.Clamp01(1f - y / 0.9f);      // the foot spreads into the ground, in buttresses
                return r * (1f + flare * flare * (0.55f + 0.22f * Mathf.Sin(a * 5f + spin) + 0.1f * Mathf.Sin(a * 3f - spin)));
            }
            for (int ring = 0; ring + 1 < ringY.Length; ring++)
            {
                if (ringY[ring + 1] <= ringY[ring]) continue;
                for (int s = 0; s < sides; s++)
                {
                    float a0 = 2f * Mathf.PI * s / sides, a1 = 2f * Mathf.PI * (s + 1) / sides;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    float r00 = RingR(ring, a0), r01 = RingR(ring, a1), r10 = RingR(ring + 1, a0), r11 = RingR(ring + 1, a1);
                    Vector3 b0 = foot + d0 * r00 + Vector3.up * ringY[ring], b1 = foot + d1 * r01 + Vector3.up * ringY[ring];
                    Vector3 t0 = foot + d0 * r10 + Vector3.up * ringY[ring + 1], t1 = foot + d1 * r11 + Vector3.up * ringY[ring + 1];
                    float slope0 = (r00 - r10) / (ringY[ring + 1] - ringY[ring]), slope1 = (r01 - r11) / (ringY[ring + 1] - ringY[ring]);
                    Vector3 n0 = d0 + Vector3.up * slope0, n1 = d1 + Vector3.up * slope1;
                    float u0 = -10f - round * (float)s / sides, u1 = -10f - round * (float)(s + 1) / sides;
                    float v0 = ringY[ring] / barkRepeat, v1 = ringY[ring + 1] / barkRepeat;
                    var foot0 = ring == 0 ? bark * 0.7f : bark;
                    mb.QuadUVN(b0, b1, t1, t0, new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1), foot0, foot0, bark, bark, n0, n1, n1, n0);
                }
            }

            // the crown's core, for the far version only: a dark cone inside the boughs, so the tree reads as full from
            // a distance (uv.x -2). Close up the boughs are dense enough without it (it read as a flat collar)
            if (detail < 0.7f)
            {
                float coreBase = height * Mathf.Max(0.16f, clear), coreR = (height * 0.36f * 0.5f + 0.2f) * girth;
                for (int s = 0; s < 8; s++)
                {
                    float a0 = 2f * Mathf.PI * s / 8 + spin, a1 = 2f * Mathf.PI * (s + 1) / 8 + spin;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    Vector3 b0 = foot + Vector3.up * coreBase + d0 * coreR, b1 = foot + Vector3.up * coreBase + d1 * coreR;
                    Vector3 apex = foot + Vector3.up * height * 0.94f;
                    var deep = new Color(tint.r, tint.g, tint.b, 0.45f);
                    mb.QuadUV(b0, b1, apex, apex, new Vector2(-2f, 0f), new Vector2(-2f, 0f), new Vector2(-2f, 1f), new Vector2(-2f, 1f), deep, deep, deep, deep);
                }
            }

            // a frond's texture coordinates in one of the four sprays of the atlas (tools/treetex.py)
            Vector2 Spray(Vector2 uv, int which) => new Vector2((Mathf.Lerp(0.006f, 0.994f, uv.x) + which % 2) * 0.5f, (Mathf.Lerp(0.006f, 0.994f, uv.y) + which / 2) * 0.5f);

            // whorls of fronds, longest at the bottom; each frond droops and curves down towards its tip
            // (on a grown tree the boughs start above the head of a walker 70 cm tall, who can then pass under them)
            float first = clear > 0f ? height * clear * R(0.9f, 1.1f) : height > 5f ? Mathf.Max(height * R(0.12f, 0.2f), R(1.25f, 1.7f)) : height * R(0.10f, 0.18f), spacing = Mathf.Lerp(0.34f, 0.54f, (height - 4f) / 10f) / Mathf.Max(detail, 0.2f);
            int whorl = 0;
            for (float y = first; y < height * 0.96f; y += spacing * R(0.85f, 1.15f), whorl++)
            {
                float t = (y - first) / (height * 0.96f - first);      // 0 bottom ... 1 top
                // a fuller crown than a straight cone, drawing in to a narrow spire at the top
                // (a pine's crown is widest a third of the way up it, not at its foot, and its boughs hardly droop)
                float reach = (height * 0.36f * (clear > 0f ? Mathf.Pow(1f - t, 0.7f) * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(t / 0.3f)) * 0.78f : Mathf.Pow(1f - t, 0.82f)) + Mathf.Lerp(0.3f, 0.07f, t)) * girth;
                int count = t > 0.88f || detail < 0.7f ? 5 : girth < 0.8f ? random.Next(5, 8) : random.Next(7, 10);      // (each bough fans into three sprays)
                float offset = spin + whorl * 2.39996f;      // golden angle between whorls
                for (int k = 0; k < count; k++)
                {
                    float a = offset + 2f * Mathf.PI * k / count + R(-0.25f, 0.25f);
                    float len = reach * R(0.82f, 1.12f);
                    // radians below horizontal at the base; the youngest shoots, at the top, point upwards
                    // (only a little upward at the top: boughs sweeping up there made the crown a feather duster)
                    float droop = Mathf.Lerp(0.38f, 0.12f, t) * (clear > 0f ? 0.25f : 1f) + (1f - girth) * 0.55f - Mathf.Clamp01((t - 0.72f) / 0.28f) * 0.25f + R(-0.06f, 0.06f);
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 root = foot + Vector3.up * y + dir * trunkR * 0.8f;
                    mb.Tag = boughs != null ? Clump(t, a) : 0;
                    var inner = new Color(tint.r, tint.g, tint.b, 0.25f);
                    var mid = new Color(tint.r, tint.g, tint.b, 0.75f);
                    var outer = new Color(tint.r, tint.g, tint.b, 1f);
                    float widthShare = detail < 0.7f ? 0.78f : 0.66f;
                    if (detail < 0.7f)
                    {
                        Bough(root, dir, len, droop, widthShare, inner, mid, outer, false);
                        continue;
                    }
                    // a bough is not one blade: its main spray reaches two thirds of the way, and from its middle two side
                    // sprays fan out and droop further, each from a different part of the atlas
                    Vector3 joint = Bough(root, dir, len * 0.72f, droop, widthShare * 0.9f, inner, mid, outer, false);
                    // a second, lower layer turned a little aside, so the bough has depth from the side and from below
                    // (a card hung straight down from the bough showed its straight top edge as a spoke)
                    float aside = R(-0.25f, 0.25f);
                    Bough(root + Vector3.down * len * 0.07f, new Vector3(Mathf.Cos(a + aside), 0f, Mathf.Sin(a + aside)), len * 0.62f, droop + 0.14f, widthShare * 0.72f, inner, mid, outer, false);
                    for (int sideSign = -1; sideSign <= 1; sideSign += 2)
                    {
                        float fan = R(0.4f, 0.75f) * sideSign;
                        var sideDir = new Vector3(Mathf.Cos(a + fan), 0f, Mathf.Sin(a + fan));
                        Bough(joint, sideDir, len * R(0.45f, 0.62f), droop + R(0.1f, 0.3f), widthShare * 0.75f, mid, mid, outer, false);
                    }
                }
            }
            mb.Tag = 0;
            // the top: a slim leader up the middle (the core's dark green, not a card) with small whorls of short,
            // nearly level sprays up it, each smaller than the one below, so the crown ends in a narrow spire
            // (a tuft of sprays pointing up read as a feather duster or a palm crown)
            {
                var top = new Color(tint.r, tint.g, tint.b, 1f);
                var leaderColour = new Color(tint.r, tint.g, tint.b, 0.6f);
                float leaderBase = height * 0.86f, leaderR = Mathf.Max(0.025f, trunkR * 0.22f);
                for (int s = 0; s < 6; s++)
                {
                    float a0 = 2f * Mathf.PI * s / 6 + spin, a1 = 2f * Mathf.PI * (s + 1) / 6 + spin;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    Vector3 apex = foot + Vector3.up * height * 1.01f;
                    mb.QuadUV(foot + Vector3.up * leaderBase + d0 * leaderR, foot + Vector3.up * leaderBase + d1 * leaderR, apex, apex,
                        new Vector2(-2f, 0f), new Vector2(-2f, 0f), new Vector2(-2f, 1f), new Vector2(-2f, 1f), leaderColour, leaderColour, leaderColour, leaderColour);
                }
                int whorls = detail >= 0.7f ? 3 : 2;
                for (int w = 0; w < whorls; w++)
                {
                    float f = (float)w / Mathf.Max(1, whorls - 1);
                    int sprays = detail >= 0.7f ? 4 : 3;
                    for (int k = 0; k < sprays; k++)
                    {
                        float a = spin + w * 2.39996f + 2f * Mathf.PI * k / sprays;
                        var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        mb.Tag = boughs != null ? Clump(Mathf.Lerp(0.88f, 0.999f, f), a) : 0;
                        Bough(foot + Vector3.up * height * Mathf.Lerp(0.895f, 0.965f, f), d, height * Mathf.Lerp(0.05f, 0.02f, f), Mathf.Lerp(0.15f, -0.08f, f), 0.5f, top, top, top, false);
                    }
                }
                mb.Tag = 0;
            }

            // One spray along a curving bough from 'from', out along 'dirFlat' and drooping: a shallow roof of two
            // half-cards from one of the atlas's sprays, and with 'hang' a spray hanging under it. Returns the
            // bough's middle, where side sprays can grow.
            Vector3 Bough(Vector3 from, Vector3 dirFlat, float length, float droopBy, float widthShare, Color cInner, Color cMid, Color cOuter, bool hang)
            {
                var side = new Vector3(-dirFlat.z, 0f, dirFlat.x);
                Vector3 p0 = from;
                Vector3 p1 = p0 + (dirFlat * Mathf.Cos(droopBy) + Vector3.down * Mathf.Sin(droopBy)) * length * 0.5f;
                float droop2 = droopBy + 0.32f;
                Vector3 p2 = p1 + (dirFlat * Mathf.Cos(droop2) + Vector3.down * Mathf.Sin(droop2)) * length * 0.5f;
                float width = length * widthShare;
                float roof = R(0.2f, 0.42f);      // how far each half of the spray tilts down from its spine
                Vector3 wingL = (side * Mathf.Cos(roof) + Vector3.down * Mathf.Sin(roof)) * (width * 0.5f);
                Vector3 wingR = (-side * Mathf.Cos(roof) + Vector3.down * Mathf.Sin(roof)) * (width * 0.5f);
                int which = random.Next(4);
                if (boughs != null && mb.Tag != 0) boughs.Add(new FirBough { code = mb.Tag, middle = p1 - foot, length = length });
                for (int half = 0; half < 2; half++)
                {
                    Vector3 w = half == 0 ? wingL : wingR;
                    float v = half == 0 ? 0f : 1f;
                    mb.QuadUV(p0, p1, p1 + w * 0.9f, p0 + w * 0.35f, Spray(new Vector2(0f, 0.5f), which), Spray(new Vector2(0.5f, 0.5f), which), Spray(new Vector2(0.5f, v), which), Spray(new Vector2(0f, v), which), cInner, cMid, cMid, cInner);
                    mb.QuadUV(p1, p2, p2 + w * 0.25f, p1 + w * 0.9f, Spray(new Vector2(0.5f, 0.5f), which), Spray(new Vector2(1f, 0.5f), which), Spray(new Vector2(1f, Mathf.Lerp(0.5f, v, 0.3f)), which), Spray(new Vector2(0.5f, v), which), cMid, cOuter, cOuter, cMid);
                }
                if (hang)
                {
                    // twigs hanging under the bough: a whole spray turned down from its spine, so it has body seen from
                    // the side and from below (its own outline is cut out, so no straight card edge shows)
                    Vector3 down = Vector3.down * width * 0.3f;
                    int other = (which + 1 + random.Next(3)) % 4;
                    mb.QuadUV(p0 - down * 0.15f, p2 - down * 0.15f, p2 + down * 0.7f, p0 + down, Spray(new Vector2(0f, 0.5f), other), Spray(new Vector2(1f, 0.5f), other), Spray(new Vector2(1f, 0.02f), other), Spray(new Vector2(0f, 0.02f), other), cInner, cOuter, cMid, cMid);
                }
                return p1;
            }
        }

        // A bare winter birch added to a mesh being built (use with the BWM/Snowy shader, which lays snow on whatever
        // faces up, so every limb gets a white top): a pale trunk with dark scars, leaning a little; limbs rising
        // steeply and arching out; fine dark twigs hanging from their ends. detail below 0.7 leaves the twigs out
        // (the version for distance).
        public static void AddBirch(MeshBuilder mb, Vector3 foot, float height, int seed, float detail = 1f)
        {
            var random = new System.Random(seed * 6151 + 11);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            Color pale = new Color(R(0.82f, 0.9f), R(0.81f, 0.88f), R(0.74f, 0.82f)), scar = new Color(0.17f, 0.16f, 0.16f), twigColor = new Color(0.30f, 0.19f, 0.17f);
            // a tapered limb from a to b. 'barked': round (smooth normals) and wearing the birch bark texture, mapped in
            // metres (uv.x -10 minus the way round in repeats, uv.y the height over a 0.8 m repeat); otherwise a plain
            // limb in its vertex colour (uv.x -1), for twigs
            void Limb(Vector3 a, Vector3 b, float ra, float rb, int sides, Color ca, Color cb, bool barked = false)
            {
                Vector3 axis = (b - a).normalized;
                Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.95f ? Vector3.right : Vector3.up).normalized;
                Vector3 v = Vector3.Cross(u, axis);
                int round = Mathf.Max(1, Mathf.RoundToInt(2f * Mathf.PI * ra / 0.8f));
                for (int s = 0; s < sides; s++)
                {
                    // turned so that one face looks straight up from a leaning limb: that face takes the snow
                    float turned = Mathf.PI / 2f - Mathf.PI / sides;
                    float a0 = 2f * Mathf.PI * s / sides + turned, a1 = 2f * Mathf.PI * (s + 1) / sides + turned;
                    Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0), d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
                    if (barked)
                    {
                        float u0 = -10f - round * (float)s / sides, u1 = -10f - round * (float)(s + 1) / sides;
                        float v0 = (a.y - foot.y) / 0.8f, v1 = (b.y - foot.y) / 0.8f;
                        mb.QuadUVN(a + d0 * ra, a + d1 * ra, b + d1 * rb, b + d0 * rb, new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1), ca, ca, cb, cb, d0, d1, d1, d0);
                    }
                    else
                    {
                        var plain = new Vector2(-1f, 0f);
                        Color c = Color.Lerp(ca, cb, 0.5f);
                        mb.QuadUV(a + d0 * ra, a + d1 * ra, b + d1 * rb, b + d0 * rb, plain, plain, plain, plain, c, c, c, c);
                    }
                }
            }
            // fine twigs hanging from a limb's end
            void Twigs(Vector3 at, Vector3 dir, int count, float length)
            {
                if (detail < 0.7f) return;
                var flat = new Vector3(dir.x, 0f, dir.z).normalized;
                // each twig is a spray card (tools/treetex.py: fine branching twigs, cut out) reaching out and down from
                // the limb's end, crossed with a second at right angles so it has body from every side
                var white = new Color(1f, 1f, 1f, 1f);
                for (int i = 0; i < count; i++)
                {
                    float turn = R(-1.1f, 1.1f);
                    var outward = Quaternion.Euler(0f, turn * Mathf.Rad2Deg, 0f) * flat;
                    Vector3 reach = (outward * R(0.55f, 0.9f) + Vector3.down * R(0.3f, 0.8f)).normalized * length * R(1.1f, 1.6f);
                    Vector3 across = Vector3.Cross(reach.normalized, Vector3.up).normalized * length * R(0.55f, 0.8f);
                    Vector3 down = Vector3.Cross(across.normalized, reach.normalized) * length * R(0.5f, 0.75f);
                    Vector3 end = at + reach;
                    mb.QuadUV(at - across * 0.15f, end - across, end + across, at + across * 0.15f, new Vector2(0f, 0.42f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.58f), white, white, white, white);
                    mb.QuadUV(at - down * 0.15f, end - down, end + down, at + down * 0.15f, new Vector2(0f, 0.42f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.58f), white, white, white, white);
                }
            }

            // the trunk: leaning and gently curved, pale with dark scars, dark and rough at the foot
            float lean = R(0f, Mathf.PI * 2f), leanBy = height * R(0.02f, 0.09f);
            var leanDir = new Vector3(Mathf.Cos(lean), 0f, Mathf.Sin(lean));
            float baseR = height * 0.011f + 0.045f;
            Vector3 Spine(float t) => foot + Vector3.up * (height * t) + leanDir * (leanBy * t * t) + new Vector3(Mathf.Sin(t * 7f + lean), 0f, Mathf.Cos(t * 5f + lean)) * (height * 0.006f);
            float Radius(float t) => Mathf.Lerp(baseR, 0.018f, Mathf.Pow(t, 0.8f));
            // (the bark texture carries the lenticels and scars; the foot is darkened, as old birches are black and
            // fissured there)
            const int segments = 12;
            Color white = new Color(1f, 1f, 1f, 1f), sooty = new Color(0.32f, 0.3f, 0.29f, 1f);
            Limb(foot + Vector3.down * 0.4f, Spine(0f), baseR * 1.3f, baseR * 1.15f, 12, sooty, sooty, true);
            for (int i = 0; i < segments; i++)
            {
                float t0 = (float)i / segments, t1 = (float)(i + 1) / segments;
                Color c0 = Color.Lerp(sooty, white, Mathf.Clamp01(t0 * 7f)), c1 = Color.Lerp(sooty, white, Mathf.Clamp01(t1 * 7f));
                Limb(Spine(t0), Spine(t1), Radius(t0) * (i == 0 ? 1.1f : 1f), Radius(t1), 12, c0, c1, true);
            }
            Twigs(Spine(1f), Vector3.up + leanDir * 0.3f, 4, height * 0.09f);

            // limbs: rising steeply, arching outwards, each with side branches and hanging twigs
            int limbs = Mathf.RoundToInt(Mathf.Lerp(8f, 14f, Mathf.Clamp01((height - 4f) / 7f)));
            float spin = R(0f, Mathf.PI * 2f);
            for (int k = 0; k < limbs; k++)
            {
                float t = Mathf.Lerp(0.3f, 0.93f, (k + R(0f, 0.8f)) / limbs);
                float a = spin + k * 2.39996f + R(-0.3f, 0.3f);
                var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float length = height * Mathf.Lerp(0.36f, 0.12f, (t - 0.3f) / 0.63f) * R(0.8f, 1.2f);
                float tilt = R(0.35f, 0.7f);      // radians from upright where it leaves the trunk
                Vector3 at = Spine(t);
                float r = Radius(t) * 0.55f;
                // the dark eye where a limb leaves the trunk
                Limb(at, at + (Vector3.up * Mathf.Cos(tilt) + outward * Mathf.Sin(tilt)).normalized * (Radius(t) + 0.05f), r * 1.5f, r * 1.15f, 4, scar, scar);
                const int parts = 5;
                for (int j = 0; j < parts; j++)
                {
                    Vector3 dir = (Vector3.up * Mathf.Cos(tilt) + outward * Mathf.Sin(tilt)).normalized;
                    Vector3 next = at + dir * (length / parts);
                    float r1 = Mathf.Max(0.014f, r * 0.72f);
                    if (j < 2) Limb(at, next, r, r1, 8, white, j == 0 ? white : Color.Lerp(white, twigColor, 0.5f), true);
                    else Limb(at, next, r, r1, 4, Color.Lerp(pale, twigColor, 0.6f), twigColor);
                    // a side branch from each joint, to one side and the other
                    float sideTurn = (j % 2 == 0 ? 1f : -1f) * R(0.5f, 1.0f);
                    Vector3 sideDir = (Quaternion.Euler(0f, sideTurn * Mathf.Rad2Deg, 0f) * outward * Mathf.Sin(tilt + 0.25f) + Vector3.up * Mathf.Cos(tilt + 0.25f)).normalized;
                    float sideLength = length * R(0.3f, 0.45f);
                    Vector3 sideEnd = next + sideDir * sideLength;
                    if (detail >= 0.7f ? j >= 1 : j == 2)
                    {
                        Limb(next, sideEnd, r1 * 0.7f, 0.011f, 3, twigColor, twigColor);
                        Twigs(sideEnd, sideDir, 3, height * 0.1f);
                    }
                    at = next; r = r1; tilt += R(0.07f, 0.2f);
                }
                Twigs(at, outward, 4, height * 0.11f);
            }
        }

        // Draws the needle spray the fir fronds are textured with and saves it as a PNG asset (alpha = the needles'
        // cut-out; colour = dark needles, lighter tips, a brown twig). u runs along the twig, v across it.
        public static Texture2D FirBranchTexture(string assetPath, int size = 512)
        {
            var px = new Color[size * size];
            var random = new System.Random(4242);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            void Dot(float x, float y, float r, Color c)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(x - r)), x1 = Mathf.Min(size - 1, Mathf.CeilToInt(x + r));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(y - r)), y1 = Mathf.Min(size - 1, Mathf.CeilToInt(y + r));
                for (int j = y0; j <= y1; j++)
                    for (int i = x0; i <= x1; i++)
                    {
                        float d = Mathf.Sqrt((i - x) * (i - x) + (j - y) * (j - y));
                        float cover = Mathf.Clamp01(r + 0.5f - d);
                        if (cover <= 0f) continue;
                        Color old = px[j * size + i];
                        px[j * size + i] = new Color(Mathf.Lerp(old.r, c.r, cover), Mathf.Lerp(old.g, c.g, cover), Mathf.Lerp(old.b, c.b, cover), Mathf.Max(old.a, cover));
                    }
            }
            void Line(Vector2 a, Vector2 b, float r0, float r1, Color c0, Color c1)
            {
                int steps = Mathf.CeilToInt((b - a).magnitude / 0.7f) + 1;
                for (int s = 0; s <= steps; s++)
                {
                    float t = (float)s / steps;
                    Vector2 p = Vector2.Lerp(a, b, t);
                    Dot(p.x, p.y, Mathf.Lerp(r0, r1, t), Color.Lerp(c0, c1, t));
                }
            }
            // the frond's outline: widest a little past the middle, narrowing to the tip
            float Half(float u) => size * 0.5f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.08f + u * 0.92f)), 0.6f) * (1f - 0.25f * u);
            var twig = new Color(0.30f, 0.22f, 0.12f);
            // side twigs, each with its own needles
            for (float u = 0.05f; u < 0.95f; u += R(0.085f, 0.13f))
                for (int sideSign = -1; sideSign <= 1; sideSign += 2)
                {
                    float x0 = u * size, y0 = size * 0.5f;
                    float ang = R(0.55f, 0.85f);      // forward angle of the side twig
                    float reach = Half(u) * R(0.6f, 1.0f) / Mathf.Sin(ang);
                    Vector2 start = new Vector2(x0, y0), end = start + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * sideSign) * reach;
                    int needles = Mathf.CeilToInt(reach / 2.6f);
                    for (int n = 0; n < needles; n++)
                    {
                        float t = (float)n / needles;
                        Vector2 at = Vector2.Lerp(start, end, t);
                        float nl = Mathf.Lerp(size * 0.055f, size * 0.03f, t) * R(0.8f, 1.2f);
                        for (int ns = -1; ns <= 1; ns += 2)
                        {
                            float na = ang + ns * R(0.7f, 1.1f) * sideSign;
                            Vector2 tipP = at + new Vector2(Mathf.Cos(na), Mathf.Sin(na) * sideSign) * nl;
                            float shade = R(0.75f, 1.15f);
                            var dark = new Color(0.07f * shade, 0.20f * shade, 0.11f * shade);
                            var light = new Color(0.16f * shade, 0.36f * shade, 0.18f * shade);
                            Line(at, tipP, 1.7f, 0.8f, dark, light);
                        }
                    }
                    Line(start, end, 2.2f, 0.9f, twig, twig * 1.3f);
                }
            Line(new Vector2(0f, size * 0.5f), new Vector2(size * 0.98f, size * 0.5f), 4f, 1.2f, twig, twig);
            // spread colour into the transparent pixels so mipmaps do not fringe dark
            for (int pass = 0; pass < 6; pass++)
                for (int j = 1; j < size - 1; j++)
                    for (int i = 1; i < size - 1; i++)
                    {
                        int k = j * size + i;
                        if (px[k].a > 0.01f) continue;
                        Color sum = Color.clear; int n = 0;
                        foreach (int o in new[] { k - 1, k + 1, k - size, k + size })
                            if (px[o].a > 0.01f || px[o].r + px[o].g > 0f) { sum += px[o]; n++; }
                        if (n > 0) { sum /= n; px[k] = new Color(sum.r, sum.g, sum.b, 0f); }
                    }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            string full = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", assetPath));
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full));
            System.IO.File.WriteAllBytes(full, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEditor.AssetDatabase.ImportAsset(assetPath, UnityEditor.ImportAssetOptions.ForceUpdate);
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(assetPath);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.42f;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        // One of the snow surface maps that tools/snowtex.py writes into Assets/Textures/Snow (bwm.ps1 runs it when
        // they are missing or older than the script), imported for tiling: normals as a normal map, the rest as
        // linear data, with full anisotropic filtering (the ground is mostly seen at a grazing angle). Settings are
        // only re-applied when they differ, so a build does not recompress the maps each time. Null, with a
        // warning, when the file is missing; the shaders then draw plain snow.
        public static Texture2D SnowMap(string file, bool normal)
        {
            string assetPath = "Assets/Textures/Snow/" + file;
            if (!System.IO.File.Exists(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", assetPath))))
            {
                Debug.LogWarning("[BWM] " + assetPath + " is missing: run python tools/snowtex.py (bwm.ps1 build does)");
                return null;
            }
            UnityEditor.AssetDatabase.ImportAsset(assetPath);      // picks up a regenerated file
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(assetPath);
            var type = normal ? UnityEditor.TextureImporterType.NormalMap : UnityEditor.TextureImporterType.Default;
            if (importer.textureType != type || importer.sRGBTexture || !importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Repeat
                || importer.filterMode != FilterMode.Trilinear || importer.anisoLevel != 16 || importer.maxTextureSize != 2048
                || importer.textureCompression != UnityEditor.TextureImporterCompression.CompressedHQ)
            {
                importer.textureType = type;
                importer.sRGBTexture = false;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 16;
                importer.maxTextureSize = 2048;
                importer.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        // One of the tree textures that tools/treetex.py writes into Assets/Textures/Trees (bwm.ps1 build runs it when
        // they are missing or older than the script). 'kind': "color" (sRGB; with 'cutout', its alpha is a cut-out
        // whose coverage the mipmaps keep), "normal", or "data" (linear). Full size (4096 for the fronds), trilinear,
        // anisotropic, high-quality compression; clamped when 'cutout' (the fronds atlas), repeating otherwise (bark).
        public static Texture2D TreeMap(string file, string kind, bool cutout = false)
        {
            string assetPath = "Assets/Textures/Trees/" + file;
            if (!System.IO.File.Exists(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", assetPath))))
            {
                Debug.LogWarning("[BWM] " + assetPath + " is missing: run python tools/treetex.py (bwm.ps1 build does)");
                return null;
            }
            UnityEditor.AssetDatabase.ImportAsset(assetPath);
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(assetPath);
            var type = kind == "normal" ? UnityEditor.TextureImporterType.NormalMap : UnityEditor.TextureImporterType.Default;
            var wrap = cutout ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            bool srgb = kind == "color";
            if (importer.textureType != type || importer.sRGBTexture != srgb || !importer.mipmapEnabled || importer.wrapMode != wrap
                || importer.filterMode != FilterMode.Trilinear || importer.anisoLevel != 8 || importer.maxTextureSize != 4096
                || importer.textureCompression != UnityEditor.TextureImporterCompression.CompressedHQ
                || importer.mipMapsPreserveCoverage != cutout || importer.alphaIsTransparency != cutout)
            {
                importer.textureType = type;
                importer.sRGBTexture = srgb;
                importer.mipmapEnabled = true;
                importer.wrapMode = wrap;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.maxTextureSize = 4096;
                importer.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ;
                importer.mipMapsPreserveCoverage = cutout;
                importer.alphaTestReferenceValue = 0.42f;
                importer.alphaIsTransparency = cutout;
                importer.SaveAndReimport();
            }
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        // Dressed stone on a BWM/Snowy material (tools/stonetex.py's StoneBlocks.png, laid on in world metres from three
        // sides by the shader): for built stone whose upright faces were one flat colour (rail portals, hoods and
        // galleries, mine sheds, plinths). 'amount' 0..1; the shade on it is a neutral grey-blue, not the snow's.
        // ('small': the 512 px copy, for a puzzle's pack: every pack carries its own copy of its textures)
        public static void SetStone(Material m, float amount = 1f, bool small = false)
        {
            string assetPath = small ? "Assets/Textures/Stone/StoneBlocksSmall.png" : "Assets/Textures/Stone/StoneBlocks.png";
            int size = small ? 512 : 2048;
            if (!System.IO.File.Exists(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", assetPath))))
            {
                Debug.LogWarning("[BWM] " + assetPath + " is missing: run python tools/stonetex.py (bwm.ps1 build does)");
                return;
            }
            UnityEditor.AssetDatabase.ImportAsset(assetPath);
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(assetPath);
            if (importer.sRGBTexture || !importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Repeat || importer.filterMode != FilterMode.Trilinear
                || importer.anisoLevel != 8 || importer.maxTextureSize != size || importer.textureCompression != UnityEditor.TextureImporterCompression.CompressedHQ)
            {
                importer.textureType = UnityEditor.TextureImporterType.Default;
                importer.sRGBTexture = false;      // a multiplier around 0.5, not a colour
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.maxTextureSize = size;
                importer.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            m.SetTexture("_StoneTex", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath));
            m.SetFloat("_StoneAmount", amount);
            m.SetFloat("_StoneScale", 4f);
        }

        // The tree textures on a BWM/Fir material: the fronds atlas, and the bark ('bark': "FirBark" or "BirchBark")
        public static void SetTreeMaps(Material m, string bark)
        {
            string sprays = bark == "BirchBark" ? "BirchTwigs" : "FirFronds";      // a birch's cards are sprays of bare twigs
            m.SetTexture("_MainTex", TreeMap(sprays + "_C.png", "color", true));
            m.SetTexture("_FrondNormal", TreeMap(sprays + "_N.png", "normal", true));
            m.SetTexture("_FrondMask", TreeMap(sprays + "_M.png", "data", true));
            m.SetTexture("_BarkTex", TreeMap(bark + "_C.png", "color"));
            m.SetTexture("_BarkNormal", TreeMap(bark + "_N.png", "normal"));
        }

        // The snow surface maps on a material that has them (BWM/Snow, BWM/SnowOverlay): each map the shader asks for
        public static void SetSnowMaps(Material m)
        {
            foreach (string map in new[] { "Wind", "Grain", "Track" })
            {
                if (m.HasProperty("_" + map + "Normal")) m.SetTexture("_" + map + "Normal", SnowMap("Snow" + map + "_N.png", true));
                if (m.HasProperty("_" + map + "Height")) m.SetTexture("_" + map + "Height", SnowMap("Snow" + map + "_H.png", false));
            }
        }

        // ---- decorations ----

        // A string of Christmas lights hung between posts. Each post is (local x, height of the wire there, local z);
        // the wire sags between them with a bulb about every 'spacing' metres. With 'onGround' the heights are above
        // the terrain at each post (use false on a pad). Decoration only: no collisions, except the posts.
        public static Piece LightString(PuzzleBuilder b, string name, IList<Vector3> posts, float sag = 0.4f, float spacing = 0.5f,
            bool onGround = true, bool addPosts = true, int seed = 1, Color[] bulbs = null)
        {
            if (posts.Count < 2) throw new Exception("A light string needs at least two posts");
            Color[] palette = bulbs ?? BulbColors;      // 'bulbs': one colour (warm white festoons) or a set, instead of the Christmas colours
            Transform root = b.Root.transform;
            var tops = new List<Vector3>();      // in the root's local space
            for (int i = 0; i < posts.Count; i++)
            {
                Vector3 world = b.WorldPoint(posts[i].x, posts[i].z, posts[i].y, onGround);
                tops.Add(root.InverseTransformPoint(world));
                bool repeated = false;      // a ring ends where it began: one post there, not two
                for (int j = 0; j < i; j++) if ((posts[j] - posts[i]).sqrMagnitude < 0.01f) repeated = true;
                if (addPosts && !repeated)
                    b.Box(name + " Post " + (i + 1), posts[i].x, posts[i].z, new Vector3(0.1f, posts[i].y + 0.08f, 0.1f), PostColor, 0f, 0f, onGround);
            }

            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var random = new System.Random(seed * 7919 + 17);
            int bulb = 0;
            var spans = new List<(Vector3 a, Vector3 c, Color sum, int bulbs)>();      // for the light the string throws (below)
            for (int i = 0; i + 1 < tops.Count; i++)
            {
                Vector3 a = tops[i], c = tops[i + 1];
                float length = Vector3.Distance(a, c);
                int steps = Mathf.Max(6, Mathf.RoundToInt(length / 0.4f));
                Vector3 Point(float t) => Vector3.Lerp(a, c, t) + Vector3.down * (sag * length / 4f * 4f * t * (1f - t));
                // wire: a thin three-sided tube
                for (int s = 0; s < steps; s++)
                {
                    Vector3 p0 = Point((float)s / steps), p1 = Point((float)(s + 1) / steps);
                    Vector3 along = (p1 - p0).normalized, side = Vector3.Cross(along, Vector3.up).normalized * 0.012f, up = Vector3.up * 0.012f;
                    int v = verts.Count;
                    foreach (Vector3 p in new[] { p0, p1 })
                    {
                        verts.Add(p + up); verts.Add(p - up * 0.5f + side); verts.Add(p - up * 0.5f - side);
                        for (int k = 0; k < 3; k++) { colors.Add(WireColor); uvs.Add(Vector2.zero); }
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        int k2 = (k + 1) % 3;
                        tris.Add(v + k); tris.Add(v + 3 + k); tris.Add(v + k2);
                        tris.Add(v + k2); tris.Add(v + 3 + k); tris.Add(v + 3 + k2);
                    }
                }
                // bulbs: small drops hanging just under the wire
                int count = Mathf.Max(2, Mathf.RoundToInt(length / spacing));
                Color spanSum = Color.black;
                for (int n = 0; n < count; n++) spanSum += palette[(bulb + n) % palette.Length];
                Vector3 dip = Vector3.down * (sag * length / 6f + 0.06f);      // (the bulbs' mean height: the wire dips sag x length / 4 at its middle)
                spans.Add((a + dip, c + dip, spanSum, count));
                for (int n = 0; n < count; n++)
                {
                    Vector3 p = Point((n + 0.5f) / count) + Vector3.down * 0.06f;
                    Color color = palette[bulb++ % palette.Length];
                    float phase = (float)random.NextDouble();
                    int v = verts.Count;
                    const float r = 0.04f, h = 0.065f;
                    Vector3[] shape = { p + Vector3.up * h * 0.6f, p + Vector3.down * h, p + Vector3.right * r, p + Vector3.left * r, p + Vector3.forward * r, p + Vector3.back * r };
                    foreach (Vector3 q in shape) { verts.Add(q); colors.Add(color); uvs.Add(new Vector2(1f, phase)); }
                    int[] faces = { 0, 4, 2, 0, 3, 4, 0, 5, 3, 0, 2, 5, 1, 2, 4, 1, 4, 3, 1, 3, 5, 1, 5, 2 };
                    foreach (int f in faces) tris.Add(v + f);
                }
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Piece piece = b.MeshPiece(name, mesh, b.ShaderMaterial("BWM/FairyLight", "FairyLight"), false);
            AddGlow(b, piece, spans);
            return piece;
        }

        // The light a string throws. The bulbs themselves are only drawn bright; what they light is worked out from
        // these: the string as a few straight stretches (or one point, for a small ring), each an empty object under the
        // string named "String Glow <colour> <bulbs> <length>", at the stretch's middle and turned along it. Winter Walk
        // (IsleGlow.cs) finds them in the game and lights what is near them at night, as long as the string is shown;
        // and the builder keeps them (PuzzleBuilder.Strings), for the island to bake into its ground for far views.
        // A stretch is 8 m at most, so that one point light at its middle can stand for it on the game's own surfaces.
        const float GlowStretch = 8f, GlowBend = 0.5f, GlowSmall = 2f;
        static void AddGlow(PuzzleBuilder b, Piece piece, List<(Vector3 a, Vector3 c, Color sum, int bulbs)> spans)
        {
            if (spans.Count == 0) return;
            Transform root = b.Root.transform;
            var made = new List<(Vector3 a, Vector3 c, Color mean, int bulbs)>();
            // a ring or knot no more than a couple of metres across shines as one point at its middle
            Vector3 middle = Vector3.zero; int all = 0; Color allSum = Color.black;
            foreach (var s in spans) { middle += (s.a + s.c) * 0.5f * s.bulbs; all += s.bulbs; allSum += s.sum; }
            middle /= Mathf.Max(1, all);
            float across = 0f;
            foreach (var s in spans) across = Mathf.Max(across, Mathf.Max((s.a - middle).magnitude, (s.c - middle).magnitude));
            if (across <= GlowSmall) made.Add((middle, middle, allSum / Mathf.Max(1, all), all));
            else
                for (int i = 0; i < spans.Count;)
                {
                    // as many spans in a row as stay within half a metre of the straight line between their ends
                    int j = i;
                    while (j + 1 < spans.Count && (spans[j + 1].a - spans[j].c).sqrMagnitude < 0.01f)
                    {
                        Vector3 from = spans[i].a, to = spans[j + 1].c;
                        if ((to - from).magnitude > GlowStretch) break;
                        bool straight = true;
                        for (int k = i; k <= j && straight; k++)
                        {
                            Vector3 along = (to - from).normalized, joint = spans[k].c - from;
                            if ((joint - along * Vector3.Dot(joint, along)).magnitude > GlowBend) straight = false;
                        }
                        if (!straight) break;
                        j++;
                    }
                    Color sum = Color.black; int bulbs = 0;
                    for (int k = i; k <= j; k++) { sum += spans[k].sum; bulbs += spans[k].bulbs; }
                    // (a single span longer than a stretch is cut into equal parts)
                    int parts = Mathf.Max(1, Mathf.CeilToInt((spans[j].c - spans[i].a).magnitude / GlowStretch));
                    for (int part = 0; part < parts; part++)
                        made.Add((Vector3.Lerp(spans[i].a, spans[j].c, (float)part / parts), Vector3.Lerp(spans[i].a, spans[j].c, (float)(part + 1) / parts),
                            sum / Mathf.Max(1, bulbs), Mathf.Max(1, Mathf.RoundToInt((float)bulbs / parts))));
                    i = j + 1;
                }
            foreach (var m in made)
            {
                Vector3 wa = root.TransformPoint(m.a), wc = root.TransformPoint(m.c);
                Color mean = m.mean;
                float length = (wc - wa).magnitude;
                string hex = Mathf.RoundToInt(Mathf.Clamp01(mean.r) * 255f).ToString("X2") + Mathf.RoundToInt(Mathf.Clamp01(mean.g) * 255f).ToString("X2") + Mathf.RoundToInt(Mathf.Clamp01(mean.b) * 255f).ToString("X2");
                var mark = new GameObject("String Glow " + hex + " " + m.bulbs + " " + length.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                mark.transform.SetParent(piece.Transform, false);
                mark.transform.position = (wa + wc) * 0.5f;
                if (length > 0.05f) mark.transform.rotation = Quaternion.LookRotation((wc - wa) / length);
                b.Strings.Add(new PuzzleBuilder.GlowStretch { a = wa, b = wc, color = mean, bulbs = m.bulbs, piece = piece.Go });
            }
        }

        // A light string round a rectangle (local centre and size), one post at each corner
        public static Piece LightRing(PuzzleBuilder b, string name, float cx, float cz, float sizeX, float sizeZ, float height = 2.6f, bool onGround = true, int seed = 1)
        {
            float hx = sizeX / 2f, hz = sizeZ / 2f;
            var posts = new List<Vector3>
            {
                new Vector3(cx - hx, height, cz - hz), new Vector3(cx, height, cz - hz), new Vector3(cx + hx, height, cz - hz),
                new Vector3(cx + hx, height, cz), new Vector3(cx + hx, height, cz + hz), new Vector3(cx, height, cz + hz),
                new Vector3(cx - hx, height, cz + hz), new Vector3(cx - hx, height, cz), new Vector3(cx - hx, height, cz - hz),
            };
            return LightString(b, name, posts, 0.4f, 0.5f, onGround, true, seed);
        }
    }

    // Collects flat-shaded, vertex-coloured triangles from many objects into one mesh (every triangle has its own
    // three vertices, so each face has its own normal: the low-poly look, and what lets snow settle face by face).
    public sealed class MeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        readonly List<Vector3> normals = new List<Vector3>();      // zero: worked out from the faces
        bool anyNormals;
        readonly List<Vector2> tags = new List<Vector2>();
        bool anyTags;
        // A number the vertices added from now on carry in the second UV channel (0: none, and no channel at all if no
        // vertex has one): a fir's boughs are numbered by the clump of snow they hold (AddFir, BwmFir.shader)
        public int Tag;
        void Tagged(int count)
        {
            if (Tag != 0) anyTags = true;
            for (int i = 0; i < count; i++) tags.Add(new Vector2(Tag, 0f));
        }

        public int VertexCount => verts.Count;

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int v = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
            uvs.Add(Vector2.zero); uvs.Add(Vector2.zero); uvs.Add(Vector2.zero);
            normals.Add(Vector3.zero); normals.Add(Vector3.zero); normals.Add(Vector3.zero);
            Tagged(3);
            tris.Add(v); tris.Add(v + 1); tris.Add(v + 2);
        }

        // A textured quad with its own colour at each corner (smooth-shaded: its two triangles share vertices)
        public void QuadUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color ca, Color cb, Color cc, Color cd)
        {
            int v = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
            colors.Add(ca); colors.Add(cb); colors.Add(cc); colors.Add(cd);
            normals.Add(Vector3.zero); normals.Add(Vector3.zero); normals.Add(Vector3.zero); normals.Add(Vector3.zero);
            Tagged(4);
            tris.Add(v); tris.Add(v + 2); tris.Add(v + 1);
            tris.Add(v); tris.Add(v + 3); tris.Add(v + 2);
        }

        // A textured triangle (flat-shaded, one colour)
        public void TriUV(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Color color)
        {
            int v = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
            uvs.Add(ua); uvs.Add(ub); uvs.Add(uc);
            normals.Add(Vector3.zero); normals.Add(Vector3.zero); normals.Add(Vector3.zero);
            Tagged(3);
            tris.Add(v); tris.Add(v + 1); tris.Add(v + 2);
        }

        // A triangle with its own colour at each corner (a grass blade dark at its root and pale at its tip)
        public void TriColors(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            int v = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            colors.Add(ca); colors.Add(cb); colors.Add(cc);
            uvs.Add(Vector2.zero); uvs.Add(Vector2.zero); uvs.Add(Vector2.zero);
            normals.Add(Vector3.zero); normals.Add(Vector3.zero); normals.Add(Vector3.zero);
            Tagged(3);
            tris.Add(v); tris.Add(v + 1); tris.Add(v + 2);
        }

        // ...with a normal given at each corner (smooth round surfaces: trunks and limbs)
        public void QuadUVN(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color ca, Color cb, Color cc, Color cd, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
        {
            int start = verts.Count;
            QuadUV(a, b, c, d, ua, ub, uc, ud, ca, cb, cc, cd);
            normals[start] = na.normalized; normals[start + 1] = nb.normalized; normals[start + 2] = nc.normalized; normals[start + 3] = nd.normalized;
            anyNormals = true;
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Tri(a, c, b, color);
            Tri(a, d, c, color);
        }

        public Mesh ToMesh(bool tangents = false)
        {
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            if (anyTags) mesh.SetUVs(1, tags);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            if (anyNormals)
            {
                Vector3[] worked = mesh.normals;
                for (int i = 0; i < worked.Length; i++) if (normals[i] != Vector3.zero) worked[i] = normals[i];
                mesh.normals = worked;
            }
            if (tangents) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
