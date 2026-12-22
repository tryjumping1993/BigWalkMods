// Painted and printed things (the pizzeria: its signs, logo, paintings, chalkboards, brick, planks, steel): the mesh's
// vertex colour times a picture (_MainTex, by the mesh's texture coordinates; faces with none sample its white
// corner), its relief from a normal map in the same layout (_NormalMap; the mesh needs tangents) and its shine from
// the picture's alpha (0 matte .. 1 glossy). Outdoors (_Indoor 0) it is lit by the sun as BWM/Snowy is, without the
// snow; indoors (_Indoor 1) by a warm room light from above and in front (_RoomDir, in the object's space) that does
// not depend on the sun, so a room under a roof is not left in the sky's blue shade. Lamps add to both. With
// _AlphaMode 1 the picture's alpha (times _Tint's and the vertex colour's) is its opacity instead, its shine _Gloss:
// glass and the logo's window vinyl, drawn in the transparent queue with _SrcBlend 1, _DstBlend 10, _ZWrite 0. Made for
// this edition.
//
// Since 2026-12-21 (the final review of the edition's shaders):
//  - The rooms' lamps come as globals (BwmRooms.hlsl, Winter Walk's RoomLights): every lamp within reach lights the room
//    and throws its own highlight, not four to a mesh (La Carreta's hall has over twenty and is drawn as two meshes; most
//    lit nothing, and the highlights came from a direction no lamp hangs in). Where they count, the flat room light is only
//    the fill (cut to a share of itself: _BwmRoomTune.y) and the old made-up highlight is left out; where they do not
//    (far off, no Winter Walk, RoomLights.NoGlobals, or _Lamps 0) everything is as it was. _Lamps is 0 unless a material
//    asks (the restaurants' do): a painted board in another room keeps its flat light and its four real lights.
//  - It takes the island's lamps and the fireworks outdoors (BwmLamps.hlsl was not included: a painted sign beside a
//    lantern stayed dark while its wooden frame was lit).
//  - Highlights are normalised (a glossy thing's was a dim pin-prick: its peak did not rise as it tightened), widened where
//    the relief turns within a pixel, stronger at shallow angles, and held (_BwmRoomTune.z: the user found players washed
//    out by bloom once).
//  - Glass (_AlphaMode 1) is premultiplied: its highlights and, seen from outside, the sky it mirrors are no longer thinned
//    by the pane's own faintness (a window was a grey film that mirrored nothing). Blend One OneMinusSrcAlpha.
Shader "BWM/Picture"
{
    Properties
    {
        _MainTex ("Picture (alpha: gloss)", 2D) = "white" {}
        [Normal] _NormalMap ("Relief (normal map)", 2D) = "bump" {}
        _NormalStrength ("Relief strength", Range(0, 2)) = 1
        _RoomDir ("Room light from (object space)", Vector) = (0.25, 1, 0.45, 0)
        _Shine ("Highlights", Range(0, 2)) = 0.8
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _ShadeColor ("Shade", Color) = (0.50, 0.60, 0.85, 1)
        _Indoor ("Indoors (lit by the room, not the sun)", Range(0, 1)) = 0
        _RoomColor ("Room light", Color) = (1.0, 0.86, 0.68, 1)
        _RoomLevel ("Room light level", Range(0, 2)) = 0.95
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _AlphaMode ("Alpha is opacity (glass)", Range(0, 1)) = 0
        _Gloss ("Gloss when alpha is opacity", Range(0, 1)) = 0.9
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Blend from", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Blend to", Float) = 0
        _ZWrite ("Write depth", Float) = 1
        _Lamps ("Takes the rooms' lamps as globals (the restaurants; 0: four real lights a mesh and the flat room light whole)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float _NormalStrength;
            float4 _RoomDir;
            float _Shine;
            half4 _Tint;
            half4 _ShadeColor;
            float _Indoor;
            half4 _RoomColor;
            float _RoomLevel;
            float _AlphaMode;
            float _Gloss;
            float _Lamps;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader
            Cull [_Cull]
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "BwmSunShadowKeywords.hlsl"      // the sun's shadow, the same at every quality setting (BwmSunShadow.hlsl)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            #include "BwmRooms.hlsl"
            float _BwmSkyCubeOn;
            TEXTURECUBE(_BwmSkyCube); SAMPLER(sampler_BwmSkyCube);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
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
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                float3 n = dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0);      // (a zero-length normal: NaN, which the bloom spreads)
                if (!frontFace) n = -n;
                // the relief: the normal map turned into world space along the face's tangent frame
                float3 tp = i.tangentWS.xyz - n * dot(i.tangentWS.xyz, n);
                if (dot(tp, tp) > 1e-8)      // no tangent, or one along the normal: leave the face flat
                {
                    float3 t = normalize(tp);
                    float3 bt = cross(n, t) * (i.tangentWS.w >= 0.0 ? 1.0 : -1.0);
                    float3 rel = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv), _NormalStrength);
                    n = normalize(t * rel.x + bt * rel.y + n * rel.z);
                }
                half4 picture = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float3 albedo = i.color.rgb * _Tint.rgb * picture.rgb;
                float gloss = lerp(picture.a, _Gloss, _AlphaMode);
                float alpha = lerp(1.0, picture.a * _Tint.a * i.color.a, _AlphaMode);
                float3 toEye = GetWorldSpaceViewDir(i.positionWS);
                float far = length(toEye);
                float3 v = toEye / max(far, 1e-4);
                // tighter highlights on glossier things; wider where the relief turns within a pixel (glazed tile under twenty lamps
                // would otherwise sparkle as one walks). 'norm' is the highlight's own factor, so a tight one is bright, held at 24
                float power = exp2(2.0 + gloss * 9.0);
                float3 nx = ddx(n), ny = ddy(n);
                power = 1.0 / (1.0 / power + 0.25 * (dot(nx, nx) + dot(ny, ny)));
                float norm = min((power + 8.0) * 0.0398, 24.0);
                float shine = _Shine * gloss * gloss;
                float fres = 0.04 + 0.96 * pow(1.0 - saturate(dot(n, v)), 5.0);
                float lampTune = _BwmRoomTune.x > 0.0 ? _BwmRoomTune.x : 1.0, fillShare = _BwmRoomTune.y > 0.0 ? _BwmRoomTune.y : 0.65;
                float shineCap = _BwmRoomTune.z > 0.0 ? _BwmRoomTune.z : 1.2, mirrorTune = _BwmRoomTune.w > 0.0 ? _BwmRoomTune.w : 1.0;
                float lampsOn = BwmRoomLampsOn(far) * _Lamps;      // how far the rooms' lamps count here (0: lit as before)
                float3 hi = float3(0.0, 0.0, 0.0);                 // every highlight, gathered: held below, and kept whole on glass

                Light sun = BwmSun(i.positionWS);
                float lit = saturate(dot(n, sun.direction) * 0.65 + 0.35) * sun.shadowAttenuation;
                float3 ambient = SampleSH(n);
                // (the little light that is always there fades with the sky's own: the game's nights are black, see BwmDaylight in BwmSnowCommon.hlsl)
                float daylight = saturate(dot(max(SampleSH(float3(0.0, 1.0, 0.0)), 0.0), float3(0.3, 0.5, 0.2)) / 0.3);
                float3 outdoors = albedo * _ShadeColor.rgb * (ambient * 1.1 + 0.16 * daylight) + albedo * sun.color * lit;      // sunlight adds to the sky's light
                hi += sun.color * (pow(saturate(dot(n, normalize(sun.direction + v + 1e-5))), power) * norm * sun.shadowAttenuation * (1.0 - _Indoor));
                // the room: a warm light from above and in front, and a little from everywhere. Where the room's lamps count it is
                // only the fill, and the highlight from that made-up direction is left out: the lamps throw the real ones
                float3 room = normalize(TransformObjectToWorldDir(_RoomDir.xyz));
                float3 indoors = albedo * _RoomColor.rgb * (_RoomLevel * lerp(1.0, fillShare, lampsOn)) * (0.5 + 0.38 * saturate(dot(n, room)) + 0.12 * saturate(n.y * 0.5 + 0.5));
                indoors += _RoomColor.rgb * _RoomLevel * shine * 0.7 * pow(saturate(dot(n, normalize(room + v))), power) * (1.0 - lampsOn);
                float3 color = lerp(outdoors, indoors, _Indoor);
                // the rooms' lamps, every one within reach (BwmRooms.hlsl)
                if (_Lamps > 0.5 && _BwmRoomCount > 0.5)
                {
                    float3 lampLight, lampShine;
                    BwmRoomLight(i.positionWS, n, v, 0.35, power, norm, _Indoor, lampLight, lampShine);
                    color += albedo * lampLight * lampTune;
                    hi += lampShine * lampTune;
                }
                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        // (the light strings and the island's lamps come from their globals, below; the rooms' lamps from theirs, above)
                        if (!BwmIsGlowLight(lightIndex) && !BwmIsLampLight(lightIndex) && !(_Lamps > 0.5 && BwmIsRoomLight(lightIndex)))
                        {
                            Light lamp = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                            float lampReach = lamp.distanceAttenuation * lamp.shadowAttenuation;
                            color += albedo * lamp.color * (lampReach * saturate(dot(n, lamp.direction) * 0.65 + 0.35));
                            hi += lamp.color * (lampReach * pow(saturate(dot(n, normalize(lamp.direction + v + 1e-5))), power) * norm);
                        }
                    LIGHT_LOOP_END
                }
                #endif
                // the Christmas lights, the island's lamps and the fireworks light what is outdoors (a room has its own lamps, and no
                // light of ours has a shadow)
                color += albedo * (BwmGlowLight(i.positionWS, n, 0.35) + BwmLampLight(i.positionWS, n, 0.35)) * (1.0 - _Indoor);
                // (held, the bloom takes whatever is over 1; and by the material's own _Shine: a painted board is glossy but asks for little,
                // and flat, so the whole of it mirrors the sun at once as one walks past)
                hi = min(hi * (shine * (0.6 + 2.0 * fres)), shineCap * saturate(_Shine));
                if (_AlphaMode > 0.5)
                {
                    // glass: what shows of the pane itself is thin; what it mirrors is not thinned by that. The sky only seen from
                    // outside (from in the room the pane mirrors the room), and a decal only where its picture is
                    float3 r = reflect(-v, n);
                    float3 sky = _BwmSkyCubeOn > 0.5 ? SAMPLE_TEXTURECUBE_LOD(_BwmSkyCube, sampler_BwmSkyCube, float3(r.x, max(r.y, 0.03), r.z), 1.5).rgb : SampleSH(r);
                    sky *= lerp(0.3, 1.0, saturate(r.y * 3.0 + 0.5));      // below the horizon: the terrace, darker
                    float covered = saturate(alpha * 8.0);
                    float mirror = fres * _Gloss * mirrorTune * covered * (1.0 - saturate(_BwmRoomReach.z));
                    float3 pre = MixFog(color, i.fogFactor) * alpha + MixFogColor(sky * mirror + hi * covered, float3(0.0, 0.0, 0.0), i.fogFactor);
                    return half4(pre, saturate(alpha + mirror));
                }
                return half4(MixFog(color + hi, i.fogFactor), alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull [_Cull]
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
        // The game renders deferred and URP copies depth before our forward passes draw: this pass puts the
        // surface into the depth buffer during the GBuffer pass, so the fog and other depth effects do not see through it

        Pass
        {
            Name "GBufferDepth"
            Cull [_Cull]
            Tags { "LightMode" = "UniversalGBuffer" "UniversalMaterialType" = "Unlit" }      // depth, normal and a plain albedo: BwmGBuffer.hlsl
            ZWrite On
            ColorMask 0 3
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BwmGBuffer.hlsl"
            BwmGBufferVaryings Vert(BwmGBufferAttributes v) { return BwmGBufferVert(v); }
            BwmGBufferOut Frag(BwmGBufferVaryings i, bool front : SV_IsFrontFace) { return BwmGBuffer(i.normalWS, front, half3(0.36, 0.33, 0.3)); }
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
