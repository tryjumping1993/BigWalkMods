// A falling snowflake: a soft round dot drawn on a particle's quad, no texture. Made for this edition.
// Lit as the snow it is thrown from or falls on (BwmSnowCommon, as BWM/SnowSpray is): the sky's blue, the sun's light added
// where the sun reaches it. (Until 2026-12-16 the sun's and the sky's colours were mixed by a rule of its own and held to
// 1.15, the same in shade: the puffs where a fir's snow lands were cream clouds under the tree.) It fades out right in
// front of the camera so flakes never smear across the view.
//
// 2026-12-21 (the review of the snow in the air): it took no lamp's light. Its colour is the sky's shade and the sun, both
// nothing at night, at an opacity of 0.4 to 0.95: over lamp-lit snow a puff, a bough's powder or the particle spindrift was
// a dark smudge, while the thrown snow beside it (BWM/SnowSpray) was lit. Now it takes the island's lamps, the Christmas
// lights and the real lights (a torch, a room's lamp: BwmAirLight.hlsl) as that does, a particle at a time; and it is
// soft where it meets the ground (a puff's big discs cut the snow in a hard line).
Shader "BWM/Snowflake"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 0.9)
        _Softness ("Softness", Range(0.05, 1)) = 0.55
        _NearFade ("Near fade distance", Float) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Flake"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "BwmSunShadowKeywords.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmSnowCommon.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            #include "BwmAirLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Softness;
                float _NearFade;
            CBUFFER_END
            float4 _BwmGroundSnow, _BwmGroundShade;      // the ground's snow and shade colours (Winter Walk; unset in the editor)

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 light : TEXCOORD1;
                float viewDepth : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.color = v.color;
                o.uv = v.uv;
                Light sun = BwmSun(p.positionWS);
                float3 up = float3(0.0, 1.0, 0.0);
                float3 snowColor = _BwmGroundSnow.a > 0.0 ? _BwmGroundSnow.rgb : float3(0.94, 0.96, 1.0);
                float3 shadeColor = _BwmGroundShade.a > 0.0 ? _BwmGroundShade.rgb : float3(0.58, 0.70, 0.93);
                o.light = BwmSnowShade(shadeColor, SampleSH(up)) + snowColor * sun.color * (sun.shadowAttenuation * BwmSnowLight(up, sun.direction, 0.5, 0.0));
                // the lamps, the Christmas lights, and after dark a torch or a room's lamp (none of them by day)
                float3 toEye = normalize(_WorldSpaceCameraPos - p.positionWS);
                o.light += snowColor * (BwmLampLight(p.positionWS, up, 0.4) + BwmGlowLight(p.positionWS, up, 0.4)
                    + BwmAirLights(p.positionWS, toEye, 0.0) * (1.0 - 0.85 * BwmDaylight()));
                o.viewDepth = -p.positionVS.z;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.uv - 0.5) * 2.0;
                float alpha = smoothstep(1.0, 1.0 - _Softness, r);
                alpha *= saturate((i.viewDepth - 0.15) / _NearFade);
                // soft where it meets the snow or a wall
                float scene = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                alpha *= saturate((scene - i.viewDepth) / 0.15 + 0.15);
                half4 c = _Color * i.color;
                return half4(c.rgb * i.light, c.a * alpha);
            }
            ENDHLSL
        }
    }
}
