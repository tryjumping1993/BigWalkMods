// Anything on the Winter Isle that is not snow itself: trees, rocks, posts, walls, props. Made for this edition.
// The mesh's vertex colour is the surface colour. Snow settles on whatever faces up: the more a surface faces
// the sky, the whiter it is, with a ragged edge so the snow line is not a ruler line. Shadows go blue, as on
// the snow ground, so the whole island shares one light. Lit by the sun (with shadows) and by lamps; casts shadows.
// The snow on it comes and goes with the weather (since 2026-11-30): it thins in patches and goes in a thaw as the firs'
// does, and turns old (greyer, wet) as the ground's does (BwmCover.hlsl); it thins on neither things made of snow (a snow
// line below 0) nor _Surface 0. Drifts (_Drift) sink as they melt, stand taller after storms and part where walkers go through them;
// scatter (_Bury) is buried by new snow and flattened in tracks.
//
// 2026-12-21 (the user: "the snow and fire effects can be made much more striking and believable"), in the lit pass:
//  - the snow has an edge: where its line runs across a surface the snow's normal rounds over it as a cap a few
//    centimetres thick would, so the edge towards the sun is lit and the far one in shade, with the cap's shadow on what
//    it lies on, and against the sun the edge is lined with light (thin snow: BwmSnowCommon.hlsl);
//  - in a thaw the faces turned south lose their snow first, and what has just lost it is wet: darker, with a gleam;
//  - the lamps, the Christmas lights and torches fire the snow's glints at night (BwmSnowLights.hlsl), and light the
//    snow by its own relief, as the sun does;
//  - a thing that moves carries its snow's patterns with it (_Local: trains, gondola cabins, lift chairs, planes; the
//    edge of the snow slid along a coach's roof as it ran);
//  - dressed stone's joints are grooves that catch the light (the stone texture's own shade read as a height);
//  - icicles are ice (Shapes.Icicle marks its points in the first UV channel): the sky mirrored and bent through them,
//    bright against the sun, a star where the sun catches one, the lamps and bulbs in them at night. Opaque, as BWM/Ice;
//  - the snow's own light is only worked out where there is snow (most of a cabin's pixels are dry logs);
//  - a corner with no normal is taken as facing up (a NaN pixel blooms into a disc).
// ...and in every pass: roof snow with body (Kit.AddRoofSnow: a blanket over a roof's slope with a rounded nose past the
// eave, part of the building's own mesh, its points marked in the first UV channel). It is snow whatever way it faces;
// in a thaw it sinks onto the roof, then opens in patches and goes (BwmSnowyPlace, BwmCapClip); none on a building
// burnt bare (the snow line BuildingFire sets). Live: SnowThings.RoofSnow.
// Live strengths: Winter Walk's SnowThings.cs (_BwmThingTune to _BwmThingTune3, BwmSnowCommon.hlsl).
Shader "BWM/Snowy"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _SnowColor ("Snow", Color) = (0.94, 0.96, 1, 1)
        _ShadeColor ("Shade", Color) = (0.50, 0.60, 0.85, 1)
        _SnowShade ("Snow in shade", Color) = (0.58, 0.70, 0.93, 1)
        _SnowLine ("Snow line (0 = everything, 1 = only flat tops)", Range(0, 1)) = 0.55
        _SnowEdge ("Snow edge softness", Range(0.01, 0.5)) = 0.12
        _SnowNoise ("Snow edge raggedness", Range(0, 1)) = 0.35
        _Through ("Light through thin things (dry grass)", Range(0, 1)) = 0
        [NoScaleOffset] _StoneTex ("Dressed stone (0.5 = as painted; tools/stonetex.py)", 2D) = "gray" {}
        _StoneAmount ("Stone texture (0 = plain colour)", Range(0, 1)) = 0
        _StoneScale ("Stone texture's size in metres", Float) = 4
        _StoneShade ("Shade on stone (the snow's blue reads lilac on grey stone)", Color) = (0.62, 0.66, 0.78, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull (2 back for solids, 0 off for blades)", Float) = 2
        _Surface ("Its snow comes and goes with the weather (0: painted on)", Range(0, 1)) = 1
        _Drift ("A drift: sinks as it melts, grows in storms, parts under walkers (uv1: height, height here, middle x, z)", Range(0, 1)) = 0
        _Bury ("Buried by new snow and flattened in tracks (drawn instanced: its origin is its root)", Range(0, 1)) = 0
        _Char ("Burnt (Winter Walk sets it on a building alight: how far, flames, its foot, 1 / its height)", Vector) = (0, 0, 0, 0)      // (fire)
        _Local ("Its snow's patterns ride with it (a train, a cabin, a plane), not with the world", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half4 _SnowColor;
            half4 _ShadeColor;
            half4 _SnowShade;
            float _SnowLine;
            float _SnowEdge;
            float _SnowNoise;
            float _Through;
            float _StoneAmount;
            float _StoneScale;
            half4 _StoneShade;
            float _Surface;
            float _Drift;
            float _Bury;
            float4 _Char;      // (fire) BwmBurn.hlsl's BwmCharOn
            float _Local;
        CBUFFER_END
        TEXTURE2D(_StoneTex); SAMPLER(sampler_StoneTex);

        // Dressed stone laid on in world metres from three sides (courses run level whichever way a wall faces)
        float StoneAt(float3 positionWS, float3 n)
        {
            float3 w = pow(abs(n), 4.0);
            w /= (w.x + w.y + w.z + 1e-5);
            float s = SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, positionWS.zy / _StoneScale).r * w.x
                    + SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, positionWS.xz / _StoneScale).r * w.y
                    + SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, positionWS.xy / _StoneScale).r * w.z;
            return lerp(1.0, s * 2.0, _StoneAmount);
        }

        float Hash31(float3 p)
        {
            p = frac(p * float3(0.1031, 0.1030, 0.0973));
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float Noise3(float3 p)
        {
            float3 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(
                lerp(lerp(Hash31(i), Hash31(i + float3(1, 0, 0)), f.x), lerp(Hash31(i + float3(0, 1, 0)), Hash31(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(Hash31(i + float3(0, 0, 1)), Hash31(i + float3(1, 0, 1)), f.x), lerp(Hash31(i + float3(0, 1, 1)), Hash31(i + float3(1, 1, 1)), f.x), f.y),
                f.z);
        }

        #include "BwmCover.hlsl"
        #include "BwmTrail.hlsl"
        float _BwmSnowDebug;      // for tests (Winter Walk's TreeSnow.Debug): a drift drawn as red = trodden, green = melted, blue = its height
        float4 _BwmRoofSnow;      // Winter Walk's SnowThings.cs: x how deep roof snow lies, times what was built (0, as when nobody has set it, reads as 1; a very small number is none)
        // Where a point of it stands now (every pass, so its shadow and depth move too). 'state': how far walkers have
        // pressed it down (0..1), its height above the ground (m), how far into the ground a melting drift's edge is broken
        // up (m), and how far melted it is (0..1).
        // A point of roof snow (Kit.AddRoofSnow: 'uv' x between -556 and -555, less by how near the blanket's rim it is; y
        // how far it stands from the roof, along its normal) sinks onto the roof as the surface snow goes: all of its
        // depth down to three quarters of the snow, on the roof by 0.55, the rim first. Its 'state': under -0.5 in x
        // (-1 less its nearness to the rim), the share of its depth it stands at, and the surface snow there.
        float3 BwmSnowyPlace(float3 positionOS, float3 normalOS, float2 uv, float4 uv1, out float4 state)
        {
            state = float4(0.0, 1.0, 0.0, 0.0);
            if (uv.x < -500.0 && uv.x > -600.0)
            {
                float keep = _SnowLine > 1.5 ? 0.0 : saturate(BwmCover2At(TransformObjectToWorld(positionOS)).x * 1.15);
                float rim = saturate((-555.0 - uv.x) / 0.9);
                float deep = smoothstep(0.55, 1.0, keep) * (1.0 - 0.5 * rim * (1.0 - keep)) * (_BwmRoofSnow.x > 0.0 ? min(_BwmRoofSnow.x, 2.0) : 1.0);
                state = float4(-1.0 - rim, deep, keep, 0.0);
                return TransformObjectToWorld(positionOS - normalOS * (uv.y * (1.0 - deep)));
            }
            float3 p = TransformObjectToWorld(positionOS);
            float trodden = 0.0;
            if (_Drift > 0.5)
            {
                // a drift sinks whole into the ground as it melts (so it is lower and smaller round), stands taller after
                // storms, and where walkers went through it is pressed down under the ground's tracks
                float tall = uv1.x, lift = uv1.y;
                float left = BwmCover2At(float3(uv1.z, 0.0, uv1.w)).y;
                float ground = p.y - lift;
                float melted = 1.0 - min(left, 1.0);
                // (it slumps as well as sinking: old snow lies flatter)
                float up = lift * max(left, 1.0) * (1.0 - 0.45 * melted) - (tall + 0.05) * 0.6 * melted;
                // (beside a track the drift slumps towards it: the trench's walls lean, they do not stand sheer)
                // (nearly to the ground at the track itself: what is left standing at the cut is a low crumbled lip, not
                // a sliced wall, as it was at 0.55 until 2026-11-30)
                trodden = BwmTrodden(p.xz, 1.1);
                if (up > 0.0) up *= 1.0 - 0.93 * trodden * trodden * (3.0 - 2.0 * trodden);
                p.y = ground + up;
                state = float4(trodden, up, 0.03 + 0.26 * melted + 0.08 * trodden, melted);
            }
            else if (_Bury > 0.5)
            {
                // scatter: sunk into new snow (its root is its origin), and flattened where it was walked on
                float4x4 m = GetObjectToWorldMatrix();
                float3 origin = float3(m._m03, m._m13, m._m23);
                float fresh = BwmCoverAt(origin).y * 0.001;
                trodden = BwmTroddenPoint(origin.xz);
                p.y = origin.y + (p.y - origin.y) * (1.0 - 0.7 * trodden) - fresh * 0.9 - 0.03 * trodden;
                state.x = trodden;
            }
            return p;
        }
        // A drift thins out raggedly where it meets the ground, the more the further it has melted: the snow round it
        // shows in patches as the ground's thin snow does (a smooth white edge read as a plastic slab on the heath)
        void BwmDriftClip(float3 positionWS, float4 state)
        {
            if (_Drift < 0.5) return;
            // (at the scales of the ground's own bare patches: BWM/Snow's 'patchy')
            float n = Noise3(positionWS * 0.9 + 5.0) * 0.4 + Noise3(positionWS * 2.9 + 3.7) * 0.35 + Noise3(positionWS * 11.0) * 0.25;
            // (and crumbles at its very edge, in grains: the snow goes thin before it stops)
            float crumb = Noise3(positionWS * 23.0 + 1.3) * 0.6 + Noise3(positionWS * 57.0) * 0.4;
            clip(state.y - state.z * n - (0.012 + 0.25 * state.z) * crumb);
            // Where anyone has walked or skied through it the drift is cut away, pixel by pixel, to the track's own
            // width and a little more with a ragged edge: a trench through the drift with walls of snow (the drift is
            // drawn two-sided), the ground's track on its floor. (Until 2026-11-30 only the mesh's points that the
            // track touched were pushed down: a notch a hand wide that nobody could see; the user: "walking through the
            // mounds of snow still doesn't disrupt them".)
            // (cut along a blurred edge with broad and fine noise, so the lip wanders and crumbles)
            float cut = BwmTrodSoft(positionWS.xz, 0.42);
            clip(0.34 + (n - 0.5) * 0.4 + (crumb - 0.5) * 0.16 - cut);
        }
        // Roof snow is not drawn where the weather has taken it: none of it once it has sunk onto the roof, and before
        // that it opens in patches by the rule the roof's own snow breaks up by, a quarter of the way later (so through
        // a hole the roof is already bare, and the holes come only when the blanket is a few centimetres thick: a sheet
        // with holes standing clear of the roof showed the air under it). Every pass that draws to the screen asks.
        void BwmCapClip(float3 positionWS, float4 state)
        {
            if (state.x > -0.5) return;
            clip(min(state.y - 0.08, BwmSnowBreakup(positionWS, distance(positionWS, _WorldSpaceCameraPos), saturate(state.z + 0.25)) - 0.5));
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }      // the game renders deferred: see BwmSnow.shader
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing      // the island's grass, sticks and stones are drawn instanced (winterwalk/Scatter.cs)
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "BwmSunShadowKeywords.hlsl"      // the sun's shadow, the same at every quality setting (BwmSunShadow.hlsl)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmSnowCommon.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            #include "BwmBurn.hlsl"      // (fire) a building alight chars as it burns
            #include "BwmSnowLights.hlsl"      // the lamps' glints on its snow
            float _BwmSkyCubeOn;               // Winter Walk hands over the game's live sky (Plugin.SkyCube): icicles mirror it, as BWM/Ice does
            TEXTURECUBE(_BwmSkyCube); SAMPLER(sampler_BwmSkyCube);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;           // x under -700: an icicle's point (Shapes.Icicle), y 0 at its root .. 1 at its tip
                float4 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float4 weather : TEXCOORD3;      // the surface snow there (0..1), new snow (m), how wet the snow is, how trodden
                float4 drift : TEXCOORD4;        // BwmSnowyPlace's state
                float4 thing : TEXCOORD5;        // xyz: the point in the thing's own frame (_Local); w: 0, or on an icicle 1 at its root .. 2 at its tip
                half4 color : COLOR;
            };

            // What the island's lamps and Christmas lights show in a small mirror at positionWS that points along 'r' (an
            // icicle): each light a highlight where the mirror points at it. From the globals BwmLampLight and
            // BwmGlowLight read (the fireworks' flares are left to the plain light).
            float3 BwmMirrorLamp(float4 at, float4 colour, float3 positionWS, float3 r)
            {
                float3 to = at.xyz - positionWS;
                float d2 = dot(to, to), fade = d2 * at.w, window = saturate(1.0 - fade * fade);      // (as BwmOneLamp)
                float aim = saturate(dot(r, to) * rsqrt(max(d2, 1e-4)));
                float a8 = aim * aim; a8 *= a8; a8 *= a8;
                return colour.rgb * (window * window / max(d2, 0.5) * a8 * a8 * a8);                 // (to the 24th: a lantern's glass is broad seen from its own eave)
            }
            float3 BwmMirroredLamps(float3 positionWS, float3 r)
            {
                float3 sum = float3(0, 0, 0);
                if (_BwmLampCount > 0.5) sum += BwmMirrorLamp(_BwmLampPos0, _BwmLampCol0, positionWS, r);
                if (_BwmLampCount > 1.5) sum += BwmMirrorLamp(_BwmLampPos1, _BwmLampCol1, positionWS, r);
                if (_BwmLampCount > 2.5) sum += BwmMirrorLamp(_BwmLampPos2, _BwmLampCol2, positionWS, r);
                if (_BwmLampCount > 3.5) sum += BwmMirrorLamp(_BwmLampPos3, _BwmLampCol3, positionWS, r);
                if (_BwmLampCount > 4.5) sum += BwmMirrorLamp(_BwmLampPos4, _BwmLampCol4, positionWS, r);
                if (_BwmLampCount > 5.5) sum += BwmMirrorLamp(_BwmLampPos5, _BwmLampCol5, positionWS, r);
                if (_BwmLampCount > 6.5) sum += BwmMirrorLamp(_BwmLampPos6, _BwmLampCol6, positionWS, r);
                if (_BwmLampCount > 7.5) sum += BwmMirrorLamp(_BwmLampPos7, _BwmLampCol7, positionWS, r);
                int count = (int)min(_BwmGlowCount + 0.5, (float)BWM_GLOW_MOST);
                for (int k = 0; k < count; k++)
                {
                    float4 a = _BwmGlowA[k], ab = _BwmGlowB[k], c = _BwmGlowC[k];
                    float3 to = a.xyz + ab.xyz * saturate(dot(positionWS - a.xyz, ab.xyz) * ab.w) - positionWS;      // to the bulb, or to the nearest point of the stretch
                    float d2 = dot(to, to), fade = d2 * a.w;
                    if (fade < 1.0)                                                                                   // (as BwmGlowLight)
                    {
                        float window = 1.0 - fade * fade;
                        float aim = saturate(dot(r, to) * rsqrt(max(d2, 1e-4)));
                        float a8 = aim * aim; a8 *= a8; a8 *= a8;
                        d2 = max(d2, 0.3);
                        sum += c.rgb * (window * window * a8 * a8 * a8 * rsqrt(d2 * (d2 + c.a)));
                    }
                }
                return sum;
            }

            // An icicle (2026-12-21; they were lit as painted wood: matte, nearly white, lost against the snow). Ice is
            // a mirror at its edges and a lens down its middle: the sky mirrored (the game's own sky cubemap) and, bent
            // through it, the sky behind; brilliant with the sun behind it; a star where a facet mirrors the sun (over 1 on
            // purpose: the bloom makes the star; gone by 24 m, where an icicle is a pixel wide and it would flicker); the
            // lamps and bulbs of its own eave mirrored in it at night. Opaque, as BWM/Ice is (the user, 2026-12-17, of the
            // see-through ice island: "we can go back to something closer to the original"): what shows through it is
            // the sky, never the wall behind. All of it light from the sky, the sun or the lamps: black at night away
            // from them. 'tip': 0 at its root .. 1 at its tip; 'wet': melting now.
            float3 BwmIcicle(float3 tint, float3 positionWS, float3 n, float3 v, float viewDistance, float tip, float wet, Light sun, float3 ambient)
            {
                float facing = saturate(dot(n, v)), fresnel = 0.04 + 0.96 * pow(1.0 - facing, 5.0);
                float3 r = reflect(-v, n), t = refract(-v, n, 0.76);
                float3 sky = max(SampleSH(r), 0.0), behind = max(SampleSH(t), 0.0);      // (until the cube is handed over: the sky's average)
                if (_BwmSkyCubeOn > 0.5)
                {
                    float day = saturate(BwmDaylight() * 3.0);                            // (the nights are black, whatever the cube holds)
                    sky = min(SAMPLE_TEXTURECUBE_LOD(_BwmSkyCube, sampler_BwmSkyCube, float3(r.x, max(r.y, 0.02), r.z), 2.0).rgb, 4.0) * day;
                    behind = min(SAMPLE_TEXTURECUBE_LOD(_BwmSkyCube, sampler_BwmSkyCube, float3(t.x, abs(t.y) * 0.6 + 0.05, t.z), 3.0).rgb, 4.0) * day;
                }
                float core = facing * facing;                                             // bright down its middle, dark at its edges
                float3 ice = tint * float3(0.80, 0.92, 1.0);
                float3 body = ice * (behind * (0.30 + 0.50 * core) + max(ambient, 0.0) * 0.25);
                float against = pow(saturate(dot(-v, sun.direction)), 8.0);              // the sun behind it
                body += ice * sun.color * (sun.shadowAttenuation * (saturate(dot(n, sun.direction)) * 0.18 + against * (0.4 + 0.9 * core)));
                float3 colour = lerp(body, sky, fresnel * 0.9);
                float3 h = v + sun.direction;
                h *= rsqrt(max(dot(h, h), 1e-6));
                colour += sun.color * (sun.shadowAttenuation * pow(saturate(dot(n, h)), 300.0) * 6.0 * saturate(2.0 - viewDistance / 12.0));
                colour += BwmMirroredLamps(positionWS, r) * 2.5 + ice * (BwmLampLight(positionWS, n, 0.5) + BwmGlowLight(positionWS, n, 0.5)) * 0.35;
                colour += ice * max(ambient, 0.0) * (tip * wet * 0.6);                    // a wet tip in a thaw
                return colour;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4 state;
                float3 positionWS = BwmSnowyPlace(v.positionOS.xyz, v.normalOS, v.uv, v.uv1, state);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.positionWS = positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                float3 c2 = BwmCover2At(positionWS);
                o.weather = float4(c2.x, BwmCoverAt(positionWS).y * 0.001, c2.z, state.x);
                o.drift = state;
                o.thing = float4(v.positionOS.xyz, v.uv.x < -700.0 ? 1.0 + saturate(v.uv.y) : 0.0);
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                float3 positionWS = i.positionWS;
                BwmDriftClip(positionWS, i.drift);
                BwmCapClip(positionWS, i.drift);
                if (_BwmSnowDebug > 0.5 && _Drift > 0.5) return half4(i.drift.x, i.drift.w, saturate(i.drift.y * 2.0), 1);
                bool cap = i.drift.x < -0.5;      // roof snow (Kit.AddRoofSnow): snow whatever way it faces, as the weather leaves it standing
                // (a corner with no normal would be a NaN here, and one NaN pixel blooms into a disc: the shed lids, 2026-12-12)
                float3 n = (dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0.0, 1.0, 0.0)) * (frontFace ? 1.0 : -1.0);

                float3 viewVector = GetWorldSpaceViewDir(positionWS);
                float viewDistance = length(viewVector);
                float3 v = viewVector / max(viewDistance, 1e-4);
                // The pixel's size on the surface, taken here before any branch: for the slope of a pattern along the
                // surface (the snow's edge, the stone's joints: Mikkelsen's surface gradient) and for the glints' lattice
                float3 pixelX = ddx(positionWS), pixelY = ddy(positionWS);
                float foot = max(length(pixelX), length(pixelY));
                float3 slopeX = cross(pixelY, n), slopeY = cross(n, pixelX);
                float pixelArea = dot(pixelX, slopeX);
                float perArea = (pixelArea < 0.0 ? -1.0 : 1.0) / max(abs(pixelArea), 1e-12);

                // Snow on what faces up, with a ragged edge that follows the snow's own relief (the same maps as the
                // ground's, at the size of a roof or a post's cap). Its patterns lie in the world, or in the thing's own
                // frame where the thing moves (_Local: the snow's edge slid along a coach's roof as the train ran)
                float3 pn = _Local > 0.5 ? i.thing.xyz : positionWS;
                BwmSnowDetail detail = BwmSnowDetailOn(pn, viewDistance, 5.0);
                float ragged = (Noise3(pn * 3.1) - 0.5) * _SnowNoise + (detail.cavity - 0.5) * 0.2 * _SnowNoise;
                // (a vertex colour with no alpha is a face under cover, which takes no snow: a coach's floor and benches
                // under its roof, a cabin's. Kit.Dry makes one. Snow lay on them as on any face that looks up.)
                float takes = step(0.02, i.color.a);
                float field = n.y + ragged;
                float snowHere = cap ? 1.0 : smoothstep(_SnowLine - _SnowEdge, _SnowLine + _SnowEdge, field) * takes;
                float snow = snowHere;
                // the snow on it as the weather leaves it (BwmCover.hlsl): it goes in patches in a thaw, as the firs' does,
                // and comes back under snowfall; not on what is made of snow (a snow line below 0) or painted (_Surface 0).
                // Faces turned south go first (as the firs' clumps do: BwmCanopy.hlsl), so of a roof's two slopes one clears
                // while the other holds; at the authored winter both hold all of it, as before.
                float held = 1.0, gone = 0.0;
                if (_Surface > 0.5 && _SnowLine >= 0.0 && !cap)
                {
                    float surface = saturate(i.weather.x);
                    held = BwmSnowBreakup(pn, viewDistance, saturate(surface * 1.15 - (1.0 - surface) * 0.5 * min(BwmTune(_BwmThingTune3.y), 2.0) * saturate(dot(n, float3(0.0, 0.45, -0.89)))));
                    snow *= held;
                    gone = snowHere * (1.0 - held);      // where the weather has taken snow that lay here
                }

                // The snow has an edge. Until 2026-12-21 it was the face painted white: no thickness, nothing where it
                // ends. Where the snow line runs across a surface (a curved roof, a log, a barrel, any ragged edge) the
                // snow's normal now leans out over the edge, as a cap a few centimetres thick rounds over, and just
                // outside it the cap's shadow lies on what it rests on. From the slope of the field whose level is the
                // edge: 'fromEdge' is metres along the surface from the edge, over 0 on the snow. Gone once a pixel is
                // wider than the rim (it would crawl), and where the field is level (a flat face has no edge on it).
                float3 fieldSlope = (slopeX * ddx(field) + slopeY * ddy(field)) * perArea;
                float steep = length(fieldSlope);
                float fromEdge = (field - _SnowLine) / clamp(steep, 0.05, 30.0);
                float rimOn = saturate(1.6 - foot / 0.02) * min(BwmTune(_BwmThingTune.z), 2.0) * takes;
                float rim = saturate(1.0 - abs(fromEdge) / 0.05) * rimOn;
                float3 lean = fieldSlope * (0.8 * min(rim, 1.0) / max(steep, 1e-5));      // (towards the snow, along the surface, at most 0.8)
                float lip = saturate(1.0 + fromEdge / 0.06) * step(fromEdge, 0.0) * (1.0 - snowHere) * held * min(rimOn, 1.0);
                // (roof snow has its edge in its own shape: its rim is thin snow, for the lining against the sun)
                if (cap) { rim = saturate(-1.0 - i.drift.x); lean = float3(0.0, 0.0, 0.0); lip = 0.0; }

                float3 albedo = i.color.rgb * _Tint.rgb;
                float3 shadeColor = _ShadeColor.rgb;
                if (_StoneAmount > 0.001)
                {
                    float stone = StoneAt(positionWS, n);
                    albedo *= stone;
                    shadeColor = _StoneShade.rgb;
                    // the courses' joints are grooves: the texture's own shade read as a height (its joints are its
                    // darkest), so they catch a low sun and a lamp; in the last metres only, where a pixel can hold one
                    float3 joint = (slopeX * ddx(stone) + slopeY * ddy(stone)) * (perArea * 0.008 * BwmTune(_BwmThingTune2.z) * saturate(1.6 - foot / 0.006));
                    joint *= min(1.0, 0.7 * rsqrt(max(dot(joint, joint), 1e-8)));      // (never more than 0.7)
                    n = normalize(n - joint);
                }
                albedo *= 1.0 - 0.3 * lip;      // the cap's shadow on what it lies on
                // what has just lost its snow in a thaw is wet: darker, and it gleams (a tin roof, for the minutes the
                // thaw lasts). Not what never weathers, nor grass, litter and drifts.
                float wetBase = (_SnowLine < 1.5 && _Bury < 0.5 && _Drift < 0.5) ? saturate(i.weather.z) * gone * saturate(n.y * 2.0) * min(BwmTune(_BwmThingTune2.w), 2.0) : 0.0;
                albedo *= 1.0 - 0.3 * saturate(wetBase);
                float3 ember = BwmCharOn(_Char, positionWS, viewDistance, albedo, snow);      // (fire) char creeping over a building alight, the snow gone ahead of it

                Light sun = BwmSun(positionWS);
                float towards = dot(n, sun.direction);
                float wrap = saturate(max(towards, -towards * _Through) * 0.65 + 0.35);      // a blade of grass is lit from behind too
                float lit = wrap * sun.shadowAttenuation;
                float3 ambient = SampleSH(n);
                float3 shade = albedo * shadeColor * BwmShadeLight(ambient, 0.16);
                float3 color = shade + albedo * sun.color * lit;      // sunlight adds to the sky's light
                float3 halfway = v + sun.direction;
                halfway *= rsqrt(max(dot(halfway, halfway), 1e-6));
                color += sun.color * (sun.shadowAttenuation * pow(saturate(dot(n, halfway)), 60.0) * 0.5 * wetBase);
                // the snow itself, lit as all the island's snow is (BwmSnowCommon), with its rim; only where there is some
                // (old snow is a little greyer, melting snow glistens)
                float aged = BwmSnowAge(i.weather.x), wetSnow = max(i.weather.z, aged * 0.6);
                float3 ns = n;                       // the snow's own normal, for the lamps
                BwmGlint glint = (BwmGlint)0;        // its flakes, for the lamps' glints
                if (snow > 0.003)
                {
                    float3 nSnow = normalize(n - lean);
                    float3 snowLit = BwmSnowOnWith(_SnowColor.rgb, _SnowShade.rgb, positionWS, nSnow, v, viewDistance, detail, sun.direction, sun.color, sun.shadowAttenuation, 1.0,
                            pixelX.xz, pixelY.xz, rim, ns, glint) * (1.0 - 0.06 * wetSnow) * lerp(1.0, 0.92, aged)
                        + BwmWetGlint(nSnow, v, sun.direction, sun.color, sun.shadowAttenuation, wetSnow);
                    color = lerp(color, snowLit, snow);
                }
                if (_Drift > 0.5)
                {
                    // the trench's walls: the drift's inside (seen from behind) and its edge by the cut, broken and in shade
                    float byCut = smoothstep(0.04, 0.34, BwmTrodSoft(positionWS.xz, 0.42));
                    color *= (frontFace ? 1.0 : 0.8) * (1.0 - 0.13 * byCut * (0.6 + 0.8 * Noise3(positionWS * 9.0)));
                }
                if (_Drift > 0.5)
                {
                    // a melting drift is old snow: greyer, with grit and needles in it
                    // (fine and sparse: at a few centimetres round spots read as a leopard's coat)
                    float grit = smoothstep(0.78, 0.9, Noise3(positionWS * 61.0)) * 0.45 + smoothstep(0.8, 0.92, Noise3(positionWS * 137.0 + 4.0)) * 0.35;
                    color *= lerp(1.0, 0.88, i.drift.w) * (1.0 - grit * saturate(i.drift.w * 1.6) * saturate(1.0 - viewDistance / 25.0));
                }
                albedo = lerp(albedo, _SnowColor.rgb, snow);      // for the lamps
                // (the lamps light the snow by its own relief, as the sun does: by the face's flat normal a roof's snow
                // was flatter under its porch lamp than the ground's beside it)
                float3 nLamp = normalize(lerp(n, ns, snow));
                float3 lampGlints = float3(0, 0, 0);

                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        if (!BwmIsLampLight(lightIndex) && !BwmIsGlowLight(lightIndex))      // (the island's lamps and Christmas lights come from globals, below: no four to an object)
                        {
                            Light lamp = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
                            float3 arrives = lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation);
                            color += albedo * arrives * saturate(dot(nLamp, lamp.direction) * 0.65 + 0.35);
                            lampGlints += BwmSnowLightGlints(arrives, lamp.direction, ns, v, glint);      // (a torch fires the flakes too)
                        }
                    LIGHT_LOOP_END
                }
                #endif
                color += albedo * (BwmLampLight(positionWS, nLamp, 0.35) + BwmGlowLight(positionWS, nLamp, 0.35));
                // the snow's flakes under the lamps and the Christmas lights: red points by a red bulb, gold by a lantern
                lampGlints += BwmSnowLampGlints(positionWS, ns, v, glint);
                color += lampGlints * (snow * saturate(n.y));
                color += ember;      // (fire) the char's glowing edge, fire in its cracks

                // an icicle: ice (BwmIcicle, above)
                if (i.thing.w > 0.5)
                    color = lerp(color, BwmIcicle(i.color.rgb * _Tint.rgb, positionWS, n, v, viewDistance, saturate(i.thing.w - 1.0), saturate(i.weather.z), sun, ambient), saturate(BwmTune(_BwmThingTune2.x)));

                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull [_Cull]
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float4 state;
                float3 positionWS = BwmSnowyPlace(v.positionOS.xyz, v.normalOS, v.uv, v.uv1, state);      // (roof snow that has gone lies on its roof here: its shadow is the roof's)
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirection = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirection = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        // The game renders deferred and URP copies depth before our forward passes draw: this pass puts the
        // surface into the depth buffer during the GBuffer pass, so the fog and other depth effects do not see through it

        Pass
        {
            Name "GBufferDepth"
            Cull [_Cull]
            Tags { "LightMode" = "UniversalGBuffer" "UniversalMaterialType" = "Unlit" }      // depth, normal and a plain albedo: BwmGBuffer.hlsl
            ZWrite On
            ColorMask 0 3

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "BwmGBuffer.hlsl"
            struct GAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct GVaryings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD7; float3 positionWS : TEXCOORD0; float4 drift : TEXCOORD1; half4 color : COLOR; };
            GVaryings Vert(GAttributes v)
            {
                GVaryings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = BwmSnowyPlace(v.positionOS.xyz, v.normalOS, v.uv, v.uv1, o.drift);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.color = v.color;
                return o;
            }
            BwmGBufferOut Frag(GVaryings i, bool front : SV_IsFrontFace) { 
                BwmDriftClip(i.positionWS, i.drift);
                BwmCapClip(i.positionWS, i.drift);
                float up = normalize(i.normalWS + 1e-6).y * (front ? 1.0 : -1.0);
                half snow = smoothstep(_SnowLine - _SnowEdge, _SnowLine + _SnowEdge, up) * step(0.02, i.color.a);      // (as the lit pass, without its ragged edge)
                if (i.drift.x < -0.5) snow = 1.0;      // (roof snow)
                return BwmGBuffer(i.normalWS, front, lerp(i.color.rgb * _Tint.rgb, half3(0.84, 0.88, 0.94), snow));
            }
            ENDHLSL
        }


        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float4 drift : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionWS = BwmSnowyPlace(v.positionOS.xyz, v.normalOS, v.uv, v.uv1, o.drift); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            half4 Frag(Varyings i) : SV_Target { BwmDriftClip(i.positionWS, i.drift); BwmCapClip(i.positionWS, i.drift); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float4 drift : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = BwmSnowyPlace(v.positionOS.xyz, v.normalOS, v.uv, v.uv1, o.drift);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { BwmDriftClip(i.positionWS, i.drift); BwmCapClip(i.positionWS, i.drift); return half4(dot(i.normalWS, i.normalWS) > 1e-10 ? normalize(i.normalWS) : float3(0.0, 1.0, 0.0), 0); }      // (a corner with no normal: no NaN)
            ENDHLSL
        }
    }
}
