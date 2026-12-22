// A fire's glow in the air (Winter Walk's FireGlow.cs, 2026-12-21; the user: "the snow and fire effects can be made much
// more striking and believable"). Fire lights the snow now (FireLights.cs), but the air between stayed empty: no halo in
// mist, nothing of a burning cabin showing through a blizzard. This adds the light that mist and falling snow between the
// eye and what is seen scatter towards the eye. Nearly nothing in clear air; a soft ball of orange round every fire in the
// dawn's mist and at night; a glare that carries through a storm.
//
// Worked out exactly, not marched: for a point light, the light scattered along a line of sight from the eye to the
// surface T metres off is the integral of 1 / (distance to the light) squared, which is
//     (atan((T - b) / h) + atan(b / h)) / h
// with b how far along the line it passes nearest the light and h how near. So a thing standing before the fire cuts its
// glow off (T is short) and one behind it does not.
//
// One square a fire, turned to the eye and as big as the glow reaches, so a far fire costs a few pixels; a fire the eye is
// in or beside is drawn over the whole picture. Up to eight at once (DrawProcedural with as many instances; each looks
// itself up by SV_InstanceID). The monster's breath is a line: each line of sight takes the point of the jet nearest it.
// Added onto the picture after everything in the world and before the game's bloom.
Shader "BWM/FireGlow"
{
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            Name "Glow"
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 5.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define FG_MOST 8
            Texture2D<float> _FgDepth;
            float4x4 _FgVP, _FgInvVP;
            float4 _FgEye;                  // the camera's place
            float4 _FgFwd;                  // the way it looks
            float4 _FgAt[FG_MOST];          // xyz the fire (a jet's start); w how far its glow reaches (m)
            float4 _FgTo[FG_MOST];          // xyz to a jet's end (0: a point); w 1 / its length squared (0: a point)
            float4 _FgCol[FG_MOST];         // rgb its colour times its power times the air's scattering (linear); a its heart (m2): nothing counts as nearer than this
            float4 _FgHow;                  // x how many; y how fast the glow tightens (1 / m); z spare; w the air's dimming (1 / m)

            struct V2F { float4 pos : SV_POSITION; float4 clip : TEXCOORD0; float which : TEXCOORD1; };

            static const float2 FgCorner[6] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, -1), float2(1, 1), float2(-1, 1) };

            V2F Vert(uint id : SV_VertexID, uint inst : SV_InstanceID)
            {
                V2F o;
                float2 c = FgCorner[id % 6];
                float4 a = _FgAt[inst], to = _FgTo[inst];
                float3 mid = a.xyz + to.xyz * 0.5;
                float R = a.w + 0.5 * length(to.xyz);
                float3 q = mid - _FgEye.xyz;
                float d2 = max(dot(q, q), 1e-4);
                float4 pos = float4(2, 2, 1, 1);                                      // nothing: off the picture
                if ((float)inst < _FgHow.x - 0.5)
                {
                    if (d2 < 1.5625 * R * R) pos = float4(c, UNITY_NEAR_CLIP_VALUE, 1);          // the eye is in the glow or beside it: the whole picture
                    else if (dot(q, _FgFwd.xyz) > -R)
                    {
                        // a square turned to the eye that holds the ball's whole outline (which is wider than its middle)
                        float3 qn = q * rsqrt(d2);
                        float3 X = normalize(cross(float3(0, 1, 0), qn) + float3(1e-4, 0, 0));
                        float3 Y = cross(qn, X);
                        float s = R * rsqrt(max(1.0 - R * R / d2, 0.3));
                        pos = mul(_FgVP, float4(mid + (X * c.x + Y * c.y) * s, 1));
                    }
                }
                o.pos = pos; o.clip = pos; o.which = (float)inst;
                return o;
            }

            float4 Frag(V2F i) : SV_Target
            {
                float2 uv = i.clip.xy / max(i.clip.w, 1e-5) * float2(0.5, -0.5) + 0.5;
                int k = (int)(i.which + 0.5);
                float raw = _FgDepth.SampleLevel(sampler_PointClamp, uv, 0);
                float4 far = mul(_FgInvVP, float4(uv.x * 2 - 1, 1 - uv.y * 2, max(raw, 1e-6), 1));
                float3 ray = far.xyz / far.w - _FgEye.xyz;
                float len = length(ray);
                float3 D = ray / max(len, 1e-4);
                float T = raw <= 1e-7 ? 1e5 : len;      // (depth runs backwards: 0 is the sky)
                float4 a = _FgAt[k], to = _FgTo[k], c = _FgCol[k];
                // a jet: the point of it this line of sight passes nearest
                float3 src = a.xyz;
                if (to.w > 0.0)
                {
                    float3 w = _FgEye.xyz - a.xyz;
                    float b0 = dot(D, to.xyz), c0 = dot(to.xyz, to.xyz), d0 = dot(D, w), e0 = dot(to.xyz, w), den = c0 - b0 * b0;
                    src = a.xyz + to.xyz * (den > 1e-4 ? saturate((e0 - b0 * d0) / den) : 0.5);
                }
                float3 q = src - _FgEye.xyz;
                float b = dot(q, D), h2 = max(dot(q, q) - b * b, 0.0);
                float f = h2 / max(a.w * a.w, 1e-4);
                if (f >= 1.0) return 0;
                float h = sqrt(h2 + c.a);
                float air = (atan((T - b) / h) + atan(b / h)) / h;
                float win = 1.0 - f; win *= win;
                float3 sum = c.rgb * (air * win * exp(-h * _FgHow.y - _FgHow.w * max(b, 0.0)));
                // (a pixel that is not a number blooms into a disc)
                return any((asuint(sum) & 0x7F800000) == 0x7F800000) ? 0 : float4(max(sum, 0), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
