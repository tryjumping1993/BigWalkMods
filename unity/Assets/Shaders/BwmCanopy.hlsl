#ifndef BWM_CANOPY_INCLUDED
#define BWM_CANOPY_INCLUDED
// The snow in the firs' crowns (Winter Walk: SnowClimate's canopy, TreeSnow). How full the crowns are goes by the
// weather: snowfall loads them, sun and a thaw empty them, in bands of height and of ground turned to the sun or from
// it. Each tree's boughs are divided into clumps (Kit.AddFir numbers them in the second UV channel), and each clump
// has its own point at which it lets go, from the tree's place and the clump's number, so no two trees empty alike
// and every player sees the same ones go: nothing is kept for a tree and nothing is sent for one.
//   - As the load falls past a clump's point the clump drops: first its top rank of boughs, then the three under it,
//     a fraction of a second apart. Until then its snow thins and breaks into patches.
//   - Under falling snow, and in a blizzard's wind, clumps also slide off by turns (the turnover clock), and fill again.
//   - A loaded bough hangs low; freed, it springs up and swings to rest.
//   - A player brushing through a fir's low boughs knocks their snow off (TreeSnow: _BwmBrushA/B, the nearest trees
//     brushed lately): those clumps hold none until snowfall loads them again, and swing as they are freed.
// TreeSnow.cs works out the same numbers for the trees near the camera, to drop the snow from the bough as it goes:
// a change here must be made there too.
// Without Winter Walk (the editor, a pack loaded without the island) _BwmCanopyOn is 0: the authored winter.
#include "BwmCover.hlsl"

float _BwmCanopyOn;
float4 _BwmCanopyA[16];      // by band: the load (0..1), its change a second, the turnover clock's fraction, its rate a second
float4 _BwmCoverSize;        // the cover texture's width and height in points; its alpha is each point's canopy band
float4 _BwmBrushA[16];       // firs brushed by players: the trunk's x and z, which clumps (bits of sector + 5 x tier: 0-14, 15-29)
float4 _BwmBrushB[16];       // seconds since, the share of their snow back (0..1)
float _BwmBrushCount;
float _BwmSnowDebug;         // for tests (TreeSnow.Debug): firs drawn red where a bough holds no snow, drifts by their state
// Boughs moved by the players in a fir (Winter Walk's TreeSway): the firs a player is in, by their trunk's place (x, the
// lowest feet, z, the highest top of the bodies in it), and for each up to six pushers (x, z, strength, the body's top: a
// point following a body, whose strength springs up while it is there and back past nothing after; a body's wake trails it
// with a strength below nothing)
float _BwmSwayCount;
float4 _BwmSwayTree[16];
float4 _BwmSwayPush[96];
// This PC's player's eye (xyz) and how far round it no frond is drawn (w; 0: none): BwmFirEyeClip
float4 _BwmEye;
// The snow under a bough (TreeSway): the island's height grid in decimetres (R16, on the cover texture's grid)
TEXTURE2D(_BwmGroundTex);
float _BwmGroundOn;
// How far a fir by something built or a rock may reach each way (TreeSway): the firs (x, foot, z, height), and for each
// three heights (0.9 m, 0.3 and 0.55 of the height; two float4 each, eighths 0-3 and 4-7) the reach in metres
float _BwmReachCount;
float4 _BwmReachTree[8];
float4 _BwmReach[48];

float BwmGroundAt(float2 xz)
{
    float2 f = float2(xz.x * _BwmCoverParams.x + _BwmCoverParams.y, xz.y * _BwmCoverParams.z + _BwmCoverParams.w) * _BwmCoverSize.xy - 0.5;
    int2 i0 = (int2)floor(f), most = (int2)_BwmCoverSize.xy - 1;
    float2 t = f - (float2)i0;
    float a = _BwmGroundTex.Load(int3(clamp(i0, int2(0, 0), most), 0)).r;
    float b = _BwmGroundTex.Load(int3(clamp(i0 + int2(1, 0), int2(0, 0), most), 0)).r;
    float c = _BwmGroundTex.Load(int3(clamp(i0 + int2(0, 1), int2(0, 0), most), 0)).r;
    float d = _BwmGroundTex.Load(int3(clamp(i0 + int2(1, 1), int2(0, 0), most), 0)).r;
    return lerp(lerp(a, b, t.x), lerp(c, d, t.x), t.y) * 6553.5;      // (decimetres in 0..1 of 65535)
}

