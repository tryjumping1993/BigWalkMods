// Fire, smoke and sparks (Winter Walk's MonsterFire: the monster's breath, the fires it leaves, the trees it sets
// alight). Each particle is one instanced quad that Winter Walk simulates itself and draws with
// Graphics.DrawMeshInstanced, as BWM/SnowSpray's are. The instance's matrix is not a transform but the particle:
//   column 3  its place (the quad's middle)
//   column 1  its long axis in the world, as long as the quad (a tongue of flame: base at the axis' foot, tip at its head)
//   column 0  (width in metres, heat 0..1, a number of its own 0..1)
//   column 2  (age 0..1 of its life, kind, opacity); kind 0 a jet of the breath, 1 a flame, 2 smoke, 3 a spark
// A flame is a tongue cut out of scrolling noise (_BwmFireNoise, which Winter Walk makes: r billows, g filaments,
// b fine grain, a a slow field that bends it): a teardrop that sways towards its tip, with licking ragged edges, hot
// in its heart and low down (white, yellow), cooler outwards and upwards (orange, red, a little soot), breaking up into
// wisps as it ages. Until 2026-12-07 every particle was a soft round puff of one colour, added to what was behind it:
// by day, over snow, the breath was a white cloud (the user: "lacks sufficient detail ... it should be a glorious,
// detailed blaze"). So flames now COVER what is behind them (premultiplied, alpha up to 0.9) instead of adding up to
// white; smoke covers too, lit by the sky and from below by the fire; sparks are small and bright.
// _BwmFireTune (Winter Walk, live): x brightness, y heat, z how fast flames break up, w how much they cover.
Shader "BWM/Fire"
{
    Properties
    {
        _Bright ("Flame brightness", Float) = 1.0
        _NightDim ("Brightness kept at night", Float) = 0.62
        _Smoke ("Smoke colour", Color) = (0.07, 0.065, 0.06, 1)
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Bright;
                float _NightDim;
                half4 _Smoke;
                float _NearFade;
            CBUFFER_END

            TEXTURE2D(_BwmFireNoise); SAMPLER(sampler_linear_repeat);
            float4 _BwmFireTune;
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
                float4 sky : TEXCOORD3;        // xyz the sky's light (for smoke), w noise tiles a metre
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
                float3 toEye = _WorldSpaceCameraPos - centre;
                float away = max(length(toEye), 1e-3);
                toEye /= away;
                if (kind > 2.5) width = max(width, away * 0.0021);      // a spark is never under a pixel or so
                float along = length(axis);
                float3 up = along > 1e-4 ? axis / along : float3(0, 1, 0);
                float3 right = cross(up, toEye);
                float rightLength = length(right);
                right = rightLength > 1e-3 ? right / rightLength : normalize(cross(float3(0, 1, 0.001), toEye));
                float3 seen = up - toEye * dot(up, toEye);
                float seenPart = length(seen);
                float seenLength = max(along * seenPart, width);
                seen = seenPart > 1e-3 ? seen / seenPart : cross(toEye, right);
                float3 positionWS = centre + right * (v.positionOS.x * width) + seen * (v.positionOS.y * seenLength);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = v.uv;
                o.look = float4(heat, opacity, -TransformWorldToView(positionWS).z, seed);
                // the noise's size goes with the particle's, but less than in step: a big flame has more licks than a small one
                float tiles = 0.2 * pow(width, 0.62);
                o.more = float4(kind, age, seenLength / width, tiles);
                o.sky = float4(max(SampleSH(float3(0, 1, 0)), 0.0) + GetMainLight().color * 0.35, tiles / width);
                return o;
            }

            // what a flame of this heat looks like: deep red, red-orange, orange, yellow, white (linear colours)
            float3 FlameColour(float heat)
            {
                float3 c = lerp(float3(0.26, 0.012, 0.0), float3(1.0, 0.15, 0.012), smoothstep(0.08, 0.34, heat));
                c = lerp(c, float3(1.0, 0.43, 0.045), smoothstep(0.30, 0.58, heat));
                c = lerp(c, float3(1.0, 0.78, 0.27), smoothstep(0.55, 0.82, heat));
                c = lerp(c, float3(1.0, 0.95, 0.78), smoothstep(0.82, 1.08, heat));
                return c * (0.35 + 0.6 * heat + 2.3 * heat * heat);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                float heat = i.look.x, opacity = i.look.y, seed = i.look.w;
                float kind = i.more.x, age = i.more.y, tiles = i.more.w;
                float nearFade = saturate((i.look.z - 0.4) / _NearFade);
                float t = _Time.y;
                float bright = _Bright * _BwmFireTune.x * lerp(1.0, _NightDim, saturate(_BwmNight));

                if (kind > 2.5)
                {
                    // a spark: a bright grain, flickering
                    float d = saturate(1.0 - length(p));
                    float glow = saturate(d * d * 2.2) * (0.62 + 0.38 * sin(t * 37.0 + seed * 250.0));
                    float a = glow * opacity * nearFade;
                    return half4(FlameColour(0.42 + 0.5 * heat) * (bright * 1.5 * a), a * 0.55);
                }

                float2 q = float2(p.x, p.y * i.more.z) * 0.5;      // (in widths)
                float2 uvA = q * tiles + seed * float2(7.31, 3.17);

                if (kind > 1.5)
                {
                    // smoke: a billow with a ragged edge, turning over slowly, lit by the sky and from below by the fire
                    uvA.y -= t * 0.045;
                    float4 n = SAMPLE_TEXTURE2D(_BwmFireNoise, sampler_linear_repeat, uvA);
                    float4 fine = SAMPLE_TEXTURE2D(_BwmFireNoise, sampler_linear_repeat, uvA * 2.3 + (n.ar - 0.5) * 0.14 + float2(0.37, -t * 0.07));
                    float d = 1.08 - length(p) - (1.0 - n.r) * 0.6 - (1.0 - fine.b) * 0.3;
                    float a = smoothstep(0.0, 0.42, d) * opacity * nearFade;
                    float3 c = _Smoke.rgb * (0.4 + i.sky.xyz * 2.2) * (0.5 + 1.0 * fine.r);
                    c += FlameColour(0.45) * (heat * 1.3 * bright * saturate(0.55 - p.y * 0.55) * (0.3 + n.g));
                    return half4(c * a, a * 0.92);
                }

                // a tongue of flame
                float yy = i.uv.y;
                float flow = t * (kind < 0.5 ? 7.0 : 3.4) * i.sky.w;      // (metres a second up the flame)
                uvA.y -= flow;
                float4 n1 = SAMPLE_TEXTURE2D(_BwmFireNoise, sampler_linear_repeat, uvA);
                float2 uvB = q * (tiles * 2.37) + seed * float2(1.7, 9.2) + (n1.ar - 0.5) * 0.2;
                uvB.y -= flow * 1.8;
                float4 n2 = SAMPLE_TEXTURE2D(_BwmFireNoise, sampler_linear_repeat, uvB);

                float sway = (n1.a - 0.5) * 0.85 * yy * yy + (n2.a - 0.5) * 0.22 * yy;
                float halfWidth = 1.42 * pow(max(yy, 1e-4), 0.4) * pow(max(1.0 - yy, 0.0), 0.9);      // a teardrop, 0.63 at its widest, a third up
                float d = halfWidth - abs(p.x + sway);
                d += (n1.r - 0.5) * 0.5 + (n2.r - 0.5) * 0.3;                                             // licking, ragged edges
                d -= (age * age * 0.95 + (1.0 - heat) * 0.12) * _BwmFireTune.z * (0.3 + 0.95 * n1.b + 0.4 * n2.b);     // an old flame breaks up (in pieces a third of its width: finer, it was a curtain of needles)
                float border = saturate((1.0 - abs(p.x)) * 7.0) * saturate(yy * 12.0) * saturate((1.0 - yy) * 9.0);
                float edge = smoothstep(0.0, 0.085, d) * border * opacity * nearFade;
                float heart = saturate(d / 0.42);
                float temper = heat * _BwmFireTune.y * (0.2 + 0.8 * heart) * (1.1 - 0.52 * yy) * (0.66 + 0.68 * n2.g);
                float cover = lerp(0.28, 0.92, smoothstep(0.06, 0.5, temper)) * saturate(_BwmFireTune.w);
                return half4(FlameColour(temper) * (bright * edge), edge * cover);
            }
            ENDHLSL
        }
    }
}
