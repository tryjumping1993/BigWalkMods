// The sun's shadow for our shaders, right at every one of the game's quality settings.
//
// Why not URP's shadow keywords: a pack carries only the shader variants our build's pipeline asset keeps (4 cascades,
// soft shadows at one quality), while the game switches between no sun shadows (Very Low, Low), soft Low, and soft
// High. Missing a variant, the game ran the nearest one it had, which took everything outside the shadow map (all of
// it on Low, everything past 50-100 m above) as in shade: the snow was blue except for a sunlit, cream circle round
// the player at Medium and up, which read as seeing through the snow (2026-11-21).
//
// So these shaders always compile URP's cascaded path, which reads any of the game's settings correctly, and Winter
// Walk says whether the quality level in use draws sun shadows at all (_BwmSunShadows: 1 yes, 0 no; unset, as in the
// editor, is no). Past the shadow map URP's own cascade code gives full sun, and the shadow fades out towards the
// shadow distance.
//
// 2026-12-21, two changes (the review of the snow's look):
//  - The shadow's edge is soft, by the same filter the game's own surfaces get at the level in use: a #define in
//    BwmSunShadowKeywords.hlsl (no keyword, no variant) lets URP choose its filter at run time. The sun is assembled
//    here from URP's own pieces (as its MainLightShadow does) so that Winter Walk can ask for the plain tap again while
//    the game runs (_BwmSunTune.x under -0.5: SnowLook.SoftShadows false), to compare.
//  - The mountain's shadow at any distance (BwmFarShadow, below). The real shadow map ends 50 to 100 m from the camera;
//    beyond it nothing of ours was shaded at all, so with a low sun behind the mountain the lowland was blue near the
//    camera and sunlit beyond, the two meeting in a ring. Winter Walk (FarShadow.cs) works out once, from the island's
//    own heights, how high the land stands on 32 bearings from every 8 m point, and a surface here asks whether the sun
//    clears it. Off (all in sun) until Winter Walk hands the map over, off the island, and when SnowLook.FarShadow is 0.
//
// In a lit pass: #include "BwmSunShadowKeywords.hlsl" before URP's Lighting.hlsl, and this file after it.
#ifndef BWM_SUN_SHADOW_INCLUDED
#define BWM_SUN_SHADOW_INCLUDED
float _BwmSunShadows;
float4 _BwmSunTune;            // x: under -0.5, the plain one-tap shadow (a live switch; unset: filtered as the game's)

// The land's horizon on 32 bearings (Winter Walk's FarShadow.cs): one texture of 8 by 4 tiles, each the island's climate
// map (8 m a point); tile k holds, for every point, in r the highest tangent of the land seen from it looking along
// bearing (k + 0.5) / 32 of a turn (0 is +x, a quarter turn +z), from 48 m out to 2.6 km, and in g the land's own height
TEXTURE2D(_BwmHorizonTex); SAMPLER(sampler_BwmHorizonTex);
float4 _BwmHorizon;            // x: strength 0..1 (0: none, or not set); y: the tangent a full r stands for; z: half the shadow edge's width, as a tangent; w: the metres a full g stands for (0: no heights)
float4 _BwmHorizonParams;      // over one tile: u = x * p.x + p.y, v = z * p.z + p.w (as _BwmCoverParams)
float4 _BwmHorizonEdge;        // x, y: half a point of a tile, in the tile's own 0..1 (a look-up keeps that far inside its tile)

float2 BwmHorizonOn(float2 uv, float k)      // tile k (0..31)
{
    float row = floor(k * 0.125 + 0.001), column = k - row * 8.0;
    float2 at = (float2(column, row) + uv) * float2(0.125, 0.25);
    return SAMPLE_TEXTURE2D_LOD(_BwmHorizonTex, sampler_BwmHorizonTex, at, 0).rg;
}

// How much of the sun reaches a point past the land between it and the sun: 1 in the open, 0 behind the mountain
float BwmFarShadow(float3 positionWS, float3 toSun)
{
    if (_BwmHorizon.x <= 0.0) return 1.0;
    float2 uv = float2(positionWS.x * _BwmHorizonParams.x + _BwmHorizonParams.y, positionWS.z * _BwmHorizonParams.z + _BwmHorizonParams.w);
    if (uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0) return 1.0;      // off the island's map
    float inside = saturate(min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y)) * 40.0);      // (fading out over the map's last 40 m: no line across the bridge)
    uv = clamp(uv, _BwmHorizonEdge.xy, 1.0 - _BwmHorizonEdge.xy);
    float flat2 = dot(toSun.xz, toSun.xz);
    if (flat2 < 1e-6) return 1.0;                                              // the sun straight overhead
    float turn = atan2(toSun.z, toSun.x) * (1.0 / 6.2831853);
    float f = frac(turn) * 32.0 - 0.5;
    float k0 = floor(f), blend = f - k0;
    if (k0 < 0.0) k0 = 31.0;
    float k1 = k0 > 30.5 ? 0.0 : k0 + 1.0;
    float2 land = lerp(BwmHorizonOn(uv, k0), BwmHorizonOn(uv, k1), blend);
    // what stands over the land (a fir's top, a gondola cabin, the ice island 600 m up) sees the horizon lower than the
    // ground under it does: by its height over the land's distance, which is not kept, so taken as 400 m
    float above = _BwmHorizon.w > 0.0 ? max(positionWS.y - land.g * _BwmHorizon.w - 2.0, 0.0) : 0.0;
    float horizon = land.r * _BwmHorizon.y - above * (1.0 / 400.0);
    float lit = smoothstep(horizon - _BwmHorizon.z, horizon + _BwmHorizon.z, toSun.y * rsqrt(flat2));
    // (none of it for a light under the level horizon, and fading in over its first three degrees above: what the game's
    // own surfaces make of such a light is left as it is, and nothing pops as the light crosses the horizon)
    return lerp(1.0, lit, saturate(_BwmHorizon.x) * saturate(toSun.y * 20.0) * inside);
}

// The sun at a point, with its shadow there (1 in full sun)
Light BwmSun(float3 positionWS)
{
    Light sun = GetMainLight();      // direction and colour
    half4 shadowParams = GetMainLightShadowParams();
    ShadowSamplingData sampling = GetMainLightShadowSamplingData();
    if (_BwmSunTune.x < -0.5) { shadowParams.y = half(0.0); sampling.softShadowQuality = half(0.0); }
    half nearShadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(positionWS), shadowParams, sampling);
    nearShadow = lerp(nearShadow, half(1.0), GetMainLightShadowFade(positionWS));      // fading out towards the shadow distance
    sun.shadowAttenuation = lerp(1.0, nearShadow, saturate(_BwmSunShadows)) * BwmFarShadow(positionWS, sun.direction);
    return sun;
}
#endif
