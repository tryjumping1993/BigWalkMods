// Snow ground for the Winter Isle. Made for this edition; nothing from the game.
//  - a wind-carved surface from generated maps (tools/snowtex.py): sastrugi, ripples, pillows and crust, over
//    whaleback drifts from a larger map of the same kind, read twice at unlike sizes so nothing repeats
//  - shadows and unlit sides go blue instead of black, as snow does under an open sky
//  - glints: flakes that flash as they mirror a light into the eye, points a pixel across at any distance
//  - the sky mirrored at grazing angles, and a glare towards a low sun
//  - bare rock where the ground is too steep to hold snow, in rough horizontal bands, with a ragged snow line
//  - trodden paths (the mesh's vertex colour marks them): packed snow covered in boot prints, no glints
//  - bare ground where the snow is thin (vertex green): heath and grass showing through, dusted with snow
//  - beach sand (vertex blue): pale dry sand, darker and wet at the waterline, with a dusting of snow
// The rock, heath and sand textures are the game's own, lent at runtime by the Winter Walk plugin; without it
// (or in the editor) the same places show in flat colours.
// Lit by the sun (with its shadows) and by lamps. Written against URP 17 (Unity 6000.3), the game's version.
//
// 2026-12-21, after a review of the snow's look (the user: "the snow and fire effects can be made much more striking and
// believable"). What changed here, each with a live strength in Winter Walk's SnowLook.cs:
//  - glints remade and fired by every light: the sun, the lamps, the Christmas lights, the fireworks, a torch
//    (BwmSnowCommon.hlsl, BwmSnowLights.hlsl);
//  - the sun's light by colour (blue before dark at the terminator and across a soft shadow's edge), and the wind's
//    ridges throwing real shadows under a low sun, from a map of their horizons (_WindHorizon);
//  - shade that keeps the surface's relief; snow lying on rock is lit as snow (it was paint on the rock: rock's shade,
//    no glints);
//  - one Fresnel mirror for powder, crust, wet snow and ice, and the sky itself at grazing angles (the game's sky
//    cubemap) in place of a rim of the sky's average;
//  - powder after a snowfall (soft, white, glittering, the paths half buried) from what the weather already knows;
//  - the drifts' value noise replaced by a map (_MacroMap): districts of scoured crust and soft deposit;
//  - tracks marched in the slope's own frame (on a piste they swam);
//  - whole-number hashes where a noise is finer than a metre (2 km from the origin the old one had four values left:
//    the grit in old snow never drew, sun cups were bands);
//  - a slight bevel where the snow ends, near the eye;
//  - and what a pixel does not use it no longer pays for: the wind map from the sides only on slopes, the rock only
//    where rock or bare ground may show, the bare ground's eight textures only where the snow is thin, the crust within
//    12 m, the trodden snow's maps on paths.
Shader "BWM/Snow"
{
    Properties
    {
        _Color ("Snow", Color) = (0.94, 0.96, 1, 1)
        _Loose ("A thing made of snow, not the ground (no thaw, no tracks)", Range(0, 1)) = 0
        _ShadeColor ("Shade", Color) = (0.58, 0.70, 0.93, 1)
        _WindNormal ("Wind-carved snow: normals", 2D) = "bump" {}
        _WindHeight ("Wind-carved snow: loose crystals (R), cavity (G), scoured flats (B)", 2D) = "gray" {}
        _WindHorizon ("Wind-carved snow: how high the surface stands towards +x, +z, -x, -z (tangent / 0.75)", 2D) = "black" {}
        _WindTile ("Wind-carved snow: tile (metres)", Float) = 12
        _WindStrength ("Wind-carved snow: relief", Range(0, 3)) = 1
        _MacroMap ("Drifts: slope along x and z (times 4), hollows, where the wind lays snow down", 2D) = "gray" {}
        _MacroTile ("Drifts: tile (metres)", Float) = 96
        _GrainNormal ("Crust: normals", 2D) = "bump" {}
        _GrainHeight ("Crust: height (R), cavity (G)", 2D) = "gray" {}
        _GrainTile ("Crust: tile (metres)", Float) = 3.2
        _GrainStrength ("Crust: relief", Range(0, 3)) = 1
        _TrackNormal ("Trodden snow: normals", 2D) = "bump" {}
        _TrackHeight ("Trodden snow: height (R), cavity (G)", 2D) = "gray" {}
        _TrackTile ("Trodden snow: tile (metres)", Float) = 6
        _MapsOn ("Which generated maps the build has set: x wind horizons, y drifts, z crust height, w wind height", Vector) = (0, 0, 0, 0)
        _SparkleAmount ("Sparkle amount", Range(0, 4)) = 2.4
        _SparkleDistance ("Sparkle distance", Float) = 28
        _PathColor ("Trodden path", Color) = (0.74, 0.79, 0.88, 1)
        _RockColor ("Rock", Color) = (0.47, 0.43, 0.39, 1)
        _RockLine ("Rock line (how steep before rock shows)", Range(0.3, 0.95)) = 0.72
        _RockTex ("Rock texture", 2D) = "white" {}
        _RockTiling ("Rock tiling (per metre)", Float) = 0.12
        _BareColor ("Bare ground", Color) = (0.42, 0.40, 0.30, 1)
        _BareTex ("Bare ground texture", 2D) = "white" {}
        _SandColor ("Sand", Color) = (0.70, 0.67, 0.60, 1)
        _SandTex ("Sand texture", 2D) = "white" {}
        _GroundTiling ("Ground tiling (per metre)", Float) = 0.18
        // The game's own ground, lent by Winter Walk (Dresser) from its terrain layers, each at the layer's own size
        [Normal] _BareNormal ("Heath normals", 2D) = "bump" {}
        _LitterTex ("Woodland litter", 2D) = "white" {}
        [Normal] _LitterNormal ("Litter normals", 2D) = "bump" {}
        _GravelTex ("Gravel", 2D) = "white" {}
        [Normal] _GravelNormal ("Gravel normals", 2D) = "bump" {}
        [Normal] _SandNormal ("Sand normals", 2D) = "bump" {}
        _BareTiling ("Heath tiling (per metre)", Float) = 0.3
        _LitterTiling ("Litter tiling (per metre)", Float) = 0.3
        _GravelTiling ("Gravel tiling (per metre)", Float) = 0.35
        _SandTiling ("Sand tiling (per metre)", Float) = 0.3
        _GameGround ("The game's ground is lent (0 or 1)", Float) = 0
        _PisteCentre ("Pistes fall away from (world x, -, z)", Vector) = (0, 0, 0, 0)
        _GlowMap ("The Christmas lights' light on the snow (the build bakes it: rgb the bulbs and strings, twice over; alpha the lamps)", 2D) = "black" {}
        _GlowBox ("Light pools: world x0, z0, 1 / width, 1 / depth", Vector) = (0, 0, 0, 0)
        _GlowStrength ("Light pools: one over what the map's light is multiplied by", Range(0, 2)) = 0.5
        _LampGlow ("Lamps' pools (the map's alpha): colour times strength", Color) = (0.3, 0.24, 0.165, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half4 _ShadeColor;
            float _SparkleAmount;
            float _SparkleDistance;
            float _Loose;
            half4 _PathColor;
            half4 _RockColor;
            float _RockLine;
            float _RockTiling;
            half4 _BareColor;
            half4 _SandColor;
            float _GroundTiling;
            float4 _PisteCentre;
            float _BareTiling;
            float _LitterTiling;
            float _GravelTiling;
            float _SandTiling;
            float _GameGround;
            float _WindTile;
            float _WindStrength;
            float _MacroTile;
            float _GrainTile;
            float _GrainStrength;
            float _TrackTile;
            float4 _MapsOn;
            float4 _GlowBox;
            float _GlowStrength;
            float4 _LampGlow;
        CBUFFER_END
        // The coloured light the island's strings of bulbs throw on the snow at night: a map baked by the build, lit as
        // far as Winter Walk says it is night (_BwmNight, 0 by day)
        TEXTURE2D(_GlowMap); SAMPLER(sampler_GlowMap);
        float _BwmNight;
        // The game's live sky cubemap (Winter Walk's Plugin.SkyCube hands it over, as to BWM/Ice and BWM/FogBox): the snow
        // mirrors it at grazing angles
        float _BwmSkyCubeOn;
        TEXTURECUBE(_BwmSkyCube); SAMPLER(sampler_BwmSkyCube);
        // Tracks pressed into the snow by players (BwmTrail.hlsl)
        #include "BwmTrail.hlsl"
        float TrailHeight(float2 xz) { return BwmTrailHeight(xz); }
        // An edge between two surfaces that stays about a pixel wide however near or far it is seen (a fixed-width
        // blend is a crisp line far away and a blurred band up close). 'fine' is added detail that shapes the edge
        // without widening it.
        float Crisp(float value, float fine, float edge)
        {
            return saturate((value + fine - edge) / max(fwidth(value) * 2.4, 0.035) + 0.5);
        }
        // The same where snow thins out over what it lies on (bare ground, rock, sand): never narrower than 'width', and
        // eased at both ends, so the snow goes thin before it stops; 'fine' still breaks the band up into grains. (Every
        // such edge was a pixel wide until 2026-11-30: the user asked for softer transitions between snow and no snow.)
        float Feather(float value, float fine, float edge, float width)
        {
            float t = saturate((value + fine - edge) / max(fwidth(value) * 2.4, width) + 0.5);
            return t * t * (3.0 - 2.0 * t);
        }
        // The generated maps (tools/snowtex.py; Kit.SetSnowMaps). They are all imported alike (repeating, trilinear, 16x
        // anisotropic), so each family is read through one sampler: a pass has sixteen at most.
        TEXTURE2D(_TrackNormal); SAMPLER(sampler_TrackNormal);
        TEXTURE2D(_TrackHeight);
        TEXTURE2D(_WindNormal); SAMPLER(sampler_WindNormal);
        TEXTURE2D(_WindHeight);
        TEXTURE2D(_WindHorizon);
        TEXTURE2D(_MacroMap);
        TEXTURE2D(_GrainNormal); SAMPLER(sampler_GrainNormal);
        TEXTURE2D(_GrainHeight);
        TEXTURE2D(_RockTex); SAMPLER(sampler_RockTex);
        TEXTURE2D(_BareTex); SAMPLER(sampler_BareTex);
        TEXTURE2D(_SandTex); SAMPLER(sampler_SandTex);
        // (sampled with the heath's sampler: the game's terrain textures all repeat, filtered alike)
        TEXTURE2D(_BareNormal);
        TEXTURE2D(_LitterTex);
        TEXTURE2D(_LitterNormal);
        TEXTURE2D(_GravelTex);
        TEXTURE2D(_GravelNormal);
        TEXTURE2D(_SandNormal);

        // (for noise coarser than a metre only: see Hash21i)
        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float3 Hash33(float3 p)
        {
            p = frac(p * float3(0.1031, 0.1030, 0.0973));
            p += dot(p, p.yxz + 33.33);
            return frac((p.xxy + p.yxx) * p.zyx);
        }

        float ValueNoise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = Hash21(i), b = Hash21(i + float2(1, 0)), c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        // The same noise on a whole-number hash, for every scale of about a cell a metre and finer. Hash21 multiplies the
        // lattice point by 456.21: a kilometre or two from the world's origin the product is in the millions, where a
        // float has steps of a quarter to four, and frac() has four, two or one value left. Worked out 2026-12-21 for the
        // island's own coordinates: at -1300, -1300 the grit's noise (61 cells a metre) was 0 everywhere and its coarser
        // one topped out under its threshold, so old snow never showed its grit; the sun cups' lattice repeated in whole
        // rows (bands, not cups). The coarse noises (ice sheets, mottle, joints) keep Hash21: it has precision enough
        // there, and changing them would move every ice sheet on the island.
        float Hash21i(float2 p)
        {
            uint2 x = uint2(int2(p));
            uint2 q = 1103515245u * ((x >> 1u) ^ x.yx);
            uint n = 1103515245u * (q.x ^ (q.y >> 3u));
            return (float)(n >> 8u) * (1.0 / 16777216.0);
        }
        float ValueNoiseFine(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = Hash21i(i), b = Hash21i(i + float2(1, 0)), c = Hash21i(i + float2(0, 1)), d = Hash21i(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        // Noise in space, not on the map: the same on a cliff's face as on level ground, so nothing drawn with it
        // runs down a steep face in streaks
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
            // "ForwardOnly" is drawn by both of URP's rendering paths. With plain "UniversalForward" the game drew
            // nothing at all, which is what a deferred renderer does with a shader that has no G-buffer pass.
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "BwmSunShadowKeywords.hlsl"      // the sun's shadow, the same at every quality setting (BwmSunShadow.hlsl)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmSnowCommon.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            #include "BwmSnowLights.hlsl"  // the lamps' and the Christmas lights' glints
            #include "BwmCover.hlsl"
            #include "BwmPrints.hlsl"      // footprints (Winter Walk's SnowSteps): a finer window than the tracks'
            #include "BwmBurn.hlsl"      // (fire) ground a fire has scorched: char, a melt that runs outward, a bed of coals
            #include "BwmDriftSnow.hlsl"      // (snow-air) spindrift's streams painted on the snow, out to 90 m

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;      // red = 1 fresh snow ... 0 a trodden path (a mesh with no colours is all fresh)
                float2 uv : TEXCOORD0;    // x: needle litter under conifers; y: scree at a rock's foot
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float path : TEXCOORD3;
                float2 ground : TEXCOORD4;      // x bare ground, y sand
                float form : TEXCOORD5;         // vertex alpha: 0.5 level, less in a hollow, more on a crest
                float2 under : TEXCOORD6;       // x needle litter, y scree
                float3 fromEye : TEXCOORD7;     // the place less the camera's: small numbers, which interpolate exactly where a
                                                // world position 2 km from the origin has steps of a quarter of a millimetre
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                o.path = 1.0 - v.color.r;
                o.ground = v.color.gb;
                o.form = v.color.a;
                o.under = v.uv;
                o.fromEye = p.positionWS - _WorldSpaceCameraPos;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 positionWS = i.positionWS;
                float3 viewVector = GetWorldSpaceViewDir(positionWS);
                float viewDistance = length(viewVector);
                float3 v = viewVector / max(viewDistance, 1e-4);
                // (a zero-length normal made the pixel NaN, which the game's bloom spread into a glowing disc: up instead)
                float3 ground = dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0);
                // A pixel's two sides on the surface, in metres. Every texture read inside a branch below is given its
                // footprint from these (a read that works its own out is not allowed in a branch, and the compiler then
                // runs both sides: the point of the branches is not to)
                float3 pixelX = ddx(i.fromEye), pixelY = ddy(i.fromEye);
                float foot = max(length(pixelX), length(pixelY));

                // The snowpack as it is now (BwmCover.hlsl), read once: thinner than the authored winter's least (about
                // 60 mm, at the shore) the ground shows through, fresh snow buries the heath again, and bare ground is wet
                // while it thaws (a thing made of snow, a ball or a block, is no ground: with the thaw of the place it lay
                // in, it turned to rock)
                float3 cov = _Loose > 0.5 ? float3(300.0, 0.0, 0.0) : BwmCoverAt(positionWS);
                // ...the age of its surface (old within minutes of sunshine, fresh after any snowfall), and how new it is
                float4 onThings = _Loose > 0.5 ? float4(1.0, 1.0, 0.0, 0.0) : BwmCover2All(positionWS);
                float agedRaw = BwmSnowAge(onThings.x);
                float thin = 1.0 - smoothstep(4.0, 50.0, cov.x), buried = smoothstep(8.0, 60.0, cov.y), holds = smoothstep(5.0, 40.0, cov.x);
                // Powder: new snow lying, not yet old. After a blizzard the island is smooth, white and glittering, its
                // paths half buried; within minutes of sun, or twenty of weather, the surface settles and the wind's carving
                // comes back. (The fresh snow alone will not do: above 240 m it never melts, so it would say "new" for good.)
                float powderRaw = saturate(smoothstep(6.0, 60.0, cov.y) * smoothstep(0.25, 0.85, onThings.w) * (1.0 - agedRaw) * BwmTune(_BwmSnowTune2.z));

                // Tracks and footprints: where players have pressed the snow down and heaped it aside. The eye's ray is
                // followed down into them (a march through the height field), so floors and far walls sit below the
                // surface instead of being painted on it.
                float trail = 0.0;              // metres at the point seen: below 0 pressed down, above 0 heaped
                float trailH = 0.0, trough = 0.0;      // the same before fading, and the tracks' trough alone there
                float2 trailSlope = 0.0;        // its lean, to add to the normal
                float2 trailSeen = positionWS.xz;      // where the ray meets the pressed snow
                float trailFade = _BwmTrail * (1.0 - smoothstep(_BwmTrailParams.y, _BwmTrailParams.z, viewDistance));
                float printFade = BwmPrintFade(viewDistance) * step(0.5, _BwmTrail);
                trailFade *= step(_Loose, 0.5); printFade *= step(_Loose, 0.5);
                if (trailFade > 0.0)
                {
                    // how deep to look: as deep as the snow lies here (a track is never deeper than its snow)
                    float deepest = clamp(cov.x * 0.001 + 0.015, 0.03, 0.26);
                    // metres sideways for each metre the ray goes down. The windows are laid out by world x and z and hold a
                    // depth pressed straight down, so on a slope the ray's depth under the snow goes by how it meets the
                    // slope, not by how steeply it points at the world's level: with -v.xz / v.y (until 2026-12-21) a track
                    // on a 30 degree piste seen from above drew a quarter as deep as it was, and from below swam sideways
                    // (SnowLook.OldTrackMarch is the old line, to compare on a piste)
                    float2 across = _BwmSnowTune4.z > 0.5 ? -v.xz / max(v.y, 0.12) : -v.xz * (ground.y / max(dot(v, ground), 0.12));
                    float2 seen = positionWS.xz;
                    float2 run = across * deepest;
                    float lowest = min(min(BwmSnowSurface(seen, printFade), BwmSnowSurface(seen + run * 0.25, printFade)),
                        min(min(BwmSnowSurface(seen + run * 0.5, printFade), BwmSnowSurface(seen + run * 0.75, printFade)), BwmSnowSurface(seen + run, printFade)));
                    if (lowest < -0.002)
                    {
                        // steps of a texel and a quarter of the finest window here, then the crossing halved six times
                        // between the last step above the snow and the first below it (eight fixed steps and one guess
                        // between them drew every steep wall as a stack of slices: the user's "tiered cliffs", 2026-12-13)
                        float texel = printFade > 0.01 ? _BwmPrintParams.w : _BwmTrailParams.w;
                        int steps = (int)clamp(length(run) / (texel * 1.25), 8.0, 64.0);
                        float lo = 0.0, hi = deepest;
                        bool found = false;
                        [loop] for (int k = 1; k <= steps; k++)
                        {
                            float depth = deepest * k / steps;
                            if (-BwmSnowSurface(seen + across * depth, printFade) - depth <= 0.0) { hi = depth; found = true; break; }
                            lo = depth;
                        }
                        if (found)
                        {
                            [unroll] for (int r = 0; r < 6; r++)
                            {
                                float middle = (lo + hi) * 0.5;
                                if (-BwmSnowSurface(seen + across * middle, printFade) - middle <= 0.0) hi = middle; else lo = middle;
                            }
                        }
                        seen += across * (found ? (lo + hi) * 0.5 : deepest);
                    }
                    trailSeen = seen;
                    trough = BwmTrailHeight(seen);
                    trailH = BwmSnowSurface(seen, printFade);
                    trail = trailH * trailFade;
                    // its lean: the trough's across a texel and a half of its window (19 cm: across one, every wall was a
                    // hard dark line), a print's across a texel and a half of the prints' window, wherever a print is seen
                    float reach = _BwmTrailParams.w * 1.5;
                    float2 slope = float2(TrailHeight(seen - float2(reach, 0)) - TrailHeight(seen + float2(reach, 0)), TrailHeight(seen - float2(0, reach)) - TrailHeight(seen + float2(0, reach))) / (2.0 * reach);
                    if (printFade > 0.0)
                    {
                        float pr = _BwmPrintParams.w * 1.5;
                        float2 slopeP = float2(BwmSnowSurface(seen - float2(pr, 0), printFade) - BwmSnowSurface(seen + float2(pr, 0), printFade),
                            BwmSnowSurface(seen - float2(0, pr), printFade) - BwmSnowSurface(seen + float2(0, pr), printFade)) / (2.0 * pr);
                        slope = lerp(slope, slopeP, saturate(abs(trailH - trough) / 0.004));
                    }
                    trailSlope = slope * trailFade;
                }
                // how far the point seen lies below the snow round it (6 cm each way): a print in the floor of a trench is a
                // hole in it, though the trench is already as deep as the shade of depth goes
                float cavity = 0.0;
                if (trailFade > 0.0 && trailH < -0.003)
                {
                    const float around = 0.06;
                    float level = (BwmSnowSurface(trailSeen + float2(around, 0), printFade) + BwmSnowSurface(trailSeen - float2(around, 0), printFade)
                        + BwmSnowSurface(trailSeen + float2(0, around), printFade) + BwmSnowSurface(trailSeen - float2(0, around), printFade)) * 0.25;
                    cavity = saturate((level - trailH) / 0.035) * trailFade;
                }
                // (a walked trench is deeper than a slid groove; the trodden colour creeps raggedly up its wall: over 14 mm of depth
                // it switched at one height, a hard line along every track until 2026-11-30)
                // (since 2026-12-13 a walker's trough is a swale of 15 to 25 mm with the prints in it: near the eye the prints are
                // what is trodden, and the trodden snow's texture of boot prints only shows further off, where the prints have gone)
                float walked = smoothstep(0.012, 0.05, -trough * trailFade + (ValueNoiseFine(positionWS.xz * 7.0) - 0.5) * 0.016) * (1.0 - 0.8 * printFade);
                float printed = saturate((trough - trailH) / 0.012) * trailFade;      // a print's floor: packed by the foot

                // Paths: trodden snow, packed and covered in boot prints, without glints. The edge is ragged and
                // follows the prints themselves, so stray ones wander off it. (The trodden snow's maps are read only
                // where a path or a walked trench may be: below a tenth of the mesh's mark the edge cannot reach.)
                float2 trackUV = positionWS.xz / _TrackTile;
                float3 trackN = float3(0, 0, 1);
                float trackCavity = 0.5;      // 0 in a print
                [branch] if (i.path > 0.1 || walked > 0.0)
                {
                    float2 trackDX = pixelX.xz / _TrackTile, trackDY = pixelY.xz / _TrackTile;
                    trackN = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_TrackNormal, sampler_TrackNormal, trackUV, trackDX, trackDY));
                    trackCavity = SAMPLE_TEXTURE2D_GRAD(_TrackHeight, sampler_TrackNormal, trackUV, trackDX, trackDY).g;
                }
                float path = smoothstep(0.42, 0.58, i.path + (ValueNoiseFine(positionWS.xz * 0.9) - 0.5) * 0.35 + (0.5 - trackCavity) * 0.25);
                // (the authored paths' wide edges: a band along each side. On a track's 2 cm wall the same terms drew a dark line)
                float pathEdge = path * (1.0 - path) * 4.0 * (1.0 - 0.4 * powderRaw);
                path *= 1.0 - 0.4 * powderRaw;      // new snow lies over the trodden paths, until somebody treads them again
                path = max(path, walked);      // the floor of a walked trench is trodden snow too

                // The snow's surface, from the generated maps (tools/snowtex.py), laid over the ground from above: the
                // wind-carved map at its own size, and the crust, for the last metres. (The wind map's place slips slowly,
                // 5 m over 90, too slowly to bend the wind's lines: no two of its 12 m tiles then line up, seen from the air.)
                float2 slip = (float2(ValueNoise(positionWS.xz * 0.011 + 31.0), ValueNoise(positionWS.xz * 0.011 + 77.0)) - 0.5) * (5.0 * BwmTune(_BwmSnowTune3.z));
                float2 windUV = (positionWS.xz + slip) / _WindTile;
                float3 windN = UnpackNormal(SAMPLE_TEXTURE2D(_WindNormal, sampler_WindNormal, windUV));
                float3 windH = SAMPLE_TEXTURE2D(_WindHeight, sampler_WindNormal, windUV).rgb;      // loose crystals, cavity, scoured flats
                float4 windO = SAMPLE_TEXTURE2D(_WindHorizon, sampler_WindNormal, windUV);         // how high the surface stands towards +x, +z, -x, -z
                float3 grainN = float3(0, 0, 1);
                float grainCavity = 0.5;
                float grainFade = saturate(1.0 - viewDistance / 10.0);
                [branch] if (viewDistance < 12.0)      // (beyond, the crust is in its mips: a flat normal, at sixteen taps a read)
                {
                    float2 grainUV = positionWS.xz / _GrainTile, grainDX = pixelX.xz / _GrainTile, grainDY = pixelY.xz / _GrainTile;
                    grainN = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_GrainNormal, sampler_GrainNormal, grainUV, grainDX, grainDY));
                    grainN.xy *= saturate((12.0 - viewDistance) * 0.5);
                    grainCavity = lerp(0.5, SAMPLE_TEXTURE2D_GRAD(_GrainHeight, sampler_GrainNormal, grainUV, grainDX, grainDY).g, saturate(_MapsOn.z));
                }

                // Drifts, from a map of their own (tools/snowtex.py: whalebacks 10 to 20 m apart lying across the wind,
                // steeper in their lee, over slow swells; and where the wind lays snow down or scours it), in place of
                // the three octaves of value noise there were until 2026-12-21. Read twice, at unlike sizes and turned 33
                // degrees to each other, so that it has no period a gondola or a plane could see. Its last channel makes
                // districts 10 to 50 m across that belong to the wind: scoured crust that shows its sastrugi and ripples
                // and gleams; soft, sparkling deposit in the lee.
                float macroOn = saturate(_MapsOn.y * BwmTune(_BwmSnowTune3.y));
                const float2 macroTurn = float2(0.8387, 0.5446);
                float2 turnedXZ = float2(positionWS.x * macroTurn.x + positionWS.z * macroTurn.y, positionWS.z * macroTurn.x - positionWS.x * macroTurn.y);
                float4 macroA = SAMPLE_TEXTURE2D(_MacroMap, sampler_WindNormal, positionWS.xz / _MacroTile);
                float4 macroB = SAMPLE_TEXTURE2D(_MacroMap, sampler_WindNormal, turnedXZ / (_MacroTile * 0.635) + float2(0.31, 0.67));
                float2 leanB = macroB.rg * 2.0 - 1.0;
                float2 macroTilt = ((macroA.rg * 2.0 - 1.0) * 0.6 + float2(leanB.x * macroTurn.x - leanB.y * macroTurn.y, leanB.y * macroTurn.x + leanB.x * macroTurn.y) * 0.5) * (0.25 * macroOn);
                float macroCavity = lerp(0.5, macroA.b * 0.6 + macroB.b * 0.4, macroOn);
                float deposited = lerp(0.5, smoothstep(0.25, 0.75, macroA.a * 0.55 + macroB.a * 0.45), macroOn);

                // On steep ground the maps laid from above stretch down the slope into streaks: there they are laid from
                // the side as well (as the rock is), blended by which way the ground faces. (Only there: on level ground
                // a map laid from the side has no width under a pixel, the filter's worst case, for a weight of nothing.)
                float3 twS = pow(abs(ground), 4.0);
                twS /= twS.x + twS.y + twS.z;
                float3 sideTilt = float3(0, 0, 0);
                [branch] if (twS.x + twS.z > 0.02)
                {
                    float2 sideXDX = pixelX.zy / _WindTile, sideXDY = pixelY.zy / _WindTile, sideZDX = pixelX.xy / _WindTile, sideZDY = pixelY.xy / _WindTile;
                    float3 windNX = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_WindNormal, sampler_WindNormal, positionWS.zy / _WindTile, sideXDX, sideXDY));
                    float3 windNZ = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_WindNormal, sampler_WindNormal, positionWS.xy / _WindTile, sideZDX, sideZDY));
                    windH = windH * twS.y + SAMPLE_TEXTURE2D_GRAD(_WindHeight, sampler_WindNormal, positionWS.zy / _WindTile, sideXDX, sideXDY).rgb * twS.x
                        + SAMPLE_TEXTURE2D_GRAD(_WindHeight, sampler_WindNormal, positionWS.xy / _WindTile, sideZDX, sideZDY).rgb * twS.z;
                    sideTilt = float3(0, windNX.y, windNX.x) * twS.x + float3(windNZ.x, windNZ.y, 0) * twS.z;
                }
                windN.xy *= twS.y; macroTilt *= twS.y; grainN.xy *= saturate(twS.y * 1.5);

                // Rock where the ground itself (not the snow's relief) is steep. The snow line is ragged at three
                // scales and follows the snow's own relief, and its edge is crisp: thin snow lies or it does not
                float ragged = (Noise3(positionWS * 0.13 + 2.0) - 0.5) * 0.26 + (Noise3(positionWS * 0.45) - 0.5) * 0.16 + (Noise3(positionWS * 1.9) - 0.5) * 0.07;
                // (the snow's own relief and the crust map's grain shape the edge up close)
                float rockValue = ground.y + ragged;
                float rock = 1.0 - Feather(rockValue, (windH.g - 0.5) * 0.1 + grainN.y * 0.06, _RockLine, 0.075);
                float steepRock = rock;      // (rock by its steepness alone: what snow may lie on. The tide line's rock comes below)

                // bare ground and sand where the snow is thin
                float groundIn = max(i.ground.x * (1.0 - buried), thin);
                // (three sizes of patch, so a bare place is a scatter of small ones with a ragged edge, not one blob)
                float patchy = Noise3(positionWS * 0.21) * 0.42 + Noise3(positionWS * 0.9 + 5.0) * 0.33 + Noise3(positionWS * 2.9 + 3.7) * 0.25;
                // where the snow is thin the ground shows first in the troughs between the wind's ridges
                // (in a thaw the snow under the firs goes first: their litter shows through round the trunks, tree wells that
                // fill again in the next snowfall)
                float underTrees = smoothstep(0.25, 0.7, i.under.x + (patchy - 0.5) * 0.4);
                groundIn = max(groundIn, underTrees * agedRaw * 0.95 * (1.0 - buried));
                float sand = smoothstep(0.3, 0.6, i.ground.y + (patchy - 0.5) * 0.25) * (1.0 - buried * 0.85);
                // No snow at the waterline or under it: the sea keeps a ragged band of rock wet and bare (sand, in the
                // bays), and the seabed below is rock, darker the deeper it lies
                // (on gentle shores, in stretches, the band is shingle: the game's own gravel, wet and dark by the water,
                // and wider)
                float shingle = (_GameGround > 0.5 ? 1.0 : 0.0) * smoothstep(0.8, 0.93, ground.y)
                    * Crisp(Noise3(positionWS * 0.035 + 17.0) + (patchy - 0.5) * 0.3, 0.0, 0.44) * (1.0 - sand);
                float tide = 1.0 - Crisp(positionWS.y + (patchy - 0.5) * 0.7, grainN.x * 0.05, lerp(0.62, 1.35, shingle));
                rock = max(rock, tide * (1.0 - sand));

                // What a pixel may need: the bare ground's textures only where the snow is thin, the mesh marks sand, or
                // the tide line is near; the rock's only where rock, or that bare ground (scree, shingle and the ground
                // above 30 m are the rock's colour), may show. Pure snow, most of the island, reads neither.
                bool earthMay = groundIn > 0.01 || i.ground.y > 0.01 || tide > 0.0;
                bool rockMay = rock > 0.002 || earthMay;

                float strata = 0.5;
                float3 rockColor = _RockColor.rgb, bareRock = _RockColor.rgb;
                [branch] if (rockMay)
                {
                    strata = Noise3(positionWS * float3(0.11, 0.3, 0.11)) * 0.7 + Noise3(positionWS * 0.5 + 7.0) * 0.3;      // beds lying flat, as rock does
                    // granite: the texture projected from all three sides, blended by how much the face looks each way
                    // (one projection stretches on faces between them)
                    float3 rockTex = SAMPLE_TEXTURE2D_GRAD(_RockTex, sampler_RockTex, positionWS.zy * _RockTiling, pixelX.zy * _RockTiling, pixelY.zy * _RockTiling).rgb * twS.x
                        + SAMPLE_TEXTURE2D_GRAD(_RockTex, sampler_RockTex, positionWS.xz * _RockTiling, pixelX.xz * _RockTiling, pixelY.xz * _RockTiling).rgb * twS.y
                        + SAMPLE_TEXTURE2D_GRAD(_RockTex, sampler_RockTex, positionWS.xy * _RockTiling, pixelX.xy * _RockTiling, pixelY.xy * _RockTiling).rgb * twS.z;
                    // big-scale mottling and dark cracks, so a cliff reads as granite from a distance too
                    float mottle = (ValueNoise(positionWS.zy * 0.05) * 0.6 + ValueNoise(positionWS.zy * 0.15 + 4.0) * 0.4) * twS.x
                        + (ValueNoise(positionWS.xz * 0.05) * 0.6 + ValueNoise(positionWS.xz * 0.15 + 4.0) * 0.4) * twS.y
                        + (ValueNoise(positionWS.xy * 0.05) * 0.6 + ValueNoise(positionWS.xy * 0.15 + 4.0) * 0.4) * twS.z;
                    // joints as granite has them: long vertical cracks, and fainter horizontal sheeting, drawn on each
                    // face from its own side (noise over plain height would draw contour lines)
                    float2 faceX = positionWS.zy, faceZ = positionWS.xy;
                    float jointX = smoothstep(0.9, 0.985, 1.0 - abs(ValueNoise(float2(faceX.x * 0.12, faceX.y * 0.035) + 3.0) * 2.0 - 1.0))
                        + 0.6 * smoothstep(0.92, 0.99, 1.0 - abs(ValueNoise(float2(faceX.x * 0.03, faceX.y * 0.14) + 8.0) * 2.0 - 1.0));
                    float jointZ = smoothstep(0.9, 0.985, 1.0 - abs(ValueNoise(float2(faceZ.x * 0.12, faceZ.y * 0.035) + 5.0) * 2.0 - 1.0))
                        + 0.6 * smoothstep(0.92, 0.99, 1.0 - abs(ValueNoise(float2(faceZ.x * 0.03, faceZ.y * 0.14) + 1.0) * 2.0 - 1.0));
                    float cracks = saturate((jointX * twS.x + jointZ * twS.z) / max(twS.x + twS.z, 0.001)) * saturate(1.0 - twS.y * 1.5);
                    rockColor = _RockColor.rgb * lerp(0.82, 1.1, strata) * rockTex * 1.6 * lerp(0.72, 1.18, mottle) * (1.0 - cracks * 0.14);
                    rockColor = lerp(rockColor, dot(rockColor, float3(0.34, 0.33, 0.33)) * float3(0.93, 0.98, 1.07), 0.7);      // cold grey on the cliffs too, not mud brown
                    bareRock = lerp(rockColor, dot(rockColor, float3(0.34, 0.33, 0.33)) * float3(0.93, 0.98, 1.07), 0.8);      // alpine rock is cold grey, not sandstone
                }
                // The snow on the rock: caught on its flatter parts, in patches with an edge (a soft dusting reads as a
                // smear); lying whole on whatever is not steep: snow under about 40 degrees, bare rock over about 52, a
                // broken edge between (an even speckle over every face read as noise, not as snow on a mountain; a soft
                // blend from 40 to 52 degrees read as blurred patches); and in the gullies and couloirs, where it slides
                // and collects: long tongues of snow down the rock with ragged edges (the mesh's vertex alpha is low in a
                // hollow, at a larger scale on steep ground). (Their noise only where rock is; the edges are worked out
                // outside the branch, as every edge must be.)
                float caughtValue = 0.0, lyingValue = 1.0, lyingFine = 0.0, gullyValue = 0.0;
                [branch] if (steepRock > 0.002)
                {
                    caughtValue = strata * 0.6 + Noise3(positionWS * 1.3 + 3.0) * 0.25 + Noise3(positionWS * 4.1) * 0.15;
                    lyingValue = ground.y + (Noise3(positionWS * 0.45 + 9.0) - 0.5) * 0.16 + (Noise3(positionWS * 2.3) - 0.5) * 0.07;
                    lyingFine = (Noise3(positionWS * 6.0) - 0.5) * 0.05;
                    gullyValue = saturate((0.47 - i.form) * 5.0) + (Noise3(positionWS * 0.35 + 5.0) - 0.5) * 0.35 + (Noise3(positionWS * 1.7) - 0.5) * 0.12;
                }
                float caught = Feather(caughtValue, grainN.x * 0.08, 0.54, 0.09);
                float lying = Feather(lyingValue, lyingFine + grainN.x * 0.03, 0.685, 0.07);
                float gully = Feather(gullyValue, grainN.x * 0.05, 0.5, 0.11);
                // (no drawn ledge streaks: they read as paths painted across the rock; the ledges are the cliff bands' own)
                // How much of the rock the snow covers. Until 2026-12-21 this was mixed into the rock's colour: snow on a
                // ledge then took the rock's shade (a quarter more red than the snow slope it joined), no glints and no
                // sheen. Now it is kept as an amount, and that much of the rock is lit as snow.
                float rockSnow = max(max(lying * 0.95, gully * 0.92), saturate((ground.y - 0.45) * 2.5) * caught * 0.1) * holds * (1.0 - tide);
                float rockBare = rock * (1.0 - rockSnow);

                // The ground under thin snow is the game's own: heath, woodland litter under the conifers, gravel where
                // the wind or feet have scoured it, each texture at its own size and with its normal map, so a bare patch
                // is the same stuff a walker sees on the old island, not a smear. (Before Winter Walk lends them, or in
                // the editor, the older single heath texture stands in.)
                float2 groundUV = positionWS.xz * _GroundTiling;
                float heathTiling = _GameGround > 0.5 ? _BareTiling : _GroundTiling;
                float2 heathUV = positionWS.xz * heathTiling;
                float3 heathTex = float3(0.5, 0.5, 0.5), litterTex = float3(0.5, 0.5, 0.5), gravelTex = float3(0.5, 0.5, 0.5), shingleTex = float3(0.5, 0.5, 0.5), sandTex = float3(0.5, 0.5, 0.5);
                [branch] if (earthMay)
                {
                    float2 earthDX = pixelX.xz, earthDY = pixelY.xz;
                    heathTex = SAMPLE_TEXTURE2D_GRAD(_BareTex, sampler_BareTex, heathUV, earthDX * heathTiling, earthDY * heathTiling).rgb;
                    litterTex = SAMPLE_TEXTURE2D_GRAD(_LitterTex, sampler_BareTex, positionWS.xz * _LitterTiling, earthDX * _LitterTiling, earthDY * _LitterTiling).rgb;
                    gravelTex = SAMPLE_TEXTURE2D_GRAD(_GravelTex, sampler_BareTex, positionWS.xz * _GravelTiling, earthDX * _GravelTiling, earthDY * _GravelTiling).rgb;
                    float shingleTiling = _GravelTiling * 1.7;
                    shingleTex = SAMPLE_TEXTURE2D_GRAD(_GravelTex, sampler_BareTex, positionWS.xz * shingleTiling, earthDX * shingleTiling, earthDY * shingleTiling).rgb;
                    // sand: the game's own beach sand at its size; or (before it is lent) the texture at two sizes (one
                    // alone is a blur at a walker's feet)
                    if (_GameGround > 0.5)
                        sandTex = SAMPLE_TEXTURE2D_GRAD(_SandTex, sampler_SandTex, positionWS.xz * _SandTiling, earthDX * _SandTiling, earthDY * _SandTiling).rgb;
                    else
                        sandTex = SAMPLE_TEXTURE2D_GRAD(_SandTex, sampler_SandTex, groundUV * 0.7, earthDX * (_GroundTiling * 0.7), earthDY * (_GroundTiling * 0.7)).rgb
                            * (0.6 + 0.8 * SAMPLE_TEXTURE2D_GRAD(_SandTex, sampler_SandTex, groundUV * 4.3, earthDX * (_GroundTiling * 4.3), earthDY * (_GroundTiling * 4.3)).g);
                }
                float scoured = saturate(pathEdge + (patchy - 0.5) * 0.3) * (1.0 - underTrees);      // (along path edges only: on every crest it left grey patches)
                // its height, read from its brightness: snow lies in the low parts first and the high parts show through
                float groundHeight = dot(lerp(lerp(heathTex, gravelTex, scoured), litterTex, underTrees), float3(0.33, 0.34, 0.33)) * 2.2 - 0.5;
                // the edge of thin snow follows that ground: tussock tops and stones come through first
                float bareValue = _GameGround > 0.5 ? groundIn * 0.85 + (patchy - 0.5) * 0.4 + (groundHeight - 0.45) * 0.3 : groundIn * 0.85 + (patchy - 0.5) * 0.5;
                float bareFine = _GameGround > 0.5 ? (0.5 - windH.g) * 0.25 + grainN.x * 0.12 : (0.5 - windH.g) * 0.35 + grainN.x * 0.2;
                float bareMay = earthMay ? 1.0 - path * 0.45 : 0.0;
                float bare = Feather(bareValue, bareFine, 0.65, 0.15) * bareMay;
                // (every edge, outside the branches)
                float screeEdge = Crisp(i.under.y, (patchy - 0.5) * 0.5, 0.5);
                // snow left in the low parts of the ground (between tussocks, in the hollows of the litter), with an edge
                float pockets = Feather(0.62 - groundHeight * 0.55 + (patchy - 0.5) * 0.35, windH.g * 0.2, 0.55, 0.12) * (_GameGround > 0.5 ? 1.0 : 0.0);
                float sandSnow = Feather(patchy + (positionWS.y - 1.2) * 0.25, windH.g * 0.3 + grainN.x * 0.1, 0.72, 0.12);
                // an ice rim: a ragged white line of ice where the water meets the land
                float iceRim = Crisp(0.14 - abs(positionWS.y - 0.04) + (ValueNoiseFine(positionWS.xz * 0.8) - 0.5) * 0.12, 0.0, 0.0);
                float wet = 1.0 - smoothstep(0.15, 0.9, positionWS.y);
                float3 earth = _BareColor.rgb;
                [branch] if (earthMay)
                {
                    float3 heath, litter;
                    if (_GameGround > 0.5)
                    {
                        heath = lerp(heathTex, gravelTex, scoured) * float3(0.95, 0.97, 1.0);      // a little colder under a winter sky
                        litter = litterTex * 0.92;
                    }
                    else
                    {
                        heath = _BareColor.rgb * heathTex * 1.7;
                        litter = float3(0.40, 0.29, 0.19) * (0.8 + 0.4 * ValueNoiseFine(positionWS.xz * 9.0));
                    }
                    float3 scree = bareRock * (0.7 + 0.55 * step(0.5, ValueNoiseFine(positionWS.xz * 7.0 + 2.0))) * (0.85 + 0.3 * ValueNoiseFine(positionWS.xz * 23.0));
                    heath = lerp(lerp(heath, scree, screeEdge), litter, underTrees);
                    float3 bareColor = lerp(heath, bareRock, max(smoothstep(0.93, 0.8, ground.y), smoothstep(30.0, 46.0, positionWS.y)) * (1.0 - smoothstep(0.3, 0.6, i.under.x)));
                    bareColor = lerp(bareColor, _Color.rgb * 0.92, max(pockets * 0.9, (_GameGround > 0.5 ? 0.04 : 0.12) + (_GameGround > 0.5 ? 0.06 : 0.22) * Noise3(positionWS * 5.0)) * lerp(0.2, 1.0, holds));      // and a thin frost over all of it (gone with the snow)
                    bareColor *= lerp(1.0, 0.62, cov.z);      // thawing ground is wet and dark
                    // sand: darker where the last wave wet it, with drifted snow lying on the upper beach in patches
                    float3 sandColor = _GameGround > 0.5
                        ? sandTex * lerp(1.0, 0.6, wet) * lerp(0.95, 1.03, windH.g)
                        : _SandColor.rgb * sandTex * 1.5 * lerp(1.0, 0.62, wet) * lerp(0.92, 1.06, windH.g);
                    sandColor = lerp(sandColor, _Color.rgb * 0.95, sandSnow * (1.0 - wet) * 0.9);
                    sandColor = lerp(sandColor, float3(0.84, 0.93, 0.98), iceRim * 0.9);
                    earth = lerp(bareColor, sandColor, sand);
                }
                // wet rock above the water (shingle, in stretches); under it the shallows are pale (the sea shows turquoise
                // over them) and the deep is dark
                float3 shingleColor = shingleTex * lerp(0.5, 0.85, smoothstep(0.0, 1.2, positionWS.y)) * float3(0.93, 0.96, 1.0);
                float3 aboveWater = lerp(bareRock * 0.62, shingleColor, shingle);
                rockColor = lerp(rockColor, positionWS.y > 0.0 ? aboveWater : bareRock * lerp(0.95, 0.3, smoothstep(-0.3, -5.0, positionWS.y)), tide);

                float earthy = saturate(max(bare, sand));
                float3 scorch = BwmScorchGround(positionWS, patchy, viewDistance, _Loose, cov, earth, earthy);      // (fire) char and a fire's melt on the ground (BwmBurn.hlsl)
                float snowy = (1.0 - rock) * (1.0 - earthy * 0.8);
                float snowLies = (1.0 - rockBare) * (1.0 - earthy);      // 1 where what is lit is snow (on level ground or on rock) .. 0 none
                // Ice: here and there in the hollows of level ground the wind has swept the snow off a sheet of blue ice
                float icy = Crisp(ValueNoise(positionWS.xz * 0.045 + 61.0) * 0.55 + ValueNoise(positionWS.xz * 0.19 + 7.0) * 0.3 + (0.5 - i.form) * 0.9, grainN.x * 0.03, 0.74)
                    * snowy * (1.0 - path) * smoothstep(0.965, 0.99, ground.y) * (1.0 - smoothstep(50.0, 90.0, positionWS.y));      // (none up the mountain: on the pistes it read as stains)
                // calmer and rougher stretches, so no two places look the same: where the wind scours, the crust shows its
                // sastrugi and ripples; where it lays snow down, the surface lies smooth. Packed paths are nearly flat
                float calm = lerp(1.15, 0.45, deposited);
                float pressed = smoothstep(0.004, 0.045, -trail), bank = smoothstep(0.004, 0.035, trail) * snowy;
                float groomed = saturate(-i.under.x) * snowy;      // groomed piste (a negative 'under.x')
                // (the drifts' own relief: not flattened by a thaw or by new snow, which only soften what lies on them)
                float reliefBig = (1.0 - path * 0.85) * (1.0 - pressed * 0.8) * (1.0 - icy * 0.92) * (1.0 - groomed * 0.92) * snowy;
                float relief = (1.0 - path * 0.85) * (1.0 - pressed * 0.8) * (1.0 - icy * 0.92) * snowy;
                // The snow's surface as the weather leaves it (BwmCover.hlsl): in sunshine fresh, wind-carved powder turns to
                // old, wet corn snow within minutes, as the firs unload, though the pack under it takes hours to go: the
                // wind's ripples melt down, sun cups open in it, it greys and gathers grit, and glistens; new snow puts the
                // powder back. (The user, of a thaw, 2026-11-30: the ground's "mounds of snow ... do not change much with
                // the melting cycle".)
                float aged = agedRaw * snowy * (1.0 - icy);
                relief *= 1.0 - 0.55 * aged;
                float powder = powderRaw * snowy * (1.0 - icy);
                relief *= 1.0 - 0.5 * powder;      // new snow lies soft over the wind's carving
                // groomed piste: the wind's relief rolled flat, and corduroy running down the fall line
                relief *= 1.0 - groomed * 0.92;      // (rolled smooth: wind ripples inside the poles contradicted the grooming)
                // (the lines run down the mountain from its top; they go once a pixel cannot hold them, or they ring. Their
                // count is whole for each 40 m ring of radius: two such counts half a ring apart are cross-faded, so no
                // ring's edge is a seam across the piste, as each was until 2026-12-21)
                float2 fall = positionWS.xz - _PisteCentre.xz;
                float fallLength = length(fall);
                float3 acrossFall = float3(-fall.y, 0, fall.x) / max(fallLength, 1.0);
                float fallAngle = atan2(fall.y, fall.x);
                float ringAt = max(fallLength, 20.0) / 40.0;
                float ringA = round(ringAt) * 40.0, ringB = (floor(ringAt) + 0.5) * 40.0;
                float ringShare = 1.0 - abs(frac(ringAt + 0.5) - 0.5) * 2.0;      // ring A's share: none where its count changes
                const float cordTurns = 6.2831853 / 0.14;
                float cordFade = saturate(1.0 - fwidth(fallAngle) * max(ringA, ringB) * cordTurns * 1.5);
                float cord = (sin(fallAngle * ringA * cordTurns) * ringShare + sin(fallAngle * ringB * cordTurns) * (1.0 - ringShare)) * groomed * cordFade;
                float2 tilt = _WindStrength * calm * windN.xy + _GrainStrength * grainN.xy * grainFade;
                tilt += grainN.xy * bank * 1.5;      // the heaped banks are loose and lumpy
                float2 cupTilt = 0.0;
                float cupHollow = 0.0;
                if (aged > 0.01 && viewDistance < 90.0)
                {
                    // sun cups: shallow hollows a third of a metre across with sharp rims between, worn into old snow
                    float2 q = positionWS.xz * 2.7;
                    float c0 = ValueNoiseFine(q) * 0.65 + ValueNoiseFine(q * 2.3 + 17.0) * 0.35;
                    float cx = ValueNoiseFine(q + float2(0.08, 0)) * 0.65 + ValueNoiseFine((q + float2(0.08, 0)) * 2.3 + 17.0) * 0.35;
                    float cz = ValueNoiseFine(q + float2(0, 0.08)) * 0.65 + ValueNoiseFine((q + float2(0, 0.08)) * 2.3 + 17.0) * 0.35;
                    float2 cup = float2(abs(cx - 0.5) - abs(c0 - 0.5), abs(cz - 0.5) - abs(c0 - 0.5)) / 0.08;
                    cupTilt = cup * 0.3 * aged * (1.0 - path) * (1.0 - pressed) * saturate(1.0 - viewDistance / 90.0);      // (the height is -|c - 0.5|: smooth hollows, sharp rims)
                    cupHollow = saturate(abs(c0 - 0.5) / 0.28) * aged * (1.0 - path) * saturate(1.0 - viewDistance / 90.0);
                }
                float3 n = normalize(ground + float3(macroTilt.x, 0, macroTilt.y) * reliefBig + float3(tilt.x, 0, tilt.y) * relief + sideTilt * (_WindStrength * calm * relief) + float3(windN.x + grainN.x * grainFade, 0, windN.y + grainN.y * grainFade) * (sand * 0.45)
                    + float3(trackN.x, 0, trackN.y) * (path * snowy) + float3(trailSlope.x, 0, trailSlope.y) * snowy + acrossFall * (cord * 0.4) + float3(cupTilt.x, 0, cupTilt.y));
                // the bare ground's own relief (the game's normal maps, laid from above: x along the world's x, y along z)
                [branch] if (_GameGround > 0.5 && earthy > 0.01)
                {
                    float2 bumpDX = pixelX.xz, bumpDY = pixelY.xz;
                    float3 bn = lerp(lerp(UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_BareNormal, sampler_BareTex, heathUV, bumpDX * heathTiling, bumpDY * heathTiling)),
                            UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_GravelNormal, sampler_BareTex, positionWS.xz * _GravelTiling, bumpDX * _GravelTiling, bumpDY * _GravelTiling)), scoured),
                        UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_LitterNormal, sampler_BareTex, positionWS.xz * _LitterTiling, bumpDX * _LitterTiling, bumpDY * _LitterTiling)), underTrees);
                    bn = lerp(bn, UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_SandNormal, sampler_BareTex, positionWS.xz * _SandTiling, bumpDX * _SandTiling, bumpDY * _SandTiling)), sand);
                    n = normalize(lerp(n, normalize(ground + float3(bn.x, 0, bn.y) * 1.2), earthy * (1.0 - rock)));
                }
                // Snow has an edge: where it ends over rock, heath or sand, near the eye, the normal leans as the side of a
                // layer 3.5 cm thick would, so the edge towards the sun lights up and the other is in shade. From a second
                // copy of the snow's edge made without the crust's grain (through the grain the slope is noise, a pixel at
                // a time) and without the tide line (which is a pixel wide at any distance: an outline along the whole
                // shore); gone once a pixel covers 2 cm, some 8 m out, where it would crawl; and gentle, since the user
                // asked for softer transitions between snow and no snow (2026-11-30).
                float rockSoft = 1.0 - Feather(rockValue, 0.0, _RockLine, 0.075);
                float rockSnowSoft = max(Feather(lyingValue, 0.0, 0.685, 0.07) * 0.95, Feather(gullyValue, 0.0, 0.5, 0.11) * 0.92) * holds;
                float liesSoft = (1.0 - rockSoft * (1.0 - rockSnowSoft)) * (1.0 - max(Feather(bareValue, 0.0, 0.65, 0.15) * bareMay, sand));
                float3 edgeAcross = cross(pixelY, ground), edgeAlong = cross(ground, pixelX);
                float edgeArea = dot(pixelX, edgeAcross);
                float3 edgeSlope = (ddx(liesSoft) * edgeAcross + ddy(liesSoft) * edgeAlong) / (abs(edgeArea) > 1e-12 ? edgeArea : 1e-12);      // the edge's slope over the ground, a metre
                float3 edgeLean = edgeSlope * (0.035 * BwmTune(_BwmSnowTune2.w) * saturate(1.0 - foot / 0.02));
                edgeLean *= min(1.0, 0.4 * rsqrt(max(dot(edgeLean, edgeLean), 1e-8)));      // (never more than 0.4)
                n = normalize(n - edgeLean);

                Light sun = BwmSun(positionWS);

                // Light, shade, colour, mirror and glints are the island's shared snow (BwmSnowCommon.hlsl): the snow on
                // rocks, trees and roofs is lit by the same functions.
                // The sun by colour on snow (blue reaches further round the terminator and across a shadow's edge); rock
                // and bare earth keep the one grey curve.
                float greyLit = saturate(dot(n, sun.direction) * 0.82 + 0.18) * sun.shadowAttenuation;
                float3 lit = BwmSnowSun(n, sun.direction, sun.shadowAttenuation);
                // A low sun rakes the wind's relief: each texel's horizon on the sun's bearing against the sun's height,
                // both in the slope's own frame, so a sastruga throws its shadow (the cavity's darkening of troughs, which
                // has no direction, stands in where the material has no map of horizons). Shadow only where there is a
                // ridge to cast one (a slope turned from the sun keeps its wrapped light), and far off, where the map's
                // mips hold the average horizon, the compare widens into the share of the ground that is lit.
                float sunUp = dot(sun.direction, ground);
                float3 sunFlat = sun.direction - ground * sunUp;
                float2 sunBearing = sunFlat.xz * rsqrt(max(dot(sunFlat.xz, sunFlat.xz), 1e-6));
                float4 bearingShare = max(float4(sunBearing.x, sunBearing.y, -sunBearing.x, -sunBearing.y), 0.0);
                bearingShare *= bearingShare;      // (they add to 1)
                float horizon = dot(windO * 0.75, bearingShare) * (_WindStrength * calm * relief * twS.y);
                float sunTangent = sunUp / max(length(sunFlat), 1e-3);
                float rakeWide = smoothstep(8.0, 30.0, viewDistance);
                float raked = smoothstep(horizon * (1.0 - rakeWide) - 0.03, horizon * (1.0 + rakeWide) + 0.05, sunTangent + 0.02);
                raked = lerp(1.0, raked, saturate(horizon * 20.0));
                float troughs = lerp(BwmSnowTroughs(sun.direction, windH.g, relief), raked, saturate(_MapsOn.x * BwmTune(_BwmSnowTune2.y)));
                lit *= troughs; greyLit *= troughs;
                // the walls of tracks and prints shade what lies below them from the sun: followed from the point seen
                // up towards the sun until the snow's surface, any snow higher than the way up casts its shadow
                if (trailH < -0.003 && trailFade > 0.0)
                {
                    float2 toward = _BwmSnowTune4.z > 0.5 ? sun.direction.xz / max(sun.direction.y, 0.1)
                        : sun.direction.xz * (ground.y / max(dot(sun.direction, ground), 0.1));      // metres sideways a metre up towards the sun (as 'across', above)
                    float occluded = 0.0;
                    [unroll] for (int sk = 1; sk <= 6; sk++)
                    {
                        float up = -trailH * sk / 6.0;
                        occluded = max(occluded, saturate((BwmSnowSurface(trailSeen + toward * up, printFade) - (trailH + up)) / 0.004));
                    }
                    float unshaded = 1.0 - occluded * trailFade * snowy;
                    lit *= unshaded; greyLit *= unshaded;
                }
                // Woods seen from afar (off unless SnowLook.FarWoods says): beyond the sun's shadow map no tree throws a
                // shadow, and the forest floor is as bright as an open snowfield; where the mesh says conifers stand, the
                // sun's light is taken down there, and a little of the sky's
                float woods = underTrees * lerp(1.0, GetMainLightShadowFade(positionWS), saturate(_BwmSunShadows)) * saturate(_BwmSnowSky.w);
                lit *= 1.0 - 0.5 * woods; greyLit *= 1.0 - 0.5 * woods;
                lit = lerp(float3(greyLit, greyLit, greyLit), lit, snowLies);

                float3 ambient = SampleSH(n);
                // Shade keeps the surface: less of the sky reaches a trough between the wind's ridges, or between the
                // grains of the crust in the last metres (under cloud, in shadow and at dusk the sky is the only light,
                // which is most of the island's hours; until 2026-12-21 the shade was one flat blue there)
                float skyTune = BwmTune(_BwmSnowTune.w);
                float3 snowShade = BwmSnowShade(_ShadeColor.rgb, ambient);
                float3 shade = snowShade * BwmSnowSkyReach(windH.g, 0.5 * relief * skyTune) * BwmSnowSkyReach(grainCavity, 0.3 * grainFade * relief * skyTune) * (1.0 - 0.15 * woods);
                float3 snowAlbedo = BwmSnowAlbedo(_Color.rgb, positionWS, windH.g, windH.b);
                snowAlbedo *= lerp(float3(1, 1, 1), lerp(float3(0.95, 0.97, 1.0), float3(1, 1, 1), deposited), macroOn);      // scoured crust is a touch greyer and bluer than the lee's deposit
                snowAlbedo = lerp(snowAlbedo, _Color.rgb * 1.02, 0.7 * powder);      // powder is one clean white
                snowAlbedo = lerp(snowAlbedo, float3(0.56, 0.73, 0.87) * (0.9 + 0.1 * ValueNoiseFine(positionWS.xz * 1.7)), icy * 0.85);
                // old snow: a little greyer and warmer, with grit and needles in it (more under the trees). (The grit drew
                // nowhere but near the plaza until 2026-12-21: see Hash21i. Each size goes once a pixel cannot hold it.)
                float grit = 0.0;
                if (aged > 0.01 && viewDistance < 40.0)
                    grit = (smoothstep(0.8, 0.93, ValueNoiseFine(positionWS.xz * 23.0)) * 0.5 * saturate(1.0 - foot / 0.035) + smoothstep(0.84, 0.96, ValueNoiseFine(positionWS.xz * 61.0 + 9.0)) * 0.5 * saturate(1.0 - foot / 0.012))
                        * BwmTune(_BwmSnowTune3.w) * saturate(1.0 - viewDistance / 40.0);
                snowAlbedo *= lerp(float3(1, 1, 1), float3(0.88, 0.875, 0.86) * (1.0 - saturate(grit * (0.22 + 0.4 * underTrees))) * (1.0 - 0.1 * cupHollow), aged);
                // trodden snow: packed and a little greyer, each print bluer and darker than the snow round it
                float3 pathAlbedo = _PathColor.rgb * (0.94 + 0.06 * ValueNoiseFine(positionWS.xz * 1.3)) * lerp(float3(0.82, 0.87, 0.97), float3(1.0, 1.0, 1.0), smoothstep(0.15, 0.5, trackCavity));
                snowAlbedo *= lerp(float3(1, 1, 1), float3(0.93, 0.95, 0.99), printed * 0.7);      // a print's packed floor: a touch greyer
                // what lies on level ground (snow, trodden snow, bare earth), and what a steep face shows (rock, and the snow
                // on it: the same snow, a little thinner and greyer)
                float3 rockFace = lerp(rockColor, float3(0.84, 0.93, 0.98), iceRim * 0.9);
                float3 snowColor = lerp(lerp(lerp(snowAlbedo, pathAlbedo, path), earth, earthy), lerp(rockFace, snowAlbedo * 0.92, rockSnow), rock);
                float3 shadeTint = BwmShadeTint(_ShadeColor.rgb);
                float3 earthShade = earth * shadeTint * BwmShadeLight(ambient, 0.16);
                float3 rockShade = rockFace * lerp(float3(1, 1, 1), shadeTint, 0.35) * BwmShadeLight(ambient, 0.16);      // rock in shade stays grey, not snow-blue
                shade = lerp(lerp(shade * lerp(1.0, 0.9, path), earthShade, earthy), lerp(rockShade, snowShade, rockSnow), rock);
                float3 color = shade + snowColor * sun.color * lit;      // sunlight adds to the sky's light: white in the sun, blue in shade (the user, 2026-11-22)

                // Hollows between drifts are a touch bluer; so is every dip in the land, and crests catch more light
                color = lerp(color, color * float3(0.90, 0.95, 1.0), saturate(0.55 - macroCavity));
                // tracks: a slid groove is packed smooth and a little greyer; a trench lies in the shade of its own
                // walls, deeper is darker; the banks heaped beside it are fresh loose snow
                float groove = pressed * (1.0 - walked) * snowy;
                color *= lerp(float3(1, 1, 1), float3(0.84, 0.89, 0.97), groove)
                    * lerp(float3(1, 1, 1), float3(0.74, 0.81, 0.95), smoothstep(0.0, 0.09, -trail) * 0.75 * snowy)
                    * lerp(float3(1, 1, 1), float3(0.80, 0.86, 0.96), cavity * 0.8 * snowy)
                    * (1.0 + 0.04 * bank);
                // a trail is trodden down into the snow: the low wall along each side of it is in shade
                color *= lerp(float3(1, 1, 1), float3(0.80, 0.86, 0.97), pathEdge * 0.7 * (1.0 - rock) * (1.0 - earthy));
                float hollow = saturate((0.5 - i.form) * 2.0), crest = saturate((i.form - 0.5) * 2.0);
                color *= lerp(float3(1, 1, 1), float3(0.80, 0.87, 0.98), hollow * (1.0 - rockBare)) * (1.0 + crest * 0.07);
                // snow that is melting greys a little, however deep it lies (BwmCover.hlsl: the snow's wetness); its glisten
                // is the mirror's, below
                float wetSnow = max(onThings.z, aged * 0.6) * snowLies * (1.0 - path * 0.5);
                color *= 1.0 - 0.06 * wetSnow;

                // Glints (BwmSnowCommon.hlsl): the flakes at this pixel, for every light to fire. More on fresh powder and
                // on the lee's deposit, and where the wind map says loose crystals lie; fewer on old snow; none on paths,
                // prints, ice, rock and earth
                float sparkle = (1.0 - path) * (1.0 - printed) * (1.0 - icy) * snowLies;
                float crystals = lerp(0.5, 1.8, lerp(0.5, windH.r, saturate(_MapsOn.w)));
                float flakes = (1.0 - 0.7 * aged) * (1.0 + 1.5 * powder) * lerp(1.0, lerp(0.5, 1.6, deposited), macroOn) * crystals;
                BwmGlint glint = BwmGlintAt(i.fromEye, pixelX.xz, pixelY.xz, n, viewDistance, _SparkleAmount * sparkle * BwmTune(_BwmSnowTune.x), _SparkleDistance, flakes);
                float3 glints = sun.color * (sun.shadowAttenuation * saturate(dot(n, sun.direction) * 4.0)) * BwmGlintLit(glint, v, sun.direction);
                float3 lampGlints = float3(0, 0, 0);

                // Lamps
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
                            color += snowColor * arrives * saturate(dot(n, lamp.direction) * 0.7 + 0.3);
                            lampGlints += BwmSnowLightGlints(arrives, lamp.direction, n, v, glint);      // (a torch fires the flakes too)
                        }
                    LIGHT_LOOP_END
                }
                #endif
                // the island's lamps (with the fireworks' flares) and its Christmas lights, lit for real: the nearest of each
                float3 lampLight = BwmLampLight(positionWS, n, 0.3), glowLight = BwmGlowLight(positionWS, n, 0.3);
                color += snowColor * (lampLight + glowLight);
                lampGlints += BwmSnowLampGlints(positionWS, n, v, glint);
                color += min(glints, 12.0) + lampGlints;
                color += BwmScorchGlow(positionWS, scorch, viewDistance);      // (fire) the coals in the char: light of their own

                // The mirror (BwmSnowCommon.hlsl): one lobe for every state of snow, by its roughness: loose powder, wind
                // crust (the map's scoured flats, and where the wind scours), old wet snow, bare ice; wider far off, where
                // the maps' relief is in their mips. Towards a low sun, a glare across the snowfield.
                float snowOnly = (1.0 - path * 0.5) * snowLies;
                float flatsNow = saturate((windH.b + 0.35 * (1.0 - deposited) * macroOn) * (1.0 - powder));
                float rough = lerp(lerp(lerp(0.68, 0.45, flatsNow), 0.30, wetSnow), 0.14, icy);
                rough = max(rough, 0.5 * saturate(viewDistance / 400.0));
                color += sun.color * (sun.shadowAttenuation * BwmSnowMirror(n, v, sun.direction, rough) * 0.2 * BwmTune(_BwmSnowTune.y) * snowOnly);
                // ...and the sky itself at grazing angles (the game's own sky cubemap, blurred by the roughness): sunset on
                // one side, dusk on the other, where a rim of the sky's average gave one flat tint. None of it once the sky
                // gives no light (the nights are black, whatever the cube holds).
                float3 mirrored = reflect(-v, n);
                float fresnel = 0.02 + 0.98 * pow(1.0 - saturate(dot(n, v)), 5.0);
                float3 sky = max(ambient, 0.0);      // (until the cube is handed over, or if it has no mips: the sky's average, as the rim had)
                if (_BwmSkyCubeOn > 0.5 && _BwmSnowSky.y > 0.5)
                    sky = min(SAMPLE_TEXTURECUBE_LOD(_BwmSkyCube, sampler_BwmSkyCube, float3(mirrored.x, max(mirrored.y, 0.04), mirrored.z), lerp(2.5, 5.5, rough)).rgb, 4.0);
                sky *= saturate(BwmDaylight() * 3.0);
                color += sky * (fresnel * lerp(0.5, 0.18, rough) * 0.7 * BwmTune(_BwmSnowTune.z) * snowLies);

                if (_BwmNight > 0.001 && _GlowBox.z > 0.0)
                {
                    // the Christmas lights' light (rgb), and the lamps' own (alpha), as the build baked them: for the ones
                    // too far off to be lit for real (BwmGlow.hlsl, BwmLamps.hlsl). The ground takes the greater of the real
                    // light (added above) and the map's, so here what the map has over the real: the real lights fade by each
                    // LIGHT's distance from the camera and the map used to fade in by the PIXEL's, so the two did not add to
                    // one where they hand over, and pools brightened and dimmed in a ring as the player walked
                    // (2026-12-21; SnowLook.OldHandOver is the old sum, to compare)
                    half4 glow = SAMPLE_TEXTURE2D(_GlowMap, sampler_GlowMap, (positionWS.xz - _GlowBox.xy) * _GlowBox.zw);
                    float far = _BwmLampReach.x > 0.0 ? smoothstep(_BwmLampReach.x - _BwmLampReach.y, _BwmLampReach.x, viewDistance) : 1.0;
                    float farGlow = _BwmGlowReach.x > 0.0 ? smoothstep(_BwmGlowReach.x - _BwmGlowReach.y, _BwmGlowReach.x, viewDistance) : 1.0;
                    float3 mapGlow = glow.rgb * (_GlowStrength * _BwmNight), mapLamp = _LampGlow.rgb * (glow.a * _BwmNight);
                    float3 realLamp = max(lampLight - BwmFlareLight(positionWS, n, 0.3), 0.0);      // (the lamps' own light, without the fireworks')
                    color += snowColor * (_BwmSnowSky.z > 0.5 ? mapGlow * farGlow + mapLamp * far : max(mapGlow - glowLight, 0.0) + max(mapLamp - realLamp, 0.0));
                }
                if (_Loose < 0.5) color = max(color - snowColor * BwmLampBodyShadow(positionWS, n, 0.3), 0.0);      // (lights-atmosphere) the players' own shadows in the lamps' and the fireworks' light: what their bodies keep off the ground (BwmLamps.hlsl; not on a thing made of snow, which a player carries)
                color = BwmDriftOnSnow(color, positionWS, n, v, viewDistance);      // (snow-air) the spindrift's streams, where it blows
                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            float4 Vert(Attributes v) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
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
            Tags { "LightMode" = "UniversalGBuffer" "UniversalMaterialType" = "Unlit" }      // depth, normal and a plain albedo: BwmGBuffer.hlsl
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

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { return half4(dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0), 0); }
            ENDHLSL
        }
    }
}
