// The puzzles' own buildings, drawn by hand (2026-12-11; the user: "Craft the buildings by hand"). Each puzzle says, in
// its DrawBuildings, what each of its buildings is made of face by face (logs, boards and battens, half-timbering,
// fieldstone, brick, blocks of snow), where its windows' and doors' trims, shutters, gable roofs, chimneys and wreaths
// go; this draws them into one piece with no collider ("Buildings Dressing") at the end of the puzzle's build, over the
// old walls' outer faces and over their flat roofs, so every collider and every inside face stays as it was. As a
// safety net, whatever of the puzzle's stands within a face's depth in front of it (an SDK part, glass, a light string,
// a painted picture) still cuts a gap round itself.
// Coordinates are a puzzle's own: Origin is added to them (a pad's top, (0, Floor, 0), for the pieces a puzzle lays on
// its pad). A face is given by its axis ('x': the plane x = face, looking along +x or -x by 'sign', running along z from
// a0 to a1; 'z': the plane z = face, running along x), and its heights y0..y1; gaps are (from, to, y0, y1) in the same
// coordinates.
using System;
using System.Collections.Generic;
using System.Linq;
using Bwm;
using UnityEngine;

public static partial class Buildings
{
    public sealed class Hand
    {
        readonly PuzzleBuilder b;
        readonly Transform rt;
        readonly List<Vector3[]> obstacles = new List<Vector3[]>();
        readonly List<string> obstacleNames = new List<string>();
        readonly System.Random random;
        public MeshBuilder M = new MeshBuilder();
        int pieces;
        public Vector3 Origin;                                  // the frame's origin in the root's frame
        public Quaternion Turn = Quaternion.identity;           // and its turn (a post turned by its yaw)
        public int Faces, Gaps;
        public void Frame(Vector3 origin, float yaw) { Origin = origin; Turn = Quaternion.Euler(0f, yaw, 0f); }
        Vector3 L(Vector3 local) => Origin + Turn * local;
        Vector3 D(Vector3 dir) => Turn * dir;

        public Hand(PuzzleBuilder b, GameObject root)
        {
            this.b = b; rt = root.transform;
            int seed = 11;
            foreach (char ch in b.Name) seed = seed * 31 + ch;
            random = new System.Random(seed & 0xffff);
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mc = r.GetComponent<MeshCollider>(); var mf = r.GetComponent<MeshFilter>();
                if (mc != null && mf != null && mc.sharedMesh == mf.sharedMesh) continue;      // (a building itself)
                Bounds bb = r.bounds;
                if (bb.size.x > 7f && bb.size.z > 7f) continue;
                var corners = new Vector3[8];
                for (int k = 0; k < 8; k++)
                    corners[k] = rt.InverseTransformPoint(new Vector3((k & 1) == 0 ? bb.min.x : bb.max.x, (k & 2) == 0 ? bb.min.y : bb.max.y, (k & 4) == 0 ? bb.min.z : bb.max.z));
                obstacles.Add(corners); obstacleNames.Add(r.name);
            }
        }

        int Seed() => random.Next(1, 100000);

        // a face in DressFace terms: its outward normal, the way it runs, its range along that, its heights
        DressFace Face(char axis, float face, int sign, float a0, float a1, float y0, float y1, Color c, int kind, bool cornerA = false, bool cornerB = false)
        {
            Vector3 nl = axis == 'x' ? new Vector3(sign, 0f, 0f) : new Vector3(0f, 0f, sign);
            Vector3 n = D(nl);
            Vector3 along = Vector3.Cross(Vector3.up, n).normalized;
            Vector3 axisDir = D(axis == 'x' ? Vector3.forward : Vector3.right);      // the way a0..a1 run, in the root's frame
            float flip = Vector3.Dot(along, axisDir);
            float oa = Vector3.Dot(Origin, along);
            float f0 = flip > 0f ? a0 : -a1, f1 = flip > 0f ? a1 : -a0;
            bool e0 = flip > 0f ? cornerA : cornerB, e1 = flip > 0f ? cornerB : cornerA;
            return new DressFace { o = n * (sign * face + Vector3.Dot(Origin, n)), along = along, n = n, a0 = f0 + oa, a1 = f1 + oa, y0 = y0 + Origin.y, y1 = y1 + Origin.y, c = c, kind = kind, ext0 = e0, ext1 = e1 };
        }

