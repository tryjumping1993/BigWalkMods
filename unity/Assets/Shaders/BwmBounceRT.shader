// Bounced light by the graphics card's own ray tracing (optional; Winter Walk's BounceLight.cs Tracing and RayScene.cs,
// 2026-12-16; the user: "what about a full hardware RT option"). It takes the place of BWM/Bounce's Trace pass: real rays into
// a scene of what stands round the player (so what is off the screen counts too), and everything after it is the same.
//
// Each ray leaves the surface some way over its half sphere. What it meets gives the light the picture shows there, where that
// very spot is on the screen; elsewhere it is worked out: the thing's own colour (in its instance's number) in the sun, by a
// second ray towards it, and under the sky. And since the game has lit every surface by the whole sky, whatever a ray meets
// INSTEAD of the sky is taken off again (_BgiRay.y of it): under a roof or between rocks it grows darker, as it should.
// Direct3D 12 and a card with ray tracing only.
Shader "BWM/BounceRT"
{
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            Name "Rays"
            HLSLPROGRAM
            #pragma only_renderers d3d11
            #pragma use_dxc d3d11
            #pragma require inlineraytracing
            #pragma target 5.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "UnityRayQuery.cginc"

            RaytracingAccelerationStructure _BgiScene;
            Texture2D<float4> _BgiSmall, _BgiNormals;
            Texture2D<float> _BgiDepth;
            float4x4 _BgiInvVP, _BgiVP;
            float4 _BgiFull, _BgiHalf, _BgiEye, _BgiLens, _BgiHow;
            float4 _BgiRay;      // x how far rays go (m), y how much of the sky's light is taken off where something stands in its way, z rays a point

            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V2F Vert(uint id : SV_VertexID)
            {
                V2F o;
                o.uv = float2((id << 1) & 2, id & 2);
                o.pos = float4(o.uv * float2(2, -2) + float2(-1, 1), UNITY_NEAR_CLIP_VALUE, 1);
                return o;
            }
            float3 World(float2 uv, float raw) { float4 p = mul(_BgiInvVP, float4(uv.x * 2 - 1, 1 - uv.y * 2, raw, 1)); return p.xyz / p.w; }
            float3 Normal(float2 uv)
            {
                float4 g = _BgiNormals.SampleLevel(sampler_PointClamp, uv, 0);
                return _BgiEye.w > 0.5 ? UnpackNormalOctQuadEncode(Unpack888ToFloat2(g.xyz) * 2 - 1) : normalize(g.xyz + 1e-5);
            }
            uint Mix(uint v) { v = v * 747796405u + 2891336453u; v = ((v >> ((v >> 28) + 4u)) ^ v) * 277803737u; return (v >> 22) ^ v; }

            float4 Frag(V2F i) : SV_Target
            {
                float raw = _BgiDepth.SampleLevel(sampler_PointClamp, i.uv, 0);
                if (raw <= 1e-7) return 0;
                float3 P = World(i.uv, raw), N = Normal(i.uv);
                float eye = LinearEyeDepth(raw, _ZBufferParams);
                float3 from = P + N * (0.012 + 0.0025 * eye);
                uint seed = Mix((uint)i.pos.x + 4096u * Mix((uint)i.pos.y + 4096u * (uint)_BgiLens.w));
                float3 up = abs(N.y) < 0.95 ? float3(0, 1, 0) : float3(1, 0, 0), X = normalize(cross(up, N)), Z = cross(N, X);
                float3 sunWay = _MainLightPosition.xyz, sun = _MainLightColor.rgb;
                bool day = max(sun.r, max(sun.g, sun.b)) > 0.01 && sunWay.y > 0;

                float3 light = 0; float open = 0; int rays = max(1, (int)_BgiRay.z);
                [loop] for (int k = 0; k < rays; k++)
                {
                    seed = Mix(seed); float a = (seed & 0xFFFFFF) / 16777216.0 * 6.2831853;
                    seed = Mix(seed); float b = (seed & 0xFFFFFF) / 16777216.0, r = sqrt(b);
                    float3 way = normalize(X * (r * cos(a)) + Z * (r * sin(a)) + N * sqrt(1 - b));
                    RayDesc ray; ray.Origin = from; ray.Direction = way; ray.TMin = 0.001; ray.TMax = _BgiRay.x;
                    UnityRayQuery<RAY_FLAG_FORCE_OPAQUE> q;
                    q.TraceRayInline(_BgiScene, RAY_FLAG_NONE, 0xFF, ray);
                    q.Proceed();
                    if (q.CommittedStatus() != COMMITTED_TRIANGLE_HIT) { open += 1; continue; }
                    float far = q.CommittedRayT();
                    float3 H = from + way * far;
                    float3 c = -1;
                    // is this very spot on the screen?
                    float4 s = mul(_BgiVP, float4(H, 1));
                    if (s.w > 0.05)
                    {
                        float2 uv = s.xy / s.w * float2(0.5, -0.5) + 0.5;
                        if (all(uv > 0.002) && all(uv < 0.998))
                        {
                            float d = _BgiDepth.SampleLevel(sampler_PointClamp, uv, 0);
                            if (d > 1e-7 && abs(LinearEyeDepth(d, _ZBufferParams) - s.w) < 0.06 + 0.015 * s.w) c = _BgiSmall.SampleLevel(sampler_LinearClamp, uv, 0).rgb;
                        }
                    }
                    float3 sky = max(0, SampleSH(way));
                    if (c.r < 0)
                    {
                        uint id = q.CommittedInstanceID();
                        float3 own = float3((id >> 16) & 255, (id >> 8) & 255, id & 255) / 255.0;
                        c = own * max(0, SampleSH(float3(0, 1, 0))) * 0.6;
                        if (day)
                        {
                            RayDesc to; to.Origin = H - way * (0.02 + 0.002 * far); to.Direction = sunWay; to.TMin = 0.001; to.TMax = 200;
                            UnityRayQuery<RAY_FLAG_FORCE_OPAQUE | RAY_FLAG_ACCEPT_FIRST_HIT_AND_END_SEARCH> z;
                            z.TraceRayInline(_BgiScene, RAY_FLAG_NONE, 0xFF, to);
                            z.Proceed();
                            if (z.CommittedStatus() == COMMITTED_NOTHING) c += own * sun * 0.5;
                        }
                    }
                    c = min(c, 12);
                    light += c - sky * (_BgiRay.y / max(_BgiHow.z, 0.01));      // (the strength is put on after: the sky's share is not to be strengthened)
                }
                light /= rays; open /= rays;
                return any((asuint(light) & 0x7F800000) == 0x7F800000) ? 0 : float4(light, open);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
