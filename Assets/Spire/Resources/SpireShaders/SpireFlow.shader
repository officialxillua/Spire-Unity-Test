// Draws the particles of SpireFlow.compute: drops with an ink rim, flames that cool, blades of wind, sparks of lightning, ghost fire, dust
Shader "Spire/Flow"
{
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
        Pass
        {
            Name "Flow"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Bit { float3 p; float age; float3 v; float life; float4 c; float size; float seed; int kind; float turn; };
            StructuredBuffer<Bit> _Bits;
            struct V { float4 pos : SV_POSITION; float2 q : TEXCOORD0; float4 c : TEXCOORD1; nointerpolation float4 k : TEXCOORD2; };
            V vert(uint id : SV_VertexID)
            {
                V o = (V)0; Bit b = _Bits[id / 6]; o.pos = float4(2, 2, 2, 1); if (b.age >= b.life) return o; uint j = id % 6; float2 q = float2(j == 1 || j == 2 || j == 4 ? 1 : -1, j == 2 || j == 4 || j == 5 ? 1 : -1);
                float u = b.age / b.life, s = b.size; float3 R = UNITY_MATRIX_V[0].xyz, U = UNITY_MATRIX_V[1].xyz, F = UNITY_MATRIX_V[2].xyz, m = b.v - F * dot(b.v, F); float sp = length(m), st = 1;
                if (b.kind == 0) { s *= 1 - u * u * .7; st = 1 + min(sp * .16, 2.4); } else if (b.kind == 8) { s *= .62 * (1 - u * u * .75); st = 1.7 + min(sp * .22, 3); } else if (b.kind == 6) { s *= .34 * (1 - u * u); st = 3.2 + min(sp * .55, 7); } else if (b.kind == 1 || b.kind == 7) { s *= (.55 + sin(min(u * 2.2, 1) * 3.14159) * .9) * (1 - u); st = 1 + min(sp * .10, 1.6); } else if (b.kind == 2) { s *= .7 * sin(min(1, u * 1.15 + .08) * 3.14159); st = 2 + min(sp * .55, 7); } else if (b.kind == 3) { s *= .5 * (1 - u); st = 1.5 + min(sp * .5, 8); } else if (b.kind == 4) { s *= (1 - u) * (.8 + .6 * sin(u * 3)); st = 1 + min(sp * .14, 1.6); } else { s *= b.size > .05 ? .5 + 1.6 * u : 1; }
                if (b.kind == 6 || b.kind == 8) s = min(s, max(distance(_WorldSpaceCameraPos, b.p), .1) * (b.kind == 6 ? .0045 : .012)); /* what flies past the eye stays small */ if (st > 1.02 && sp > .05) { U = m / sp; R = normalize(cross(U, F)); } else { float a = b.turn + b.age * (b.kind == 5 ? .5 : 2), x = cos(a), y = sin(a); float3 r = R * x + U * y; U = U * x - R * y; R = r; }
                float3 w = b.p + R * q.x * s + U * q.y * s * st; o.pos = TransformWorldToHClip(w); o.q = q; o.c = b.c; o.k = float4(b.kind, u, b.seed, s / max(distance(_WorldSpaceCameraPos, b.p), .1) * _ScreenParams.y); return o;
            }
            float3 Lin(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
            half4 frag(V i) : SV_Target
            {
                float r = length(i.q), u = i.k.y; int k = (int)(i.k.x + .5); float aa = max(fwidth(r), .02), body = 1 - smoothstep(1 - aa * 1.5, 1, r); float3 c = i.c.rgb; float a = 1, glow = 0;
                if (k == 0) { float ink = i.k.w > 7 ? smoothstep(.70, .78, r) : 0; float hi = 1 - smoothstep(.22, .34, length(i.q - float2(-.25, .35))); c = lerp(c * 1.05, 1, hi * .9 + step(.6, frac(i.k.z)) * .55); c = lerp(c, c * float3(.16, .22, .42), ink); a = body * (1 - smoothstep(.75, 1, u)); }
                else if (k == 1) { float3 hot = lerp(float3(1, .97, .80), c, smoothstep(.0, .38, u + r * .22)); c = lerp(hot, c * float3(.55, .16, .20), smoothstep(.52, .95, u)); a = 1 - smoothstep(.45, 1, r); glow = .72; }
                else if (k == 2) { float x = 1 - abs(i.q.x); a = smoothstep(0, .55, x) * (1 - smoothstep(.5, 1, abs(i.q.y))) * .9; c = lerp(c, 1, .45); glow = .3; }
                else if (k == 3) { float x = 1 - abs(i.q.x); c = lerp(c * 1.15, 1, smoothstep(.35, .8, x)); a = smoothstep(0, .5, x) * (1 - smoothstep(.6, 1, abs(i.q.y))); glow = .85; }
                else if (k == 4) { c = lerp(lerp(c, 1, .55), c * float3(.30, .45, .42), smoothstep(.1, .8, u)); a = (1 - smoothstep(.3, 1, r)) * .95; glow = .6; }
                else if (k == 8)
                {
                    // a drop thrown off a blade: round at its head, drawn out to a point behind it, dark, lit red along one side
                    float t = i.q.y * .5 + .5, wd = 2.55 * pow(saturate(t), 1.25) * sqrt(saturate(1 - t)), d = abs(i.q.x) / max(wd, .02), w = max(fwidth(d), .04), side = i.q.x / max(wd, .02) * (frac(i.k.z * 3.7) > .5 ? 1 : -1); a = (1 - smoothstep(1 - w * 1.5, 1, d)) * step(.02, t) * (1 - smoothstep(.62, 1, u));
                    float rim = max(smoothstep(-.25, .55, side), smoothstep(.50, .85, d) * .85) * (.65 + .35 * t); c = lerp(c * .08 + float3(.010, .002, .004), c, rim); glow = rim * .30;
                }
                else if (k == 6) { /* splinters: black ones and burning ones */ float g = abs(i.q.x) + abs(i.q.y), w = max(fwidth(g), .02); a = (1 - smoothstep(1 - w * 1.5, 1, g)) * (1 - smoothstep(.75, 1, u)); if (frac(i.k.z * 7.3) > .30) { c = c * .05 + float3(.010, .002, .005); a *= .95; } else { c = lerp(lerp(float3(1, .42, .32), c, smoothstep(.0, .25, u + g * .2)), c * float3(.35, .2, .2), smoothstep(.5, .95, u)); glow = .55; } }
                else if (k == 7) { if (frac(i.k.z * 7.3) > .42) { c = lerp(c * .055 + float3(.012, .002, .006), c * .95, smoothstep(.58, .86, r) * (1 - u * .7)); a = body * (1 - smoothstep(.6, 1, u)) * .92; glow = smoothstep(.58, .86, r) * .35; } else { c = lerp(lerp(float3(1, .46, .36), c, smoothstep(.0, .30, u + r * .25)), c * float3(.30, .2, .2), smoothstep(.55, .95, u)); a = 1 - smoothstep(.45, 1, r); glow = .7; } }
                else { if (i.c.a > .5) { a = body * (1 - smoothstep(.8, 1, u)); c *= i.q.y > -.1 ? 1 : .62; } else { a = pow(saturate(1 - r), 1.2) * i.c.a * sin(min(1, u * 1.1 + .1) * 3.14159); } }
                clip(a - .004); return half4(Lin(saturate(c)) * a * (1 + glow * .9), a * (1 - glow));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
