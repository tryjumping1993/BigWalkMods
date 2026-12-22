// Ice, for the floating ice island and its puzzles (2026-12-16), and since 2026-12-21 the Winter Isle's frozen lake and
// creek. Made for this edition.
//
// Whiter since 2026-12-17 (the user: it "should read as whiter"; the deep was 0.03, 0.17, 0.30, the thin 0.50, 0.76, 0.86).
//
// Opaque to the renderer, clear to the eye: the colour under the surface deepens with the way light has to go through it (thin
// edges and faces seen square-on are pale, deep ones blue), the sun comes through from behind, the sky is mirrored at shallow
// angles. Snow lies on what faces up, lit as all the isle's snow is (BwmSnowCommon). The mesh's vertex colour tints the ice; its
// alpha is how much snow may lie there (0: none). Unlike BWM/Snowy its snow does not follow the weather, which is kept by place
// on the map and not by height: the ground 600 m below thaws while this stays frozen (but see _Weather).
//
// Since 2026-12-21 (the final review of the edition's shaders; the frozen lake was one flat pale-blue disc of BWM/Snowy):
//  - What is IN the ice comes from one generated map (_IceMap: IceIsle.Flaws in IceIslandPuzzle.cs makes it), not from
//    contour lines of noise: fractures as upright white walls, met at six depths along the eye's bent ray, so a crack is a
//    sharp line at your feet and a pale sheet going down into the ice when seen from the side; hairlines near the surface;
//    bubbles in stacks (_Bubbles); white, bubbly ice in clouds. The lines keep their light, not their width, when they are
//    under a pixel wide (the old cracks widened into a pale mottling with distance). With _Local 1 the bent ray is taken
//    in the thing's own frame, so the flaws of a turning figure no longer swim.
//  - The surface's bumps fade out where a pixel covers more than a bump: far off, level ice is a clean mirror, not a shimmer.
//  - A glitter path (_Glitter): small facets that flash as they mirror the sun, towards a low sun.
//  - It mirrors the island's lamps, the Christmas lights and the fireworks (_Shine; BwmIceShine.hlsl): streaks towards the eye.
//  - For the lake: snow laid in long streaks down the north-west wind (_Dust), which the sun takes off and a storm brings
//    back (_Weather; BwmCover.hlsl), a dark line of firs mirrored round the horizon (_Horizon), redder light lost first
//    (_Turquoise), more of the sun through thin edges (_Through over 1).
// The ice island keeps its colours: the last three are 0, 0 and 1 by default, which is the light it had.
// Winter Walk scales four of them live for every ice at once (_BwmIceTune, from Looks.cs: 0 reads as 1).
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
        [NoScaleOffset] _IceMap ("Flaws (r cracks, g hairlines: distances; b bubbles; a clear ice)", 2D) = "white" {}
        _IceTile ("Flaws' size (m, times the cracks' size)", Float) = 6
        _Depth ("How deep the eye sees in (m)", Float) = 0.9
        _Bubbles ("Bubbles", Range(0, 1)) = 0
        _Glitter ("Sun glitter", Range(0, 2)) = 1
        _Through ("Sun through it (1: as it was; over 1: thin edges glow)", Range(0, 3)) = 1
        _Shine ("Lamps mirrored", Range(0, 2)) = 1
        _Dust ("Wind-laid snow on level ice", Range(0, 1)) = 0
        _Weather ("That snow comes and goes with the weather", Range(0, 1)) = 0
        _Horizon ("What stands round it, mirrored (0 open sky)", Range(0, 1)) = 0
        _Turquoise ("Red lost first in the mid-tones (0: as it was)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_IceMap); SAMPLER(sampler_IceMap);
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
            float _IceTile;
            float _Depth;
            float _Bubbles;
            float _Glitter;
            float _Through;
            float _Shine;
            float _Dust;
            float _Weather;
            float _Horizon;
            float _Turquoise;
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
            #include "BwmIceShine.hlsl"
            #include "BwmCover.hlsl"
            float _BwmSkyCubeOn;
            TEXTURECUBE(_BwmSkyCube); SAMPLER(sampler_BwmSkyCube);
            float4 _BwmIceTune;      // live, from Winter Walk (Looks.cs): x glitter, y lamps mirrored, z flaws, w the wind-laid snow; each times the material's, 0 reads as 1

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

            // The plane the flaws lie in: level wherever the face is anything like level (cracks are upright walls; and the island's
            // ground, the one smooth-shaded mesh, falls to its rim at 50 degrees at most, so the choice never changes in mid-face there),
            // else the upright plane the face is nearest to. Flat-shaded faces have one normal each: the choice changes only at edges.
            float2 IcePlane(float3 q, float3 an) { return an.y > 0.5 ? q.xz : (an.x >= an.z ? q.zy : q.xy); }

            // Small facets, each tilted its own way, that flash as they mirror the sun: on level ice under a low sun, a path of sparkles
            // towards it. 'size': a facet's cell
            float IceGlitterAt(float3 p, float size, float3 n, float3 h)
            {
                float3 q = p / size;
                float3 rnd = BwmHash33(floor(q));
                float flash = pow(saturate(dot(normalize(n + (rnd * 2.0 - 1.0) * 0.16), h)), 1400.0);
                return flash * smoothstep(0.5, 0.2, length(frac(q) - 0.5)) * step(0.45, rnd.x);
            }
            // (the facets grow with distance so that each stays a few pixels: no shimmer)
            float IceGlitter(float3 p, float3 n, float3 v, float3 sunDirection, float far)
            {
                float reach = saturate(1.0 - far / 120.0);
                if (reach <= 0.0) return 0.0;
                float3 h = normalize(v + sunDirection + 1e-5);
                float level = log2(max(far, 2.0) * 0.5);
                float lo = floor(level);
                float size = 0.012 * exp2(lo);      // 1.2 cm at 2 m
                return lerp(IceGlitterAt(p, size, n, h), IceGlitterAt(p, size * 2.0, n, h), level - lo) * reach;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0);
                float3 toEye = GetWorldSpaceViewDir(i.positionWS);
                float far = length(toEye);
                float3 v = toEye / max(far, 1e-4);
                float near = saturate(1.0 - far / 70.0);
                float scale = max(_Scale, 0.01);
                float3 at = i.at.xyz / scale;
                float3 atDx = ddx(at), atDy = ddy(at);      // (taken here, before any branch)
                float glitterTune = _BwmIceTune.x > 0.0 ? _BwmIceTune.x : 1.0, shineTune = _BwmIceTune.y > 0.0 ? _BwmIceTune.y : 1.0;
                float flawTune = _BwmIceTune.z > 0.0 ? _BwmIceTune.z : 1.0, dustTune = _BwmIceTune.w > 0.0 ? _BwmIceTune.w : 1.0;

                // Snow the wind has laid on level ice (the lake): long streaks down the island's north-west wind, soft-edged (round
                // white blobs a foot across were a player's F8 mark on this lake once). With _Weather the sun takes it off and a
                // storm covers the ice, as the weather has it at this place on the map; melt water lies smooth
                float dust = 0.0, wet = 0.0;
                if (_Dust > 0.001)
                {
                    float2 down = float2(0.7071, -0.7071);      // the way the wind blows
                    float2 q = float2(dot(i.positionWS.xz, down), dot(i.positionWS.xz, float2(0.7071, 0.7071)));
                    float streak = IceNoise(float3(q.x * 0.045, q.y * 0.5, 1.7)) * 0.6 + IceNoise(float3(q.x * 0.13, q.y * 1.7, 9.2)) * 0.4;
                    float lie = _Dust;
                    if (_Weather > 0.5)
                    {
                        float3 cover = BwmCoverAt(i.positionWS), cover2 = BwmCover2At(i.positionWS);      // fresh snow (mm) in y; the surface snow 0..1 in x, how wet in z
                        lie = saturate(_Dust * (0.35 + 0.65 * cover2.x) / 0.92 + cover.y / 45.0);        // 45 mm of new snow covers the ice
                        wet = cover2.z;
                    }
                    lie = saturate(lie * dustTune);
                    dust = smoothstep(1.0 - lie - 0.12, 1.0 - lie + 0.12, streak + (lie - 0.5) * 0.3) * saturate(n.y * 3.0 - 1.5);
                }

                // the surface is never flat: melted and frozen again. (Only where a bump is more than a pixel: on a level lake fifty
                // metres off a pixel is two metres long, and the bumps under it made the mirror and every highlight shimmer)
                float foot = length(fwidth(i.at.xyz)) / max(_Scale, 0.2);
                float relief = near * saturate(1.5 - foot * 7.0) * (1.0 - 0.6 * wet);
                float3 w = n;
                if (relief > 0.01)
                {
                    float3 q = at * 2.3; float c = IceNoise(q);
                    w = normalize(n + (float3(IceNoise(q + float3(0.35, 0, 0)), IceNoise(q + float3(0, 0.35, 0)), IceNoise(q + float3(0, 0, 0.35))) - c) * -0.28 * relief);
                }
                float facing = saturate(dot(w, v));
                float fresnel = 0.03 + 0.97 * pow(1.0 - facing, 5.0);

                // below the surface, where the eye's ray goes after it has bent (in the thing's own frame where the flaws go with it)
                float3 in_ = refract(-v, w, 0.76);
                float3 inP = in_, nP = n;
                if (_Local > 0.5) { inP = TransformWorldToObjectDir(in_, false); nP = TransformWorldToObjectDir(n, true); }
                float3 an = abs(nP);
                float tile = 1.0 / max(_IceTile, 0.1);
                float2 uvS = IcePlane(at, an) * tile, dx = IcePlane(atDx, an) * tile, dy = IcePlane(atDy, an) * tile;
                float2 uvD = IcePlane(inP, an) * (tile / (max(dot(-in_, w), 0.3) * scale));      // how far the flaws shift, in repeats of the map, a metre of depth
                float aa = max(length(dx), length(dy));                                             // a pixel, in repeats of the map

                // fracture walls: the same flaws met at six depths along the bent ray, each tap taking in the way to the next (seen
                // from the side a crack is a sheet going down, whiter above and bluer below, not six lines); hairlines near the surface
                float3 flaw = float3(0.0, 0.0, 0.0);
                float flawOn = near * _Cracks * flawTune;
                if (flawOn > 0.01)
                {
                    const float lineW = 0.0022, hairW = 0.0011;                                     // half-widths in repeats: 1.3 cm and 0.7 cm at a 6 m tile
                    float span = length(uvD) * _Depth / 6.0;                                        // from one tap to the next
                    float reachBig = min(lineW + aa + span, 0.028), reachFine = min(hairW + aa + span, 0.028);      // (the map's distances end at 0.03)
                    for (int k = 0; k < 6; k++)
                    {
                        float t = (k + 0.35) / 6.0;
                        float2 d = SAMPLE_TEXTURE2D_GRAD(_IceMap, sampler_IceMap, uvS + uvD * (t * _Depth), dx, dy).rg * 0.03;
                        float big = saturate(1.0 - d.x / reachBig) * (lineW / (lineW + aa));        // (under a pixel wide it keeps its light, not its width)
                        float fine = saturate(1.0 - d.y / reachFine) * (hairW / (hairW + aa)) * saturate(1.0 - t * 2.2);
                        float fade = (1.0 - t) * (1.0 - t);
                        flaw += lerp(float3(1.0, 1.0, 1.0), float3(0.35, 0.72, 1.0), t) * ((big + 0.5 * fine) * fade);      // bluer with depth
                    }
                    flaw *= flawOn * 0.55;
                }
                // white ice in clouds, a little under the surface (the map's alpha holds what the old noise gave: the island is as white as it was)
                float milk = 1.0 - SAMPLE_TEXTURE2D_GRAD(_IceMap, sampler_IceMap, uvS * 0.37 + uvD * (0.11 * _Depth) + 0.21, dx * 0.37, dy * 0.37).a;
                // bubbles, in stacks: the same ones met at three depths, so they stand over each other seen from above and fan out from the side
                float bubble = 0.0;
                if (_Bubbles > 0.01 && near > 0.3)
                {
                    for (int kb = 0; kb < 3; kb++)
                    {
                        float tb = 0.12 + 0.2 * kb;
                        float inB = 1.0 - SAMPLE_TEXTURE2D_GRAD(_IceMap, sampler_IceMap, uvS + uvD * (tb * _Depth), dx, dy).b;
                        bubble += smoothstep(0.25, 0.45, inB) * (1.0 - 0.28 * kb);
                    }
                    bubble *= 0.5 * _Bubbles * saturate((near - 0.3) * 3.0) * flawTune;
                }

                // (0.17: it was 0.12 while the old cracks, widened by distance, paled the whole surface by about as much from ten metres on;
                // the user asked for ice that reads as whiter, so what the mottling gave is kept as plain paleness)
                float thin = saturate(0.17 + 0.75 * smoothstep(0.34, 0.86, milk) + 0.35 * (1.0 - facing));
                // (red is lost first in ice: with _Turquoise, between the deep and the pale it goes through turquoise, not grey-blue)
                float3 tone = lerp(float3(thin, thin, thin), pow(max(float3(thin, thin, thin), 1e-4), float3(1.3, 1.0, 0.8)), _Turquoise);
                float3 body = lerp(_Deep.rgb, _Pale.rgb, tone) * i.color.rgb * 1.35;
                body = lerp(body, _Pale.rgb * 1.15, saturate(flaw + bubble) * 0.78);

                Light sun = BwmSun(i.positionWS);
                float3 ambient = SampleSH(w);
                float wrap = saturate(dot(w, sun.direction) * 0.55 + 0.45);
                // the sun behind it: through the body as it was (_Through 1), and over 1 more of it through thin edges (a spire's rim, an
                // icicle). Level ice in a shadow takes none: the sun does not reach it from below
                float through = pow(saturate(dot(-v, normalize(sun.direction + w * 0.35)) * 0.5 + 0.5), 4.0);
                float edgeThin = (1.0 - facing) * (1.0 - facing);
                float sunThrough = through * (0.55 * min(_Through, 1.0) + 1.2 * edgeThin * max(_Through - 1.0, 0.0)) * lerp(1.0, sun.shadowAttenuation, saturate(n.y * 1.5));
                float3 color = body * (BwmShadeLight(ambient, 0.2) * 1.15 + sun.color * (wrap * lerp(0.35, 1.0, sun.shadowAttenuation) * 0.85))
                             + body * lerp(float3(1.0, 1.0, 1.0), float3(0.8, 1.0, 1.05), saturate(_Through - 1.0)) * sun.color * sunThrough;
                color += body * _Light;

                // what it mirrors: the sky, what stands round a lake (a ragged dark line of firs low in the mirror: 0 for the isle in
                // the air), and the sun in it
                float3 r = reflect(-v, w);
                float3 sky = _BwmSkyCubeOn > 0.5 ? SAMPLE_TEXTURECUBE_LOD(_BwmSkyCube, sampler_BwmSkyCube, float3(r.x, max(r.y, 0.02), r.z), 2.5).rgb : SampleSH(r);
                if (_Horizon > 0.001)
                {
                    float2 bearing = r.xz / max(length(r.xz), 1e-3);      // (which way round the horizon the mirrored ray looks)
                    float top = 0.11 + 0.07 * IceNoise(float3(bearing * 3.0, 4.0)) + 0.03 * IceNoise(float3(bearing * 11.0, 9.0));
                    float3 woods = sky * float3(0.10, 0.13, 0.15) + 0.012 * BwmDaylight();      // (of the mirrored sky's own light: black at night)
                    sky = lerp(sky, woods, _Horizon * smoothstep(top + 0.04, top - 0.03, r.y));
                }
                color = lerp(color, sky * lerp(0.35, 1.0, saturate(r.y * 2.0 + 0.6)), fresnel * _Mirror * 0.85);
                float3 h = normalize(v + sun.direction + 1e-5);
                color += sun.color * sun.shadowAttenuation * pow(saturate(dot(w, h)), 420.0) * 3.0 * (0.15 + fresnel) * _Mirror;

                // the snow lying on it
                float snow = max(IceSnow(n, i.color.a, at), dust);
                float bare = 1.0 - snow;
                float glitterOn = _Glitter * glitterTune * bare * sun.shadowAttenuation;
                if (glitterOn > 0.003)
                    color += sun.color * (IceGlitter(i.at.xyz, w, v, sun.direction, far) * 6.0 * glitterOn);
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
                            color += lamp.color * k * (albedo * saturate(dot(w, lamp.direction) * 0.55 + 0.45) + pow(saturate(dot(w, normalize(v + lamp.direction))), 120.0) * 0.6 * bare);
                        }
                    LIGHT_LOOP_END
                }
                #endif
                color += albedo * (BwmLampLight(i.positionWS, w, 0.45) + BwmGlowLight(i.positionWS, w, 0.45));
                // the island's lamps, the Christmas lights and the fireworks, mirrored (BwmIceShine.hlsl)
                float shineOn = _Shine * shineTune * bare;
                if (shineOn > 0.003 && (_BwmLampCount > 0.5 || _BwmGlowCount > 0.5 || _BwmFlareAtA.w > 0.5 || _BwmFlareAtB.w > 0.5))
                    color += BwmIceShine(i.positionWS, w, v, 640.0) * ((0.15 + fresnel) * shineOn);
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
