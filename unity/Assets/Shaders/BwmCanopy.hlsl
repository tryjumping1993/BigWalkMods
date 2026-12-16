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
// Boughs bent by what touches them (Winter Walk: TreeSway.cs, BoughSim.cs). Each spray of a near fir has a number
// (Kit.AddFir: the second UV channel's y, from 1) and its points know how far along its stem they are and their way from it
// (the third channel). For the firs round the camera whose boughs touch something, Winter Walk keeps a row of a texture:
// four texels a spray, how far its stem's start, middle and tip have moved from where they grow (m, in the world), and the
// surface it lies against. The table finds a fir's row by its trunk's place.
float4 _BwmPoseInfo;         // x: on; y: the table's size - 1; z, w: the bends fade out between these distances from the eye (m)
TEXTURE2D(_BwmPoseTable);    // x, z of the trunk; its row + 1 (0: nothing here); 1 while a body is in it
TEXTURE2D(_BwmPoseTex);      // a spray's: [0] start, 1 / its length (0: not bent); [1] middle, how far it lies on something (0..1); [2] tip; [3] the surface: its normal and distance from the trunk's foot
// The bodies among the boughs: a capsule each, its two ends (xyz) and its radius (A.w)
float _BwmBodyCount;
float4 _BwmBodyA[8];
float4 _BwmBodyB[8];
// This PC's player's eye (xyz) and how far round it fronds thin out (w; 0: not at all): BwmFirEyeClip
float4 _BwmEye;

int BwmPoseRow(float3 origin, out float live)
{
    live = 0.0;
    uint mask = (uint)_BwmPoseInfo.y;
    uint h = ((uint)((int)floor(origin.x * 4.0)) * 73856093u) ^ ((uint)((int)floor(origin.z * 4.0)) * 19349663u);
    h ^= h >> 13;
    [loop] for (uint i = 0u; i < 16u; i++)
    {
        float4 e = _BwmPoseTable.Load(int3((int)((h + i) & mask), 0, 0));
        if (e.z < 0.5) return -1;
        if (abs(e.x - origin.x) + abs(e.y - origin.z) < 0.02) { live = e.w; return (int)(e.z + 0.5) - 1; }
    }
    return -1;
}

// v turned by the least turn that takes 'from' to 'to' (both of length 1)
float3 BwmTurn(float3 v, float3 from, float3 to)
{
    float3 k = cross(from, to);
    return v + cross(k, v) + cross(k, cross(k, v)) / (1.0 + max(dot(from, to), -0.9));
}

// A height over a surface kept above it: the same from k up, pressed flat towards the surface under that
float BwmOver(float h, float k) { return h > k ? h : k * exp(clamp((h - k) / k, -12.0, 0.0)); }

