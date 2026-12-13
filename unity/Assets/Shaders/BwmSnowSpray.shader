// Snow thrown up by skis, boards and boots (Winter Walk's SnowSpray): each particle is one instanced quad that Winter
// Walk simulates itself and draws with Graphics.DrawMeshInstanced. The instance's matrix is not a transform but the
// particle: its translation is the particle's place, its second column the particle's long axis in the world (the way
// it flies, as long as its streak), its first column's length the width and its direction in x and z a number of its own
// (its ragged outline), its third column's length the opacity. The quad is turned about that axis to face the camera.
// It is the ground's own snow (2026-12-13; the user, of the kicked snow: it "stands out a little much compared to the
// snow on the ground itself. It doesn't feel like the actual snow is being displaced"): lit by the same rule and colours
// as the ground (BwmSnowCommon.hlsl, the ground's _Color and _ShadeColor, which Winter Walk lends as globals), a crumb
// shaded as a lump of it (its normal half the way up, half its own ball's: lit flat it was pure white, brighter than the
// sunlit snow it was thrown from, and could not be seen at all over it), a cloud as the snow's surface; by night the
// island's lamps and Christmas lights. Soft where it meets the camera.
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
            #include "BwmSnowCommon.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _NearFade;
            CBUFFER_END
            float4 _BwmGroundSnow, _BwmGroundShade;      // the ground's snow and shade colours (Winter Walk; unset in the editor)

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
                float4 sun : TEXCOORD1;        // rgb the sun's colour with its shadow taken, a the opacity
                float viewDepth : TEXCOORD2;
                float soft : TEXCOORD3;        // 0 a hard crumb .. 1 a soft cloud
                float3 right : TEXCOORD4;      // the quad's frame in the world: across, along, towards the eye
                float3 seen : TEXCOORD5;
                float4 toEye : TEXCOORD6;      // w: the particle's own number, 0..1
                float3 centre : TEXCOORD7;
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
                float own = atan2(m._m20, m._m00) * (0.5 / PI) + 0.5;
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
                o.sun = float4(sun.color * sun.shadowAttenuation, opacity);
                o.viewDepth = -TransformWorldToView(positionWS).z;
                o.soft = saturate((width - 0.04) / 0.2);
                o.right = right; o.seen = seen; o.toEye = float4(toEye, own); o.centre = centre;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 q = (i.uv - 0.5) * 2.0;
                float r = length(q);
                // a crumb's outline is ragged, its own (a broken-off lump, not a disc); a cloud fades from its middle
                float a = atan2(q.y, q.x), own = i.toEye.w * 6.2832;
                float edge = 0.78 + 0.13 * sin(3.0 * a + own) + 0.07 * sin(5.0 * a + own * 2.7) + 0.04 * sin(8.0 * a + own * 5.1);
                // (soft at its edge: crumbs a few pixels across with a hard edge glittered)
                float alpha = lerp(smoothstep(edge, edge - 0.38, r) * 0.85, pow(saturate(1.0 - r), 1.6), i.soft);
                alpha *= saturate((i.viewDepth - 0.12) / _NearFade);
                // the lump's normal: mostly up, a little its own ball's (a lump of the surface, not a pearl: at half its ball's
                // the side towards a low sun was a third brighter than the snow it came from, and the kicks glittered); a
                // cloud's straight up
                float2 b = q / max(edge, 0.3);
                float3 ball = normalize(i.right * b.x + i.seen * b.y + i.toEye.xyz * sqrt(saturate(1.0 - dot(b, b))));
                float3 n = normalize(lerp(float3(0, 1, 0), ball, 0.3 * (1.0 - i.soft)));
                float3 snowColor = _BwmGroundSnow.a > 0.0 ? _BwmGroundSnow.rgb : float3(0.94, 0.96, 1.0);
                float3 shadeColor = _BwmGroundShade.a > 0.0 ? _BwmGroundShade.rgb : float3(0.58, 0.70, 0.93);
                // the ground's rule: the sky's blue on its shade, sunlight added to it (BwmSnow.shader)
                float3 sunDirection = GetMainLight().direction;
                // (with the touch of blue the ground has in its hollows and trodden places, which a lump lying in them shares)
                float3 albedo = BwmSnowAlbedo(snowColor, i.centre, 0.5, 0.0) * lerp(float3(0.95, 0.975, 1.0), float3(1, 1, 1), i.soft);
                float lit = BwmSnowLight(n, sunDirection, 0.5, 0.0);
                float3 colour = BwmSnowShade(shadeColor, SampleSH(n)) + albedo * i.sun.rgb * lit;
                colour += albedo * (BwmLampLight(i.centre, n, 0.4) + BwmGlowLight(i.centre, n, 0.4));      // (none by day)
                return half4(_Color.rgb * colour, _Color.a * i.sun.a * alpha);
            }
            ENDHLSL
        }
    }
}
