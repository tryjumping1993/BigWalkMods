// Winter Walk: the baby T-rex of the ice island, and the figures that turn over their plinths (2026-12-17; the user: "a hidden baby (friendly) T-rex with
// a santa hat and boots on"). Its body and its den are IceIslandPuzzle.Rex.cs and .Fill.cs, its movements BipedRig.cs.
//
// It sleeps in its nest until somebody looks into the den; then it is up, hops for joy and goes with them: it trots after the nearest player about the
// isle, sits down when they stand a while, and goes home to bed once everybody has left. Pressing use while looking at it pets it. It never goes onto the
// puzzles' grounds or the runway (it waits at their edge), never near the rim, hurts nobody and has nothing solid to it, so it is in nobody's way.
// The host walks it and publishes one line, "R1|mode|where x|z|heading|speed|whom it is with|when it last hopped|when it was last petted" (mode 0 asleep,
// 1 up), through the pack's IceControl of the kind "rex"; every PC shows it from that, and pets it with "pet <player>".
// Tests (host): TestWake, TestPet, TestRexX/Z (walks there; -999 lets go), TestHome; RexPlace.
using System;
using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

namespace WinterWalk
{
    public partial class IcePuzzles
    {
        public static bool TestWake, TestPet, TestHome;
        public static float TestRexX = -999f, TestRexZ = -999f;
        public static string RexPlace = "";

        sealed class RexGame : Part
        {
            public RexGame() : base("rex") { }
            protected override bool Always => true;

            // the isle as IceIslandPuzzle.cs lays it out, about its middle: grounds it keeps off (middle, half size), the den and its way in
            static readonly float[][] Shut = { new[] { 0f, -72f, 80f, 13f }, new[] { 0f, -46f, 26f, 12f }, new[] { -66f, 10f, 27f, 31f }, new[] { 0f, 78f, 31f, 28f }, new[] { 66f, 8f, 22f, 36f }, new[] { 0f, 0f, 17.5f, 17.5f } };      // (the last is the crown: among its spires it only went round and round)
            const float DenX = -72f, DenZ = 78f, Rim = 119f, DenReach = 3.4f, MoundReach = 7.9f, Ring = 8.5f;
            static readonly float OutX, OutZ;
            static RexGame() { float l = (float)Math.Sqrt(DenX * DenX + DenZ * DenZ); OutX = DenX / l; OutZ = DenZ / l; }
            static float NestX => DenX - OutX * 0.75f; static float NestZ => DenZ - OutZ * 0.75f;

            Transform rexT, headBox, bodyBox; BipedRig rig; readonly Transform[] figures = new Transform[6]; readonly Vector3[] figureAt = new Vector3[6]; readonly Quaternion[] figureTurn = new Quaternion[6];

            // host
            int mode; float x, z, yaw, speed, side = 1f, seenFor; string with = ""; double joyAt = -99, petAt = -99, lastTell, aloneSince = -1, homeSince = -1, stuckSince = -1, lastNow, heldUntil, looseUntil = -99, markAt = -99; int looseness; float markX, markZ; float heldX, heldZ;
            string told = "";
            // as heard, and as shown
            int hMode; float hx, hz, hYaw, hSpeed; string hWith = ""; double hJoy = -99, hPet = -99, heardAt, stoodSince;
            float sx, sy, sz, sYaw, sSpeed, sTurn; bool placed; double soundAt; AudioSource snore; float jawFor; int lastSlot = -1;

