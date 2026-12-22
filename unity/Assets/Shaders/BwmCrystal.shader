// Glowing crystal, for the Crystal Cavern. Made for this edition.
// A crystal gives its own light: nothing from the sun or the sky reaches the cavern, so this takes no scene light. The
// vertex colour is the crystal's colour and brightness (a dark colour is a crystal that has been shot out). Each flat
// face is shaded by the way it faces, so the facets read, the edges turned away from the eye glow brighter (a rim),
// and a slow wave of brightness passes through the cavern.
//
// Since 2026-12-21 (the final review of the edition's shaders: "evenly glowing prisms", every cluster pulsing in step) a
// material can ask for more. All of it is off by default, so the beams, the light gun, the hookshot's chain and the ice
// island's crystals and marks are exactly as they were; the cavern's crystals switch it on (CrystalCavernPuzzle.cs):
//   _Own      each cluster breathes in its own time under the slow wave (the cluster's own number: the mesh's uv.y);
//   _Inner    light from within, strongest where a shard leaves the rock (how far along the shard: the mesh's uv.x);
//   _Veil     flaws inside, which slide against the face as the eye moves;
//   _Sparkle  a face flares as it mirrors one of three far lights to the eye, so walking through the cavern faces light up
//             and go out all round; _Disperse puts a fringe of spectral colour across each flash;
//   _Ping     it brightens as the ring of light from a lance's strike passes (_BwmCavePing, as the rock: BWM/Mine).
// None of it shifts a crystal's own colour except the flashes, which are white or spectral and brief; a dark (shot-out)
// crystal does none of it. The seven great crystals, whose colour is the puzzle, take white flashes only and no _Inner.
Shader "BWM/Crystal"
{
    Properties
    {
        _Glow ("Brightness", Range(0, 8)) = 1.6
        _Core ("Face light", Range(0, 2)) = 0.8
        _Rim ("Rim light", Range(0, 4)) = 1.3
        _Pulse ("Pulse depth", Range(0, 1)) = 0.14
        _Speed ("Pulse speed", Range(0, 6)) = 0.9
        _Own ("Each cluster in its own time (uv.y: the cluster's number)", Range(0, 1)) = 0
        _Inner ("Light from within (uv.x: how far along the shard)", Range(0, 1)) = 0
        _Veil ("Flaws inside", Range(0, 1)) = 0
        _Sparkle ("Flashes off the faces", Range(0, 4)) = 0
        _Disperse ("Colour in the flashes", Range(0, 1)) = 0
        _Ping ("Answers a lance's strike", Range(0, 1)) = 0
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
            float _Own;
            float _Inner;
            float _Veil;
            float _Sparkle;
            float _Disperse;
            float _Ping;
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

            float4 _BwmCavePing;         // xyz where a lance struck (world); w seconds since (0: none): Winter Walk's CrystalDriver
            float4 _BwmCrystalTune;      // live, from Winter Walk (Looks.cs): x flashes, y flaws inside, z the ring; each times the material's, 0 reads as 1

            // three far lights for the faces to mirror (fixed in the world: the flashes come from walking, not from time)
            static const float3 CrystalKeys[3] = { float3(0.36, 0.83, 0.42), float3(-0.71, 0.42, -0.57), float3(0.15, -0.55, 0.82) };
            float3 CrystalSpectrum(float x) { return saturate(0.5 + 0.5 * cos(6.2832 * (x + float3(0.0, 0.33, 0.67)))); }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0);      // (a zero-length normal: NaN, which the bloom spreads)
                if (!front) n = -n;
                float3 toEye = GetWorldSpaceViewDir(i.positionWS);
                float far = length(toEye);
                float3 v = toEye / max(far, 1e-4);
                float facing = saturate(dot(n, v));
                float rim = pow(1.0 - facing, 2.2);
                // the facets: lit as if by a lamp high to one side, so neighbouring faces differ
                float facet = 0.55 + 0.45 * dot(n, normalize(float3(0.35, 0.8, 0.45)));
                float alive = saturate(dot(i.color.rgb, float3(0.3, 0.5, 0.2)) * 2.5);      // (a crystal shot out is dark: none of the new light)
                float own = i.uv.y;
                float sparkleTune = _BwmCrystalTune.x > 0.0 ? _BwmCrystalTune.x : 1.0, veilTune = _BwmCrystalTune.y > 0.0 ? _BwmCrystalTune.y : 1.0, ringTune = _BwmCrystalTune.z > 0.0 ? _BwmCrystalTune.z : 1.0;

                // the slow wave through the cavern, and under it each cluster's own breath
                float t = _Time.y * _Speed;
                float phase = t + i.positionWS.x * 0.21 + i.positionWS.z * 0.17 + i.positionWS.y * 0.33;
                float wave = 1.0 + _Pulse * lerp(sin(phase), 0.6 * sin(phase) + 0.4 * sin(t * 1.73 + own * 6.2832), _Own);
                if (_Ping > 0.001 && _BwmCavePing.w > 0.0)
                {
                    float ring = (distance(i.positionWS, _BwmCavePing.xyz) - 34.0 * _BwmCavePing.w) / 3.5;
                    wave += 0.9 * _Ping * ringTune * alive * exp(-ring * ring) * exp(-_BwmCavePing.w * 1.3);
                }
                // light from within: strongest at the foot, where the shard leaves the rock
                float inner = lerp(1.0, 1.45 * exp(-2.2 * i.uv.x) + 0.35, _Inner);

                float3 colour = i.color.rgb * (_Core * facet * inner + _Rim * rim) * wave * _Glow;
                // a hot core where a face looks straight at the eye
                colour += i.color.rgb * i.color.rgb * pow(facing, 6.0) * 0.35 * _Glow;

                // flaws inside: sparse veils along the eye's bent ray, so they slide against the face as one walks past
                float veilOn = _Veil * veilTune * alive;
                if (veilOn > 0.001)
                {
                    float3 q = i.positionWS * 5.5 + refract(-v, n, 0.66) * 2.2;
                    float veil = sin(q.x * 1.3 + q.y * 0.7 + own * 40.0) * sin(q.y * 1.1 - q.z * 1.6 + own * 17.0) * sin(q.z * 0.9 + q.x * 1.9);
                    colour += lerp(i.color.rgb, float3(1.0, 1.0, 1.0), 0.5) * (smoothstep(0.35, 0.95, veil) * facing * 0.6 * _Glow * veilOn);
                }

                // flashes: a flat face flares when it mirrors one of the far lights to the eye
                float sparkOn = _Sparkle * sparkleTune * alive * saturate(1.0 - far / 90.0);
                if (sparkOn > 0.001)
                {
                    float3 r = reflect(-v, n);
                    float3 flash = float3(0.0, 0.0, 0.0);
                    for (int k = 0; k < 3; k++)
                    {
                        float a = saturate(dot(r, CrystalKeys[k]));
                        flash += pow(a, 90.0) * lerp(float3(1.0, 1.0, 1.0), CrystalSpectrum(a * 14.0 + own), _Disperse);
                    }
                    colour += (0.35 + 0.65 * i.color.rgb) * flash * (sparkOn * 2.2 * _Glow);
                }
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
