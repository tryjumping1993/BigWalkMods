#ifndef BWM_FLAKES_INCLUDED
#define BWM_FLAKES_INCLUDED
// Falling snow simulated on the graphics card (Winter Walk's SnowFall, 2026-12-13; the user: "adding actual simulated
// particle effects for snow in the players' viewports"). Every flake is one texel of two float textures, its place
// (xyz, and in w how many times it has come round again) and its speed (xyz). BWM/SnowSim moves them a step a frame,
// BWM/SnowFall draws them. What a flake is (its size, how fast it falls, how it flutters and tumbles) never changes and
// is worked out here from its number, the same in both.
//
// 2026-12-21 (the review of the snow in the air; the user: "the snow and fire effects can be made much more striking and
// believable"). Also here now, for everything that the wind blows:
//  - the air's own movement as Winter Walk hands it over (WeatherDriver: one wind for the flakes, the powder, the lumps
//    off the firs and the spindrift, and how far it has carried the air);
//  - BwmGust: fronts of faster, thicker air that come down the wind (the flakes are thicker in them, the eddies stronger,
//    a storm's haze paler: one field for all, so a front seen coming arrives);
//  - BwmSnakes: the wandering streams the spindrift runs in, over the ground and painted on it (BwmDriftSnow.hlsl);
//  - the roof grid (SnowRoof.cs): the height of the first solid thing under each 0.8 m of the flakes' box, so flakes land
//    on roofs and ground and the spindrift's grains run over them;
//  - a flake's kind follows the hour's weather: big soft clumps in the evening's heavy still fall, small bright crystals
//    in the midday clear spell.
// Include after URP's Core.hlsl.

uint BwmFlakeHashU(uint x)
{
    x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16;
    return x;
}
float BwmFlakeHash(uint id, uint salt) { return (BwmFlakeHashU(id * 0x9E3779B1u + salt * 0x85EBCA77u) & 0xffffffu) / 16777216.0; }

// ---- the air (Winter Walk's WeatherDriver, every frame; nothing of it is set in the editor) ----
float4 _BwmAirCarried;     // xz: how far the wind has carried the air since the game began (m)
float4 _BwmAirWind;        // xyz: the wind now, gusts and all (m/s); w: the blizzard (0..1)

// ---- the roof grid (Winter Walk's SnowRoof) ----
TEXTURE2D(_BwmRoofTex);    // 32 x 32 heights (m), addressed round and round by world cell; -10000 and below: not known
float4 _BwmRoof;           // x: a cell (m), y: cells a side less one, z: 1 when the grid is there
float4 _BwmRoofAt;         // xy: the middle of the window it holds (world x, z), z: how far from it the grid may be asked (m)

