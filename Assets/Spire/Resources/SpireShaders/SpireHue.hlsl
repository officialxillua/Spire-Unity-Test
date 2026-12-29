// The painted colour of what the world is made of. rgb: how a spot differs from the plain colour of the thing (half is no difference), so every house keeps its own colour; a: how rough it is there.
// 0 tower wall, 1 tower floor, 2 tower carving, 3 metal, 4 tower iron, 5 stone, 6 wood, 7 gold, 8 grass, 9 roof, 10 plaster, 11 paving, 12 brick, 13 rock, 14 dirt, 15 the relief of the dirt (rg)
// Needs _SpireMap and its sampler above it: a shader has only so many samplers. (Geo.cs loads them.)
#ifndef SPIRE_HUE
#define SPIRE_HUE
TEXTURE2D_ARRAY(_SpireHue); float _SpireHueOn;
float4 HueAt(float2 u, float layer) { return SAMPLE_TEXTURE2D_ARRAY(_SpireHue, sampler_SpireMap, u, layer); }
float4 HueOn(float3 p, float3 rn, float layer, float size)
{
    float3 k = pow(abs(rn) + 1e-3, 5); k /= k.x + k.y + k.z; p /= size; return HueAt(p.zy, layer) * k.x + HueAt(p.xz, layer) * k.y + HueAt(p.xy, layer) * k.z;
}
// what the colour is multiplied by; the strokes grow quiet far away, as those of the maps do
float3 Hue(float3 p, float3 rn, float3 w, float layer, float size, out float rough)
{
    float4 h;
    if (layer == 9) { float a = round(atan2(rn.x, rn.z) * 2.5464791) / 2.5464791; h = HueAt(float2(p.x * cos(a) - p.z * sin(a), p.y / sqrt(max(1 - rn.y * rn.y, .08))) / size, 9); }
    else if (layer == 13) h = HueOn(p, rn, 13, size) * .7 + HueOn(p + 13.7, rn, 13, size * 3.36) * .3;
    else h = HueOn(p, rn, layer, size);
    rough = (h.a - .5) * .6; return lerp(1, h.rgb * 2, lerp(1, .62, saturate((distance(GetCameraPositionWS(), w) - 25) / 60)));
}
#endif