// A bough lies on the snow rather than going under it: lifted to a hand's breadth over the snow's surface there (eased in
// over 0.3 m either side, so nothing kinks), more towards its tip. Only the island's firs' boughs (code > 0), whose
// origin is the trunk's foot: the coarse grid gives only the rise from there.
void BwmFirRest(inout float3 positionWS, float3 origin)
{
    if (_BwmGroundOn < 0.5) return;
    if (positionWS.y - origin.y > 3.5) return;      // (no slope rises that far under a crown)
    float flex = smoothstep(0.35, 1.2, length(positionWS.xz - origin.xz));
    if (flex <= 0.0) return;
    float under = origin.y + BwmGroundAt(positionWS.xz) - BwmGroundAt(origin.xz) + 0.12 - positionWS.y;
    if (under <= -0.3) return;
    float lift = under >= 0.3 ? under : (under + 0.3) * (under + 0.3) / 1.2;
    positionWS.y += lift * flex;
}

// A fir by something built or a rock: its boughs drawn in short of it, and a little up, as they would bend against it
void BwmFirReach(inout float3 positionWS, float3 origin)
{
    int n = (int)_BwmReachCount;
    if (n <= 0) return;
    int t = -1;
    [loop] for (int i = 0; i < n; i++)
    {
        float4 a = _BwmReachTree[i];
        if (abs(a.x - origin.x) + abs(a.z - origin.z) < 0.02) { t = i; break; }
    }
    if (t < 0) return;
    float2 from = positionWS.xz - origin.xz;
    float r = length(from);
    if (r < 0.4) return;
    float height = _BwmReachTree[t].w, rise = positionWS.y - origin.y;
    float h0 = 0.9, h1 = max(1.4, height * 0.3), h2 = max(2.2, height * 0.55);
    float tier = rise <= h0 ? 0.0 : rise <= h1 ? (rise - h0) / (h1 - h0) : rise <= h2 ? 1.0 + (rise - h1) / (h2 - h1) : 2.0;
    float a8 = atan2(from.y, from.x) * (8.0 / (2.0 * PI));
    a8 = a8 < 0.0 ? a8 + 8.0 : a8;
    int s0 = ((int)floor(a8)) % 8, s1 = (s0 + 1) % 8;
    float fs = frac(a8);
    int t0 = (int)floor(tier), t1 = min(t0 + 1, 2);
    float ft = tier - (float)t0;
    float4 lo0 = _BwmReach[t * 6 + t0 * 2], hi0 = _BwmReach[t * 6 + t0 * 2 + 1], lo1 = _BwmReach[t * 6 + t1 * 2], hi1 = _BwmReach[t * 6 + t1 * 2 + 1];
    float L00 = s0 < 4 ? lo0[s0] : hi0[s0 - 4], L01 = s1 < 4 ? lo0[s1] : hi0[s1 - 4];
    float L10 = s0 < 4 ? lo1[s0] : hi1[s0 - 4], L11 = s1 < 4 ? lo1[s1] : hi1[s1 - 4];
    float L = lerp(lerp(L00, L01, fs), lerp(L10, L11, fs), ft);
    const float soft = 0.4;
    if (r <= L - soft) return;
    float within = (L - soft) + soft * (1.0 - exp(-(r - (L - soft)) / soft));
    positionWS.xz = origin.xz + from * (within / r);
    positionWS.y += (r - within) * 0.35;
}

uint BwmMix(uint x)
{
    x ^= x >> 16; x *= 0x7feb352du;
    x ^= x >> 15; x *= 0x846ca68bu;
    x ^= x >> 16;
    return x;
}
float BwmUnit(uint x) { return (float)(x >> 8) * (1.0 / 16777216.0); }

int BwmCanopyBand(float3 origin)
{
    int2 size = (int2)_BwmCoverSize.xy;
    float2 uv = float2(origin.x * _BwmCoverParams.x + _BwmCoverParams.y, origin.z * _BwmCoverParams.z + _BwmCoverParams.w);
    int2 texel = clamp((int2)floor(uv * _BwmCoverSize.xy), int2(0, 0), size - 1);
    return clamp((int)(_BwmCoverTex.Load(int3(texel, 0)).a * 255.0 + 0.5), 0, 15);
}

float BwmWrapAngle(float a) { return a - 6.2831853 * floor((a + 3.14159265) / 6.2831853); }

