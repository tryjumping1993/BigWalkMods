#ifndef BWM_FLAKES_INCLUDED
#define BWM_FLAKES_INCLUDED
// Falling snow simulated on the graphics card (Winter Walk's SnowFall, 2026-12-13; the user: "adding actual simulated
// particle effects for snow in the players' viewports"). Every flake is one texel of two float textures, its place
// (xyz, and in w how many times it has come round again) and its speed (xyz). BWM/SnowSim moves them a step a frame,
// BWM/SnowFall draws them. What a flake is (its size, how fast it falls, how it flutters and tumbles) never changes and
// is worked out here from its number, the same in both.

uint BwmFlakeHashU(uint x)
{
    x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16;
    return x;
}
float BwmFlakeHash(uint id, uint salt) { return (BwmFlakeHashU(id * 0x9E3779B1u + salt * 0x85EBCA77u) & 0xffffffu) / 16777216.0; }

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

// 'blizzard' 0..1: in a storm the snow is small and hard and falls faster
BwmFlake BwmFlakeOf(uint id, float blizzard)
{
    BwmFlake f;
    // most flakes are one to four millimetres; now and then a clump of several, to a centimetre
    float u = BwmFlakeHash(id, 1u), clump = pow(BwmFlakeHash(id, 2u), 7.0);
    f.size = (lerp(0.0011, 0.0040, u) + 0.0085 * clump) * lerp(1.0, 0.55, blizzard);
    // dendrites drift down at half a metre to a metre a second, clumps a little faster; storm grains faster still
    f.fall = 0.5 + 0.22 * (f.size / 0.003) + 0.3 * BwmFlakeHash(id, 3u) + 1.1 * blizzard;
    f.fall = min(f.fall, 2.6);
    f.tau = 0.04 + 0.09 * BwmFlakeHash(id, 4u);
    f.flutter = (0.05 + 0.32 * BwmFlakeHash(id, 5u)) * (0.6 + 0.4 * u + 2.0 * clump) * (1.0 - 0.6 * blizzard);
    f.flutterRate = lerp(1.4, 5.5, BwmFlakeHash(id, 6u));
    f.phase = BwmFlakeHash(id, 7u) * 6.2831853;
    f.tumble = lerp(2.0, 11.0, BwmFlakeHash(id, 8u));
    f.facet = step(0.55, BwmFlakeHash(id, 9u));
    return f;
}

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
#endif
