// A snowball with one of the base game's own symbols pressed into it (the ice island's Snowball Drop, 2026-12-16; the user: "Make the symbols
// map onto the snowballs smoothly rather than tacking on squares", "The symbols should also reuse symbols from the base game").
//
// The symbol is not a picture laid on the ball: every point of the ball asks which of six directions it lies towards (as the faces of a die)
// and how far round from it, in degrees, so the drawing follows the curve evenly and runs out into plain snow before the next one begins. It is
// dyed into the snow and pressed a little way in. The drawing is the game's own sheet of peg pictures (6 x 6), which Winter Walk hands over
// while the game runs (_BwmPegAtlas, IcePuzzles.cs): no pack of ours holds it. Vertex colour: the dye; the material's _Cell: which picture.
// (2026-12-21: the snow of the ball is lit by the isle's one rule, BwmSnowOn, with its sheen, its glints and its rim, so a ball matches the snow
// it lies on; it had a light of its own. The dyed drawing is lit as before.)
Shader "BWM/SymbolBall"
{
    Properties
    {
        _SnowColor ("Snow", Color) = (0.94, 0.96, 1, 1)
        _SnowShade ("Snow in shade", Color) = (0.58, 0.70, 0.93, 1)
        _Dye ("Dye", Color) = (0.7, 0.1, 0.1, 1)
        _Cell ("The picture's column and row on the game's sheet", Vector) = (0, 0, 0, 0)
        _Reach ("How far round a drawing goes, degrees either way", Float) = 37
        _Press ("How deep it is pressed", Range(0, 2)) = 0.8
        _Light ("The dye's own light, to be read at night", Range(0, 1)) = 0.16
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _SnowColor;
            half4 _SnowShade;
            half4 _Dye;
            float4 _Cell;
            float _Reach;
            float _Press;
            float _Light;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "BwmSunShadowKeywords.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmSnowCommon.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            TEXTURE2D(_BwmPegAtlas); SAMPLER(sampler_BwmPegAtlas);
            float _BwmPegAtlasOn;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 at : TEXCOORD2; float fog : TEXCOORD3; };
            V Vert(A v)
            {
                V o; o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.at = v.positionOS.xyz; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float Lump(float3 p) { float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); float r = 0; for (int k = 0; k < 8; k++) { float3 c = float3(k & 1, (k >> 1) & 1, (k >> 2) & 1); float3 w = lerp(1 - f, f, c); r += frac(sin(dot(i + c, float3(127.1, 311.7, 74.7))) * 43758.5453) * w.x * w.y * w.z; } return r; }

            // the drawing at an angle (right, up) from its middle, each -1..1 over _Reach
            float Drawn(float2 a, float lod)
            {
                if (_BwmPegAtlasOn < 0.5 || max(abs(a.x), abs(a.y)) >= 1) return 0;
                float2 uv = a * 0.485 + 0.5;
                return SAMPLE_TEXTURE2D_LOD(_BwmPegAtlas, sampler_BwmPegAtlas, float2((_Cell.x + uv.x) / 6.0, 1.0 - (_Cell.y + 1.0 - uv.y) / 6.0), lod).r;
            }

            half4 Frag(V i) : SV_Target
            {
                float3 toEye = GetWorldSpaceViewDir(i.positionWS); float far = length(toEye); float3 v = toEye / max(far, 1e-4);
                float3 d = normalize(i.at), m = abs(d);
                float3 N = m.x > m.y && m.x > m.z ? float3(sign(d.x), 0, 0) : m.y > m.z ? float3(0, sign(d.y), 0) : float3(0, 0, sign(d.z));
                float3 U = abs(N.y) > 0.5 ? float3(0, 0, 1) : float3(0, 1, 0), R = cross(N, U);
                float major = dot(d, N), k = 57.2958 / _Reach;
                float2 a = float2(atan2(dot(d, R), major), atan2(dot(d, U), major)) * k;
                float lod = max(0, log2(max(far, 0.1) * 1.1));
                const float e = 0.035;
                float ink = Drawn(a, lod), ix = Drawn(a + float2(e, 0), lod), iy = Drawn(a + float2(0, e), lod);
                ink = smoothstep(0.25, 0.75, ink);

                // the snow's own lumps, which roll with the ball, and the drawing's edge, pressed in
                float3 q = i.at * 11.0; float c = Lump(q), fine = Lump(i.at * 41.0);
                float3 bend = (float3(Lump(q + float3(0.4, 0, 0)), Lump(q + float3(0, 0.4, 0)), Lump(q + float3(0, 0, 0.4))) - c) * -0.5;
                bend += (R * (ix - Drawn(a, lod)) + U * (iy - Drawn(a, lod))) * _Press * saturate(1.5 - far * 0.04);
                float3 bentN = i.normalWS + TransformObjectToWorldDir(bend, false);
                float3 n = dot(bentN, bentN) > 1e-10 ? normalize(bentN) : float3(0, 1, 0);      // (a zero-length normal: NaN, which the bloom spreads)

                float3 snow = _SnowColor.rgb * (0.93 + 0.1 * c + 0.05 * fine);
                float3 dye = _Dye.rgb * (0.82 + 0.3 * fine);
                float3 albedo = lerp(snow, dye, ink * 0.94);
                Light sun = BwmSun(i.positionWS);
                float wrap = saturate(dot(n, sun.direction) * 0.7 + 0.3);
                // the snow as all the isle's snow (the ball has its own lumps: none of the ground's wind maps, which lie level), the dye as it was
                BwmSnowDetail detail;
                detail.tilt = float2(0.0, 0.0); detail.cavity = 0.5; detail.flats = 0.0;
                float3 snowLit = BwmSnowOn(snow, _SnowShade.rgb, i.positionWS, n, v, far, detail, sun.direction, sun.color, sun.shadowAttenuation, 1.0);
                float3 dyeLit = dye * (_SnowShade.rgb * BwmShadeLight(SampleSH(n), 0.16) + sun.color * wrap * sun.shadowAttenuation);
                float3 color = lerp(snowLit, dyeLit, ink * 0.94) + _Dye.rgb * ink * _Light;

                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        if (!BwmIsLampLight(lightIndex) && !BwmIsGlowLight(lightIndex))
                        {
                            Light lamp = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                            color += albedo * lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation * saturate(dot(n, lamp.direction) * 0.65 + 0.35));
                        }
                    LIGHT_LOOP_END
                }
                #endif
                color += albedo * (BwmLampLight(i.positionWS, n, 0.35) + BwmGlowLight(i.positionWS, n, 0.35));
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "GBufferDepth"
            Tags { "LightMode" = "UniversalGBuffer" "UniversalMaterialType" = "Unlit" }
            ZWrite On
            ColorMask 0 3
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BwmGBuffer.hlsl"
            BwmGBufferVaryings Vert(BwmGBufferAttributes v) { return BwmGBufferVert(v); }
            BwmGBufferOut Frag(BwmGBufferVaryings i, bool front : SV_IsFrontFace) { return BwmGBuffer(i.normalWS, front, half3(0.84, 0.88, 0.94)); }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(positionOS.xyz), TransformObjectToWorldNormal(normalOS), _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
}
