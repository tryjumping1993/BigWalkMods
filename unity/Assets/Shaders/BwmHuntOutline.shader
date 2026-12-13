// Prop hunt's camper outline (winterwalk/PropHunt.cs; the user, 2026-12-12: "If hiders sit for more than 120s, there
// should be a faint outline around them until they move 10m or more"; seen by everyone, through walls). Winter Walk draws
// a copy of the hider's disguise grown a little about its middle in this material: only its back faces (Cull Front), over
// everything (ZTest Always), added to what is behind them, brightest where the surface turns away from the eye. So what
// shows is a thin glowing edge round the thing, and a faint haze over it, through racks and walls alike.
Shader "BWM/HuntOutline"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.8, 0.4, 1)
        _Rim ("Edge strength", Range(0, 4)) = 0.75
        _Haze ("Haze over the thing", Range(0, 1)) = 0.035
        _Pulse ("Pulse", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+50" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Rim, _Haze, _Pulse;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = _WorldSpaceCameraPos - p;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS), v = normalize(i.viewWS);
                // (a back face seen square on is the far side of the thing: haze; one seen edge on is its outline)
                float edge = pow(saturate(1.0 - abs(dot(n, v))), 2.5);
                float pulse = 1.0 - _Pulse + _Pulse * (0.5 + 0.5 * sin(_Time.y * 2.2));
                return half4(_Color.rgb * (edge * _Rim + _Haze) * pulse, 1);
            }
            ENDHLSL
        }
    }
}
