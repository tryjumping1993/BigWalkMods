// Include before URP's Lighting.hlsl: our shaders always take URP's cascaded sun-shadow path (why: BwmSunShadow.hlsl,
// which is included after Lighting.hlsl). Unity includes a file only once per pass, so the keyword and the function live
// in two files.
//
// Since 2026-12-21 the shadow is filtered as the game's own surfaces' is. _SHADOWS_SOFT here is a plain #define, not a
// keyword: it asks the pack for no shader variant (the rule in BwmSunShadow.hlsl stands: never URP's shadow
// multi_compiles). With it defined, URP 17's SampleShadowmap picks its filter at run time from _MainLightShadowParams.y,
// which the game's renderer sets whatever the keywords: 4 taps where the level in use has soft shadows at low quality, 9
// at medium, 16 at high, and the one plain tap where the sun's shadows are hard. (Until then our snow took one plain tap
// at every level: a fir's shadow had a soft edge on a game rock and a stair-stepped one on the snow beside it, and snow
// is where every shadow on the island is seen.)
//
// Not in a vertex program: the falling snow, the flakes and the spray ask for the sun's shadow per vertex, up to half a
// million of them a frame, and keep the one tap. A pass that wants the plain tap in its fragment program too defines
// BWM_SUN_SHADOW_PLAIN before including this file.
#ifndef BWM_SUN_SHADOW_KEYWORDS
#define BWM_SUN_SHADOW_KEYWORDS
#define _MAIN_LIGHT_SHADOWS_CASCADE 1
#if !defined(SHADER_STAGE_VERTEX) && !defined(BWM_SUN_SHADOW_PLAIN)
#define _SHADOWS_SOFT 1
#endif
#endif
