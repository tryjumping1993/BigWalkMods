// The inside of Prop Hunt's warehouse (PropHuntPuzzle.cs): realistic surfaces, and the room's own light baked into a
// volume. Made for this edition.
//
// Surfaces: one layer of a texture array a vertex (its second UV's x), sampled at the first UV (in repeats of the layer:
// the build divides metres by the layer's size), times the vertex colour (the tint). The array's alpha is glossiness,
// and a second array holds the layers' normal maps (plain linear RGB, OpenGL style). Both come from tools/warehouse_art.py.
//
// Light: the build bakes every lamp of the warehouse into two 3D textures over the building (PropHuntPuzzle.BakeLight),
// with shadows cast by its solid parts, a soft fill where light would bounce, and how much daylight reaches each place
// through the roof lights, the wall's light band and the doorway. A pixel looks them up at its WORLD position (a little off
// the surface, so the light of the far side of a deck or a wall does not leak through), so anything drawn with this
// material is lit the same wherever it stands: a hider's disguise (a loose copy of a kind) and the real things beside it
// match. The warehouse's real lamps (RoomLights, "baked" in their names) leave our layer out of their culling mask and
// light only the game's own things (players); a torch or the monster's fire still lights these surfaces as a real light.
//
// Since 2026-12-21 (the final review of the edition's shaders):
//  - Contact shade: a third volume (_LightC) holds how open each place is (rays of 2 m all round it, in the bake), and the
//    soft, bounced share of the light is darkened where things stand close: under racks and pallets, in corners, where a
//    box meets the floor. Never the faint light that is everywhere (_Floor0: "a hider there is hard to see, not invisible").
//  - The lamps' volume is in half floats: in 8 bits the dark corners, which the game's auto-exposure lifts, were stepped.
//    (Still square-rooted over _LightMax, so this shader reads it as before.)
//  - Highlights are stronger at shallow angles and a little weaker square on (a polished floor's glare), _Glance.
// Both new looks have live strengths from Winter Walk (_BwmHuntLook: PropHunt.ContactShade, FloorGlance).
Shader "BWM/Warehouse"
{
    Properties
    {
        _Albedo ("Layers (alpha: gloss)", 2DArray) = "white" {}
        _Normals ("Layers' normal maps (linear RGB)", 2DArray) = "bump" {}
        _LightA ("Baked light (rgb: lamps, sqrt; a: daylight)", 3D) = "black" {}
        _LightB ("Baked light's way (rgb: direction; a: how much from it)", 3D) = "grey" {}
        _LightC ("How open each place is (r; 1: nothing near)", 3D) = "white" {}
        _Contact ("Contact shade on the soft light", Range(0, 1)) = 1
        _Floor0 ("The faint light everywhere, which is never shaded", Float) = 0.025
        _Glance ("Highlights by the angle of view", Range(0, 1)) = 1
        _NormalStrength ("Relief strength", Range(0, 2)) = 1
        _Shine ("Highlights", Range(0, 3)) = 1
        _LightMax ("Light's range (as encoded)", Float) = 4
        _SkyMax ("Daylight's range (as encoded)", Float) = 4
        _VolOrigin ("Volume: the root's world position", Vector) = (0, 0, 0, 0)
        _VolAxisX ("Volume: the root's +x in the world", Vector) = (1, 0, 0, 0)
        _VolAxisZ ("Volume: the root's +z in the world", Vector) = (0, 0, 1, 0)
        _VolMin ("Volume: its low corner (root space)", Vector) = (0, 0, 0, 0)
        _VolSize ("Volume: its size (root space)", Vector) = (1, 1, 1, 0)
        _Bias ("Look-up's distance off the surface (m)", Float) = 0.3
        _SkyColor ("Daylight's colour", Color) = (0.85, 0.92, 1.0, 1)
        _SkyLevel ("Daylight's strength", Float) = 1.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #pragma require 2darray
        TEXTURE2D_ARRAY(_Albedo); SAMPLER(sampler_Albedo);
        TEXTURE2D_ARRAY(_Normals); SAMPLER(sampler_Normals);
        TEXTURE3D(_LightA); SAMPLER(sampler_LightA);
        TEXTURE3D(_LightB); SAMPLER(sampler_LightB);
        TEXTURE3D(_LightC); SAMPLER(sampler_LightC);
        CBUFFER_START(UnityPerMaterial)
            float _NormalStrength;
            float _Shine;
            float _LightMax;
            float _SkyMax;
            float4 _VolOrigin;
            float4 _VolAxisX;
            float4 _VolAxisZ;
            float4 _VolMin;
            float4 _VolSize;
            float _Bias;
            half4 _SkyColor;
            float _SkyLevel;
            float _Contact;
            float _Floor0;
            float _Glance;
        CBUFFER_END
        // live tuning from Winter Walk (PropHunt.cs): 0 means "as built"
        float _BwmHuntGain, _BwmHuntFill, _BwmHuntSky;
        float4 _BwmHuntLook;      // x the contact shade, y the highlights' change with the angle of view: each times the material's, 0 reads as 1
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmGlow.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float2 layer : TEXCOORD1; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 uv : TEXCOORD2;      // xy: the layer's place; z: the layer
                float fogFactor : TEXCOORD3;
                float4 tangentWS : TEXCOORD4;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                o.uv = float3(v.uv, floor(v.layer.x + 0.5));
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                o.color = v.color;
                return o;
            }

            // the baked light at a world position
            void Baked(float3 positionWS, out float3 lamps, out float3 way, out float from, out float sky, out float open)
            {
                float3 d = positionWS - _VolOrigin.xyz;
                float3 local = float3(dot(d.xz, _VolAxisX.xz), d.y, dot(d.xz, _VolAxisZ.xz));
                float3 uvw = (local - _VolMin.xyz) / _VolSize.xyz;
                half4 a = SAMPLE_TEXTURE3D_LOD(_LightA, sampler_LightA, uvw, 0);
                half4 b = SAMPLE_TEXTURE3D_LOD(_LightB, sampler_LightB, uvw, 0);
                open = SAMPLE_TEXTURE3D_LOD(_LightC, sampler_LightC, uvw, 0).r;
                lamps = a.rgb * a.rgb * _LightMax;
                sky = a.a * a.a * _SkyMax;
                float3 w = b.rgb * 2.0 - 1.0;      // in root space
                way = normalize(w.x * float3(_VolAxisX.x, 0, _VolAxisX.z) + float3(0, w.y, 0) + w.z * float3(_VolAxisZ.x, 0, _VolAxisZ.z) + 1e-5);
                from = b.a;
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                float3 geo = dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0);      // (a zero-length normal: NaN, which the bloom spreads)
                if (!frontFace) geo = -geo;
                float3 n = geo;
                float3 tp = i.tangentWS.xyz - n * dot(i.tangentWS.xyz, n);
                if (dot(tp, tp) > 1e-8)
                {
                    float3 t = normalize(tp);
                    float3 bt = cross(n, t) * (i.tangentWS.w >= 0.0 ? 1.0 : -1.0);
                    float3 rel = SAMPLE_TEXTURE2D_ARRAY(_Normals, sampler_Normals, i.uv.xy, i.uv.z).rgb * 2.0 - 1.0;
                    rel.xy *= _NormalStrength;
                    rel = normalize(float3(rel.xy, max(rel.z, 0.05)));
                    n = normalize(t * rel.x + bt * rel.y + n * rel.z);
                }
                half4 picture = SAMPLE_TEXTURE2D_ARRAY(_Albedo, sampler_Albedo, i.uv.xy, i.uv.z);
                float3 albedo = i.color.rgb * picture.rgb;
                float gloss = picture.a;
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));

                float3 lamps, way; float from, sky, open;
                Baked(i.positionWS + geo * _Bias, lamps, way, from, sky, open);
                float gain = _BwmHuntGain > 0.0 ? _BwmHuntGain : 1.0;
                float fill = _BwmHuntFill > 0.0 ? _BwmHuntFill : 1.0;
                float contactTune = _BwmHuntLook.x > 0.0 ? _BwmHuntLook.x : 1.0, glanceTune = _BwmHuntLook.y > 0.0 ? _BwmHuntLook.y : 1.0;
                // diffuse: the part from one way lights a surface as a lamp would; the rest (the fill) evenly, less of it where
                // things stand close (but never less than the faint light that is everywhere)
                float facing = saturate(dot(n, way));
                float wrapped = saturate(dot(n, way) * 0.5 + 0.5);
                float evenly = lerp(0.55, wrapped, 0.5) * fill;
                float3 soft = lamps * ((1.0 - from) * evenly);
                float3 least = min(soft, float3(_Floor0, _Floor0, _Floor0 * 1.08) * evenly);
                float contact = lerp(1.0, lerp(0.45, 1.0, saturate(open)), saturate(_Contact * contactTune));
                float3 diffuse = (lamps * (from * facing) + least + (soft - least) * contact) * gain;
                lamps *= gain;
                // highlights from the main way: tighter on glossier things, stronger at a shallow angle (a polished floor's glare)
                float power = exp2(2.0 + gloss * 9.0);
                float fres = 0.04 + 0.96 * pow(1.0 - saturate(dot(n, v)), 5.0);
                float spec = _Shine * gloss * gloss * from * pow(saturate(dot(n, normalize(way + v))), power) * (power + 8.0) / 32.0;
                spec *= lerp(1.0, 0.6 + 2.0 * fres, saturate(_Glance * glanceTune));
                float3 color = albedo * diffuse + lamps * spec * 0.25;
                // daylight through the roof lights, the light band and the doorway (the sky's own light, so none at night)
                float daylight = saturate(dot(max(SampleSH(float3(0.0, 1.0, 0.0)), 0.0), float3(0.3, 0.5, 0.2)) / 0.3);
                float skyGain = _BwmHuntSky > 0.0 ? _BwmHuntSky : 1.0;
                color += albedo * _SkyColor.rgb * (sky * daylight * _SkyLevel * skyGain * (0.6 + 0.4 * saturate(n.y * 0.5 + 0.5)));
                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        if (!BwmIsGlowLight(lightIndex))      // (the light strings' real lights are for the game's own surfaces)
                        {
                            Light lamp = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                            float reach = lamp.distanceAttenuation * lamp.shadowAttenuation;
                            color += albedo * lamp.color * (reach * saturate(dot(n, lamp.direction)));
                            color += lamp.color * reach * _Shine * gloss * gloss * pow(saturate(dot(n, normalize(lamp.direction + v))), power) * 0.25;
                        }
                    LIGHT_LOOP_END
                }
                #endif
                color = MixFog(color, i.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 Vert(Attributes v) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirection = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirection = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        // The game renders deferred and URP copies depth before our forward passes draw: this pass puts the surface into
        // the depth buffer (and its normal into the GBuffer) during the GBuffer pass: BwmGBuffer.hlsl
        Pass
        {
            Name "GBufferDepth"
            Tags { "LightMode" = "UniversalGBuffer" "UniversalMaterialType" = "Unlit" }
            ZWrite On
            ColorMask 0 3
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BwmGBuffer.hlsl"
            BwmGBufferVaryings Vert(BwmGBufferAttributes v) { return BwmGBufferVert(v); }
            BwmGBufferOut Frag(BwmGBufferVaryings i, bool front : SV_IsFrontFace) { return BwmGBuffer(i.normalWS, front, half3(0.36, 0.34, 0.31)); }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
