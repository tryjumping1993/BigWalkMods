#ifndef BWM_TRAIL_INCLUDED
#define BWM_TRAIL_INCLUDED
// Tracks pressed into the snow by players: Winter Walk (SnowTrails) keeps the snow's height round the camera in this
// texture (steps of 2 mm, 128 = untouched) and sets these globals; without it _BwmTrail is 0. The window wraps round, so
// beyond its reach of the camera it holds another place's tracks: whatever reads it fades out by _BwmTrailParams.
TEXTURE2D(_BwmTrailTex); SAMPLER(sampler_BwmTrailTex);
float4 _BwmTrailParams;      // x: texture coordinates per metre; y, z: full strength within y metres of the eye, none beyond z; w: metres per texel
float _BwmTrail;

float BwmTrailHeight(float2 xz)      // metres: below 0 pressed down, above 0 heaped up
{
    return (SAMPLE_TEXTURE2D_LOD(_BwmTrailTex, sampler_BwmTrailTex, xz * _BwmTrailParams.x, 0).r * 255.0 - 128.0) * 0.002;      // (2 mm a step since the snow plan's stage 2: a track cut through fresh powder goes to 250 mm)
}

// How trodden the snow is about a point, 0..1: pressed down by a few centimetres or more here, and less the further off
// the nearest pressed snow is within 'radius' (nine taps at half of it and at all of it): what stands on the snow has its
// points further apart than a footprint is wide, and slopes down into a track instead of breaking off in a step
float BwmPressed(float2 xz) { return saturate(-BwmTrailHeight(xz) / 0.02); }      // (0.03 until 2026-12-13, when a walker's trough became a shallow swale: the prints in it are BwmPrints.hlsl)
float BwmTrodden(float2 xz, float radius)
{
    if (_BwmTrail < 0.5) return 0.0;
    float fade = 1.0 - smoothstep(_BwmTrailParams.y, _BwmTrailParams.z, length(xz - _WorldSpaceCameraPos.xz));
    if (fade <= 0.0) return 0.0;
    float t = BwmPressed(xz);
    float h = radius * 0.5, d = radius * 0.7071;
    float nearer = max(max(max(BwmPressed(xz + float2(h, 0)), BwmPressed(xz - float2(h, 0))), max(BwmPressed(xz + float2(0, h)), BwmPressed(xz - float2(0, h)))),
                       max(max(BwmPressed(xz + float2(d, d) * 0.5), BwmPressed(xz - float2(d, d) * 0.5)), max(BwmPressed(xz + float2(d, -d) * 0.5), BwmPressed(xz - float2(d, -d) * 0.5))));
    float further = max(max(BwmPressed(xz + float2(radius, 0)), BwmPressed(xz - float2(radius, 0))), max(BwmPressed(xz + float2(0, radius)), BwmPressed(xz - float2(0, radius))));
    return max(t, max(nearer * 0.8, further * 0.45)) * fade;
}
// How trodden, as a smooth slope across a track's edge (a blur of nine taps out to 'radius'): what is cut away along a
// track is cut along this, so its edge wanders instead of following the texels in steps
float BwmTrodSoft(float2 xz, float radius)
{
    if (_BwmTrail < 0.5) return 0.0;
    float fade = 1.0 - smoothstep(_BwmTrailParams.y, _BwmTrailParams.z, length(xz - _WorldSpaceCameraPos.xz));
    if (fade <= 0.0) return 0.0;
    float h = radius * 0.5, d = radius * 0.7071;
    float sum = BwmPressed(xz) * 0.24
        + (BwmPressed(xz + float2(h, 0)) + BwmPressed(xz - float2(h, 0)) + BwmPressed(xz + float2(0, h)) + BwmPressed(xz - float2(0, h))) * 0.11
        + (BwmPressed(xz + float2(d, d)) + BwmPressed(xz - float2(d, d)) + BwmPressed(xz + float2(d, -d)) + BwmPressed(xz - float2(d, -d))) * 0.08;
    return sum * fade;
}
// The same at one point only (what stands on one root: a tussock, a stick)
float BwmTroddenPoint(float2 xz)
{
    if (_BwmTrail < 0.5) return 0.0;
    float fade = 1.0 - smoothstep(_BwmTrailParams.y, _BwmTrailParams.z, length(xz - _WorldSpaceCameraPos.xz));
    return fade > 0.0 ? BwmPressed(xz) * fade : 0.0;
}
#endif
