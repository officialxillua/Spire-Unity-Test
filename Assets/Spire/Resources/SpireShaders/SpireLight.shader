// Everything that flashes. uv: across, along, kind, seed. Kinds: 0 soft dot, 1 plain piece, 2 the cut of a blade, 3 star, 4 puff of dust, 5 ring with torn edges, 6 bright needle, 7 card of a petal
Shader "Spire/Light"
{
    Properties { [HideInInspector] _Dst ("Dst", Float) = 1 _Power ("Brightness", Float) = 1 _Near ("Nearer to the eye, metres", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha [_Dst]
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Power, _Near;
            struct A { float4 vertex : POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; };
            V vert(A v) { V o; float3 e = UnityObjectToViewPos(v.vertex.xyz); o.pos = mul(UNITY_MATRIX_P, float4(e, 1)); if (_Near > 0) { float l = length(e); float4 n = mul(UNITY_MATRIX_P, float4(e * max(1 - _Near / max(l, .01), .5), 1)); o.pos.z = n.z / n.w * o.pos.w; } o.c = v.c; o.uv = v.uv; return o; }
            float H(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float N(float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1,0)), f.x), lerp(H(i + float2(0,1)), H(i + 1), f.x), f.y); }
            // ---- the elements, painted: flat tones, an ink line round each of them, foam or tongues at the edge.
            // u.x from the inside of a sweep to its outside, u.y metres along it ----
            float Rib(float d, float w) { return 1 - smoothstep(w * .45, w, abs(d)); }
            float3 Element(int e, float2 u, float life, float seed, float3 c, out float a)
            {
                float t = _Time.y; float3 ink = c * .10 + float3(.03, .015, .07), lit = lerp(c, 1.0, .62), snow = float3(1.22, 1.2, 1.15), col = c; float x = u.x, gone = 1 - life; a = 0;
                if (e == 0 || e == 5)
                {
                    // water: bands that run with the stroke, a scalloped crest of foam (5: the same, standing round a point)
                    float f = u.y * 1.35 - t * 1.5 + seed; x += (N(float2(f * 1.1, seed)) - .5) * .20 + sin(f * 3.3 + seed) * .03; float sc = frac(f * 1.7) * 2 - 1, hump = sqrt(saturate(1 - sc * sc));
                    float xo = .84 + .13 * hump * (.6 + .4 * N(float2(floor(f * 1.7), seed))) - gone * .10, xi = .12 + .22 * N(float2(f * 1.9, 7 + seed)) + gone * gone * .55, b = saturate((x - xi) / max(xo - xi, .02)), w = fwidth(x) * 1.5;
                    float tear = N(float2(f * 2.6, x * 7 + seed)) * .8 + N(float2(f * 7, x * 16)) * .2; a = smoothstep(0, w, xo - x) * smoothstep(0, w, x - xi) * smoothstep(0, .06, life * 1.5 - tear * (1.25 - b * .4));
                    float q = b * 4.4 + (N(float2(f * .8 + 3, b * 2.2)) - .5) * 1.5, i = floor(q), r = q - i, line_ = max(Rib(min(r, 1 - r), .13) * step(.32, N(float2(f * 1.6, i * 5.1))), 0);
                    col = i < 1 ? c * float3(.30, .34, .52) : i < 2 ? c * float3(.62, .70, .86) : i < 3 ? c * 1.06 : lit; col = lerp(col, ink, line_ * .85);
                    float curl = length(float2(sc * .5, (xo - x) * 3.4 - .28)); col = lerp(col, snow, smoothstep(.16, .12, xo - x)); col = lerp(col, ink, Rib(curl - .20, .055) * step(xo - x, .17) * .8); col = lerp(col, ink, max(Rib(xo - x - .012, .028 + w), Rib(x - xi - .012, .026 + w)));
                }
                else if (e == 1 || e == 4)
                {
                    // fire: tongues that lick outwards and are left behind. 4: ghost fire, black inside
                    float f = u.y * 1.15 + t * .9 + seed, g = f + x * .55 + (N(float2(f * 2, t * 2.2)) - .5) * .35, v = frac(g) * 2 - 1, n = N(float2(floor(g) * 3.7, seed)); float g2 = f * 1.9 + x * .8 + 5.3 + (N(float2(f * 3, t * 3)) - .5) * .3, v2 = frac(g2) * 2 - 1;
                    float h1 = (.50 + .50 * n) * pow(saturate(1 - abs(v + .25)), .62), h2 = .62 * pow(saturate(1 - abs(v2)), .7), h = (.24 + .76 * max(h1, h2)) * (1 - gone * gone * .85), w = fwidth(x) * 1.5, y = (x - .04) / max(h, .02); float back = smoothstep(0, w, x - .03 - gone * .30 * N(float2(f * 3, 1)));
                    a = smoothstep(0, w, h - x) * back * smoothstep(0, .08, life * 1.6 - N(float2(f * 3.2, x * 6 - t)) * .9); float j = y + (N(float2(f * 4, x * 5 - t * 2.5)) - .5) * .30;
                    if (e == 1) { col = j < .34 ? float3(1.3, 1.22, 1.02) : j < .56 ? lerp(c, float3(1.25, 1.02, .55), .62) : j < .80 ? c * 1.1 : c * float3(.72, .40, .42); col = lerp(col, ink, max(Rib(j - .56, .035), Rib(j - .80, .035)) * .55); }
                    else col = j < .50 ? c * .07 + float3(.025, .01, .05) : j < .66 ? c * .48 : j < .84 ? c * 1.15 : lit;
                    col = lerp(col, ink, Rib(h - x - .010, .030 + w) * (e == 1 ? 1 : .5));
                }
                else if (e == 2)
                {
                    // wind: loose strands of the brush that come and go
                    float f = u.y * .9 - t * .8 + seed, z = x * 6.5 + sin(f * 2.1 + seed) * .55 + (N(float2(f * 1.4, 2)) - .5) * .9, i = floor(z), r = frac(z) - .5, th = .10 + .30 * N(float2(i * 7.3 + seed, f * .9)); float on = smoothstep(.30, .42, N(float2(f * .75 + i * 3.1, i * 1.7 + seed)) + life * .55 - .28) * smoothstep(0, .10, x) * smoothstep(1, .93, x), w = fwidth(z) * 1.2; th *= saturate(life * 1.6);
                    a = (1 - smoothstep(th - w, th + w * .5, abs(r))) * on; float dark = smoothstep(th - .10 - w, th - .06, abs(r)); col = fmod(abs(i), 3) < 1 ? snow : fmod(abs(i), 3) < 2 ? c * 1.05 : lerp(c, 1, .4); col = lerp(col, ink, dark * .75);
                }
                else
                {
                    // lightning: three broken strokes, new ones every moment
                    float beat = floor(t * 16), best = 9, who = 0; for (int j = 0; j < 3; j++) { float f = u.y * (1.7 + j * .4) + j * 9 + seed, i = floor(f), r = frac(f); float p0 = N(float2(i * 1.3 + beat * 2.7, j * 7 + seed)), p1 = N(float2((i + 1) * 1.3 + beat * 2.7, j * 7 + seed)); float d = abs(x - (.12 + .28 * j + .42 * lerp(p0, p1, r))) * (j == 1 ? .8 : 1.2); if (d < best) { best = d; who = j; } }
                    float th = .085 * saturate(life * 1.5), w = fwidth(x) * 1.3; a = 1 - smoothstep(th - w, th, best); col = best < th * .42 ? snow : best < th * .74 ? c * 1.15 : ink; float mist = N(float2(u.y * 2 + seed, x * 3 - t)); float veil = smoothstep(.55, .62, mist) * smoothstep(0, .15, x) * smoothstep(1, .85, x) * life * .55; if (a < .02) { col = c * .55; } a = max(a, veil);
                }
                return col;
            }
            // a splash of an element seen from the front: spikes of paint thrown out from a blow
            float4 Splash(float2 q, float life, float seed, float3 c, int e)
            {
                float r = length(q), g = atan2(q.y, q.x), n = N(float2(g * 1.9 + seed, seed)) * .5 + N(float2(g * 5.1, seed + 3)) * .5, sp = pow(saturate(sin(g * (e == 0 ? 7 : 9) + n * 7 + seed) * .5 + .5), e == 1 ? 2.2 : 3.2), k = 1 - life, grow = 1 - pow(1 - saturate(k * 1.6 + .25), 3); float R = (.40 + .56 * sp * (.5 + n * .7)) * grow, hole = smoothstep(.25, 1, k) * R * (.9 + .3 * n), w = fwidth(r) * 1.5;
                float a = smoothstep(0, w, R - r) * smoothstep(0, w, r - hole), b = (r - hole) / max(R - hole, .02); float3 ink = c * .10 + float3(.03, .015, .07), col = e == 4 ? (b < .55 ? c * .10 : b < .8 ? c : lerp(c, 1, .6)) : b < .40 ? float3(1.25, 1.22, 1.15) : b < .68 ? lerp(c, 1, .42) : c * .95; col = lerp(col, ink, max(Rib(R - r - .015, .035 + w), Rib(b - .68, .04) * .5)); return float4(col, a);
            }
            float4 frag(V i) : SV_Target
            {
                int k = (int)(i.uv.z + .5); float2 u = i.uv.xy, q = u * 2 - 1; float a = 1, s = i.c.a; float3 c = i.c.rgb;
                if (k == 0) { a = saturate(1 - length(q)); a = a * a * (3 - 2 * a); a *= s; c += a * a * .35; }
                else if (k == 1) a = s;
                else if (k == 2)
                {
                    // hairs of a brush, torn open from the tail as the cut dies: x 0 inside .. 1 edge, y 0 tail .. 1 head
                    float h = N(float2(u.x * 11 + i.uv.w, u.y * 2.2)) * .55 + N(float2(u.x * 31 + i.uv.w * 3, u.y * 4)) * .45, e = smoothstep(.80, .93, u.x) * (1 - smoothstep(.985, 1, u.x));
                    float life = s * 1.35 - (1 - u.y) * .55; float body = smoothstep(0, .10, life - (1 - u.x) * .75 - h * .42 + .12); float edge = e * smoothstep(0, .08, life - .05); a = saturate(max(body * smoothstep(0, .18, u.x), edge));
                    c = lerp(c * float3(.62, .58, .80), c * 1.25, smoothstep(.15, .8, u.x) * .8 + h * .3); c = lerp(c, float3(1.9, 1.85, 1.75), max(edge, smoothstep(.62, .75, u.x) * step(.62, h) * .55)); 
                }
                else if (k == 3) { float2 p = abs(q); float t = saturate(1 - (pow(p.x, .5) + pow(p.y, .5))); a = saturate(t * 4) * s; c = lerp(c, 2, saturate(t * 3 - .6)); }
                else if (k == 4) { float r = length(q), w = N(q * 2.3 + i.uv.w) * .5 + N(q * 5 + i.uv.w) * .2; float b = smoothstep(.0, .06, 1 - r - w * .55 - (1 - s) * .55); a = b * saturate(s * 3) * .92; c *= lerp(float3(.78, .74, .92), 1.06, smoothstep(-.25, .15, q.y * .7 - q.x * .4 + w * .5 - .1)); }
                else if (k == 5) { float x = u.x, h = N(float2(x * 15 + i.uv.w, u.y * 9 + x * 2)) * .6 + N(float2(x * 34 + i.uv.w * 3, u.y * 15)) * .4, e = fwidth(x) * 1.5, gone = 1 - s; float body = smoothstep(0, .07, x - gone * .95 - h * .55 * (1.15 - x)) * smoothstep(1, 1 - e, x); a = body; float3 ink = c * .12 + float3(.03, .015, .06); float3 b = lerp(c * float3(.60, .52, .66), c * 1.1, smoothstep(.35, .7, x)); b = lerp(b, ink, smoothstep(.60, .68, h) * smoothstep(1, .55, x) * .9); b = lerp(b, 1.2, smoothstep(.84, .90, x)); c = lerp(b, ink, smoothstep(.965, .985, x)); a *= saturate(s * 3); }
                else if (k == 6) { float r = 1 - abs(q.x); a = saturate(r * 1.8) * s; c = lerp(c, 2.1, smoothstep(.45, .95, r)); }
                else if (k == 7) { float r = q.x * q.x * 2.2 + q.y * q.y; a = step(r, 1) * s; c *= .86 + .22 * step(0, q.x); }
                else if (k == 14) { float r = length(q), e = fwidth(r) * 1.5; a = 1 - smoothstep(1 - e, 1, r); float3 ink = c * .16 + float3(.02, .01, .05); float3 b = lerp(c, 1.15, smoothstep(.05, .0, length(q - float2(-.25, .3)) - .24)); b = lerp(b, c * .62, smoothstep(.1, .5, dot(q, float2(.5, -.7)))); c = lerp(b, ink, smoothstep(.70 - e, .70, r)); a *= saturate(s * 3); }
                else if (k >= 20) { float4 z = Splash(q, s, i.uv.w, c, k - 20); c = z.rgb; a = z.a; }
                else c = Element(k - 8, u, s, i.uv.w, c, a);
                clip(a - .003); c *= _Power;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
                #endif
                return float4(c, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
