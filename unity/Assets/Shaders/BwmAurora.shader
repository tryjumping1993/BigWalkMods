// The Winter Isle's night sky in a clear spell: an aurora over the mountain, one bright star, now and then a shooting
// star. Made for this edition, 2026-12-21 (the final review of the lights; the user: "improve them as much as you think
// they can be", "much more striking"). The island's night is overcast by rule and black beyond its lamps; in the dead of
// some nights the cloud parts for a few minutes (Winter Walk's NightSky.cs, on the shared clock and the walk's seed as
// the blizzards are, so everyone in a walk sees the same sky at the same moment and nothing is sent).
//
// The mesh ("Night Sky", NightSkyDome.cs in the island's pack) is the upper half of a ball of directions; the vertex
// shader sets it about the camera at the far plane, so every solid thing hides it and nothing of the game's own sky is
// touched: its light is only added over whatever the sky is. While nothing shows its vertices are collapsed and it costs
// nothing. It draws first of the transparent queue.
//
// The aurora: two curtains, each a sheet of light standing on a wandering line across the sky, in a slab from 1 to 1.7
// above the eye in its own units, stepped through along the eye's ray (_BwmAurora.z steps; the sheet's thickness follows
// the step, so there is no dither and no grain for the night's exposure to amplify). Green at the foot, violet above,
// rayed along its length, drifting slowly. Nothing of it below about ten degrees: the horizon is the game's fog's.
//
//   _BwmAurora (Winter Walk): x the aurora 0..1 (times its live strength), y the shared clock less _Time.y (s),
//                             z steps, w how clear the sky is 0..1 (the star and the shooting stars)
Shader "BWM/Aurora"
{
    Properties
    {
        _Strength ("Aurora brightness", Float) = 0.05
        _Arc ("The arc lies this way across the sky (world x, z)", Vector) = (-0.92, 0, -0.38, 0)
        _Star ("The bright star's way (world)", Vector) = (-0.74, 0.62, -0.27, 0)
        _StarGlow ("The star's brightness", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-200" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Aurora"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Strength, _StarGlow;
                float4 _Arc, _Star;
            CBUFFER_END
            float4 _BwmAurora;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.dir = v.positionOS.xyz;
                o.positionCS = float4(2.0, 2.0, 2.0, 1.0);      // not shown: every point the same one, off the screen, and nothing is drawn at all
                if (_BwmAurora.x + _BwmAurora.w >= 0.004)
                {
                    float4 cs = TransformWorldToHClip(_WorldSpaceCameraPos + v.positionOS.xyz * 800.0);
                    #if UNITY_REVERSED_Z
                        cs.z = cs.w * 1e-6;                     // on the far plane: behind everything solid
                    #else
                        cs.z = cs.w * (1.0 - 1e-6);
                    #endif
                    o.positionCS = cs;
                }
                return o;
            }

            float Hash1(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
            float Noise1(float x) { float i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f); return lerp(Hash1(i), Hash1(i + 1.0), f); }

            // One curtain. 'a': how far sideways the eye's ray travels for each unit it climbs, along the arc (x) and
            // towards it (y); 'away': how far off the curtain stands; 'own': a number of its own
            float3 Curtain(float2 a, float t, float away, float own, int steps)
            {
                float3 sum = float3(0.0, 0.0, 0.0);
                float stride = abs(a.y) * 0.7 / steps;                      // how far across the sheet one step goes
                float thick = max(0.10, stride * 0.9);                      // (never thinner than a step, or the sheet breaks into slices)
                for (int k = 0; k < steps; k++)
                {
                    float hn = (k + 0.5) / steps, h = 1.0 + 0.7 * hn;
                    float2 q = a * h;
                    float stands = away + 0.35 * sin(q.x * 0.9 + t * 0.05 + own) + 0.12 * sin(q.x * 2.7 - t * 0.11 + own * 2.3);
                    float across = (q.y - stands) / thick;
                    float sheet = exp(-across * across) * (0.10 / thick);
                    float rays = 0.3 + 1.25 * Noise1(q.x * 9.0 + t * 0.35 + own * 7.0) * Noise1(q.x * 23.0 - t * 0.2 + own * 3.0);
                    float foot = smoothstep(0.0, 0.07, hn) * exp(-hn * 3.2);      // a sharp lower edge, fading upwards
                    float3 col = lerp(float3(0.16, 1.0, 0.42), float3(0.5, 0.2, 0.9), smoothstep(0.25, 1.0, hn));
                    sum += col * (sheet * rays * foot);
                }
                return sum * (4.0 / steps);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float t = _Time.y + _BwmAurora.y;
                float3 colour = float3(0.0, 0.0, 0.0);
                float up = smoothstep(0.05, 0.2, d.y);                      // nothing near the horizon (the fog is the game's there)
                if (_BwmAurora.x > 0.004 && up > 0.0)
                {
                    float2 arc = normalize(_Arc.xz + float2(1e-5, 0.0));
                    float2 lean = d.xz / max(d.y, 0.05);
                    float2 a = float2(lean.x * -arc.y + lean.y * arc.x, dot(lean, arc));      // along the arc, towards it
                    if (a.y > 0.2 && a.y < 9.0)                             // only the half of the sky the arc stands in
                    {
                        int steps = (int)clamp(_BwmAurora.z, 6.0, 20.0);
                        float3 curtains = Curtain(a, t, 1.35, 0.0, steps) + 0.6 * Curtain(a, t * 1.3, 2.5, 4.1, steps);
                        colour += curtains * (_Strength * _BwmAurora.x * up);
                    }
                }
                // one bright star with a cross of rays, that scintillates; and now and then a shooting star, the same for
                // everyone (not until the cloud has well parted)
                float clear = smoothstep(0.4, 0.8, _BwmAurora.w);
                if (clear > 0.004)
                {
                    float3 s = normalize(_Star.xyz + float3(0.0, 1e-5, 0.0));
                    float3 r = normalize(cross(float3(0.0, 1.0, 0.0), s) + float3(1e-5, 0.0, 0.0));
                    float3 u = cross(s, r);
                    float2 p = float2(dot(d, r), dot(d, u)) / 0.012;        // the star's own square, 0.7 of a degree
                    if (dot(d, s) > 0.99)
                    {
                        float2 ap = abs(p);
                        float star = exp(-dot(p, p) * 30.0) * 4.0 + exp(-ap.y * 30.0) * pow(saturate(1.0 - ap.x), 3.0) + exp(-ap.x * 30.0) * pow(saturate(1.0 - ap.y), 3.0);
                        colour += float3(1.0, 0.93, 0.8) * (star * _StarGlow * clear * (0.8 + 0.2 * sin(t * 7.0 + 2.0 * sin(t * 3.1))));
                    }
                    float slot = floor(t / 9.0), into = t - slot * 9.0;
                    if (Hash1(slot * 7.13) > 0.8 && into < 0.7)             // one slot in five: a shooting star every 45 s or so
                    {
                        float az = Hash1(slot * 3.7) * 6.2832, el = 0.5 + 0.6 * Hash1(slot * 9.1);
                        float3 from = float3(cos(el) * cos(az), sin(el), cos(el) * sin(az));
                        float3 go = normalize(cross(from, float3(0.3, 1.0, 0.2)) + float3(0.0, -0.5, 0.0));
                        float3 head = normalize(from + go * (0.35 * into / 0.7));
                        float3 tail = normalize(from + go * (0.35 * max(into / 0.7 - 0.25, 0.0)));
                        float3 seg = head - tail;
                        float along = saturate(dot(d - tail, seg) / max(dot(seg, seg), 1e-6));
                        float miss = length(d - (tail + seg * along));
                        colour += float3(0.9, 0.95, 1.0) * (exp(-miss * miss / (0.0012 * 0.0012)) * along * along * (1.0 - into / 0.7) * 0.8 * clear);
                    }
                }
                return half4(colour, 0.0);
            }
            ENDHLSL
        }
    }
}
