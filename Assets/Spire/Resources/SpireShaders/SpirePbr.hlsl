// PBR materials (Settings > Picture > PBR materials, keyword _SPIRE_PBR): on top of the painted light comes what a real surface does. The relief of the maps is lit,
// a highlight as wide as the surface is rough (GGX), the sky or the room mirrored in it, stronger at a glancing eye, and metal that takes its colour into the mirror.
// Without the keyword none of this is compiled in, and the picture is exactly the painted one.
#ifndef SPIRE_PBR
#define SPIRE_PBR
#if defined(_SPIRE_PBR)
// relief from how light and dark a picture is, for things that bring no relief of their own
float3 PbrBump(float3 n, float3 w, float h) { float3 a = ddx(w), b = ddy(w), p = cross(b, n), q = cross(n, a); float d = dot(a, p); float3 g = sign(d) * (ddx(h) * p + ddy(h) * q); return normalize(abs(d) * n - g + n * 1e-9); }
// the sky overhead, the light band at the horizon and the ground, as blurred as the surface is rough
float3 PbrSky(float3 d, float rough, float3 air, float3 ground)
{
    float w = lerp(.05, .8, rough); float3 low = lerp(ground, lerp(air, 1, .30), smoothstep(-w, w, d.y)); return lerp(low, lerp(air, float3(.42, .62, .96), .60), smoothstep(0, lerp(.55, 1.2, rough), d.y) * .85);
}
// r the painted light, b the colour, n the form, fine with its relief, sun how strong and what colour the light is, sky what is mirrored (display values), keep how much of all this
float3 Pbr(float3 r, float3 b, float3 n, float3 fine, float3 v, float3 L, float3 sun, float3 sky, float ao, float rough, float metal, float keep)
{
    rough = clamp(rough, .08, 1); float a = rough * rough, a2 = a * a, nl = saturate(dot(fine, L)), nv = saturate(dot(fine, v)) + 1e-3; float3 h = normalize(v + L); float nh = saturate(dot(fine, h)), lh = saturate(dot(L, h));
    float3 col = b * b, f0 = lerp(float3(.04, .04, .04), col, metal);
    float d = nh * nh * (a2 - 1) + 1.0001; float3 f = f0 + (1 - f0) * pow(1 - lh, 5), spec = f * min(a2 / (d * d * max(.1, lh * lh) * (rough * 4 + 2)), 14) * nl * sun;
    float4 c = rough * float4(-1, -.0275, -.572, .022) + float4(1, .0425, 1.04, -.04); float e = min(c.x * c.x, exp2(-9.28 * nv)) * c.x + c.y; float2 k = float2(-1.04, 1.04) * e + c.zw; float hide = saturate(ao * lerp(1, .6, rough) + .15);
    float3 mirror = sky * sky * (f0 * k.x + saturate(k.y)) * hide;
    // the painted light follows the relief, in the sun and in the shade
    float side = dot(fine, L) - dot(n, L), s = max(sun.r, max(sun.g, sun.b)); float3 q = r * (1 + clamp(side * .85 * min(s, 1) + (fine.y - n.y) * .28, -.5, .5)); q *= 1 - metal * .42;
    return lerp(r, sqrt(max(q * q + spec + mirror, 0)), keep);
}
#endif
#endif