// A spray's point bent with its stem: the stem's move at 's' (through its start, middle and tip), the point's way from the
// stem turned with the stem's direction, and then laid over what the spray touches: the surface its bough rests on, and
// the bodies among the boughs, on whose near side the stem is kept (BoughSim), so its needles fold round them
bool BwmFirBend(inout float3 positionWS, float3 origin, float spray, float4 frame, float3 tangentOS, inout float3 from, inout float3 to, out float lies)
{
    lies = 0.0;
    float2 away = origin.xz - _BwmEye.xz;
    float far = dot(away, away);
    if (far > _BwmPoseInfo.w * _BwmPoseInfo.w) return false;
    float live;
    int row = BwmPoseRow(origin, live);
    if (row < 0) return false;
    int at = ((int)(spray + 0.5) - 1) * 4;
    float4 a = _BwmPoseTex.Load(int3(at, row, 0));
    if (a.w <= 0.0) return false;
    float4 b = _BwmPoseTex.Load(int3(at + 1, row, 0)), c = _BwmPoseTex.Load(int3(at + 2, row, 0)), face = _BwmPoseTex.Load(int3(at + 3, row, 0));
    float share = 1.0 - smoothstep(_BwmPoseInfo.z, _BwmPoseInfo.w, sqrt(far));
    float s = frame.x;
    float3 moved = a.xyz * ((1.0 - s) * (1.0 - 2.0 * s)) + b.xyz * (4.0 * s * (1.0 - s)) + c.xyz * (s * (2.0 * s - 1.0));
    float3 slope = a.xyz * (4.0 * s - 3.0) + b.xyz * (4.0 - 8.0 * s) + c.xyz * (4.0 * s - 1.0);
    from = normalize(TransformObjectToWorldDir(tangentOS));
    to = normalize(from + slope * (a.w * share));
    float3 side = mul((float3x3)GetObjectToWorldMatrix(), frame.yzw);
    float3 stem = positionWS - side + moved * share;
    float3 p = stem + BwmTurn(side, from, to);
    lies = b.w * share;
    if (dot(face.xyz, face.xyz) > 0.25)
    {
        float h = dot(face.xyz, p - origin) - face.w;
        p += face.xyz * ((BwmOver(h, 0.07) - h) * share);
    }
    if (live > 0.5)
    {
        int n = (int)_BwmBodyCount;
        [loop] for (int i = 0; i < n; i++)
        {
            float3 low = _BwmBodyA[i].xyz, axis = _BwmBodyB[i].xyz - low;
            float radius = _BwmBodyA[i].w, ll = max(dot(axis, axis), 0.0001);
            float3 d = p - (low + axis * saturate(dot(p - low, axis) / ll));
            if (dot(d, d) > 1.0) continue;
            float3 n3 = stem - (low + axis * saturate(dot(stem - low, axis) / ll));
            float out3 = length(n3);
            n3 /= max(out3, 0.0001);
            float along = dot(d, n3), aside = length(d - n3 * along);
            float over = along - sqrt(max(0.0, radius * radius - aside * aside));
            float holds = smoothstep(0.3 * radius, 0.75 * radius, out3) * (1.0 - smoothstep(0.75 * radius, 1.05 * radius, aside));
            p += n3 * ((BwmOver(over, 0.05) - over) * holds);
        }
    }
    positionWS = p;
    return true;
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

// Fronds thin out close to this PC's player's eye (the camera is in the head: a card there filled the view), in small
// broken patches from _BwmEye.w to a bit over half of it; every pass that draws to the screen asks, so the depth agrees
void BwmFirEyeClip(float3 positionWS)
{
    if (_BwmEye.w <= 0.0) return;
    float3 d = positionWS - _BwmEye.xyz;
    float dd = dot(d, d);
    if (dd > _BwmEye.w * _BwmEye.w) return;
    clip(sqrt(dd) / _BwmEye.w - lerp(0.55, 1.0, BwmCoverNoise(positionWS * 55.0)));
}

// A fir's vertex in the world, moved as its bough hangs or springs; 'holds' is the share of its authored snow it holds
// now (0..1) and 'wet' how wet it is from melting. 'code' is the bough's number (0: the trunk, the far crown's core, a
// birch, a fir that is not the island's: they hold what the crowns hold on the whole, and do not move). 'hang' is how far
// the point sinks or rises by the snow on its bough (m).
void BwmFirCanopyPlace(float3 positionOS, float code, out float3 positionWS, out float holds, out float wet, out float hang)
{
    hang = 0.0;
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
    float swing = (0.5 - held) * 0.13;
    if (since < 3.0) swing = lerp(swing, (0.5 - 0.7) * 0.13, exp(-2.0 * since) * cos(8.0 * since));
    hang = reach * swing;
}
// 'bough' is the point's clump and its spray's number, 'frame' how far along the stem it is and its way from it (Kit.AddFir).
// Directions on the surface turn as 'from' turns to 'to' (BwmTurn).
void BwmFirPlace(float3 positionOS, float2 bough, float4 frame, float3 tangentOS, out float3 positionWS, out float holds, out float wet, out float3 from, out float3 to)
{
    float hang;
    BwmFirCanopyPlace(positionOS, bough.x, positionWS, holds, wet, hang);
    from = to = float3(0.0, 1.0, 0.0);
    if (bough.y > 0.5 && _BwmPoseInfo.x > 0.5)
    {
        float3 origin = float3(GetObjectToWorldMatrix()._m03, GetObjectToWorldMatrix()._m13, GetObjectToWorldMatrix()._m23);
        float lies;
        if (BwmFirBend(positionWS, origin, bough.y, frame, tangentOS, from, to, lies)) hang *= 1.0 - lies;      // (a bough lying on something does not sink into it)
    }
    positionWS.y += hang;
}
#endif
