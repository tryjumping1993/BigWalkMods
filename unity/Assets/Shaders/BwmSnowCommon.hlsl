// The one snow of the Winter Isle. Every shader that draws snow (the ground, the caps on the game's rocks, our
// trees, props and walls) lights it with these functions and takes its surface from the same generated maps
// (tools/snowtex.py), so a drift on a bough matches the drift under it.
//
// Include it inside a pass, after URP's Lighting.hlsl.
//
// The ground and the rock caps carry the maps on their own materials. Everything else reads them as globals,
// which the Winter Walk plugin sets from the island's materials once the island is loaded (_BwmSnowMaps is 1
// from then on); until then, and in the editor, such snow is drawn smooth.
//
// 2026-12-21 (the user: "the snow and fire effects can be made much more striking and believable"), new here:
//  - glints remade (BwmGlintAt, BwmGlintLit): one flake a cell of a lattice laid from above, drawn as a point about a
//    pixel across at any distance, each with a facet of its own that flashes when it mirrors a light into the eye; any
//    light can fire them (the sun here; the lamps, Christmas lights and fireworks in BwmSnowLights.hlsl);
//  - the sun on snow by colour (BwmSnowSun): blue reaches further round the terminator and across a shadow's edge
//    than red, as light that has passed through snow does;
//  - shade that keeps the relief (BwmSnowSkyReach): less of the sky reaches a trough;
//  - one mirror for every state of snow (BwmSnowMirror): Fresnel-weighted, its width the snow's roughness;
//  - a storm's shade is grey, not blue (BwmShadeTint);
//  - whole-number hashes (BwmPcg3, BwmHash21i): the same 2 km from the world's origin as at it.
// Each has a live strength (_BwmSnowTune..., set by Winter Walk's SnowLook.cs; unset, as in the editor or in a pack
// loaded before the plugin, every one reads as 1).
//
// 2026-12-21, the second part (snow on things: roofs, props, rocks, trees, players), new here:      // (snow-things)
//  - BwmSnowOn mirrors the sun as the ground does (BwmSnowMirror, where it had a faint sheen): a drift is as bright as
//    the ground beside it looking towards a low sun;
//  - BwmSnowOnWith: the same snow for a shader that wants more of it: the pixel's size handed in (so the call can sit
//    in a branch), thin snow's lining against the sun and the light through it (BwmSnowForward, BwmSnowThrough), the
//    snow's own normal and its flakes handed back (for the lamps' glints, BwmSnowLights.hlsl);
//  - BwmSnowDetailOnLod: the maps' detail read at a given level, for a branch.
// Their live strengths are _BwmThingTune to _BwmThingTune3 (Winter Walk's SnowThings.cs; unset reads as 1).
#ifndef BWM_SNOW_COMMON_INCLUDED
#define BWM_SNOW_COMMON_INCLUDED

TEXTURE2D(_BwmWindNormal); SAMPLER(sampler_BwmWindNormal);
TEXTURE2D(_BwmWindHeight); SAMPLER(sampler_BwmWindHeight);
TEXTURE2D(_BwmGrainNormal); SAMPLER(sampler_BwmGrainNormal);
float _BwmSnowMaps;

// The look's live strengths (SnowLook.cs). A component of 0 is "not set" and reads as 1: BwmTune. (To switch a thing
// off the plugin sends a very small number.)
float4 _BwmSnowTune;       // x glints (all of them); y the sun's mirror; z the sky's mirror; w the relief in shade
float4 _BwmSnowTune2;      // x the lamps' glints; y raking shadows; z powder after snowfall; w the bevel at the snow's edge
float4 _BwmSnowTune3;      // x the blue at the terminator and at a shadow's edge; y the drifts' districts; z the wind map's slip; w grit in old snow
float4 _BwmSnowTune4;      // x how many flakes flash at once; y a glint's size on the screen; z (plainly 0 or 1) 1: the ground's tracks marched by the world's level, as before
// ...and what is plainly 0 when not set:
float4 _BwmSnowSky;        // x: a storm's grey shade, 0 clear .. 1 whiteout; y: 1 when the sky's cubemap has mips; z: 1 for the lights' old hand-over; w: woods darkened from afar, 0..1
float BwmTune(float x) { return x > 0.0 ? x : 1.0; }
// Snow on things (Winter Walk's SnowThings.cs; 0 is "not set" and reads as 1, as above):      // (snow-things)
float4 _BwmThingTune;      // x the lining of thin snow against the sun; y the light through thin snow; z the rim and the lip where snow ends on a thing; w rock caps' thickness
float4 _BwmThingTune2;     // x icicles as ice; y the light through the firs' needles; z dressed stone's relief; w wet where the snow has just gone
float4 _BwmThingTune3;     // x the skirt of snow at a trunk's foot; y faces turned south losing their snow first; z the shade where a clump on a player thins into the wool; w the sun's mirror on things' snow (times the ground's, _BwmSnowTune.y)

