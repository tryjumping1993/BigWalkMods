// Frost at the screen's edge in a blizzard (Winter Walk's Frost.cs, 2026-12-21; the review of every effect: the storm is
// weather the player watches; this makes it weather that happens to them, and gives a fire or a cabin a reason to be
// walked to). OFF unless switched on in the config: the review's verifier asked that the user see a still of it first
// (the game's own full-screen states, sleep, the blindfold, dreams, are all soft).
//
// Ice crystals grow in from the corners and the edges of the picture: at the most a fifth of the way in at the corners and
// a tenth along the sides, and half see-through at their thickest (as first written all four sides iced a sixth of the way
// in at 80 %: half the picture, for the whole of a storm). A crystal is a cell of a Voronoi pattern; each freezes at its
// own moment as the front passes, the lines between cells are the bright veins, and as it thaws the faces clear first and
// the veins last. Pale see-through crystal, not a white vignette.
//
// One draw after the game's post-processing, which discards every pixel the frost cannot reach before any crystal is
// worked out: so it is on the lens and not in the world (not bloomed, not exposed), and where frame generation runs it is
// drawn over made frames too rather than moved with the world (ExtraFrames.cs). The picture there is linear and not yet
// encoded for the screen, and the game's panels are drawn after it.
Shader "BWM/Frost"
{
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            Name "Frost"
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 5.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _FrHow;          // x how much, 0..1; y how far in along the sides at the most (of the picture's height); z how much it covers at its thickest; w thawing, 0..1
            float4 _FrHow2;         // x how much further in at the corners (of the picture's height); y crystals to the picture's height; z, w spare
            float4 _FrLight;        // rgb the frost's colour as the picture is lit now; a over 0.5: the picture lies foot up (a made frame)
            float4 _FrSun;          // rgb the glints' colour; a how many
            float4 _FrSize;         // the picture's size, 1 / size

            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V2F Vert(uint id : SV_VertexID)
            {
                V2F o;
                o.uv = float2((id << 1) & 2, id & 2);
                o.pos = float4(o.uv * float2(2, -2) + float2(-1, 1), UNITY_NEAR_CLIP_VALUE, 1);
                return o;
            }

            float2 FrHash(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }
            float FrValue(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(FrHash(c).x, FrHash(c + float2(1, 0)).x, f.x), lerp(FrHash(c + float2(0, 1)).x, FrHash(c + float2(1, 1)).x, f.x), f.y);
            }
            // x: how far from the nearest line between crystals; y: this crystal's own number
            float2 FrCrystals(float2 p)
            {
                float2 ip = floor(p), fp = frac(p), mg = 0, mr = 0;
                float md = 8.0;
                [unroll] for (int j = -1; j <= 1; j++)
                {
                    [unroll] for (int k = -1; k <= 1; k++)
                    {
                        float2 g = float2(k, j), r = g + FrHash(ip + g) - fp;
                        float d = dot(r, r);
                        if (d < md) { md = d; mr = r; mg = g; }
                    }
                }
                md = 8.0;
                [unroll] for (int j2 = -2; j2 <= 2; j2++)
                {
                    [unroll] for (int k2 = -2; k2 <= 2; k2++)
                    {
                        float2 g2 = mg + float2(k2, j2), r2 = g2 + FrHash(ip + g2) - fp, dr = r2 - mr;
                        if (dot(dr, dr) > 1e-5) md = min(md, dot(0.5 * (mr + r2), normalize(dr)));
                    }
                }
                return float2(md, FrHash(ip + mg).x);
            }

            float4 Frag(V2F i) : SV_Target
            {
                float2 uv = _FrLight.a > 0.5 ? float2(i.uv.x, 1.0 - i.uv.y) : i.uv;      // (the same crystals in a made frame as in a drawn one)
                float aspect = _FrSize.x * _FrSize.w;
                float2 p = (uv - 0.5) * float2(aspect, 1.0), e = float2(0.5 * aspect, 0.5) - abs(p);
                // how far in from the picture's edge, in heights of the picture; the corners count as nearer the edge: the frost starts there
                float inFrom = min(e.x, e.y) - _FrHow2.x * saturate(1.0 - max(e.x, e.y) / 0.35);
                float reach = _FrHow.x * _FrHow.y;
                if (inFrom > reach + 0.035) discard;      // (further than the front's ragged edge can get: nothing is worked out for it)
                float slow = FrValue(p * 2.3 + 11.0), mid = FrValue(p * 7.0);
                float2 c = FrCrystals(p * _FrHow2.y + (slow - 0.5) * 3.0), c2 = FrCrystals(p * (_FrHow2.y * 2.35) + 7.3);
                float ice = saturate((reach - inFrom) / 0.03 + (slow - 0.5) * 1.2 + (c.y - 0.5) * 0.9);
                if (ice <= 0.0) discard;
                float vein = (1.0 - smoothstep(0.0, 0.10, c.x)) * 0.9 + (1.0 - smoothstep(0.0, 0.07, c2.x)) * 0.5;
                float cover = ice * saturate(0.25 + 0.55 * ice + 0.6 * vein) * _FrHow.z;
                cover *= 1.0 - 0.6 * _FrHow.w * (1.0 - saturate(vein));      // thawing: the faces clear first, the veins last
                float3 col = _FrLight.rgb * (0.35 + 0.4 * c.y + 0.25 * mid + 0.5 * vein);
                col += _FrSun.rgb * (pow(saturate(c2.y * 1.2 - 0.25 + 0.3 * sin(c.y * 40.0)), 12.0) * _FrSun.a);
                return float4(col, saturate(cover));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
