// Ray tracing (Settings > Effects > Ray tracing, keyword _SPIRE_RT). What the rays of SpireRays.compute found out for every point of the picture: whether the sun reaches it, how open it
// lies, and what it mirrors. The shaders only read it. Without the keyword nothing of this is compiled in.
#ifndef SPIRE_RAY
#define SPIRE_RAY
#if defined(_SPIRE_RT)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
TEXTURE2D(_SpireRays); TEXTURE2D(_SpireMirror); SAMPLER(sampler_SpireMirror);
// The rays start from the middle of a point. At the rim of a thing (smooth edges) the middle can belong to what lies behind it: then the neighbour is asked that lies as deep as this
float2 RaySeen(float4 pos)
{
    int2 p = int2(pos.xy), at = p; float e = abs(LOAD_TEXTURE2D_X_LOD(_CameraDepthTexture, p, 0).r - pos.z);
    if (e > pos.z * .004) { const int2 N[4] = { int2(1, 0), int2(-1, 0), int2(0, 1), int2(0, -1) }; for (int i = 0; i < 4; i++) { float d = abs(LOAD_TEXTURE2D_X_LOD(_CameraDepthTexture, p + N[i], 0).r - pos.z); if (d < e * .5) { e = d; at = p + N[i]; } } }
    return LOAD_TEXTURE2D_LOD(_SpireRays, at, 0).rg;
}
// the mirrored picture (display values) and how sure it is; shift: how the ripples bend it
float4 RayMirror(float4 pos, float2 shift, float rough) { return SAMPLE_TEXTURE2D_LOD(_SpireMirror, sampler_SpireMirror, GetNormalizedScreenSpaceUV(pos) + shift, rough * 4); }
#endif
#endif
