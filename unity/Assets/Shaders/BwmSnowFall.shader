// Falling snow, drawn (Winter Walk's SnowFall, 2026-12-13): every flake BWM/SnowSim moves is a quad of a mesh the
// island's pack carries (a flake's number in its second texture coordinates, the quad's corner in its first), placed in
// the vertex shader from the flake's texel. A flake is as big as it is (one to four millimetres, a few clumps to a
// centimetre; never under two pixels across, what is smaller keeping its share of light as opacity, or it would shimmer),
// drawn as the streak it makes across the view while the eye's "shutter" is open (its speed less the camera's), out of
// focus right before the eye, faded at the edge of the box it lives in. It is lit by the sky and the sun (in the sun's
// shadow too), brighter with the sun behind it, as snow is, and a turning flake's face flashes in the sun now and then;
// after dark the island's lamps and Christmas lights light the flakes near them.
//
// 2026-12-21 (the review of the snow in the air; the user: "the snow and fire effects can be made much more striking and
// believable"). The same shader now draws four things, told apart by the mesh and the material:
//  - the simulated flakes round the eye, as before, with: a floor of a pixel's radius and a cone for the smallest (at
//    0.6 px with a soft disc a flake drew all or nothing by where it lay among the pixels: the far ones flickered); near
//    flakes that are plates, turning over, thin when seen edge on, flashing as they come flat to the eye; a glitter
//    towards the sun; thicker inside a gust's front; and the real lights the game hands over (a torch's beam, a room's
//    lamp, the night-vision light: BwmAirLight.hlsl) besides the lamps, the strings and, with them, the fires;
//  - grains of spindrift (the simulation's last flakes while it blows): shown only inside wandering streams, a hand over
//    the ground, not faded by the box's floor (on a slope the ground below the feet is under it);
//  - the far snow (a second, wider box of flakes with a material of its own, _FlakeFar): each stands for the many too
//    small to see singly, faded in exactly where the near box's flakes fade out, lit by the day only (after dark they
//    would be specks of ash before every lit window);
//  - a ball of flakes in each lantern's light (the "Snow Halo" mesh, a lamp's slot in uv2.y): placed by formula about
//    each of the eight lamps Winter Walk lights (carried by the wind, falling, fluttering, round and round in a cube of
//    which a ball shows), lit only by the lamps and the Christmas lights, and faded in where the simulated flakes fade
//    out, so a lantern across a clearing has snow falling through its light.
// Drawn after the fire and its smoke (queue Transparent+20): at the plain transparent queue every flake before a flame
// or a plume, usually the nearer of the two, was painted over, and a plume showed as a hole in the snowfall.
Shader "BWM/SnowFall"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.93, 0.96, 1, 1)
        // What Winter Walk sets on each material every frame (SnowFall.cs). They are declared here and kept in the per-material
        // block below because the pack has TWO materials of this shader (the near flakes' and the far snow's): left outside
        // it, the game's batcher took them for values shared by both and drew every flake with the far set's (2026-12-21:
        // no flake near the eye at all, and none in a lamp's light).
        [HideInInspector] _FlakeInfo ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeCam ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeLook ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeBox ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeSize ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeLamp ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeTune ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeFar ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeFarBox ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeHalo ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeHaloAir ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FlakeDrift ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] [NoScaleOffset] _FlakePos ("", 2D) = "black" {}
        [HideInInspector] [NoScaleOffset] _FlakeVel ("", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }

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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "BwmSunShadowKeywords.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BwmSunShadow.hlsl"
            #include "BwmLamps.hlsl"
            #include "BwmGlow.hlsl"
            #include "BwmAirLight.hlsl"
            #include "BwmFlakes.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float4 _FlakeInfo;      // x: texels a row, y: how many flakes are shown, z: the box's half width (m), w: the "shutter" (s)
                float4 _FlakeCam;       // xyz: the camera's speed (m/s), w: how much of the snow shows (0..1: under a roof none)
                float4 _FlakeLook;      // x: the kind of snow (-1 crystals .. 1 clumps), y: opacity, z: the near fade (m), w: the blizzard (0..1)
                float4 _FlakeBox;       // xyz: the box's middle, w: its half height (m)
                float4 _FlakeSize;      // x: the size near the eye (scale), y: the size from z metres on, w: the out-of-focus blur's growth
                float4 _FlakeLamp;      // x: the lamps' light on a flake (twice the snow's on the ground), y: the Christmas lights', z: the real lights', w: how far it is night (0..1)
                float4 _FlakeTune;      // x: plates (0..1), y: the glitter towards the sun, z: how much thicker the snow is in a front (0..1), w: 1 the smallest flakes are a pixel's radius and a cone, 0 as before 2026-12-21 (0.6 px, a soft disc)
                float4 _FlakeFar;       // x: 1 for the far set; y, z: the near box's half width and half height (m); w: how many flakes each far one stands for (its gain)
                float4 _FlakeFarBox;    // xyz: the near box's middle (the far set)
                float4 _FlakeHalo;      // x: how many flakes of each lamp's ball show, y: the ball's radius (m), z: how much they show (0..1), w: how many flakes each stands for from 25 m on (its gain)
                float4 _FlakeHaloAir;   // xz: how far the wind has carried the air, brought within the ball's cube
                float4 _FlakeDrift;     // x: how hard the spindrift blows (0..1), y: the first flake that is a grain of it, z: how many are
            CBUFFER_END

            TEXTURE2D(_FlakePos);
            TEXTURE2D(_FlakeVel);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 corner : TEXCOORD0;
                float2 flake : TEXCOORD1;       // x: the flake's number; y: 0 a simulated flake, 1 + n one of lamp n's ball
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 q : TEXCOORD0;       // along the streak and across it in radii, the streak's half length in radii, and 0 a speck (a cone) .. 1 more than a pixel across (a soft disc)
                half4 colour : COLOR;       // premultiplied
            };

            float3 BwmUnit(float3 v) { return v * rsqrt(max(dot(v, v), 1e-12)); }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.positionCS = float4(0.0, 0.0, -10.0, 1.0);      // (not shown: outside the clip volume)
                uint id = (uint)(v.flake.x + 0.5);
                int slot = (int)(v.flake.y + 0.5) - 1;            // -1: a simulated flake
                bool far = _FlakeFar.x > 0.5;
                bool grain = false;
                float3 wp = float3(0.0, 0.0, 0.0), vel = float3(0.0, 0.0, 0.0);
                float halo = 0.0, grainShow = 1.0;
                BwmFlake f = (BwmFlake)0;
                if (slot >= 0)
                {
                    // one of a lamp's ball: no texel, a place by formula
                    if (_FlakeHalo.z <= 0.001 || (float)id >= _FlakeHalo.x || (float)slot > _BwmLampCount - 0.5) return o;
                    float4 lamp = slot == 0 ? _BwmLampPos0 : slot == 1 ? _BwmLampPos1 : slot == 2 ? _BwmLampPos2 : slot == 3 ? _BwmLampPos3
                                : slot == 4 ? _BwmLampPos4 : slot == 5 ? _BwmLampPos5 : slot == 6 ? _BwmLampPos6 : _BwmLampPos7;
                    float4 col  = slot == 0 ? _BwmLampCol0 : slot == 1 ? _BwmLampCol1 : slot == 2 ? _BwmLampCol2 : slot == 3 ? _BwmLampCol3
                                : slot == 4 ? _BwmLampCol4 : slot == 5 ? _BwmLampCol5 : slot == 6 ? _BwmLampCol6 : _BwmLampCol7;
                    if (col.a > 0.5) return o;      // a lamp under a roof (Winter Walk looks once a walk: SnowFall.LampRoofed)
                    // (its flakes are the lamp's own, by where it stands: by the slot, which is the lamp's rank by distance, two
                    // lamps changing places as a player walks between them would both jump to new flakes)
                    uint seed = ((uint)(int)floor(lamp.x * 7.0) * 73856093u) ^ ((uint)(int)floor(lamp.z * 7.0) * 19349663u);
                    uint hid = id + (seed & 0xFFFFF000u);
                    f = BwmFlakeOf(hid, _FlakeLook.w, _FlakeLook.x);
                    float H = max(_FlakeHalo.y, 1.0);
                    float t = _Time.y, a = f.flutterRate * t + f.phase;
                    float3 r = float3(BwmFlakeHash(hid, 21u), BwmFlakeHash(hid, 22u), BwmFlakeHash(hid, 23u)) * (2.0 * H)
                        + float3(_FlakeHaloAir.x, -f.fall * t, _FlakeHaloAir.z)
                        + (f.flutter / f.flutterRate) * float3(sin(a), 0.0, -cos(0.83 * a + 1.1) / 0.83);      // (the simulation's flutter, summed up)
                    r -= 2.0 * H * floor(r / (2.0 * H));      // round and round in a cube about the lamp
                    r -= H;
                    halo = 1.0 - smoothstep(0.72 * H, H, length(r));      // ... of which only a ball shows
                    wp = lamp.xyz + r - float3(0.0, 0.8, 0.0);            // (hung a little low: what falls through the light)
                    vel = float3(_BwmAirWind.x, -f.fall, _BwmAirWind.z);
                    // not under a roof the grid knows (a porch lamp's ball reaches into the room behind it)
                    if (BwmRoofKnows(wp.xz) && wp.y < BwmRoofAt(wp.xz) - 0.1) return o;
                }
                else
                {
                    if (_FlakeCam.w <= 0.001) return o;
                    grain = !far && _FlakeDrift.x > 0.01 && (float)id >= _FlakeDrift.y && (float)id < _FlakeDrift.y + _FlakeDrift.z;
                    if (!grain && (float)id >= _FlakeInfo.y) return o;
                    uint w = (uint)(_FlakeInfo.x + 0.5);
                    int2 t = int2(id % w, id / w);
                    float4 p = LOAD_TEXTURE2D_LOD(_FlakePos, t, 0);
                    float4 velTexel = LOAD_TEXTURE2D_LOD(_FlakeVel, t, 0);
                    f = BwmFlakeOf(id, _FlakeLook.w, _FlakeLook.x);
                    wp = p.xyz;
                    vel = velTexel.xyz;
                    if (grain)
                    {
                        // a grain shows over ground the grid knows, inside the streams, and not once it has fallen far off a brink
                        float ground = BwmGroundAt(wp.xz);
                        if (ground > -5000.0)
                            grainShow = BwmSnakes(wp.xz, _BwmAirCarried.xz) * min(_FlakeDrift.x * 1.6, 1.0) * (1.0 - smoothstep(3.0, 7.0, wp.y - ground));
                        else grain = false;      // (meanwhile it falls as a flake: BWM/SnowSim)
                        if (!grain && (float)id >= _FlakeInfo.y) return o;
                    }
                }
                float3 toEye = _WorldSpaceCameraPos - wp;
                float dist = max(length(toEye), 1e-3);
                float3 e = toEye / dist;

                // faded at the edges of the box it lives in (where flakes come round again); the far snow and the lamps'
                // balls come in exactly where the near box's flakes go out, so there is neither a gap nor twice the snow.
                // Decided before any light is worked out: a quarter of the flakes live in the box's corners, outside the round fade.
                float across = length(toEye.xz);
                float nearHalf = far ? _FlakeFar.y : _FlakeInfo.z, nearHigh = far ? _FlakeFar.z : _FlakeBox.w, nearY = far ? _FlakeFarBox.y : _FlakeBox.y;
                float nearRound = 1.0 - smoothstep(nearHalf * 0.72, nearHalf * 0.97, across);
                float nearEdge = nearRound * (1.0 - smoothstep(nearHigh * 0.8, nearHigh, abs(wp.y - nearY)));
                float edge;
                if (slot >= 0) edge = halo * (1.0 - nearEdge * _FlakeCam.w) * _FlakeHalo.z;
                else if (far) edge = (1.0 - nearEdge) * (1.0 - smoothstep(_FlakeInfo.z * 0.72, _FlakeInfo.z * 0.97, across)) * (1.0 - smoothstep(_FlakeBox.w * 0.8, _FlakeBox.w, abs(wp.y - _FlakeBox.y))) * _FlakeCam.w;
                else if (grain) edge = nearRound * grainShow * _FlakeCam.w;      // (the box's floor is nothing to a grain: on a slope the ground below the feet is under it)
                else edge = nearEdge * _FlakeCam.w;
                if (edge <= 0.003) return o;

                // its size on the screen: near the eye about as it is, further off larger (a speck a few metres off is a
                // fraction of a pixel and the eye takes in the snow by them), never under a pixel's radius
                float radius = f.size * 0.5 * (far ? _FlakeSize.y : lerp(_FlakeSize.x, _FlakeSize.y, smoothstep(0.6, max(_FlakeSize.z, 0.7), dist)));
                if (grain) radius *= 1.25;
                float pxPerM = _ScreenParams.y * abs(UNITY_MATRIX_P._m11) * 0.5 / dist;
                float speck = saturate(_FlakeTune.w);
                float cover = 1.0, least = lerp(0.6, 1.0, speck), rpx = radius * pxPerM;
                if (rpx < least) { cover = (rpx / least) * (rpx / least); radius = least / pxPerM; }
                float big = lerp(1.0, saturate(rpx - 1.0), speck);
                // (a far flake stands for the many round it that are too small to see singly)
                if (far) cover = min(cover * max(_FlakeFar.w, 1.0), 0.85);
                // (and so does one of a lamp's ball, the further off the more: at the hand-over, 10 m, it is a flake like the others)
                if (slot >= 0) cover = min(cover * lerp(1.0, max(_FlakeHalo.w, 1.0), saturate((dist - 10.0) / 15.0)), 0.85);
                // right before the eye it is out of focus: larger and fainter
                float blur = saturate((0.7 - dist) / 0.55) * _FlakeSize.w;
                radius *= 1.0 + blur;
                cover /= (1.0 + blur) * (1.0 + blur);

                // its streak: how far it crosses the view while the shutter is open, as the camera sees it move
                float3 rel = vel - _FlakeCam.xyz;
                float3 halfway = (rel - e * dot(rel, e)) * (_FlakeInfo.w * (grain ? 0.75 : 0.5));
                float hl = length(halfway);
                float3 up0 = BwmUnit(cross(e, float3(0.31, 1.0, 0.17))), right0 = cross(e, up0);
                float3 ax = hl > 1e-6 ? halfway / hl : up0;
                // a flake is a plate that turns over: where it is more than a pixel across and not a streak, its long side turns
                // about the line of sight and it is thin when seen edge on (the flash below comes as it turns flat to the eye)
                float streaked = saturate(hl / radius);
                float still = big * (1.0 - streaked) * saturate(_FlakeTune.x);
                float turn = _Time.y * f.tumble + f.phase;
                float thin = lerp(1.0, 0.35 + 0.65 * abs(cos(turn)), still);
                float spin = f.phase * 3.0 + _Time.y * (0.37 * f.tumble - 1.5);
                float3 ax0 = up0 * cos(spin) + right0 * sin(spin);
                ax0 *= dot(ax0, ax) < 0.0 ? -1.0 : 1.0;      // (turned to the streak's side first: half way between two opposite ways is no way at all)
                ax = BwmUnit(lerp(ax0, ax, streaked));
                float3 side = BwmUnit(cross(e, ax)) * thin;
                float3 positionWS = wp + ax * (v.corner.x * (hl + radius)) + side * (v.corner.y * radius);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.q = float4(v.corner.x * (hl + radius) / radius, v.corner.y, hl / radius, big);
                cover *= radius / (radius + hl);      // (the same light, spread along the streak)

                float3 colour = float3(0.0, 0.0, 0.0);
                float seen = 1.0;
                if (slot >= 0)
                {
                    // a lamp's ball: the lamps' and the Christmas lights' light only (held for the bloom's sake)
                    colour = _Tint.rgb * min(BwmLampLight(wp, e, 1.0) * _FlakeLamp.x + BwmGlowLight(wp, e, 1.0) * _FlakeLamp.y, 4.0);
                }
                else
                {
                    // light: the sky, the sun (more of it with the sun behind the flake), a face flashing as it turns
                    Light sun = BwmSun(wp);
                    float3 sky = max(SampleSH(float3(0.0, 1.0, 0.0)), 0.0);
                    float behind = dot(-e, sun.direction);      // 1: the flake stands between the eye and the sun
                    const float g = 0.4;
                    float hg = (1.0 - g * g) / pow(abs(1.0 + g * g - 2.0 * g * behind), 1.5);
                    // a second, narrow lobe: within some twenty degrees of the sun the air sparkles
                    float hg2 = min(0.2775 / pow(abs(1.7225 - 1.7 * behind), 1.5), 14.0);
                    float shade = sun.shadowAttenuation;
                    float flash = f.facet * pow(abs(cos(turn)), 96.0) * (0.6 + 0.4 * hg);
                    // (as bright as the light makes it, unclamped, as the thrown snow is: dimmer than the sunlit snow behind, the
                    // game's tone mapping turned near flakes tan)
                    float3 day = sky * 1.0 + sun.color * shade * (0.6 + 0.3 * hg + 0.12 * _FlakeTune.y * hg2 + 2.5 * flash);
                    // (the snow's own cool white at the light's brightness, never the light's hue: under a warm sun flakes were cream)
                    float lum = dot(day, float3(0.3, 0.5, 0.2));
                    colour = _Tint.rgb * lum;
                    if (far)
                    {
                        // by day only: with no light on it a far flake would still hide what is behind it, a speck of ash before
                        // every lit window (the lamps' balls are the far snow of the night)
                        seen = saturate(lum / 0.12);
                    }
                    else if (dist < 14.0)
                    {
                        // (a flake scatters a lamp's light more than the snow on the ground does: twice it. The lamps, the
                        // fireworks and the fires are handed over only while they are lit: no test of the hour is needed.)
                        colour += _Tint.rgb * (BwmLampLight(wp, e, 1.0) * _FlakeLamp.x + BwmGlowLight(wp, e, 1.0) * _FlakeLamp.y);
                        // a torch, a room's lamp through its door, the night-vision light (after dark: a room's lamp has no
                        // shadow and reaches through its walls, which by day would tint the snow round every cabin)
                        if (_FlakeLamp.z * _FlakeLamp.w > 0.002) colour += _Tint.rgb * BwmAirLights(wp, e, 1.0) * (_FlakeLamp.z * _FlakeLamp.w);
                    }
                    // the air is thicker with snow inside a gust's front (the flakes go with the fronts, so none blinks)
                    if (_FlakeLook.w > 0.03) cover *= lerp(1.0, min(BwmGust(wp.xz, _BwmAirCarried.xz, 0.85), 1.8), _FlakeLook.w * saturate(_FlakeTune.z));
                }

                float near = saturate((dist - 0.1) / max(_FlakeLook.z, 0.01));
                float a = saturate(_FlakeLook.y * cover * edge * near * seen);
                // (a flake is mostly clear ice: it hides half the light behind it, or at night flakes before the lamps' pools were
                // dark specks, as of ash)
                o.colour = half4(colour * a, a * 0.5);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // a soft capsule: the distance from the streak's middle line, in radii. A speck at the floor is a cone (over
                // the pixels it sums to the same wherever it lies; 1.35: the cone holds 0.75 of the soft disc's light)
                float x = max(abs(i.q.x) - i.q.z, 0.0);
                float d = sqrt(x * x + i.q.y * i.q.y);
                return i.colour * lerp(saturate(1.0 - d) * 1.35, smoothstep(1.0, 0.3, d), i.q.w);
            }
            ENDHLSL
        }
    }
}