            protected override void Found()
            {
                rexT = T("Rex"); rig = rexT != null ? BipedRig.Find(rexT) : null; placed = false;
                headBox = rexT != null ? QuadRig.Deep(rexT, "Hit Head") : null; bodyBox = rexT != null ? QuadRig.Deep(rexT, "Hit Body") : null;
                for (int i = 0; i < figures.Length; i++) { figures[i] = T("Ice Figure " + i); if (figures[i] != null) { figureAt[i] = figures[i].localPosition; figureTurn[i] = figures[i].localRotation; } }
                mode = 0; x = NestX; z = NestZ; yaw = Deg(OutX, OutZ); speed = 0f; with = ""; told = ""; joyAt = petAt = hJoy = hPet = -99; hMode = 0; hx = x; hz = z; hYaw = yaw; hSpeed = 0f;
                if (rig == null) Log("the T-rex is not in its den (an older pack)");
            }
            static float Deg(float dx, float dz) => (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);

            // ---- the host walks it ----
            protected override void Begin() { }
            protected override void End() { }
            static float FromShut(float px, float pz) { float best = 1e9f; foreach (float[] s in Shut) best = Math.Min(best, Math.Max(Math.Abs(px - s[0]) - s[2], Math.Abs(pz - s[1]) - s[3])); return best; }
            static bool Allowed(float px, float pz) => px * px + pz * pz < Rim * Rim && FromShut(px, pz) > 0.9f;
            static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

            // nothing solid ahead, and ground it can step onto
            // (stuck for two seconds it is less fussy: over higher steps and through low things, and the second time through anything. Nothing of it is solid)
            bool Clear(float dx, float dz, float ahead)
            {
                int loose = lastNow < looseUntil ? looseness : 0;
                Vector3 o = root.TransformPoint(new Vector3(x, 0f, z)); o.y = sy; Vector3 d = default; d.x = dx; d.z = dz;
                if (loose < 2) for (int k = -1; k <= 1; k++)
                    for (int h = loose; h < 2; h++)
                    {
                        Vector3 p = o; p.x += -dz * 0.2f * k; p.z += dx * 0.2f * k; p.y += h == 0 ? 0.3f : 0.95f;
                        if (Physics.Raycast(p, d, out RaycastHit hit, ahead, 1 << 10, QueryTriggerInteraction.Ignore) && (hit.normal.y < 0.6f || h == 1)) return false;
                    }
                Vector3 g = o + d * 0.45f; g.y += loose > 0 ? 1.8f : 0.8f;
                return Physics.Raycast(g, Vector3.down, out RaycastHit under, loose > 0 ? 5f : 1.5f, 1 << 10, QueryTriggerInteraction.Ignore) && (loose > 0 || Math.Abs(under.point.y - sy) < 0.42f);
            }

            // where to go next on the way to a place: through the den's way in, and round the mound when it lies between
            void Via(ref float tx, ref float tz)
            {
                float rx = x - DenX, rz = z - DenZ, r = (float)Math.Sqrt(rx * rx + rz * rz), qx = tx - DenX, qz = tz - DenZ, q = (float)Math.Sqrt(qx * qx + qz * qz);
                float doorX = DenX + OutX * 7.4f, doorZ = DenZ + OutZ * 7.4f; bool inside = r < 6.2f && rx * OutX + rz * OutZ > -DenReach, wants = q < DenReach + 0.5f;
                if (r < DenReach && wants) return;
                if (inside && !wants) { if (Dist(x, z, doorX, doorZ) > 0.9f) { tx = doorX; tz = doorZ; } return; }
                if (inside) return;
                if (wants)      // home: to the door first
                { if (Dist(x, z, doorX, doorZ) < 1.2f || rx * OutX + rz * OutZ > 5f && Math.Abs(rx * OutZ - rz * OutX) < 1f) return; tx = doorX; tz = doorZ; qx = tx - DenX; qz = tz - DenZ; }
                // does the mound lie across the straight way?
                float dx = tx - x, dz = tz - z, l2 = dx * dx + dz * dz, t = l2 > 0.01f ? Math.Max(0f, Math.Min(1f, -(rx * dx + rz * dz) / l2)) : 0f, nx = rx + dx * t, nz = rz + dz * t;
                if (nx * nx + nz * nz >= MoundReach * MoundReach || r > 16f && t < 0.02f) return;
                if (r > Ring + 4f && t > 0f && Math.Sqrt(nx * nx + nz * nz) > 6.9f) return;
                double a = Math.Atan2(rz, rx), b = Math.Atan2(qz, qx), turn = Math.IEEERemainder(b - a, 2.0 * Math.PI); if (Math.Abs(turn) < 0.35) return;
                a += Math.Sign(turn) * Math.Min(0.55, Math.Abs(turn)); tx = DenX + (float)Math.Cos(a) * Ring; tz = DenZ + (float)Math.Sin(a) * Ring;
            }

