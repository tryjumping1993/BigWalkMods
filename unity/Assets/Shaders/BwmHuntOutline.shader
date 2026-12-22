// Prop hunt's camper outline (winterwalk/PropHunt.cs; the user, 2026-12-12: "If hiders sit for more than 120s, there
// should be a faint outline around them until they move 10m or more"; seen by everyone, through walls). Winter Walk draws
// a copy of the hider's disguise in this material: only its back faces (Cull Front), over everything (ZTest Always), added
// to what is behind them, brightest where the surface turns away from the eye. So what shows is a thin glowing edge round
// the thing, and a faint haze over it, through racks and walls alike.
//
// Since 2026-12-21 the edge is of even width: every corner is pushed out on the screen by so many pixels (_Width) along its
// smoothed normal, which the kinds' meshes carry in their fourth texture coordinates (PropHuntPuzzle.SmoothedNormals: their
// own normals have hard edges, which would tear the shell open). Until then the copy was grown about the middle of its
// box, so the edge was as thick as the corner was far from that middle: a long thing had thick ends and almost no edge
// along its sides. A mesh without those coordinates is pushed along its own normals. Winter Walk can hold the width live
// (_BwmHuntOutline.x, PropHunt.OutlineWidth; 0: the material's).
Shader "BWM/HuntOutline"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.8, 0.4, 1)
        _Rim ("Edge strength", Range(0, 4)) = 0.75
        _Haze ("Haze over the thing", Range(0, 1)) = 0.035
        _Pulse ("Pulse", Range(0, 1)) = 0.3
        _Width ("Edge's width (pixels)", Range(0, 12)) = 3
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
                float _Rim, _Haze, _Pulse, _Width;
            CBUFFER_END
            float4 _BwmHuntOutline;      // live, from Winter Walk: x the edge's width in pixels (0: the material's)

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float3 smoothOS : TEXCOORD3; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float4 cs = TransformWorldToHClip(p);
                // out along the corner's smoothed normal as it lies on the screen, by so many pixels whatever the distance
                float3 along = TransformObjectToWorldNormal(dot(v.smoothOS, v.smoothOS) > 1e-6 ? v.smoothOS : v.normalOS);
                float2 d = mul((float3x3)UNITY_MATRIX_VP, along).xy * _ScreenParams.xy;
                d = dot(d, d) > 1e-8 ? normalize(d) : float2(0.0, 0.0);      // (a normal that points at the eye has no way on the screen)
                float width = _BwmHuntOutline.x > 0.0 ? _BwmHuntOutline.x : _Width;
                cs.xy += d * (width * 2.0 / _ScreenParams.xy) * cs.w;
                o.positionCS = cs;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = _WorldSpaceCameraPos - p;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // (a zero-length normal or view would be NaN, and this pass adds to the picture: one NaN pixel blooms into a disc)
                float3 n = dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0);
                float3 v = dot(i.viewWS, i.viewWS) > 1e-10 ? normalize(i.viewWS) : float3(0, 1, 0);
                // (a back face seen square on is the far side of the thing: haze; one seen edge on is its outline)
                float edge = pow(saturate(1.0 - abs(dot(n, v))), 2.5);
                float pulse = 1.0 - _Pulse + _Pulse * (0.5 + 0.5 * sin(_Time.y * 2.2));
                return half4(_Color.rgb * (edge * _Rim + _Haze) * pulse, 1);
            }
            ENDHLSL
        }
    }
}