        List<Gap> GapsFor(DressFace f, char axis, IEnumerable<Vector4> given, float depth)
        {
            var gaps = new List<Gap>();
            Vector3 axisDir = D(axis == 'x' ? Vector3.forward : Vector3.right);
            float flip = Vector3.Dot(f.along, axisDir), oa = Vector3.Dot(Origin, f.along);
            foreach (Vector4 g in given)
            {
                float g0 = flip > 0f ? g.x : -g.y, g1 = flip > 0f ? g.y : -g.x;
                gaps.Add(new Gap { a0 = g0 + oa, a1 = g1 + oa, y0 = g.z + Origin.y, y1 = g.w + Origin.y });
            }
            for (int oi = 0; oi < obstacles.Count; oi++)
            {
                Vector3[] corners = obstacles[oi];
                float oa0 = float.MaxValue, oa1 = float.MinValue, oy0 = float.MaxValue, oy1 = float.MinValue, on0 = float.MaxValue, on1 = float.MinValue;
                foreach (Vector3 p in corners)
                {
                    float a = Vector3.Dot(p, f.along), d = Vector3.Dot(p - f.o, f.n);
                    oa0 = Mathf.Min(oa0, a); oa1 = Mathf.Max(oa1, a); oy0 = Mathf.Min(oy0, p.y); oy1 = Mathf.Max(oy1, p.y); on0 = Mathf.Min(on0, d); on1 = Mathf.Max(on1, d);
                }
                if (on1 < -0.02f || on0 > depth || oa1 < f.a0 - 0.3f || oa0 > f.a1 + 0.3f || oy1 < f.y0 + 0.12f || oy0 > f.y1) continue;
                gaps.Add(new Gap { a0 = oa0 - 0.08f, a1 = oa1 + 0.08f, y0 = oy0 - 0.08f, y1 = oy1 + 0.08f });
                Gaps++;
                float cover = (Mathf.Min(oa1, f.a1) - Mathf.Max(oa0, f.a0)) * (Mathf.Min(oy1, f.y1) - Mathf.Max(oy0, f.y0)) / Mathf.Max(0.01f, (f.a1 - f.a0) * (f.y1 - f.y0));
                if (cover > 0.2f) Debug.Log("[BWM] " + b.Name + ": a gap round '" + obstacleNames[oi] + "' takes " + Mathf.RoundToInt(cover * 100f) + "% of a face");
            }
            return gaps;
        }

        // ---- boxes recorded as a puzzle built them (Kit.Recording: start it before building the walls, take it after),
        // each in the frame given (the mesh's own origin): its two long upright faces (and its ends if 'ends') dressed in
        // 'style' ('l' logs, 'b' boards, 's' fieldstone, 'n' snow blocks), from the frame's floor (y 0) up ----
        public void Boxes(IEnumerable<(Vector3 foot, Vector3 size, Color c, float yaw)> boxes, Vector3 origin, float frameYaw, char style, Color boards, bool ends = false, float minLong = 0.8f, float minHigh = 1.0f)
        {
            Vector3 o0 = Origin; Quaternion t0 = Turn;
            foreach (var (foot, size, c, yaw) in boxes)
            {
                float y0 = Mathf.Max(0f, foot.y), y1 = foot.y + size.y;      // in the frame (its floor y 0)
                if (y1 - y0 < minHigh) continue;
                Origin = origin + Quaternion.Euler(0f, frameYaw, 0f) * new Vector3(foot.x, 0f, foot.z);
                Turn = Quaternion.Euler(0f, frameYaw + yaw, 0f);
                float hx = size.x / 2f, hz = size.z / 2f;
                void Face(char ax, float face, int sign, float a0, float a1)
                {
                    if (a1 - a0 < (ends ? 0.4f : minLong)) return;
                    switch (style)
                    {
                        case 'l': Logs(ax, face, sign, a0, a1, y0, y1, false, false); break;
                        case 'b': Boards(ax, face, sign, a0, a1, y0, y1, boards); break;
                        case 's': Stones(ax, face, sign, a0, a1, y0, y1); break;
                        default: SnowBlocks(ax, face, sign, a0, a1, y0, y1); break;
                    }
                }
                bool alongZ = size.z >= size.x;
                if (alongZ || ends) { Face('x', -hx, -1, -hz, hz); Face('x', hx, 1, -hz, hz); }
                if (!alongZ || ends) { Face('z', -hz, -1, -hx, hx); Face('z', hz, 1, -hx, hx); }
            }
            Origin = o0; Turn = t0;
        }

