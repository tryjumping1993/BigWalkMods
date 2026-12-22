// The Winter Isle's lamps on our own surfaces. Include after URP's Lighting.hlsl.
//
// The game lets a surface drawn forward (all of ours) take four lights at most: the per-object limit of its render
// pipeline asset, and the engine picks the four for the whole object. The island's ground is drawn in district-sized
// tiles, and its cabins, lanterns and platforms as meshes that span the island, so of the lamps near a player each
// such mesh took some four: a cabin stood black beside its own lit porch lamp, a platform under its lamp (2026-11-24).
// So Winter Walk (IsleLamps.cs) hands the eight lamps nearest the camera to our shaders itself, as globals, and a
// surface lights itself from those with BwmLampLight: every lamp within reach, however large the mesh.
//
// The real lights IsleLamps sets on the same lamps are for everything else (the game's rocks, plants, puzzle parts
// and players). BwmIsLampLight tells one of those in a surface's own list of lights from any other light (a torch, a
// room's lamp, the night-vision light), so that a lamp is not counted twice.
#ifndef BWM_LAMPS_INCLUDED
#define BWM_LAMPS_INCLUDED

float4 _BwmLampPos0, _BwmLampPos1, _BwmLampPos2, _BwmLampPos3, _BwmLampPos4, _BwmLampPos5, _BwmLampPos6, _BwmLampPos7;      // xyz: where (world); w: 1 / range squared
float4 _BwmLampCol0, _BwmLampCol1, _BwmLampCol2, _BwmLampCol3, _BwmLampCol4, _BwmLampCol5, _BwmLampCol6, _BwmLampCol7;      // rgb: colour times strength
float _BwmLampCount;       // how many of the eight are lit (0 by day)
float4 _BwmLampReach;      // x: how far from the camera lamps are lit this way (m), 0 when none are; y: the fade's length (m)

// The fireworks (2026-12-16; Winter Walk's Fireworks.cs): the two strongest colours in the sky, each as one light at the middle
// of the shells that have it. A shell is a hundred metres up and lights half the lowland, so it goes to our surfaces this way
// rather than as a real light: a real one strong enough to show on the snow burnt out the game's own boulders.
float4 _BwmFlareAtA, _BwmFlareAtB;      // xyz where (world), w over 0.5: lit
float4 _BwmFlareColA, _BwmFlareColB;    // rgb what it throws on a surface 100 m off that faces it

float3 BwmOneFlare(float4 at, float4 colour, float3 positionWS, float3 n, float wrap)
{
    float3 to = at.xyz - positionWS;
    float d2 = dot(to, to);
    float facing = saturate(dot(n, to * rsqrt(max(d2, 1.0))) * (1.0 - wrap) + wrap);
    return colour.rgb * (facing * 10000.0 / (d2 + 2500.0));      // (a shell is tens of metres across: no nearer than 50 m)
}

float3 BwmOneLamp(float4 at, float4 colour, float3 positionWS, float3 n, float wrap)
{
    float3 to = at.xyz - positionWS;
    float d2 = dot(to, to);
    float fade = d2 * at.w;                                   // (distance / range) squared
    float window = saturate(1.0 - fade * fade);               // URP's own falloff to nothing at the range
    float facing = saturate(dot(n, to * rsqrt(max(d2, 1e-4))) * (1.0 - wrap) + wrap);
    // (a lamp is a glass, not a point: nothing counts as nearer than 0.7 m, or the wall behind a porch lamp burns out)
    return colour.rgb * (window * window / max(d2, 0.5) * facing);
}

