// What ice mirrors of the Winter Isle's lights at night (2026-12-21): the island's lamps, the Christmas lights and the
// fireworks as highlights on a glossy surface. Include after BwmLamps.hlsl and BwmGlow.hlsl, whose globals it reads
// (it adds none of its own). Those two give the lights' diffuse light only; nothing of ours mirrored a lamp before, and a
// lantern beside the frozen lake left no streak on it.
//
// Each lamp is a highlight about the half vector (Blinn-Phong, normalised), so on level ice seen at a shallow angle it
// draws out into a streak towards the eye, as lamps do on wet roads; a stretch of Christmas lights mirrors from the point
// of the stretch nearest the mirrored ray, so a string shows as a row of streaks, not one blob at its middle. A lamp is
// seen mirrored three times as far as it lights anything (its range's window, widened). No shadows, as the lights have none.
#ifndef BWM_ICE_SHINE_INCLUDED
#define BWM_ICE_SHINE_INCLUDED

float3 BwmIceOneShine(float4 at, float4 colour, float3 positionWS, float3 n, float3 v, float power)
{
    float3 to = at.xyz - positionWS;
    float d2 = dot(to, to);
    float fade = d2 * at.w * 0.111;                           // (distance / three ranges) squared
    if (fade >= 1.0) return float3(0.0, 0.0, 0.0);
    float window = 1.0 - fade * fade;
    float3 l = to * rsqrt(max(d2, 1e-4));
    float nh = saturate(dot(n, normalize(l + v + 1e-5)));
    // (nothing counts as nearer than a metre: a lamp is a glass, not a point; and none from behind the surface)
    return colour.rgb * (window * window * pow(nh, power) * saturate(dot(n, l) * 8.0) / max(d2, 1.0));
}

// a shell is tens of metres across: a broad glow in the ice under it, whatever 'power' the lamps have
float3 BwmIceOneFlare(float4 at, float4 colour, float3 positionWS, float3 n, float3 v)
{
    float3 to = at.xyz - positionWS;
    float d2 = dot(to, to);
    float3 l = to * rsqrt(max(d2, 1.0));
    return colour.rgb * (pow(saturate(dot(n, normalize(l + v + 1e-5))), 160.0) * 6.7 * 10000.0 / (d2 + 2500.0));
}

// The lamps, the Christmas lights and the fireworks mirrored in something glossy at positionWS facing n, seen along v
// (from the surface to the eye). 'power': the highlight's tightness (640: ice)
float3 BwmIceShine(float3 positionWS, float3 n, float3 v, float power)
{
    float3 sum = float3(0.0, 0.0, 0.0);
    if (_BwmLampCount > 0.5) sum += BwmIceOneShine(_BwmLampPos0, _BwmLampCol0, positionWS, n, v, power);
    if (_BwmLampCount > 1.5) sum += BwmIceOneShine(_BwmLampPos1, _BwmLampCol1, positionWS, n, v, power);
    if (_BwmLampCount > 2.5) sum += BwmIceOneShine(_BwmLampPos2, _BwmLampCol2, positionWS, n, v, power);
    if (_BwmLampCount > 3.5) sum += BwmIceOneShine(_BwmLampPos3, _BwmLampCol3, positionWS, n, v, power);
    if (_BwmLampCount > 4.5) sum += BwmIceOneShine(_BwmLampPos4, _BwmLampCol4, positionWS, n, v, power);
    if (_BwmLampCount > 5.5) sum += BwmIceOneShine(_BwmLampPos5, _BwmLampCol5, positionWS, n, v, power);
    if (_BwmLampCount > 6.5) sum += BwmIceOneShine(_BwmLampPos6, _BwmLampCol6, positionWS, n, v, power);
    if (_BwmLampCount > 7.5) sum += BwmIceOneShine(_BwmLampPos7, _BwmLampCol7, positionWS, n, v, power);

    // the Christmas lights: of each stretch, the point nearest the mirrored ray (a bulb is a stretch of no length)
    float3 r = reflect(-v, n);
    int count = (int)min(_BwmGlowCount + 0.5, (float)BWM_GLOW_MOST);
    for (int k = 0; k < count; k++)
    {
        float4 a = _BwmGlowA[k], ab = _BwmGlowB[k], c = _BwmGlowC[k];
        float3 w0 = a.xyz - positionWS;
        float aa = dot(ab.xyz, ab.xyz), ar = dot(ab.xyz, r), aw = dot(ab.xyz, w0), rw = dot(r, w0);
        float s = aa > 1e-6 ? saturate((ar * rw - aw) / max(aa - ar * ar, 1e-5)) : 0.0;
        float3 to = w0 + ab.xyz * s;
        float d2 = dot(to, to);
        float fade = d2 * a.w * 0.111;
        if (fade < 1.0)
        {
            float window = 1.0 - fade * fade;
            float3 l = to * rsqrt(max(d2, 1e-4));
            float nh = saturate(dot(n, normalize(l + v + 1e-5)));
            sum += c.rgb * (window * window * pow(nh, power) * saturate(dot(n, l) * 8.0) / max(d2, 1.0));
        }
    }
    sum *= (power + 8.0) * 0.0398;                            // Blinn-Phong's own factor: (power + 8) / (8 pi)

    if (_BwmFlareAtA.w > 0.5) sum += BwmIceOneFlare(_BwmFlareAtA, _BwmFlareColA, positionWS, n, v);
    if (_BwmFlareAtB.w > 0.5) sum += BwmIceOneFlare(_BwmFlareAtB, _BwmFlareColB, positionWS, n, v);
    return sum;
}

#endif