            // Round the grounds it keeps off: the shortest way by their corners (a little outside them), and of that the first corner to make for
            static List<float[]> corners;
            static bool Through(float ax, float az, float bx, float bz)
            {
                foreach (float[] s in Shut)
                {
                    float t0 = 0f, t1 = 1f; bool hits = true;
                    for (int k = 0; k < 2 && hits; k++)
                    {
                        float o = (k == 0 ? ax : az) - s[k], d = k == 0 ? bx - ax : bz - az, h = s[2 + k] + 0.8f;      // (less than Allowed's, so that from wherever it may stand it sees along the edge)
                        if (Math.Abs(d) < 1e-5f) { hits = Math.Abs(o) < h; continue; }
                        float a = (-h - o) / d, b = (h - o) / d; if (a > b) (a, b) = (b, a); t0 = Math.Max(t0, a); t1 = Math.Min(t1, b); hits = t1 > t0 + 1e-4f;
                    }
                    if (hits) return true;
                }
                return false;
            }
            // a place on one of them: the nearest outside it
            static void Outside(ref float tx, ref float tz)
            {
                for (int turn = 0; turn < 3; turn++)
                    foreach (float[] s in Shut)
                    {
                        float dx = tx - s[0], dz = tz - s[1], ox = s[2] + 1.3f - Math.Abs(dx), oz = s[3] + 1.3f - Math.Abs(dz); if (ox <= 0f || oz <= 0f) continue;
                        if (ox < oz) tx += (dx < 0f ? -ox : ox); else tz += (dz < 0f ? -oz : oz);
                    }
            }
            void Route(ref float tx, ref float tz)
            {
                if (!Through(x, z, tx, tz)) return;
                if (corners == null)
                {
                    corners = new List<float[]>();
                    foreach (float[] s in Shut) for (int i = 0; i < 4; i++) { float cx = s[0] + ((i & 1) == 0 ? -1 : 1) * (s[2] + 1.6f), cz = s[1] + ((i & 2) == 0 ? -1 : 1) * (s[3] + 1.6f); if (Allowed(cx, cz)) corners.Add(new[] { cx, cz }); }
                }
                int n = corners.Count; var cost = new float[n]; var from = new int[n]; var done = new bool[n]; for (int i = 0; i < n; i++) { float[] c = corners[i]; from[i] = -1; cost[i] = Through(x, z, c[0], c[1]) ? 1e9f : Dist(x, z, c[0], c[1]); }
                float best = 1e9f; int last = -1;
                for (int round = 0; round < n; round++)
                {
                    int k = -1; for (int i = 0; i < n; i++) if (!done[i] && cost[i] < 1e8f && (k < 0 || cost[i] < cost[k])) k = i; if (k < 0 || cost[k] >= best) break;
                    done[k] = true; float[] c = corners[k]; if (!Through(c[0], c[1], tx, tz)) { float w = cost[k] + Dist(c[0], c[1], tx, tz); if (w < best) { best = w; last = k; } }
                    for (int i = 0; i < n; i++) if (!done[i] && !Through(c[0], c[1], corners[i][0], corners[i][1])) { float w = cost[k] + Dist(c[0], c[1], corners[i][0], corners[i][1]); if (w < cost[i]) { cost[i] = w; from[i] = k; } }
                }
                if (last < 0) return;
                int after = -1; while (from[last] >= 0) { after = last; last = from[last]; }
                if (Dist(x, z, corners[last][0], corners[last][1]) < 0.6f) { if (after < 0) return; last = after; }      // (there: on to the next)
                tx = corners[last][0]; tz = corners[last][1];
            }

