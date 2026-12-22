// What fire leaves on the island's own surfaces (2026-12-21; the user: "the snow and fire effects can be made much more
// striking and believable"). Until then burnt things swapped, they did not burn: a fir stood snow-laden and green inside
// its flames and was then a stick in one frame, a house turned charcoal in one frame at 12 s, and the ground under a fire
// was simply thawed heath. Three surfaces ask here, each with one or two calls (the logic is kept out of their own files):
//   - the ground (BWM/Snow): BwmScorchGround chars the bare ground where a fire burnt and melts the snow outward from
//     its middle, BwmScorchGlow adds its bed of coals;
//   - a fir (BWM/Fir): BwmFirBurn chars the needles behind a front that climbs the tree and glows at it, BwmFirBurnClip
//     shrivels them away (every pass that draws to the screen, so the depth agrees);
//   - a building (BWM/Snowy): BwmCharOn creeps char over it with a glowing edge, and fire in the cracks while it burns.
// Winter Walk drives it (FireLights.cs's FireDriver, Dresser.Fire.cs, BuildingFire.cs). Without it every number here is 0
// and nothing is burnt. Self-contained: its own noise, no texture, no gradient taken inside a branch.
#ifndef BWM_BURN_INCLUDED
#define BWM_BURN_INCLUDED

float _BwmFireNow;                         // the fire's clock, seconds (Winter Walk, every frame while anything is burnt)
#define BWM_SCORCH_MOST 16
float4 _BwmScorchA[BWM_SCORCH_MOST];       // x, y: a scorch mark's middle (world x, z); z: the char's radius (m); w: how strong (1; to 0 as the snow comes back, or as it is too far off to be one of the sixteen)
float4 _BwmScorchB[BWM_SCORCH_MOST];       // x: when it was lit (the fire's clock); y: a number of its own; z: how long its flames last (s)
float _BwmScorchCount;                     // how many are set (0: none near)
float4 _BwmBurnTune;                       // x: how bright coals and embers glow (0: 1, under 0: none); y: how fast the melt runs out (0: 1); z, w spare

float BwmBurnHash2(float2 p)
{
    float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}
float BwmBurnNoise2(float2 p)
{
    float2 c = floor(p), f = p - c;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(BwmBurnHash2(c), BwmBurnHash2(c + float2(1.0, 0.0)), f.x), lerp(BwmBurnHash2(c + float2(0.0, 1.0)), BwmBurnHash2(c + float2(1.0, 1.0)), f.x), f.y);
}
float BwmBurnHash3(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}
float BwmBurnNoise3(float3 p)
{
    float3 c = floor(p), f = p - c;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(
        lerp(lerp(BwmBurnHash3(c), BwmBurnHash3(c + float3(1, 0, 0)), f.x), lerp(BwmBurnHash3(c + float3(0, 1, 0)), BwmBurnHash3(c + float3(1, 1, 0)), f.x), f.y),
        lerp(lerp(BwmBurnHash3(c + float3(0, 0, 1)), BwmBurnHash3(c + float3(1, 0, 1)), f.x), lerp(BwmBurnHash3(c + float3(0, 1, 1)), BwmBurnHash3(c + float3(1, 1, 1)), f.x), f.y),
        f.z);
}
float BwmBurnGain() { return _BwmBurnTune.x < -0.5 ? 0.0 : (_BwmBurnTune.x > 0.0 ? _BwmBurnTune.x : 1.0); }

// ---------------------------------------------------------------- the ground

