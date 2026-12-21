// The covered bridge's moving walkways (the user, 2026-12-21: "Have the bridge function as a two-way conveyer belt
// (like an Airport's accelerators for folks walking around)"). Nothing moves: the belt is a strip drawn on the bridge's
// deck, and this shader runs a tread along it at the speed Winter Walk's Walkway.cs carries its riders at.
//
// A belt speeds up over its first metres and slows over its last, so its tread cannot simply scroll: a pattern that
// slid along at one speed would tear away from the riders' feet at the ends. Each vertex carries in uv.y the TIME a
// point of the belt takes to come there from the belt's start (the island's build integrates 1 / speed along it), and
// the pattern is drawn in that time less the clock: every pallet then moves at the belt's own speed where it is, short
// where the belt creeps and drawing out as it gathers speed, as the pallets of an accelerating walkway do.
//
// What rides the belt passes slowly: one pallet every _Period (0.15 s: seven a second). The first tread had fine ribs
// across it, twenty a second, and at the 30 frames a second of a test run (and the 35 to 47 of a laptop on the isle)
// each moved two thirds of its spacing a frame: the belt was seen running backwards. So the fine grooves run ALONG
// the belt, as a real pallet's do (they slide along themselves and show no speed at all), and only the seams between
// pallets, a chevron on every second one, the candy stripes along the edges and the chasing lights' pulse say which
// way and how fast it goes.
//
//   uv.x   across the belt, 0 at its edge by the bridge's middle to 1 at the wall's
//   uv.y   seconds from the belt's start (see above)
//   uv1.x  what it is: 0 the belt's tread, 1 a chasing light (unlit, bright; a pulse runs along them with the belt),
//          2 plain (the vertex colour, lit)
//   colour the surface's colour (tread: its rubber; light: the bulb)
// The clock is Winter Walk's (_BwmBeltClock: the game's own time kept small, so that hours into a session it still
// holds its thousandths); without the plugin, the game's.
// Lit as BWM/Snowy lights a face under cover: the sun with its shadow, the sky's shade, lamps, Christmas lights.
Shader "BWM/Belt"
{
    Properties
    {
        _ShadeColor ("Shade", Color) = (0.50, 0.60, 0.85, 1)
        _Period ("Seconds a pallet takes to pass", Float) = 0.15
        _Grooves ("Grooves along the tread, across its width", Float) = 28
        _Stripe ("Candy stripe along the edges (share of the width)", Range(0, 0.3)) = 0.085
        _StripeA ("Stripe colour", Color) = (0.72, 0.08, 0.07, 1)
        _StripeB ("Stripe's other colour", Color) = (0.9, 0.88, 0.84, 1)
        _Chevron ("Chevron colour", Color) = (0.82, 0.78, 0.62, 1)
        _Glow ("Chasing lights' brightness (at night; less by day)", Range(0, 8)) = 3.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ShadeColor;
            float _Period;
            float _Grooves;
            float _Stripe;
            half4 _StripeA;
            half4 _StripeB;
            half4 _Chevron;
            float _Glow;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader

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

            float _BwmBeltClock;      // Winter Walk's clock for the tread (0: no plugin)
            float _BwmNight;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 uvk : TEXCOORD2;      // across, seconds, kind
                float fogFactor : TEXCOORD3;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uvk = float3(v.uv, v.uv1.x);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.color = v.color;
                return o;
            }

            // a line of the given half-width about the middle of each cell of 'x', smoothed over a pixel ('w': how much x
            // changes across one); fades to its mean where the cells are finer than the pixels (no moire far down the bridge)
            float Lines(float x, float halfWidth, float w)
            {
                float d = abs(frac(x) - 0.5);
                float sharp = 1.0 - smoothstep(halfWidth - w, halfWidth + w, d);
                return lerp(sharp, halfWidth * 2.0, saturate(w * 2.0 - 0.6));
            }

            // value noise that comes round again after 'periodY' cells along y (the tread's grain rides the belt, and the
            // belt's clock comes round: see Frag)
            float RoundNoise(float2 p, float periodY)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float y0 = c.y - periodY * floor(c.y / periodY), y1 = (c.y + 1.0) - periodY * floor((c.y + 1.0) / periodY);
                float a = BwmHash21(float2(c.x, y0)), b = BwmHash21(float2(c.x + 1.0, y0)), d = BwmHash21(float2(c.x, y1)), e = BwmHash21(float2(c.x + 1.0, y1));
                return lerp(lerp(a, b, f.x), lerp(d, e, f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float kind = i.uvk.z;
                // The pattern rides the belt: its time less the clock, counted in pallets. Everything drawn comes round
                // within six pallets (a chevron every second, a stripe every second, a pulse of light every sixth), so the
                // clock is taken round that.
                float period = max(_Period, 1e-3);
                float clock = _BwmBeltClock > 0.0 ? _BwmBeltClock : _Time.y;
                float pallets = (i.uvk.y - fmod(clock, period * 6.0)) / period;
                float across = i.uvk.x;
                // (how fast each changes across a pixel, taken here: not inside the branches below)
                float wPallets = max(fwidth(i.uvk.y) / period, 1e-5), wAcross = max(fwidth(across), 1e-5);

                if (kind > 0.5 && kind < 1.5)
                {
                    // a chasing light: a pulse runs down the row with the belt, each bulb glowing on a little between;
                    // by day they are studs that barely shine
                    float beat = frac(pallets / 6.0);
                    float pulse = saturate(1.0 - abs(beat - 0.5) * 3.2);
                    pulse = pulse * pulse * (3.0 - 2.0 * pulse);
                    return half4(i.color.rgb * _Glow * lerp(0.4, 1.0, saturate(_BwmNight)) * (0.16 + 0.84 * pulse), 1);
                }

                float3 positionWS = i.positionWS;
                float3 n = normalize(i.normalWS);
                float3 albedo = i.color.rgb;
                if (kind < 0.5)
                {
                    // the tread: fine grooves along it, a dark seam between pallets, a chevron on every second pallet
                    // pointing the way it runs, a little grain streaked along it; candy stripes slanting along both edges
                    float groove = Lines(across * _Grooves, 0.2, wAcross * _Grooves);
                    float seam = Lines(pallets + 0.5, 0.035, wPallets);
                    float grain = RoundNoise(float2(across * 41.0, pallets * 2.0), 12.0) * 0.6 + RoundNoise(float2(across * 113.0, pallets * 4.0), 24.0) * 0.4;
                    albedo *= (1.0 - 0.42 * groove) * (1.0 - 0.75 * seam) * (0.84 + 0.32 * grain);
                    // (the chevron: a V open towards where the pallet came from, its point ahead)
                    float along = frac(pallets), fromMiddle = abs(across - 0.5);
                    float second = step(0.5, frac(floor(pallets) * 0.5));
                    float lineAt = 0.72 - fromMiddle * 1.3;
                    float chevron = (1.0 - smoothstep(0.045 - wPallets, 0.045 + wPallets, abs(along - lineAt))) * (1.0 - smoothstep(0.27, 0.27 + wAcross * 1.5, fromMiddle)) * second;
                    chevron *= saturate(1.5 - wPallets * 4.0);
                    albedo = lerp(albedo, _Chevron.rgb * (0.85 + 0.3 * grain), chevron * 0.8);
                    float fromEdge = min(across, 1.0 - across);
                    float band = 1.0 - smoothstep(_Stripe - wAcross, _Stripe + wAcross, fromEdge);
                    float slant = pallets * 0.5 + (across < 0.5 ? across : -across) / max(_Stripe, 1e-3) * 0.7;
                    float stripe = Lines(slant, 0.25, wPallets * 0.5 + wAcross / max(_Stripe, 1e-3) * 0.7);
                    float3 candy = lerp(_StripeB.rgb, _StripeA.rgb, stripe) * (0.9 + 0.2 * grain);
                    albedo = lerp(albedo, candy, band);
                    // a dark joint between the tread and its stripe
                    albedo *= 1.0 - 0.6 * (1.0 - smoothstep(0.0, wAcross * 1.5 + 0.004, abs(fromEdge - _Stripe)));
                }

                Light sun = BwmSun(positionWS);
                float lit = saturate(dot(n, sun.direction) * 0.65 + 0.35) * sun.shadowAttenuation;
                float3 ambient = SampleSH(n);
                float3 color = albedo * _ShadeColor.rgb * BwmShadeLight(ambient, 0.16) + albedo * sun.color * lit;

                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        if (!BwmIsLampLight(lightIndex) && !BwmIsGlowLight(lightIndex))
                        {
                            Light lamp = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
                            color += albedo * lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation * saturate(dot(n, lamp.direction) * 0.65 + 0.35));
                        }
                    LIGHT_LOOP_END
                }
                #endif
                color += albedo * (BwmLampLight(positionWS, n, 0.35) + BwmGlowLight(positionWS, n, 0.35));

                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // The game renders deferred and URP copies depth before our forward passes draw: this pass puts the
        // surface into the depth buffer during the GBuffer pass, so the fog and other depth effects do not see through it
        Pass
        {
            Name "GBufferDepth"
            Tags { "LightMode" = "UniversalGBuffer" "UniversalMaterialType" = "Unlit" }      // depth, normal and a plain albedo: BwmGBuffer.hlsl
            ZWrite On
            ColorMask 0 3

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BwmGBuffer.hlsl"
            BwmGBufferVaryings Vert(BwmGBufferAttributes v) { return BwmGBufferVert(v); }
            BwmGBufferOut Frag(BwmGBufferVaryings i, bool front : SV_IsFrontFace) { return BwmGBuffer(i.normalWS, front, half3(0.16, 0.2, 0.17)); }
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

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
