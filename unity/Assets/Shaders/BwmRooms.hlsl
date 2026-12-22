// The rooms' lamps on our own surfaces (2026-12-21). Include after URP's Lighting.hlsl.
//
// A pack hangs a real light at each of its "Room Light ..." markers (Winter Walk's RoomLights.cs), but a mesh drawn
// forward takes four of them, chosen for the whole mesh: La Carreta's hall has over twenty lamps and is drawn as two
// meshes, so most lamps lit none of it (the same limit that BwmLamps.hlsl is there for outdoors). RoomLights hands the 24
// lamps nearest the camera to our shaders as globals, and a surface lights itself from those with BwmRoomLight: every
// lamp within reach, however large the mesh, with a highlight from each where it really hangs. BwmIsRoomLight tells the
// same lamps' real lights in a surface's own list, so that none is counted twice.
//
// A lamp marked as hanging in a walled room (its colour's w: the summit's restaurants) lights only what is drawn as a
// room ('indoor' 1): the lamps have no shadows, and twenty of them a metre inside a wall would lay pools of light on the
// outside of it. Any other lamp lights everything, as its real light does.
//
// _BwmRoomReach says how far from the camera lamps are handed over (the nearest 24, so in a crowd of lamps less far than
// Winter Walk's own reach): a surface further off than that is still lit as it was before, by its four real lights and
// its flat room light.
#ifndef BWM_ROOMS_INCLUDED
#define BWM_ROOMS_INCLUDED

#define BWM_ROOM_MOST 24
float4 _BwmRoomA[BWM_ROOM_MOST];      // xyz: where (world); w: 1 / range squared
float4 _BwmRoomC[BWM_ROOM_MOST];      // rgb: colour times strength, as linear numbers; w: 1 if it hangs in a walled room
float _BwmRoomCount;                  // how many are set (0: none, or no Winter Walk)
float4 _BwmRoomReach;                 // x: how far from the camera they are handed over (m; 0: none); y: the fade's length (m); z: 1 while the camera is in a walled room
float4 _BwmRoomTune;                  // live: x the lamps' strength (0 reads as 1), y how much of a room's flat light stays where the lamps count (0: 0.65), z the hold on highlights (0: 1.2), w the panes' sky mirror (0: 1)

// How far the lamps count at a point 'far' from the camera: 1 well inside their reach, 0 beyond it (a lamp reaches some
// metres, so a point is only sure of all its lamps that much short of the reach)
float BwmRoomLampsOn(float far)
{
    if (_BwmRoomReach.x <= 0.0 || _BwmRoomCount < 0.5) return 0.0;
    float t = saturate((_BwmRoomReach.x - far - 6.0) / max(_BwmRoomReach.y, 0.1));
    return t * t * (3.0 - 2.0 * t);
}

// The lamps' light on a surface at positionWS facing n, seen along v (from it to the eye). 'wrap': how far round the
// light reaches (as BwmLampLight); 'power' and 'norm': the highlight's tightness and its factor (the caller holds it);
// 'indoor': 1 for a surface drawn as a room. Out: the light itself, to be multiplied by the surface's colour, and the
// highlights, to be multiplied by its shine.
void BwmRoomLight(float3 positionWS, float3 n, float3 v, float wrap, float power, float norm, float indoor, out float3 diffuse, out float3 shine)
{
    diffuse = float3(0.0, 0.0, 0.0);
    shine = float3(0.0, 0.0, 0.0);
    int count = (int)min(_BwmRoomCount + 0.5, (float)BWM_ROOM_MOST);
    for (int k = 0; k < count; k++)
    {
        float4 a = _BwmRoomA[k];
        float3 to = a.xyz - positionWS;
        float d2 = dot(to, to);
        float fade = d2 * a.w;                                    // (distance / range) squared
        if (fade < 1.0)                                           // (most of the 24 are out of a given point's range)
        {
            float4 c = _BwmRoomC[k];
            float window = 1.0 - fade * fade;                     // URP's own falloff to nothing at the range: the same as the real light's
            float3 l = to * rsqrt(max(d2, 1e-4));
            float nl = dot(n, l);
            // (a lamp is a glass, not a point: nothing counts as nearer than half a metre)
            float3 e = c.rgb * (lerp(1.0, indoor, c.w) * window * window / max(d2, 0.25));
            diffuse += e * saturate(nl * (1.0 - wrap) + wrap);
            shine += e * (pow(saturate(dot(n, normalize(l + v + 1e-5))), power) * norm * saturate(nl * 4.0));
        }
    }
}

// Whether the light a LIGHT_LOOP hands a surface as 'lightIndex' is the real light on one of those lamps (by its place,
// as BwmIsLampLight)
bool BwmIsRoomLight(uint lightIndex)
{
    int count = (int)min(_BwmRoomCount + 0.5, (float)BWM_ROOM_MOST);
    if (count == 0) return false;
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
    bool found = false;
    for (int k = 0; k < count; k++)
    {
        float3 d = at.xyz - _BwmRoomA[k].xyz;
        if (dot(d, d) < 0.0025) found = true;
    }
    return found;
}

#endif
