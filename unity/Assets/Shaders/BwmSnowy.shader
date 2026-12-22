// Anything on the Winter Isle that is not snow itself: trees, rocks, posts, walls, props. Made for this edition.
// The mesh's vertex colour is the surface colour. Snow settles on whatever faces up: the more a surface faces
// the sky, the whiter it is, with a ragged edge so the snow line is not a ruler line. Shadows go blue, as on
// the snow ground, so the whole island shares one light. Lit by the sun (with shadows) and by lamps; casts shadows.
// The snow on it comes and goes with the weather (since 2026-11-30): it thins in patches and goes in a thaw as the firs'
// does, and turns old (greyer, wet) as the ground's does (BwmCover.hlsl); it thins on neither things made of snow (a snow
// line below 0) nor _Surface 0. Drifts (_Drift) sink as they melt, stand taller after storms and part where walkers go through them;
// scatter (_Bury) is buried by new snow and flattened in tracks.
Shader "BWM/Snowy"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _SnowColor ("Snow", Color) = (0.94, 0.96, 1, 1)
        _ShadeColor ("Shade", Color) = (0.50, 0.60, 0.85, 1)
        _SnowShade ("Snow in shade", Color) = (0.58, 0.70, 0.93, 1)
        _SnowLine ("Snow line (0 = everything, 1 = only flat tops)", Range(0, 1)) = 0.55
        _SnowEdge ("Snow edge softness", Range(0.01, 0.5)) = 0.12
        _SnowNoise ("Snow edge raggedness", Range(0, 1)) = 0.35
        _Through ("Light through thin things (dry grass)", Range(0, 1)) = 0
        [NoScaleOffset] _StoneTex ("Dressed stone (0.5 = as painted; tools/stonetex.py)", 2D) = "gray" {}
        _StoneAmount ("Stone texture (0 = plain colour)", Range(0, 1)) = 0
        _StoneScale ("Stone texture's size in metres", Float) = 4
        _StoneShade ("Shade on stone (the snow's blue reads lilac on grey stone)", Color) = (0.62, 0.66, 0.78, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull (2 back for solids, 0 off for blades)", Float) = 2
        _Surface ("Its snow comes and goes with the weather (0: painted on)", Range(0, 1)) = 1
        _Drift ("A drift: sinks as it melts, grows in storms, parts under walkers (uv1: height, height here, middle x, z)", Range(0, 1)) = 0
        _Bury ("Buried by new snow and flattened in tracks (drawn instanced: its origin is its root)", Range(0, 1)) = 0
        _Char ("Burnt (Winter Walk sets it on a building alight: how far, flames, its foot, 1 / its height)", Vector) = (0, 0, 0, 0)      // (fire)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half4 _SnowColor;
            half4 _ShadeColor;
            half4 _SnowShade;
            float _SnowLine;
            float _SnowEdge;
            float _SnowNoise;
            float _Through;
            float _StoneAmount;
            float _StoneScale;
            half4 _StoneShade;
            float _Surface;
            float _Drift;
            float _Bury;
            float4 _Char;      // (fire) BwmBurn.hlsl's BwmCharOn
        CBUFFER_END
        TEXTURE2D(_StoneTex); SAMPLER(sampler_StoneTex);

        // Dressed stone laid on in world metres from three sides (courses run level whichever way a wall faces)
        float StoneAt(float3 positionWS, float3 n)
        {
            float3 w = pow(abs(n), 4.0);
            w /= (w.x + w.y + w.z + 1e-5);
            float s = SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, positionWS.zy / _StoneScale).r * w.x
                    + SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, positionWS.xz / _StoneScale).r * w.y
                    + SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, positionWS.xy / _StoneScale).r * w.z;
            return lerp(1.0, s * 2.0, _StoneAmount);
        }

        float Hash31(float3 p)
        {
            p = frac(p * float3(0.1031, 0.1030, 0.0973));
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float Noise3(float3 p)
        {
            float3 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(
                lerp(lerp(Hash31(i), Hash31(i + float3(1, 0, 0)), f.x), lerp(Hash31(i + float3(0, 1, 0)), Hash31(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(Hash31(i + float3(0, 0, 1)), Hash31(i + float3(1, 0, 1)), f.x), lerp(Hash31(i + float3(0, 1, 1)), Hash31(i + float3(1, 1, 1)), f.x), f.y),
                f.z);
        }

        #include "BwmCover.hlsl"
        #include "BwmTrail.hlsl"
        float _BwmSnowDebug;      // for tests (Winter Walk's TreeSnow.Debug): a drift drawn as red = trodden, green = melted, blue = its height
        // Where a point of it stands now (every pass, so its shadow and depth move too). 'state': how far walkers have
        // pressed it down (0..1), its height above the ground (m), how far into the ground a melting drift's edge is broken
        // up (m), and how far melted it is (0..1)
        float3 BwmSnowyPlace(float3 positionOS, float4 uv1, out float4 state)
        {
            float3 p = TransformObjectToWorld(positionOS);
            float trodden = 0.0;
            state = float4(0.0, 1.0, 0.0, 0.0);
            if (_Drift > 0.5)
            {
                // a drift sinks whole into the ground as it melts (so it is lower and smaller round), stands taller after
                // storms, and where walkers went through it is pressed down under the ground's tracks
                float tall = uv1.x, lift = uv1.y;
                float left = BwmCover2At(float3(uv1.z, 0.0, uv1.w)).y;
                float ground = p.y - lift;
                float melted = 1.0 - min(left, 1.0);
                // (it slumps as well as sinking: old snow lies flatter)
                float up = lift * max(left, 1.0) * (1.0 - 0.45 * melted) - (tall + 0.05) * 0.6 * melted;
                // (beside a track the drift slumps towards it: the trench's walls lean, they do not stand sheer)
                // (nearly to the ground at the track itself: what is left standing at the cut is a low crumbled lip, not
                // a sliced wall, as it was at 0.55 until 2026-11-30)
                trodden = BwmTrodden(p.xz, 1.1);
                if (up > 0.0) up *= 1.0 - 0.93 * trodden * trodden * (3.0 - 2.0 * trodden);
                p.y = ground + up;
                state = float4(trodden, up, 0.03 + 0.26 * melted + 0.08 * trodden, melted);
            }
            else if (_Bury > 0.5)
            {
                // scatter: sunk into new snow (its root is its origin), and flattened where it was walked on
                float4x4 m = GetObjectToWorldMatrix();
                float3 origin = float3(m._m03, m._m13, m._m23);
                float fresh = BwmCoverAt(origin).y * 0.001;
                trodden = BwmTroddenPoint(origin.xz);
                p.y = origin.y + (p.y - origin.y) * (1.0 - 0.7 * trodden) - fresh * 0.9 - 0.03 * trodden;
                state.x = trodden;
            }
            return p;
        }
        // A drift thins out raggedly where it meets the ground, the more the further it has melted: the snow round it
        // shows in patches as the ground's thin snow does (a smooth white edge read as a plastic slab on the heath)
        void BwmDriftClip(float3 positionWS, float4 state)
        {
            if (_Drift < 0.5) return;
            // (at the scales of the ground's own bare patches: BWM/Snow's 'patchy')
            float n = Noise3(positionWS * 0.9 + 5.0) * 0.4 + Noise3(positionWS * 2.9 + 3.7) * 0.35 + Noise3(positionWS * 11.0) * 0.25;
            // (and crumbles at its very edge, in grains: the snow goes thin before it stops)
            float crumb = Noise3(positionWS * 23.0 + 1.3) * 0.6 + Noise3(positionWS * 57.0) * 0.4;
            clip(state.y - state.z * n - (0.012 + 0.25 * state.z) * crumb);
            // Where anyone has walked or skied through it the drift is cut away, pixel by pixel, to the track's own
            // width and a little more with a ragged edge: a trench through the drift with walls of snow (the drift is
            // drawn two-sided), the ground's track on its floor. (Until 2026-11-30 only the mesh's points that the
            // track touched were pushed down: a notch a hand wide that nobody could see; the user: "walking through the
            // mounds of snow still doesn't disrupt them".)
            // (cut along a blurred edge with broad and fine noise, so the lip wanders and crumbles)
            float cut = BwmTrodSoft(positionWS.xz, 0.42);
            clip(0.34 + (n - 0.5) * 0.4 + (crumb - 0.5) * 0.16 - cut);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing      // the island's grass, sticks and stones are drawn instanced (winterwalk/Scatter.cs)
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "BwmSunShadowKeywords.hlsl"      // the sun's shadow, the same at every quality setting (BwmSunShadow.hlsl)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmSnowCommon.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            #include "BwmBurn.hlsl"      // (fire) a building alight chars as it burns

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float4 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float4 weather : TEXCOORD3;      // the surface snow there (0..1), new snow (m), how wet the snow is, how trodden
                float4 drift : TEXCOORD4;        // BwmSnowyPlace's state
                half4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4 state;
                float3 positionWS = BwmSnowyPlace(v.positionOS.xyz, v.uv1, state);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.positionWS = positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                float3 c2 = BwmCover2At(positionWS);
                o.weather = float4(c2.x, BwmCoverAt(positionWS).y * 0.001, c2.z, state.x);
                o.drift = state;
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                float3 positionWS = i.positionWS;
                BwmDriftClip(positionWS, i.drift);
                if (_BwmSnowDebug > 0.5 && _Drift > 0.5) return half4(i.drift.x, i.drift.w, saturate(i.drift.y * 2.0), 1);
                float3 n = normalize(i.normalWS) * (frontFace ? 1.0 : -1.0);

                // Snow on what faces up, with a ragged edge that follows the snow's own relief (the same maps as the
                // ground's, at the size of a roof or a post's cap)
                float3 viewVector = GetWorldSpaceViewDir(positionWS);
                float viewDistance = length(viewVector);
                float3 v = viewVector / max(viewDistance, 1e-4);
                BwmSnowDetail detail = BwmSnowDetailOn(positionWS, viewDistance, 5.0);
                float ragged = (Noise3(positionWS * 3.1) - 0.5) * _SnowNoise + (detail.cavity - 0.5) * 0.2 * _SnowNoise;
                // (a vertex colour with no alpha is a face under cover, which takes no snow: a coach's floor and benches
                // under its roof, a cabin's. Kit.Dry makes one. Snow lay on them as on any face that looks up.)
                float snow = smoothstep(_SnowLine - _SnowEdge, _SnowLine + _SnowEdge, n.y + ragged) * step(0.02, i.color.a);
                // the snow on it as the weather leaves it (BwmCover.hlsl): it goes in patches in a thaw, as the firs' does,
                // and comes back under snowfall; not on what is made of snow (a snow line below 0) or painted (_Surface 0)
                if (_Surface > 0.5 && _SnowLine >= 0.0) snow *= BwmSnowBreakup(positionWS, viewDistance, saturate(i.weather.x * 1.15));
                float3 albedo = i.color.rgb * _Tint.rgb;
                float3 shadeColor = _ShadeColor.rgb;
                if (_StoneAmount > 0.001) { albedo *= StoneAt(positionWS, n); shadeColor = _StoneShade.rgb; }
                float3 ember = BwmCharOn(_Char, positionWS, viewDistance, albedo, snow);      // (fire) char creeping over a building alight, the snow gone ahead of it

                Light sun = BwmSun(positionWS);
                float towards = dot(n, sun.direction);
                float wrap = saturate(max(towards, -towards * _Through) * 0.65 + 0.35);      // a blade of grass is lit from behind too
                float lit = wrap * sun.shadowAttenuation;
                float3 ambient = SampleSH(n);
                float3 shade = albedo * shadeColor * BwmShadeLight(ambient, 0.16);
                float3 color = shade + albedo * sun.color * lit;      // sunlight adds to the sky's light
                // the snow itself, lit as all the island's snow is (BwmSnowCommon)
                // (old snow is a little greyer, melting snow glistens)
                float aged = BwmSnowAge(i.weather.x), wetSnow = max(i.weather.z, aged * 0.6);
                float3 snowLit = BwmSnowOn(_SnowColor.rgb, _SnowShade.rgb, positionWS, n, v, viewDistance, detail, sun.direction, sun.color, sun.shadowAttenuation, 1.0) * (1.0 - 0.06 * wetSnow) * lerp(1.0, 0.92, aged)
                    + BwmWetGlint(n, v, sun.direction, sun.color, sun.shadowAttenuation, wetSnow);
                color = lerp(color, snowLit, snow);
                if (_Drift > 0.5)
                {
                    // the trench's walls: the drift's inside (seen from behind) and its edge by the cut, broken and in shade
                    float byCut = smoothstep(0.04, 0.34, BwmTrodSoft(positionWS.xz, 0.42));
                    color *= (frontFace ? 1.0 : 0.8) * (1.0 - 0.13 * byCut * (0.6 + 0.8 * Noise3(positionWS * 9.0)));
                }
                if (_Drift > 0.5)
                {
                    // a melting drift is old snow: greyer, with grit and needles in it
                    // (fine and sparse: at a few centimetres round spots read as a leopard's coat)
                    float grit = smoothstep(0.78, 0.9, Noise3(positionWS * 61.0)) * 0.45 + smoothstep(0.8, 0.92, Noise3(positionWS * 137.0 + 4.0)) * 0.35;
                    color *= lerp(1.0, 0.88, i.drift.w) * (1.0 - grit * saturate(i.drift.w * 1.6) * saturate(1.0 - viewDistance / 25.0));
                }
                albedo = lerp(albedo, _SnowColor.rgb, snow);      // for the lamps

                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        if (!BwmIsLampLight(lightIndex) && !BwmIsGlowLight(lightIndex))      // (the island's lamps and Christmas lights come from globals, below: no four to an object)
                        {
                            Light lamp = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
                            color += albedo * lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation * saturate(dot(n, lamp.direction) * 0.65 + 0.35));
                        }
                    LIGHT_LOOP_END
                }
                #endif
                color += albedo * (BwmLampLight(positionWS, n, 0.35) + BwmGlowLight(positionWS, n, 0.35));
                color += ember;      // (fire) the char's glowing edge, fire in its cracks

                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull [_Cull]
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float4 state;
                float3 positionWS = BwmSnowyPlace(v.positionOS.xyz, v.uv1, state);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirection = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirection = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        // The game renders deferred and URP copies depth before our forward passes draw: this pass puts the
        // surface into the depth buffer during the GBuffer pass, so the fog and other depth effects do not see through it

        Pass
        {
            Name "GBufferDepth"
            Cull [_Cull]
            Tags { "LightMode" = "UniversalGBuffer" "UniversalMaterialType" = "Unlit" }      // depth, normal and a plain albedo: BwmGBuffer.hlsl
            ZWrite On
            ColorMask 0 3

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "BwmGBuffer.hlsl"
            struct GAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct GVaryings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD7; float3 positionWS : TEXCOORD0; float4 drift : TEXCOORD1; half4 color : COLOR; };
            GVaryings Vert(GAttributes v)
            {
                GVaryings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = BwmSnowyPlace(v.positionOS.xyz, v.uv1, o.drift);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.color = v.color;
                return o;
            }
            BwmGBufferOut Frag(GVaryings i, bool front : SV_IsFrontFace) { 
                BwmDriftClip(i.positionWS, i.drift);
                float up = normalize(i.normalWS + 1e-6).y * (front ? 1.0 : -1.0);
                half snow = smoothstep(_SnowLine - _SnowEdge, _SnowLine + _SnowEdge, up) * step(0.02, i.color.a);      // (as the lit pass, without its ragged edge)
                return BwmGBuffer(i.normalWS, front, lerp(i.color.rgb * _Tint.rgb, half3(0.84, 0.88, 0.94), snow));
            }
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
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float4 drift : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionWS = BwmSnowyPlace(v.positionOS.xyz, v.uv1, o.drift); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            half4 Frag(Varyings i) : SV_Target { BwmDriftClip(i.positionWS, i.drift); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float4 drift : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = BwmSnowyPlace(v.positionOS.xyz, v.uv1, o.drift);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { BwmDriftClip(i.positionWS, i.drift); return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