            void Walk(float tx, float tz, float most, float dt, double now)
            {
                Outside(ref tx, ref tz); if (Dist(x, z, tx, tz) < 0.3f) { speed = 0f; return; }
                // (walking, yet no further on after three seconds: to and fro before something. As being stuck)
                if (now - markAt > 3) { if (now - markAt < 4.5 && Dist(x, z, markX, markZ) < 1f) { looseness = now < looseUntil + 8 ? 2 : 1; looseUntil = now + 2.6; heldUntil = 0; } markAt = now; markX = x; markZ = z; }
                Route(ref tx, ref tz); Via(ref tx, ref tz);
                float dx = tx - x, dz = tz - z, l = (float)Math.Sqrt(dx * dx + dz * dz); if (l < 0.05f) { speed = 0f; return; }
                dx /= l; dz /= l; bool found = false; float ahead = 0.55f + speed * 0.22f;
                // (round something in its way it keeps to the way it has found for a while: choosing anew every step, it stood dithering before a rock)
                if (now < heldUntil && heldX * dx + heldZ * dz > -0.75f && Allowed(x + heldX * 0.6f, z + heldZ * 0.6f) && Clear(heldX, heldZ, ahead)) { dx = heldX; dz = heldZ; found = true; }
                if (!found) foreach (float deg in Ways)
                {
                    foreach (float s in deg == 0f ? One : Both)
                    {
                        double a = deg * s * side * Math.PI / 180.0; float c = (float)Math.Cos(a), n = (float)Math.Sin(a), ex = dx * c - dz * n, ez = dx * n + dz * c;
                        if (!Allowed(x + ex * 0.6f, z + ez * 0.6f) || !Clear(ex, ez, ahead)) continue;
                        if (deg > 0f && s < 0f) side = -side;      // (it keeps to the side it has found)
                        dx = ex; dz = ez; found = true; if (deg > 30f) { heldX = ex; heldZ = ez; heldUntil = now + 0.5 + deg * 0.011; } else heldUntil = 0; break;
                    }
                    if (found) break;
                }
                float want = found ? Math.Max(0.6f, Math.Min(most, l * 1.6f)) : 0f; speed += Math.Max(-9f * dt, Math.Min(5f * dt, want - speed));
                if (!found)
                {
                    if (stuckSince < 0) stuckSince = now; speed = 0f;
                    if (now - stuckSince > 2) { looseness = now < looseUntil + 8 ? 2 : 1; looseUntil = now + 2.4; stuckSince = now; }
                    return;
                }
                stuckSince = -1;
                float to = Deg(dx, dz), d = (float)Math.IEEERemainder(to - yaw, 360.0); yaw = (float)Math.IEEERemainder(yaw + Math.Max(-420f * dt, Math.Min(420f * dt, d * Math.Min(1f, 12f * dt))), 360.0);
                float face = Math.Max(0f, (float)Math.Cos(d * Math.PI / 180.0)); x += dx * speed * face * dt; z += dz * speed * face * dt;
            }
            static readonly float[] Ways = { 0f, 22f, 45f, 70f, 95f, 125f }, One = { 1f }, Both = { 1f, -1f };

