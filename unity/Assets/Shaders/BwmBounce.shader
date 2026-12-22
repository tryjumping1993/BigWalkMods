// Bounced light in screen space (optional; Winter Walk's BounceLight.cs, 2026-12-16; the user: "add optional global
// illumination"). Light that falls on one thing and shines on the next: snow lighting the underside of a fir, a fire on a
// cabin's walls, a crystal on the rock beside it. Worked out from what is on the screen: the lit picture, the depth and
// the normals, so nothing is baked and everything that moves or burns takes part; what is off the screen gives nothing.
//
// 2026-12-21 (the review of every effect; the user: "the ray-tracing/global illumination didn't make much of a
// difference"). Two things in here were part of why. Trace worked out how much of the sky each point still sees and then
// threw it away (the next pass wrote its count of frames over it): on an isle lit mostly by its sky, losing sky is the half
// of this that shows, and only the ray-traced kind had it. Now, as there (BWM/BounceRT), what stands before the sky more
// than three quarters of a metre off takes _BgiRay.y of the sky's light away again, as light less than nothing carried
// through the same passes: under a fir's skirt, between cabins, under the bridge's roof it grows a little darker (the
// game's own occlusion sees only creases). And Add took the hue from the lit picture for any surface whose GBuffer colour
// was 0.8 grey, from when every shader of ours said 0.8; they say their own colour now, and the test only caught game
// surfaces that happen to be that grey: it is gone.
//
// Passes, all but the last at half the picture's size:
//   0 Gather     the lit picture made small, its brightest specks held down (a bulb of one pixel would flicker)
//   1 Trace      the light arriving at each point, by a visibility mask (Therrien, Levesque and Gilet, "Screen Space Indirect
//                Lighting with Visibility Bitmask", 2023): along a few lines through the pixel, each sample seen covers the
//                sectors of the half circle that it takes up (it is as thick as _Thick), and gives its light to those
//                that nothing nearer covered
//   2 Gone by    what was worked out for the same place in the frames before, carried over by the camera's movement
//   3 Smooth     a blur that keeps to the surface (three goes, each twice as wide)
//   4 Add        onto the picture: the light times what the surface reflects
//   5 Look       the light alone, for tests
Shader "BWM/Bounce"
{
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #pragma target 5.0

        Texture2D<float4> _BgiColor, _BgiSmall, _BgiLight, _BgiHistory, _BgiAlbedo, _BgiNormals;
        Texture2D<float> _BgiDepth, _BgiWasDepth;
        #define sampler_lc sampler_LinearClamp
        #define sampler_pc sampler_PointClamp

        float4x4 _BgiInvVP, _BgiVP, _BgiWasVP, _BgiView;
        float4 _BgiFull, _BgiHalf;        // size, 1 / size
        float4 _BgiEye;                   // the camera's place; w 1 when the normals are packed as an octahedron
        float4 _BgiLens;                  // x the picture's height in pixels over twice the tangent of half its angle, y slices, z steps a side, w frame
        float4 _BgiHow;                   // x reach (m), y thickness (m), z strength, w the most frames remembered
        float4 _BgiStep;                  // x how wide this go of the blur is (pixels)
        float4 _BgiRay;                   // y how much of the sky's light is taken off where something stands in its way (x, z: the ray-traced kind's)

        struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        V2F Vert(uint id : SV_VertexID)
        {
            V2F o;
            o.uv = float2((id << 1) & 2, id & 2);
            o.pos = float4(o.uv * float2(2, -2) + float2(-1, 1), UNITY_NEAR_CLIP_VALUE, 1);
            return o;
        }

        float RawDepth(float2 uv) { return _BgiDepth.SampleLevel(sampler_pc, uv, 0); }
        bool Sky(float raw) { return raw <= 1e-7; }      // (depth runs backwards: 0 is the far end)
        float3 World(float2 uv, float raw)
        {
            float4 p = mul(_BgiInvVP, float4(uv.x * 2 - 1, 1 - uv.y * 2, raw, 1));
            return p.xyz / p.w;
        }
        float EyeDepth(float raw) { return LinearEyeDepth(raw, _ZBufferParams); }
        float3 Normal(float2 uv)
        {
            float4 g = _BgiNormals.SampleLevel(sampler_pc, uv, 0);
            if (_BgiEye.w > 0.5)
            {
                float2 oct = Unpack888ToFloat2(g.xyz) * 2 - 1;
                return UnpackNormalOctQuadEncode(oct);
            }
            return normalize(g.xyz + 1e-5);
        }
        bool Bad(float3 c) { return any((asuint(c) & 0x7F800000) == 0x7F800000); }      // (not a number, or endless: asked of the bits, which the compiler leaves alone)
        float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
        // a different number for each pixel, well spread (Jimenez' gradient noise), stepped on each frame by a share that
        // never comes round. Each k is its own pattern and its own share: two taken from one pattern went together, and left
        // rings round a lamp that no number of frames smoothed away
        float Noise(float2 px, int k)
        {
            float2 q = k == 0 ? px : k == 1 ? px.yx + float2(47.0, 17.0) : px + float2(113.0 + 31.0 * k, 59.0 * k);
            float a = frac(52.9829189 * frac(dot(q, float2(0.06711056, 0.00583715))));
            return frac(a + fmod(_BgiLens.w, 1024) * (k == 1 ? 0.7548776662 : 0.6180339887));
        }
        ENDHLSL

        Pass      // 0: the picture made small
        {
            Name "Gather"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target
            {
                float3 sum = 0; float w = 0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float2 o = float2((k & 1) ? 0.5 : -0.5, (k & 2) ? 0.5 : -0.5) * _BgiHalf.zw;
                    float3 c = _BgiColor.SampleLevel(sampler_lc, i.uv + o, 0).rgb;
                    c = Bad(c) ? 0 : max(c, 0);
                    float a = 1 / (1 + Luma(c));                 // (a bright speck counts for less)
                    sum += c * a; w += a;
                }
                float raw = RawDepth(i.uv);
                return float4(min(sum / w, 24), Sky(raw) ? 0 : 1);      // (the sky is not a surface: its light is the ambient's already)
            }
            ENDHLSL
        }

        Pass      // 1: the light that arrives
        {
            Name "Trace"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float Ang(float c) { c = clamp(c, -1, 1); return acos(c); }
            // the sky's light on a face turned n: the ambient the engine leaves for a draw with no renderer, as URP's SampleSH
            // reads it (BWM/BounceRT does the same through Lighting.hlsl)
            float3 SkyOn(float3 n)
            {
                float4 a = float4(n, 1.0);
                float3 l = float3(dot(unity_SHAr, a), dot(unity_SHAg, a), dot(unity_SHAb, a));
                float4 b = n.xyzz * n.yzzx;
                l += float3(dot(unity_SHBr, b), dot(unity_SHBg, b), dot(unity_SHBb, b));
                l += unity_SHC.rgb * (n.x * n.x - n.y * n.y);
                return max(l, 0.0);
            }
            uint Sectors(float lo, float hi)
            {
                uint a = (uint)floor(saturate(lo) * 32), n = (uint)ceil(saturate(hi - lo) * 32);
                uint m = n >= 32 ? 0xFFFFFFFF : ((1u << n) - 1u);
                return a >= 32 ? 0 : m << a;
            }

            float4 Frag(V2F i) : SV_Target
            {
                float raw = RawDepth(i.uv);
                if (Sky(raw)) return 0;
                float3 P = World(i.uv, raw), N = Normal(i.uv), E = _BgiEye.xyz - P;
                float far = length(E); float3 V = E / far;
                float eye = EyeDepth(raw);
                P += N * (0.004 * eye);      // (off the surface by the depth's grain)
                float reach = clamp(_BgiHow.x * _BgiLens.x / eye, 12, 0.42 * _BgiFull.y);      // pixels
                int slices = (int)_BgiLens.y, steps = (int)_BgiLens.z;
                float2 px = i.pos.xy;
                float turn = Noise(px, 0), along = Noise(px, 1);
                float thick = _BgiHow.y * (1 + 0.04 * eye);

                float3 light = 0; float open = 0, openFar = 0;
                [loop] for (int s = 0; s < slices; s++)
                {
                    float phi = (s + turn) * PI / slices;
                    float2 dir = float2(cos(phi), sin(phi));
                    // the slice: the plane through the eye's ray and this line across the picture, in the world
                    float3 ahead = World(i.uv + dir * 4 * _BgiFull.zw, raw) - World(i.uv, raw);
                    float3 across = ahead - V * dot(ahead, V); across = normalize(across + 1e-9);
                    float3 axis = cross(across, V);
                    float3 flat = N - axis * dot(N, axis);
                    float len = max(length(flat), 1e-4);
                    float n = sign(dot(across, flat)) * Ang(dot(flat / len, V));
                    uint taken = 0, takenFar = 0;
                    [unroll] for (int side = -1; side <= 1; side += 2)
                        [loop] for (int k = 0; k < steps; k++)
                        {
                            float t = (k + along) / steps;
                            float2 uv = i.uv + dir * side * (1.5 + t * t * reach) * _BgiFull.zw;
                            if (any(uv < 0) || any(uv > 1)) break;
                            float r = RawDepth(uv);
                            if (Sky(r)) continue;
                            float3 d = World(uv, r) - P, back = d - V * thick;
                            float dist = length(d);
                            float3 l = d / max(dist, 1e-4);
                            float2 fb = float2(Ang(dot(l, V)), Ang(dot(normalize(back), V)));
                            // angles from the normal, -90 to 90 degrees, as 0..1 of the half circle
                            fb = saturate((side * fb - n + HALF_PI) / PI);
                            if (side < 0) fb = fb.yx;
                            uint bits = Sectors(min(fb.x, fb.y), max(fb.x, fb.y)), fresh = bits & ~taken;
                            taken |= bits;
                            if (dist > 0.75) takenFar |= bits;      // (what stands well off: the game's own occlusion has the creases)
                            if (fresh == 0) continue;
                            float share = countbits(fresh) / 32.0;
                            float facing = saturate(dot(N, l)), from = saturate(dot(Normal(uv), -l) * 1.2 + 0.1);
                            float near = saturate(1.5 - dist / (2.5 * _BgiHow.x));
                            float4 c = _BgiSmall.SampleLevel(sampler_lc, uv, 0);
                            light += c.rgb * (share * facing * from * near);
                        }
                    open += 1 - countbits(taken) / 32.0;
                    openFar += 1 - countbits(takenFar) / 32.0;
                }
                light *= 2.0 / slices; open /= slices; openFar /= slices;
                float hot = Luma(light); light *= 1 / max(1, hot / 12);
                // the sky this point no longer sees: the game lit it by the whole sky, so that share is taken off again (the
                // strength is put on after: the sky's share is not to be strengthened). Not at the picture's very edge, where
                // what covers the sky may be half off the screen and would come and go as the view turns
                float2 rim = min(i.uv, 1 - i.uv);
                float covered = (1 - openFar) * saturate(min(rim.x, rim.y) / 0.04);
                light -= SkyOn(N) * (_BgiRay.y / max(_BgiHow.z, 0.01) * covered);
                return float4(light, open);
            }
            ENDHLSL
        }

        Pass      // 2: what it was before
        {
            Name "GoneBy"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target
            {
                float raw = RawDepth(i.uv);
                float4 now = _BgiLight.SampleLevel(sampler_pc, i.uv, 0);
                if (Sky(raw)) return 0;
                float3 P = World(i.uv, raw);
                float4 was = mul(_BgiWasVP, float4(P, 1));
                float2 uv = was.xy / was.w * float2(0.5, -0.5) + 0.5;
                float count = 0; float3 old = 0;
                if (was.w > 0 && all(uv > 0) && all(uv < 1))
                {
                    // the four places round it that were this same surface
                    float2 at = uv * _BgiHalf.xy - 0.5, f = frac(at); int2 b = (int2)floor(at);
                    float4 sum = 0; float w = 0;
                    [unroll] for (int k = 0; k < 4; k++)
                    {
                        int2 q = b + int2(k & 1, k >> 1);
                        if (any(q < 0) || any(q >= (int2)_BgiHalf.xy)) continue;
                        float d = _BgiWasDepth.Load(int3(q, 0));
                        if (abs(d - was.w) > 0.04 * was.w + 0.05) continue;
                        float a = ((k & 1) ? f.x : 1 - f.x) * ((k >> 1) ? f.y : 1 - f.y);
                        sum += _BgiHistory.Load(int3(q, 0)) * a; w += a;
                    }
                    if (w > 0.05) { sum /= w; old = sum.rgb; count = sum.a; }
                }
                // held to what is round it now, loosely, so that a light put out is soon gone
                float3 m = 0, v = 0;
                [unroll] for (int y = -1; y <= 1; y++) [unroll] for (int x = -1; x <= 1; x++)
                {
                    float3 c = _BgiLight.SampleLevel(sampler_pc, i.uv + float2(x, y) * 2 * _BgiHalf.zw, 0).rgb;
                    m += c; v += c * c;
                }
                m /= 9; v = sqrt(max(v / 9 - m * m, 0));
                old = clamp(old, m - 2.2 * v - 0.01, m + 2.2 * v + 0.01);
                count = min(count + 1, _BgiHow.w);
                float4 o = float4(lerp(old, now.rgb, 1 / count), count);
                return Bad(o.rgb) ? 0 : o;
            }
            ENDHLSL
        }

        Pass      // 3: smooth over the surface
        {
            Name "Smooth"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target
            {
                float raw = RawDepth(i.uv);
                float4 mid = _BgiLight.SampleLevel(sampler_pc, i.uv, 0);
                if (Sky(raw)) return mid;
                float3 P = World(i.uv, raw), N = Normal(i.uv);
                float eye = EyeDepth(raw), grain = 0.012 * eye * (1 + _BgiStep.x * 0.5) + 0.01;
                float young = 1 + 2 * saturate(1 - mid.a / 8);      // (little remembered: smoothed wider)
                float3 sum = mid.rgb; float w = 1;
                float a0 = Noise(i.pos.xy, 2 + (int)_BgiStep.x) * TWO_PI;
                [unroll] for (int k = 0; k < 8; k++)
                {
                    float a = a0 + k * 2.39996, r = sqrt((k + 0.7) / 8.0) * 2.6 * _BgiStep.x * young;
                    float2 uv = i.uv + float2(cos(a), sin(a)) * r * _BgiHalf.zw;
                    float q = RawDepth(uv);
                    if (Sky(q)) continue;
                    float off = abs(dot(World(uv, q) - P, N));
                    float b = exp(-off / grain) * pow(saturate(dot(Normal(uv), N)), 12);
                    sum += _BgiLight.SampleLevel(sampler_lc, uv, 0).rgb * b; w += b;
                }
                return float4(sum / w, mid.a);
            }
            ENDHLSL
        }

        HLSLINCLUDE
        // the light at a point of the whole picture, from the small one's four nearest of the same surface
        float3 LightAt(float2 uv, float raw)
        {
            float3 P = World(uv, raw), N = Normal(uv); float eye = EyeDepth(raw);
            float2 at = uv * _BgiHalf.xy - 0.5, f = frac(at), b = floor(at);
            float3 sum = 0; float w = 1e-5;
            [unroll] for (int k = 0; k < 4; k++)
            {
                float2 q = (b + float2(k & 1, k >> 1) + 0.5) * _BgiHalf.zw;
                float d = RawDepth(q);
                if (Sky(d)) continue;
                float a = ((k & 1) ? f.x : 1 - f.x) * ((k >> 1) ? f.y : 1 - f.y) + 0.02;
                a *= exp(-abs(dot(World(q, d) - P, N)) / (0.01 * eye + 0.01)) * (0.1 + saturate(dot(Normal(q), N))) + 1e-4;
                sum += _BgiLight.SampleLevel(sampler_pc, q, 0).rgb * a; w += a;
            }
            return sum / w;
        }
        ENDHLSL

        Pass      // 4: onto the picture
        {
            Name "Add"
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target
            {
                float raw = RawDepth(i.uv);
                if (Sky(raw)) return 0;
                float3 albedo = _BgiAlbedo.SampleLevel(sampler_pc, i.uv, 0).rgb;
                return float4(LightAt(i.uv, raw) * albedo * _BgiHow.z, 0);
            }
            ENDHLSL
        }

        Pass      // 5: the light alone
        {
            Name "Look"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target
            {
                float raw = RawDepth(i.uv);
                return float4(Sky(raw) ? 0 : LightAt(i.uv, raw) * _BgiHow.z, 1);
            }
            ENDHLSL
        }

        Pass      // 6: how far off each point is, kept for the next frame
        {
            Name "Far"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(V2F i) : SV_Target { float raw = RawDepth(i.uv); return Sky(raw) ? 0 : EyeDepth(raw); }
            ENDHLSL
        }
    }
    Fallback Off
}
