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
        float4 _SimInfo;      // x: texels a row, y: the step (s), z: the time (s), w: unused
        float4 _SimBox;       // xyz: the box's middle, w: its half width (m)
        float4 _SimBoxY;      // x: its half height (m)
        float4 _SimAir;       // xyz: the wind (m/s), w: how strong its eddies are (m/s)
        float4 _SimFlake;     // x: the blizzard (0..1), y: flutter (scale), z: unused, w: the gust (scales the wind)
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
                float r = _SimBodies[i].w, d = gap + r;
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

        float4 FragVelocity(Varyings i) : SV_Target
        {
            int2 t = int2(i.positionCS.xy);
            uint id = FlakeId(t);
            float4 p = LOAD_TEXTURE2D(_FlakePos, t);
            float4 v = LOAD_TEXTURE2D(_FlakeVel, t);
            BwmFlake f = BwmFlakeOf(id, _SimFlake.x);
            float time = _SimInfo.z;
            float3 air = _SimAir.xyz * _SimFlake.w + BwmFlakeTurbulence(p.xyz, time) * _SimAir.w;
            if (_SimBodyCount > 0.5) air = BodyAir(p.xyz, air, time);
            float a = f.flutterRate * time + f.phase;
            float3 flutter = f.flutter * _SimFlake.y * float3(cos(a), 0.3 * sin(2.0 * a + f.phase), sin(0.83 * a + 1.1));
            float3 target = air + flutter - float3(0.0, f.fall, 0.0);
            float k = 1.0 - exp(-_SimInfo.y / f.tau);
            float3 nv = lerp(v.xyz, target, k);
            if (any(isnan(nv))) nv = float3(0.0, -f.fall, 0.0);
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
            // a flake that meets a player lands on them (Winter Walk keeps the snow on them: SnowCoat)
            bool landed = false;
            if (_SimBodyCount > 0.5)
            {
                int count = (int)(_SimBodyCount + 0.5);
                float3 wp = r + _SimBox.xyz, n;
                for (int i = 0; i < 8; i++) { if (i >= count) break; if (BodyNear(wp, i, n) < 0.0) landed = true; }
            }
            if (landed || r.y < -hh || r.y > hh || any(isnan(r)))
            {
                // out of the floor (or blown out of the top): in again at the other end, somewhere new across the box
                again += 1.0;
                uint s = id * 7919u + (uint)again * 104729u;
                float top = r.y > hh && !landed ? 0.0 : 1.0;
                r.x = (BwmFlakeHash(s, 11u) * 2.0 - 1.0) * hw;
                r.z = (BwmFlakeHash(s, 13u) * 2.0 - 1.0) * hw;
                r.y = top > 0.5 ? hh - BwmFlakeHash(s, 17u) * 0.4 : -hh + BwmFlakeHash(s, 17u) * 0.4;
            }
            // out of a side: in at the other side
            r.x -= 2.0 * hw * floor((r.x + hw) / (2.0 * hw));
            r.z -= 2.0 * hw * floor((r.z + hw) / (2.0 * hw));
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
            BwmFlake f = BwmFlakeOf(FlakeId(t), _SimFlake.x);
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
