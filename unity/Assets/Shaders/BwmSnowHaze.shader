// A storm's haze (Winter Walk's SnowFall, 2026-12-21; the review of the snow in the air: "what a player sees of a blizzard
// is the game's own distance fog four times thicker, a dimmer sun, and the 12 m bubble of flakes going faster").
//
// The snow too fine and too many to draw flake by flake, as one triangle over the whole view, drawn before every other
// transparent thing (fires, lights, thrown snow and the flakes go over it). The eye's ray is taken through four slabs of
// air (to 20, 42, 82 and 150 m), each as far as the scene's depth lets it, and each hides what is behind it by how thick
// the snow is there: BwmGust at the slab's middle, the same field the wind's gusts and the flakes' thickness go by, so a
// storm's air is thick and thin in fronts 40 to 90 m apart that come down the wind and arrive as gusts. Its colour is the
// sky's own low down in that direction (BwmFogBox's rule: fog of a colour of its own "read as an object"), with no floor
// of its own: at night it only hides, as snow in the dark does (a constant grey there would be the one lit thing in view).
// Winter Walk switches it on only while it would show (a blizzard), never on the game's lowest settings.
Shader "BWM/SnowHaze"
{
    Properties
    {
        _Tint ("Tint on the sky's colour", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Haze"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "BwmFlakes.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            float4 _HazeLook;                       // y: how thick the fine snow is (1/m), z: how much of it shows (0..1), w: the blizzard (0..1)
            float _BwmSkyCubeOn;                    // Winter Walk hands over the game's live sky cubemap (Plugin.SkyCube)
            TEXTURECUBE(_BwmSkyCube); SAMPLER(sampler_BwmSkyCube);

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 ray : TEXCOORD0; float3 sky : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                // (the mesh is one triangle, (-1, -1) (3, -1) (-1, 3): it is the screen)
                o.positionCS = float4(v.positionOS.xy, UNITY_NEAR_CLIP_VALUE, 1.0);
                float4 away = mul(UNITY_MATRIX_I_VP, float4(v.positionOS.xy, 0.5, 1.0));      // (any depth: only the direction is wanted)
                o.ray = away.xyz / away.w - _WorldSpaceCameraPos;
                o.sky = max(SampleSH(float3(0.0, 1.0, 0.0)), 0.0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.ray);
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                // how far along the ray the scene is (the depth buffer's eye depth, turned into a distance)
                float scene = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) / max(dot(dir, -UNITY_MATRIX_V[2].xyz), 0.05);
                float storm = _HazeLook.w;
                float3 low = normalize(float3(dir.x, saturate(dir.y) * 0.5 + 0.03, dir.z));
                float3 skyLow = SAMPLE_TEXTURECUBE_LOD(_BwmSkyCube, sampler_BwmSkyCube, low, 4).rgb;
                float3 mist = (_BwmSkyCubeOn > 0.5 ? skyLow : i.sky) * _Tint.rgb;

                static const float slabFrom[4] = { 9.0, 20.0, 42.0, 82.0 };
                static const float slabTo[4] = { 20.0, 42.0, 82.0, 150.0 };
                static const float slabMid[4] = { 14.0, 30.0, 60.0, 110.0 };
                float through = 1.0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float span = clamp(scene, slabFrom[k], slabTo[k]) - slabFrom[k];      // how much of this slab lies before the scene
                    float thick = storm > 0.03 ? BwmGust(_WorldSpaceCameraPos.xz + dir.xz * slabMid[k], _BwmAirCarried.xz, 0.85 * storm) : 1.0;
                    through *= exp(-_HazeLook.y * span * thick);
                }
                float hidden = (1.0 - through) * saturate(_HazeLook.z);
                return half4(mist * hidden, hidden);
            }
            ENDHLSL
        }
    }
}
