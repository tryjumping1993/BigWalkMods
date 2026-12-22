// One of the base game's own symbols on a flat thing (the ice island's blocks, slots and plan, 2026-12-16): the drawing alone, dyed, with nothing
// behind it. The drawing is the game's sheet of peg pictures (6 x 6), handed over by Winter Walk while the game runs (_BwmPegAtlas): no pack of
// ours holds it, so in the editor nothing shows. The mesh's UVs say where on the sheet (IceKit.Symbol); its colour is the dye.
Shader "BWM/Symbol"
{
    Properties
    {
        _Light ("Its own light, to be read at night", Range(0, 1)) = 0.16
        _Cover ("How much it covers", Range(0, 1)) = 0.92
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }
        Pass
        {
            Name "Symbol"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "BwmSunShadowKeywords.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmSnowCommon.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Light;
                float _Cover;
            CBUFFER_END
            TEXTURE2D(_BwmPegAtlas); SAMPLER(sampler_BwmPegAtlas);
            float _BwmPegAtlasOn;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 uv : TEXCOORD2; half4 color : COLOR; };
            V Vert(A v)
            {
                V o; o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = float3(v.uv, ComputeFogFactor(o.positionCS.z)); o.color = v.color;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float ink = _BwmPegAtlasOn > 0.5 ? SAMPLE_TEXTURE2D(_BwmPegAtlas, sampler_BwmPegAtlas, i.uv.xy).r : 0;
                ink = smoothstep(0.2, 0.7, ink);
                clip(ink - 0.004);
                float3 n = dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0, 1, 0);      // (a zero-length normal: NaN, which the bloom spreads)
                Light sun = BwmSun(i.positionWS);
                float3 light = BwmShadeLight(SampleSH(n), 0.2) + sun.color * saturate(dot(n, sun.direction) * 0.6 + 0.4) * lerp(0.35, 1, sun.shadowAttenuation) + BwmLampLight(i.positionWS, n, 0.4) + BwmGlowLight(i.positionWS, n, 0.4);
                return half4(MixFog(i.color.rgb * (light + _Light), i.uv.z), ink * _Cover);
            }
            ENDHLSL
        }
    }
}