// A listed fir's boughs moved by the players in it (TreeSway), each bough as one piece by its frame (Kit.AddFir: its
// root's height over the tree's foot, its angle, its length and its droop, in the tree's own frame; every spray of a bough,
// its side sprays and lower layer too, carries the same): for each body that meets the bough (its lowest spray at the
// body's distance from the trunk, its width there, against the body), the bough is lifted about its root until it clears
// the body's top, as far as a bough lifts, and swung round the trunk to the side of the body it lies on for what the lift
// leaves. Up to the body it turns; beyond it the bough is carried (it bends there). Moving single vertices could not part
// them: a spray is two cards 1.2 to 1.6 m long, and a card with corners either side of a body still passes through it.
void BwmFirSway(inout float3 positionWS, float3 origin, float4 frame)
{
    int n = (int)_BwmSwayCount;
    if (n <= 0 || frame.z <= 0.0) return;
    int t = -1;
    [loop] for (int i = 0; i < n; i++)
    {
        float4 a = _BwmSwayTree[i];
        if (abs(a.x - origin.x) + abs(a.z - origin.z) < 0.02) { t = i; break; }
    }
    if (t < 0) return;
    float3 along = mul((float3x3)GetObjectToWorldMatrix(), float3(cos(frame.y), 0.0, sin(frame.y)));
    float scale = length(along);
    float2 way = along.xz / max(scale, 0.0001);
    float rootY = origin.y + frame.x * scale, len = frame.z * scale;
    float thetaS = atan2(way.y, way.x);
    float lift = 0.0, swing = 0.0, rc = 0.0, strongest = 0.0;
    [unroll] for (int k = 0; k < 6; k++)
    {
        float4 q = _BwmSwayPush[t * 6 + k];
        if (abs(q.z) < 0.001) continue;
        float2 pb = q.xy - origin.xz;
        float rb = max(length(pb), 0.35);
        float reaches = smoothstep(len * 0.95 + 0.48, len * 0.95 + 0.15, rb);      // (its sprays reach the body)
        if (reaches <= 0.0) continue;
        // its half-width at the body's distance: the main spray's card, widest at its middle, then the side sprays fanning
        // out from there
        float mid = 0.36 * len;
        float half = min(0.2 * len * lerp(0.39, 1.0, saturate(rb / mid)) + max(0.0, rb - mid) * 0.55, 0.6 * len);
        float d = BwmWrapAngle(thetaS - atan2(pb.y, pb.x));
        float gap = atan2(half, rb) + asin(saturate(0.48 / rb));       // (round the trunk, nearer than this it meets the body)
        if (abs(d) >= gap * 1.25) continue;
        // (each of these fades in, so a bough rises and settles as a body comes and goes rather than snapping: whole within
        // the gap, fading out beyond it)
        float edge = smoothstep(gap * 1.25, gap, abs(d));
        // its lowest spray there (the lower layer, drooping more, and the cards' wings falling away from the spine) and its
        // highest, against the body's top and feet
        float lateral = min(rb * sin(abs(d)), half);
        float low = rootY - 0.07 * len - rb * tan(frame.w + 0.3) - 0.3 * lateral;
        float high = rootY - rb * tan(frame.w) + 0.08;
        float top = q.w;
        float over = smoothstep(top - 1.75, top - 1.5, high);            // (not under the body's feet)
        float need = top + 0.06 - low;                                    // (how far it must rise there to clear the top)
        if (need <= 0.0) continue;
        float up = min(atan2(need, rb), 0.6);                             // (a bough lifts so far, then gives sideways)
        float left = need - rb * tan(up);
        float aside = (d < 0.0 ? -1.0 : 1.0) * max(0.0, gap - abs(d)) * smoothstep(0.0, 0.25, left);
        float w = reaches * edge * over;
        up *= w; aside *= w;
        float s = q.z;
        if (abs(up * s) > abs(lift)) lift = up * s;
        if (abs(aside * s) > abs(swing)) swing = aside * s;          // (the strongest push of each: a wake does not undo its body's)
        if (abs(s) > strongest) { strongest = abs(s); rc = rb; }
    }
    if (rc <= 0.0) return;
    swing = clamp(swing, -1.2, 1.2);
    float2 from = positionWS.xz - origin.xz;
    float r = max(length(from), 0.0001);
    float carried = -0.25 * log(exp(-r / 0.25) + exp(-rc / 0.25));      // (a smooth min of r and the body's distance)
    positionWS.y += max(0.0, carried - 0.25) * tan(lift);
    positionWS.xz += float2(-from.y, from.x) / r * (carried * swing);
}

// No frond within _BwmEye.w of this PC's player's eye (the camera is in the head: a card there filled the view); every pass
// asks, so the depth and the shadows agree
void BwmFirEyeClip(float3 positionWS)
{
    if (_BwmEye.w <= 0.0) return;
    float3 d = positionWS - _BwmEye.xyz;
    clip(dot(d, d) - _BwmEye.w * _BwmEye.w);
}

