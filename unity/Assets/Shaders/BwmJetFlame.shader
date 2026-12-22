// A jetpack's exhaust (2026-12-16; the flames were cones of plain glowing colour, and from a few metres read as two carrots).
// The mesh (ItemModels.JetpackFlame) is thin shells of revolution round each nozzle's line, one inside another, whose vertex
// colour says where a point is: r how far along the flame (0 at the nozzle .. 1 at its tip), g which shell (0 the hottest, 1 the
// outermost), b round it (0..1), a a number of its own. A shell is dense where it is looked at face on and thin at its edge,
// so the cones have no outline; the heat runs white, yellow, orange, red along and outwards, torn into licks near the tip by
// noise that streams down the flame, with the bright beads of a fast jet near the nozzle. Premultiplied: it adds light by
// night, and by day covers a little of what is behind it, or it could not be seen against snow.
// Since 2026-12-21 it also draws the small fires players stand beside (a cabin's hearth, a candle, the chiminea: Kit.AddFlame
// builds the same kind of shells standing up; they were glowing boxes) and the core of the monster's breath: six properties
// whose defaults are the jetpack's flame exactly as it was. _Cells: how many licks along it; _Beads: a fast jet's beads;
// _TearFrom: how far along it starts to tear; _Cool: a cooler, wood flame; _Fall: how fast its heat falls along it (a jet
// that lands hot: little); _Base: blue at its foot, as a candle's; _Whip: how fast its tip whips (a hearth's sways).
Shader "BWM/JetFlame"
{
    Properties
    {
        _Bright ("Brightness", Float) = 2.4
        _Cover ("How much it hides what is behind", Range(0, 1)) = 0.45
        _Stream ("How fast it streams (1/s)", Float) = 7
        _Flutter ("Flutter at the tip (m)", Float) = 0.022
        _Cells ("Licks along it", Float) = 4
        _Beads ("A fast jet's beads", Range(0, 1)) = 1
        _TearFrom ("Torn away from (how far along)", Range(0, 1)) = 0.35
        _Cool ("A cooler, wood flame", Range(0, 0.6)) = 0
        _Fall ("How fast its heat falls along it", Range(0, 1.5)) = 0.95
        _Base ("Blue at its foot (a candle)", Range(0, 1)) = 0
        _Whip ("How fast its tip whips (1: a jet)", Range(0.05, 2)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull (2 back; 0 off for a shell seen from inside)", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+15" "IgnoreProjector" = "True" }

        Pass
        {
            Name "JetFlame"
            Tags { "LightMode" = "UniversalForwardOnly" }      // (the game renders deferred: see BwmSnow.shader)
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Bright, _Cover, _Stream, _Flutter;
                float _Cells, _Beads, _TearFrom, _Cool, _Fall, _Base, _Whip, _Cull;
            CBUFFER_END
            float _BwmNight;             // 0 day .. 1 night

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 where : COLOR; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            float Hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            // value noise that repeats every 'wrap' across (round the flame)
            float Noise(float2 p, float wrap)
            {
                float2 c = floor(p), f = p - c;
                f = f * f * (3.0 - 2.0 * f);
                float x0 = fmod(c.x, wrap), x1 = fmod(c.x + 1.0, wrap);
                float y0 = c.y - 251.0 * floor(c.y / 251.0), y1 = (c.y + 1.0) - 251.0 * floor((c.y + 1.0) / 251.0);      // (it streams for hours: kept small)
                return lerp(lerp(Hash(float2(x0, y0)), Hash(float2(x1, y0)), f.x), lerp(Hash(float2(x0, y1)), Hash(float2(x1, y1)), f.x), f.y);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float along = v.color.r, own = v.color.a * 6.2831853;
                float3 p = v.positionOS.xyz;
                // the tip whips about; the nozzle's end holds still
                float t = _Time.y * _Whip;
                p.x += (sin(t * 43.0 + along * 7.0 + own) + 0.6 * sin(t * 71.0 - along * 5.0 + own * 2.0)) * _Flutter * along * along;
                p.z += (cos(t * 37.0 + along * 6.0 + own) + 0.6 * sin(t * 63.0 - along * 4.0 + own * 3.0)) * _Flutter * along * along;
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.where = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float along = i.where.r, shell = i.where.g, round = i.where.b, own = i.where.a;
                float t = _Time.y * _Stream;
                float facing = abs(dot(normalize(i.normalWS), normalize(_WorldSpaceCameraPos - i.positionWS)));
                float lick = Noise(float2(round * 6.0, along * _Cells - t + own * 17.0), 6.0) * 0.62 + Noise(float2(round * 11.0, along * _Cells * 2.25 - t * 1.7 + own * 31.0), 11.0) * 0.38;

                // thick where it is seen face on, and torn away towards the tip
                float body = smoothstep(0.08, 0.95, facing);
                float end = 1.0 - smoothstep(_TearFrom, 0.95, along + (lick - 0.5) * 0.75);
                float dense = body * end * lerp(1.0, 0.62, shell);

                // the beads where a fast jet meets the air: bright, near the nozzle, the hot shells only
                float beads = _Beads * pow(saturate(0.5 + 0.5 * cos(along * 40.0)), 5.0) * saturate(1.0 - along * 2.6) * (1.0 - shell);
                float heat = saturate(1.1 - _Cool - along * _Fall - shell * 0.42 + (lick - 0.5) * 0.45 + (facing - 0.6) * 0.3);
                half3 c = lerp(half3(1.0, 0.1, 0.012), half3(1.0, 0.36, 0.03), smoothstep(0.0, 0.4, heat));
                c = lerp(c, half3(1.0, 0.74, 0.24), smoothstep(0.35, 0.7, heat));
                c = lerp(c, half3(1.0, 0.95, 0.8), smoothstep(0.68, 1.0, heat));
                c = lerp(c, half3(0.25, 0.45, 1.0), _Base * saturate(1.0 - along * 5.0) * (1.0 - shell) * 0.7);      // (a candle burns blue at the wick)
                float light = _Bright * lerp(1.0, 0.75, _BwmNight) * (0.55 + 0.9 * heat + 1.2 * beads);
                return half4(c * (dense * light), dense * _Cover * lerp(1.0, 0.35, _BwmNight));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
