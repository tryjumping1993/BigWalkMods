// Clear ice, as good as glass (2026-12-16; the user, of the floating ice island: "the entire island is mostly see through. The ice should
// look like nearly perfect glass"). The world behind it is seen through it, bent, with a fringe of colour where it is thick.
//
// The game draws its sea as a see-through thing (Crest), so glass among the game's own see-through things either loses the sea behind it or is painted
// over by it. So Winter Walk (winterwalk\GlassView.cs) draws all of this last, over the finished picture, with passes of its own:
//   1 Back   the far sides, seen from inside: their glints only, added
//   2 Front  the near sides, from a copy of the picture so far (_BwmScene, with its smaller sizes for frost), writing depth
//   3 Ghost  the near sides' glints only, added: what one spire shows of another behind it
// Pass 0 is for wherever that does not run (the editor, far off, a renderer it cannot get into): plain see-through, nothing bent.
// The sky's light comes as a global too: what is drawn by command gets no probe of its own.
// The mesh's colour stains the glass a little; its alpha is how much frost may lie on what faces up.
Shader "BWM/Glass"
{
    Properties
    {
        _Tint ("What it lets through", Color) = (0.93, 0.985, 1, 1)
        _Stain ("How much the mesh's colour stains it", Range(0, 1)) = 0.35
        _Thick ("How thick it is (m)", Float) = 0.6
        _Prism ("A prism (1) or a pane (0)", Range(0, 1)) = 1
        _Spread ("Colours spread apart", Range(0, 0.08)) = 0.007
        _Wave ("How uneven its surface is", Range(0, 0.3)) = 0.03
        _WaveSize ("Size of the unevenness (m)", Float) = 1.5
        _Mirror ("Mirrors at a shallow angle", Range(0, 1)) = 0.6
        _Frost ("The most frost there is", Range(0, 1)) = 0.35
        _FrostSize ("Size of the frost's patches (m)", Float) = 2
        _Cracks ("Hairlines in it", Range(0, 1)) = 0.06
        _Light ("A glow of its own at its edges after dark", Range(0, 1)) = 0.1
        _Body ("Drawn first: the island itself (1)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #pragma target 4.5
        #include "BwmSunShadowKeywords.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "BwmSunShadow.hlsl"
        #include "BwmLamps.hlsl"
        #include "BwmGlow.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            float _Stain, _Thick, _Prism, _Spread, _Wave, _WaveSize, _Mirror, _Frost, _FrostSize, _Cracks, _Light, _Body;
        CBUFFER_END

        float _BwmSkyCubeOn, _BwmGlassOn;
        float4 _BwmGlassAmb, _BwmSceneSize;      // the sky's light straight up; the copy's size, 1 / size
        TEXTURECUBE(_BwmSkyCube); SAMPLER(sampler_BwmSkyCube);
        TEXTURE2D(_BwmScene); TEXTURE2D(_BwmSceneDepth);

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : COLOR; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.color = v.color;
            return o;
        }

        float GHash(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
        float GNoise(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(GHash(i), GHash(i + float3(1, 0, 0)), f.x), lerp(GHash(i + float3(0, 1, 0)), GHash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(GHash(i + float3(0, 0, 1)), GHash(i + float3(1, 0, 1)), f.x), lerp(GHash(i + float3(0, 1, 1)), GHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        struct Glass { float3 n, w, v, glint, white; float mirror, frost, crack, far; float3 tint; };

        Glass Look(Varyings i, float side)
        {
            Glass g;
            g.n = (dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0)) * side;
            float3 toEye = GetWorldSpaceViewDir(i.positionWS); g.far = length(toEye); g.v = toEye / max(g.far, 1e-4);
            float3 at = i.positionWS;
            float near = saturate(1.0 - g.far / 160.0), close = saturate(1.0 - g.far / 60.0);

            // melted and frozen again: long swells, and a finer unevenness close to
            g.w = g.n;
            if (near > 0.01 && _Wave > 0.0001)
            {
                float3 q = at / _WaveSize; float c = GNoise(q); const float e = 0.3;
                float3 d = float3(GNoise(q + float3(e, 0, 0)), GNoise(q + float3(0, e, 0)), GNoise(q + float3(0, 0, e))) - c;
                if (close > 0.01) { float3 q2 = at * 5.0 / _WaveSize + 9.0; float c2 = GNoise(q2); d += (float3(GNoise(q2 + float3(e, 0, 0)), GNoise(q2 + float3(0, e, 0)), GNoise(q2 + float3(0, 0, e))) - c2) * 0.22 * close; }
                g.w = normalize(g.n - d * (_Wave * near / e));
            }
            float facing = saturate(dot(g.w, g.v));
            g.mirror = 0.04 + 0.96 * pow(1.0 - facing, 5.0) * _Mirror;
            g.tint = pow(max(_Tint.rgb * lerp(1.0, saturate(i.color.rgb), _Stain), 1e-3), 1.0 / max(facing, 0.35));

            // frost, in thin ragged patches on what faces up; hairlines in the depth of it
            g.frost = 0;
            float allow = i.color.a * _Frost * saturate(g.n.y * 3.0 - 1.2) * step(0.0, side);
            if (allow > 0.004)
            {
                float p = GNoise(at / _FrostSize) * 0.55 + GNoise(at * 3.1 / _FrostSize + 4.0) * 0.3 + GNoise(at * 11.0 / _FrostSize) * 0.15;
                g.frost = allow * smoothstep(0.30, 0.72, p + (i.color.a - 0.5) * 0.35);
            }
            g.crack = 0;
            if (close > 0.01 && _Cracks > 0.01 && side > 0.0)
            {
                float3 q = at * 0.42 - g.v * 0.1; float warp = GNoise(q * 1.7), wide = 0.0012 * g.far;
                float where = smoothstep(0.52, 0.72, GNoise(at * 0.13 + 31.0));
                float a = abs(GNoise(q + warp * 0.8) - 0.5), b = abs(GNoise(q.yzx * 2.3 + 7.0 + warp) - 0.5);
                g.crack = (saturate(1.0 - a / (0.007 + wide)) + 0.5 * saturate(1.0 - b / (0.005 + wide * 1.6))) * where * close * _Cracks;
            }

            // what it mirrors: the sky, the sun, lamps
            float3 amb = _BwmGlassOn > 0.5 ? _BwmGlassAmb.rgb : max(SampleSH(float3(0, 1, 0)), 0.0);
            Light sun = BwmSun(at);
            float3 r = reflect(-g.v, g.w);
            float3 sky = _BwmSkyCubeOn > 0.5 ? SAMPLE_TEXTURECUBE_LOD(_BwmSkyCube, sampler_BwmSkyCube, float3(r.x, max(r.y, 0.015), r.z), 0.0).rgb : amb;
            sky *= lerp(0.4, 1.0, saturate(r.y * 3.0 + 0.7));
            float s = saturate(dot(g.w, normalize(g.v + sun.direction)));
            float3 spark = sun.color * sun.shadowAttenuation * (pow(s, 1800.0) * 9.0 + pow(s, 160.0) * 0.12) * (0.2 + g.mirror) * (side > 0.0 ? 1.0 : 0.06);      // (a flat far facet takes the whole sun at once: cream triangles in the floor)
            float3 lamps = BwmLampLight(at, g.w, 0.5) + BwmGlowLight(at, g.w, 0.5), shine = 0;
            #if defined(_ADDITIONAL_LIGHTS)
            {
                InputData inputData = (InputData)0; inputData.positionWS = at; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    if (!BwmIsLampLight(lightIndex) && !BwmIsGlowLight(lightIndex))
                    {
                        Light lamp = GetAdditionalLight(lightIndex, at, half4(1, 1, 1, 1)); float3 k = lamp.color * lamp.distanceAttenuation;
                        lamps += k * saturate(dot(g.w, lamp.direction) * 0.5 + 0.5); shine += k * pow(saturate(dot(g.w, normalize(g.v + lamp.direction))), 240.0);
                    }
                LIGHT_LOOP_END
            }
            #endif
            float day = saturate(dot(amb, float3(0.3, 0.5, 0.2)) / 0.3);
            g.glint = sky * g.mirror + spark + shine * 0.8 + float3(0.25, 0.75, 1.0) * (_Light * (1.0 - day) * pow(1.0 - facing, 2.5));
            // the light on what is white in it
            g.white = float3(0.86, 0.95, 1.08) * (amb * 1.35 + sun.color * (saturate(dot(g.n, sun.direction)) * 0.6 + 0.12) * lerp(0.3, 1.0, sun.shadowAttenuation) + lamps * 0.8 + float3(0.01, 0.03, 0.04) * _Light);
            return g;
        }

        float2 Where(float3 p, out float depth)
        {
            float4 c = mul(UNITY_MATRIX_VP, float4(p, 1.0)); depth = c.w;
            return c.xy / max(c.w, 1e-3) * float2(0.5, -0.5) + 0.5;
        }
        ENDHLSL

        Pass
        {
            Name "Plain"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One SrcAlpha
            ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 Frag(Varyings i) : SV_Target
            {
                Glass g = Look(i, 1.0);
                float cover = saturate(g.frost + g.crack * 0.6);
                return half4(g.glint * (1.0 - cover) + g.white * cover, (1.0 - g.mirror) * (1.0 - cover) * dot(g.tint, 0.3333));
            }
            ENDHLSL
        }

        Pass
        {
            Name "Back"
            Tags { "LightMode" = "BwmGlassBack" }
            Blend One One
            ZWrite Off Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 Frag(Varyings i) : SV_Target { Glass g = Look(i, -1.0); return half4(g.glint * 0.45, 0); }
            ENDHLSL
        }

        Pass
        {
            Name "Front"
            Tags { "LightMode" = "BwmGlassFront" }
            Blend Off
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            // the picture behind, along a ray that leaves the surface at p towards d; never of something nearer than the glass
            float3 Behind(float3 p, float3 d, float2 straight, float mine, float lod)
            {
                float far; float2 uv = Where(p + d * _Thick, far);
                float2 in_ = saturate(min(uv, 1.0 - uv) * 24.0); uv = lerp(straight, uv, in_.x * in_.y);      // (off the picture's edge there is nothing to bend)
                float raw = SAMPLE_TEXTURE2D_LOD(_BwmSceneDepth, sampler_PointClamp, uv, 0).r;
                if (LinearEyeDepth(raw, _ZBufferParams) < mine - 0.02) uv = straight;
                return SAMPLE_TEXTURE2D_LOD(_BwmScene, sampler_LinearClamp, uv, lod).rgb;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                Glass g = Look(i, 1.0);
                float2 straight = i.positionCS.xy * _BwmSceneSize.zw; float mine = i.positionCS.w, lod = saturate(g.frost * 2.2) * 5.0;
                float3 scene;
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float eta = 1.0 / (1.31 + (k - 1) * _Spread);
                    float3 d = refract(-g.v, g.w, eta), d0 = refract(-g.v, g.n, 1.0 / 1.31);
                    scene[k] = Behind(i.positionWS, lerp(-g.v + d - d0, d, _Prism), straight, mine, lod)[k];
                }
                float cover = saturate(g.frost + g.crack * 0.6);
                return half4((scene * g.tint * (1.0 - g.mirror) + g.glint) * (1.0 - cover) + g.white * cover, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Ghost"
            Tags { "LightMode" = "BwmGlassGhost" }
            Blend One One
            ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 Frag(Varyings i) : SV_Target { Glass g = Look(i, 1.0); return half4(g.glint * 0.4 + g.white * g.frost * 0.4, 0); }
            ENDHLSL
        }
    }
}
