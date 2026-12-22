// Shafts of the low sun in the mist (Winter Walk's SunShafts.cs, 2026-12-21; the review of every effect: the isle makes
// freezing mist at every dawn and dusk with the sun low and still casting shadows, over a lowland of fir wood, "and nothing
// draws" the light between the trunks). The one effect of the air that changes a whole view at once.
//
// What is in the sun's shadow is known: the sun's shadow map. So for each point of the picture the line of sight is walked
// from the eye to what is seen (or _SsAir.y metres), and at each step the shadow map says whether that bit of air is lit.
//
//   0 March   a quarter of the picture's size: twelve steps, each pixel starting a different sixteenth of a step along
//             (a 4 x 4 pattern), adding up lit air and all air (thinner above the mist's top, and less the further off,
//             as the mist before it hides it)
//   1 Even    each small pixel's SHARE of lit air, averaged with the sixteen round it: together they hold every start of
//             the pattern once, so the steps' grain cancels with nothing changing from frame to frame (no shimmer, no
//             memory of frames gone by). The share, not the amount: the amount goes by how far off a thing is and would
//             not average across a trunk's edge; the share nearly does
//   2 Add     the whole picture: how much air lies before each pixel is worked out exactly (no steps), times the share;
//             lit air adds the sun's colour, most looking towards the sun and none looking across or away from it; air in
//             shade dims a little what is behind it. That difference, not the glow, is what reads as a shaft, and it is
//             what keeps open sunlit ground from gaining a second fog over the game's own.
//
// The sun's shadow is read by URP's cascades with plain sampling (BwmSunShadowKeywords.hlsl: right at every one of the
// game's quality settings), with the game's shadow strength (its shadows are 60 % dark) taken out again: lit or not is
// what is wanted. Winter Walk runs it only where the quality level in use draws sun shadows at all.
Shader "BWM/SunShafts"
{
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #pragma target 5.0

        Texture2D<float> _SsDepth;
        Texture2D<float4> _SsSmall;
        float4x4 _SsInvVP;
        float4 _SsEye;          // the camera's place
        float4 _SsQuarter;      // the small picture's size, 1 / size
        float4 _SsAir;          // x the air's scattering (1 / m); y how far it is walked (m); z the mist's top (world y, above the eye); w how fast it thins above that (1 / m)
        float4 _SsLook;         // x strength; y how far forward the mist throws light (g); z how fast air in shade dims (by the share of light it would have scattered); w the most it may dim (0..1)

        struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        V2F Vert(uint id : SV_VertexID)
        {
            V2F o;
            o.uv = float2((id << 1) & 2, id & 2);
            o.pos = float4(o.uv * float2(2, -2) + float2(-1, 1), UNITY_NEAR_CLIP_VALUE, 1);
            return o;
        }
        float3 World(float2 uv, float raw)
        {
            float4 p = mul(_SsInvVP, float4(uv.x * 2 - 1, 1 - uv.y * 2, raw, 1));
            return p.xyz / p.w;
        }
        ENDHLSL

        Pass      // 0: the line of sight walked through the sun's shadows
        {
            Name "March"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BwmSunShadowKeywords.hlsl"      // the sun's shadow, the same at every quality setting (BwmSunShadow.hlsl says why)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            static const float SsStarts[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            float4 Frag(V2F i) : SV_Target
            {
                float raw = _SsDepth.SampleLevel(sampler_PointClamp, i.uv, 0);
                float3 P = World(i.uv, max(raw, 1e-6)), ray = P - _SsEye.xyz;
                float len = length(ray);
                float3 D = ray / max(len, 1e-4);
                float T = raw <= 1e-7 ? _SsAir.y : min(len, _SsAir.y);      // (depth runs backwards: 0 is the sky)
                int2 px = int2(i.pos.xy) & 3;
                float start = (SsStarts[px.x + px.y * 4] + 0.5) / 16.0;
                float strength = GetMainLightShadowParams().x;
                float dt = T / 12.0, sunlit = 0, air = 0;
                [loop] for (int s = 0; s < 12; s++)
                {
                    float t = (s + start) * dt;
                    float3 p = _SsEye.xyz + D * t;
                    float dens = exp(-max(p.y - _SsAir.z, 0.0) * _SsAir.w - _SsAir.x * t);
                    float sh = MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                    sh = strength > 0.01 ? saturate((sh - (1.0 - strength)) / strength) : 1.0;
                    sunlit += dens * sh; air += dens;
                }
                return float4(sunlit * dt, air * dt, raw <= 1e-7 ? _SsAir.y : min(LinearEyeDepth(raw, _ZBufferParams), _SsAir.y), 0);
            }
            ENDHLSL
        }

        Pass      // 1: the share of sunlit air, with the steps' grain averaged out
        {
            Name "Even"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target
            {
                float4 mid = _SsSmall.SampleLevel(sampler_PointClamp, i.uv, 0);
                float sunlit = 0, air = 1e-5;
                [unroll] for (int y = -2; y <= 1; y++)
                {
                    [unroll] for (int x = -2; x <= 1; x++)
                    {
                        float4 c = _SsSmall.SampleLevel(sampler_PointClamp, i.uv + float2(x, y) * _SsQuarter.zw, 0);
                        float a = exp(-abs(c.z - mid.z) / (0.5 * mid.z + 1.0));      // (loosely by depth: a share holds across a trunk's edge where an amount would not)
                        sunlit += c.x * a; air += c.y * a;
                    }
                }
                return float4(saturate(sunlit / air), 0, mid.z, 0);
            }
            ENDHLSL
        }

        Pass      // 2: onto the picture
        {
            Name "Add"
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target
            {
                float raw = _SsDepth.SampleLevel(sampler_PointClamp, i.uv, 0);
                float3 P = World(i.uv, max(raw, 1e-6)), ray = P - _SsEye.xyz;
                float len = length(ray);
                float3 D = ray / max(len, 1e-4);
                float T = raw <= 1e-7 ? _SsAir.y : min(len, _SsAir.y);
                float eye = raw <= 1e-7 ? _SsAir.y : min(LinearEyeDepth(raw, _ZBufferParams), _SsAir.y);
                // the share of the air before this pixel that the sun reaches: the small picture's four nearest, most by those about as far off
                float2 at = i.uv * _SsQuarter.xy - 0.5, f = frac(at), b = floor(at);
                float share = 0.5e-4, w = 1e-4;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float2 q = (b + float2(k & 1, k >> 1) + 0.5) * _SsQuarter.zw;
                    float4 c = _SsSmall.SampleLevel(sampler_PointClamp, q, 0);
                    float a = (((k & 1) ? f.x : 1.0 - f.x) * ((k >> 1) ? f.y : 1.0 - f.y) + 0.02) * exp(-abs(c.z - eye) / (0.25 * eye + 0.5));
                    share += c.x * a; w += a;
                }
                share /= w;
                // how much air that is, exactly: the mist at full thickness to its top (which lies above the eye), thinning above it; and what is
                // further off counts for less, as the mist before it hides it
                float beta = max(_SsAir.x, 1e-5);
                float t0 = D.y > 1e-3 ? (_SsAir.z - _SsEye.y) / D.y : 1e9;
                float t1 = min(T, t0), over = T - t1;      // (how far the line runs under the mist's top, and how far above it)
                float air = (1.0 - exp(-beta * t1)) / beta;
                float thin = beta + _SsAir.w * max(D.y, 0.0);
                air += exp(-beta * t1) * (1.0 - exp(-thin * over)) / thin;
                float sunlit = share * air, shaded = air - sunlit;
                // towards the sun the mist throws its light on; across the sun and away from it, nothing is added
                float c0 = dot(D, _MainLightPosition.xyz), g = _SsLook.y;
                float hg = (1.0 - g * g) / pow(max(1.0 + g * g - 2.0 * g * c0, 1e-3), 1.5);
                float phase = max(min(lerp(1.0, hg, 0.75), 3.0) - 0.65, 0.0);
                float3 sun = _MainLightColor.rgb;
                float sunny = saturate(dot(sun, float3(0.3, 0.5, 0.2)) * 2.5);
                float3 add = sun * (beta * sunlit * phase * _SsLook.x);
                float dim = 1.0 - _SsLook.w * sunny * (1.0 - exp(-beta * shaded * _SsLook.z));
                // (a pixel that is not a number blooms into a disc)
                if (any((asuint(add) & 0x7F800000) == 0x7F800000)) return float4(0, 0, 0, 1);
                return float4(max(add, 0), saturate(dim));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
