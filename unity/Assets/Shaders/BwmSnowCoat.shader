// Snow on the players (Winter Walk's SnowCoat, 2026-12-13; the user: "further improving players' interactions with the
// snow to make it more dynamic and life like"). The game's players are built of rigid balls (a head, a torso, a bottom,
// two hands) and two feet, each its own mesh; Winter Walk draws each part a second time with this, from the part's own
// place, where snow lies on it. What lies there it works out itself for every player it sees (nothing is sent): three
// patches, each a direction in the part's own frame (so the snow stays where it landed as the part turns) and a load:
//   _CoatTop:  snowfall settled on whatever faced up while it fell, and what a fir dropped on the player;
//   _CoatSide: snow a blizzard plastered on the side that faced the wind;
//   _CoatLow:  snow the part was pressed into (a seat in the snow, a hand on it) or waded through (the feet in powder).
// Where a patch lies the snow has its own thickness, the part's surface pushed out along its normal, lumpy and ragged at
// its edge; the more load, the further down from the patch's middle it reaches. Lit as all the island's snow is
// (BwmSnowCommon). Where no snow lies the pass draws nothing.
Shader "BWM/SnowCoat"
{
    Properties
    {
        _SnowColor ("Snow", Color) = (0.94, 0.96, 1, 1)
        _ShadeColor ("Shade", Color) = (0.58, 0.70, 0.93, 1)
        _CoatTop ("Top patch: direction (object), load", Vector) = (0, 1, 0, 0)
        _CoatSide ("Windward patch: direction (object), load", Vector) = (1, 0, 0, 0)
        _CoatLow ("Pressed patch: direction (object), load", Vector) = (0, -1, 0, 0)
        _CoatInfo ("x thickness at full load (m), y seed, z reach of the pressed patch (0 a cap .. 1 nearly all), w wetness", Vector) = (0.03, 0, 0.3, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+45" }

        Pass
        {
            Name "Coat"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS      // torches, room lights: as the ground takes them
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "BwmSunShadowKeywords.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmSnowCommon.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SnowColor;
                half4 _ShadeColor;
                float4 _CoatTop;
                float4 _CoatSide;
                float4 _CoatLow;
                float4 _CoatInfo;
            CBUFFER_END

            float CoatHash(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }
            float CoatNoise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(CoatHash(i), CoatHash(i + float3(1, 0, 0)), f.x), lerp(CoatHash(i + float3(0, 1, 0)), CoatHash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(CoatHash(i + float3(0, 0, 1)), CoatHash(i + float3(1, 0, 1)), f.x), lerp(CoatHash(i + float3(0, 1, 1)), CoatHash(i + float3(1, 1, 1)), f.x), f.y),
                    f.z);
            }

            // How far down from a patch's middle its snow reaches: a cap round the middle when there is little, past the
            // middle's equator when there is a lot ('reach' widens it further: the feet in powder are caked all over)
            float CoatLine(float load, float reach) { return lerp(0.97, lerp(0.05, -0.75, reach), pow(saturate(load), 0.6)); }

            // One patch at a point: x how much of it covers the point (0..1, before the edge's raggedness), y its thickness
            // (a share of the full), z how far inside its edge the point is (below 0: outside it). 'rough' is how ragged its
            // edge is: the wind plasters snow on in clumps, falling snow lies in a cap
            float3 CoatPatch(float4 patch, float3 n, float ragged, float reach, float rough)
            {
                if (patch.w <= 0.003) return float3(0.0, 0.0, -9.0);
                float3 d = patch.xyz;
                float l = dot(d, d);
                if (l < 1e-6) return float3(0.0, 0.0, -9.0);
                float c = dot(n, d * rsqrt(l));
                float line_ = CoatLine(patch.w, reach);
                float over = c + (ragged - 0.5) * rough - line_;
                float cover = smoothstep(-0.05, 0.07, over);
                float thick = saturate(over / max(0.2, 1.0 - line_)) * patch.w;
                return float3(cover, thick, over);
            }

            // Separate flakes and crumbs stuck beyond a patch's edge (snow never ends in a clean line): cells of about a
            // centimetre, each holding a crumb by a chance that falls away over the last 0.25 outside the edge, more of them
            // the more snow there is
            float CoatSprinkle(float3 pm, float over, float load)
            {
                if (over > 0.0 || over < -0.3 || load < 0.02) return 0.0;
                float3 q = pm * 95.0;
                float3 cell = floor(q), f = frac(q) - 0.5;
                float h = CoatHash(cell + 17.31), size = lerp(0.18, 0.42, CoatHash(cell + 4.7));
                float chance = saturate(1.0 + over / 0.25) * saturate(load * 1.6) * 0.6;
                return smoothstep(size, size * 0.55, length(f)) * step(1.0 - chance, h);
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 normalOS : TEXCOORD2;
                float3 positionM : TEXCOORD3;      // the point in the part's own frame, in metres (the snow's pattern stays on the part)
                float fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 n = v.normalOS;
                if (dot(n, n) < 1e-10) n = float3(0.0, 1.0, 0.0);      // (a corner with no normal: a NaN here blooms into a disc)
                n = normalize(n);
                float scale = max(length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)), 1e-4);
                float3 pm = v.positionOS.xyz * scale;
                // pushed out by the snow's thickness here (smoothly: the pixel shader adds the lumps and the ragged edge)
                float ragged = CoatNoise(pm * 9.0 + _CoatInfo.y), clumps = CoatNoise(pm * 3.5 + _CoatInfo.y + 11.0);
                float3 a = CoatPatch(_CoatTop, n, ragged, 0.0, 0.42), b = CoatPatch(_CoatSide, n, lerp(ragged, clumps, 0.6), 0.15, 0.8), c = CoatPatch(_CoatLow, n, ragged, _CoatInfo.z, 0.5);
                float thick = max(a.y, max(b.y * 0.7, c.y * 0.8)) * _CoatInfo.x * (0.7 + 0.6 * CoatNoise(pm * 16.0 + 7.0));
                float3 positionOS = v.positionOS.xyz + n * (thick / scale);
                VertexPositionInputs p = GetVertexPositionInputs(positionOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                float3 nw = TransformObjectToWorldNormal(n);
                o.normalWS = dot(nw, nw) > 1e-10 ? nw : float3(0.0, 1.0, 0.0);
                o.normalOS = n;
                o.positionM = pm;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 nOS = normalize(i.normalOS);
                float3 pm = i.positionM;
                float ragged = CoatNoise(pm * 9.0 + _CoatInfo.y) * 0.55 + CoatNoise(pm * 24.0 + 3.1) * 0.3 + CoatNoise(pm * 61.0 + 5.7) * 0.15;
                float clumps = CoatNoise(pm * 3.5 + _CoatInfo.y + 11.0) * 0.6 + CoatNoise(pm * 13.0 + 2.2) * 0.4;
                float3 a = CoatPatch(_CoatTop, nOS, ragged, 0.0, 0.42), b = CoatPatch(_CoatSide, nOS, lerp(ragged, clumps, 0.6), 0.15, 0.8), c = CoatPatch(_CoatLow, nOS, ragged, _CoatInfo.z, 0.5);
                float cover = max(a.x, max(b.x, c.x));
                // (crumbly at its very edge: a fine grain eats into it where it is thin)
                cover *= smoothstep(0.15, 0.55, cover + (CoatNoise(pm * 140.0) - 0.5) * 0.5);
                // and crumbs stuck beyond it
                cover = max(cover, max(CoatSprinkle(pm, a.z, _CoatTop.w), max(CoatSprinkle(pm + 3.3, b.z, _CoatSide.w), CoatSprinkle(pm + 7.1, c.z, _CoatLow.w))));
                if (cover < 0.02) discard;

                float3 positionWS = i.positionWS;
                float3 n = normalize(i.normalWS);
                float3 viewVector = GetWorldSpaceViewDir(positionWS);
                float viewDistance = length(viewVector);
                float3 v = viewVector / max(viewDistance, 1e-4);
                // the snow's own lumps: its normal leans with the thickness's noise
                float3 bump = float3(CoatNoise(pm * 30.0 + 1.3), CoatNoise(pm * 30.0 + 8.1), CoatNoise(pm * 30.0 + 4.7)) - 0.5;
                n = normalize(n + bump * 0.5);
                BwmSnowDetail detail;
                detail.tilt = float2(0.0, 0.0);
                detail.cavity = 0.5 + (ragged - 0.5) * 0.6;
                detail.flats = 0.0;
                Light sun = BwmSun(positionWS);
                float wet = saturate(_CoatInfo.w);
                float3 color = BwmSnowOn(_SnowColor.rgb, _ShadeColor.rgb, positionWS, n, v, viewDistance, detail, sun.direction, sun.color, sun.shadowAttenuation, 1.0)
                    * lerp(0.9, 1.0, saturate(cover)) * (1.0 - 0.08 * wet)
                    + BwmWetGlint(n, v, sun.direction, sun.color, sun.shadowAttenuation, wet);
                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        if (!BwmIsLampLight(lightIndex) && !BwmIsGlowLight(lightIndex))      // (the island's lamps and Christmas lights come from globals, below)
                        {
                            Light lamp = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
                            color += _SnowColor.rgb * lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation * saturate(dot(n, lamp.direction) * 0.7 + 0.3));
                        }
                    LIGHT_LOOP_END
                }
                #endif
                color += _SnowColor.rgb * (BwmLampLight(positionWS, n, 0.3) + BwmGlowLight(positionWS, n, 0.3));
                color = MixFog(color, i.fogFactor);
                return half4(color, saturate(cover));
            }
            ENDHLSL
        }
    }
}