// ---- (fire) Fires (2026-12-21; Winter Walk's FireLights.cs): up to six bodies of flame near the camera, each one light. Until
// then one real light glided to the nearest fire and every other fire was a bright picture standing on unlit snow (the user:
// the fire "can be made much more striking and believable"). A fire is metres across: nothing counts as nearer than its
// radius, and ground inside it is lit from all round. Colours are LINEAR. With no Winter Walk the count is 0: no light.
#define BWM_FIRE_MOST 6
float4 _BwmFireAt[BWM_FIRE_MOST];      // xyz: the middle of the flames (world); w: 1 / range squared
float4 _BwmFireCol[BWM_FIRE_MOST];     // rgb: what it throws on a surface 1 m off that faces it; a: its radius squared
float _BwmFireCount;                   // how many are set (0: no fire burns near)
float4 _BwmFireReal;                   // x: 1 / range squared of the real lights on the same fires (0: none)

float3 BwmFireLight(float3 positionWS, float3 n, float wrap)
{
    float3 sum = 0.0;
    int count = (int)min(_BwmFireCount + 0.5, (float)BWM_FIRE_MOST);
    for (int k = 0; k < count; k++)
    {
        float4 at = _BwmFireAt[k], c = _BwmFireCol[k];
        float3 to = at.xyz - positionWS;
        float d2 = dot(to, to), fade = d2 * at.w;
        if (fade < 1.0)
        {
            float window = 1.0 - fade * fade;
            float inside = saturate(c.a / max(d2, 1e-3));                       // 1 within the fire itself
            float w = lerp(wrap, 0.8, inside * inside);
            float facing = saturate(dot(n, to) * rsqrt(max(d2, 1e-4)) * (1.0 - w) + w);
            sum += c.rgb * (window * window * facing / max(d2, max(c.a, 0.05)));
        }
    }
    return sum;
}

// Whether the light a LIGHT_LOOP hands a surface as 'lightIndex' is the real light on one of those fires (they are for the
// game's own surfaces, and all have one odd range, as the Christmas lights' have: BwmGlow.hlsl): not to be counted twice
bool BwmIsFireLight(uint lightIndex)
{
    if (_BwmFireReal.x <= 0.0) return false;
#if USE_CLUSTER_LIGHT_LOOP
    int visible = lightIndex;
#else
    int visible = GetPerObjectLightIndex(lightIndex);
#endif
#if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
    float4 at = _AdditionalLightsBuffer[visible].position;
    float4 attenuation = _AdditionalLightsBuffer[visible].attenuation;
#else
    float4 at = _AdditionalLightsPosition[visible];
    float4 attenuation = _AdditionalLightsAttenuation[visible];
#endif
    if (at.w < 0.5) return false;      // a directional light
    return abs(attenuation.x - _BwmFireReal.x) < _BwmFireReal.x * 0.0005;
}
// ---- (fire) end ----

// The light of the island's lamps on a surface at positionWS facing n; 'wrap' is how far round the light reaches
// (0.3: a face turned square away still takes a little, as snow does)
float3 BwmLampLight(float3 positionWS, float3 n, float wrap)
{
    float3 sum = 0.0;
    if (_BwmLampCount > 0.5) sum += BwmOneLamp(_BwmLampPos0, _BwmLampCol0, positionWS, n, wrap);
    if (_BwmLampCount > 1.5) sum += BwmOneLamp(_BwmLampPos1, _BwmLampCol1, positionWS, n, wrap);
    if (_BwmLampCount > 2.5) sum += BwmOneLamp(_BwmLampPos2, _BwmLampCol2, positionWS, n, wrap);
    if (_BwmLampCount > 3.5) sum += BwmOneLamp(_BwmLampPos3, _BwmLampCol3, positionWS, n, wrap);
    if (_BwmLampCount > 4.5) sum += BwmOneLamp(_BwmLampPos4, _BwmLampCol4, positionWS, n, wrap);
    if (_BwmLampCount > 5.5) sum += BwmOneLamp(_BwmLampPos5, _BwmLampCol5, positionWS, n, wrap);
    if (_BwmLampCount > 6.5) sum += BwmOneLamp(_BwmLampPos6, _BwmLampCol6, positionWS, n, wrap);
    if (_BwmLampCount > 7.5) sum += BwmOneLamp(_BwmLampPos7, _BwmLampCol7, positionWS, n, wrap);
    if (_BwmFlareAtA.w > 0.5) sum += BwmOneFlare(_BwmFlareAtA, _BwmFlareColA, positionWS, n, wrap);
    if (_BwmFlareAtB.w > 0.5) sum += BwmOneFlare(_BwmFlareAtB, _BwmFlareColB, positionWS, n, wrap);
    if (_BwmFireCount > 0.5) sum += BwmFireLight(positionWS, n, wrap);      // (fire)
    return sum;
}