        // the recorded boxes each in the style its colour asks for (wood: logs; paint: boards; grey: fieldstone; cream:
        // half-timbering; snow and ice: snow blocks), as a puzzle's walls are laid out in their colours
        public void BoxesByColour(IEnumerable<(Vector3 foot, Vector3 size, Color c, float yaw)> boxes, Vector3 origin, float frameYaw, float minHigh = 1.2f)
        {
            foreach (var box in boxes)
            {
                int kind = Style(box.c);
                char style = kind == 0 ? 'l' : kind == 1 ? 'b' : kind == 2 || kind == 3 ? 's' : kind == 5 ? 'n' : kind == 4 ? 't' : ' ';
                if (style == ' ') continue;
                if (style == 't') { BoxesTimber(box, origin, frameYaw, minHigh); continue; }
                Boxes(new[] { box }, origin, frameYaw, style, box.c, false, 0.8f, minHigh);
            }
        }
        void BoxesTimber((Vector3 foot, Vector3 size, Color c, float yaw) box, Vector3 origin, float frameYaw, float minHigh)
        {
            Vector3 o0 = Origin; Quaternion t0 = Turn;
            float y0 = Mathf.Max(0f, box.foot.y), y1 = box.foot.y + box.size.y;
            if (y1 - y0 >= minHigh)
            {
                Origin = origin + Quaternion.Euler(0f, frameYaw, 0f) * new Vector3(box.foot.x, 0f, box.foot.z);
                Turn = Quaternion.Euler(0f, frameYaw + box.yaw, 0f);
                float hx = box.size.x / 2f, hz = box.size.z / 2f;
                if (box.size.z >= box.size.x) { if (hz * 2f >= 0.8f) { Timbers('x', -hx, -1, -hz, hz, y0, y1); Timbers('x', hx, 1, -hz, hz, y0, y1); } }
                else if (hx * 2f >= 0.8f) { Timbers('z', -hz, -1, -hx, hx, y0, y1); Timbers('z', hz, 1, -hx, hx, y0, y1); }
            }
            Origin = o0; Turn = t0;
        }