// A fir's vertex in the world, moved as its bough hangs or springs; 'holds' is the share of its authored snow it holds
// now (0..1) and 'wet' how wet it is from melting. 'code' is the bough's number (0: the trunk, the far crown's core, a
// birch, a fir that is not the island's: they hold what the crowns hold on the whole, and do not move).
void BwmFirCanopyPlace(float3 positionOS, float code, out float3 positionWS, out float holds, out float wet)
{
    positionWS = TransformObjectToWorld(positionOS);
    holds = 1.0; wet = 0.0;
    if (_BwmCanopyOn < 0.5) return;
    float3 origin = float3(GetObjectToWorldMatrix()._m03, GetObjectToWorldMatrix()._m13, GetObjectToWorldMatrix()._m23);
    float4 band = _BwmCanopyA[BwmCanopyBand(origin)];
    float load = band.x, change = band.y;
    wet = saturate(-change * 350.0) * saturate(load * 3.0);
    if (code < 0.5) { holds = load; return; }

    uint k = (uint)(code + 0.5) - 1u;
    uint rank = k & 3u, clump = k >> 2, sector = clump % 5u, tier = clump / 5u;
    int ix = (int)floor(origin.x * 4.0), iz = (int)floor(origin.z * 4.0);
    uint seed = BwmMix((asuint(ix) * 73856093u) ^ (asuint(iz) * 19349663u) ^ (clump * 83492791u));
    float angle = ((float)sector + 0.5) * (6.2831853 / 5.0);
    float3 facing = normalize(mul((float3x3)GetObjectToWorldMatrix(), float3(cos(angle), 0.0, sin(angle))));
    // where this clump lets go: its own, sooner on the sunny (south) side and high in the crown
    float hold = clamp(0.03 + BwmUnit(seed) * 0.82 + 0.08 * max(0.0, -facing.z) + 0.012 * (float)tier - 0.006 * (float)rank, 0.02, 0.97);
    float turn = frac(band.z + BwmUnit(BwmMix(seed ^ 0x5bd1e995u)) - 0.0015 * (float)rank);
    float refill = smoothstep(0.0, 0.2, turn);
    float over = load - hold;
    holds = over > 0.0 ? lerp(0.62, 1.0, saturate(over / 0.22)) * refill : 0.0;
    if (over <= 0.0 && over > -0.05 && change > 0.0) holds = 0.62 * refill * saturate(1.0 + over / 0.05) * saturate(change * 600.0);      // (loading: it gathers, not pops)
    float held = holds;
    holds = max(holds, 0.26 * saturate(load * 3.0));      // (a bough that has let go keeps a few patches, while any crown holds snow)

    // the bough hangs by its load, and swings to rest after letting go (the time since, from how fast things change)
    float since = 99.0;
    if (over <= 0.0 && change < -0.00001) since = over / change;
    if (band.w > 0.000001 && over > 0.0) since = min(since, turn / band.w);
    // knocked off by a player brushing past: none on it until it is loaded again
    int brushed = (int)_BwmBrushCount;
    [loop] for (int e = 0; e < brushed; e++)
    {
        float4 a = _BwmBrushA[e];
        if (abs(a.x - origin.x) + abs(a.y - origin.z) > 0.02) continue;
        uint bits = clump < 15u ? (uint)a.z : (uint)a.w;
        if (((bits >> (clump % 15u)) & 1u) == 0u) continue;
        float4 b = _BwmBrushB[e];
        held = min(held, b.y);
        holds = min(holds, max(b.y, 0.18 * saturate(load * 3.0)));
        since = min(since, b.x);
    }
    float2 fromTrunk = positionWS.xz - origin.xz;
    float reach = length(fromTrunk);
    float hang = (0.5 - held) * 0.13;
    if (since < 3.0) hang = lerp(hang, (0.5 - 0.7) * 0.13, exp(-2.0 * since) * cos(8.0 * since));
    positionWS.y += reach * hang;
}
void BwmFirPlace(float3 positionOS, float code, float4 frame, out float3 positionWS, out float holds, out float wet)
{
    BwmFirCanopyPlace(positionOS, code, positionWS, holds, wet);
    float3 origin = float3(GetObjectToWorldMatrix()._m03, GetObjectToWorldMatrix()._m13, GetObjectToWorldMatrix()._m23);
    if (code > 0.5)
    {
        BwmFirReach(positionWS, origin);
        BwmFirRest(positionWS, origin);
        BwmFirSway(positionWS, origin, frame);
    }
}
#endif
