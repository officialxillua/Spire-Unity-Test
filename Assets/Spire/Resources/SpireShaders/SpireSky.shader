// A painted sky: three broad colours, a sun with a wide warm halo, heaps of cloud with a lit and a shaded side, stars where a place has them.
Shader "Spire/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _SpireLow, _SpireMid, _SpireHigh, _SpireRim, _SpireSun, _SpireSky;   // _SpireSky: clouds, stars, colour ribbons, -
            struct V { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.pos = UnityObjectToClipPos(p); o.d = p.xyz; return o; }
            float H(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float N(float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1,0)), f.x), lerp(H(i + float2(0,1)), H(i + 1), f.x), f.y); }
            float F(float2 p) { return N(p) * .52 + N(p * 2.07 + 5.2) * .27 + N(p * 4.3 + 1.7) * .14 + N(p * 8.9) * .07; }
            float4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), s = normalize(_SpireSun.xyz); float y = d.y;
                float3 c = lerp(_SpireLow.rgb, _SpireMid.rgb, smoothstep(-.02, .16, y)); c = lerp(c, _SpireHigh.rgb, smoothstep(.08, .62, y)); c = lerp(c, _SpireLow.rgb * .94, smoothstep(0., -.35, y) * .8);
                float a = saturate(dot(d, s)); c += _SpireRim.rgb * (pow(a, 6) * .22 + pow(a, 40) * .30); c = lerp(c, float3(1.9, 1.75, 1.45), smoothstep(.9972, .9978, a) * _SpireSun.w);
                if (_SpireSky.y > 0 && y > -.1) { float2 g = float2(atan2(d.x, d.z) * 18, y * 34); float2 id = floor(g), f = frac(g) - .5; float h = H(id); float t = saturate(1 - length(f - (float2(H(id + 3.1), H(id + 9.7)) - .5) * .7) * (9 + 22 * h)); c += t * t * step(.62, h) * (.6 + .6 * sin(_Time.y * (1 + 3 * h) + h * 40)) * _SpireSky.y * lerp(_SpireRim.rgb, 1, h) * 1.6; }
                if (_SpireSky.z > 0 && y > 0) { float2 q = d.xz / (y + .35); float w = F(q * 1.3 + _Time.y * .012); float r = smoothstep(.46, .54, w) * (1 - smoothstep(.54, .66, w)); c += _SpireRim.rgb * r * .35 * _SpireSky.z * smoothstep(0, .3, y); }
                if (_SpireSky.x > 0 && y > .005)
                {
                    float2 q = d.xz / (y + .16); q += _Time.y * float2(.006, .004); float2 w = float2(F(q * 1.1), F(q * 1.1 + 9)); float f = F(q * .95 + w * .55);
                    float cover = smoothstep(.530, .560, f), lit = smoothstep(-.01, .035, f - F((q + normalize(s.xz + 1e-4) * .16) * .95 + w * .55)); float edge = smoothstep(.530, .545, f) * (1 - smoothstep(.560, .61, f));
                    float3 k = lerp(lerp(_SpireMid.rgb, float3(.86, .84, 1.0), .55), lerp(float3(1.04, 1.01, .97), _SpireRim.rgb, .18), lit); k = lerp(k, float3(1.12, 1.06, .98), edge * .7); k = lerp(k, _SpireRim.rgb * 1.2, pow(a, 8) * .5);
                    c = lerp(c, k, cover * smoothstep(.01, .16, y) * _SpireSky.x);
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
                #endif
                return float4(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