// The ground a fire has scorched. 'earth' is the ground shader's bare ground and 'earthy' how much of it shows; 'patchy'
// its own patch noise (so the char's edge follows the ground's bare patches); 'cov' the snowpack there (BwmCoverAt: z its
// wetness); 'loose': a thing made of snow, which is no ground. Returns x: charred (0..1), y: how hot its coals are (0..1),
// z: melted bare by the fire (0..1).
// The melt runs outward from the fire's middle over four seconds, here, pixel by pixel: the snowpack's own map (8 m a
// point) follows four seconds after the fire and finds the ground already bare. Until 2026-12-21 the map was all there was
// and 19 m of snow went in one step.
float3 BwmScorchGround(float3 positionWS, float patchy, float viewDistance, float loose, float3 cov, inout float3 earth, inout float earthy)
{
    float3 s = float3(0.0, 0.0, 0.0);
    if (loose > 0.5 || _BwmScorchCount < 0.5) return s;
    float pace = _BwmBurnTune.y > 0.0 ? _BwmBurnTune.y : 1.0;
    int count = (int)min(_BwmScorchCount + 0.5, (float)BWM_SCORCH_MOST);
    for (int k = 0; k < count; k++)
    {
        float4 a = _BwmScorchA[k], b = _BwmScorchB[k];
        float2 off = positionWS.xz - a.xy;
        float radius = max(a.z, 0.5);
        float far2 = dot(off, off);
        if (far2 < radius * radius * 10.0 && a.w > 0.0)
        {
            float far = sqrt(far2) / radius;
            float age = _BwmFireNow - b.x;
            // lobes thrown out along the ground, crumbling at the edge
            float rag = far + (patchy - 0.5) * 0.55 + (BwmBurnNoise2(positionWS.xz * 1.9 + b.y * 31.0) - 0.5) * 0.3;
            float front = 2.4 * saturate(age * pace / 4.0);
            // (bare from the fire's first moment to a little after the map has it; then the map alone, which also brings the snow back)
            float melt = (1.0 - smoothstep(front - 0.25, front, rag)) * step(0.0, age) * (1.0 - smoothstep(7.0, 10.0, age * pace)) * saturate(a.w * 4.0);
            float burnt = (1.0 - smoothstep(0.62, 0.95, rag)) * saturate(age * pace / 1.5) * a.w;
            float hot = exp(-max(0.0, age - b.z) / 30.0) * saturate(age / 3.0);      // coals while it burns, dying over a minute and a half after
            s.x = max(s.x, burnt);
            s.y = max(s.y, (1.0 - smoothstep(0.15, 0.7, rag)) * hot * a.w);
            s.z = max(s.z, melt);
        }
    }
    if (s.z > 0.001)
    {
        earthy = max(earthy, s.z);
        earth *= lerp(1.0, 0.62, s.z * (1.0 - saturate(cov.z)));      // wet and dark, as thawing ground is
    }
    if (s.x > 0.001)
    {
        // near-black, with pale flecks of ash (the fine ones only near by: they are 3 cm)
        float ash = smoothstep(0.55, 0.8, BwmBurnNoise2(positionWS.xz * 7.0 + 2.0)) * 0.7
                  + smoothstep(0.7, 0.9, BwmBurnNoise2(positionWS.xz * 31.0)) * 0.3 * saturate(1.6 - viewDistance / 25.0);
        earth = lerp(earth, lerp(float3(0.022, 0.020, 0.018), float3(0.17, 0.16, 0.15), ash * 0.6), s.x);
        earthy = max(earthy, s.x);
    }
    return s;
}

// The bed of coals in the char: light of its own, to add after everything that lights the ground. Cells of orange under a
// dark crust that breathe out of step, brightest at the middle. Where a cell is under a pixel it goes to its mean (as the
// pistes' corduroy does): a 4 cm speck four times white is what the bloom finds from forty metres.
float3 BwmScorchGlow(float3 positionWS, float3 scorch, float viewDistance)
{
    float2 across = fwidth(positionWS.xz);      // (taken before the early return: a gradient may not sit in a branch)
    float amount = scorch.y * scorch.x * BwmBurnGain();
    if (amount <= 0.001) return float3(0.0, 0.0, 0.0);
    float texel = max(across.x, across.y);
    float coarse = saturate(1.5 - texel * 9.0), fine = saturate(1.5 - texel * 27.0);
    float cells = lerp(0.5, BwmBurnNoise2(positionWS.xz * 9.0), coarse) * 0.6 + lerp(0.5, BwmBurnNoise2(positionWS.xz * 27.0 + 3.0), fine) * 0.4;
    float breathe = 0.6 + 0.4 * sin(_Time.y * 2.3 + cells * 12.0 + positionWS.x * 1.7);
    float coal = smoothstep(0.50, 0.78, cells) * breathe, hot = smoothstep(0.8, 0.95, cells) * fine;
    float mean = 0.14 * (1.0 - coarse);      // (from afar: an even dull glow, not a glitter)
    return (float3(1.0, 0.26, 0.04) * ((coal + mean) * 2.6) + float3(1.0, 0.5, 0.12) * (hot * 4.0)) * (amount * saturate(1.0 - viewDistance / 220.0));
}

// ---------------------------------------------------------------- a fir alight

