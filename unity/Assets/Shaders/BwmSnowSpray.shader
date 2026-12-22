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
//
// 2026-12-21 (the review of the snow in the air: powder clouds were "plain discs that cut the ground"):
//  - a cloud is soft where it meets the snow or a ski (the scene's depth: a hard line stood where its quad cut the ground);
//  - a cloud is wisps, not a disc: a noise of its own drifts through it and eats its edge (_BwmSprayTune.x);
//  - the sun shines through a cloud between the eye and it (a rooster tail against a low sun glows; never dimmer than
//    before from any side: held under the sunlit snow, the game's tone mapping turned it tan);
//  - what a particle is, crumb or cloud, is said by its matrix (the first column tipped up: SnowSpray.cs), no longer
//    guessed from its width alone: a breath's first small puff is a cloud from the start, not a ragged crumb;
//  - the light is worked out once a particle, in the vertex stage (the snow's own colour there, the sun and its shadow, the
//    sky, the lamps, the Christmas lights, and now the real lights too: a torch, a room's lamp; BwmAirLight.hlsl): it was
//    worked out for every pixel of every cloud, many deep behind a skier at night. The pixel keeps the outline, the
//    crumb's own little shading and the fades.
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
            // (the matrix is the particle, never a transform: nothing here asks for its inverse, a level of detail or a probe)
            #pragma instancing_options assumeuniformscaling nolodfade nolightprobe
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "BwmSunShadowKeywords.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmSnowCommon.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            #include "BwmAirLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _NearFade;
            CBUFFER_END
            float4 _BwmGroundSnow, _BwmGroundShade;      // the ground's snow and shade colours (Winter Walk; unset in the editor)
            float4 _BwmSprayTune;      // Winter Walk's SnowSpray, live: x how wispy a cloud is (0: 1), y how much the sun shines through one (0: 1), z how soft it is where it meets the snow (0: 1)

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
                float4 sun : TEXCOORD1;        // rgb the particle's snow lit by the sun (its shadow taken; a cloud's glow against it), a the opacity
                float viewDepth : TEXCOORD2;
                float2 soft : TEXCOORD3;       // x: 0 a hard crumb .. 1 a soft cloud; y: its width (m)
                float3 right : TEXCOORD4;      // the quad's frame in the world: across, along, towards the eye
                float3 seen : TEXCOORD5;
                float4 toEye : TEXCOORD6;      // w: the particle's own number, 0..1
                float3 shade : TEXCOORD7;      // the light that does not go by the pixel's own normal: the sky's on its shade, the lamps'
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
                o.viewDepth = -TransformWorldToView(positionWS).z;
                // crumb or cloud: said by the matrix (the first column tipped up: a cloud; a touch down: a crumb or a clod, however
                // wide), and for an older Winter Walk, which leaves it level, by the width
                float tip = m._m10 / max(width, 1e-4);
                float soft = tip > 0.01 ? saturate(2.0 * tip) : tip < -0.01 ? 0.0 : saturate((width - 0.04) / 0.2);
                o.soft = float2(soft, width);
                o.right = right; o.seen = seen; o.toEye = float4(toEye, own);

                // the particle's light, once (it is the ground's own snow: BwmSnow.shader's rule)
                float3 snowColor = _BwmGroundSnow.a > 0.0 ? _BwmGroundSnow.rgb : float3(0.94, 0.96, 1.0);
                float3 shadeColor = _BwmGroundShade.a > 0.0 ? _BwmGroundShade.rgb : float3(0.58, 0.70, 0.93);
                float3 skyUp = float3(0.0, 1.0, 0.0);
                // (with the touch of blue the ground has in its hollows and trodden places, which a lump lying in them shares)
                float3 albedo = BwmSnowAlbedo(snowColor, centre, 0.5, 0.0) * lerp(float3(0.95, 0.975, 1.0), float3(1, 1, 1), soft);
                Light sun = BwmSun(centre);
                // the sun through a cloud that stands between the eye and it (only ever more light)
                float hg = 0.84 / pow(abs(1.16 - 0.8 * dot(-toEye, sun.direction)), 1.5);
                float glow = lerp(1.0, max(1.0, 0.7 + 0.6 * min(hg, 3.0)), soft * (_BwmSprayTune.y > 0.0 ? min(_BwmSprayTune.y, 2.0) : 1.0));
                o.sun = float4(albedo * sun.color * (sun.shadowAttenuation * glow), opacity);
                float3 lamps = BwmLampLight(centre, skyUp, 0.4) + BwmGlowLight(centre, skyUp, 0.4);      // (none by day)
                // a torch, a room's lamp (after dark: by day a room's lamp, which has no shadow, would tint the snow thrown past its walls)
                lamps += BwmAirLights(centre, toEye, 0.0) * (1.0 - 0.85 * BwmDaylight());
                o.shade = BwmSnowShade(shadeColor, SampleSH(skyUp)) + albedo * lamps;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 q = (i.uv - 0.5) * 2.0;
                float r = length(q);
                float soft = i.soft.x, width = i.soft.y;
                // a crumb's outline is ragged, its own (a broken-off lump, not a disc); a cloud fades from its middle
                float a = atan2(q.y, q.x), own = i.toEye.w * 6.2832;
                float edge = 0.78 + 0.13 * sin(3.0 * a + own) + 0.07 * sin(5.0 * a + own * 2.7) + 0.04 * sin(8.0 * a + own * 5.1);
                // a cloud is wisps: a noise of its own, drifting through it, says how far out it reaches each way and where it is thin
                float2 wq = q * 1.7 + float2(own * 5.9, own * 1.9) + _Time.y * float2(0.11, 0.23);
                float wisp = BwmValueNoise(wq) * 0.65 + BwmValueNoise(wq * 2.4 + 3.1) * 0.35;
                float disc = pow(saturate(1.0 - r), 1.6);
                float torn = smoothstep(0.75 * wisp, 0.75 * wisp + 0.4, pow(saturate(1.0 - r), 1.2));
                float cloud = lerp(disc, torn, _BwmSprayTune.x > 0.0 ? saturate(_BwmSprayTune.x) : 1.0);
                // (soft at its edge: crumbs a few pixels across with a hard edge glittered)
                float alpha = lerp(smoothstep(edge, edge - 0.38, r) * 0.85, cloud, soft);
                alpha *= saturate((i.viewDepth - 0.12) / _NearFade);
                // a cloud is soft where it meets the snow, a ski, a wall (a hard line stood where its quad cut them)
                float scene = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                float meets = saturate((scene - i.viewDepth) / (0.35 * width + 0.03));
                alpha *= lerp(1.0, meets, soft * (_BwmSprayTune.z > 0.0 ? saturate(_BwmSprayTune.z) : 1.0));
                // the lump's normal: mostly up, a little its own ball's (a lump of the surface, not a pearl: at half its ball's
                // the side towards a low sun was a third brighter than the snow it came from, and the kicks glittered); a
                // cloud's straight up
                float2 b = q / max(edge, 0.3);
                float3 ball = normalize(i.right * b.x + i.seen * b.y + i.toEye.xyz * sqrt(saturate(1.0 - dot(b, b))));
                float3 n = normalize(lerp(float3(0, 1, 0), ball, 0.3 * (1.0 - soft)));
                // the ground's rule: the sky's blue on its shade, sunlight added to it (BwmSnow.shader)
                float lit = BwmSnowLight(n, GetMainLight().direction, 0.5, 0.0);
                float3 colour = i.shade + i.sun.rgb * lit;
                return half4(_Color.rgb * colour, _Color.a * i.sun.a * alpha);
            }
            ENDHLSL
        }
    }
}
