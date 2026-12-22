// Fire, smoke, steam and sparks (Winter Walk's MonsterFire: the monster's breath, the fires it leaves, the trees and
// buildings it sets alight, the chimneys' smoke). Each particle is one instanced quad that Winter Walk simulates itself
// and draws with Graphics.DrawMeshInstanced, as BWM/SnowSpray's are. The instance's matrix is not a transform but the
// particle:
//   column 3  its place (the quad's middle)
//   column 1  its long axis in the world, as long as the quad (a tongue of flame: base at the axis' foot, tip at its head)
//   column 0  (width in metres, heat 0..1, a number of its own 0..1)
//   column 2  (age 0..1 of its life, kind, opacity); kind 0 a jet of the breath, 1 a flame, 2 smoke, 3 a spark. A puff
//             of smoke carries its tone in the kind's fraction: 2.0 soot, 2.2 wood smoke, 2.4 steam.
// A flame is a tongue cut out of scrolling noise (_BwmFireNoise, which Winter Walk makes, with mips: r billows,
// g filaments, b fine grain, a a slow field that bends it). Until 2026-12-07 every particle was a soft round puff of one
// colour, added to what was behind it: by day, over snow, the breath was a white cloud (the user: "lacks sufficient
// detail ... it should be a glorious, detailed blaze"). So flames COVER what is behind them (premultiplied, alpha up to
// 0.9) instead of adding up to white.
//
// 2026-12-21 (the user: "the snow and fire effects can be made much more striking and believable"):
//  - a tongue is no longer a regular leaf: ragged, swaying and torn more the higher up it, crisp at its foot and a wisp at
//    its tip, breaking up from the top down, four in ten forked, with brighter sheets of gas streaming up it. Winter Walk
//    keeps a ground flame's foot where it was lit (MonsterFire: rooted tongues), so it stands on its fuel and stretches;
//  - everything fades softly into whatever is behind it (the scene's depth, as BWM/FogBox reads it): no straight cut where
//    a flame crosses a roof or a wall, or a puff a hillside;
//  - smoke has a shape: shaded as the ball it is, dented by its own noise, by the sun (with its shadow at the puff), the
//    sky from above, the snow's light from below, and the fires under it (BwmLamps.hlsl's BwmFireLight). No constant light:
//    at night a plume is black unless a fire lights it. Three tones: soot, grey wood smoke, white steam (where fire meets
//    snow);
//  - sparks cool from yellow to red as they die, and flare now and then;
//  - the air about a fire carries flames' heads, puffs and sparks the same way (a slow field in the world, read in the
//    vertex stage), so neighbours lean and swirl together;
//  - the three kinds are real branches now (the noise is read with its own gradients), and the noise has mips: a far
//    flame no longer sparkles.
// _BwmFireTune (Winter Walk, live): x brightness, y heat, z how fast flames break up, w how much they cover (0: 1 each).
// _BwmFireTune2: x how soft it meets things (0: 1, under 0: hard edges), y how far the air carries things (0: 1, under 0:
// not at all), z white heat added at a flame's heart (0: none; not the breath's jets), w spare.
Shader "BWM/Fire"
{
    Properties
    {
        _Bright ("Flame brightness", Float) = 1.0
        _NightDim ("Brightness kept at night", Float) = 0.62
        _Smoke ("Smoke colour (not read since 2026-12-21: a puff's tone is its own)", Color) = (0.07, 0.065, 0.06, 1)
        _NearFade ("Near fade distance", Float) = 3
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Fire"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolodfade nolightprobe      // (the matrix is a particle, not a transform: nothing asks for its inverse)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "BwmSunShadowKeywords.hlsl"      // the sun's shadow on a puff of smoke, the same at every quality setting
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmLamps.hlsl"                  // the fires' light on the smoke over them (BwmFireLight)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Bright;
                float _NightDim;
                half4 _Smoke;
                float _NearFade;
            CBUFFER_END

            TEXTURE2D(_BwmFireNoise); SAMPLER(sampler_trilinear_repeat);
            float4 _BwmFireTune;
            float4 _BwmFireTune2;
            float _BwmNight;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 look : TEXCOORD1;       // x heat, y opacity, z view depth, w a number of its own
                float4 more : TEXCOORD2;       // x kind, y age, z how long the quad is in widths, w noise tiles a width
                float4 sky : TEXCOORD3;        // xyz the sky's light (smoke), w noise tiles a metre
                float4 lit : TEXCOORD4;        // rgb the sun at the puff, its shadow taken (smoke); a: metres over which it fades into what is behind it (0: hard)
                float4 glow : TEXCOORD5;       // rgb the fires' light on the puff (smoke); a: its tone, 0 soot .. 0.5 wood smoke .. 1 steam
                float3 right : TEXCOORD6;      // the quad's frame in the world: across, along, towards the eye
                float3 seen : TEXCOORD7;
                float3 toEye : TEXCOORD8;
                float4 screen : TEXCOORD9;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4x4 m = GetObjectToWorldMatrix();
                float3 centre = float3(m._m03, m._m13, m._m23);
                float3 axis = float3(m._m01, m._m11, m._m21);
                float width = max(m._m00, 1e-4), heat = saturate(m._m10), seed = m._m20;
                float age = saturate(m._m02), kind = m._m12, opacity = m._m22;
                bool spark = kind > 2.5, smoke = kind > 1.5 && kind < 2.5;
                float t = _Time.y;

                // The air about the fire: a slow field in the world that carries neighbours the same way, more as a thing
                // ages. A puff or a spark moves whole; a flame's head leans while its foot stays on its fuel (the quad
                // shears). Not the breath's jets: they are going 60 m/s.
                float air = _BwmFireTune2.y < -0.5 ? 0.0 : (_BwmFireTune2.y > 0.0 ? _BwmFireTune2.y : 1.0);
                float2 lean = float2(0.0, 0.0);
                if (kind > 0.5 && air > 0.0)
                {
                    float2 field = SAMPLE_TEXTURE2D_LOD(_BwmFireNoise, sampler_trilinear_repeat, centre.xz * 0.045 + float2(centre.y * 0.03 - t * 0.09, t * 0.05), 0).ra - 0.5;
                    float reach = spark ? 4.0 * (0.3 + age)                 // a spark: up to about a metre either way
                                : smoke ? (4.0 + 1.2 * width) * age         // smoke meanders
                                : 2.5 * width * age;                        // a flame's head leans
                    lean = field * (reach * air);
                    if (kind > 1.5) { centre.xz += lean; lean = float2(0.0, 0.0); }
                }

                float3 toEye = _WorldSpaceCameraPos - centre;
                float away = max(length(toEye), 1e-3);
                toEye /= away;
                if (spark) width = max(width, away * 0.0021);      // a spark is never under a pixel or so
                // the noise's size goes with the particle's, but less than in step: a big flame has more licks than a small one
                float tiles = 0.2 * pow(width, 0.62);
                // (a puff's quad is drawn tight round its billow, which filled two fifths of it: the rest was shaded for nothing)
                float shrink = smoke ? 0.8 : 1.0;
                float drawn = width * shrink;
                float along = length(axis);
                float3 up = along > 1e-4 ? axis / along : float3(0, 1, 0);
                along *= shrink;
                float3 right = cross(up, toEye);
                float rightLength = length(right);
                right = rightLength > 1e-3 ? right / rightLength : normalize(cross(float3(0, 1, 0.001), toEye));
                float3 seen = up - toEye * dot(up, toEye);
                float seenPart = length(seen);
                float seenLength = max(along * seenPart, drawn);
                seen = seenPart > 1e-3 ? seen / seenPart : cross(toEye, right);
                float3 positionWS = centre + right * (v.positionOS.x * drawn) + seen * (v.positionOS.y * seenLength);
                positionWS.xz += lean * (v.uv.y * v.uv.y);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.screen = ComputeScreenPos(o.positionCS);
                o.uv = v.uv;
                o.more = float4(kind, age, seenLength / drawn, tiles * shrink);
                o.sky = float4(0.0, 0.0, 0.0, tiles / width);
                // how softly it meets what is behind it: a flame or a spark over a hand's width at most (a wall flame stands
                // 0.3 m off its wall and must not thin: "The entirety of the cabins should be set ablaze"), a puff over
                // half its width
                float softness = _BwmFireTune2.x < -0.5 ? 0.0 : (_BwmFireTune2.x > 0.0 ? _BwmFireTune2.x : 1.0);
                o.lit = float4(0.0, 0.0, 0.0, (smoke ? 0.5 * width : min(0.2, 0.1 * width)) * softness);
                o.glow = float4(0.0, 0.0, 0.0, saturate((kind - 2.0) / 0.4));
                if (smoke)
                {
                    Light sun = BwmSun(centre);
                    o.lit.rgb = sun.color * sun.shadowAttenuation;
                    o.sky.xyz = max(SampleSH(float3(0, 1, 0)), 0.0);
                    if (_BwmFireCount > 0.5) o.glow.rgb = BwmFireLight(centre, float3(0, 1, 0), 1.0);
                    // (a puff that fills the view is all cost and no picture: it thins as the eye comes into it)
                    opacity *= 1.0 - smoothstep(0.9, 1.7, width / away);
                }
                o.look = float4(heat, opacity, -TransformWorldToView(positionWS).z, seed);
                o.right = right; o.seen = seen; o.toEye = toEye;
                return o;
            }

            // what a flame of this heat looks like: deep red, red-orange, orange, yellow, white (linear colours); 'glare'
            // adds to the white heat alone (Winter Walk's MonsterFire.Glare, 0 as it ships)
            float3 FlameColour(float heat, float glare)
            {
                float3 c = lerp(float3(0.55, 0.035, 0.0), float3(1.0, 0.15, 0.012), smoothstep(0.08, 0.34, heat));      // (its coolest a clean deep red: it was a near-black brown)
                c = lerp(c, float3(1.0, 0.43, 0.045), smoothstep(0.30, 0.58, heat));
                c = lerp(c, float3(1.0, 0.78, 0.27), smoothstep(0.55, 0.82, heat));
                c = lerp(c, float3(1.0, 0.95, 0.78), smoothstep(0.82, 1.08, heat));
                float h2 = heat * heat;
                return c * (0.35 + 0.6 * heat + 2.3 * h2 + glare * 3.0 * h2 * h2);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                float heat = i.look.x, opacity = i.look.y, seed = i.look.w;
                float kind = i.more.x, age = i.more.y, tiles = i.more.w;
                float nearFade = saturate((i.look.z - 0.4) / _NearFade);
                float t = _Time.y;
                float bright = _Bright * (_BwmFireTune.x > 0.0 ? _BwmFireTune.x : 1.0) * lerp(1.0, _NightDim, saturate(_BwmNight));

                // soft where it meets whatever is behind it (read before the kinds part ways: it is the one sample here
                // that takes the screen's own gradients)
                float sceneEye = LinearEyeDepth(SampleSceneDepth(i.screen.xy / i.screen.w), _ZBufferParams);
                float soft = saturate((sceneEye - i.look.z) / max(i.lit.a, 1e-4));
                soft = i.lit.a > 0.0 ? soft * soft * (3.0 - 2.0 * soft) : 1.0;

                // the noise is read with its gradients given, so each kind below is a real branch: a puff of smoke no
                // longer pays for a flame's sums
                float2 q = float2(p.x, p.y * i.more.z) * 0.5;      // (in widths)
                float2 gx = ddx(q) * tiles, gy = ddy(q) * tiles;

                if (kind > 2.5)
                {
                    // a spark: a bright grain that flickers, flares now and then, and cools from yellow to red as it dies
                    float grain = saturate(1.0 - length(p));
                    float flare = pow(saturate(sin(t * 5.0 + seed * 40.0)), 24.0);
                    float shine = saturate(grain * grain * 2.2) * (0.62 + 0.38 * sin(t * 37.0 + seed * 250.0) + 0.9 * flare);
                    float sa = shine * opacity * nearFade * soft;
                    return half4(FlameColour(0.2 + 0.72 * heat, 0.0) * (bright * 1.5 * sa), saturate(sa) * 0.55);
                }

                if (kind > 1.5)
                {
                    // smoke and steam: a billow with a ragged edge, turning over slowly
                    float2 uvS = q * tiles + seed * float2(7.31, 3.17);
                    uvS.y -= t * 0.045;
                    float4 n = SAMPLE_TEXTURE2D_GRAD(_BwmFireNoise, sampler_trilinear_repeat, uvS, gx, gy);
                    float4 fine = SAMPLE_TEXTURE2D_GRAD(_BwmFireNoise, sampler_trilinear_repeat, uvS * 2.3 + (n.ar - 0.5) * 0.14 + float2(0.37, -t * 0.07), gx * 2.3, gy * 2.3);
                    float dens = 1.08 - length(p) * 0.8 - (1.0 - n.r) * 0.6 - (1.0 - fine.b) * 0.3;
                    float inQuad = saturate((1.0 - max(abs(p.x), abs(p.y))) * 6.0);
                    float a = smoothstep(0.0, 0.42, dens) * inQuad * opacity * nearFade * soft;
                    // its shape, for the light: a ball, dented by its own lumps
                    float2 b2 = p * 0.72 + (float2(n.r, fine.r) - 0.5) * 0.8;
                    float3 nb = normalize(i.right * b2.x + i.seen * b2.y + i.toEye * sqrt(saturate(1.0 - dot(b2, b2))) + 1e-4);
                    float tone = i.glow.a, thick = smoothstep(0.0, 0.9, dens);
                    float3 albedo = (tone < 0.5 ? lerp(float3(0.06, 0.055, 0.05), float3(0.30, 0.29, 0.28), tone * 2.0)
                                                : lerp(float3(0.30, 0.29, 0.28), float3(0.88, 0.90, 0.93), tone * 2.0 - 1.0)) * (0.75 + 0.5 * fine.r);
                    float3 sunDir = _MainLightPosition.xyz;
                    float towards = saturate(dot(nb, sunDir) * 0.5 + 0.5);
                    float rim = pow(saturate(dot(-i.toEye, sunDir)), 3.0) * (1.0 - thick);                 // the sun through its thin edge
                    // (no constant light: at night it is black unless a fire lights it. It was 40 % of its colour whatever the hour)
                    float3 light = i.lit.rgb * (towards * towards * lerp(1.0, 0.55, thick) + 0.9 * rim)   // the sun, less in its heart
                                 + i.sky.xyz * (0.55 + 0.45 * nb.y)                                        // the sky, from above
                                 + (i.sky.xyz + i.lit.rgb) * (0.22 * saturate(0.5 - 0.5 * nb.y));          // the snow's light, from below
                    float3 c = albedo * light;
                    c += albedo * i.glow.rgb * (2.0 * (0.55 + 0.45 * saturate(0.35 - nb.y * 1.2)));        // the fires, mostly on its underside
                    c += FlameColour(0.45, 0.0) * (heat * 1.3 * bright * saturate(0.55 - p.y * 0.55) * (0.3 + n.g));      // and its own young heat
                    return half4(c * a, a * lerp(0.92, 0.7, tone * tone));                                 // (steam hides less)
                }

                // a tongue of flame (a jet of the breath keeps the plainer shape it had: it must hold together for 60 m)
                float yy = i.uv.y;
                float jet = step(kind, 0.5);
                float flow = t * lerp(3.4, 7.0, jet) * i.sky.w;      // (metres a second up the flame)
                float2 qa = float2(q.x, q.y * (1.0 - 0.3 * yy * (1.0 - jet)));      // the gas speeds up as it rises: its licks lengthen
                float2 uvA = qa * tiles + seed * float2(7.31, 3.17);
                uvA.y -= flow;
                float4 n1 = SAMPLE_TEXTURE2D_GRAD(_BwmFireNoise, sampler_trilinear_repeat, uvA, gx, gy);
                float2 uvB = qa * (tiles * 2.37) + seed * float2(1.7, 9.2) + (n1.ar - 0.5) * lerp(0.12 + 0.38 * yy, 0.2, jet);      // turbulence grows with height
                uvB.y -= flow * 1.8;
                float4 n2 = SAMPLE_TEXTURE2D_GRAD(_BwmFireNoise, sampler_trilinear_repeat, uvB, gx * 2.37, gy * 2.37);

                float x = p.x + (n1.a - 0.5) * lerp(1.1, 0.85, jet) * yy * yy + (n2.a - 0.5) * lerp(0.3, 0.22, jet) * yy;
                float fork = step(0.6, seed) * smoothstep(0.4, 0.85, yy) * (1.0 - jet);      // some tongues end in two
                float ax = abs(abs(x) - 0.18 * fork);
                float halfWidth = 1.42 * pow(max(yy, 1e-4), 0.4) * pow(max(1.0 - yy, 0.0), 0.9) * (1.0 - 0.42 * fork);      // a teardrop, 0.63 at its widest, a third up
                float d = halfWidth - ax;
                d += (n1.r - 0.5) * lerp(0.45 + 0.9 * yy, 0.5, jet) + (n2.r - 0.5) * lerp(0.25 + 0.5 * yy, 0.3, jet);      // licking, ragged edges, the more the higher
                // an old flame breaks up, from its top down (its foot holds on its fuel), in pieces a third of its width
                float breakUp = _BwmFireTune.z > 0.0 ? _BwmFireTune.z : 1.0;
                float tear = (age * age * lerp(0.35 + 1.5 * yy, 0.95, jet) + (1.0 - heat) * 0.12 + smoothstep(0.6, 1.0, yy) * 0.22 * (1.0 - jet)) * breakUp;
                d -= tear * (0.3 + 0.95 * n1.b + 0.4 * n2.b);
                float inTongue = saturate((1.0 - abs(p.x)) * 7.0) * saturate(yy * 12.0) * saturate((1.0 - yy) * 9.0);
                float edge = smoothstep(0.0, lerp(lerp(0.07, 0.3, yy * yy), 0.085, jet), d) * inTongue * opacity * nearFade * soft;      // crisp low down, a wisp at the tip
                float heart = saturate(d / 0.42);
                float veins = lerp(0.55 + 0.9 * n2.g + 0.25 * (n1.g - 0.5), 0.66 + 0.68 * n2.g, jet);      // sheets of brighter gas streaming up (1 on the whole)
                float temper = heat * (_BwmFireTune.y > 0.0 ? _BwmFireTune.y : 1.0) * (0.2 + 0.8 * heart) * lerp(1.12 - 0.55 * yy, 1.1 - 0.52 * yy, jet) * veins;
                // (it covers as it did: that is what keeps a flame orange against snow by day)
                float cover = lerp(0.28, 0.92, smoothstep(0.06, 0.5, temper)) * saturate(_BwmFireTune.w > 0.0 ? _BwmFireTune.w : 1.0);
                return half4(FlameColour(temper, max(_BwmFireTune2.z, 0.0) * (1.0 - jet)) * (bright * edge), edge * cover);
            }
            ENDHLSL
        }
    }
}
