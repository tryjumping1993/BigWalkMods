// Heat shimmer over fires and along the monster's breath (Winter Walk's HeatHaze.cs, 2026-12-21; the user: "the snow and
// fire effects can be made much more striking and believable"). The cue that says a fire is HOT and not only bright:
// what is seen through the air over it wavers. By day, against snow and dark firs, where flames have least contrast, it is
// what the eye catches; and it softens the hard top of the flames where they end.
//
// Drawn after everything in the world (flames and smoke too) and before the game's bloom. The picture is copied once
// (Keep); then only the pixels whose line of sight passes through hot air IN FRONT of what is seen there are drawn again,
// taken from the copy a few pixels aside (Shimmer). Every other pixel is discarded untouched.
//
// Hot air is up to eight capsules (HeatHaze.cs lays them from FireLights' fires): over each fire a column that rises from
// it, leans with the wind, widens and weakens with height; along the breath one from the jaws to where it strikes, as hot
// all along. The ripple is laid in the WORLD and streams upward, so it stays with the fire when the view turns. How far
// the picture is pushed is an angle (0.05 rad at a column's heart: about 6 pixels at 12 m on a 1600-line screen, as real
// shimmer shrinks with distance), never more than _HtHow2.x pixels, and never under _HtHow2.y where the column is some
// forty pixels wide (or the breath, seen from 70 m, would not shimmer at all: the first numbers, 0.006 rad, came to a
// tenth of a pixel there). What stands nearer than the hot air is never dragged into it: a trunk before the fire is still.
//
// No texture of its own and none of the fire's: its noise is worked out here (a pack-less walk has no fire noise).
Shader "BWM/Heat"
{
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #pragma target 5.0

        #define HT_MOST 8
        Texture2D<float4> _HtColor, _HtKept;
        Texture2D<float> _HtDepth;
        float4x4 _HtInvVP;
        float4 _HtEye;                  // the camera's place
        float4 _HtFwd;                  // xyz the way it looks; w the picture's height in pixels over twice the tangent of half its angle
        float4 _HtSize;                 // the picture's size, 1 / size
        float4 _HtA[HT_MOST];           // xyz a column's foot (a jet's start); w its radius there (m)
        float4 _HtB[HT_MOST];           // xyz from its foot to its top (a jet's end); w how hot, 0..1 (under 0: a jet, as hot all along)
        float4 _HtHow;                  // x how many; y the push at 1 m (pixels: the angle times the lens); z how far off it is drawn (m); w ripples to the metre
        float4 _HtHow2;                 // x the most the picture is pushed (pixels); y the least, where a column is wide on the screen; z a clock (s); w how fast the ripples rise (m/s)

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
            float4 p = mul(_HtInvVP, float4(uv.x * 2 - 1, 1 - uv.y * 2, raw, 1));
            return p.xyz / p.w;
        }
        ENDHLSL

        Pass      // 0: the picture as it is, kept
        {
            Name "Keep"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target { return _HtColor.SampleLevel(sampler_PointClamp, i.uv, 0); }
            ENDHLSL
        }

        Pass      // 1: seen through hot air
        {
            Name "Shimmer"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float HtHash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }
            float HtValue(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(HtHash(c), HtHash(c + float2(1, 0)), f.x), lerp(HtHash(c + float2(0, 1)), HtHash(c + float2(1, 1)), f.x), f.y);
            }
            // two numbers about nothing that waver: smooth noise at two sizes (within 1.5 either way, mostly within 0.6)
            float2 HtRipple(float2 q)
            {
                float2 a = float2(HtValue(q), HtValue(q + float2(37.2, 11.7)));
                float2 b = float2(HtValue(q * 2.3 + 5.1), HtValue(q * 2.3 + float2(19.4, 3.3)));
                return (a - 0.5) * 2.0 + (b - 0.5);
            }

            float4 Frag(V2F i) : SV_Target
            {
                float raw = _HtDepth.SampleLevel(sampler_PointClamp, i.uv, 0);
                float3 P = World(i.uv, max(raw, 1e-6)), ray = P - _HtEye.xyz;
                float len = length(ray);
                float3 D = ray / max(len, 1e-4);
                float T = raw <= 1e-7 ? 1e5 : len;      // (depth runs backwards: 0 is the sky)
                float2 push = 0; float heat = 0, nearest = 1e9;
                int n = (int)min(_HtHow.x + 0.5, (float)HT_MOST);
                [loop] for (int k = 0; k < n; k++)
                {
                    float4 a = _HtA[k], bb = _HtB[k];
                    // where this line of sight passes nearest the column's middle line
                    float3 w = _HtEye.xyz - a.xyz;
                    float b = dot(D, bb.xyz), c = dot(bb.xyz, bb.xyz), d = dot(D, w), e = dot(bb.xyz, w), den = c - b * b;
                    float s = den > 1e-4 ? saturate((e - b * d) / den) : 0.0;
                    float3 on = a.xyz + bb.xyz * s;
                    float t = dot(on - _HtEye.xyz, D);
                    if (t < 0.3 || t > T - 0.25 || t > _HtHow.z) continue;      // behind the eye, behind what is seen, or too far off
                    float3 at = _HtEye.xyz + D * t, off = at - on;
                    bool jet = bb.w < 0.0;
                    float r = a.w * (jet ? 1.0 + 0.6 * s : 1.0 + 1.4 * s);
                    float along = jet ? 1.0 : pow(1.0 - s, 1.3) * saturate(s * 8.0 + 0.15);
                    float g = abs(bb.w) * along * exp(-dot(off, off) / (r * r)) * saturate(2.0 - 2.0 * t / _HtHow.z);
                    if (g < 0.003) continue;
                    // in pixels: the angle at this distance, never under the least where the column is wide on the screen
                    float wide = 2.0 * r * _HtFwd.w / t;
                    float px = clamp(_HtHow.y / t, _HtHow2.y * saturate(wide / 40.0), _HtHow2.x);
                    float2 q = float2(dot(at.xz, float2(0.61, 0.79)), (at.y - _HtHow2.z * (_HtHow2.w + 0.4 * k)) * 0.6) * _HtHow.w;
                    push += HtRipple(q + 17.0 * k) * (g * px);
                    heat = max(heat, g); nearest = min(nearest, t);
                }
                if (heat < 0.004) discard;
                float far = length(push);
                if (far > _HtHow2.x) push *= _HtHow2.x / far;
                float2 duv = push * _HtSize.zw;
                // what stands before the hot air is not dragged into it
                float before = nearest * dot(D, _HtFwd.xyz) - 0.3;
                float there = _HtDepth.SampleLevel(sampler_PointClamp, i.uv + duv, 0);
                if ((there <= 1e-7 ? 1e5 : LinearEyeDepth(there, _ZBufferParams)) < before) duv = 0;
                // (taken at two places along the push, which softens it a little; the nearer one by the same rule)
                float2 duv2 = duv * 0.55;
                float there2 = _HtDepth.SampleLevel(sampler_PointClamp, i.uv + duv2, 0);
                if ((there2 <= 1e-7 ? 1e5 : LinearEyeDepth(there2, _ZBufferParams)) < before) duv2 = duv;
                float3 col = 0.5 * (_HtKept.SampleLevel(sampler_LinearClamp, i.uv + duv, 0).rgb + _HtKept.SampleLevel(sampler_LinearClamp, i.uv + duv2, 0).rgb);
                return float4(col, _HtKept.SampleLevel(sampler_PointClamp, i.uv, 0).a);      // (the picture's fourth number stays as it was)
            }
            ENDHLSL
        }
    }
    Fallback Off
}