bool BwmLampAt(float3 at, float4 lamp) { float3 d = at - lamp.xyz; return dot(d, d) < 0.0025; }

// Whether the light a LIGHT_LOOP hands a surface as 'lightIndex' is the real light on one of those lamps
bool BwmIsLampLight(uint lightIndex)
{
    if (BwmIsFireLight(lightIndex)) return true;      // (fire) the fires' real lights come from globals too (before the lamps' early return: fires burn by day)
    if (_BwmLampCount < 0.5) return false;
#if USE_CLUSTER_LIGHT_LOOP
    int visible = lightIndex;
#else
    int visible = GetPerObjectLightIndex(lightIndex);
#endif
#if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
    float4 at = _AdditionalLightsBuffer[visible].position;
#else
    float4 at = _AdditionalLightsPosition[visible];
#endif
    if (at.w < 0.5) return false;      // a directional light
    return BwmLampAt(at.xyz, _BwmLampPos0) || BwmLampAt(at.xyz, _BwmLampPos1) || BwmLampAt(at.xyz, _BwmLampPos2) || BwmLampAt(at.xyz, _BwmLampPos3)
        || BwmLampAt(at.xyz, _BwmLampPos4) || BwmLampAt(at.xyz, _BwmLampPos5) || BwmLampAt(at.xyz, _BwmLampPos6) || BwmLampAt(at.xyz, _BwmLampPos7);
}

// ---- The players' own shadows in the lamps' light (lights-atmosphere, 2026-12-21) ----
// The lamps and the fireworks light our surfaces from globals, with no shadows at all, so nothing a player did showed in
// a lantern's pool. Winter Walk (IsleLamps.cs) hands over the four players nearest the camera, each as three balls (the
// bottom, the chest, the head), and the ground (BwmSnow.shader) takes away what they keep off it: walk past a lantern and
// your shadow swings round you, soft-edged, softer the further the ground from the body.
// Only the ground asks: BwmLampLight itself must stay unshadowed, since the things drawn on or at a body (the snow on a
// player, the spray at their feet, the flakes round them) call it and would shadow themselves black.
float4 _BwmLampBodies[4];      // xyz a player's feet (world), w their height (m)
float _BwmLampBodyCount;       // how many are set (0: none; by day, and with no lamp or shell alight)

float BwmBallShade(float3 ball, float radius, float3 ray, float len2)
{
    float t = saturate(dot(ball, ray) / len2);                 // where along the way to the lamp the ball is nearest
    float miss = length(ball - ray * t);
    float soft = 0.03 + 0.08 * t / (1.0 - t + 0.05);           // a lamp is a glass, not a point: the further the ground from the body, the softer
    return 1.0 - smoothstep(radius - soft, radius + soft, miss);
}

