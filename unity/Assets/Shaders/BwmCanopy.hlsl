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

// A fir's vertex in the world, moved as its bough hangs or springs; 'holds' is the share of its authored snow it holds
// now (0..1) and 'wet' how wet it is from melting. 'code' is the bough's number (0: the trunk, the far crown's core, a
// birch, a fir that is not the island's: they hold what the crowns hold on the whole, and do not move).
void BwmFirPlace(float3 positionOS, float code, out float3 positionWS, out float holds, out float wet)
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
#endif
