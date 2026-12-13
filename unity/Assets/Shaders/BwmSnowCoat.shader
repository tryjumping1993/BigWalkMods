// Snow on the players (Winter Walk's SnowCoat, 2026-12-13; the user: "further improving players' interactions with the
// snow to make it more dynamic and life like", and then: "rather than being a flat coating, make the snow stick to players
// as though their bodies were wool sweaters (i.e., spotty at first with fine detail, building up in dynamic clumps over
// time rather than staged textures)").
//
// The game's players are built of rigid balls (a head, a torso, a bottom, two hands) and two feet, each its own mesh;
// Winter Walk draws each part a second time with this, from the part's own place. What lies on it Winter Walk works out
// itself for every player it sees (nothing is sent): three patches, each a direction in the part's own frame (so the snow
// stays where it landed as the part turns) and a load:
//   _CoatTop:  snowfall settled on whatever faced up while it fell, and what a fir dropped on the player;
//   _CoatSide: snow a blizzard drove into the side that faced the wind;
//   _CoatLow:  snow the part was pressed into (a seat in the snow, a hand on it) or waded through (the feet in powder).
//
// Snow on wool is not a layer: flakes catch on the fibres one by one, then gather into crumbs and clumps that grow and run
// together. So how much snow has come to a point (its patch's load, more where the patch faces) decides which of a
// population of clumps exist there and how big each has grown: specks a centimetre apart come first, then clumps of about
// three centimetres, then lumps of about six; each has its own moment of arrival (a hash of its cell and the part's seed,
// which Winter Walk changes after a big shake, so the next coat is not the same) and grows from nothing as more snow comes,
// and neighbours run together (their fields add, as metaballs do). Shaken or melting, the last to come (the big lumps) go
// first and the specks caught in the wool stay longest. Each clump is lit as a little ball of the island's snow
// (BwmSnowCommon). Far off, where a speck is under two pixels, its scale fades out rather than glittering.
// Where no snow lies the pass draws nothing.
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

            uint3 CoatHash3(int3 c, uint seed)
            {
                uint3 v = uint3(c) * uint3(1664525u, 1013904223u, 2654435761u) + uint3(seed, seed * 7u + 3u, seed * 13u + 5u);
                v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
                v ^= v >> 16u;
                v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
                return v;
            }
            float3 CoatRand3(int3 c, uint seed) { return float3(CoatHash3(c, seed) & 0xffffffu) / 16777216.0; }

            // How much snow has come to a point with this normal (object space), from the three patches: a patch's load,
            // more where it faces the patch's direction, reaching further round the part the more there is
            float CoatAmount(float4 patch, float3 n, float lo, float power)
            {
                if (patch.w <= 0.003) return 0.0;
                float l = dot(patch.xyz, patch.xyz);
                if (l < 1e-6) return 0.0;
                float c = dot(n, patch.xyz * rsqrt(l));
                float face = saturate((c - lo) / (1.0 - lo));
                return saturate(patch.w * 1.45 * pow(face, power));
            }
            float CoatAmountAll(float3 n)
            {
                float a = CoatAmount(_CoatTop, n, -0.3, 1.6);
                float b = CoatAmount(_CoatSide, n, -0.15, 1.3);
                float c = CoatAmount(_CoatLow, n, lerp(-0.1, -0.85, _CoatInfo.z), 1.2);
                return max(a, max(b, c));
            }

            struct Clumps
            {
                float field;      // the clumps' fields added up (covered over 0.5)
                float height;     // the highest clump's dome here (m)
                float3 offset;    // from that clump's middle to the point (m), for its normal
                float radius;     // that clump's reach (m)
            };

            // One scale of clumps: cells 'size' metres across, each holding one clump that arrives when 'amount' passes its
            // own moment (between 'first' and 'last') and grows to its full size over 'grow' more; its field reaches
            // radius / 0.6 (a lone clump shows as the radius). The eight cells round the point: a clump keeps within a
            // quarter of its cell's middle and reaches at most 0.75 of a cell, so no clump outside them can reach it.
            void CoatScale(inout Clumps k, float3 p, float amount, float size, float first, float last, float grow, float smallest, float largest, uint seed)
            {
                float3 q = p / size;
                int3 base = int3(floor(q - 0.5));
                [unroll] for (int i = 0; i < 8; i++)
                {
                    int3 cell = base + int3(i & 1, (i >> 1) & 1, (i >> 2) & 1);
                    float3 r = CoatRand3(cell, seed);
                    float arrive = lerp(first, last, r.x);
                    float g = saturate((amount - arrive) / grow);
                    if (g <= 0.0) continue;
                    float3 jitter = CoatRand3(cell, seed + 101u) - 0.5;
                    float3 centre = (float3(cell) + 0.5 + jitter * 0.5) * size;
                    float radius = size * lerp(smallest, largest, r.y) * sqrt(g);
                    float reach = radius / 0.6;
                    float3 off = p - centre;
                    float d2 = dot(off, off) / (reach * reach);
                    if (d2 >= 1.0) continue;
                    float f = (1.0 - d2) * (1.0 - d2);
                    k.field += f;
                    float h = radius * saturate(1.0 - d2 * 2.77);      // (a dome as wide as the clump shows)
                    if (h > k.height) { k.height = h; k.offset = off; k.radius = radius; }
                }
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
                float3 positionM : TEXCOORD3;      // the point in the part's own frame, in metres (the clumps stay on the part)
                float fogFactor : TEXCOORD4;
                float scale : TEXCOORD5;           // metres a unit of the part's frame
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 n = v.normalOS;
                if (dot(n, n) < 1e-10) n = float3(0.0, 1.0, 0.0);      // (a corner with no normal: a NaN here blooms into a disc)
                n = normalize(n);
                float scale = max(length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)), 1e-4);
                // pushed out a little where the snow has run together into a layer (the clumps themselves are drawn by the
                // pixel shader; out here they would float off the wool)
                float amount = CoatAmountAll(n);
                float thick = amount * amount * _CoatInfo.x * 0.55;
                float3 positionOS = v.positionOS.xyz + n * (thick / scale);
                VertexPositionInputs p = GetVertexPositionInputs(positionOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                float3 nw = TransformObjectToWorldNormal(n);
                o.normalWS = dot(nw, nw) > 1e-10 ? nw : float3(0.0, 1.0, 0.0);
                o.normalOS = n;
                o.positionM = v.positionOS.xyz * scale;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                o.scale = scale;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 nOS = normalize(i.normalOS);
                float amount = CoatAmountAll(nOS);
                if (amount < 0.005) discard;
                float3 pm = i.positionM;
                uint seed = (uint)(abs(_CoatInfo.y) * 977.0 + 0.5);

                // how many metres a pixel spans here: a scale whose cells are under two pixels fades out
                float footprint = max(max(length(ddx(i.positionWS)), length(ddy(i.positionWS))), 1e-5);      // (length(fwidth) is two or three times a pixel)
                Clumps k; k.field = 0.0; k.height = 0.0; k.offset = float3(0.0, 0.0, 0.0); k.radius = 1.0;
                Clumps fine = k;
                CoatScale(fine, pm, amount, 0.011, 0.0, 0.55, 0.14, 0.2, 0.42, seed);
                float fineSharp = saturate((0.011 / footprint - 1.5) / 2.0);
                Clumps mid = k;
                if (amount > 0.2) CoatScale(mid, pm, amount, 0.028, 0.2, 0.8, 0.28, 0.3, 0.45, seed + 17u);
                float midSharp = saturate((0.028 / footprint - 1.5) / 2.0);
                Clumps big = k;
                if (amount > 0.5) CoatScale(big, pm, amount, 0.06, 0.5, 1.0, 0.3, 0.35, 0.45, seed + 41u);
                // the clumps big enough to see, as clumps; a scale too fine to see fades out (standing in for it with its average
                // coverage, an even dusting, was tried: at a few metres it lay over the whole body as a pale film, the flat coating)
                // (where a full coat lies thickest the lumps run into one layer, its edge following the lumps, not a line)
                float field = fine.field * fineSharp + mid.field * midSharp + big.field + saturate((amount - 0.88) / 0.12) * (0.2 + big.field);
                float edge = max(fwidth(field), 0.02);
                float cover = smoothstep(0.5 - edge, 0.5 + edge, field);
                if (cover < 0.02) discard;

                // each clump lit as a little ball: the normal leans out from the middle of the highest clump here
                Clumps top = big; float sharp = 1.0;
                if (mid.height * midSharp > top.height * sharp) { top = mid; sharp = midSharp; }
                if (fine.height * fineSharp > top.height * sharp) { top = fine; sharp = fineSharp; }
                float3 positionWS = i.positionWS;
                float3 n = normalize(i.normalWS);
                float3 lean = top.offset - nOS * dot(top.offset, nOS);
                float3 leanWS = TransformObjectToWorldDir(lean, true) * (length(lean) / max(top.radius / 0.6, 1e-4));
                n = normalize(n + leanWS * 1.1 * sharp);
                float3 viewVector = GetWorldSpaceViewDir(positionWS);
                float viewDistance = length(viewVector);
                float3 v = viewVector / max(viewDistance, 1e-4);
                BwmSnowDetail detail;
                detail.tilt = float2(0.0, 0.0);
                detail.cavity = saturate(0.35 + top.height / max(top.radius, 1e-4) * 0.65);      // (the clumps' tops bright, the hollows between bluer)
                detail.flats = 0.0;
                Light sun = BwmSun(positionWS);
                float wet = saturate(_CoatInfo.w);
                float3 color = BwmSnowOn(_SnowColor.rgb, _ShadeColor.rgb, positionWS, n, v, viewDistance, detail, sun.direction, sun.color, sun.shadowAttenuation, 1.0)
                    * (1.0 - 0.08 * wet)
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
