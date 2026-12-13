#ifndef BWM_PRINTS_INCLUDED
#define BWM_PRINTS_INCLUDED
// Footprints pressed into the snow (Winter Walk's SnowSteps, 2026-12-13): a finer window of the snow's height round the
// camera than the tracks' own (1.56 cm texels, 32 m across, R16 in steps of 0.01 mm about 32768), wrapping as that one
// does; without it _BwmPrints is 0. What is drawn is the lower of the two (a print in a trough goes down into it), and the
// snow heaped round a print only where the trough leaves the snow untouched. Include after BwmTrail.hlsl.
TEXTURE2D(_BwmPrintTex); SAMPLER(sampler_BwmPrintTex);
float4 _BwmPrintParams;      // x: texture coordinates per metre; y, z: full strength within y metres of the eye, none beyond z; w: metres per texel
float _BwmPrints;

float BwmPrintRaw(float2 xz)      // metres: below 0 pressed down, above 0 heaped
{
    return (SAMPLE_TEXTURE2D_LOD(_BwmPrintTex, sampler_BwmPrintTex, xz * _BwmPrintParams.x, 0).r * 65535.0 - 32768.0) * 0.00001;
}

// How much of the prints shows this far from the eye (none beyond the window's reach)
float BwmPrintFade(float distance)
{
    return _BwmPrints > 0.5 ? 1.0 - smoothstep(_BwmPrintParams.y, _BwmPrintParams.z, distance) : 0.0;
}

// The snow's surface about the untouched snow (metres): the tracks' trough, and the prints where they go deeper
float BwmSnowSurface(float2 xz, float printFade)
{
    float c = BwmTrailHeight(xz);
    if (printFade <= 0.0) return c;
    float f = BwmPrintRaw(xz) * printFade;
    return f < -0.0001 ? min(c, f) : (f > 0.0001 && c > -0.002 ? max(c, f) : c);
}
#endif
