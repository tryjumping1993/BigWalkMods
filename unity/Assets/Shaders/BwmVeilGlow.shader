// The soft red and green glow of the Winter Isle's lights, seen through its fog from afar: big round blooms of
// light that face the camera, added over whatever lies behind. Made for this edition. They fade away as the camera
// comes near (the lights themselves take over), and breathe slowly. Each vertex holds its bloom's centre; the
// corner is in uv (-1..1) and the radius in uv2.x.
//
// 2026-12-21 (the final review of the lights: "The blooms are discs"): a bloom fades into whatever it meets (the scene's
// depth; a 51 m disc centred 26 m over the summit used to be cut by the mountain in a hard line), and it is the air's
// light: as it was on an ordinary night, up to _Storm times as strong in mist and a blizzard, when there is more in the
// air to scatter it (_BwmHaze, Winter Walk's). The red and green are the user's own design and stay.
Shader "BWM/VeilGlow"
{
    Properties
    {
        _Strength ("Strength", Range(0, 2)) = 0.2
        _FarFrom ("Begins to show from (m)", Float) = 160
        _FarFull ("Full strength from (m)", Float) = 520
        _Soft ("Fades into what it meets over (m)", Float) = 25
        _Storm ("Times as strong in a blizzard's air", Range(1, 4)) = 1.8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+1" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Strength, _FarFrom, _FarFull, _Soft, _Storm;
            CBUFFER_END
            float _BwmNight;      // 0 day .. 1 night (Winter Walk): the blooms are the island's lights, so only after dusk
            #include "BwmBulb.hlsl"

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 fade : TEXCOORD1; float4 screen : TEXCOORD2; };      // fade: x its strength, y its depth from the eye (m)

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 centreWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 centreVS = TransformWorldToView(centreWS);
                centreVS.xy += v.uv * v.uv2.x;      // the corner, facing the camera
                o.positionCS = TransformWViewToHClip(centreVS);
                o.screen = ComputeScreenPos(o.positionCS);
                o.color = v.color;
                o.uv = v.uv;
                float dist = distance(centreWS, _WorldSpaceCameraPos);
                float breathe = 0.82 + 0.18 * sin(_Time.y * 0.5 + v.uv2.y);
                // (an ordinary night's air is about a sixth of the way to a blizzard's: as strong as before up to a third)
                float air = lerp(1.0, max(_Storm, 1.0), saturate((BwmHaze() - 0.35) / 0.65));
                o.fade = float2(smoothstep(_FarFrom, _FarFull, dist) * breathe * air, -centreVS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float scene = LinearEyeDepth(SampleSceneDepth(i.screen.xy / max(i.screen.w, 1e-5)), _ZBufferParams);
                float soft = saturate((scene - i.fade.y) / max(_Soft, 0.1));
                float r = saturate(length(i.uv));
                float bloom = pow(1.0 - r, 2.2);
                // (drawn before the fog box, which covers them from far off; by day they are not lit at all: they hung in
                // the daytime fog as coloured blobs, 2026-11-22)
                return half4(i.color.rgb * (bloom * i.fade.x * soft * _Strength * _BwmNight), 1);
            }
            ENDHLSL
        }
    }
}