// 'burn' is BWM/Fir's _Burn, which Winter Walk sets on the fir's own renderers as it catches (Dresser.Fire.cs): x when it
// caught and y when it is charred through, on the fire's clock; z its foot's height (world); w 1 / its height (0: not
// alight). How far behind the fire's front a point is, over 0 once it has passed: the front climbs the tree, raggedly.
float BwmFirBehind(float4 burn, float3 positionWS)
{
    float burnt = saturate((_BwmFireNow - burn.x) / max(burn.y - burn.x, 0.5));
    float h01 = saturate((positionWS.y - burn.z) * burn.w);
    float rag = BwmBurnNoise3(positionWS * 1.3 + 7.0) * 0.55 + BwmBurnNoise3(positionWS * 5.1) * 0.45;
    return burnt * 1.25 - (0.5 * h01 + 0.5 * rag);
}

// The cut-out, for every pass that draws to the screen: burnt needles shrivel away in small patches, back towards the
// charred limbs ('uvx' under 0: bark and limbs, which stay)
void BwmFirBurnClip(float4 burn, float3 positionWS, float uvx)
{
    if (burn.w <= 0.0 || uvx < 0.0) return;
    float behind = BwmFirBehind(burn, positionWS);
    if (behind <= 0.05) return;
    clip(0.999 - smoothstep(0.05, 0.5, behind) * (0.2 + 2.0 * BwmBurnNoise3(positionWS * 19.0)));
}

// In the lit pass, once the albedo and the snow are known: the snow goes ahead of the front, the needles char behind it
// and no light comes through them. Returns the light of its own to add at the end: the glowing front, coals in the char.
float3 BwmFirBurn(float4 burn, float3 positionWS, float viewDistance, inout float3 albedo, inout float3 needles, inout float snow)
{
    if (burn.w <= 0.0) return float3(0.0, 0.0, 0.0);
    float behind = BwmFirBehind(burn, positionWS);
    float charred = smoothstep(0.0, 0.12, behind);
    float front = smoothstep(-0.03, 0.02, behind) * (1.0 - smoothstep(0.02, 0.2, behind));
    albedo = lerp(albedo, float3(0.03, 0.027, 0.025) * (0.7 + 0.6 * BwmBurnNoise3(positionWS * 9.0)), charred);
    needles *= 1.0 - charred;
    snow *= 1.0 - smoothstep(-0.3, -0.08, behind);
    float flick = 0.65 + 0.35 * sin(_Time.y * 13.0 + BwmBurnNoise3(positionWS * 3.0) * 40.0);
    float coals = charred * smoothstep(0.62, 0.9, BwmBurnNoise3(positionWS * 29.0 + float3(0.0, _Time.y * 0.15, 0.0))) * saturate(1.6 - viewDistance / 30.0);
    return (float3(1.0, 0.30, 0.04) * (front * 4.0 * flick) + float3(1.0, 0.18, 0.02) * (coals * 1.6)) * BwmBurnGain();
}

// ---------------------------------------------------------------- a building alight

// 'chr' is BWM/Snowy's _Char, which Winter Walk sets on a burning building's own renderers (BuildingFire.cs): x how far
// burnt (0..1), y its flames' strength (0..1), z its foot (world y), w 1 / its height. The char creeps up the walls and
// over the roof in ragged patches with a glowing edge, the snow going ahead of it; charred timber is cracked into blocks
// with fire in the cracks while the flames last (near by only: the cracks are a finger wide). Returns the light to add.
float3 BwmCharOn(float4 chr, float3 positionWS, float viewDistance, inout float3 albedo, inout float snow)
{
    if (chr.x <= 0.001) return float3(0.0, 0.0, 0.0);
    float h01 = saturate((positionWS.y - chr.z) * chr.w);
    float rag = BwmBurnNoise3(positionWS * 0.8 + 3.0) * 0.5 + BwmBurnNoise3(positionWS * 3.3) * 0.3 + BwmBurnNoise3(positionWS * 12.0) * 0.2;
    float behind = chr.x * 1.3 - (0.35 * h01 + 0.65 * rag);
    float charred = smoothstep(0.0, 0.1, behind);
    snow *= 1.0 - smoothstep(-0.25, -0.05, behind);
    albedo = lerp(albedo, albedo * float3(0.05, 0.04, 0.035) + 0.012, charred);
    float front = smoothstep(-0.02, 0.02, behind) * (1.0 - smoothstep(0.02, 0.16, behind));
    float crack = (1.0 - smoothstep(0.0, 0.12, abs(BwmBurnNoise3(positionWS * float3(7.0, 3.0, 7.0)) - 0.5) * 2.0)) * saturate(1.6 - viewDistance / 25.0);
    return (float3(1.0, 0.32, 0.05) * (front * 3.5)
          + float3(1.0, 0.20, 0.02) * (crack * charred * chr.y * 2.2 * (0.6 + 0.4 * sin(_Time.y * 3.0 + rag * 30.0)))) * BwmBurnGain();
}

#endif