float BwmHash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float3 BwmHash33(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

float BwmValueNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = BwmHash21(i), b = BwmHash21(i + float2(1, 0)), c = BwmHash21(i + float2(0, 1)), d = BwmHash21(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

// Hashes in whole numbers. BwmHash21 above multiplies a lattice point by 456.21: a kilometre or two from the world's
// origin, at a noise scale of a few cells a metre, the product is in the millions, where a float has steps of a quarter
// to four and frac() has four, two or one value left (worked out 2026-12-21: at -1300, -1300 the grit's noise was 0
// everywhere, the sun cups' lattice repeated in rows). These give the same numbers anywhere. p: a lattice point.
float BwmHash21i(float2 p)
{
    uint2 x = uint2(int2(p));
    uint2 q = 1103515245u * ((x >> 1u) ^ x.yx);
    uint n = 1103515245u * (q.x ^ (q.y >> 3u));
    return (float)(n >> 8u) * (1.0 / 16777216.0);
}
uint3 BwmPcg3(uint3 v)
{
    v = v * 1664525u + 1013904223u;
    v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    v ^= v >> 16u;
    v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    return v;
}
// Three numbers 0..1 for a lattice cell (whole numbers) and a salt (a whole number)
float3 BwmCellRandom(float2 cell, float salt)
{
    uint3 h = BwmPcg3(uint3(int3(float3(cell.x, cell.y, salt))));
    return float3(h >> 8u) * (1.0 / 16777216.0);
}

// What the maps say about the snow's surface at a point
struct BwmSnowDetail
{
    float2 tilt;      // how the surface leans, to add to the normal's x and z
    float cavity;     // 0 in a trough between the wind's ridges, 0.5 level, 1 on a crest
    float flats;      // 1 on scoured, rippled wind crust
};

// The surface of snow lying on something that is not the ground: the same maps laid from above at a smaller
// size (a bough or a cap is a metre or two across), shifted with height so stacked boughs do not repeat
BwmSnowDetail BwmSnowDetailOn(float3 positionWS, float viewDistance, float tile)
{
    float2 uv = (positionWS.xz + positionWS.y * float2(0.37, 0.61)) / tile;
    float3 windN = UnpackNormal(SAMPLE_TEXTURE2D(_BwmWindNormal, sampler_BwmWindNormal, uv));
    float3 windH = SAMPLE_TEXTURE2D(_BwmWindHeight, sampler_BwmWindHeight, uv).rgb;
    // (the crust map spans 3.2 m: tools/snowtex.py)
    float3 grainN = UnpackNormal(SAMPLE_TEXTURE2D(_BwmGrainNormal, sampler_BwmGrainNormal, uv * (tile / 3.2)));
    BwmSnowDetail d;
    d.tilt = (windN.xy + grainN.xy * saturate(1.0 - viewDistance / 10.0)) * _BwmSnowMaps;
    d.cavity = lerp(0.5, windH.g, _BwmSnowMaps);
    d.flats = windH.b * _BwmSnowMaps;
    return d;
}

// Snow is not one white: faintly bluer and greyer crusts, warmer fresh patches; the troughs between the wind's
// ridges a little bluer and darker, their crests brightest; scoured flats a touch greyer than fresh snow
float3 BwmSnowAlbedo(float3 snowColor, float3 positionWS, float cavity, float flats)
{
    float crust = BwmValueNoise(positionWS.xz * 0.07 + 3.0) * 0.6 + BwmValueNoise(positionWS.xz * 0.35 + 9.0) * 0.4;
    float3 albedo = snowColor * lerp(float3(0.9, 0.93, 0.98), float3(1.0, 1.0, 1.0), smoothstep(0.25, 0.75, crust));
    return albedo * lerp(float3(0.86, 0.91, 0.99), float3(1.0, 1.0, 1.0), smoothstep(0.2, 0.6, cavity)) * (1.0 - 0.04 * flats);
}

// A low sun leaves the troughs between the wind's ridges in shade (by the maps' cavity, which has no direction: the
// ground has the ridges' real shadows instead, from a map of their horizons, where its material carries one)
float BwmSnowTroughs(float3 sunDirection, float cavity, float relief)
{
    return lerp(1.0, smoothstep(0.1, 0.5, cavity), (1.0 - saturate(sunDirection.y * 1.5)) * 0.5 * relief);
}

// Wrapped diffuse keeps slopes facing away from the sun soft; a low sun leaves the troughs in shade
float BwmSnowLight(float3 n, float3 sunDirection, float cavity, float relief)
{
    float lit = saturate(dot(n, sunDirection) * 0.82 + 0.18);
    return lit * BwmSnowTroughs(sunDirection, cavity, relief);
}

// The sun on snow, by colour (2026-12-21). Light that has travelled through snow has lost its red: a shadow's edge on
// snow is not a grey ramp but goes from white through a clear light blue, and so does the terminator of every drift.
// So blue is wrapped further round the terminator than red (facing the sun it is BwmSnowLight's one curve for all
// three: the user chose "bright white snow in sun, blue in shade", and a spread everywhere tinted sunlit flats), and
// reaches further across a shadow's edge. 'shadow': the sun's shadow there, 1 in full sun.
float3 BwmSnowSun(float3 n, float3 toSun, float shadow)
{
    float blue = saturate(BwmTune(_BwmSnowTune3.x));
    float towards = dot(n, toSun), grey = saturate(towards * 0.82 + 0.18);
    float3 wrap = lerp(float3(0.22, 0.22, 0.22), float3(0.16, 0.22, 0.32), blue);
    float3 lit = lerp(saturate((towards + wrap) / (1.0 + wrap)), float3(grey, grey, grey), smoothstep(0.05, 0.4, towards));
    float inSun = saturate(shadow);
    return lit * pow(float3(inSun, inSun, inSun), lerp(float3(1.0, 1.0, 1.0), float3(1.0, 0.8, 0.6), blue));
}

// How much daylight there is: 1 by day, 0 in the dead of night, read from the sky's own light. The game's sky gives no
// light at all between about 23 h and 1 h and its nights are black (players, 2026-11-24: the island's night was "way too
// bright"): every constant light term of ours is scaled by this, so nothing of ours glows after dark but its lamps.
float BwmDaylight()
{
    float3 sky = max(SampleSH(float3(0.0, 1.0, 0.0)), 0.0);
    return saturate(dot(sky, float3(0.3, 0.5, 0.2)) / 0.3);
}

// The sky's light on a shaded surface plus a little that is always there by day (shade under an open sky is never
// black), none of it at night
float3 BwmShadeLight(float3 ambient, float always)
{
    return ambient * 1.1 + always * BwmDaylight();
}

// A shade colour as the weather has it. The blue of shade is the blue of a clear sky; in a blizzard the sky is grey and
// nearly all the snow's light is shade, so the fixed blue laid a blue cast over what should be a whiteout (2026-12-21,
// by the code). Winter Walk says how much of a storm there is (_BwmSnowSky.x, 0 when not set).
float3 BwmShadeTint(float3 shadeColor)
{
    return lerp(shadeColor, float3(0.80, 0.84, 0.90), saturate(_BwmSnowSky.x));
}

// Unlit snow goes blue instead of black, as it does under an open sky
float3 BwmSnowShade(float3 shadeColor, float3 ambient)
{
    return BwmShadeTint(shadeColor) * BwmShadeLight(ambient, 0.18);
}

// How much of the sky's light reaches a point of the snow: less in a trough between the wind's ridges, and what does
// has bounced off snow on the way, which takes the red out first (so troughs go a fifth darker in red, a tenth in blue,
// and level snow is as it was). Multiply the shade by it: under cloud, in shadow and at dusk the sky is the only light,
// and until 2026-12-21 the shade carried none of the surface. cavity as the maps give it: 0 trough, 0.5 level, 1 crest.
float3 BwmSnowSkyReach(float cavity, float amount)
{
    float open = lerp(1.0, smoothstep(0.02, 0.55, cavity), saturate(amount));
    return open / (1.0 - float3(0.55, 0.68, 0.84) * (1.0 - open));
}

// A soft sheen where the surface mirrors the sun, strongest on wind crust
float BwmSnowSheen(float3 n, float3 v, float3 sunDirection, float flats)
{
    return pow(saturate(dot(n, normalize(sunDirection + v))), 48.0) * (0.05 + 0.15 * flats);
}

// Snow's mirror (2026-12-21): 2 % head-on and most of the light at a grazing angle, so looking across a snowfield
// towards a low sun there is a broad bright path, and looking down at noon nothing. One lobe for every state of snow,
// its width the roughness: 0.68 loose powder, 0.45 wind crust, 0.30 old wet snow, 0.14 bare ice. Times the light's
// colour, its shadow and a strength (the ground: 0.2).
float BwmSnowMirror(float3 n, float3 v, float3 toLight, float rough)
{
    float3 h = toLight + v;
    h *= rsqrt(max(dot(h, h), 1e-6));
    float nh = saturate(dot(n, h)), nv = max(dot(n, v), 0.12), lh = saturate(dot(toLight, h));
    float a2 = rough * rough;
    a2 *= a2;
    float spread = nh * nh * (a2 - 1.0) + 1.0;
    float lobe = a2 / (3.14159265 * spread * spread + 1e-6);      // (how many facets mirror this way)
    float glance = 0.02 + 0.98 * pow(1.0 - lh, 5.0);              // (how much a facet mirrors at this angle)
    return min(lobe * glance * 0.25 / nv, 4.0) * saturate(dot(n, toLight) * 4.0);
}

// ---- Glints ----
// A sparkle is one flake whose facet mirrors a light into the eye. So: a lattice over the ground from above, its cells
// as large as a pixel needs (two octaves, cross-faded by the pixel's size on the ground); one flake a cell, at a place of
// its own in it, drawn as a round point about a pixel across on the screen (a disc on the ground would be a dash at a
// grazing angle); a facet of its own for each flake, anywhere on the sphere but likelier along the surface's normal. It
// flashes for a light when the half vector between light and eye lies within a small cap about the facet: flakes flash
// all round the viewer, most between the eye and the light (a path of glitter towards a low sun, and towards a lantern),
// and walking changes the half vector, so they go on and off: the twinkle comes from the geometry, there is no clock in
// it. Near flakes are rare and very bright; with distance each cell stands for more flakes, so more are lit and each is
// dimmer. Each flake has a faint colour of its own (ice splits the light).
// (Until 2026-12-21 a glint was a ball in a 3D cell of 1.43 cm: on level ground the height decided whether there were
// any at all, none at the summit's 600.5 m, and beyond a few metres every pixel picked one cell of many, which is noise.)
struct BwmGlint
{
    float3 m0, m1;         // the facets of the two octaves' flakes at this pixel
    float3 tint0, tint1;   // each flake's own colour
    float2 k;              // each octave's strength here: the point's shape, the cross-fade, the brightness, the distance
    float2 w;              // how far (1 - cos) the half vector may lie from the facet and still flash
};

// fromEye: the point less the camera's place (the ground interpolates it from its vertices: small numbers, exact where
// a world position 2 km from the origin has steps of a quarter of a millimetre); pixelX, pixelY: ddx and ddy of its xz,
// TAKEN BY THE CALLER outside any branch; amount: 0 none (2.4 the island's snow); reach: metres; density: 1 the island's
// ordinary snow, more for fresh powder, less for old snow
BwmGlint BwmGlintAt(float3 fromEye, float2 pixelX, float2 pixelY, float3 n, float viewDistance, float amount, float reach, float density)
{
    BwmGlint g = (BwmGlint)0;
    float fade = saturate((reach - viewDistance) / (0.4 * reach));
    float det = pixelX.x * pixelY.y - pixelX.y * pixelY.x;
    if (fade * amount * density > 0.0 && abs(det) >= 1e-14)      // (not edge-on, nor an upright face: no lattice from above there)
    {
        float foot = max(max(length(pixelX), length(pixelY)), 1e-6);       // a pixel's longer side on the ground
        const float Finest = 0.004;
        float lod = max(log2(foot * 3.0 / Finest), 0.0), level0 = floor(lod), blend = lod - level0;
        [unroll] for (int o = 0; o < 2; o++)
        {
            float level = level0 + o, size = Finest * exp2(level);
            // the lattice is the world's; this point's place in it is the eye's own cell plus the cells from the eye
            float2 eyeAt = _WorldSpaceCameraPos.xz / size, eyeCell = floor(eyeAt);
            float2 at = (eyeAt - eyeCell) + fromEye.xz / size, inCell = floor(at);
            float2 cell = eyeCell + inCell;
            float3 r1 = BwmCellRandom(cell, level * 2.0), r2 = BwmCellRandom(cell, level * 2.0 + 1.0);
            float2 to = (0.5 + (r1.xy - 0.5) * 0.3 - (at - inCell)) * size;                                       // to the flake, in metres
            float2 px = float2(to.x * pixelY.y - to.y * pixelY.x, to.y * pixelX.x - to.x * pixelX.y) / det;      // ...and in pixels
            float spot = saturate(1.3 * BwmTune(_BwmSnowTune4.y) - length(px));
            spot *= spot;                                                                                         // a point a pixel across
            float cy = 1.0 - 2.0 * r2.x, sy = sqrt(saturate(1.0 - cy * cy)), a = r2.y * 6.2831853;
            float3 m = normalize(n * 0.55 + float3(sy * cos(a), cy, sy * sin(a)));                                // (never shorter than 0.45)
            float wide = clamp(0.0035 * density * BwmTune(_BwmSnowTune4.x) * exp2(level), 1e-4, 0.22);
            float bright = amount * 4.0 * exp2(-0.5 * level) * fade * (o == 0 ? 1.0 - blend : blend) * spot;
            float3 tint = lerp(float3(1, 1, 1), saturate(abs(frac(r1.z + float3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0) * 1.5, 0.3);
            if (o == 0) { g.m0 = m; g.tint0 = tint; g.k.x = bright; g.w.x = wide; }
            else        { g.m1 = m; g.tint1 = tint; g.k.y = bright; g.w.y = wide; }
        }
    }
    return g;
}

// What one light makes of them: times the light's colour as it reaches the surface (and its shadow, and how the
// surface faces it). toLight: unit, from the surface.
float3 BwmGlintLit(BwmGlint g, float3 v, float3 toLight)
{
    float3 h = toLight + v;
    h *= rsqrt(max(dot(h, h), 1e-6));
    float2 cap = max(g.w, 1e-4);      // (a point with no flakes has a cap of 0 and a strength of 0: no 0 / 0)
    float2 on = smoothstep(1.0 - cap, 1.0 - 0.45 * cap, float2(dot(g.m0, h), dot(g.m1, h)));
    return g.tint0 * (g.k.x * on.x) + g.tint1 * (g.k.y * on.y);      // (straight-line code: it is called inside the lights' loops)
}

// The glints of snow lying on a thing (not the ground, which has its own more exact form): set up from the world
// position's own derivatives. Fragment programs only; call it OUTSIDE any branch that depends on the pixel.
BwmGlint BwmSnowGlintOn(float3 positionWS, float3 n, float viewDistance, float amount, float reach)
{
    float2 pixelX = ddx(positionWS.xz), pixelY = ddy(positionWS.xz);
    return BwmGlintAt(positionWS - _WorldSpaceCameraPos, pixelX, pixelY, n, viewDistance, amount * BwmTune(_BwmSnowTune.x), reach * 1.35, 1.0);
}

// The sun's glints on such snow: times the sun's colour and shadow. ('scale' is no longer read: the cells are as
// large as the pixel needs.)
float3 BwmSnowGlints3(float3 positionWS, float3 n, float3 v, float3 sunDirection, float viewDistance, float amount, float reach)
{
    BwmGlint g = BwmSnowGlintOn(positionWS, n, viewDistance, amount, reach);
    return min(BwmGlintLit(g, v, sunDirection) * saturate(dot(n, sunDirection) * 4.0), 12.0);
}
float BwmSnowGlints(float3 positionWS, float3 n, float3 v, float3 sunDirection, float viewDistance, float scale, float amount, float reach)
{
    return dot(BwmSnowGlints3(positionWS, n, v, sunDirection, viewDistance, amount, reach), float3(0.3333, 0.3333, 0.3333));
}

// Melting snow glistens: a sharp highlight towards the sun, on top of its colour (wet snow is also a little greyer:
// times (1 - 0.06 wet))
float3 BwmWetGlint(float3 n, float3 v, float3 sunDirection, float3 sunColor, float sunShadow, float wet)
{
    if (wet <= 0.001) return float3(0, 0, 0);
    float spec = pow(saturate(dot(reflect(-sunDirection, n), v)), 90.0);
    return sunColor * (spec * 0.55 + 0.025) * wet * sunShadow;
}

// ---- Snow lying on something (not the ground, which mixes in paths, rock and earth as it goes) ----

// The maps' detail read at a level the caller works out, so the call can sit in a real branch (a plain sample asks      // (snow-things)
// for screen derivatives, and the compiler then runs both sides of the branch for every pixel: on the firs, whose
// cards are mostly needles, that was three texture reads a pixel thrown away). 'foot': metres a pixel spans there,
// the longer way (from ddx and ddy of the world position, TAKEN OUTSIDE the branch).
BwmSnowDetail BwmSnowDetailOnLod(float3 positionWS, float viewDistance, float tile, float foot)
{
    float2 uv = (positionWS.xz + positionWS.y * float2(0.37, 0.61)) / tile;
    float lod = max(log2(max(foot * (2048.0 / tile), 1e-3)) - 0.5, 0.0);      // (the maps are 2048 px a tile; half a level sharper, since 'foot' is the longer way)
    float3 windN = UnpackNormal(SAMPLE_TEXTURE2D_LOD(_BwmWindNormal, sampler_BwmWindNormal, uv, lod));
    float3 windH = SAMPLE_TEXTURE2D_LOD(_BwmWindHeight, sampler_BwmWindHeight, uv, lod).rgb;
    float2 grain = float2(0.0, 0.0);
    if (viewDistance < 10.0)      // (the crust map spans 3.2 m: tools/snowtex.py)
        grain = UnpackNormal(SAMPLE_TEXTURE2D_LOD(_BwmGrainNormal, sampler_BwmGrainNormal, uv * (tile / 3.2), lod)).xy * saturate(1.0 - viewDistance / 10.0);
    BwmSnowDetail d;
    d.tilt = (windN.xy + grain) * _BwmSnowMaps;
    d.cavity = lerp(0.5, windH.g, _BwmSnowMaps);
    d.flats = windH.b * _BwmSnowMaps;
    return d;
}

// Snow scatters light forwards: seen towards the sun, a rim of snow is far brighter than the same snow with the sun      // (snow-things)
// behind the eye (a loaded bough against a low sun is lined with light). 0 with the sun behind the eye and on snow
// seen square on, 1 on a rim seen straight against the sun. For THIN snow only (a bough's load, a cap's lip, the snow
// on a player): on deep level snow the eye's ray is always at a grazing angle, and the same term was a glare over
// the whole field, which the mirror (BwmSnowMirror) already is.
float BwmSnowForward(float3 n, float3 v, float3 sunDirection)
{
    float towards = saturate(dot(-v, sunDirection)), edge = 1.0 - saturate(dot(n, v));
    float t2 = towards * towards, e2 = edge * edge;
    return t2 * t2 * towards * e2 * e2 * saturate(dot(n, sunDirection) * 0.5 + 0.5);
}

// ...and thin snow turned from the sun is lit through: a little all round, most looking towards the sun (the far      // (snow-things)
// side of a bough's load glows, where it was plain shade). Times the snow's colour, the sun's and its shadow.
float3 BwmSnowThrough(float3 n, float3 v, float3 sunDirection)
{
    float behind = saturate(-dot(n, sunDirection)), towards = saturate(dot(-v, sunDirection));
    return float3(0.78, 0.89, 1.0) * (behind * (0.10 + 0.55 * towards * towards * towards));      // (what comes through has lost its red)
}

// Lit snow lying on something: colour from the surface's own normal n, with the maps' detail added by how much it
// faces up. occlusion darkens the shade where the snow is tucked inside something (a fir's crown).
// pixelX, pixelY: ddx and ddy of the world position's xz, TAKEN BY THE CALLER outside any branch (the glints' lattice
// is sized by them; nothing in here asks for a derivative, so the call may sit in a branch). thin: 0 deep snow (a
// roof, a drift), 1 a load a hand deep that light gets through and round (a bough's, a cap's lip, a coat).
// ns: the snow's own normal (with the maps' relief), for the caller's lamps; glint: its flakes, for the lamps' glints
// (BwmSnowLights.hlsl).
// (Since 2026-12-21: the sun by colour, the shade keeping the maps' relief, the remade glints; the sun's mirror as the
// ground has it where there was a faint sheen; thin snow's lining and the light through it.)
float3 BwmSnowOnWith(float3 snowColor, float3 shadeColor, float3 positionWS, float3 n, float3 v, float viewDistance,
    BwmSnowDetail detail, float3 sunDirection, float3 sunColor, float sunShadow, float occlusion,
    float2 pixelX, float2 pixelY, float thin, out float3 ns, out BwmGlint glint)
{
    float up = saturate(n.y);
    ns = normalize(n + float3(detail.tilt.x, 0, detail.tilt.y) * up);
    float3 albedo = BwmSnowAlbedo(snowColor, positionWS, detail.cavity, detail.flats);
    float3 lit = BwmSnowSun(ns, sunDirection, sunShadow) * BwmSnowTroughs(sunDirection, detail.cavity, up);
    float3 ambient = SampleSH(ns);
    float3 shade = BwmSnowShade(shadeColor, ambient) * BwmSnowSkyReach(detail.cavity, 0.5 * up * BwmTune(_BwmSnowTune.w));
    float3 color = shade * occlusion + albedo * sunColor * lit;      // sunlight adds to the sky's light
    // the mirror, as the ground's (loose snow to wind crust by the maps' scoured flats): towards a low sun the snow on
    // a roof or a drift is as bright as the ground beside it
    color += sunColor * (sunShadow * BwmSnowMirror(ns, v, sunDirection, lerp(0.68, 0.45, detail.flats)) * 0.2 * BwmTune(_BwmSnowTune.y) * BwmTune(_BwmThingTune3.w) * up);
    glint = BwmGlintAt(positionWS - _WorldSpaceCameraPos, pixelX, pixelY, ns, viewDistance, 2.4 * BwmTune(_BwmSnowTune.x), 22.0 * 1.35, 1.0);
    color += sunColor * ((up * sunShadow) * min(BwmGlintLit(glint, v, sunDirection) * saturate(dot(ns, sunDirection) * 4.0), 12.0));
    color += pow(1.0 - saturate(dot(ns, v)), 4.0) * 0.18 * (ambient + 0.1 * BwmDaylight()) * occlusion;
    // thin snow: lined with light against the sun, and lit through from behind
    color += albedo * sunColor * ((sunShadow * saturate(thin)) * (BwmSnowForward(ns, v, sunDirection) * BwmTune(_BwmThingTune.x) + BwmSnowThrough(ns, v, sunDirection) * BwmTune(_BwmThingTune.y)));
    return color;
}

// ...as it was called before (deep snow; fragment programs only, and OUTSIDE any branch that depends on the pixel:
// it takes the pixel's size itself)
float3 BwmSnowOn(float3 snowColor, float3 shadeColor, float3 positionWS, float3 n, float3 v, float viewDistance,
    BwmSnowDetail detail, float3 sunDirection, float3 sunColor, float sunShadow, float occlusion)
{
    float3 ns;
    BwmGlint glint;
    return BwmSnowOnWith(snowColor, shadeColor, positionWS, n, v, viewDistance, detail, sunDirection, sunColor, sunShadow, occlusion,
        ddx(positionWS.xz), ddy(positionWS.xz), 0.0, ns, glint);
}

#endif