        // ---- details on walls built of boxes (mazes, snow walls, palisades, fences): what each kind of wall carries besides
        // its face, on every box 'minHigh' or more high: snow and ice a rounded coping of packed snow and bigger blocks at its
        // ends; logs a round post at each end and a capping log; boards posts every 1.8 m with caps, a top rail and a kick
        // board; stone a capstone course ----
        public int Detailed;
        public void WallDetails(IEnumerable<(Vector3 foot, Vector3 size, Color c, float yaw)> boxes, Vector3 origin, float frameYaw, float minHigh = 1.0f, bool coping = true)      // (coping false: walls under a roof)
        {
            foreach (var (foot, size, c, yaw) in boxes)
            {
                float y0 = Mathf.Max(0f, foot.y), y1 = foot.y + size.y;
                if (y1 - y0 < minHigh) continue;
                bool alongZ = size.z >= size.x;
                float len = alongZ ? size.z : size.x, thick = alongZ ? size.x : size.z;
                if (len < 0.8f || thick > 3f) continue;
                Quaternion q = Quaternion.Euler(0f, frameYaw + yaw + (alongZ ? 0f : 90f), 0f);      // (its long axis the local z)
                Vector3 at = origin + Quaternion.Euler(0f, frameYaw, 0f) * new Vector3(foot.x, 0f, foot.z);
                Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z);
                switch (Style(c))
                {
                    case 5:
                    {
                        Color packed = new Color(0.95f, 0.97f, 1f), ice = new Color(0.84f, 0.9f, 0.97f);
                        if (coping)
                        {
                            Shapes.Bevel(M, P(0f, y1 + 0.07f, 0f), new Vector3(thick + 0.12f, 0.14f, len + 0.08f), 0.06f, packed, q);
                            Shapes.Bevel(M, P(0f, y1 + 0.17f, 0f), new Vector3(Mathf.Max(0.1f, thick - 0.06f), 0.1f, len - 0.06f), 0.045f, packed, q);
                        }
                        for (int e = -1; e <= 1; e += 2)
                            for (float y = y0; y + 0.3f <= y1; y += 0.72f)
                                Shapes.Bevel(M, P(0f, y + 0.18f, e * (len / 2f - 0.32f)), new Vector3(thick + 0.08f, 0.34f, 0.66f), 0.03f, ice, q);
                        Detailed++;
                        break;
                    }
                    case 0:
                    {
                        Color log = new Color(0.42f, 0.29f, 0.18f);
                        for (int e = -1; e <= 1; e += 2)
                            Shapes.Cyl(M, P(0f, y0 - 0.1f, e * (len / 2f)), P(0f, y1 + 0.25f, e * (len / 2f)), thick * 0.62f, thick * 0.58f, log, 10);
                        Shapes.Cyl(M, P(0f, y1 + 0.12f, -len / 2f), P(0f, y1 + 0.12f, len / 2f), 0.16f, 0.16f, Shapes.Shade(log, 0.9f), 10);
                        Detailed++;
                        break;
                    }
                    case 1:
                    {
                        Color post = new Color(0.36f, 0.25f, 0.16f);
                        int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.8f));
                        for (int i = 0; i <= n; i++)
                        {
                            float z = -len / 2f + len * i / n;
                            Shapes.Bevel(M, P(0f, (y0 + y1 + 0.15f) / 2f, z), new Vector3(thick + 0.1f, y1 + 0.15f - y0, 0.14f), 0.02f, post, q);
                            Shapes.Bevel(M, P(0f, y1 + 0.19f, z), new Vector3(thick + 0.16f, 0.08f, 0.2f), 0.02f, Shapes.Shade(post, 0.85f), q);
                        }
                        Shapes.Bevel(M, P(0f, y1 - 0.05f, 0f), new Vector3(thick + 0.06f, 0.1f, len), 0.015f, post, q);
                        Shapes.Bevel(M, P(0f, y0 + 0.13f, 0f), new Vector3(thick + 0.05f, 0.26f, Mathf.Max(0.1f, len - 0.12f)), 0.015f, Shapes.Shade(post, 0.9f), q);
                        Detailed++;
                        break;
                    }
                    case 2:
                    case 3:
                        Shapes.Bevel(M, P(0f, y1 + 0.07f, 0f), new Vector3(thick + 0.14f, 0.14f, len + 0.1f), 0.02f, new Color(0.6f, 0.6f, 0.62f), q);
                        Detailed++;
                        break;
                }
            }
        }

        // ---- faces ----
        public void Logs(char axis, float face, int sign, float a0, float a1, float y0, float y1, bool cornerA = true, bool cornerB = true, params Vector4[] gaps)
        {
            DressFace f = Face(axis, face, sign, a0, a1, y0, y1, HutLog, 0, cornerA, cornerB);
            DressLogs(M, f, Behind(f, "logs", GapsFor(f, axis, gaps, LogProud + 0.12f)), Seed()); Faces++;
        }
        public void Boards(char axis, float face, int sign, float a0, float a1, float y0, float y1, Color c, params Vector4[] gaps)
        {
            DressFace f = Face(axis, face, sign, a0, a1, y0, y1, c, 1);
            DressBoards(M, f, Behind(f, "boards", GapsFor(f, axis, gaps, 0.12f))); Faces++;
        }
        public void Timbers(char axis, float face, int sign, float a0, float a1, float y0, float y1, params Vector4[] gaps)
        {
            DressFace f = Face(axis, face, sign, a0, a1, y0, y1, IsleKit.Cream, 4);
            DressTimbers(M, f, Behind(f, "timbers", GapsFor(f, axis, gaps, 0.12f))); Faces++;
        }
        public void Stones(char axis, float face, int sign, float a0, float a1, float y0, float y1, params Vector4[] gaps)
        {
            DressFace f = Face(axis, face, sign, a0, a1, y0, y1, IsleKit.Stone, 2);
            DressStones(M, f, Behind(f, "stones", GapsFor(f, axis, gaps, 0.12f)), Seed()); Faces++;
        }
        public void SnowBlocks(char axis, float face, int sign, float a0, float a1, float y0, float y1, params Vector4[] gaps)
        {
            DressFace f = Face(axis, face, sign, a0, a1, y0, y1, new Color(0.92f, 0.94f, 0.98f), 5);
            DressSnowBlocks(M, f, Behind(f, "snow blocks", GapsFor(f, axis, gaps, 0.12f)), Seed()); Faces++;
        }

        // ---- trims: round an opening (from, to, y0, y1) on a face, outside its edges, 'proud' out of the face (over
        // logs 0.25, over boards 0.06): side casings, a head with a drip cap, a sill if 'sill' ----
        public void Trim(char axis, float face, int sign, float a0, float a1, float y0, float y1, Color c, float proud = 0.06f, bool sill = true)
        {
            Vector3 n = D(axis == 'x' ? new Vector3(sign, 0f, 0f) : new Vector3(0f, 0f, sign));
            Vector3 P(float a, float y) => L(axis == 'x' ? new Vector3(face, y, a) : new Vector3(a, y, face)) + n * proud * 0.5f;
            Quaternion q = Quaternion.LookRotation(n, Vector3.up);
            float d = proud + 0.02f;
            Shapes.Bevel(M, P(a0 - 0.06f, (y0 + y1) / 2f), new Vector3(0.12f, y1 - y0 + 0.12f, d), 0.01f, c, q);
            Shapes.Bevel(M, P(a1 + 0.06f, (y0 + y1) / 2f), new Vector3(0.12f, y1 - y0 + 0.12f, d), 0.01f, c, q);
            Shapes.Bevel(M, P((a0 + a1) / 2f, y1 + 0.07f), new Vector3(a1 - a0 + 0.34f, 0.14f, d), 0.01f, c, q);
            Shapes.Bevel(M, P((a0 + a1) / 2f, y1 + 0.16f) + n * 0.03f, new Vector3(a1 - a0 + 0.4f, 0.04f, d + 0.06f), 0.005f, S(c, 0.8f), q);
            if (sill) Shapes.Bevel(M, P((a0 + a1) / 2f, y0 - 0.04f) + n * 0.03f, new Vector3(a1 - a0 + 0.3f, 0.06f, d + 0.06f), 0.008f, c, q);
        }
        // a closed pair of shutters (a window that is not there) centred at (a, y), w x h, with a sill and a head
        public void Shutters(char axis, float face, int sign, float a, float y, float w, float h, Color c, float proud = 0.06f)
        {
            Vector3 n = D(axis == 'x' ? new Vector3(sign, 0f, 0f) : new Vector3(0f, 0f, sign));
            Vector3 P(float aa, float yy) => L(axis == 'x' ? new Vector3(face, yy, aa) : new Vector3(aa, yy, face)) + n * (proud + 0.02f);
            Quaternion q = Quaternion.LookRotation(n, Vector3.up);
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Bevel(M, P(a + s * w / 4f, y), new Vector3(w / 2f - 0.02f, h, 0.04f), 0.008f, c, q);
                for (int k = 0; k < 3; k++)
                    Shapes.Bevel(M, P(a + s * w / 4f, y - h / 2f + h * (0.2f + 0.3f * k)) + n * 0.01f, new Vector3(w / 2f - 0.08f, 0.03f, 0.04f), 0f, S(c, 0.8f), q);
            }
            Shapes.Bevel(M, P(a, y - h / 2f - 0.05f) + n * 0.03f, new Vector3(w + 0.16f, 0.06f, 0.12f), 0.01f, S(HutLog, 0.8f), q);
            Shapes.Bevel(M, P(a, y + h / 2f + 0.06f) + n * 0.02f, new Vector3(w + 0.2f, 0.08f, 0.1f), 0.01f, S(HutLog, 0.8f), q);
        }
        public void Wreath(char axis, float face, int sign, float a, float y, float R, float proud = 0.06f)
        {
            Vector3 n = D(axis == 'x' ? new Vector3(sign, 0f, 0f) : new Vector3(0f, 0f, sign));
            Vector3 c = L(axis == 'x' ? new Vector3(face, y, a) : new Vector3(a, y, face)) + n * (proud + R * 0.3f);
            Buildings.Wreath(M, c, n, Vector3.up, R, R * 0.3f, Seed());
        }
        public void Garland(Vector3 from, Vector3 to) => Buildings.Garland(M, L(from), L(to), 0.035f, Seed());

        // ---- a gable roof over a rectangle (x0..x1, z0..z1), its ridge along 'along' ('x' or 'z'), its eaves at eaveY,
        // its ridge 'rise' higher; tin with standing seams, trimmed, a ridge cap, icicles; the gable ends boarded with
        // battens down to the eaves' line ----
        public void Gable(char along, float x0, float x1, float z0, float z1, float eaveY, float rise, Color tin, Color trim, Color boards, float endsIn = 0.03f)
        {
            Vector3 c3 = L(new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f));
            Vector3 centre = new Vector3(c3.x, 0f, c3.z);
            var fr = new Frame(centre, D(along == 'x' ? Vector3.right : Vector3.forward));
            float halfL = (along == 'x' ? x1 - x0 : z1 - z0) / 2f, halfW = (along == 'x' ? z1 - z0 : x1 - x0) / 2f;
            float eave = eaveY + Origin.y, ridge = eave + rise;
            GableRoof(M, fr, halfW, eave, ridge, halfL, tin, trim, boards, Seed());
            foreach (int e in new[] { -1, 1 })
            {
                float l = e * (halfL - endsIn);      // (the gable's boards in line with the end walls: endsIn the overhang)
                Vector3 a = fr.P(-halfW + 0.12f, eave - 0.12f, l), bb = fr.P(halfW - 0.12f, eave - 0.12f, l), top = fr.P(0f, ridge - 0.14f, l);
                TriOut(M, a, bb, top, fr.f * e, boards);
                TriOut(M, a, bb, top, -fr.f * e, Kit.Dry(boards));
                for (float s = -halfW + 0.3f; s < halfW - 0.2f; s += 0.3f)
                {
                    float h = (ridge - 0.14f) - Mathf.Abs(s) / halfW * (rise - 0.02f) - (eave - 0.12f);
                    if (h > 0.1f) Shapes.Bevel(M, fr.P(s, eave - 0.12f + h / 2f, l + e * 0.02f), new Vector3(0.06f, h, 0.025f), 0f, S(boards, 0.8f), fr.Q);
                }
            }
        }
        // a fieldstone chimney standing from footY (inside the roof) 'h' up, w x d, square to the frame
        // a pair of painted doors on a face (from..to wide, y0..y1 tall): a frame, two leaves with cross braces, hinges
        // and a handle each (shut for good: decoration on a blank wall or the panel of a real opening's surround)
        public void Doors(char axis, float face, int sign, float a0, float a1, float y0, float y1, Color leaf, Color brace, float proud = 0.06f)
        {
            Vector3 n = D(axis == 'x' ? new Vector3(sign, 0f, 0f) : new Vector3(0f, 0f, sign));
            Vector3 P(float a, float y, float o) => L(axis == 'x' ? new Vector3(face, y, a) : new Vector3(a, y, face)) + n * (proud + o);
            Vector3 alongD = D(axis == 'x' ? Vector3.forward : Vector3.right);
            Quaternion q = Quaternion.LookRotation(n, Vector3.up);
            float mid = (a0 + a1) / 2f;
            foreach (var (l0, l1) in new[] { (a0, mid - 0.02f), (mid + 0.02f, a1) })
            {
                Shapes.Bevel(M, P((l0 + l1) / 2f, (y0 + y1) / 2f, 0f), new Vector3(l1 - l0, y1 - y0, 0.05f), 0.01f, leaf, q);
                foreach (float y in new[] { y0 + 0.12f, (y0 + y1) / 2f, y1 - 0.12f })
                    Shapes.Bevel(M, P((l0 + l1) / 2f, y, 0.035f), new Vector3(l1 - l0 - 0.04f, 0.14f, 0.03f), 0f, brace, q);
                foreach (var (ya, yb) in new[] { (y0 + 0.19f, (y0 + y1) / 2f - 0.07f), ((y0 + y1) / 2f + 0.07f, y1 - 0.19f) })
                    Shapes.Beam(M, P(l0 + 0.06f, ya, 0.035f), P(l1 - 0.06f, yb, 0.035f), n, 0.12f, 0.03f, brace);
                Shapes.Ball(M, P(l0 < mid ? l1 - 0.12f : l0 + 0.12f, (y0 + y1) / 2f - 0.1f, 0.06f), 0.03f, GearGold, 6, 4);
            }
            Shapes.Bevel(M, P(mid, y1 + 0.06f, 0.02f), new Vector3(a1 - a0 + 0.2f, 0.12f, 0.08f), 0.01f, brace, q);
        }

        // a flat roof's edges (x0..x1, z0..z1 at height y, its top): a fascia board round it and icicles under it
        public void Fascia(float x0, float x1, float z0, float z1, float y, Color c)
        {
            Vector3[] corners = { L(new Vector3(x0, y, z0)), L(new Vector3(x1, y, z0)), L(new Vector3(x1, y, z1)), L(new Vector3(x0, y, z1)) };
            Vector3 mid = (corners[0] + corners[2]) / 2f;
            for (int k = 0; k < 4; k++)
            {
                Vector3 a = corners[k], e = corners[(k + 1) % 4], m = (a + e) / 2f;
                Vector3 o = m - mid; o.y = 0f; o = o.normalized;
                Shapes.Beam(M, a + o * 0.03f - Vector3.up * 0.1f, e + o * 0.03f - Vector3.up * 0.1f, o, 0.24f, 0.05f, c, 0.006f);
                float len = (e - a).magnitude;
                for (float s = 0.1f; s < len - 0.1f; s += 0.14f + 0.3f * (float)random.NextDouble())
                {
                    float l = 0.04f + 0.24f * Mathf.Pow((float)random.NextDouble(), 2.2f);
                    Shapes.Icicle(M, Vector3.Lerp(a, e, s / len) + o * 0.05f - Vector3.up * 0.22f, l, 0.01f + l * 0.06f, Ice);
                }
            }
        }
        public void Chimney(float x, float z, float footY, float w, float d, float h)
        {
            Vector3 foot = L(new Vector3(x, footY, z));
            Vector3 ax = D(Vector3.right), az = D(Vector3.forward);
            Quaternion q = Turn;
            Color stone = new Color(0.55f, 0.53f, 0.5f);
            Shapes.Bevel(M, foot + Vector3.up * (h / 2f), new Vector3(w, h, d), 0.02f, S(stone, 0.85f), q);
            StoneBand(M, foot - ax * (w / 2f) - az * (d / 2f), foot + ax * (w / 2f) - az * (d / 2f), -az, 0f, h, stone, Seed());
            StoneBand(M, foot + ax * (w / 2f) + az * (d / 2f), foot - ax * (w / 2f) + az * (d / 2f), az, 0f, h, stone, Seed());
            StoneBand(M, foot + ax * (w / 2f) - az * (d / 2f), foot + ax * (w / 2f) + az * (d / 2f), ax, 0f, h, stone, Seed());
            StoneBand(M, foot - ax * (w / 2f) + az * (d / 2f), foot - ax * (w / 2f) - az * (d / 2f), -ax, 0f, h, stone, Seed());
            Shapes.Bevel(M, foot + Vector3.up * (h + 0.05f), new Vector3(w + 0.12f, 0.1f, d + 0.12f), 0.02f, S(stone, 0.7f), q);
            Shapes.Bevel(M, foot + Vector3.up * (h + 0.06f), new Vector3(w - 0.16f, 0.1f, d - 0.16f), 0f, new Color(0.08f, 0.07f, 0.07f), q);
        }

        // what is drawn so far as a piece of its own (under a lobby's group, shown with what it dresses), and start afresh
        public void Flush(string name, Piece group = null)
        {
            if (M.VertexCount == 0) return;
            Piece piece = b.MeshPiece(name, M.ToMesh(), IsleKit.Snowy(b), false);
            if (group != null) piece.Under(group);
            piece.Transform.localPosition = Vector3.zero;
            piece.Transform.localRotation = Quaternion.identity;
            if (group != null) { piece.Transform.position = rt.position; piece.Transform.rotation = rt.rotation; }
            pieces++;
            M = new MeshBuilder();
        }
        // A face drawn where nothing solid stands behind it (a doorway or a window left without a gap, a face off its
        // wall): rays from 0.4 m outside it, every 0.5 m along and up, inward 0.8 m; the parts of it with open air behind
        // them are named in the log. Gaps given are left out.
        public int OpenFaces, RaysCast, RaysOpen;
        List<Gap> Behind(DressFace f, string what, List<Gap> gaps)
        {
            if (!synced) { Physics.SyncTransforms(); synced = true; }
            int open = 0, all = 0;
            float oa0 = float.MaxValue, oa1 = float.MinValue, oy0 = float.MaxValue, oy1 = float.MinValue;
            for (float a = f.a0 + 0.25f; a < f.a1 - 0.2f; a += 0.5f)
                for (float y = f.y0 + 0.3f; y < f.y1 - 0.15f; y += 0.5f)
                {
                    bool inGap = false;
                    foreach (Gap g in gaps) if (a > g.a0 && a < g.a1 && y > g.y0 && y < g.y1) { inGap = true; break; }
                    if (inGap) continue;
                    all++; RaysCast++;
                    Vector3 p = f.o + f.along * a + Vector3.up * y;
                    Vector3 from = rt.TransformPoint(p + f.n * 0.4f), dir = rt.TransformDirection(-f.n);
                    if (Physics.Raycast(from, dir, 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    open++; RaysOpen++; oa0 = Mathf.Min(oa0, a); oa1 = Mathf.Max(oa1, a); oy0 = Mathf.Min(oy0, y); oy1 = Mathf.Max(oy1, y);
                }
            if (open > 0 && open * 10 > all)
            {
                OpenFaces++;
                Vector3 c = rt.TransformPoint(f.o + f.along * ((oa0 + oa1) / 2f) + Vector3.up * ((oy0 + oy1) / 2f));
                Debug.LogWarning("[BWM] " + b.Name + ": " + what + " drawn over open air: " + open + " of " + all + " points, " + Sdk.F(oa1 - oa0 + 0.5f) + " x "
                    + Sdk.F(oy1 - oy0 + 0.5f) + " m about world (" + Sdk.F(c.x) + ", " + Sdk.F(c.y) + ", " + Sdk.F(c.z) + "), facing (" + Sdk.F(f.n.x) + ", " + Sdk.F(f.n.z) + ")");
            }
            return gaps;
        }
        bool synced;

        public void Finish()
        {
            int left = M.VertexCount;
            Flush("Buildings Dressing");
            Debug.Log("[BWM] " + b.Name + ": buildings drawn by hand: " + Faces + " faces, " + Gaps + " gaps round parts, " + pieces + " pieces" + "; " + RaysOpen + " of " + RaysCast + " rays behind its faces met nothing" + (Detailed > 0 ? "; " + Detailed + " walls given their details" : "") + (OpenFaces > 0 ? ", " + OpenFaces + " faces with open air behind them" : ""));
        }
    }
}