            protected override void Host(double now)
            {
                if (rig == null) return;
                float dt = (float)Math.Min(0.1, Math.Max(0.0, now - lastNow)); lastNow = now; if (dt <= 0f) return;
                // who is there
                PuzzlePlayer near = null, friend = null; float nearD = 1e9f, friendD = 1e9f, denD = 1e9f; IReadOnlyList<PuzzlePlayer> all = PuzzleSDK.players;
                for (int i = 0; all != null && i < all.Count; i++)
                {
                    PuzzlePlayer p = all[i]; if (p == null || !p.isOnline) continue;
                    Vector3 l = root.InverseTransformPoint(p.position); if (l.y < -6f || l.y > 14f) continue;
                    float d = Dist(l.x, l.z, x, z); if (d < nearD) { nearD = d; near = p; } if (p.id == with) { friend = p; friendD = d; }
                    if (l.y < 4f) denD = Math.Min(denD, Dist(l.x, l.z, DenX + OutX * 2f, DenZ + OutZ * 2f));
                }
                if (TestWake) { TestWake = false; denD = 0f; seenFor = 9f; }
                if (TestPet) { TestPet = false; Petted(near != null ? near.id : "", now); }
                bool tell = false;
                if (mode == 0)
                {
                    seenFor = denD < 5.6f ? seenFor + dt : 0f;
                    if (seenFor > 0.5f) { mode = 1; with = near != null ? near.id : ""; joyAt = now + 0.9; aloneSince = homeSince = stuckSince = -1; seenFor = 0f; tell = true; Log("the baby T-rex is awake"); }
                }
                else if (TestRexX > -900f) { float d = Dist(x, z, TestRexX, TestRexZ); if (d > 0.35f) Walk(TestRexX, TestRexZ, 3.2f, dt, now); else speed = 0f; }
                else if (now < joyAt + 2.4 || now < petAt + 2.2) speed = 0f;      // (hopping, or being petted)
                else
                {
                    if (near != null && nearD < 34f && (friend == null || friendD > 34f || nearD < friendD * 0.45f)) { with = near.id; friend = near; friendD = nearD; tell = true; }
                    bool company = friend != null && friendD < 46f && !TestHome;
                    if (company) { aloneSince = homeSince = -1; } else if (aloneSince < 0) aloneSince = now;
                    if (company)
                    {
                        Vector3 l = root.InverseTransformPoint(friend.position);
                        if (friendD > (speed > 0.05f ? 1.9f : 3f)) { float dx = l.x - x, dz = l.z - z, k = Math.Max(0f, friendD - 1.5f) / Math.Max(0.01f, friendD); Walk(x + dx * k, z + dz * k, friendD > 8f ? 4.1f : friendD > 4.5f ? 3.3f : 1.7f, dt, now); }
                        else
                        {
                            speed = 0f; float d = (float)Math.IEEERemainder(Deg(l.x - x, l.z - z) - yaw, 360.0);      // (it turns to face them, once they are well to the side)
                            if (Math.Abs(d) > 50f) yaw += Math.Sign(d) * Math.Min(Math.Abs(d) - 30f, 200f * dt);
                        }
                    }
                    else if (now - aloneSince > (TestHome ? 0 : 5))
                    {
                        float d = Dist(x, z, NestX, NestZ); with = "";
                        if (d > 0.32f) { if (homeSince < 0) homeSince = now; Walk(NestX, NestZ, 1.9f, dt, now); if ((stuckSince > 0 && now - stuckSince > 20 || now - homeSince > 240) && nearD > 30f) { x = NestX; z = NestZ; tell = true; } }
                        else
                        {
                            speed = 0f; float e = (float)Math.IEEERemainder(Deg(OutX, OutZ) - yaw, 360.0);
                            if (Math.Abs(e) > 4f) yaw += Math.Sign(e) * Math.Min(Math.Abs(e), 160f * dt); else { mode = 0; TestHome = false; tell = true; Log("the baby T-rex is in bed again"); }
                        }
                    }
                    else speed = 0f;
                }
                RexPlace = (mode == 0 ? "asleep" : "up") + " at " + F(x, "0.0") + ", " + F(z, "0.0") + " on " + F(sy - root.position.y, "0.0") + " heading " + F(yaw, "0") + ", " + F(speed, "0.0") + " m/s" + (stuckSince > 0 ? ", no way on for " + F(now - stuckSince, "0") + " s" : "");
                string s2 = "R1|" + mode + "|" + F(x, "0.00") + "|" + F(z, "0.00") + "|" + F((yaw % 360f + 360f) % 360f, "0") + "|" + F(speed, "0.0") + "|" + with.Replace('|', '/') + "|" + F(joyAt, "0.00") + "|" + F(petAt, "0.00");
                if (s2 != told && (tell || now - lastTell > (speed > 0f ? 0.14 : 0.3))) { told = s2; lastTell = now; Publish(s2); }
            }
            void Petted(string who, double now)
            {
                if (now < petAt + 1.0) return;
                if (mode == 0) { mode = 1; aloneSince = homeSince = stuckSince = -1; joyAt = now + 2.4; }
                petAt = now; if (who.Length > 0) with = who;
            }
            public override void Asked(string[] f, double now) { if (f.Length > 1 && f[0] == "pet") Petted(string.Join(" ", f, 1, f.Length - 1), now); }

