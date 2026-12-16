// Extra frames (optional; Winter Walk's ExtraFrames.cs, 2026-12-16; the user: "frame generation support if possible"): between
// two frames the game really draws, one made from the last real one, seen from where the player's eyes are NOW.
//
// Every point of the last picture is known in the world (its depth and the camera it was drawn with), so where it lies in the
// present view follows; things that moved of themselves go on as they were going. The way has to be found backwards: for a
// pixel of the new picture, which point of the old one lands on it? A few steps of putting right the miss find it.
//
//   0 Keep    the finished picture, before the game's panels are drawn over it
//   1 Far     its depth
//   2 Own     how things moved of themselves: the game's motion vectors less what the camera's own movement explains
//   3 Make    the new frame, onto the screen
Shader "BWM/ExtraFrame"
{
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #pragma target 5.0

        Texture2D<float4> _BefColor, _BefMotion;
        Texture2D<float> _BefDepth;
        float4x4 _BefInvVP, _BefWasVP, _BefNowVP, _BefVP, _BefNowInvVP;      // the kept frame's, the one's before it, this moment's; the kept frame's and this moment's the other way
        float4 _BefSize, _BefEye, _BefHow;             // size, 1 / size; the kept frame's eye; x how far on things go, y 1: for tests, tint what was made up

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
            float4 p = mul(_BefInvVP, float4(uv.x * 2 - 1, 1 - uv.y * 2, max(raw, 1e-6), 1));      // (the sky: very far off along the same way)
            return p.xyz / p.w;
        }
        float2 Seen(float4x4 vp, float3 p, out float w)
        {
            float4 c = mul(vp, float4(p, 1)); w = c.w;
            return c.xy / max(c.w, 1e-4) * float2(0.5, -0.5) + 0.5;
        }
        ENDHLSL

        Pass { Name "Keep"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target { return float4(_BefColor.SampleLevel(sampler_PointClamp, i.uv, 0).rgb, 1); }
            ENDHLSL
        }
        Pass { Name "Far"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target { return _BefDepth.SampleLevel(sampler_PointClamp, i.uv, 0); }
            ENDHLSL
        }
        Pass { Name "Own"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target
            {
                float raw = _BefDepth.SampleLevel(sampler_PointClamp, i.uv, 0), w;
                float2 all_ = _BefMotion.SampleLevel(sampler_PointClamp, i.uv, 0).xy;
                float2 was = Seen(_BefWasVP, World(i.uv, raw), w);
                float2 own = all_ - (i.uv - was);
                if (w <= 0 || dot(own, own) < 1e-7) own = 0;      // (under a third of a thousandth of the picture: the depth's grain)
                return float4(clamp(own, -0.2, 0.2), 0, 0);
            }
            ENDHLSL
        }
        Pass { Name "Make"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float2 Lands(float2 s, out float raw)
            {
                raw = _BefDepth.SampleLevel(sampler_PointClamp, s, 0);
                float w;
                float2 to = Seen(_BefNowVP, World(s, raw), w);
                if (w <= 0) to = s;
                return to + _BefMotion.SampleLevel(sampler_PointClamp, s, 0).xy * _BefHow.x;
            }
            float4 Frag(V2F i) : SV_Target
            {
                float2 uv = float2(i.uv.x, 1 - i.uv.y);      // (the kept pictures lie with their foot up, the screen does not)
                // where it would be if everything were very far off (the turn of the view alone), and from there by steps
                float4 off_ = mul(_BefNowInvVP, float4(uv.x * 2 - 1, 1 - uv.y * 2, 1e-6, 1));
                float w0, raw; float2 s = Seen(_BefVP, off_.xyz / off_.w, w0);
                if (w0 <= 0) s = uv;
                float2 best = s; float miss = 1e9;
                [loop] for (int k = 0; k < 6; k++)
                {
                    float2 off = uv - Lands(saturate(s), raw);
                    float m = dot(off * _BefSize.xy, off * _BefSize.xy);
                    if (m < miss) { miss = m; best = s; }
                    if (m < 0.04) break;
                    s += off;
                }
                // nothing lands here: what stood behind something that has moved aside. Filled from the side it moved away from,
                // the further of the two neighbours along the way of the miss
                if (miss > 2.5)
                {
                    float2 off = uv - Lands(saturate(best), raw);
                    float2 way = normalize(off * _BefSize.xy + 1e-5) * _BefSize.zw;
                    float far = 2; float2 pick = best;
                    [unroll] for (int j = -3; j <= 3; j++)
                    {
                        float2 q = saturate(best + way * j * 3);
                        float r = _BefDepth.SampleLevel(sampler_PointClamp, q, 0);
                        if (r < far) { far = r; pick = q; }
                    }
                    best = pick;
                }
                float3 c = _BefColor.SampleLevel(sampler_LinearClamp, saturate(best), 0).rgb;
                if (_BefHow.y > 0.5 && miss > 2.5) c = float3(1, 0, 1);
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
