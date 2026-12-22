// Falling snow, simulated (Winter Walk's SnowFall, 2026-12-13; BwmFlakes.hlsl says what a flake is). Each pass draws one
// float texture whole, a texel a flake, with Graphics.Blit:
//   0 "Velocity": every flake takes up the air's speed (the wind, its gusts, its eddies) in its own time, falls at its
//     own speed through it and flutters;
//   1 "Position": every flake moves by its new speed; one that leaves the box round the camera comes back in at the other
//     side, and one that falls out of its floor comes back in at the top somewhere new;
//   2, 3 "Start places", "Start speeds": flakes scattered through the box, falling.
// The players are in the air too (2026-12-13, Winter Walk's SnowCoat hands over the nearest eight): a flake that meets a
// player's body lands on it (it comes back in at the top, as one out of the floor does), and a moving body pushes the air:
// ahead of it the air is pushed aside round it, beside it and behind it the air is dragged along, so a skier or a sprinter
// in a snowfall leaves a swirl behind.
//
// 2026-12-21 (the review of the snow in the air):
//  - the eddies travel with the wind (BwmFlakeTurbulenceAt) and are stronger inside a gust's front (BwmGust);
//  - a flake lands on whatever is under it: the roof grid (Winter Walk's SnowRoof: the first solid thing under each 0.8 m
//    of the box) and a "hat" under the roof right over the camera, so no flake is under a roof or in the ground and the
//    snowfall no longer has to be switched off under one (it is seen falling outside from a porch, a coach, the bridge);
//  - the last flakes are grains of spindrift while it blows (_SimDrift): carried by the wind a hand over the ground the
//    grid gives, up a bank and off an eave or a brink, where they are left in the air and come down;
//  - a flake out of the floor or the top comes in at the other end as far in as it went out (in a 0.4 m slab there, a
//    long fall or a dive brought the snow in as level sheets with gaps between);
//  - numbers that are not numbers are caught by their bits (the compiler may fold isnan away) before they are held to a
//    speed, and nothing is divided by a distance of nothing.
// A second set of flakes (the far snow, SnowFall.cs) runs through the same passes with its own material: no players, no
// roofs, no grains.
Shader "BWM/SnowSim"
{
    Properties
    {
        _MainTex ("Unused", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "BwmFlakes.hlsl"

        TEXTURE2D(_FlakePos);
        TEXTURE2D(_FlakeVel);
        float4 _SimInfo;      // x: texels a row, y: the step (s), z: the time (s), w: 1 when the eddies' phases are handed over (_SimPhase...)
        float4 _SimBox;       // xyz: the box's middle, w: its half width (m)
        float4 _SimBoxY;      // x: its half height (m), y: how gusty it is (the fronts' strength), z: 1 when this set asks the roof grid
        float4 _SimAir;       // xyz: the wind (m/s), w: how strong its eddies are (m/s)
        float4 _SimFlake;     // x: the blizzard (0..1), y: flutter (scale), z: the kind of snow (-1 crystals .. 1 clumps), w: the gust (scales the wind)
        float4 _SimPhaseBig, _SimPhaseSmall;      // xyz: the eddies' waves' phases (radians, within a turn)
        float4 _SimDrift;     // x: how hard the spindrift blows (0..1), y: the first flake that is a grain of it, z: how many are
        float4 _SimHat;       // xy: the camera's x, z; z: the underside of the roof over it (far below when none); w: its reach, squared
        float4 _SimHatDir;    // xy: the way the roof goes with the camera (a vehicle's); z, w: how far it reaches ahead and behind (m)
        float4 _SimBodies[8];  // the players: xyz their feet, w their body's radius (m)
        float4 _SimBodyVel[8]; // xyz their speed (m/s), w their height (m)
        float _SimBodyCount;

        // The nearest point of a player's body (a capsule from the feet to the top of the head) and the distance to it
        float BodyNear(float3 p, int i, out float3 n)
        {
            float4 b = _SimBodies[i];
            float r = b.w, h = _SimBodyVel[i].w;
            float y = clamp(p.y, b.y + r, b.y + max(h - r, r));
            float3 d = p - float3(b.x, y, b.z);
            float l = length(d);
            n = l > 1e-4 ? d / l : float3(0.0, 1.0, 0.0);
            return l - r;
        }

        // The air about the players: ahead of a moving body pushed aside round it (as round a cylinder), beside and behind
        // it dragged along with it, stirred in its wake
        float3 BodyAir(float3 p, float3 air, float time)
        {
            int count = (int)(_SimBodyCount + 0.5);
            for (int i = 0; i < 8; i++)
            {
                if (i >= count) break;
                float3 n;
                float gap = BodyNear(p, i, n);
                if (gap > 1.6) continue;
                float3 v = _SimBodyVel[i].xyz;
                float speed = length(v);
                if (speed < 0.3) continue;
                float r = _SimBodies[i].w, d = max(gap + r, 0.05);      // (never divided by nothing: on the capsule's own axis gap + r is 0)
                float drag = exp(-max(gap, 0.0) / 0.35);
                float ahead = dot(v / speed, n);
                // pushed aside ahead (the body's speed along the way out, falling off as (r/d) squared)
                air += n * max(0.0, dot(v - air, n)) * (r * r) / (d * d) * saturate(ahead + 0.3);
                // dragged along beside and behind, and stirred
                float behind = saturate(0.4 - ahead);
                air = lerp(air, v, drag * 0.55 * behind);
                air += BwmFlakeTurbulence(p * 2.3, time * 3.0) * speed * 0.35 * drag * behind;
            }
            return air;
        }

        struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
            return o;
        }

        uint FlakeId(int2 t) { return (uint)t.y * (uint)(_SimInfo.x + 0.5) + (uint)t.x; }

        // A grain of spindrift (while it blows, and for the set that has the roof grid)?
        bool IsGrain(uint id)
        {
            return _SimDrift.x > 0.01 && _SimBoxY.z > 0.5 && (float)id >= _SimDrift.y && (float)id < _SimDrift.y + _SimDrift.z;
        }

        float4 FragVelocity(Varyings i) : SV_Target
        {
            int2 t = int2(i.positionCS.xy);
            uint id = FlakeId(t);
            float4 p = LOAD_TEXTURE2D(_FlakePos, t);
            float4 v = LOAD_TEXTURE2D(_FlakeVel, t);
            BwmFlake f = BwmFlakeOf(id, _SimFlake.x, _SimFlake.z);
            float time = _SimInfo.z;
            // the eddies: carried with the wind, stronger inside a front (an older Winter Walk hands no phases: fixed in the world)
            float3 eddies = _SimInfo.w > 0.5 ? BwmFlakeTurbulenceAt(p.xyz, _SimPhaseBig.xyz, _SimPhaseSmall.xyz) : BwmFlakeTurbulence(p.xyz, time);
            float front = _SimBoxY.y > 0.001 ? BwmGust(p.xz, _BwmAirCarried.xz, _SimBoxY.y) : 1.0;
            float3 air = _SimAir.xyz * _SimFlake.w + eddies * (_SimAir.w * lerp(0.7, 1.4, saturate(front - 0.5)));
            if (_SimBodyCount > 0.5) air = BodyAir(p.xyz, air, time);
            float a = f.flutterRate * time + f.phase;
            float3 flutter = f.flutter * _SimFlake.y * float3(cos(a), 0.3 * sin(2.0 * a + f.phase), sin(0.83 * a + 1.1));
            float3 target = air + flutter - float3(0.0, f.fall, 0.0);
            if (IsGrain(id))
            {
                // spindrift: carried along a little over the ground (slower right at the surface), its height drawn towards
                // its own over the ground under it; where the ground falls away it comes down at 3.5 m/s at most while the
                // wind carries it on (the plume off an eave, a ridge, a brink)
                float ground = BwmGroundAt(p.xz);
                if (ground > -5000.0)
                {
                    float up = BwmGrainHeight(id);
                    float3 along = air * lerp(0.55, 1.0, saturate(up / 0.4));
                    target = float3(along.x + flutter.x * 0.3, clamp((ground + up - p.y) / 0.25, -3.5, 2.0), along.z + flutter.z * 0.3);
                }
            }
            float k = 1.0 - exp(-_SimInfo.y / f.tau);
            float3 nv = lerp(v.xyz, target, k);
            if (AnyIsNaN(nv) || AnyIsInf(nv)) nv = float3(0.0, -f.fall, 0.0);
            nv = clamp(nv, -60.0, 60.0);
            return float4(nv, 0.0);
        }

        float4 FragPosition(Varyings i) : SV_Target
        {
            int2 t = int2(i.positionCS.xy);
            uint id = FlakeId(t);
            float4 p = LOAD_TEXTURE2D(_FlakePos, t);
            float4 v = LOAD_TEXTURE2D(_FlakeVel, t);
            float hw = _SimBox.w, hh = _SimBoxY.x;
            float3 r = p.xyz + v.xyz * _SimInfo.y - _SimBox.xyz;
            float again = p.w;
            bool bad = AnyIsNaN(r) || AnyIsInf(r) || IsNaN(again) || IsInf(again);
            if (bad) { r = float3(0.0, 0.0, 0.0); again = 0.0; }
            // out of a side: in at the other side
            float2 was = r.xz;
            r.x -= 2.0 * hw * floor((r.x + hw) / (2.0 * hw));
            r.z -= 2.0 * hw * floor((r.z + hw) / (2.0 * hw));
            bool wrapped = abs(r.x - was.x) + abs(r.z - was.y) > 0.001;
            float3 wp = r + _SimBox.xyz;

            // a grain of spindrift lives at the surface: it never lands, and the box's floor and top are nothing to it. It
            // is set on the ground where it comes in at a side, and when it is left far over it (a brink higher than a
            // house) or under it (the ground looked at anew; the camera put somewhere else)
            if (IsGrain(id))
            {
                float ground = BwmGroundAt(wp.xz);
                if (ground > -5000.0)
                {
                    float up = BwmGrainHeight(id);
                    if (wrapped || bad || wp.y > ground + up + 7.0 || wp.y < ground - 0.6) { r.y = ground + up - _SimBox.y; again += 1.0; }
                    return float4(_SimBox.xyz + r, again);
                }
            }

            // a flake that meets a player lands on them (Winter Walk keeps the snow on them: SnowCoat)
            bool landed = false;
            if (_SimBodyCount > 0.5)
            {
                int count = (int)(_SimBodyCount + 0.5);
                float3 n;
                for (int b = 0; b < 8; b++) { if (b >= count) break; if (BodyNear(wp, b, n) < 0.0) landed = true; }
            }
            // ... and one that meets a roof or the ground lands on it. Each flake also asks a little aside of where it is,
            // and takes the higher: asked aside only, an eave was no row of 0.8 m steps, but a flake just inside a roof's edge
            // took the ground outside for its own and fell on through the roof, down the inside of the wall.
            if (_SimBoxY.z > 0.5 && _BwmRoof.z > 0.5)
            {
                if (BwmRoofKnows(wp.xz))
                {
                    float2 aside = (float2(BwmFlakeHash(id, 31u), BwmFlakeHash(id, 32u)) - 0.5) * _BwmRoof.x;
                    if (wp.y < max(BwmRoofAt(wp.xz), BwmRoofAt(wp.xz + aside)) - 0.1) landed = true;
                }
                // the hat: under the roof right over the camera (the grid's first second in a new place; a roof that moves
                // with the camera, which the grid cannot follow: a coach, a cabin, a chair's hood)
                float2 d = wp.xz - _SimHat.xy;
                d -= _SimHatDir.xy * clamp(dot(d, _SimHatDir.xy), -_SimHatDir.w, _SimHatDir.z);
                if (dot(d, d) < _SimHat.w && wp.y < _SimHat.z) landed = true;
            }
            if (landed || bad)
            {
                // landed: in again at the top, somewhere new across the box
                again += 1.0;
                uint s = id * 7919u + (uint)again * 104729u;
                r.x = (BwmFlakeHash(s, 11u) * 2.0 - 1.0) * hw;
                r.z = (BwmFlakeHash(s, 13u) * 2.0 - 1.0) * hw;
                r.y = hh - BwmFlakeHash(s, 17u) * 0.4;
            }
            else if (r.y < -hh || r.y >= hh)
            {
                // out of the floor (or blown out of the top): in again at the other end, as far in as it went out, somewhere
                // new across the box
                again += 1.0;
                uint s = id * 7919u + (uint)again * 104729u;
                r.x = (BwmFlakeHash(s, 11u) * 2.0 - 1.0) * hw;
                r.z = (BwmFlakeHash(s, 13u) * 2.0 - 1.0) * hw;
                r.y -= 2.0 * hh * floor((r.y + hh) / (2.0 * hh));
            }
            return float4(_SimBox.xyz + r, again);
        }

        float4 FragStartPlaces(Varyings i) : SV_Target
        {
            int2 t = int2(i.positionCS.xy);
            uint id = FlakeId(t);
            float3 r = float3(BwmFlakeHash(id, 21u) * 2.0 - 1.0, BwmFlakeHash(id, 22u) * 2.0 - 1.0, BwmFlakeHash(id, 23u) * 2.0 - 1.0);
            return float4(_SimBox.xyz + r * float3(_SimBox.w, _SimBoxY.x, _SimBox.w), 0.0);
        }

        float4 FragStartSpeeds(Varyings i) : SV_Target
        {
            int2 t = int2(i.positionCS.xy);
            BwmFlake f = BwmFlakeOf(FlakeId(t), _SimFlake.x, _SimFlake.z);
            return float4(_SimAir.xyz * _SimFlake.w - float3(0.0, f.fall, 0.0), 0.0);
        }
        ENDHLSL

        Pass
        {
            Name "Velocity"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragVelocity
            ENDHLSL
        }
        Pass
        {
            Name "Position"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragPosition
            ENDHLSL
        }
        Pass
        {
            Name "StartPlaces"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragStartPlaces
            ENDHLSL
        }
        Pass
        {
            Name "StartSpeeds"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragStartSpeeds
            ENDHLSL
        }
    }
}
