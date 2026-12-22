// The tiny lights strung round the Winter Isle's mountain and along its railway: thousands of small coloured bulbs
// in one mesh. Made for this edition. Each bulb is a square that faces the camera: every vertex holds the bulb's
// centre, the corner is in uv (-1..1), uv2.x is the bulb's own phase and the vertex colour is its colour. By day a bulb
// is a small glass bead that the sun shades and glints on. As night comes (_BwmNight, set by Winter Walk from the hour)
// it is lit.
//
// Rewritten 2026-12-21 (the final review of the lights; the user: "improve them as much as you think they can be"):
//  - A lit bulb is glass glowing in its colour round a white-hot heart, in a halo that is steep by the glass with a long
//    skirt. Until then it was one flat disc of its colour with a hard edge, and a saturated red at 2.4 stays a red disc
//    after tone mapping: it is the small white core that makes a point read as a lamp.
//  - It is steady, with a few twinkle bulbs, or runs its string's programme (BwmBulb.hlsl; uv2.y is the code: its place
//    along its string plus the programme over four). Every bulb used to breathe on two sines.
//  - It never draws smaller than _MinPx pixels, and drawn larger than it is, its light is gathered into those pixels
//    (some kept, _FarKeep, so far strings still read as lines of lights). Before, the smallest size was an angle, so far
//    bulbs grew fatter with the screen's resolution and were 12 pixels across through the binoculars; the bead under it
//    was a hard disc a quarter of a pixel wide that showed or not as the camera moved (every bulb between 80 and 450 m
//    flickered); and the halo's strength went up with distance, so a bulb 700 m off was eight times as bright as one 260 m off.
//  - They come on in order at dusk: the colour's alpha is when (0 the first .. 1 the last, between _OnFirst and _OnLast of
//    the night). The island's build gives the lamps the first moments, then the strings from the shore up the mountain,
//    and the summit's star the last. Old meshes (alpha 1) come on last.
//  - The air: in mist and snowfall a bulb's own beam is lost sooner and its halo grows and brightens (_BwmHaze). A corner
//    larger than 1 in uv marks "the air round a lamp": no bead, only a wide soft glow that is not drawn at all in clear
//    air and is a ball of light round a lantern in mist and driving snow; it fades into whatever it meets (the scene's depth).
//  - _Rays draws a star's rays across the square (the stars on The Tree and the summit's pavilion).
Shader "BWM/TinyLight"
{
    Properties
    {
        _Size ("Bulb radius (m)", Float) = 0.05
        _Halo ("Halo radius at night (m)", Float) = 0.42
        _MinPx ("Smallest bead on screen: its radius in pixels", Float) = 0.95
        _FarKeep ("Share of its light a bulb drawn larger than it is keeps", Range(0, 1)) = 0.5
        _Glow ("Brightness of the glass at night", Range(0, 8)) = 2.4
        _Core ("White-hot heart", Range(0, 12)) = 2
        _HaloGlow ("Halo brightness", Range(0, 2)) = 0.45
        _Twinkle ("How far a twinkle bulb goes out", Range(0, 1)) = 0.35
        _Reach ("Dims over (m) in clear air", Float) = 2600
        _OnFirst ("Night at which the first comes on", Range(0, 1)) = 0.06
        _OnLast ("... and the last", Range(0, 1)) = 0.42
        _Rays ("Star rays", Range(0, 4)) = 0
        _Pull ("Drawn this much nearer the eye (m)", Float) = 0.05
        _Day ("Shows as a glass bead by day", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Lights"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Size, _Halo, _MinPx, _FarKeep, _Glow, _Core, _HaloGlow, _Twinkle, _Reach, _OnFirst, _OnLast, _Rays, _Pull, _Day;
            CBUFFER_END
            float _BwmNight;      // 0 day .. 1 night, set by Winter Walk
            #include "BwmBulb.hlsl"

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;            // rgb the glass; a how far it is lit (0 by day .. 1)
                float4 uv : TEXCOORD0;          // xy the corner (-1..1); z the bead's radius over the square's; w the bead's radius in pixels
                float4 gain : TEXCOORD1;        // x the glass, y the halo, z the heart, w the rays
                float4 sun : TEXCOORD2;         // xyz the way to the sun in view space; w its brightness
                float4 sky : TEXCOORD3;         // rgb the sky's light; a the bead's true share of the pixels it is drawn over
                float4 own : TEXCOORD4;         // x 1 a bulb, whose glass covers what is behind it, 0 its glow in the air; y its depth from the eye (m); z how sharp its heart is
                float4 screen : TEXCOORD5;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float big = max(max(abs(v.uv.x), abs(v.uv.y)), 1.0);      // 1 a bulb; more: the air round a lamp, so many times its halo
                float2 corner = v.uv / big;
                float isBulb = big < 1.5 ? 1.0 : 0.0;
                float3 centreVS = TransformWorldToView(TransformObjectToWorld(v.positionOS.xyz));
                float dist = max(length(centreVS), 0.05);
                float lit = smoothstep(0.0, 0.035, _BwmNight - lerp(_OnFirst, _OnLast, saturate(v.color.a)));      // each at its own moment of the dusk
                float haze = BwmHaze();

                float pxPerM = BwmPixelsPerMetre(dist);
                float truePx = _Size * pxPerM, shownPx = max(truePx, _MinPx);
                float squeeze = truePx / max(shownPx, 1e-4);              // under 1: drawn larger than it is
                float bead = shownPx / pxPerM;                            // the bead as drawn (m)
                float halo = _Halo * (1.0 + 1.5 * haze) * big;
                float radius = lerp(bead * 1.7, max(halo, bead * 2.6), lit);
                // The air's glow: nothing at all by day, nor in clear air (an ordinary night's haze is about a sixth), where it
                // would be next to nothing spread over a square metres wide: it is there, and paid for, in mist and storm only
                float airOn = smoothstep(0.18, 0.3, haze);
                if (isBulb < 0.5 && (lit <= 0.0 || airOn <= 0.0)) radius = 0.0;

                // in front of its own stake, star or glass (view space looks down -z); the air's glow a quarter of its width
                // nearer still: it hangs in the air before a porch lamp's wall too, not only beside it
                centreVS.z += min(_Pull + (1.0 - isBulb) * 0.25 * halo, dist * 0.3);
                centreVS.xy += corner * radius;
                o.positionCS = TransformWViewToHClip(centreVS);
                o.screen = ComputeScreenPos(o.positionCS);

                float kept = lerp(squeeze * squeeze, 1.0, _FarKeep);     // its light gathered into the pixels it is given; some kept, so far strings still read
                float level = BwmBulbLevel(v.uv2.x, v.uv2.y, _Twinkle) * BwmBulbAir(dist, _Reach);
                float haloShare = saturate(halo / max(radius, 1e-4));     // (far off the bead's square is larger than the halo: the halo's light spread over it)
                float3 tune = BwmBulbTune();
                // (the heart is never under half a pixel wide: as sharp as the drawing has it, it was on one pixel or none as
                // the camera moved, and far strings turned from red and green to pink and mint; widened, it keeps its light)
                float heartK = clamp(1.8 * shownPx * shownPx, 1.6, 10.0);
                float haloGain = _HaloGlow * haloShare * haloShare * (isBulb > 0.5 ? 1.0 + 2.0 * haze : 0.6 * haze * airOn * BwmAirGlow() / big);
                o.gain = float4(_Glow * kept * isBulb, haloGain, _Core * tune.z * kept * isBulb * (heartK / 10.0), _Rays * BwmRayGain() * haloGain) * level;
                o.color = half4(v.color.rgb, lit);
                o.uv = float4(corner, bead / max(radius, 1e-4), shownPx);
                Light sun = GetMainLight();
                o.sun = float4(TransformWorldToViewDir(sun.direction), dot(sun.color, float3(0.3, 0.5, 0.2)));
                o.sky = float4(max(SampleSH(float3(0.0, 1.0, 0.0)), 0.0), squeeze * squeeze);
                o.own = float4(isBulb, -centreVS.z, heartK, 0.0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // (read before anything is decided: a lamp's glow in the air is a square about the lamp, which the ground, the
                // lantern's own post and a cabin's wall would cut in a straight line)
                float scene = LinearEyeDepth(SampleSceneDepth(i.screen.xy / max(i.screen.w, 1e-5)), _ZBufferParams);
                float soft = lerp(saturate(scene - i.own.y), 1.0, i.own.x);      // (over a metre)

                float d = length(i.uv.xy);
                float b = d / max(i.uv.z, 1e-3);                            // in bead radii
                float rim = saturate((1.0 - b) * i.uv.w + 0.5);             // the bead's edge, a pixel wide whatever its size
                float3 c = i.color.rgb;
                float lit = i.color.a;

                // lit: glass glowing in its colour round a white-hot heart, in a halo that is steep by the glass with a long skirt
                float glass = exp(-b * b * 1.6);
                float heart = exp(-b * b * i.own.z);
                float h = saturate(1.0 - d);
                float halo = h * h * h / (1.0 + 7.0 * d * d);
                float3 hot = lerp(c, float3(1.0, 0.95, 0.86), 0.82);        // the filament is white whatever the glass
                float3 night = c * (glass * i.gain.x + halo * i.gain.y) + hot * (heart * i.gain.z);
                // a star's rays: four long, four short between them
                float2 a = abs(i.uv.xy);
                float rays = exp(-a.y * 70.0) * pow(saturate(1.0 - a.x), 2.5) + exp(-a.x * 70.0) * pow(saturate(1.0 - a.y), 2.5);
                float2 q = abs(float2(i.uv.x + i.uv.y, i.uv.x - i.uv.y)) * 0.7071;
                rays += 0.4 * (exp(-q.y * 90.0) * pow(saturate(1.0 - q.x * 1.6), 2.5) + exp(-q.x * 90.0) * pow(saturate(1.0 - q.y * 1.6), 2.5));
                night += hot * (rays * i.gain.w);
                night *= soft;

                // unlit: a glass bead in the daylight, round, with the sun's glint on it
                float3 n = float3(i.uv.xy / max(i.uv.z, 1e-3), 0.0);
                n.z = sqrt(saturate(1.0 - dot(n.xy, n.xy)));
                float shade = saturate(dot(n, i.sun.xyz) * 0.6 + 0.4);
                float glint = pow(saturate(dot(reflect(-i.sun.xyz, n), float3(0.0, 0.0, 1.0))), 48.0);
                float3 day = c * (i.sky.rgb * 0.9 + i.sun.w * shade) * 0.8 + i.sun.w * glint * 0.7;
                float cover = rim * i.own.x;                                // (the air's glow is a square in front of its lamp: it must not hide it)
                float coverDay = cover * i.sky.a * _Day;                    // (under a pixel by day it thins out, as before)

                return half4(lerp(day * coverDay, night, lit), lerp(coverDay, cover, lit));
            }
            ENDHLSL
        }
    }
}
