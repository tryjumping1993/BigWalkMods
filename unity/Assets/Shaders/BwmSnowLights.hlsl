// The snow's glints under the island's own lights (2026-12-21). Include after BwmSnowCommon.hlsl, BwmLamps.hlsl and
// BwmGlow.hlsl.
//
// By day the sun fires the snow's flakes (BwmSnowCommon.hlsl: BwmGlintAt, BwmGlintLit). At night, on a Christmas
// island, the lamps should: a red bulb on its stake gets red points in its pool and a sparkling line towards the
// viewer, a lantern a warm one, and a shell bursting overhead sets the whole field glittering in its colour for a
// second. This file reads the lights Winter Walk hands our shaders as globals (IsleLamps.cs: eight lamps and the
// fireworks' two flares, BwmLamps.hlsl; IsleGlow.cs: 24 bulbs and stretches of string, BwmGlow.hlsl) and adds up what
// each makes of a point's flakes. Nothing constant: every glint is a real light's colour as it arrives, times a facet,
// so midnight away from the lamps stays black.
//
// A light's glints are held to BwmLampGlintMost times that light as it arrives: the night's auto-exposure shows
// whatever light there is, and a point of ten times a bulb's pool would be a bloom star at every bulb.
#ifndef BWM_SNOW_LIGHTS_INCLUDED
#define BWM_SNOW_LIGHTS_INCLUDED

#define BwmLampGlintMost 3.0

float3 BwmLampGlint(float4 at, float4 colour, float3 positionWS, float3 n, float3 v, BwmGlint g)
{
    float3 to = at.xyz - positionWS;
    float d2 = dot(to, to), fade = d2 * at.w, window = saturate(1.0 - fade * fade);      // (as BwmOneLamp)
    float3 dir = to * rsqrt(max(d2, 1e-4));
    float3 arrives = colour.rgb * (window * window / max(d2, 0.5));
    return arrives * saturate(dot(n, dir) * 4.0) * min(BwmGlintLit(g, v, dir), BwmLampGlintMost);
}

float3 BwmFlareGlint(float4 at, float4 colour, float3 positionWS, float3 n, float3 v, BwmGlint g)
{
    float3 to = at.xyz - positionWS;
    float d2 = dot(to, to);
    float3 dir = to * rsqrt(max(d2, 1.0));
    float3 arrives = colour.rgb * (10000.0 / (d2 + 2500.0));                             // (as BwmOneFlare)
    return arrives * saturate(dot(n, dir) * 4.0) * min(BwmGlintLit(g, v, dir), BwmLampGlintMost);
}

// The glints the island's lamps, the fireworks' flares and the Christmas lights make of a point's flakes: add it to
// the colour (it is light, not times the snow's albedo)
float3 BwmSnowLampGlints(float3 positionWS, float3 n, float3 v, BwmGlint g)
{
    float3 sum = float3(0, 0, 0);
    if (g.k.x + g.k.y > 0.0)      // (a point with flakes: within the glints' reach, on snow)
    {
        if (_BwmLampCount > 0.5) sum += BwmLampGlint(_BwmLampPos0, _BwmLampCol0, positionWS, n, v, g);
        if (_BwmLampCount > 1.5) sum += BwmLampGlint(_BwmLampPos1, _BwmLampCol1, positionWS, n, v, g);
        if (_BwmLampCount > 2.5) sum += BwmLampGlint(_BwmLampPos2, _BwmLampCol2, positionWS, n, v, g);
        if (_BwmLampCount > 3.5) sum += BwmLampGlint(_BwmLampPos3, _BwmLampCol3, positionWS, n, v, g);
        if (_BwmLampCount > 4.5) sum += BwmLampGlint(_BwmLampPos4, _BwmLampCol4, positionWS, n, v, g);
        if (_BwmLampCount > 5.5) sum += BwmLampGlint(_BwmLampPos5, _BwmLampCol5, positionWS, n, v, g);
        if (_BwmLampCount > 6.5) sum += BwmLampGlint(_BwmLampPos6, _BwmLampCol6, positionWS, n, v, g);
        if (_BwmLampCount > 7.5) sum += BwmLampGlint(_BwmLampPos7, _BwmLampCol7, positionWS, n, v, g);
        if (_BwmFlareAtA.w > 0.5) sum += BwmFlareGlint(_BwmFlareAtA, _BwmFlareColA, positionWS, n, v, g);
        if (_BwmFlareAtB.w > 0.5) sum += BwmFlareGlint(_BwmFlareAtB, _BwmFlareColB, positionWS, n, v, g);
        int count = (int)min(_BwmGlowCount + 0.5, (float)BWM_GLOW_MOST);
        for (int k = 0; k < count; k++)
        {
            float4 a = _BwmGlowA[k], ab = _BwmGlowB[k], c = _BwmGlowC[k];
            float3 to = a.xyz + ab.xyz * saturate(dot(positionWS - a.xyz, ab.xyz) * ab.w) - positionWS;      // to the bulb, or to the nearest point of the stretch
            float d2 = dot(to, to);
            float fade = d2 * a.w;
            if (fade < 1.0)                                                                                   // (as BwmGlowLight)
            {
                float window = 1.0 - fade * fade;
                float3 dir = to * rsqrt(max(d2, 1e-4));
                d2 = max(d2, 0.3);
                float3 arrives = c.rgb * (window * window * rsqrt(d2 * (d2 + c.a)));
                sum += arrives * saturate(dot(n, dir) * 4.0) * min(BwmGlintLit(g, v, dir), BwmLampGlintMost);
            }
        }
    }
    return sum * BwmTune(_BwmSnowTune2.x);
}

// What one of a surface's own lights (a torch, a room's lamp: the LIGHT_LOOP's) makes of the flakes: 'arrives' its
// colour times its attenuations, 'toLight' unit
float3 BwmSnowLightGlints(float3 arrives, float3 toLight, float3 n, float3 v, BwmGlint g)
{
    return arrives * (saturate(dot(n, toLight) * 4.0) * BwmTune(_BwmSnowTune2.x)) * min(BwmGlintLit(g, v, toLight), BwmLampGlintMost);
}

// The fireworks' flares alone (BwmLampLight adds them to the lamps'): for a surface that has to tell the lamps' own
// light from them (the ground, which hands a far lamp over to its baked pool)
float3 BwmFlareLight(float3 positionWS, float3 n, float wrap)
{
    float3 sum = float3(0, 0, 0);
    if (_BwmFlareAtA.w > 0.5) sum += BwmOneFlare(_BwmFlareAtA, _BwmFlareColA, positionWS, n, wrap);
    if (_BwmFlareAtB.w > 0.5) sum += BwmOneFlare(_BwmFlareAtB, _BwmFlareColB, positionWS, n, wrap);
    return sum;
}

#endif