// How much of the light that comes from lightWS the players' bodies keep off positionWS (0 none .. 1 all)
float BwmBodyShade(float3 positionWS, float3 lightWS)
{
    float shade = 0.0;
    int count = (int)min(_BwmLampBodyCount + 0.5, 4.0);
    float3 ray = lightWS - positionWS;
    float len2 = max(dot(ray, ray), 1e-4);
    for (int k = 0; k < count; k++)
    {
        float4 body = _BwmLampBodies[k];
        float3 feet = body.xyz - positionWS;
        if (dot(feet.xz, feet.xz) < 36.0)                      // (a shadow longer than 6 m is too faint to draw)
        {
            shade = max(shade, BwmBallShade(feet + float3(0.0, 0.30, 0.0), 0.27, ray, len2));
            shade = max(shade, BwmBallShade(feet + float3(0.0, body.w * 0.5, 0.0), 0.21, ray, len2));
            shade = max(shade, BwmBallShade(feet + float3(0.0, body.w - 0.33, 0.0), 0.23, ray, len2));
        }
    }
    return shade;
}

float3 BwmLampLost(float4 at, float4 colour, float3 positionWS, float3 n, float wrap)
{
    float3 light = BwmOneLamp(at, colour, positionWS, n, wrap);
    float3 lost = float3(0.0, 0.0, 0.0);
    if (dot(light, float3(1.0, 1.0, 1.0)) > 1e-5) lost = light * BwmBodyShade(positionWS, at.xyz);
    return lost;
}

float3 BwmFlareLost(float4 at, float4 colour, float3 positionWS, float3 n, float wrap)
{
    // (a shell is a hundred metres up: the shadow is cast along the 30 m of its light nearest the ground, or a body two
    // metres away would count as right at the ground and its shadow have no soft edge at all)
    float3 to = at.xyz - positionWS;
    float3 towards = to * rsqrt(max(dot(to, to), 1.0));
    return BwmOneFlare(at, colour, positionWS, n, wrap) * BwmBodyShade(positionWS, positionWS + towards * 30.0);
}

// What the players' bodies keep off a surface at positionWS, of the lamps' and the fireworks' light as BwmLampLight
// counts it: take it from what BwmLampLight gave. Nothing, and at no cost, further than 6 m from every body.
float3 BwmLampBodyShadow(float3 positionWS, float3 n, float wrap)
{
    float3 lost = float3(0.0, 0.0, 0.0);
    int count = (int)min(_BwmLampBodyCount + 0.5, 4.0);
    bool nearBody = false;
    for (int k = 0; k < count; k++)
    {
        float2 d = _BwmLampBodies[k].xz - positionWS.xz;
        if (dot(d, d) < 36.0) nearBody = true;
    }
    if (nearBody)
    {
        if (_BwmLampCount > 0.5) lost += BwmLampLost(_BwmLampPos0, _BwmLampCol0, positionWS, n, wrap);
        if (_BwmLampCount > 1.5) lost += BwmLampLost(_BwmLampPos1, _BwmLampCol1, positionWS, n, wrap);
        if (_BwmLampCount > 2.5) lost += BwmLampLost(_BwmLampPos2, _BwmLampCol2, positionWS, n, wrap);
        if (_BwmLampCount > 3.5) lost += BwmLampLost(_BwmLampPos3, _BwmLampCol3, positionWS, n, wrap);
        if (_BwmLampCount > 4.5) lost += BwmLampLost(_BwmLampPos4, _BwmLampCol4, positionWS, n, wrap);
        if (_BwmLampCount > 5.5) lost += BwmLampLost(_BwmLampPos5, _BwmLampCol5, positionWS, n, wrap);
        if (_BwmLampCount > 6.5) lost += BwmLampLost(_BwmLampPos6, _BwmLampCol6, positionWS, n, wrap);
        if (_BwmLampCount > 7.5) lost += BwmLampLost(_BwmLampPos7, _BwmLampCol7, positionWS, n, wrap);
        if (_BwmFlareAtA.w > 0.5) lost += BwmFlareLost(_BwmFlareAtA, _BwmFlareColA, positionWS, n, wrap);
        if (_BwmFlareAtB.w > 0.5) lost += BwmFlareLost(_BwmFlareAtB, _BwmFlareColB, positionWS, n, wrap);
    }
    return lost;
}

#endif
