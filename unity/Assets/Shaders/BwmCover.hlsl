#ifndef BWM_COVER_INCLUDED
#define BWM_COVER_INCLUDED
// The snowpack as it is now (docs/winter-isle-snow-plan.md, stage 4). Winter Walk's SnowClimate draws its bands over the
// island's 8 m climate map into a small texture every two seconds: r the cover (0 to 1020 mm), g the fresh snow in it
// (the same), b how wet the ground is (melting lately where the snow is thin). Without Winter Walk (the editor, or a
// pack loaded without the island) _BwmCover is 0 and everything is the authored winter.
// (Sixteen bits a channel since 2026-12-21, 0.016 mm a step: at eight bits a step was 4 mm and a band has one value,
// so in a thaw the heath's edge jumped every half minute over every point of the band together.)
TEXTURE2D(_BwmCoverTex); SAMPLER(sampler_BwmCoverTex);
float4 _BwmCoverParams;      // u = x * params.x + params.y, v = z * params.z + params.w
float _BwmCover;

float BwmCoverHash(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}
float BwmCoverNoise(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(
        lerp(lerp(BwmCoverHash(i), BwmCoverHash(i + float3(1, 0, 0)), f.x), lerp(BwmCoverHash(i + float3(0, 1, 0)), BwmCoverHash(i + float3(1, 1, 0)), f.x), f.y),
        lerp(lerp(BwmCoverHash(i + float3(0, 0, 1)), BwmCoverHash(i + float3(1, 0, 1)), f.x), lerp(BwmCoverHash(i + float3(0, 1, 1)), BwmCoverHash(i + float3(1, 1, 1)), f.x), f.y),
        f.z);
}

// The cover and the fresh snow in millimetres, and the wetness (0..1)
float3 BwmCoverAt(float3 positionWS)
{
    if (_BwmCover < 0.5) return float3(300.0, 0.0, 0.0);
    float2 uv = float2(positionWS.x * _BwmCoverParams.x + _BwmCoverParams.y, positionWS.z * _BwmCoverParams.z + _BwmCoverParams.w);
    float3 c = SAMPLE_TEXTURE2D_LOD(_BwmCoverTex, sampler_BwmCoverTex, uv, 0).rgb;
    return float3(c.r * 1020.0, c.g * 1020.0, c.b);
}

// The snow on things, as the weather leaves it (SnowClimate draws this beside the cover, every two seconds):
//   r: surface snow, the load of the firs' crowns where the point lies (snowfall loads it, the sun takes it off within
//      minutes): what roofs, posts, rocks and bushes hold, as the firs do;
//   g: the drifts' state / 1.5: 1 as authored, 0 melted away, up to 1.5 after storms (lee slopes most);
//   b: how wet the snow is: melting now, at any depth (the cover's b is wet ground, where the snow is thin).
//   a: how new the snow's surface is (2026-12-21): 0 the settled winter, 1 just after a snowfall, settling again over
//      some twenty minutes of weather whatever the sun does (the ground draws powder from it: soft, white, glittering).
//      Steps of 1 / 254; a full 255 is a plugin from before it, and reads as 0.
// Without Winter Walk _BwmCover2 is 0: (1, 1, 0, 0), the authored winter.
TEXTURE2D(_BwmCover2Tex); SAMPLER(sampler_BwmCover2Tex);
float _BwmCover2;
float4 BwmCover2All(float3 positionWS)
{
    if (_BwmCover2 < 0.5) return float4(1.0, 1.0, 0.0, 0.0);
    float2 uv = float2(positionWS.x * _BwmCoverParams.x + _BwmCoverParams.y, positionWS.z * _BwmCoverParams.z + _BwmCoverParams.w);
    float4 c = SAMPLE_TEXTURE2D_LOD(_BwmCover2Tex, sampler_BwmCover2Tex, uv, 0);
    return float4(c.r, c.g * 1.5, c.b, c.a > 0.998 ? 0.0 : c.a * (255.0 / 254.0));
}
float3 BwmCover2At(float3 positionWS) { return BwmCover2All(positionWS).xyz; }

// How old the snow's surface is, 0..1, from the surface snow (BwmCover2At(...).x): fresh at the authored winter (0.92)
// and after any snowfall, old within minutes of sunshine, as the firs unload. The pack under it takes hours to go; its
// surface goes from wind-carved powder to wet, cupped, greyer corn snow in that time (BWM/Snow, BWM/Snowy).
float BwmSnowAge(float surface) { return saturate((0.85 - surface) / 0.6); }

// A surface's snow broken up as it goes: 'keep' 1 all of it, 0 none, between in small ragged patches (fine and
// hard-edged near, where the grain is over a pixel; just thinner far off). The same rule as the firs' (BWM/Fir).
float BwmSnowBreakup(float3 positionWS, float viewDistance, float keep)
{
    if (keep >= 0.999) return 1.0;
    float grain = saturate(1.6 - viewDistance / 45.0);
    float3 p = positionWS;
    float breakup = BwmCoverNoise(p * 4.0) * 0.3 + lerp(0.5, BwmCoverNoise(p * 13.0), grain) * 0.4 + lerp(0.5, BwmCoverNoise(p * 31.0), grain) * 0.3;
    breakup = saturate((breakup - 0.5) * 2.1 + 0.5);
    float edge = lerp(0.22, 0.12, grain);      // (0.05 until 2026-11-30: near, every patch had a cut-out edge)
    return smoothstep(-edge, edge, breakup - (1.0 - keep) * (1.0 + 2.0 * edge) + edge);
}

// How much of a tree's or a rock's authored snow the pack still holds: all of it down to 30 mm of cover, none on bare
// ground; fresh snow loads it again
float BwmCoverSnow(float3 positionWS)
{
    float3 c = BwmCoverAt(positionWS);
    return saturate(smoothstep(2.0, 30.0, c.x) + smoothstep(0.0, 25.0, c.y));
}
#endif
