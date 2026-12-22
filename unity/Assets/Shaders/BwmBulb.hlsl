// What every small lamp of ours shares: how a bulb of a light set behaves in time, and what the air does to its light.
// Made for this edition, 2026-12-21 (the final review of the lights: "A bulb is a flat coloured disc", "No bulb is ever
// steady": until then both kinds of bulb, the staked ones of BWM/TinyLight and the strings' of BWM/FairyLight, breathed on
// two sines each, 35 to 45 % deep, which read as a shimmer over the whole island, the same on every string).
//
// A real set is steady, with a few twinkle bulbs that go out sharply now and then, or runs a programme: a swell that runs
// along the string, odd and even bulbs by turns. BwmBulbLevel is that. Include after URP's Core.hlsl.
//
// Two globals, both Winter Walk's (IsleGlow.cs), both read as "never set" while their w is 0, so a pack loaded without the
// plugin, or before it has run, and the editor's previews draw with the defaults:
//   _BwmBulbs  x how far a twinkle bulb goes out (1), y how deep the programmes run (1), z the white heart's gain (1)
//   _BwmHaze   x how much the air scatters a lamp's light (0 clear .. 1 a blizzard), y how fast a lamp's own beam is lost
//              in it (1 / metres), z the gain of a lamp's glow in the air (1)
//   _BwmGlass  x the share of their light the cabins' windows keep by day, y the gain of a lantern's flame, z the gain of
//              a star's rays
#ifndef BWM_BULB_INCLUDED
#define BWM_BULB_INCLUDED

float4 _BwmBulbs;
float4 _BwmHaze;
float4 _BwmGlass;

float BwmBulbHash(float n) { return frac(sin(n * 127.1 + 311.7) * 43758.5453); }
float3 BwmBulbTune() { return _BwmBulbs.w > 0.5 ? _BwmBulbs.xyz : float3(1.0, 1.0, 1.0); }
float BwmHaze() { return _BwmHaze.w > 0.5 ? saturate(_BwmHaze.x) : 0.0; }
float BwmAirGlow() { return _BwmHaze.w > 0.5 ? _BwmHaze.z : 1.0; }
float BwmWindowDay() { return _BwmGlass.w > 0.5 ? saturate(_BwmGlass.x) : 0.35; }
float BwmFlameGain() { return _BwmGlass.w > 0.5 ? _BwmGlass.y : 1.0; }
float BwmRayGain() { return _BwmGlass.w > 0.5 ? _BwmGlass.z : 1.0; }

// How bright a bulb of a set is now (about 1). 'phase' is its own number 0..1; 'code' is its place along its string (a whole
// number) plus its string's programme over four: 0 steady with twinkle bulbs, 1 a swell that runs along the string towards
// its end, 2 odd and even by turns, 3 a flame behind glass. 'depth' is how far a twinkle bulb goes out (1: nearly dark; a
// bulb that stands in a pool of its own light, a staked one, wants less, or the pool stays lit round a dark bulb).
float BwmBulbLevel(float phase, float code, float depth)
{
    float3 tune = BwmBulbTune();
    float index = floor(code + 0.01);
    float programme = floor(frac(code + 0.01) * 4.0 + 0.5);
    float t = _Time.y;
    // a flame: quick and shallow
    float flame = 1.0 + 0.07 * (0.5 * sin(t * 9.7 + phase * 17.0) + 0.3 * sin(t * 23.1 + phase * 5.0) + 0.2 * sin(t * 3.3 + phase * 29.0));
    // a set: steady, but for the mains
    float level = 1.0 - 0.04 * sin(t * 2.1 + phase * 40.0);
    // one bulb in six is a twinkle bulb: out for a third of a second now and then, sharply, each on its own beat
    float beat = t * (0.7 + 0.9 * frac(phase * 3.7)) + phase * 53.0;
    float f = frac(beat);
    float out_ = step(0.6, BwmBulbHash(floor(beat) + phase * 91.0)) * step(frac(phase * 6.13), 0.17);
    level *= 1.0 - 0.9 * saturate(tune.x * depth) * out_ * smoothstep(0.0, 0.06, f) * (1.0 - smoothstep(0.38, 0.5, f));
    // 1: a swell eighteen bulbs long that runs four bulbs a second towards the string's end
    float w = 0.5 + 0.5 * sin(index * 0.35 - t * 1.4);
    float chase = 1.0 + tune.y * (0.5 * w * w - 0.18);
    // 2: odd and even bulbs by turns, a slow cross-fade
    float mine = fmod(index, 2.0) < 0.5 ? 1.0 : -1.0;
    float turns = lerp(1.0, 0.22 + 0.78 * smoothstep(-0.3, 0.3, sin(t * 0.8) * mine), saturate(tune.y));
    if (programme > 0.5 && programme < 1.5) level *= chase;
    if (programme > 1.5 && programme < 2.5) level *= turns;
    return programme > 2.5 ? flame : level;
}

// What is left of a light's own beam at the eye, 'dist' metres off: as 'dims over reach' in clear air, less in mist, little
// in a blizzard (until 2026-12-21 the transparent lights were as crisp at 800 m in a blizzard as in clear air, while the
// game's fog took the opaque ones beside them)
float BwmBulbAir(float dist, float reach)
{
    float k = max(1.0 / max(reach, 1.0), _BwmHaze.w > 0.5 ? _BwmHaze.y : 0.0);
    return exp(-dist * k);
}

// How many pixels a metre covers on the screen, 'dist' metres from the eye (the same at any resolution and any field of
// view: through the binoculars' 12 degrees a size given in radians was eight times too large)
float BwmPixelsPerMetre(float dist)
{
    return _ScreenParams.y * abs(UNITY_MATRIX_P._m11) * 0.5 / max(dist, 0.01);
}
#endif