            // ---- every PC ----
            protected override void Heard(string[] f)
            {
                if (f.Length < 9 || f[0] != "R1") return;
                int was = hMode; hMode = int.Parse(f[1]); hx = (float)D(f[2]); hz = (float)D(f[3]); hYaw = (float)D(f[4]); float sp = (float)D(f[5]); hWith = f[6]; hJoy = D(f[7]); hPet = D(f[8]); heardAt = Mirror.NetworkTime.time;
                if (sp > 0.05f || hSpeed > 0.05f || was != hMode) stoodSince = heardAt; hSpeed = sp;
            }

            protected override void Draw(double now, Vector3 eye, bool near)
            {
                for (int i = 0; near && i < figures.Length; i++)
                    if (figures[i] != null)
                    {
                        double a = now * (9.0 + i * 1.7) * (i % 2 == 0 ? 1 : -1) % 360.0; Vector3 p = figureAt[i]; p.y += 0.14f * (float)Math.Sin(now * 0.7 + i * 1.3);
                        figures[i].localPosition = p; figures[i].localRotation = Quaternion.Euler(0f, (float)a, 0f) * figureTurn[i];
                    }
                if (rig == null) return;
                float dt = Math.Min(Time.deltaTime, 0.1f), gx = hx, gz = hz;
                if (IsHost) { gx = x; gz = z; hYaw = yaw; }
                else { double since = Math.Min(0.4, now - heardAt); double a = hYaw * Math.PI / 180.0; gx += (float)(Math.Sin(a) * hSpeed * since); gz += (float)(Math.Cos(a) * hSpeed * since); }
                if (!placed || Dist(sx, sz, gx, gz) > 6f) { sx = gx; sz = gz; sYaw = hYaw; sy = root.position.y; placed = true; sy = Under(sx, sz, root.position.y + 1.3f, root.position.y); }
                float k = IsHost ? 1f : 1f - (float)Math.Exp(-9f * dt), ox = sx, oz = sz; sx += (gx - sx) * k; sz += (gz - sz) * k;
                float moved = Dist(ox, oz, sx, sz) / Math.Max(0.001f, dt); sSpeed += (Math.Min(6f, moved) - sSpeed) * Math.Min(1f, 10f * dt);
                float dy = (float)Math.IEEERemainder(hYaw - sYaw, 360.0), ty = dy * (1f - (float)Math.Exp(-12f * dt)); sYaw += ty; sTurn += (ty / Math.Max(0.001f, dt) - sTurn) * Math.Min(1f, 8f * dt);
                float ground = Under(sx, sz, sy + 1.0f + (IsHost && lastNow < looseUntil ? 1f : 0f), sy); sy += Math.Max(-4f * dt, Math.Min(4f * dt, ground - sy));
                if (!near) { Hush(); return; }
                Vector3 at = root.TransformPoint(new Vector3(sx, 0f, sz)); at.y = sy; rexT.position = at; rexT.rotation = Quaternion.Euler(0f, sYaw + Spin(now), 0f);

                var d = new RexDrive { speed = sSpeed, turn = sTurn, asleep = hMode == 0, joy = now > hJoy && now < hJoy + 2.2, petted = now > hPet && now < hPet + 2.1, sitting = hMode == 1 && hSpeed < 0.05f && now - stoodSince > 9 && now > hPet + 5, time = (float)(now % 10000.0) };
                // whom it looks at: its friend, else whoever is nearest
                Vector3 look = default; float best = 22f; bool have = false; IReadOnlyList<PuzzlePlayer> all = PuzzleSDK.players;
                for (int i = 0; all != null && i < all.Count; i++)
                {
                    PuzzlePlayer p = all[i]; if (p == null || !p.isOnline) continue;
                    Vector3 q = p.position; float r = (q - at).magnitude; if (p.id == hWith) r *= 0.3f; if (r < best) { best = r; look = q; look.y += 0.52f; have = true; }
                }
                d.hasLook = have; d.look = look;
                Voice(now, at, ref d); rig.Animate(d, dt);

                if (pressed && (eye - at).sqrMagnitude < 16f && (Looks(headBox, 2.7f) || Looks(bodyBox, 2.7f)))
                {
                    string me = ""; for (int i = 0; all != null && i < all.Count; i++) if (all[i] != null && all[i].isLocal) me = all[i].id ?? "";
                    Ask("pet " + me);
                }
                Say = (hMode == 0 ? "asleep" : d.joy ? "hopping" : d.petted ? "petted" : d.sitting ? "sitting" : "up") + " at " + F(sx, "0.0") + ", " + F(sz, "0.0") + ", " + F(sSpeed, "0.0") + " m/s";
            }
            float Spin(double now) { double t = now - hJoy; return t > 0.95 && t < 1.45 ? 360f * Smooth((float)((t - 0.95) / 0.5)) : 0f; }      // (one hop is a whole turn)
            static float Smooth(float t) => t * t * (3f - 2f * t);
            float Under(float px, float pz, float from, float other)
            {
                Vector3 o = root.TransformPoint(new Vector3(px, 0f, pz)); o.y = from;
                return Physics.Raycast(o, Vector3.down, out RaycastHit hit, 3f, 1 << 10, QueryTriggerInteraction.Ignore) ? hit.point.y : other;
            }

