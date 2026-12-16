// Fireworks (Winter Walk's Fireworks.cs; 2026-12-16, the user: "a larger multiple simultaneously exploding red & green
// fireworks display", "make them different colors depending on the region of the island"). One draw is one shell: either its
// climb (a comet shedding sparks) or its burst. Nothing is simulated on the CPU: each spark is a ribbon whose points are where
// it was a little earlier, worked out here from the shell's age, so a burst of 420 sparks costs one draw and no work a frame.
//
// The mesh ("Firework Sparks", made by FireworkModels.cs): a spark is a ribbon of eight pairs of points.
//   POSITION   the way it flies (a unit vector; the sparks' ways cover the ball evenly)
//   TEXCOORD0  x how far back along its trail (0 the head .. 1 the tail), y the side (-1, 1)
//   TEXCOORD1  four numbers of its own, 0..1
//   TEXCOORD2  x what it is (0 a spark's trail, 3 its star, 1 the flash, 2 the glow), y its number over the count
// The shell, set on each renderer by Winter Walk:
//   _At     the burst's middle (a climb: where it was launched); w the time it was born, on _BwmFireworkNow's clock
//   _To     a climb: where it bursts; w how long the climb takes
//   _Shape  x the burst's radius (m), y its kind (below), z a number of its own, w how long it lives (s)
//   _ColA, _ColB  its sparks' colour and its heart's (or its trail's)
// Kinds: 0 a peony (a ball of stars with a heart of the other colour), 1 a chrysanthemum (long trails), 2 a willow (gold,
// drooping, long), 3 a ring with a heart, 4 crackle (stars that end in white glitter), 5 a palm (a few thick arms), 9 a climb.
// Sparks are premultiplied: by night they add light, by day they cover the sky behind them, or they could not be seen on it.
// A spark is never drawn narrower than about a pixel; thinner, its light goes into that pixel instead.
Shader "BWM/Firework"
{
    Properties
    {
        _Night ("Brightness by night", Float) = 2.6
        _Day ("Brightness by day", Float) = 1.25
        _MinSize ("Narrowest on screen (radians)", Float) = 0.0013
        _At ("Middle, born", Vector) = (0, 0, 0, 0)
        _To ("Climb to, for", Vector) = (0, 0, 0, 1)
        _Shape ("Radius, kind, seed, life", Vector) = (40, 0, 0, 3)
        _ColA ("Colour", Color) = (1, 0.1, 0.1, 1)
        _ColB ("Heart", Color) = (0.1, 1, 0.2, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Firework"
            Tags { "LightMode" = "UniversalForwardOnly" }      // (the game renders deferred: see BwmSnow.shader)
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Night, _Day, _MinSize;
                float4 _At, _To, _Shape;
                half4 _ColA, _ColB;
            CBUFFER_END
            float _BwmFireworkNow;       // the clock the shells are born on (Winter Walk, every frame)
            float _BwmFireworkGain;      // 0: 1 (Winter Walk's live brightness, for tests)
            float _BwmNight;             // 0 day .. 1 night

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 r : TEXCOORD1; float2 what : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; half4 color : COLOR; };

            float Hash(float n) { return frac(sin(n * 91.3458 + 17.77) * 47453.5453); }

            // how a shell of this kind opens: x drag (1/s), y how fast it sinks (m/s2), z its trail (s), w its sparks' width (m)
            float4 Flight(float kind)
            {
                if (kind < 0.5) return float4(2.3, 5.5, 0.4, 0.6);         // peony
                if (kind < 1.5) return float4(1.9, 5.5, 1.0, 0.6);         // chrysanthemum
                if (kind < 2.5) return float4(1.35, 8.0, 1.4, 0.5);        // willow
                if (kind < 3.5) return float4(2.2, 5.5, 0.45, 0.66);       // ring
                if (kind < 4.5) return float4(2.4, 5.5, 0.34, 0.55);       // crackle
                return float4(1.7, 7.5, 0.85, 1.15);                       // palm
            }

            // where a spark that left with 'way' (its length the share of the radius it reaches) is after t seconds
            float3 Spark(float3 way, float t, float4 f)
            {
                float e = (1.0 - exp(-f.x * t)) / f.x;
                return way * (_Shape.x * f.x * e) + float3(0.0, -1.0, 0.0) * (f.y * (t - e) / f.x);
            }

            // where the climbing shell is after t seconds: up fast, slowing to nothing at the burst, with a slight lean
            float3 Climb(float t)
            {
                float u = saturate(t / max(_To.w, 0.01));
                float rise = 1.0 - (1.0 - u) * (1.0 - u);
                float3 p = lerp(_At.xyz, _To.xyz, float3(u, rise, u));
                float wob = (1.0 - u) * 0.35;
                p.xz += float2(sin(t * 9.0 + _Shape.z * 6.3), cos(t * 8.0 + _Shape.z * 4.1)) * wob;
                return p;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float age = _BwmFireworkNow - _At.w;
                float kind = _Shape.y, life = _Shape.w, seed = _Shape.z;
                float gain = lerp(_Day, _Night, _BwmNight) * (_BwmFireworkGain > 0.0 ? _BwmFireworkGain : 1.0);
                bool climb = kind > 8.5;

                // the flash as it bursts and the glow it leaves in the air: two squares that face the camera
                bool star = v.what.x > 2.5;
                if (v.what.x > 0.5 && !star)
                {
                    float big = v.what.x < 1.5 ? 0.42 : 1.5;
                    float light = v.what.x < 1.5 ? 2.2 * exp(-age * 13.0) : 0.2 * exp(-age * 1.5);
                    float3 at = _At.xyz;
                    if (climb) { at = Climb(age); big = 0.0; light = 0.0; if (v.what.x < 1.5 && age < _To.w) { big = 1.0; light = 1.3; } }
                    float radius = climb ? 2.4 * big : _Shape.x * big;
                    if (age < 0.0 || age > life) radius = 0.0;
                    float3 vs = TransformWorldToView(at);
                    vs.xy += v.positionOS.xy * radius;
                    o.positionCS = TransformWViewToHClip(vs);
                    float3 c = v.what.x < 1.5 ? lerp(_ColA.rgb, float3(1, 1, 1), 0.7) : _ColA.rgb;
                    o.color = half4(c * light * gain * lerp(0.35, 1.0, _BwmNight), 0.0);
                    o.uv = float4(v.positionOS.xy, 1.0, 0.0);
                    return o;
                }

                float3 head, back;      // this point of the ribbon, and one a little further back (the way it runs)
                float light, width, hot;
                float3 colour;
                float u = star ? 0.0 : v.uv.x;      // (a star is its trail's head, drawn as a round glow that faces the camera)
                const float D = 0.02;
                if (climb)
                {
                    // the comet: some ribbons are its own tail, the rest sparks it shed on the way that fall and go out
                    float T = _To.w;
                    if (v.what.y < 0.06)
                    {
                        float lag = 0.5 * (0.4 + 0.6 * v.r.x);
                        float t = age - lag * u;
                        head = Climb(max(t, 0.0)); back = Climb(max(t - D, 0.0));
                        light = (age < T + 0.05 ? 1.6 : 0.0) * pow(1.0 - u, 1.5);
                        width = 0.8; hot = 1.0 - u; colour = lerp(_ColB.rgb, _ColA.rgb, u);
                    }
                    else
                    {
                        float born = v.r.x * T, t = age - born - 0.1 * u, last = 0.35 + 0.55 * v.r.y;
                        float3 from = Climb(born), way = v.positionOS.xyz * (1.6 + 1.8 * v.r.z) - float3(0, 2.5, 0);
                        float tt = max(t, 0.0);
                        head = from + way * tt - float3(0, 3.0 * tt * tt, 0);
                        back = from + way * max(tt - D, 0.0) - float3(0, 3.0 * max(tt - D, 0.0) * max(tt - D, 0.0), 0);
                        light = (age > born && age < T + 0.6 ? 1.0 : 0.0) * saturate(1.0 - (age - born) / last) * (1.0 - u) * 1.1;
                        width = 0.26; hot = 0.35; colour = _ColB.rgb;
                    }
                }
                else
                {
                    float4 f = Flight(kind);
                    float3 way = v.positionOS.xyz;
                    float reach = 0.93 + 0.1 * v.r.x;
                    bool heart = false;
                    colour = _ColA.rgb;
                    if (kind < 0.5 || (kind > 3.5 && kind < 4.5)) { heart = v.r.y < 0.26; if (heart) { reach *= 0.46; colour = _ColB.rgb; } }
                    else if (kind > 2.5 && kind < 3.5)
                    {
                        heart = v.r.y < 0.34;
                        if (heart) { reach *= 0.4; colour = _ColB.rgb; }
                        else
                        {
                            // flattened onto a leaning plane
                            float a = seed * 6.2832; float3 n = normalize(float3(0.75 * cos(a), 0.75, 0.75 * sin(a)));
                            way = way - n * dot(way, n); way = normalize(way + 1e-4) ; reach = 1.0 + 0.03 * (v.r.x - 0.5);
                        }
                    }
                    else if (kind > 4.5)
                    {
                        // drawn together into a few arms
                        float arm = floor(v.r.z * 13.0);
                        float z = 1.0 - 2.0 * (arm + 0.5) / 13.0, a = arm * 2.39996 + seed * 6.2832, s = sqrt(max(0.0, 1.0 - z * z));
                        way = normalize(float3(s * cos(a), z * 0.8 + 0.28, s * sin(a)) + way * 0.07);
                        reach = 0.55 + 0.5 * v.r.x;
                    }
                    float t = age - f.z * u * (0.75 + 0.5 * v.r.w), tt = max(t, 0.0);
                    head = _At.xyz + Spark(way * reach, tt, f); back = _At.xyz + Spark(way * reach, max(tt - D, 0.0), f);
                    if (tt < D) back = _At.xyz;
                    float own = life * (heart ? 0.78 : 0.86 + 0.16 * v.r.z), p = saturate(age / own);
                    light = (age >= 0.0 && age < own ? 1.0 : 0.0) * (1.0 - smoothstep(0.6, 1.0, p));
                    float tail = kind > 0.5 && kind < 2.5 || kind > 4.5 ? pow(1.0 - u, 1.15) : pow(1.0 - u, 2.0);
                    // late on the stars glitter; a crackle's end in white flashes
                    float beat = Hash(v.what.y * 877.0 + floor((age + v.r.x) * (kind > 3.5 && kind < 4.5 ? 16.0 : 11.0)));
                    float late = smoothstep(0.42, 0.75, p);
                    float glitter = lerp(1.0, beat * beat * 2.0, late * (kind > 3.5 && kind < 4.5 ? 1.0 : 0.55));
                    light *= tail * glitter;
                    if (kind > 3.5 && kind < 4.5) colour = lerp(colour, float3(1.0, 0.95, 0.85), late * 0.85);
                    if (kind > 0.5 && kind < 2.5) colour = lerp(colour, _ColB.rgb, saturate(u * 0.7 + (kind > 1.5 ? p * 0.5 : 0.0)));
                    hot = exp(-age * 6.0) * 0.8 + 0.08 * (1.0 - u) * (1.0 - p);
                    width = f.w * (1.0 - 0.35 * p);
                }

                float3 eye = GetCameraPositionWS();
                float dist = max(length(head - eye), 0.5);
                if (star)
                {
                    // the star itself: a hot point in a round glow of its colour, what the eye takes the shell's colour from
                    float r = climb ? 0.0 : max(width * 2.6, dist * _MinSize * 1.9);
                    if (light <= 0.002) r = 0.0;
                    float3 vs = TransformWorldToView(head);
                    vs.xy += v.uv.xy * r;
                    o.positionCS = TransformWViewToHClip(vs);
                    o.color = half4(colour * light * gain, saturate(light) * lerp(0.8, 0.1, _BwmNight));
                    o.uv = float4(v.uv.xy, 2.0, saturate(hot));
                    return o;
                }
                float want = width * (1.0 - 0.75 * u) * 0.5, least = dist * _MinSize * 0.5;
                float half_ = max(want, least);
                light *= lerp(1.0, saturate(want / half_), 0.6);      // (what is thinner than a pixel keeps some of its light, not all: far bursts stay bright)
                float3 run = head - back;
                float3 side = cross(run, eye - head);
                float len = length(side);
                side = len > 1e-6 ? side / len : float3(1, 0, 0);
                if (light <= 0.002) half_ = 0.0;
                o.positionCS = TransformWorldToHClip(head + side * (v.uv.y * half_));
                colour = lerp(colour, float3(1, 1, 1), saturate(hot));
                o.color = half4(colour * light * gain, saturate(light * 1.3) * lerp(0.95, 0.15, _BwmNight));
                o.uv = float4(v.uv.x, v.uv.y, 0.0, saturate(hot));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (i.uv.z > 1.5)
                {
                    float d = length(i.uv.xy), glow = saturate(1.0 - d), core = 1.0 - smoothstep(0.14, 0.34, d);
                    half3 white = lerp(i.color.rgb, max(i.color.r, max(i.color.g, i.color.b)).xxx, 0.55);
                    half3 c = i.color.rgb * glow * glow * glow * 0.75 + lerp(i.color.rgb, white, saturate(0.5 + i.uv.w)) * core * 1.5;
                    return half4(c, i.color.a * saturate(core + glow * glow * 0.5));
                }
                if (i.uv.z > 0.5)
                {
                    float d = saturate(1.0 - length(i.uv.xy));
                    return half4(i.color.rgb * d * d * d, 0.0);
                }
                float across = 1.0 - i.uv.y * i.uv.y;
                float body = across * across;
                half3 rgb = i.color.rgb * (body + 0.6 * body * body);
                return half4(rgb, i.color.a * body);
            }
            ENDHLSL
        }
    }
}
