// Snow laid over one of the game's own objects (its granite rocks, logs, dead trees). Made for this edition.
// Winter Walk adds this as an extra material on the copy's renderers, so Unity draws the mesh a second time
// with it, over the game's own lit surface: the rock keeps its own texture and lighting, and snow settles on
// whatever faces up, with a soft ragged edge and a thicker cap on the flattest tops. Where there is no snow
// the pass draws nothing. For foliage, _AlphaTex and _Cutoff take the leaf texture's cut-out, so snow only
// lands on leaves, not on the empty parts of their cards.
//
// 2026-12-21 (the user: "the snow and fire effects can be made much more striking and believable"): a rock's cap is a
// crust, not a decal. Near the eye (to 30 m) the snow is a slab up to 5 cm thick lying on the rock: the eye's ray is
// met where it crosses the slab's top (so the cap's edge slides over the rock as the player walks past, as a thing
// with thickness does), the slab's side shows as a low wall along the edge towards the eye, lit or shaded as a wall
// is, and on the bare rock beside its sunward edge lies the slab's shadow. The edge stays crisp (a soft one reads as
// haze over the rock). Thinner as the cap melts; bushes (_Cutoff) keep the flat snow. Also: the fine terms that
// shape the edge fade with distance as the breakup's grain does (beyond some 40 m their cells are under a pixel and
// the edge flickered as the camera moved); thin snow at the cap's edge is lined with light against the sun; the
// lamps, the Christmas lights and torches fire its glints at night; a corner with no normal is taken as facing up
// (this runs on the game's own meshes, which no build of ours checks). Live: SnowThings.RockCrust (the thickness).
Shader "BWM/SnowOverlay"
{
    Properties
    {
        _SnowColor ("Snow", Color) = (0.94, 0.96, 1, 1)
        _ShadeColor ("Shade", Color) = (0.58, 0.70, 0.93, 1)
        _SnowLine ("Snow line (0 = everything, 1 = only flat tops)", Range(-0.5, 1)) = 0.45
        _SnowEdge ("Snow edge softness", Range(0.01, 0.5)) = 0.16
        _SnowNoise ("Snow edge raggedness", Range(0, 1.5)) = 0.55
        _WindNormal ("Wind-carved snow: normals", 2D) = "bump" {}
        _WindHeight ("Wind-carved snow: height (R), cavity (G), scoured flats (B)", 2D) = "gray" {}
        _WindTile ("Wind-carved snow: tile (metres)", Float) = 5
        _GrainNormal ("Crust: normals", 2D) = "bump" {}
        _GrainHeight ("Crust: height (R), cavity (G)", 2D) = "gray" {}
        _GrainTile ("Crust: tile (metres)", Float) = 3.2
        _AlphaTex ("Cut-out source (foliage)", 2D) = "white" {}
        _Cutoff ("Cut-out threshold", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull (0 off for leaves, 2 back for solids)", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+40" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _SnowColor;
            half4 _ShadeColor;
            float _SnowLine;
            float _SnowEdge;
            float _SnowNoise;
            float4 _AlphaTex_ST;
            float _Cutoff;
            float _WindTile;
            float _GrainTile;
        CBUFFER_END
        TEXTURE2D(_WindNormal); SAMPLER(sampler_WindNormal);
        TEXTURE2D(_WindHeight); SAMPLER(sampler_WindHeight);
        TEXTURE2D(_GrainNormal); SAMPLER(sampler_GrainNormal);
        TEXTURE2D(_AlphaTex); SAMPLER(sampler_AlphaTex);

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
        ENDHLSL

        Pass
        {
            Name "SnowOver"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader
            ZWrite Off
            ZTest LEqual
            Offset -2, -2
            Blend SrcAlpha OneMinusSrcAlpha
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS      // torches, room lights, night vision: as the ground takes them
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "BwmSunShadowKeywords.hlsl"      // the sun's shadow, the same at every quality setting (BwmSunShadow.hlsl)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmSnowCommon.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            #include "BwmSnowLights.hlsl"      // the lamps' glints on the cap
            #include "BwmCover.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv * _AlphaTex_ST.xy + _AlphaTex_ST.zw;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            // Whether snow lies at a point of the rock (0..1, crisp): what faces up, ragged at three scales so the line
            // wanders like drifted snow, times the pack as it is now and the weather's breakup, then made crisp (snow
            // lies or it does not). 'ny': the rock's normal's height there; 'pack', 'keep': the snowpack and the surface
            // snow there (BwmCover.hlsl); 'relief': what the snow maps add to the edge, read once at the rock point (so
            // the edge is scalloped by the snow's own relief); 'fine': 1 near, 0 where the fine noise is under a pixel.
            // Nothing in it asks for a derivative: it is asked again at other points, in a branch.
            float SnowAt(float3 p, float ny, float viewDistance, float pack, float keep, float relief, float fine)
            {
                float ragged = (Noise3(p * 0.45) - 0.5) * 0.8 + (Noise3(p * 2.3) - 0.5) * 0.45 + (Noise3(p * 9.0) - 0.5) * 0.2;
                float lies = smoothstep(_SnowLine - _SnowEdge, _SnowLine + _SnowEdge, ny + ragged * _SnowNoise);
                lies *= pack * BwmSnowBreakup(p, viewDistance, keep);
                return smoothstep(0.28, 0.72, lies + (Noise3(p * 14.0) - 0.5) * 0.2 * fine + relief);
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                if (_Cutoff > 0)
                    clip(SAMPLE_TEXTURE2D(_AlphaTex, sampler_AlphaTex, i.uv).a - _Cutoff);
                float3 positionWS = i.positionWS;
                // (a corner with no normal would be a NaN here, and one NaN pixel blooms into a disc)
                float3 n = (dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0.0, 1.0, 0.0)) * (frontFace ? 1.0 : -1.0);

                // Snow on what faces up: ragged at three scales, so the line wanders like drifted snow
                // (and by the generated snow maps, laid from above at a smaller size than on the ground: a rock's cap
                // is a few metres across)
                float3 viewVector = GetWorldSpaceViewDir(positionWS);
                float viewDistance = length(viewVector);
                float3 v = viewVector / max(viewDistance, 1e-4);
                float2 pixelX = ddx(positionWS.xz), pixelY = ddy(positionWS.xz);      // (for the glints' lattice: taken before any branch)
                float2 windUV = positionWS.xz / _WindTile;
                float3 windN = UnpackNormal(SAMPLE_TEXTURE2D(_WindNormal, sampler_WindNormal, windUV));
                float3 windH = SAMPLE_TEXTURE2D(_WindHeight, sampler_WindHeight, windUV).rgb;
                float3 grainN = UnpackNormal(SAMPLE_TEXTURE2D(_GrainNormal, sampler_GrainNormal, positionWS.xz / _GrainTile));
                BwmSnowDetail detail;
                detail.tilt = windN.xy + grainN.xy * saturate(1.0 - viewDistance / 10.0);
                detail.cavity = windH.g;
                detail.flats = windH.b;
                // a crisp edge: snow lies or it does not (a soft one reads as a white haze over the rock); the edge
                // follows the snow's own relief, so it is scalloped, not a smooth curve.
                // The snowpack as it is now (BwmCover.hlsl): the cap melts back with the ground's snow, and with the
                // surface snow (the firs' crowns' load where it lies): a rock's cap goes in patches in a thaw, later
                // than a bush's, and comes back under snowfall
                float3 weather = BwmCover2At(positionWS);
                float pack = BwmCoverSnow(positionWS);
                float keep = saturate(weather.x * (_Cutoff > 0 ? 1.15 : 1.7));
                float fine = saturate(1.6 - viewDistance / 45.0);      // (the fine terms go where their cells are under a pixel: they flickered)
                float relief = (detail.cavity - 0.5) * 0.3 + grainN.x * 0.15 * fine;
                float here = SnowAt(positionWS, n.y, viewDistance, pack, keep, relief, fine);

                Light sun = BwmSun(positionWS);

                // The crust. The snow is a slab 'thick' deep on the rock. 'top': whether snow lies where the eye's ray
                // crossed the slab's top, brought down onto the rock. Snow there, and the ray met the top of the snow; none
                // there but snow here, and it came in through the slab's side: the wall that faces the eye. 'shadow':
                // likewise along the sun's ray: snow there and none here nor nearer the eye is the slab's shadow on the
                // bare rock.
                float thick = (_Cutoff > 0 ? 0.0 : 0.05) * min(BwmTune(_BwmThingTune.w), 3.0) * saturate(keep * 1.5) * saturate(1.0 - viewDistance / 30.0);
                float top = here, shadow = 0.0;
                float3 along = v - n * dot(n, v);      // along the rock, towards the eye
                if (thick > 0.001)
                {
                    top = SnowAt(positionWS + along * (thick / max(dot(n, v), 0.25)), n.y, viewDistance, pack, keep, relief, fine);
                    float sunUp = dot(n, sun.direction);
                    if (sunUp > 0.1 && max(here, top) < 0.99)
                        shadow = SnowAt(positionWS + (sun.direction - n * sunUp) * (thick / sunUp), n.y, viewDistance, pack, keep, relief, fine)
                            * (1.0 - max(here, top)) * sun.shadowAttenuation * saturate(dot(sun.color, float3(0.4, 0.4, 0.4)) * 4.0) * 0.45;
                }
                float cover = max(here, top);
                if (cover < 0.01 && shadow < 0.02) discard;
                float wall = here * (1.0 - top) / max(cover, 1e-4);      // the share of what is seen that is the slab's side

                // lit as all the island's snow is (BwmSnowCommon); the cap is thinner, so a little darker, at its edge.
                // The top by the rock's normal; the wall by one turned out of the snow towards the eye and nearly level,
                // so it stands in sun or in shade as a wall does. The cap's edge is thin snow: lined with light against
                // the sun.
                float3 nSnow = normalize(lerp(n, normalize(along + n * 0.3 + float3(0.0, 1e-4, 0.0)), wall));
                float3 ns;
                BwmGlint glint;
                float old = BwmSnowAge(weather.x), wetSnow = max(weather.z, old * 0.6);
                float3 color = BwmSnowOnWith(_SnowColor.rgb, _ShadeColor.rgb, positionWS, nSnow, v, viewDistance, detail, sun.direction, sun.color, sun.shadowAttenuation, 1.0,
                        pixelX, pixelY, saturate(wall + (1.0 - cover) * 2.0), ns, glint)
                    * lerp(0.86, 1.0, cover) * (1.0 - 0.1 * wall) * (1.0 - 0.06 * wetSnow) * lerp(1.0, 0.92, old)
                    + BwmWetGlint(nSnow, v, sun.direction, sun.color, sun.shadowAttenuation, wetSnow);      // (old snow: greyer, glistening)
                float3 lampGlints = float3(0, 0, 0);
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
                            float3 arrives = lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation);
                            color += _SnowColor.rgb * arrives * saturate(dot(ns, lamp.direction) * 0.7 + 0.3);
                            lampGlints += BwmSnowLightGlints(arrives, lamp.direction, ns, v, glint);      // (a torch fires the flakes too)
                        }
                    LIGHT_LOOP_END
                }
                #endif
                color += _SnowColor.rgb * (BwmLampLight(positionWS, ns, 0.3) + BwmGlowLight(positionWS, ns, 0.3));
                color += (lampGlints + BwmSnowLampGlints(positionWS, ns, v, glint)) * saturate(ns.y);
                // the slab's shadow on the bare rock: this pass blends over the rock, so a dark colour with some alpha
                // darkens it (the sky's blue by day, nothing at night, when there is no sun to cast it)
                float seen = max(cover, shadow);
                color = lerp(float3(0.03, 0.05, 0.09) * BwmDaylight(), color, cover / max(seen, 1e-4));
                color = MixFog(color, i.fogFactor);
                return half4(color, seen);
            }
            ENDHLSL
        }
    }
}
