// Snow thrown up by skis, boards and boots (Winter Walk's SnowSpray): each particle is one instanced quad that Winter
// Walk simulates itself and draws with Graphics.DrawMeshInstanced. The instance's matrix is not a transform but the
// particle: its translation is the particle's place, its second column the particle's long axis in the world (the way
// it flies, as long as its streak), its first column's length the width, its third column's length the opacity. The quad
// is turned about that axis to face the camera. Lit by the sun (in the sun's shadow too: spray in a wood's shade is
// blue) and the sky, brighter against the light, as thrown snow is; soft where it meets the camera.
Shader "BWM/SnowSpray"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _NearFade ("Near fade distance", Float) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Spray"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "BwmSunShadowKeywords.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _NearFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 light : TEXCOORD1;      // rgb the light on it, a its opacity
                float viewDepth : TEXCOORD2;
                float soft : TEXCOORD3;        // 0 a hard crumb .. 1 a soft cloud
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4x4 m = GetObjectToWorldMatrix();
                float3 centre = float3(m._m03, m._m13, m._m23);
                float3 axis = float3(m._m01, m._m11, m._m21);
                float width = length(float3(m._m00, m._m10, m._m20));
                float opacity = length(float3(m._m02, m._m12, m._m22));
                float3 toEye = normalize(_WorldSpaceCameraPos - centre);
                float3 right = cross(axis, toEye);
                right = right / max(length(right), 1e-4);
                // (a streak seen end on is still as wide as it is: its long axis no shorter than its width)
                float along = length(axis);
                float3 up = along > 1e-4 ? axis / along : float3(0, 1, 0);
                float3 seen = up - toEye * dot(up, toEye);
                float seenLength = max(along * length(seen), width);
                seen = length(seen) > 1e-3 ? normalize(seen) : cross(toEye, right);
                float3 positionWS = centre + right * (v.positionOS.x * width) + seen * (v.positionOS.y * seenLength);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = v.uv;
                Light sun = BwmSun(centre);
                float3 sky = max(SampleSH(float3(0, 1, 0)), 0.0);
                float against = pow(saturate(dot(-toEye, sun.direction)), 3.0);      // looking towards the sun through it
                o.light.rgb = sky * 1.0 + sun.color * (0.75 + 0.5 * against) * sun.shadowAttenuation;
                o.light.a = opacity;
                o.viewDepth = -TransformWorldToView(positionWS).z;
                o.soft = saturate((width - 0.04) / 0.2);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.uv - 0.5) * 2.0;
                // a crumb is nearly solid to its edge; a cloud fades all the way from its middle
                float alpha = lerp(smoothstep(1.0, 0.55, r), pow(saturate(1.0 - r), 1.6), i.soft);
                alpha *= saturate((i.viewDepth - 0.12) / _NearFade);
                // Its colour is the snow's own cool white at the light's brightness, never the light's hue: lit by the warm
                // sun it was cream, and a cloud of it a tan haze, against the blue-white snow behind. A cloud is a little
                // greyer than a crumb, or it cannot be seen against the snow.
                // (As bright as the light makes it, unclamped, as the snow is: held to 1 it was dimmer than the sunlit snow,
                // and the game's tone mapping turns what is dimmer than the snow warm.)
                float bright = dot(i.light.rgb, float3(0.3, 0.5, 0.2));
                float3 tint = lerp(float3(0.92, 0.96, 1.0), float3(0.82, 0.9, 1.0), i.soft);
                return half4(_Color.rgb * tint * bright, _Color.a * i.light.a * alpha);
            }
            ENDHLSL
        }
    }
}
