// Ray tracing (Settings > Effects > Ray tracing, keyword _SPIRE_RT). What the rays of SpireRays.compute found out for every point of the picture: whether the sun reaches it, how open it
// lies, and what it mirrors. The shaders only read it. Without the keyword nothing of this is compiled in.
#ifndef SPIRE_RAY
#define SPIRE_RAY
#if defined(_SPIRE_RT)
TEXTURE2D(_SpireRays); TEXTURE2D(_SpireMirror); SAMPLER(sampler_SpireMirror);
float2 RaySeen(float4 pos) { return LOAD_TEXTURE2D_LOD(_SpireRays, uint2(pos.xy), 0).rg; }
// the mirrored picture (display values) and how sure it is; shift: how the ripples bend it
float4 RayMirror(float4 pos, float2 shift, float rough) { return SAMPLE_TEXTURE2D_LOD(_SpireMirror, sampler_SpireMirror, GetNormalizedScreenSpaceUV(pos) + shift, rough * 4); }
#endif
#endif