float BwmRoofAt(float2 xz)
{
    int2 t = int2(floor(xz / max(_BwmRoof.x, 0.01))) & (int)_BwmRoof.y;
    return LOAD_TEXTURE2D_LOD(_BwmRoofTex, t, 0).r;
}
bool BwmRoofKnows(float2 xz)
{
    float2 off = xz - _BwmRoofAt.xy;
    return _BwmRoof.z > 0.5 && max(abs(off.x), abs(off.y)) < _BwmRoofAt.z;
}
// The ground (or roof) under a place, between four cells of the grid; far below where it is not known
float BwmGroundAt(float2 xz)
{
    if (!BwmRoofKnows(xz)) return -10000.0;
    float2 g = xz / max(_BwmRoof.x, 0.01) - 0.5;
    int2 t = int2(floor(g));
    float2 f = g - floor(g);
    int m = (int)_BwmRoof.y;
    float a = LOAD_TEXTURE2D_LOD(_BwmRoofTex, t & m, 0).r, b = LOAD_TEXTURE2D_LOD(_BwmRoofTex, (t + int2(1, 0)) & m, 0).r;
    float c = LOAD_TEXTURE2D_LOD(_BwmRoofTex, (t + int2(0, 1)) & m, 0).r, d = LOAD_TEXTURE2D_LOD(_BwmRoofTex, (t + int2(1, 1)) & m, 0).r;
    return min(min(a, b), min(c, d)) < -5000.0 ? -10000.0 : lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

struct BwmFlake
{
    float size;          // its diameter (m)
    float fall;          // how fast it falls through still air (m/s)
    float tau;           // how long it takes to follow the air (s)
    float flutter;       // how far its fluttering carries it sideways (m/s)
    float flutterRate;   // radians a second
    float phase;         // radians
    float tumble;        // how fast it turns over (radians a second)
    float facet;         // 1: it has a face that flashes in the sun as it turns
};

// 'blizzard' 0..1: in a storm the snow is hard and falls faster (a little smaller: until 2026-12-21 at 0.55 of its size, which
// put less snow on the screen in a storm than in calm air).
// 'kind' -1..1, the hour's weather (WeatherDriver): above 0 the evening's heavy still fall, more of the flakes big soft clumps
// that come down slowly, swinging; below 0 the midday's thin fall of small crystals, more of them with a face that flashes.
BwmFlake BwmFlakeOf(uint id, float blizzard, float kind)
{
    BwmFlake f;
    float heavy = saturate(kind), fine = saturate(-kind);
    // most flakes are one to four millimetres; now and then a clump of several, to a centimetre
    float u = BwmFlakeHash(id, 1u), clump = pow(BwmFlakeHash(id, 2u), lerp(7.0, 2.6, heavy));
    f.size = (lerp(0.0011, 0.0040, u) + 0.0085 * clump) * lerp(1.0, 0.8, blizzard) * (1.0 - 0.3 * fine);
    // dendrites drift down at half a metre to a metre a second, clumps a little faster; storm grains faster still
    f.fall = (0.5 + 0.22 * (f.size / 0.003) + 0.3 * BwmFlakeHash(id, 3u)) * (1.0 - 0.3 * heavy) + 1.1 * blizzard;
    f.fall = min(f.fall, 2.6);
    f.tau = 0.04 + 0.09 * BwmFlakeHash(id, 4u);
    f.flutter = (0.05 + 0.32 * BwmFlakeHash(id, 5u)) * (0.6 + 0.4 * u + 2.0 * clump) * (1.0 - 0.6 * blizzard) * (1.0 + 0.35 * heavy);
    f.flutterRate = lerp(1.4, 5.5, BwmFlakeHash(id, 6u));
    f.phase = BwmFlakeHash(id, 7u) * 6.2831853;
    f.tumble = lerp(2.0, 11.0, BwmFlakeHash(id, 8u));
    f.facet = step(lerp(0.55, 0.25, fine), BwmFlakeHash(id, 9u));
    return f;
}

// How high over the ground a grain of spindrift runs: three centimetres to sixty, most within a hand of the snow
float BwmGrainHeight(uint id) { float h = BwmFlakeHash(id, 61u); return 0.03 + 0.57 * h * h * h; }

// The air's own swirl about a place: the curl of a field of crossing waves, so it moves the snow round and about without
// gathering it anywhere (a field with no curl in it piles flakes up in its hollows). Two sizes of eddy, 6 m and 2 m.
float3 BwmFlakeCurl(float3 p, float t, float3 ka, float3 kb, float3 kc, float wa, float wb, float wc)
{
    float ca = cos(dot(ka, p) + wa * t), cb = cos(dot(kb, p) + wb * t), cc = cos(dot(kc, p) + wc * t);
    // psi = (sin a, sin b, sin c): curl psi
    return float3(kc.y * cc - kb.z * cb, ka.z * ca - kc.x * cc, kb.x * cb - ka.y * ca);
}
float3 BwmFlakeTurbulence(float3 p, float t)
{
    float3 big = BwmFlakeCurl(p, t, float3(0.71, 0.53, -0.37), float3(-0.43, 0.81, 0.62), float3(0.58, -0.47, 0.88), 0.31, -0.27, 0.23);
    float3 small = BwmFlakeCurl(p, t, float3(2.3, -1.7, 1.9), float3(1.6, 2.4, -2.1), float3(-2.2, 1.5, 2.6), 0.9, 1.1, -0.8);
    return big * 0.85 + small * 0.25;      // (each wave's slope is its number: the small eddies are already quicker)
}
// The same eddies carried along by the wind (2026-12-21: fixed in the world, every flake that passed a place in a 14 m/s
// wind followed the same wavy line, standing streamlines like water round stones, where swirls should travel). Each
// wave's phase, its turning in time less how far the air has been carried along it, comes from Winter Walk, worked out in
// doubles and brought within one turn (the carried distance runs to tens of kilometres in a long session). The waves'
// numbers are the ones above: SnowFall.cs has the same six.
float3 BwmFlakeTurbulenceAt(float3 p, float3 phaseBig, float3 phaseSmall)
{
    float3 big = BwmFlakeCurl(p, 1.0, float3(0.71, 0.53, -0.37), float3(-0.43, 0.81, 0.62), float3(0.58, -0.47, 0.88), phaseBig.x, phaseBig.y, phaseBig.z);
    float3 small = BwmFlakeCurl(p, 1.0, float3(2.3, -1.7, 1.9), float3(1.6, 2.4, -2.1), float3(-2.2, 1.5, 2.6), phaseSmall.x, phaseSmall.y, phaseSmall.z);
    return big * 0.85 + small * 0.25;
}

// A value that wanders smoothly with place, 0..1 (whole numbers hashed: the same in Winter Walk's own copy, WeatherDriver)
float BwmAirNoise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    uint x = (uint)(int)i.x, y = (uint)(int)i.y;
    float a = BwmFlakeHash((x * 73856093u) ^ (y * 19349663u), 41u),        b = BwmFlakeHash(((x + 1u) * 73856093u) ^ (y * 19349663u), 41u);
    float c = BwmFlakeHash((x * 73856093u) ^ ((y + 1u) * 19349663u), 41u), d = BwmFlakeHash(((x + 1u) * 73856093u) ^ ((y + 1u) * 19349663u), 41u);
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

// How fast, and how thick with snow, the air is at a place against the mean (1): fronts that come down the wind.
// 'carried' is how far the wind has carried the air. The fronts lie across the PREVAILING wind (1, -1), a fixed frame: one
// that turned with the wind's veer would swing the whole field about the world's origin, 2 km away.
// (Not used as a wind that differs from place to place: a wind faster here than a little down the wind of here gathers the
// flakes into sheets. The flakes' box takes one gust, this field's value at the camera.)
float BwmGust(float2 xz, float2 carried, float gustiness)
{
    float2 q = xz - carried;
    float2 f = float2(dot(q, float2(0.7071, -0.7071)), dot(q, float2(0.7071, 0.7071)));      // along the wind, across it
    float n = BwmAirNoise(f / float2(38.0, 90.0)) * 0.65 + BwmAirNoise(f / float2(13.0, 31.0) + 7.3) * 0.35;
    return max(0.15, 1.0 + gustiness * (n - 0.5) * 2.4);
}

// Where the spindrift runs: long streams that wander from side to side, stretched ten to one down the prevailing wind and
// carried along it (a little slower than the air: they drag on the snow). 0 between them, 1 in one.
float BwmSnakes(float2 xz, float2 carried)
{
    float2 q = xz - carried * 0.8;
    float along = dot(q, float2(0.7071, -0.7071)), across = dot(q, float2(0.7071, 0.7071));
    across += 1.6 * sin(along * 0.21 + 1.7 * sin(along * 0.057));
    return smoothstep(0.52, 0.72, BwmAirNoise(float2(across / 0.9, along / 9.0)));
}
#endif
