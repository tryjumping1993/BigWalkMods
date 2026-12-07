// Fire, smoke and embers (Winter Walk's MonsterFire: the monster's breath, what it sets alight). Each particle is one
// instanced quad that Winter Walk simulates itself and draws with Graphics.DrawMeshInstanced, as BWM/SnowSpray's are.
// The instance's matrix is not a transform but the particle: its translation is the particle's place, its second
// column its long axis in the world (a round puff: straight up, as long as it is wide), its third column's length
// the opacity. Its first column's length is the width, and the column's direction is the heat: (heat, sqrt(1 - heat^2), 0).
// Heat 1 is white-yellow flame, 0.5 orange, 0.2 deep red, 0 smoke. Flame is added to what is behind it (it glows at
// any hour); smoke covers it, lit by the sky. One blend does both: premultiplied colour, with alpha only for the smoke.
Shader "BWM/Fire"
{
    Properties
    {
        _Bright ("Flame brightness", Float) = 2.1
        _Smoke ("Smoke colour", Color) = (0.07, 0.065, 0.06, 1)
        _NearFade ("Near fade distance", Float) = 3
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Fire"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Bright;
                half4 _Smoke;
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
                float4 look : TEXCOORD1;       // x heat, y opacity, z view depth, w a number of its own (for the flicker)
                float3 sky : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4x4 m = GetObjectToWorldMatrix();
                float3 centre = float3(m._m03, m._m13, m._m23);
                float3 axis = float3(m._m01, m._m11, m._m21);
                float3 first = float3(m._m00, m._m10, m._m20);
                float width = max(length(first), 1e-4);
                float heat = saturate(first.x / width);
                float opacity = length(float3(m._m02, m._m12, m._m22));
                float3 toEye = normalize(_WorldSpaceCameraPos - centre);
                float3 right = cross(axis, toEye);
                right = right / max(length(right), 1e-4);
                float along = length(axis);
                float3 up = along > 1e-4 ? axis / along : float3(0, 1, 0);
                float3 seen = up - toEye * dot(up, toEye);
                float seenLength = max(along * length(seen), width);
                seen = length(seen) > 1e-3 ? normalize(seen) : cross(toEye, right);
                float3 positionWS = centre + right * (v.positionOS.x * width) + seen * (v.positionOS.y * seenLength);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = v.uv;
                o.look = float4(heat, opacity, -TransformWorldToView(positionWS).z, frac(dot(centre, float3(0.37, 0.61, 0.83))));
                o.sky = max(SampleSH(float3(0, 1, 0)), 0.0) + GetMainLight().color * 0.35;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                float r = length(p);
                // a ragged round puff: its edge wobbles with the angle, differently for each
                float angle = atan2(p.y, p.x);
                float ragged = 1.0 + 0.16 * sin(angle * 3.0 + i.look.w * 40.0) + 0.09 * sin(angle * 7.0 - i.look.w * 90.0);
                float alpha = pow(saturate(1.0 - r * ragged), 1.5) * i.look.y;
                alpha *= saturate((i.look.z - 0.4) / _NearFade);
                float heat = i.look.x;
                float3 flame = lerp(float3(0.9, 0.08, 0.01), float3(1.0, 0.42, 0.06), saturate(heat * 2.5));
                flame = lerp(flame, float3(1.0, 0.8, 0.38), saturate(heat * 2.0 - 1.1));
                // (hotter in the middle of each puff)
                flame *= _Bright * (0.35 + heat * 1.3) * (0.6 + 0.8 * saturate(1.0 - r));
                float burning = saturate(heat * 4.0);
                float3 smoke = _Smoke.rgb * (0.4 + i.sky * 2.2);
                return half4(lerp(smoke, flame, burning) * alpha, alpha * (1.0 - burning) * 0.85);
            }
            ENDHLSL
        }
    }
}
