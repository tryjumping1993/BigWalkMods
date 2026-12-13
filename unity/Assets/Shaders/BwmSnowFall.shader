// Falling snow, drawn (Winter Walk's SnowFall, 2026-12-13): every flake BWM/SnowSim moves is a quad of a mesh the
// island's pack carries (a flake's number in its second texture coordinates, the quad's corner in its first), placed in
// the vertex shader from the flake's texel. A flake is as big as it is (one to four millimetres, a few clumps to a
// centimetre; never under a pixel across, what is smaller keeping its share of light as opacity, or it would shimmer),
// drawn as the streak it makes across the view while the eye's "shutter" is open (its speed less the camera's), out of
// focus right before the eye, faded at the edge of the box it lives in. It is lit by the sky and the sun (in the sun's
// shadow too), brighter with the sun behind it, as snow is, and a turning flake's face flashes in the sun now and then;
// after dark the island's lamps and Christmas lights light the flakes near them.
Shader "BWM/SnowFall"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.93, 0.96, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Flakes"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "BwmSunShadowKeywords.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            #include "BwmFlakes.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END

            TEXTURE2D(_FlakePos);
            TEXTURE2D(_FlakeVel);
            float4 _FlakeInfo;      // x: texels a row, y: how many flakes are shown, z: the box's half width (m), w: the "shutter" (s)
            float4 _FlakeCam;       // xyz: the camera's speed (m/s), w: how much of the snow shows (0..1: under a roof none)
            float4 _FlakeLook;      // x: unused, y: opacity, z: the near fade (m), w: the blizzard (0..1)
            float4 _FlakeBox;       // xyz: the box's middle, w: its half height (m)
            float4 _FlakeSize;      // x: the size near the eye (scale), y: the size from z metres on, w: the out-of-focus blur's growth
            float _BwmNight;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 corner : TEXCOORD0;
                float2 flake : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 q : TEXCOORD0;       // along the streak and across it in radii, and the streak's half length in radii
                half4 colour : COLOR;       // premultiplied
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.positionCS = float4(0.0, 0.0, -10.0, 1.0);      // (not shown: outside the clip volume)
                uint id = (uint)(v.flake.x + 0.5);
                if ((float)id >= _FlakeInfo.y || _FlakeCam.w <= 0.001) return o;
                uint w = (uint)(_FlakeInfo.x + 0.5);
                int2 t = int2(id % w, id / w);
                float4 p = LOAD_TEXTURE2D_LOD(_FlakePos, t, 0);
                float4 vel = LOAD_TEXTURE2D_LOD(_FlakeVel, t, 0);
                BwmFlake f = BwmFlakeOf(id, _FlakeLook.w);
                float3 wp = p.xyz;
                float3 toEye = _WorldSpaceCameraPos - wp;
                float dist = max(length(toEye), 1e-3);
                float3 e = toEye / dist;

                // its size on the screen: near the eye about as it is, further off larger (a speck a few metres off is a
                // fraction of a pixel and the eye takes in the snow by them), never under a pixel and a bit across
                float radius = f.size * 0.5 * lerp(_FlakeSize.x, _FlakeSize.y, smoothstep(0.6, max(_FlakeSize.z, 0.7), dist));
                float pxPerM = _ScreenParams.y * abs(UNITY_MATRIX_P._m11) * 0.5 / dist;
                float cover = 1.0, least = 0.6, rpx = radius * pxPerM;
                if (rpx < least) { cover = (rpx / least) * (rpx / least); radius = least / pxPerM; }
                // right before the eye it is out of focus: larger and fainter
                float blur = saturate((0.7 - dist) / 0.55) * _FlakeSize.w;
                radius *= 1.0 + blur;
                cover /= (1.0 + blur) * (1.0 + blur);

                // its streak: how far it crosses the view while the shutter is open, as the camera sees it move
                float3 rel = vel.xyz - _FlakeCam.xyz;
                float3 halfway = (rel - e * dot(rel, e)) * (_FlakeInfo.w * 0.5);
                float hl = length(halfway);
                float3 ax = hl > 1e-6 ? halfway / hl : normalize(cross(e, float3(0.31, 1.0, 0.17)));
                float3 side = normalize(cross(e, ax));
                float3 positionWS = wp + ax * (v.corner.x * (hl + radius)) + side * (v.corner.y * radius);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.q = float3(v.corner.x * (hl + radius) / radius, v.corner.y, hl / radius);
                cover *= radius / (radius + hl);      // (the same light, spread along the streak)

                // light: the sky, the sun (more of it with the sun behind the flake), a face flashing as it turns
                Light sun = BwmSun(wp);
                float3 sky = max(SampleSH(float3(0.0, 1.0, 0.0)), 0.0);
                float behind = dot(-e, sun.direction);      // 1: the flake stands between the eye and the sun
                const float g = 0.4;
                float hg = (1.0 - g * g) / pow(abs(1.0 + g * g - 2.0 * g * behind), 1.5);
                float shade = sun.shadowAttenuation;
                float flash = f.facet * pow(saturate(sin(_Time.y * f.tumble + f.phase * 3.0)), 32.0) * (0.6 + 0.4 * hg);
                // (as bright as the light makes it, unclamped, as the thrown snow is: dimmer than the sunlit snow behind, the
                // game's tone mapping turned near flakes tan)
                float3 day = sky * 1.0 + sun.color * shade * (0.6 + 0.3 * hg + 2.5 * flash);
                // (the snow's own cool white at the light's brightness, never the light's hue: under a warm sun flakes were cream)
                float3 colour = _Tint.rgb * dot(day, float3(0.3, 0.5, 0.2));
                // (a flake scatters a lamp's light more than the snow on the ground does: twice it)
                if (_BwmNight > 0.01 && dist < 14.0) colour += _Tint.rgb * (BwmLampLight(wp, e, 1.0) + BwmGlowLight(wp, e, 1.0)) * 2.0;

                // faded at the box's edges (where flakes come round again) and right at the eye
                float edge = (1.0 - smoothstep(_FlakeInfo.z * 0.72, _FlakeInfo.z * 0.97, length(toEye.xz)))
                    * (1.0 - smoothstep(_FlakeBox.w * 0.8, _FlakeBox.w, abs(wp.y - _FlakeBox.y)));
                float near = saturate((dist - 0.1) / max(_FlakeLook.z, 0.01));
                float a = saturate(_FlakeLook.y * cover * edge * near * _FlakeCam.w);
                // (a flake is mostly clear ice: it hides half the light behind it, or at night flakes before the lamps' pools were
                // dark specks, as of ash)
                o.colour = half4(colour * a, a * 0.5);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // a soft capsule: the distance from the streak's middle line, in radii
                float x = max(abs(i.q.x) - i.q.z, 0.0);
                float d = sqrt(x * x + i.q.y * i.q.y);
                return i.colour * smoothstep(1.0, 0.3, d);
            }
            ENDHLSL
        }
    }
}
