// Christmas light strings, and everything else of ours that glows of itself: lantern glass, windows, lamps. Made for this
// edition. One opaque mesh; the vertex colour is the thing's colour, and uv.x says what a vertex is part of:
//   0  the wire: unlit, with a little sky light so it is not a black line
//   1  a plain glow, as bright as _Glow at any hour, breathing by _Twinkle and _Speed on its own phase (uv.y): what every
//      mesh made before 2026-12-21 has (Kit.AddGlow, the puzzles' lamps and eyes), and it looks as it did. A material
//      whose glowing things are bulbs or stars says so with _Heart (0 as it was .. 1): they also get the bulbs' white
//      heart, on the facets that face the eye, their share by day and the sun's glint. The covered bridge's three
//      thousand hand-built bulbs and stars are such (the island's build sets it on their material), and the stars.
//   2  a string bulb (Kit.LightString, Kit.AddBulb): glass round a white-hot heart, steady with twinkle bulbs or running
//      its string's programme (BwmBulb.hlsl), never smaller on screen than _MinPx pixels (it is grown about its own
//      middle; its light is gathered, half kept), dimmer by day (_DayShare), with the sun's glint on it.
//      TEXCOORD2: xyz from the bulb's middle to this vertex, w its code (its place along the string + programme / 4).
//   3  a window seen from outside (Kit.AddPanes): the room's lamp and fire behind it, brightest low and in the middle,
//      each window its own warmth; it comes on at its own moment of the dusk and keeps a share by day (someone is home).
//   4  a lantern's glass: frosted, sooty at the edges, with the flame drawn where the real flame at the lantern's middle
//      would be seen through each pane (so it is one flame from any side and across a corner); it comes on at dusk, among
//      the first lights of the island; unlit, the glass shows the sky in it. uv.y of 2 or more: lit at any hour (indoors).
//   5  a window seen from inside: daylight through frosted glass by day, a dark pane with the room faintly in it by night
//      (until 2026-12-21 the inside of every cabin window glowed blue at midnight).
//      For 3 to 5, TEXCOORD2: xy the place on the pane (-1..1 across and up), zw its half width and half height (m).
//
// Until 2026-12-21 a bulb was one colour at 2.6 on two sines over a diamond's outline, the same by day and by night; an
// 8 cm bulb is a pixel wide at 110 m, and from across a site the strings broke into crawling specks; and glass was "lit
// the same at noon and at midnight, and comes on never" (the final review of the lights).
Shader "BWM/FairyLight"
{
    Properties
    {
        _Glow ("Glow", Range(0, 8)) = 2.6
        _Twinkle ("Twinkle depth of a plain glow", Range(0, 1)) = 0.45
        _Speed ("Twinkle speed of a plain glow", Float) = 1.7
        _Core ("White-hot heart of a bulb, and a lantern's flame", Range(0, 12)) = 2
        _Heart ("Plain glow drawn as bulbs are: how far", Range(0, 1)) = 0
        _DayShare ("Share of a bulb's light by day", Range(0, 1)) = 0.6
        _MinPx ("Smallest string bulb on screen: its radius in pixels", Float) = 0.9
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Glow;
            float _Twinkle;
            float _Speed;
            float _Core;
            float _Heart;
            float _DayShare;
            float _MinPx;
        CBUFFER_END
        float _BwmNight;      // 0 day .. 1 night, set by Winter Walk
        #include "BwmBulb.hlsl"

        // Where a vertex is drawn. A string bulb far off is grown about its own middle so that it is never under _MinPx
        // pixels in radius (every pass places it the same, so its depth agrees with what is drawn). 'gain': the share of its
        // light a grown bulb keeps (gathered into the pixels it is given, half kept); 'px': its radius on screen as built.
        float3 FairyPlace(float3 positionOS, float2 uv, float4 own, out float gain, out float px)
        {
            gain = 1.0;
            px = 100.0;
            float3 placed = positionOS;
            if (uv.x > 1.5 && uv.x < 2.5)
            {
                float3 middle = positionOS - own.xyz;
                float dist = max(distance(TransformObjectToWorld(middle), _WorldSpaceCameraPos), 0.05);
                px = 0.04 * BwmPixelsPerMetre(dist);                    // (a string bulb is 4 cm in radius)
                float grow = max(1.0, _MinPx / max(px, 1e-4));
                gain = lerp(1.0 / (grow * grow), 1.0, 0.5);
                placed = middle + own.xyz * grow;
            }
            return placed;
        }
        ENDHLSL

        Pass
        {
            Name "Lights"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 own : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 sky : TEXCOORD1;         // rgb the sky's light and a quarter of the sun's; a how far it is day (0 night .. 1)
                float3 toEye : TEXCOORD2;       // from the surface to the eye (world)
                float3 normalWS : TEXCOORD3;
                float4 own : TEXCOORD4;         // a bulb: xyz the way from its middle (world), w its code; a pane: xy its place, zw its half size (m)
                float2 gain : TEXCOORD5;        // a string bulb: x the share of its light it keeps, y its radius on screen (px)
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float gain, px;
                float3 positionWS = TransformObjectToWorld(FairyPlace(v.positionOS.xyz, v.uv, v.own, gain, px));
                o.positionCS = TransformWorldToHClip(positionWS);
                o.color = v.color;
                o.uv = v.uv;
                float3 up = max(SampleSH(float3(0.0, 1.0, 0.0)), 0.0);
                o.sky = float4(up + GetMainLight().color * 0.25, saturate(dot(up, float3(0.3, 0.5, 0.2)) / 0.3));
                o.toEye = _WorldSpaceCameraPos - positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                bool bulb = v.uv.x > 1.5 && v.uv.x < 2.5;
                o.own = bulb ? float4(TransformObjectToWorldDir(v.own.xyz, false), v.own.w) : v.own;
                o.gain = float2(gain, px);
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 c = i.color.rgb;
                float kind = i.uv.x;
                float night = saturate(_BwmNight);
                float3 v = normalize(i.toEye);
                float3 n = dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0.0, 1.0, 0.0);
                if (!front) n = -n;      // (towards the eye however the face is wound: Kit.AddGlow's boxes and the panes are wound inwards)
                float3 tune = BwmBulbTune();
                float3 hot = lerp(c, float3(1.0, 0.95, 0.86), 0.82);      // a filament is white whatever the glass
                float facing = saturate(dot(n, v));
                float3 sunGlint = _MainLightColor.rgb * (pow(saturate(dot(reflect(-_MainLightPosition.xyz, n), v)), 24.0) * 0.5);
                float3 rgb = c;

                if (kind < 0.5)
                {
                    // the wire (its one constant term only by day: every such constant is, BwmSnowCommon.hlsl)
                    rgb = c * (i.sky.rgb * 0.6 + 0.03 * i.sky.a);
                }
                else if (kind < 1.5)
                {
                    // a plain glow: slow breathing plus a quick shimmer, each on its own phase, exactly as before...
                    float phase = i.uv.y * 6.2831853;
                    float twinkle = 1.0 - _Twinkle * (0.5 + 0.35 * sin(_Time.y * _Speed + phase) + 0.15 * sin(_Time.y * _Speed * 3.7 + phase * 5.0));
                    rgb = c * _Glow * twinkle;
                    // ...and where its material's things are bulbs: the glass deeper where it is seen aslant, a white heart on
                    // the facets turned to the eye (they flash in turn as a walker passes), dimmer by day, the sun's glint
                    float bulbs = saturate(_Heart);
                    float f2 = facing * facing;
                    rgb = rgb * lerp(1.0, 0.6 + 0.4 * facing, bulbs) + hot * (f2 * f2 * _Core * tune.z * bulbs * twinkle * lerp(0.3, 1.0, night));
                    rgb = rgb * lerp(1.0, lerp(_DayShare, 1.0, night), bulbs) + sunGlint * bulbs;
                }
                else if (kind < 2.5)
                {
                    // a string bulb: glass round a hot heart. Its "normal" is the way out from its own middle, so the glow is
                    // round on a faceted drop; the heart only where the bulb is large enough on screen to show one
                    float f = saturate(dot(normalize(i.own.xyz + float3(0.0, 1e-6, 0.0)), v));
                    float level = BwmBulbLevel(i.uv.y, i.own.w, 1.0) * lerp(_DayShare, 1.0, night) * i.gain.x;
                    float f2 = f * f;
                    float3 glass = c * ((0.5 + 0.5 * f) * _Glow);
                    float3 heart = hot * (f2 * f2 * f * _Core * tune.z * lerp(0.3, 1.0, night) * saturate((i.gain.y - 1.0) * 0.5));
                    rgb = (glass + heart) * level + sunGlint;
                }
                else
                {
                    // a pane of glass
                    float2 p = i.own.xy, m = max(i.own.zw, 0.005);
                    float2 q = p * m;                                       // metres from its middle
                    float mine = frac(i.uv.y);                              // its own number
                    float flame = BwmBulbLevel(mine, 0.75, 0.0);             // a flame's flicker, about 1
                    float3 sheen = max(SampleSH(reflect(-v, n)), 0.0) * 0.25;      // unlit glass shows the sky in it
                    if (kind < 3.5)
                    {
                        float lit = max(smoothstep(0.0, 0.05, night - (0.08 + 0.34 * frac(mine * 3.3))), BwmWindowDay());
                        float y = q.y + 0.25 * m.y;
                        float room = 0.5 + 0.5 * exp(-(q.x * q.x + y * y) / (0.5 * m.y * m.y + 0.05));
                        float3 on = c * (_Glow * room * (0.75 + 0.5 * frac(mine * 7.7)) * (1.0 + (flame - 1.0) * 0.6));
                        rgb = lerp(c * 0.06 * i.sky.rgb + sheen, on, lit);
                    }
                    else if (kind < 4.5)
                    {
                        // (the lamps are the island's first lights at dusk, within a few seconds of each other; their points
                        // and halos in BWM/TinyLight come on in the same moments)
                        float lit = i.uv.y >= 2.0 ? 1.0 : smoothstep(0.0, 0.05, night - (0.05 + 0.07 * frac(mine * 3.3)));
                        float3 r = normalize(cross(float3(0.0, 1.0, 0.0), n) + float3(1e-5, 0.0, 0.0));      // the way the pane's x runs (the builder's own rule)
                        // the flame stands half the lantern's width behind the glass: where the eye's ray meets it
                        float2 slip = float2(dot(v, r), v.y) / max(dot(v, n), 0.25) * m.x;
                        float2 fq = q - slip + float2(0.0, 0.25 * m.y);     // low in the lantern
                        float wide = 0.085 * m.y, tall = 0.21 * m.y * (1.0 + 2.5 * (flame - 1.0));      // it stretches as it flares
                        float tongue = exp(-(fq.x * fq.x / (wide * wide) + fq.y * fq.y / (tall * tall)));
                        float frost = exp(-dot(q, q) / (0.55 * m.y * m.y));
                        float soot = 1.0 - 0.35 * smoothstep(0.55, 1.0, max(abs(p.x), abs(p.y)));
                        float3 on = (c * (_Glow * (0.3 + 0.7 * frost) * soot) + float3(1.0, 0.93, 0.78) * (tongue * (1.0 + _Core) * tune.z * BwmFlameGain())) * flame;
                        rgb = lerp(c * 0.12 * i.sky.rgb + sheen, on, lit);
                    }
                    else
                    {
                        float room = exp(-dot(q, q) / (0.6 * m.y * m.y + 0.05));
                        rgb = c * (_Glow * i.sky.a) + float3(1.0, 0.72, 0.42) * (0.05 * room * night);
                    }
                }
                return half4(rgb, 1);
            }
            ENDHLSL
        }
        // The game renders deferred and URP copies depth before our forward passes draw: this pass puts the
        // surface into the depth buffer during the GBuffer pass, so the fog and other depth effects do not see through it

        Pass
        {
            Name "GBufferDepth"
            Tags { "LightMode" = "UniversalGBuffer" "UniversalMaterialType" = "Unlit" }      // depth, normal and a plain albedo: BwmGBuffer.hlsl
            ZWrite On
            ColorMask 0 3
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BwmGBuffer.hlsl"
            struct PlacedAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 own : TEXCOORD2; };
            BwmGBufferVaryings Vert(PlacedAttributes v)
            {
                BwmGBufferVaryings o;
                float gain, px;
                o.positionCS = TransformObjectToHClip(FairyPlace(v.positionOS.xyz, v.uv, v.own, gain, px));      // (as the lit pass places it)
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            BwmGBufferOut Frag(BwmGBufferVaryings i, bool front : SV_IsFrontFace) { return BwmGBuffer(i.normalWS, front, half3(0.4, 0.4, 0.4)); }
            ENDHLSL
        }


        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct PlacedAttributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 own : TEXCOORD2; };
            float4 Vert(PlacedAttributes v) : SV_POSITION
            {
                float gain, px;
                return TransformObjectToHClip(FairyPlace(v.positionOS.xyz, v.uv, v.own, gain, px));
            }
            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
}
