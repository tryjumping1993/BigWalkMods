#ifndef BWM_COVER_INCLUDED
#define BWM_COVER_INCLUDED
// The snowpack as it is now (docs/winter-isle-snow-plan.md, stage 4). Winter Walk's SnowClimate draws its bands over the
// island's 8 m climate map into a small texture every two seconds: r the cover (4 mm a step: 0 to 1020 mm), g the fresh
// snow in it (the same), b how wet the ground is (melting lately where the snow is thin). Without Winter Walk (the
// editor, or a pack loaded without the island) _BwmCover is 0 and everything is the authored winter.
TEXTURE2D(_BwmCoverTex); SAMPLER(sampler_BwmCoverTex);
float4 _BwmCoverParams;      // u = x * params.x + params.y, v = z * params.z + params.w
float _BwmCover;

// The cover and the fresh snow in millimetres, and the wetness (0..1)
float3 BwmCoverAt(float3 positionWS)
{
    if (_BwmCover < 0.5) return float3(300.0, 0.0, 0.0);
    float2 uv = float2(positionWS.x * _BwmCoverParams.x + _BwmCoverParams.y, positionWS.z * _BwmCoverParams.z + _BwmCoverParams.w);
    float3 c = SAMPLE_TEXTURE2D_LOD(_BwmCoverTex, sampler_BwmCoverTex, uv, 0).rgb;
    return float3(c.r * 1020.0, c.g * 1020.0, c.b);
}

// How much of a tree's or a rock's authored snow the pack still holds: all of it down to 30 mm of cover, none on bare
// ground; fresh snow loads it again
float BwmCoverSnow(float3 positionWS)
{
    float3 c = BwmCoverAt(positionWS);
    return saturate(smoothstep(2.0, 30.0, c.x) + smoothstep(0.0, 25.0, c.y));
}
#endif
