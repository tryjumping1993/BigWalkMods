// The coal mine's rock, timber and track, the railway's tunnels, and the Crystal Cavern's rock. Made for this edition.
// Nothing from the sky reaches underground, so this takes no sun and no sky light: the lamps' light is worked out
// when the mine is built and stored in the vertex colour (rock colour times light). A little grain from the world
// position keeps the rock from looking like flat paint. For the coal mine this is only what it falls back to: in the game
// Winter Walk gives its rock the game's own tunnel material (MineDriver), which the same colours tint.
//
// Since 2026-12-21 the Crystal Cavern's rock (_Live 1) is lit live by its seven great crystals and its heart: their light
// is left out of the vertex colours (CrystalCavernPuzzle.Lit) and added here a pixel at a time by the bake's own rule, each
// times how lit it is now (Winter Walk's CrystalDriver: _BwmCaveLitA/B). Until then "a great crystal that is shot out goes
// dark while its glow stays on the rock": the room did not notice the puzzle. Now a crystal shot out takes its colour off
// the walls round it, a wrong shot brings all seven back in a swell, and winning turns the heart up and the chamber with it.
// Where each stands is in the material (the cavern never moves), so without Winter Walk all are lit, as it was built.
// With them come the rock's relief (ridged noise bent into the normal), a damp sheen and flecks in the stone that catch
// the strongest crystal's light as the eye passes, and a ring of light through the rock from where a lance strikes
// (_BwmCavePing). With _Live 0 (the mine, the railway's tunnels) nothing is changed.
Shader "BWM/Mine"
{
    Properties
    {
        _Glow ("Lamp glow", Range(0, 8)) = 2.4
        _Grain ("Rock grain", Range(0, 1)) = 0.35
        _Live ("Lit live by the crystals below (the Crystal Cavern)", Range(0, 1)) = 0
        _Relief ("The rock's relief", Range(0, 2)) = 0
        _Sheen ("Damp sheen from the strongest crystal", Range(0, 2)) = 0
        _Fleck ("Flecks that catch its light", Range(0, 2)) = 0
        _CaveLamp0 ("Crystal 1: where (world) and its range", Vector) = (0, 0, 0, 0)
        _CaveLamp1 ("Crystal 2", Vector) = (0, 0, 0, 0)
        _CaveLamp2 ("Crystal 3", Vector) = (0, 0, 0, 0)
        _CaveLamp3 ("Crystal 4", Vector) = (0, 0, 0, 0)
        _CaveLamp4 ("Crystal 5", Vector) = (0, 0, 0, 0)
        _CaveLamp5 ("Crystal 6", Vector) = (0, 0, 0, 0)
        _CaveLamp6 ("Crystal 7", Vector) = (0, 0, 0, 0)
        _CaveLamp7 ("The heart", Vector) = (0, 0, 0, 0)
        _CaveCol0 ("Crystal 1: colour times power", Vector) = (0, 0, 0, 0)
        _CaveCol1 ("Crystal 2", Vector) = (0, 0, 0, 0)
        _CaveCol2 ("Crystal 3", Vector) = (0, 0, 0, 0)
        _CaveCol3 ("Crystal 4", Vector) = (0, 0, 0, 0)
        _CaveCol4 ("Crystal 5", Vector) = (0, 0, 0, 0)
        _CaveCol5 ("Crystal 6", Vector) = (0, 0, 0, 0)
        _CaveCol6 ("Crystal 7", Vector) = (0, 0, 0, 0)
        _CaveCol7 ("The heart", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Glow;
            float _Grain;
            float _Live;
            float _Relief;
            float _Sheen;
            float _Fleck;
            float4 _CaveLamp0, _CaveLamp1, _CaveLamp2, _CaveLamp3, _CaveLamp4, _CaveLamp5, _CaveLamp6, _CaveLamp7;
            float4 _CaveCol0, _CaveCol1, _CaveCol2, _CaveCol3, _CaveCol4, _CaveCol5, _CaveCol6, _CaveCol7;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Mine"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            // From Winter Walk (CrystalDriver.cs), for the cavern's rock:
            float4 _BwmCaveLitA, _BwmCaveLitB;      // how lit each great crystal is now, 1 to 4 and 5 to 7 with the heart: 1 + its share (1: out); 0: not said, lit
            float4 _BwmCavePing;                    // xyz where a lance struck (world); w seconds since (0: none)
            float4 _BwmCaveTune;                    // live: x relief, y sheen and flecks, z the ring; each times the material's, 0 reads as 1

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float3 MineHash33(float3 p)      // (BwmSnowCommon.hlsl's BwmHash33: this shader does not include it)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            // One great crystal's light on the rock at p facing nb, by the rule the cavern's bake uses for every other crystal
            // (CrystalCavernPuzzle.Lit: keep the two alike), times how lit it is now; and the strongest of them remembered
            void CaveLamp(float4 lamp, float4 col, float lit, float3 p, float3 nb, inout float3 sum, inout float3 best, inout float3 bestDir, inout float bestW)
            {
                float range = lamp.w;
                float3 to = lamp.xyz - p;
                float d2 = dot(to, to);
                if (range > 0.0 && lit > 0.0 && d2 < range * range)
                {
                    float d = sqrt(d2);
                    float s = saturate(1.0 - d / range);
                    s = s * s * (3.0 - 2.0 * s);
                    float3 e = col.rgb * (lit * s / (1.0 + d2 / (range * range * 0.045)));
                    float3 l = to / max(d, 0.01);
                    sum += e * max(0.22, dot(nb, l));
                    float weight = dot(e, float3(0.3, 0.5, 0.2));
                    if (weight > bestW) { bestW = weight; best = e; bestDir = l; }
                }
            }
            float CaveShare(float said) { return said > 0.0 ? said - 1.0 : 1.0; }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float grain = Noise(i.positionWS * 3.1) * 0.6 + Noise(i.positionWS * 11.0) * 0.4;
                float3 rock = i.color.rgb * (1.0 - _Grain + _Grain * 2.0 * grain);
                float3 toEye = GetWorldSpaceViewDir(i.positionWS);
                float far = length(toEye);
                float3 v = toEye / max(far, 1e-4);
                // The rock's relief, as a height: ridges half a metre apart and two finer sizes, each left out where it would be
                // smaller than a pixel. (Worked out, and its differences across the screen taken, before the branch below.)
                float h = (1.0 - abs(2.0 * Noise(i.positionWS * 1.7) - 1.0)) * 0.6 + Noise(i.positionWS * 5.3) * (0.3 * saturate(1.5 - far / 30.0)) + Noise(i.positionWS * 13.0) * (0.1 * saturate(1.0 - far / 14.0));
                float3 dpx = ddx(i.positionWS), dpy = ddy(i.positionWS);
                float hx = ddx(h), hy = ddy(h);
                if (_Live > 0.5)
                {
                    float3 n = dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0);
                    if (!front) n = -n;
                    float reliefTune = _BwmCaveTune.x > 0.0 ? _BwmCaveTune.x : 1.0, shineTune = _BwmCaveTune.y > 0.0 ? _BwmCaveTune.y : 1.0, ringTune = _BwmCaveTune.z > 0.0 ? _BwmCaveTune.z : 1.0;

                    // bent into the normal without tangents (Mikkelsen's surface gradient, from the screen's own differences)
                    float relief = _Relief * reliefTune * saturate(1.5 - far / 40.0);
                    float3 r1 = cross(dpy, n), r2 = cross(n, dpx);
                    float det = dot(dpx, r1);
                    float3 bent = abs(det) * n - (hx * r1 + hy * r2) * (sign(det) * 0.35 * relief);
                    float3 nb = dot(bent, bent) > 1e-20 ? normalize(bent) : n;
                    rock *= lerp(1.0, 0.74 + 0.44 * h, saturate(relief));      // hollows darker

                    // the great crystals and the heart, each as lit as it is now
                    float3 albedo = i.color.a * float3(0.96, 1.0, 1.2) * (1.0 - _Grain + _Grain * 2.0 * grain) * lerp(1.0, 0.74 + 0.44 * h, saturate(relief));
                    float3 sum = float3(0.0, 0.0, 0.0), best = float3(0.0, 0.0, 0.0), bestDir = float3(0.0, 1.0, 0.0);
                    float bestW = 0.0;
                    CaveLamp(_CaveLamp0, _CaveCol0, CaveShare(_BwmCaveLitA.x), i.positionWS, nb, sum, best, bestDir, bestW);
                    CaveLamp(_CaveLamp1, _CaveCol1, CaveShare(_BwmCaveLitA.y), i.positionWS, nb, sum, best, bestDir, bestW);
                    CaveLamp(_CaveLamp2, _CaveCol2, CaveShare(_BwmCaveLitA.z), i.positionWS, nb, sum, best, bestDir, bestW);
                    CaveLamp(_CaveLamp3, _CaveCol3, CaveShare(_BwmCaveLitA.w), i.positionWS, nb, sum, best, bestDir, bestW);
                    CaveLamp(_CaveLamp4, _CaveCol4, CaveShare(_BwmCaveLitB.x), i.positionWS, nb, sum, best, bestDir, bestW);
                    CaveLamp(_CaveLamp5, _CaveCol5, CaveShare(_BwmCaveLitB.y), i.positionWS, nb, sum, best, bestDir, bestW);
                    CaveLamp(_CaveLamp6, _CaveCol6, CaveShare(_BwmCaveLitB.z), i.positionWS, nb, sum, best, bestDir, bestW);
                    CaveLamp(_CaveLamp7, _CaveCol7, CaveShare(_BwmCaveLitB.w), i.positionWS, nb, sum, best, bestDir, bestW);
                    rock += albedo * sum;

                    // damp rock: a soft highlight from the strongest crystal, and flecks in the stone (4 cm cells, near the eye) that
                    // catch it as the eye passes
                    float3 hv = normalize(bestDir + v + 1e-5);
                    rock += best * (pow(saturate(dot(nb, hv)), 40.0) * 0.5 * _Sheen * shineTune);
                    float3 q = i.positionWS * 26.0;
                    float3 rnd = MineHash33(floor(q));
                    float fleck = pow(saturate(dot(normalize(nb + (rnd * 2.0 - 1.0) * 0.6), hv)), 200.0)
                                * smoothstep(0.4, 0.15, length(frac(q) - 0.5)) * step(0.7, rnd.x) * saturate(1.0 - far / 18.0);
                    rock += best * (fleck * 6.0 * _Fleck * shineTune);

                    // the ring of light a struck crystal sends out through the rock
                    if (_BwmCavePing.w > 0.0)
                    {
                        float ring = (distance(i.positionWS, _BwmCavePing.xyz) - 34.0 * _BwmCavePing.w) / 3.5;
                        rock *= 1.0 + 0.6 * ringTune * exp(-ring * ring) * exp(-_BwmCavePing.w * 1.3);
                    }
                }
                return half4(rock * 0.55, 1);      // (the colours are tints for the game's lit material; alone they are too bright)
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
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BwmGBuffer.hlsl"
            BwmGBufferVaryings Vert(BwmGBufferAttributes v) { return BwmGBufferVert(v); }
            BwmGBufferOut Frag(BwmGBufferVaryings i, bool front : SV_IsFrontFace) { return BwmGBuffer(i.normalWS, front, half3(0.24, 0.24, 0.26)); }
            ENDHLSL
        }


        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
}
