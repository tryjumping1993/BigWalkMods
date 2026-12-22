// Ready-made things for puzzle definitions: shapes built in code, and the winter edition's decorations.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bwm
{
    public static partial class Kit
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

        // Snow lying on one slope of a roof, with body (2026-12-21; the user: "the snow and fire effects can be made much
        // more striking and believable"). Until then a roof's snow was its face painted white: it ended on the face's
        // edge with no thickness, and players, whose eyes are 1.35 m up, look at eaves edge-on. This is a blanket 'thick'
        // deep over the slope (lumpy by a fifth, rolled off to nothing at the gable ends, level with the other slope's at
        // the ridge) that ends at the eave in a rounded nose hanging 5 to 12 cm past the edge, unevenly, and tucked back
        // under to the edge: a white rim against the sky and the dark wall, with a shadowed underside.
        // 'eave0'..'eave1': the eave's edge; 'upSlope': from the eave up the roof (unit); 'normal': the slope's own;
        // 'slopeLen': eave to ridge along the slope. Both slopes of a roof take the same 'seed' and eave ends in the same
        // order (so their ridge rows meet) and 'side' -1 and 1.
        // It goes into the building's own mesh and BWM/Snowy material, drawn only (no collider). Each point's normal is
        // its way from the roof and its first UV channel is (-555 less how near the rim it is, how far from the roof), by
        // which BWM/Snowy knows it (BwmSnowyPlace): all snow whatever way it faces; in a thaw it sinks onto the roof and
        // opens in patches once it is thin, where the roof's own snow has gone; a burnt building has none (the snow line
        // BuildingFire sets); Winter Walk's SnowThings.RoofSnow scales it live. No random number is drawn (its own hash):
        // everything a cabin makes after its roof, and the files the island writes, stay as they were.
        public static void AddRoofSnow(MeshBuilder mb, Vector3 eave0, Vector3 eave1, Vector3 upSlope, Vector3 normal, float slopeLen, float thick, int seed, int side)
        {
            Vector3 alongEave = eave1 - eave0;
            float eaveLen = alongEave.magnitude;
            if (eaveLen < 0.5f || slopeLen < 0.3f || thick <= 0f) return;
            alongEave /= eaveLen; upSlope = upSlope.normalized; normal = normal.normalized;
            int nz = Mathf.Max(6, Mathf.RoundToInt(eaveLen / 0.3f)), ns = Mathf.Max(4, Mathf.RoundToInt(slopeLen / 0.45f));
            const int Nose = 4;      // rows round the lip: tucked under the edge, three round the nose; then ns + 1 up the slope
            int rows = Nose + ns + 1;
            float Hash(int a, int b)
            {
                unchecked
                {
                    uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(seed * 83492791);
                    h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                    return (h & 0xFFFFFFu) / 16777216f;
                }
            }
            float Value(float x, float y)      // smooth noise 0..1, a lattice point a unit
            {
                int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                float fx = x - ix, fy = y - iy;
                fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
                return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx), Mathf.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx), fy);
            }
            float Lump(float x, float y) => Value(x / 0.9f, y / 0.9f) * 0.67f + Value(x / 0.35f + 11f, y / 0.35f + 5f) * 0.33f;      // (lumps of 0.9 m and of 0.35 m)
            float RollOff(float x) { x = Mathf.Clamp01(x); return Mathf.Sqrt(1f - (1f - x) * (1f - x)); }
            var points = new Vector3[rows * (nz + 1)]; var ways = new Vector3[points.Length]; var marks = new Vector2[points.Length]; var whites = new Color[points.Length];
            var white = new Color(0.96f, 0.97f, 1f, 1f);
            for (int j = 0; j <= nz; j++)
            {
                float z = eaveLen * j / nz, rake = Mathf.Min(z, eaveLen - z);
                float gable = RollOff(rake / (thick * 1.6f));                              // rolled off at the gable ends
                float lip = (0.05f + 0.07f * Lump(z * 1.7f, 31f)) * gable;                 // the nose hangs unevenly
                float deepAtEave = thick * (0.82f + 0.36f * Lump(z, side * 17f)) * gable;
                Vector3 onEave = eave0 + alongEave * z;
                for (int r = 0; r < rows; r++)
                {
                    Vector3 onRoof, off;
                    float rim;
                    if (r < Nose)
                    {
                        // the lip: from just under the eave's edge, round the nose, to the blanket's top over the edge
                        onRoof = onEave; rim = 1f;
                        int turnsLeft = Nose - r;      // 4 at the tucked edge .. 1 just short of the top
                        if (turnsLeft == Nose) off = -normal * 0.01f;
                        else
                        {
                            float th = turnsLeft * 50f * Mathf.Deg2Rad;
                            off = normal * (deepAtEave * 0.5f * (1f + Mathf.Cos(th))) - upSlope * (Mathf.Sin(th) * (deepAtEave * 0.5f + lip));
                        }
                    }
                    else
                    {
                        float s = slopeLen * (r - Nose) / ns;      // up the slope from the eave
                        onRoof = onEave + upSlope * s;
                        // (the ridge row stands straight up, by a number both slopes share: their crests are one line)
                        off = r == rows - 1 ? Vector3.up * (thick * (0.82f + 0.36f * Lump(z, 999f)) * gable) : normal * (thick * (0.82f + 0.36f * Lump(z, s + side * 17f)) * gable);
                        rim = 1f - Mathf.Clamp01(Mathf.Min(s, rake) / (thick * 1.6f));
                    }
                    int g = j * rows + r;
                    points[g] = onRoof + off; ways[g] = off; marks[g] = new Vector2(-555f - 0.9f * rim, off.magnitude); whites[g] = white;
                }
            }
            mb.GridUVN(points, marks, whites, ways, nz, rows - 1);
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

        // A bulb of a light set that is not on a string of Kit.LightString's (a garland's, a tree's): a small faceted drop
        // about 'middle', into a mesh drawn with BWM/FairyLight, whose kind 2 it is: glass round a white-hot heart, steady
        // or a twinkle bulb, dimmer by day, never under a pixel on screen (2026-12-21; until then such bulbs were AddGlow's
        // boxes: flat squares of one colour that breathed). 'code': its place along its set (a whole number) plus the set's
        // programme over four (0 steady with twinkle bulbs, 1 a swell along it, 2 odd and even by turns): BwmBulb.hlsl
        public static void AddBulb(MeshBuilder glow, Vector3 middle, float radius, Color color, float phase, float code = 0f)
        {
            Vector3[] shape =
            {
                middle + Vector3.up * radius, middle + Vector3.down * (radius * 1.6f), middle + Vector3.right * radius,
                middle + Vector3.left * radius, middle + Vector3.forward * radius, middle + Vector3.back * radius,
            };
            int[] faces = { 0, 4, 2, 0, 3, 4, 0, 5, 3, 0, 2, 5, 1, 2, 4, 1, 4, 3, 1, 3, 5, 1, 5, 2 };
            float own = phase - Mathf.Floor(phase);
            for (int f = 0; f < faces.Length; f += 3) glow.BulbTri(middle, shape[faces[f]], shape[faces[f + 1]], shape[faces[f + 2]], own, code, color);
        }

        // Glass that knows where it is (2026-12-21, the final review of the lights: "Lanterns, windows and flames are flat
        // boxes", "Glass is lit the same at noon and at midnight, and comes on never"): the four upright faces of a box, each
        // a pane of BWM/FairyLight's, which draws by 'kind': 3 a window seen from outside (the room's lamp behind it,
        // brightest low and in the middle; it comes on at its own moment of the dusk and keeps a share by day), 4 a
        // lantern's glass (frosted, with the flame where the real one at the box's middle would be seen through each pane;
        // on at dusk, unlit by day; 'always': lit at any hour, for one under a roof), 5 a window seen from inside (daylight
        // by day, dark by night). No lid and no floor: a lantern's are behind its cap and base, a window's inside its wall.
        public static void AddPanes(MeshBuilder glow, Vector3 centre, Vector3 size, float yaw, Color color, float phase, float kind, bool always = false)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 h = size * 0.5f, X = turn * Vector3.right, Z = turn * Vector3.forward, U = Vector3.up;
            float mark = phase - Mathf.Floor(phase) + (always ? 2f : 0f);
            void Face(Vector3 n, float off, float halfWide)
            {
                // (the shader works the same 'across' out from the face's normal: cross(up, normal))
                Vector3 across = Vector3.Cross(U, n), c = centre + n * off;
                glow.QuadPane(c - across * halfWide - U * h.y, c + across * halfWide - U * h.y, c + across * halfWide + U * h.y, c - across * halfWide + U * h.y, kind, mark, color, halfWide, h.y);
            }
            Face(Z, h.z, h.x); Face(-Z, h.z, h.x); Face(X, h.x, h.z); Face(-X, h.x, h.z);
        }

        // A solid part of a cabin, for whoever builds it to make a collider of: a box (middle, size, turn), as 'foot' is given
        public struct CabinBox { public Vector3 centre, size; public Quaternion turn; }
        // What a cabin has inside, for whoever builds it: its solid parts, where to sit (point on the seat's top, yaw)
        // and where its lamp hangs
        public sealed class CabinInside
        {
            public readonly List<CabinBox> boxes = new List<CabinBox>();
            public readonly List<(Vector3 at, float yaw, int pose, float ahead)> seats = new List<(Vector3, float, int, float)>();      // (pose, ahead: SeatBody's)
            public Vector3 lamp, fire;
            public readonly List<Vector3> more = new List<Vector3>();      // a big house's other lamps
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
            foreach (var (at, yaw, pose, ahead) in inside.seats)
            {
                var seat = new Piece(new GameObject("Cabin Seat " + name + " " + (++s)));
                seat.Transform.SetParent(b.Root.transform, false);
                seat.Transform.position = rootPos + at;
                seat.Transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                b.AddScript(seat, "PuzzleSeat");
                SeatBody(seat, pose, 0f, ahead);
                SeatClick(seat, 0.6f, 0.6f);
            }
            var lamp = new GameObject("Room Light Cabin " + name + " FFC98A 7.0 1.7");
            lamp.transform.SetParent(b.Root.transform, false);
            lamp.transform.position = rootPos + inside.lamp;
            var fire = new GameObject("Room Light Cabin " + name + " Hearth FF8A3C 5.0 1.6");
            fire.transform.SetParent(b.Root.transform, false);
            fire.transform.position = rootPos + inside.fire;
            FitCabinFire(b, inside, name, rootPos);      // (fire) the hearth's flames, candles and coals, and where its chimney smokes (Kit.Cabin.cs)
            for (int k = 0; k < inside.more.Count; k++)
            {
                var also = new GameObject("Room Light Cabin " + name + " " + (char)('B' + k) + " FFC98A 7.5 1.6");
                also.transform.SetParent(b.Root.transform, false);
                also.transform.position = rootPos + inside.more[k];
            }
        }

        // A lantern on a post beside a trail: a dark iron post with a warm glowing lamp under a little snow-capped hood.
        // Its iron is as it always was (four boxes: some puzzles' lantern meshes are their colliders); its glass is four
        // panes with a flame in them, on at dusk (2026-12-21: it was one box that glowed the same at noon and at midnight)
        public static void AddLantern(MeshBuilder mb, MeshBuilder glow, Vector3 foot, int seed)
        {
            var iron = new Color(0.12f, 0.12f, 0.13f);
            AddBox(mb, foot + Vector3.down * 0.4f, new Vector3(0.11f, 2.4f, 0.11f), iron);
            AddBox(mb, foot + Vector3.up * 2.42f, new Vector3(0.42f, 0.08f, 0.42f), iron);       // hood, takes snow
            AddBox(mb, foot + Vector3.up * 1.92f, new Vector3(0.34f, 0.05f, 0.34f), iron);
            AddPanes(glow, foot + Vector3.up * 2.18f, new Vector3(0.26f, 0.42f, 0.26f), 0f, new Color(1f, 0.78f, 0.42f), (seed * 0.618f) % 1f, 4f);
        }

        // The same lantern drawn in detail, for meshes that are only drawn (the island's trail lanterns: the most-seen
        // lamp on the island, at eye height beside every path): a turned iron post on a spreading foot, a collar, a framed
        // head of four corner rods between a base and an eave, a hipped cap with a ball. The same foot, the same height and
        // the light at the same 2.18 m as AddLantern's, so the lamp's place, its pool and its point do not move. It draws no
        // random number. (2026-12-21, the final review of the lights: "four boxes with a uniformly glowing brick for glass".)
        public static void AddFineLantern(MeshBuilder mb, MeshBuilder glow, Vector3 foot, int seed)
        {
            var iron = new Color(0.12f, 0.12f, 0.13f);
            Vector3 U = Vector3.up;
            float yaw = (seed * 47) % 90;
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Shapes.Cyl(mb, foot - U * 0.4f, foot + U * 0.16f, 0.11f, 0.085f, iron, 8, false, false);      // the foot, into the snow
            Shapes.Cyl(mb, foot + U * 0.16f, foot + U * 0.22f, 0.085f, 0.05f, iron, 8, false, false);
            Shapes.Cyl(mb, foot + U * 0.22f, foot + U * 1.86f, 0.05f, 0.036f, iron, 8, false, false);     // the post, tapering
            Shapes.Torus(mb, foot + U * 1.2f, U, 0.05f, 0.012f, iron, 8, 3);                               // a collar
            Shapes.Cyl(mb, foot + U * 1.86f, foot + U * 1.93f, 0.036f, 0.13f, iron, 8, false, false);     // spreading to the lamp's base
            Shapes.Bevel(mb, foot + U * 1.945f, new Vector3(0.31f, 0.03f, 0.31f), 0.006f, iron, turn);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })                                                        // four corner rods
                    Shapes.Bevel(mb, foot + U * 2.18f + turn * new Vector3(sx * 0.128f, 0f, sz * 0.128f), new Vector3(0.016f, 0.44f, 0.016f), 0f, iron, turn);
            Shapes.Bevel(mb, foot + U * 2.41f, new Vector3(0.36f, 0.025f, 0.36f), 0.006f, iron, turn);    // the eave, which takes the snow
            // a hipped cap: four faces from the eave's corners to a point, each with corners of its own (wound to face out
            // and up: MeshBuilder.Tri's normal is cross(b - a, c - a))
            Vector3 apex = foot + U * 2.6f;
            var eave = new Vector3[4];
            for (int k = 0; k < 4; k++) eave[k] = foot + U * 2.42f + turn * new Vector3(k == 0 || k == 3 ? -0.17f : 0.17f, 0f, k < 2 ? -0.17f : 0.17f);
            for (int k = 0; k < 4; k++) mb.Tri(eave[k], apex, eave[(k + 1) % 4], iron);
            Shapes.Ball(mb, apex + U * 0.03f, 0.028f, iron, 6, 3);
            AddPanes(glow, foot + U * 2.18f, new Vector3(0.24f, 0.42f, 0.24f), yaw, new Color(1f, 0.78f, 0.42f), (seed * 0.618f) % 1f, 4f);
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
        // ---- where a seated player's body goes (2026-12-16) ----
        // The game's players are balls, and the bottom one, 0.225 m in radius, is what sits. A pose puts its middle BEHIND the
        // sitting point and a little under it (measured in the game for the two kinds of pose used here: 0.31 m behind for a
        // chair's, 0.42 for the chairlift's), so with the point over a seat's middle every rider of ours sat inside the seat's
        // back or behind it, and on the mantrips, gondola cabins and lift chairs hung a hand's breadth over the cushion as well.
        // The rider never knew, their eyes being where the body is; everyone else saw it (and the trailer's camera).
        // SeatBody puts the body where it belongs: 'top' is the cushion's top above the seat's own point, 'ahead' where the
        // body's middle goes along the seat's facing (BodyR in front of a back's face; 0 over a stool). A chair's pose (0)
        // lounges, one knee drawn up; the chairlift's two (12 and 13, a hand out to the left or to the right) let both legs
        // hang, the feet 0.55 m under the body's middle and as far ahead: for a lift, and for a seat at a table.
        public const float BodyR = 0.225f;
        public static void SeatBody(Piece seat, int pose, float top = 0f, float ahead = 0f)
        {
            Vector3 body = pose == 0 ? new Vector3(0f, -0.147f, -0.310f) : new Vector3(0f, -0.080f, -0.418f);      // from the sitting point
            seat.Set("PuzzleSeat", "pose", pose);
            seat.Set("PuzzleSeat", "seatOffset", new Vector3(0f, top + BodyR - 0.015f, ahead) - body);
        }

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

        // the boxes AddBox lays while a puzzle records them (null: not recording)
        public static List<(Vector3 foot, Vector3 size, Color c, float yaw)> Recording;
        public static void AddBox(MeshBuilder mb, Vector3 foot, Vector3 size, Color color, float yaw = 0f)
        {
            if (Recording != null) Recording.Add((foot, size, color, yaw));      // (Buildings.Hand.Boxes: a puzzle's walls as it laid them)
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

        // A five-pointed star standing upright, facing along z (a tree-topper). 'glow' 0..1: a star that shines, into a mesh
        // of its own drawn with StarGlow's material (the number is its own phase); under 0, as ever: a painted star, lit
        // only by what is near it (2026-12-21, the final review of the lights: "The stars do not shine": at night the top of
        // the Christmas tree was dark, and the mountain that is strung like a Christmas tree had no star)
        public static void AddStar(MeshBuilder mb, Vector3 centre, float radius, float thickness, Color color, float glow = -1f)
        {
            var rim = new Vector3[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + 2f * Mathf.PI * i / 10f, r = i % 2 == 0 ? radius : radius * 0.42f;
                rim[i] = centre + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            }
            Vector3 front = centre + Vector3.back * thickness, back = centre + Vector3.forward * thickness;
            var lit = new Vector2(1f, Mathf.Clamp01(glow));      // (BWM/FairyLight: uv.x 1 glows, uv.y its phase)
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = rim[i], c = rim[(i + 1) % 10];
                if (glow >= 0f) { mb.TriUV(front, a, c, lit, lit, lit, color); mb.TriUV(back, c, a, lit, lit, lit, color * 0.85f); }
                else { mb.Tri(front, a, c, color); mb.Tri(back, c, a, color * 0.85f); }
            }
        }

        // The material of a star that shines (AddStar with 'glow'): BWM/FairyLight's glow drawn as a bulb is, so its
        // facets flash white as they turn to the eye, it is dimmer by day and it glints in the sun. No shadow is cast.
        public static Material StarGlow(PuzzleBuilder b) => b.ShaderMaterial("BWM/FairyLight", "Star Glow", m =>
        {
            m.SetFloat("_Glow", 2.2f); m.SetFloat("_Twinkle", 0.05f); m.SetFloat("_Speed", 1.3f);
            m.SetFloat("_Heart", 1f); m.SetFloat("_Core", 1.4f); m.SetFloat("_DayShare", 0.45f);
        });

        // A light's flare for BWM/TinyLight: one square that the shader turns to the camera. 'order' 0..1: when in the dusk it
        // comes on (between the material's _OnFirst and _OnLast); 'code': how it behaves in time (0.75: as a flame, steady
        // with a slight scintillation: BwmBulb.hlsl)
        public static Mesh Flare(Vector3 at, Color color, float order = 1f, float phase = 0.37f, float code = 0.75f)
        {
            var c = new Color(color.r, color.g, color.b, order);
            var own = new Vector2(phase, code);
            var mesh = new Mesh();
            mesh.SetVertices(new List<Vector3> { at, at, at, at });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) });
            mesh.SetUVs(1, new List<Vector2> { own, own, own, own });
            mesh.SetColors(new List<Color> { c, c, c, c });
            mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.bounds = new Bounds(at, Vector3.one * 60f);      // (every point is at its middle: the shader draws it metres wide)
            return mesh;
        }

        // The light of a star that shines: a flare at its middle ('local': in the pack's root's own frame, as the star's
        // mesh is; 'starRadius': the star's own), a small hot point in a halo and rays that reach 'halo' m. Never under a
        // pixel or two, so from across the island and from the mainland the star is a point with rays; it comes on after the
        // last of the island's bulbs at dusk (the summit's is the last light of all) and is the first to go at dawn. Not
        // shown by day.
        public static Piece StarFlare(PuzzleBuilder b, string name, Vector3 local, float starRadius, float halo)
        {
            Piece flare = b.MeshPiece(name, Flare(local, new Color(1f, 0.86f, 0.5f)), b.ShaderMaterial("BWM/TinyLight", name, m =>
            {
                // (the hot point is small beside the star: from under it the star itself is what is seen, in its halo)
                m.SetFloat("_Size", starRadius * 0.16f); m.SetFloat("_Halo", halo); m.SetFloat("_Glow", 2.2f); m.SetFloat("_Core", 2f); m.SetFloat("_HaloGlow", 0.5f);
                m.SetFloat("_Rays", 0.9f); m.SetFloat("_Twinkle", 0f); m.SetFloat("_Day", 0f); m.SetFloat("_FarKeep", 0.8f);
                m.SetFloat("_MinPx", Mathf.Lerp(1.6f, 2.2f, Mathf.InverseLerp(0.9f, 2.5f, starRadius)));      // (the larger star from further off)
                // (a full blizzard by day lights the island's lights half way, 0.5: the star must be on by then too)
                m.SetFloat("_OnFirst", 0.455f); m.SetFloat("_OnLast", 0.455f);
                m.SetFloat("_Pull", starRadius * 1.25f);      // in front of the star's own points
            }), false);
            flare.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return flare;
        }

        // A snow-laden fir added to a mesh being built (use with the BWM/Fir shader and SetTreeMaps; build its mesh
        // with ToMesh(true), for the tangents its normal maps need): a trunk
        // and whorls of drooping branch fronds, each frond a shallow roof of two cards so it has a top for snow to
        // lie on and an underside that stays dark. Vertex colour: rgb tints the tree, alpha is 1 at the crown's
        // surface and 0 deep inside it. uv.x below 0 marks bark. girth below 1 makes a slim spruce: a narrow crown of
        // fewer, more drooping boughs. clear above 0 makes a pine: that share of the height is bare trunk, with a
        // shorter, broader crown above it that a walker passes under.
        public const int FirSectors = 5, FirTiers = 6;
        public const float LowSprays = 3.4f;      // sprays whose tip is lower than this have points enough to bend round a player
        // A spray of a fir whose boughs are numbered: its clump of snow, its middle and length, its own number (from 1, in
        // the order they are made, from the bottom whorl up), the bough it belongs to and which of its parts it is (0 the
        // main spray, 1 the lower layer, 2 and 3 the side sprays), and where it starts and ends
        public struct FirBough { public int code; public Vector3 middle; public float length; public int id, bough, part; public Vector3 start, tip; }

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
            // (the near version of a numbered fir: each spray carries its number and how it lies about its stem, so Winter
            // Walk's TreeSway can bend it: BwmCanopy.hlsl)
            bool bends = boughs != null && detail >= 0.7f;
            int sprayCount = 0, boughNo = -1;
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
                    boughNo++;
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
                    Vector3 joint = Bough(root, dir, len * 0.72f, droop, widthShare * 0.9f, inner, mid, outer, false, 0);
                    // a second, lower layer turned a little aside, so the bough has depth from the side and from below
                    // (a card hung straight down from the bough showed its straight top edge as a spoke)
                    float aside = R(-0.25f, 0.25f);
                    Bough(root + Vector3.down * len * 0.07f, new Vector3(Mathf.Cos(a + aside), 0f, Mathf.Sin(a + aside)), len * 0.62f, droop + 0.14f, widthShare * 0.72f, inner, mid, outer, false, 1);
                    for (int sideSign = -1; sideSign <= 1; sideSign += 2)
                    {
                        float fan = R(0.4f, 0.75f) * sideSign;
                        var sideDir = new Vector3(Mathf.Cos(a + fan), 0f, Mathf.Sin(a + fan));
                        Bough(joint, sideDir, len * R(0.45f, 0.62f), droop + R(0.1f, 0.3f), widthShare * 0.75f, mid, mid, outer, false, sideSign < 0 ? 2 : 3);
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
                        boughNo++;
                        Bough(foot + Vector3.up * height * Mathf.Lerp(0.895f, 0.965f, f), d, height * Mathf.Lerp(0.05f, 0.02f, f), Mathf.Lerp(0.15f, -0.08f, f), 0.5f, top, top, top, false);
                    }
                }
                mb.Tag = 0;
            }

            // One spray along a curving bough from 'from', out along 'dirFlat' and drooping: a shallow roof of two
            // half-cards from one of the atlas's sprays, and with 'hang' a spray hanging under it. Returns the
            // bough's middle, where side sprays can grow.
            Vector3 Bough(Vector3 from, Vector3 dirFlat, float length, float droopBy, float widthShare, Color cInner, Color cMid, Color cOuter, bool hang, int part = 0)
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
                if (boughs != null && mb.Tag != 0) boughs.Add(new FirBough { code = mb.Tag, middle = p1 - foot, length = length, id = ++sprayCount, bough = boughNo, part = part, start = p0 - foot, tip = p2 - foot });
                if (bends)
                {
                    // A bending spray: each half a ribbon whose points share their normals, each with how far along the
                    // stem it is (0..1) and its way from the stem. Sprays a player can touch have twice the points each way,
                    // or a bent one shows as two flat cards
                    bool low = p2.y - foot.y < LowSprays;
                    int along = low ? 4 : 2, across = low ? 2 : 1;
                    mb.SprayNo = sprayCount;
                    for (int half = 0; half < 2; half++)
                    {
                        Vector3 w = half == 0 ? wingL : wingR;
                        float v = half == 0 ? 0f : 1f;
                        var grid = new Vector3[(along + 1) * (across + 1)]; var gridUV = new Vector2[grid.Length]; var gridColour = new Color[grid.Length]; var gridFrame = new Vector4[grid.Length];
                        for (int i = 0; i <= along; i++)
                        {
                            float s = (float)i / along, inHalf = s <= 0.5f ? s * 2f : s * 2f - 1f;
                            Vector3 stem = s <= 0.5f ? Vector3.Lerp(p0, p1, inHalf) : Vector3.Lerp(p1, p2, inHalf);
                            Vector3 edge = w * (s <= 0.5f ? Mathf.Lerp(0.35f, 0.9f, inHalf) : Mathf.Lerp(0.9f, 0.25f, inHalf));
                            float edgeV = s <= 0.5f ? v : Mathf.Lerp(v, Mathf.Lerp(0.5f, v, 0.3f), inHalf);
                            Color c = s <= 0.5f ? Color.Lerp(cInner, cMid, inHalf) : Color.Lerp(cMid, cOuter, inHalf);
                            for (int j = 0; j <= across; j++)
                            {
                                float q = (float)j / across;
                                int g = i * (across + 1) + j;
                                grid[g] = stem + edge * q; gridUV[g] = Spray(new Vector2(s, Mathf.Lerp(0.5f, edgeV, q)), which); gridColour[g] = c;
                                gridFrame[g] = new Vector4(s, edge.x * q, edge.y * q, edge.z * q);
                            }
                        }
                        mb.Ribbon(grid, gridUV, gridColour, gridFrame, along, across);
                    }
                    mb.SprayNo = 0;
                    return p1;
                }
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
            // (2026-12-21) The ground's two newer maps: the wind map's horizons (a low sun's shadows from its ridges) and
            // the drifts (the scale the shader used to make from value noise). A material without them shows a default
            // texture, whose values mean nothing ("black" has an alpha of 1: a horizon), so the shader is told which of
            // its maps are real: _MapsOn x horizons, y drifts, z the crust's height, w the wind map's height.
            Texture2D horizons = null, drifts = null;
            if (m.HasProperty("_WindHorizon")) { horizons = SnowMap("SnowWind_O.png", false); m.SetTexture("_WindHorizon", horizons); }
            if (m.HasProperty("_MacroMap")) { drifts = SnowMap("SnowMacro.png", false); m.SetTexture("_MacroMap", drifts); }
            if (m.HasProperty("_MapsOn"))
                m.SetVector("_MapsOn", new Vector4(horizons != null ? 1f : 0f, drifts != null ? 1f : 0f,
                    m.HasProperty("_GrainHeight") && m.GetTexture("_GrainHeight") != null ? 1f : 0f,
                    m.HasProperty("_WindHeight") && m.GetTexture("_WindHeight") != null ? 1f : 0f));
        }

        // ---- decorations ----

        // A string of Christmas lights hung between posts. Each post is (local x, height of the wire there, local z);
        // the wire sags between them with a bulb about every 'spacing' metres. With 'onGround' the heights are above
        // the terrain at each post (use false on a pad). Decoration only: no collisions, except the posts.
        // 'programme': what the set does (BwmBulb.hlsl): 0 steady with a few twinkle bulbs, 1 a swell that runs along the
        // string from its first post to its last, 2 odd and even bulbs by turns; under 0, by the seed: three strings in
        // five steady, one a swell, one by turns (a seed of 1, which most strings have, is steady).
        public static Piece LightString(PuzzleBuilder b, string name, IList<Vector3> posts, float sag = 0.4f, float spacing = 0.5f,
            bool onGround = true, bool addPosts = true, int seed = 1, Color[] bulbs = null, int programme = -1)
        {
            if (posts.Count < 2) throw new Exception("A light string needs at least two posts");
            // (no draw from 'random' below: the bulbs' phases stay as they were)
            int[] bySeed = { 0, 0, 0, 1, 2 };
            if (programme < 0) programme = bySeed[Mathf.Abs((seed * 7919 + 17) % 5)];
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
            var own = new List<Vector4>();      // a bulb's vertex: the way to it from the bulb's middle, and the bulb's code (BWM/FairyLight's kind 2); the wire: nothing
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
                        for (int k = 0; k < 3; k++) { colors.Add(WireColor); uvs.Add(Vector2.zero); own.Add(Vector4.zero); }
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
                    float code = bulb + 0.25f * programme;      // its place along the string, and the string's programme
                    Color color = palette[bulb++ % palette.Length];
                    float phase = (float)random.NextDouble();
                    int v = verts.Count;
                    const float r = 0.04f, h = 0.065f;
                    Vector3[] shape = { p + Vector3.up * h * 0.6f, p + Vector3.down * h, p + Vector3.right * r, p + Vector3.left * r, p + Vector3.forward * r, p + Vector3.back * r };
                    foreach (Vector3 q in shape) { verts.Add(q); colors.Add(color); uvs.Add(new Vector2(2f, phase)); own.Add(new Vector4(q.x - p.x, q.y - p.y, q.z - p.z, code)); }
                    int[] faces = { 0, 4, 2, 0, 3, 4, 0, 5, 3, 0, 2, 5, 1, 2, 4, 1, 4, 3, 1, 3, 5, 1, 5, 2 };
                    foreach (int f in faces) tris.Add(v + f);
                }
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(2, own);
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
        readonly List<Vector4> frames = new List<Vector4>();
        bool anyFrames;
        // With the tag, a fir's spray's own number (AddFir; 0: none)
        public int SprayNo;
        // A number the vertices added from now on carry in the second UV channel (0: none, and no channel at all if no
        // vertex has one): a fir's boughs are numbered by the clump of snow they hold (AddFir, BwmFir.shader)
        public int Tag;
        void Tagged(int count)
        {
            if (Tag != 0) anyTags = true;
            for (int i = 0; i < count; i++) { tags.Add(new Vector2(Tag, SprayNo)); frames.Add(Vector4.zero); }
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

        // A grid of textured quads whose points are shared (smooth normals), 'along' quads one way and 'across' the other,
        // point (i, j) at i * (across + 1) + j; each point with four numbers of its own in the third UV channel: a bending
        // spray's points, how far along its stem (0..1) and the way from the stem to the point (AddFir, BwmCanopy.hlsl)
        public void Ribbon(Vector3[] p, Vector2[] uv, Color[] c, Vector4[] f, int along, int across)
        {
            int start = verts.Count;
            Tagged(p.Length);
            for (int i = 0; i < p.Length; i++)
            {
                verts.Add(p[i]); uvs.Add(uv[i]); colors.Add(c[i]); normals.Add(Vector3.zero);
                frames[start + i] = f[i];
            }
            anyFrames = true;
            for (int i = 0; i < along; i++)
                for (int j = 0; j < across; j++)
                {
                    int a = start + i * (across + 1) + j, b = a + across + 1, d = a + 1, e = b + 1;
                    tris.Add(a); tris.Add(e); tris.Add(b);
                    tris.Add(a); tris.Add(d); tris.Add(e);
                }
        }

        // A grid of quads whose points are shared, each point with its own normal and its own first-channel UV ('along'      // (snow-things)
        // quads one way, 'across' the other, point (i, j) at i * (across + 1) + j, as Ribbon; no third channel). Every
        // quad is turned to the side its normals point, as Creature.SQuad turns one. (Shapes.Icicle, 2026-12-21: 35
        // points where separate quads would be 96.)
        public void GridUVN(Vector3[] p, Vector2[] uv, Color[] c, Vector3[] n, int along, int across)
        {
            int start = verts.Count;
            Tagged(p.Length);
            for (int i = 0; i < p.Length; i++)
            {
                verts.Add(p[i]); uvs.Add(uv[i]); colors.Add(c[i]); normals.Add(n[i].normalized);
            }
            anyNormals = true;
            for (int i = 0; i < along; i++)
                for (int j = 0; j < across; j++)
                {
                    int a = i * (across + 1) + j, b = a + across + 1, d = a + 1, e = b + 1;
                    // (Unity draws the side from which a triangle's corners run clockwise: the side cross(second - first,
                    // third - first) points to)
                    Vector3 facing = Vector3.Cross(p[b] - p[a], p[e] - p[a]) + Vector3.Cross(p[e] - p[a], p[d] - p[a]);
                    if (Vector3.Dot(facing, n[a] + n[b] + n[d] + n[e]) >= 0f)
                    {
                        tris.Add(start + a); tris.Add(start + b); tris.Add(start + e);
                        tris.Add(start + a); tris.Add(start + e); tris.Add(start + d);
                    }
                    else
                    {
                        tris.Add(start + a); tris.Add(start + e); tris.Add(start + b);
                        tris.Add(start + a); tris.Add(start + d); tris.Add(start + e);
                    }
                }
        }

        // A face of a bulb of a light set (BWM/FairyLight's kind 2): uv (2, its phase), and in the third UV channel the way
        // from the bulb's middle to each corner with the bulb's code (Kit.AddBulb)
        public void BulbTri(Vector3 middle, Vector3 a, Vector3 b, Vector3 c, float phase, float code, Color color)
        {
            int start = verts.Count;
            var uv = new Vector2(2f, phase);
            TriUV(a, b, c, uv, uv, uv, color);
            Vector3 da = a - middle, db = b - middle, dc = c - middle;
            frames[start] = new Vector4(da.x, da.y, da.z, code);
            frames[start + 1] = new Vector4(db.x, db.y, db.z, code);
            frames[start + 2] = new Vector4(dc.x, dc.y, dc.z, code);
            anyFrames = true;
        }

        // A glowing pane (BWM/FairyLight's kinds 3 to 5; Kit.AddPanes): a..d round the face, a and b its lower corners, and
        // in the third UV channel each corner's place on the pane (-1..1 across and up) with the pane's half width and half
        // height in metres. (QuadUV winds a, c, b, so the face's own normal points the other way from where a..d run anti-
        // clockwise; the shader draws both sides and turns the normal to the eye, so do not "mend" the order here.)
        public void QuadPane(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float kind, float phase, Color color, float halfWide, float halfHigh)
        {
            int start = verts.Count;
            var uv = new Vector2(kind, phase);
            QuadUV(a, b, c, d, uv, uv, uv, uv, color, color, color, color);
            frames[start] = new Vector4(-1f, -1f, halfWide, halfHigh);
            frames[start + 1] = new Vector4(1f, -1f, halfWide, halfHigh);
            frames[start + 2] = new Vector4(1f, 1f, halfWide, halfHigh);
            frames[start + 3] = new Vector4(-1f, 1f, halfWide, halfHigh);
            anyFrames = true;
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
            if (anyFrames) mesh.SetUVs(2, frames);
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