            void Voice(double now, Vector3 at, ref RexDrive d)
            {
                Vector3 mouth = at; mouth.y += 0.9f;
                if (hMode == 0 && now > hPet + 3) { if (snore == null) snore = Sound("Snore", mouth, 0.55f, 1.12f, true); else snore.transform.position = mouth; } else Hush();
                void Say1(string s, float level, float pitch, float jaw) { Sound(s, mouth, level, pitch); jawFor = Time.time + jaw; soundAt = now; }
                if (now > hJoy && now < hJoy + 0.4 && soundAt < hJoy) Say1("Chirp", 1f, 1f, 0.75f);
                else if (now > hPet && now < hPet + 0.4 && soundAt < hPet) Say1("Trill", 1f, 1f, 0.5f);
                // now and then a very small roar, or a chirp, the same on every PC
                int slot = (int)(now / 17.0); if (hMode == 1 && slot != lastSlot) { if (lastSlot >= 0 && !d.joy && !d.petted) { uint h = (uint)slot * 2654435761u; h ^= h >> 15; if (h % 5 < 2) Say1("Roar", 0.9f, 1f, 0.85f); else if (h % 5 == 2) Say1("Chirp", 0.6f, 1.08f, 0.4f); } lastSlot = slot; }
                d.jaw = Time.time < jawFor ? 0.75f : 0f;
            }
            void Hush() { if (snore != null) { UnityEngine.Object.Destroy(snore.gameObject); snore = null; } }
        }
    }
}
