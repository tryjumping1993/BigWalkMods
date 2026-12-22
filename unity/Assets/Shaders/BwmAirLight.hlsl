// Real lights on snow in the air (2026-12-21; the review of the snow in the air: "no real light (a torch's beam, a hearth
// through a door, a bonfire, the monster's breath) lights a flake, a puff or spray"). Falling flakes, thrown snow and the
// particles' puffs work their light out a particle at a time, in the vertex stage; this adds the lights the engine hands
// a surface (a torch, a room's lamp, the night-vision light), leaving out the real lights on the island's lamps and
// Christmas lights, which come from the globals (BwmLamps.hlsl, BwmGlow.hlsl). No shadows: a light's range and cone only.
//
// Include after URP's Lighting.hlsl, BwmLamps.hlsl and BwmGlow.hlsl, in a pass that has the two lines every lit shader of
// ours has:
//     #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
//     #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
// (without the variant the block compiles away and nothing changes).
#ifndef BWM_AIR_LIGHT_INCLUDED
#define BWM_AIR_LIGHT_INCLUDED

// How much of a light a flake sends the eye's way: most when the flake stands between the eye and the light (along 1),
// a third of that back towards a light held at the eye (along -1): a torch's beam in falling snow is full of streaks
float BwmAirPhase(float along)
{
    return 0.35 + 0.325 * (0.84 / pow(abs(1.16 - 0.8 * along), 1.5));      // 0.45 with the light at the eye, 1.6 against it
}

// The light at 'wp' (world). 'e': from there to the eye. 'through' 1: a flake (the phase above); 0: a lump or a cloud of
// snow lit as the top of the snow is.
float3 BwmAirLights(float3 wp, float3 e, float through)
{
    float3 sum = float3(0.0, 0.0, 0.0);
#if defined(_ADDITIONAL_LIGHTS)
    // (the game sorts its lights into the screen's tiles and depth: only for what is before the camera)
    if (dot(GetViewForwardDir(), wp - GetCameraPositionWS()) > 0.05)
    {
        InputData inputData = (InputData)0;
        inputData.positionWS = wp;
        // the screen's tile this point lies in, as a pixel there would say it (GetNormalizedScreenSpaceUV)
        float4 cs = TransformWorldToHClip(wp);
        float2 suv = cs.xy / max(cs.w, 1e-4) * 0.5 + 0.5;
    #if UNITY_UV_STARTS_AT_TOP
        suv.y = 1.0 - suv.y;
    #endif
        TransformNormalizedScreenUV(suv);
        inputData.normalizedScreenSpaceUV = clamp(suv, 0.0, 0.999);      // (at exactly 1 the tile's number runs into the next row)
    #if USE_CLUSTER_LIGHT_LOOP
        // (sorted into tiles, the loop below walks the local lights only: the directional ones, the night-vision light, here)
        [loop] for (uint sunlike = 0u; sunlike < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); sunlike++)
        {
            Light wide = GetAdditionalLight(sunlike, wp);
            sum += wide.color * lerp(saturate(wide.direction.y * 0.6 + 0.4), BwmAirPhase(dot(-e, wide.direction)), through);
        }
    #endif
        uint lightCount = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(lightCount)
            if (!BwmIsLampLight(lightIndex) && !BwmIsGlowLight(lightIndex))
            {
                Light lamp = GetAdditionalLight(lightIndex, wp);
                // (a torch is held at the eye and flakes begin a hand from it: its falloff is held, or the bloom made white
                // blobs of the nearest, the big ones out of focus)
                sum += lamp.color * (min(lamp.distanceAttenuation, 1.5) * lerp(saturate(lamp.direction.y * 0.6 + 0.4), BwmAirPhase(dot(-e, lamp.direction)), through));
            }
        LIGHT_LOOP_END
    }
#endif
    return sum;
}
#endif
