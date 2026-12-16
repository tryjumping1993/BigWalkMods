// Glowing crystal, for the Crystal Cavern. Made for this edition.
// A crystal gives its own light: nothing from the sun or the sky reaches the cavern, so this takes no scene light. The
// vertex colour is the crystal's colour and brightness (a dark colour is a crystal that has been shot out). Each flat
// face is shaded by the way it faces, so the facets read, the edges turned away from the eye glow brighter (a rim),
// and a slow wave of brightness passes through the cavern.
Shader "BWM/Crystal"
{
    Properties
    {
        _Glow ("Brightness", Range(0, 8)) = 1.6
        _Core ("Face light", Range(0, 2)) = 0.8
        _Rim ("Rim light", Range(0, 4)) = 1.3
        _Pulse ("Pulse depth", Range(0, 1)) = 0.14
        _Speed ("Pulse speed", Range(0, 6)) = 0.9
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Glow;
            float _Core;
            float _Rim;
            float _Pulse;
            float _Speed;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Crystal"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float facing = saturate(dot(n, v));
                float rim = pow(1.0 - facing, 2.2);
                // the facets: lit as if by a lamp high to one side, so neighbouring faces differ
                float facet = 0.55 + 0.45 * dot(n, normalize(float3(0.35, 0.8, 0.45)));
                float wave = 1.0 + _Pulse * sin(_Time.y * _Speed + i.positionWS.x * 0.21 + i.positionWS.z * 0.17 + i.positionWS.y * 0.33);
                float3 colour = i.color.rgb * (_Core * facet + _Rim * rim) * wave * _Glow;
                // a hot core where a face looks straight at the eye
                colour += i.color.rgb * i.color.rgb * pow(facing, 6.0) * 0.35 * _Glow;
                return half4(colour, 1);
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
            BwmGBufferVaryings Vert(BwmGBufferAttributes v) { return BwmGBufferVert(v); }
            BwmGBufferOut Frag(BwmGBufferVaryings i, bool front : SV_IsFrontFace) { return BwmGBuffer(i.normalWS, front, half3(0.5, 0.5, 0.5)); }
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
            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
}
