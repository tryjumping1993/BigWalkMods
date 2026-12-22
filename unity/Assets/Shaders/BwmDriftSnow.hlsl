// Spindrift painted on the snow (2026-12-21; the review of the snow in the air). The spindrift's grains are flakes of the
// simulated snowfall and reach 12 m from the eye (BWM/SnowSim, BWM/SnowFall): out to 90 m the same wandering streams
// (BwmFlakes.hlsl's BwmSnakes, carried down the wind) are drawn on the ground itself as a paler, moving veil, so the
// snakes of snow do not end where the grains do and a slope in a wind is seen to stream from afar.
//
// For the ground's shader: include it in the lit pass after URP's Core.hlsl, and call BwmDriftOnSnow near the end of the
// fragment stage, on the colour as lit. It adds no light of its own (it brightens what is there: none at night but by
// the lamps). Its globals are its own: _BwmSpindrift from Winter Walk's SnowEffects (nothing blows where it is not set:
// the editor, a pack without the plugin), _BwmAirCarried from WeatherDriver.
#ifndef BWM_DRIFT_SNOW_INCLUDED
#define BWM_DRIFT_SNOW_INCLUDED
#include "BwmFlakes.hlsl"

float4 _BwmSpindrift;      // x: how hard it blows over the ground round the camera (0..1); y: how far from the eye it is painted (m; 0: 90); z: its strength (0: 1)

float3 BwmDriftOnSnow(float3 color, float3 positionWS, float3 n, float3 v, float viewDistance)
{
    float blow = _BwmSpindrift.x;
    float reach = _BwmSpindrift.y > 0.0 ? _BwmSpindrift.y : 90.0;
    float fade = saturate(1.0 - viewDistance / reach);
    if (blow <= 0.01 || fade <= 0.0) return color;
    float strength = _BwmSpindrift.z > 0.0 ? _BwmSpindrift.z : 1.0;
    // the streams lie on what faces up, and seen at a low angle the eye looks through more of each
    float lying = smoothstep(0.6, 0.9, n.y) * (1.0 - 0.5 * saturate(dot(n, v)));
    float veil = saturate(BwmSnakes(positionWS.xz, _BwmAirCarried.xz) * min(blow * 1.6, 1.0) * fade * lying * strength * 0.6);
    return lerp(color, color * 1.14 + dot(color, float3(0.3, 0.5, 0.2)) * 0.05, veil);
}
#endif
