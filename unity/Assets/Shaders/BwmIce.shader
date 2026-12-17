// Ice, for the floating ice island and its puzzles (2026-12-16). Made for this edition.
//
// Whiter since 2026-12-17 (the user: it "should read as whiter"; the deep was 0.03, 0.17, 0.30, the thin 0.50, 0.76, 0.86).
//
// Opaque to the renderer, clear to the eye: the colour under the surface deepens with the way light has to go through it (thin
// edges and faces seen square-on are pale, deep ones blue), cracks and milky clouds lie at two depths and slide against each other
// as one walks past, the sun comes through from behind, the sky is mirrored at shallow angles. Snow lies on what faces up, lit as all
// the isle's snow is (BwmSnowCommon). The mesh's vertex colour tints the ice; its alpha is how much snow may lie there (0: none).
// Unlike BWM/Snowy its snow does not follow the weather, which is kept by place on the map and not by height: the ground 600 m
// below thaws while this stays frozen.
Shader "BWM/Ice"
{
    Properties
    {
        _Deep ("Deep ice", Color) = (0.18, 0.36, 0.47, 1)
        _Pale ("Thin ice", Color) = (0.78, 0.90, 0.95, 1)
        _SnowColor ("Snow", Color) = (0.94, 0.96, 1, 1)
        _SnowShade ("Snow in shade", Color) = (0.58, 0.70, 0.93, 1)
        _SnowLine ("Snow line (0 = everything, 1 = only flat tops, 2 = none)", Range(0, 2)) = 0.62
        _SnowEdge ("Snow edge softness", Range(0.01, 0.5)) = 0.1
        _SnowNoise ("Snow edge raggedness", Range(0, 1)) = 0.5
        _Scale ("Size of the cracks", Float) = 1
        _Cracks ("How cracked", Range(0, 2)) = 1
        _Local ("Cracks go with the thing (1) or stay in the world (0)", Range(0, 1)) = 0
        _Light ("Its own light (for things under cover and at night)", Range(0, 2)) = 0
        _Mirror ("How much sky it mirrors", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Deep;
            half4 _Pale;
            half4 _SnowColor;
            half4 _SnowShade;
            float _SnowLine;
            float _SnowEdge;
            float _SnowNoise;
            float _Scale;
            float _Cracks;
            float _Local;
            float _Light;
            float _Mirror;
        CBUFFER_END

        float IceHash(float3 p)
        {
            p = frac(p * float3(0.1031, 0.1030, 0.0973));
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }
        float IceNoise(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(IceHash(i), IceHash(i + float3(1, 0, 0)), f.x), lerp(IceHash(i + float3(0, 1, 0)), IceHash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(IceHash(i + float3(0, 0, 1)), IceHash(i + float3(1, 0, 1)), f.x), lerp(IceHash(i + float3(0, 1, 1)), IceHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }
        float IceSnow(float3 n, float alpha, float3 p)
        {
            return smoothstep(_SnowLine - _SnowEdge, _SnowLine + _SnowEdge, n.y + (IceNoise(p * 1.7) - 0.5) * _SnowNoise * 0.5 + (IceNoise(p * 0.23) - 0.5) * _SnowNoise)
                * saturate((alpha - 0.5 + (IceNoise(p * 0.9 + 5.0) - 0.5) * 0.55 * (1.0 - abs(alpha * 2.0 - 1.0))) * 9.0 + 0.5);      // (alpha: at a half the snow ends, raggedly)
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader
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
            float _BwmSkyCubeOn;
            TEXTURECUBE(_BwmSkyCube); SAMPLER(sampler_BwmSkyCube);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 at : TEXCOORD2;      // where in the ice's own frame; the fog
                half4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.at = float4(lerp(o.positionWS, v.positionOS.xyz + 40.0, _Local), ComputeFogFactor(o.positionCS.z));
                o.color = v.color;
                return o;
            }

            // a sheet of cracks through the ice near p: thin bright lines, their width kept over a pixel ('wide')
            float Cracks(float3 p, float wide)
            {
                float warp = IceNoise(p * 0.9);
                float a = abs(IceNoise(p * 0.55 + warp * 0.8) - 0.5), b = abs(IceNoise(p.yzx * 1.3 + 7.0 + warp) - 0.5);
                return saturate(1.0 - a / (0.012 + wide)) * 0.9 + saturate(1.0 - b / (0.008 + wide * 1.6)) * 0.5;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0);
                float3 toEye = GetWorldSpaceViewDir(i.positionWS);
                float far = length(toEye);
                float3 v = toEye / max(far, 1e-4);
                float near = saturate(1.0 - far / 70.0);
                float3 at = i.at.xyz / max(_Scale, 0.01);

                // the surface is never flat: melted and frozen again
                float3 w = n;
                if (near > 0.01)
                {
                    float3 q = at * 2.3; float c = IceNoise(q);
                    w = normalize(n + (float3(IceNoise(q + float3(0.35, 0, 0)), IceNoise(q + float3(0, 0.35, 0)), IceNoise(q + float3(0, 0, 0.35))) - c) * -0.28 * near);
                }
                float facing = saturate(dot(w, v));
                float fresnel = 0.03 + 0.97 * pow(1.0 - facing, 5.0);

                // below the surface, where the eye's ray goes after it has bent
                float3 in_ = refract(-v, w, 0.76);
                float wide = 0.0016 * far / max(_Scale, 0.2);
                float crack = 0, milk = IceNoise(at * 0.21 + in_ * 0.9) * 0.6 + IceNoise(at * 0.8 + in_ * 1.4) * 0.28 + IceNoise(at * 2.9 + in_ * 2.0) * 0.12;
                if (near > 0.01 && _Cracks > 0.01)
                    crack = (Cracks(at + in_ * 0.12, wide) * 0.75 + Cracks(at * 0.8 + 13.0 + in_ * 0.55, wide) * 0.45) * near * _Cracks;
                float thin = saturate(0.12 + 0.75 * smoothstep(0.34, 0.86, milk) + 0.35 * (1.0 - facing));
                float3 body = lerp(_Deep.rgb, _Pale.rgb, thin) * i.color.rgb * 1.35;
                body = lerp(body, _Pale.rgb * 1.15, saturate(crack) * 0.75);

                Light sun = BwmSun(i.positionWS);
                float day = BwmDaylight();
                float3 ambient = SampleSH(w);
                float wrap = saturate(dot(w, sun.direction) * 0.55 + 0.45);
                float through = pow(saturate(dot(-v, normalize(sun.direction + w * 0.35)) * 0.5 + 0.5), 4.0);      // the sun behind it
                float3 color = body * (BwmShadeLight(ambient, 0.2) * 1.15 + sun.color * (wrap * lerp(0.35, 1.0, sun.shadowAttenuation) * 0.85 + through * 0.55));
                color += body * _Light;

                // what it mirrors: the sky, and the sun in it
                float3 r = reflect(-v, w);
                float3 sky = _BwmSkyCubeOn > 0.5 ? SAMPLE_TEXTURECUBE_LOD(_BwmSkyCube, sampler_BwmSkyCube, float3(r.x, max(r.y, 0.02), r.z), 2.5).rgb : SampleSH(r);
                color = lerp(color, sky * lerp(0.35, 1.0, saturate(r.y * 2.0 + 0.6)), fresnel * _Mirror * 0.85);
                float3 h = normalize(v + sun.direction);
                color += sun.color * sun.shadowAttenuation * pow(saturate(dot(w, h)), 420.0) * 3.0 * (0.15 + fresnel) * _Mirror;

                // the snow lying on it
                float snow = IceSnow(n, i.color.a, at);
                if (snow > 0.003)
                {
                    BwmSnowDetail detail = BwmSnowDetailOn(i.positionWS, far, 5.0);
                    float3 lit = BwmSnowOn(_SnowColor.rgb, _SnowShade.rgb, i.positionWS, n, v, far, detail, sun.direction, sun.color, sun.shadowAttenuation, 1.0);
                    color = lerp(color, lit, snow);
                }
                float3 albedo = lerp(body, _SnowColor.rgb, snow);

                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        if (!BwmIsLampLight(lightIndex) && !BwmIsGlowLight(lightIndex))
                        {
                            Light lamp = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                            float k = lamp.distanceAttenuation * lamp.shadowAttenuation;
                            color += lamp.color * k * (albedo * saturate(dot(w, lamp.direction) * 0.55 + 0.45) + pow(saturate(dot(w, normalize(v + lamp.direction))), 120.0) * 0.6 * (1.0 - snow));
                        }
                    LIGHT_LOOP_END
                }
                #endif
                color += albedo * (BwmLampLight(i.positionWS, w, 0.45) + BwmGlowLight(i.positionWS, w, 0.45));
                return half4(MixFog(color, i.at.w), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "GBufferDepth"
            Tags { "LightMode" = "UniversalGBuffer" "UniversalMaterialType" = "Unlit" }      // depth, normal and colour: BwmGBuffer.hlsl
            ZWrite On
            ColorMask 0 3
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BwmGBuffer.hlsl"
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 at : TEXCOORD1; half4 color : COLOR; };
            V Vert(A v) { V o; float3 p = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(p); o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.at = lerp(p, v.positionOS.xyz + 40.0, _Local) / max(_Scale, 0.01); o.color = v.color; return o; }
            BwmGBufferOut Frag(V i, bool front : SV_IsFrontFace)
            {
                float snow = IceSnow(normalize(i.normalWS + 1e-6), i.color.a, i.at);
                return BwmGBuffer(i.normalWS, front, lerp(lerp(_Deep.rgb, _Pale.rgb, 0.5) * i.color.rgb, half3(0.84, 0.88, 0.94), snow));
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull Back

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
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
}
