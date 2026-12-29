// The elements as bodies in space: rolling water with a crest of foam, tongues of fire, strands of wind, lightning, ghost fire.
// uv0: x from the inside of a sweep to its outside, y metres along it, z element, w seed. Colour alpha: how much life is left
Shader "Spire/Solid"
{
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest+40" }
        Pass
        {
            Name "Solid"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            AlphaToMask On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float4 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float4 c : TEXCOORD1; float4 uv : TEXCOORD2; float3 w : TEXCOORD3; };
            V vert(A i) { V o; o.w = i.p.xyz; o.pos = TransformWorldToHClip(o.w); o.n = i.n; o.c = i.c; o.uv = i.uv; return o; }
            float H(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float N(float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1,0)), f.x), lerp(H(i + float2(0,1)), H(i + 1), f.x), f.y); }
            float Rib(float d, float w) { return 1 - smoothstep(w * .4, w, abs(d)); }
            float3 Lin(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
            half4 frag(V i, float face : VFACE) : SV_Target
            {
                int e = (int)(i.uv.z + .5); float x = i.uv.x, y = i.uv.y, s = i.uv.w, t = _Time.y, life = i.c.a, gone = 1 - life; float3 c = i.c.rgb, v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n); if (dot(n, v) < 0) n = -n;
                float3 l = normalize(_MainLightPosition.xyz); float d = dot(n, l), f = 1 - saturate(dot(n, v)); float3 ink = c * .12 + float3(.03, .015, .07), col; float glow = 0, eat = N(float2(y * 3.1 + s, x * 5)) * .7 + N(float2(y * 8 + s, x * 13)) * .3; float a = life * 1.7 - eat * 1.15 - .10;
                if (e == 0)
                {
                    // water: bands that run with the stroke, light through the thin crest, foam on top
                    float q = x * 4.2 + (N(float2(y * 1.6 - t * 2.2 + s, x * 2.2)) - .5) * 1.7 - t * .6, k = frac(q), bnd = fmod(abs(floor(q)), 3); col = bnd < 1 ? c * float3(.58, .68, .92) : bnd < 2 ? c * float3(.82, .90, 1.02) : lerp(c * 1.12, 1, .25);
                    col *= lerp(.70, 1.14, smoothstep(-.12, .10, d)); col = lerp(col, c * .22 + float3(.02, .02, .09), Rib(min(k, 1 - k), .10) * step(.36, N(float2(y * 2.1, floor(q) * 5.1))) * .75);
                    float foam = smoothstep(.80, .86, x + (N(float2(y * 6 - t * 3, s)) - .5) * .20); col = lerp(col, lerp(float3(.80, .90, 1.05), 1.18, smoothstep(-.1, .1, d)), foam); col += lerp(c, 1, .5) * smoothstep(.55, .95, x) * .22; glow = .10 + foam * .16;
                }
                else if (e == 1 || e == 4)
                {
                    float j = x + (N(float2(y * 4 + s, x * 5 - t * 3.2)) - .5) * .42 + gone * .38 - (1 - f) * .16;
                    if (e == 1) { col = j < .30 ? float3(1.18, 1.10, .86) : j < .56 ? lerp(c, float3(1.15, .92, .42), .55) : j < .84 ? c * 1.04 : c * float3(.70, .36, .38); glow = j < .30 ? .85 : j < .56 ? .55 : j < .84 ? .25 : .05; col = lerp(col, ink, max(Rib(j - .56, .022), Rib(j - .84, .022)) * .5); }
                    else { col = j < .46 ? c * .10 + float3(.03, .015, .06) : j < .64 ? c * .55 : j < .86 ? c * 1.10 : lerp(c, 1, .55); glow = j < .46 ? 0 : j < .64 ? .15 : .55; }
                }
                else if (e == 2) { float q = N(float2(y * 5 - t * 4 + s, x * 9)); col = lerp(lerp(c, 1, .30), 1.12, smoothstep(.45, .6, q)) * lerp(.80, 1.08, smoothstep(-.1, .1, d)); glow = .18; a = life * 1.6 - N(float2(y * 1.1 - t * 1.4 + s, x * 3)) * 1.25; }
                else if (e == 6)
                {
                    // black and red: ink that is torn into hairs along the stroke, an edge that burns
                    float hair = N(float2(y * 1.3 + s, x * 13)), j = x + (N(float2(y * 4.5 + s, x * 4 - t * 2)) - .5) * .15, edge = smoothstep(.86, .90, j) + .75 * Rib(x - .46 - (N(float2(y * 2.3, s)) - .5) * .3, .035) * step(.45, N(float2(y * 1.7 + s, 3))), hot = smoothstep(.94, .98, j); col = float3(.040, .009, .018) + c * .22 * smoothstep(.56, .84, hair) * smoothstep(-.4, .3, d + .1);
                    col = lerp(col, c * float3(.42, .3, .3), smoothstep(.76, .86, j) * .7); col = lerp(col, c * lerp(1.08, .5, gone), edge); col = lerp(col, float3(1.15, .46, .38), hot * .75 * life); a = life * 1.7 - (N(float2(y * 1.2 + s, x * 14)) * .72 + N(float2(y * 6 + s, x * 22)) * .28) * 1.15 - .08; float burn = 1 - smoothstep(.0, .05, a); col = lerp(col, c * .45, burn * .8); glow = max(edge * (.55 + hot * .45), burn * .25) * (.4 + .6 * life);
                }
                else if (e == 7)
                {
                    // black and red: ink that is torn into hairs along the stroke, an edge that burns
                    float hair = N(float2(y * 1.3 + s, x * 13)), j = x + (N(float2(y * 4.5 + s, x * 4 - t * 2)) - .5) * .20, edge = smoothstep(.70, .79, j), hot = smoothstep(.90, .97, j); col = float3(.040, .009, .018) + c * .22 * smoothstep(.56, .84, hair) * smoothstep(-.4, .3, d + .1);
                    col = lerp(col, c * lerp(1.12, .55, gone), edge); col = lerp(col, float3(1.15, .46, .38), hot * .75 * life); a = life * 1.7 - (N(float2(y * 1.2 + s, x * 14)) * .72 + N(float2(y * 6 + s, x * 22)) * .28) * 1.15 - .08; float burn = 1 - smoothstep(.0, .11, a); col = lerp(col, c * 1.1, burn * .9); glow = max(edge * (.55 + hot * .45), burn * .6) * (.4 + .6 * life);
                }
                else if (e == 8)
                {
                    // between ink and blood: half black, red runs into the black along the hairs, a broad edge that burns
                    float hair = N(float2(y * 1.5 + s, x * 11)), j = x + (N(float2(y * 4 + s, x * 4 - t * 2)) - .5) * .20, edge = smoothstep(.785, .855, j), hot = smoothstep(.93, .98, j), run = smoothstep(.34, .80, j + (hair - .5) * .42);
                    col = float3(.034, .007, .014) + c * .20 * smoothstep(.60, .86, hair); col = lerp(col, c * float3(.52, .36, .36), run * .85); float vein = Rib(x - .42 - (N(float2(y * 2.1, s)) - .5) * .34, .045) * step(.42, N(float2(y * 1.6 + s, 3))); edge = max(edge, vein * .8);
                    col = lerp(col, c * lerp(1.10, .52, gone), edge); col = lerp(col, float3(1.15, .44, .36), hot * .75 * life); a = life * 1.7 - (N(float2(y * 1.3 + s, x * 12)) * .70 + N(float2(y * 6 + s, x * 20)) * .30) * 1.15 - .08; float burn = 1 - smoothstep(.0, .07, a); col = lerp(col, c * .75, burn * .85); glow = max(edge * (.52 + hot * .45), burn * .35) * (.4 + .6 * life);
                }
                else { float beat = floor(t * 18); col = lerp(lerp(c, 1, .72), c, smoothstep(.25, .75, f)); glow = 1.0; a = life * 1.5 - step(.72, N(float2(y * 3 + beat * 3.1, x * 4 + s))) * .9; }
                // an ink line round the form, and one where it is torn
                float line_ = e == 3 ? 0 : smoothstep(.70, .82, f) * (e == 1 ? .75 : .9); if (e == 1) col = lerp(col, c * float3(.50, .12, .16), line_); else if (e == 7) { col = lerp(col, c * 1.05, line_ * .9); glow = max(glow, line_ * .5); } else if (e == 8) { line_ = smoothstep(.78, .92, f); col = lerp(col, c * .98, line_ * .85); glow = max(glow, line_ * .40); } else if (e == 6) { line_ = smoothstep(.84, .95, f); col = lerp(col, c * .9, line_ * .8); glow = max(glow, line_ * .3); } else col = lerp(col, ink, line_); if (e < 6) glow *= 1 - line_ * .85;
                float w = max(fwidth(a), 1e-3); if (e == 0) col = lerp(ink, col, smoothstep(.0, .05 + w, a)); clip(a / w + .5);
                return half4(Lin(max(col, 0)) * (1 + glow * 1.5), saturate(a / w + .5));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
