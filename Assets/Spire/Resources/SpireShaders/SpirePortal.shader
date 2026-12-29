// The whirl in the portals. Painted like the water: sheets of broad strokes that lie one behind the other, so that one looks into the depth when walking past. Teal and mint for the Spire, plum, coral and cream for the arena.
Shader "Spire/Portal"
{
    Properties
    {
        _Kind ("0 tower, 1 arena", Float) = 0
        _R ("Radius", Float) = 2
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        float3 ToScreen(float3 c)
        {
        #ifdef UNITY_COLORSPACE_GAMMA
            return c;
        #else
            return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
        #endif
        }
        float Hash(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        CBUFFER_START(UnityPerMaterial)
            float _Kind, _R;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; };
        V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.uv = i.uv; return o; }
        ENDHLSL
        Pass
        {
            Name "Paint"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            // one edge of paint: soft, but always an edge
            float Band(float v, float e) { return smoothstep(e - .026, e + .026, v); }
            // brush strokes that wind inwards; wide says how many different ones there are side by side
            float Arms(float2 p, float T, float seed, float n, float tight)
            {
                float l = log(length(p) + .0001), s = atan2(p.y, p.x) + l * tight - T; float2 q = float2(cos(s), sin(s));
                float f = Noise(float3(q * 1.5, l * 1.1 + T * .30 + seed)) * .66 + Noise(float3(q * 3.3, l * 2.3 + T * .55 + seed * 3)) * .34; return sin(s * n + (f - .5) * 6.5) * .5 + .5;
            }
            // a star with four points, or a soft round light
            float Star(float2 u, float k) { float c = max(smoothstep(.075, .0, abs(u.x)) * smoothstep(1, .1, abs(u.y)), smoothstep(.075, .0, abs(u.y)) * smoothstep(1, .1, abs(u.x))); return k > .72 ? max(c, smoothstep(.26, .12, length(u))) : smoothstep(.34, .22, length(u)); }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 v = normalize(i.w - GetCameraPositionWS()), o = TransformWorldToObjectDir(v); if (o.z < 0) o.z = -o.z; float2 slant = o.xy / max(o.z, .28); float T = _Time.y * .9, dir = _Kind < .5 ? 1 : -1; float2 p = i.uv; float3 r;
                // the colours of the water and the city on the one side, of cloth and fire on the other: shade, body, light, cream
                float3 c0 = _Kind < .5 ? float3(.27, .30, .62) : float3(.36, .13, .32), c1 = _Kind < .5 ? float3(.13, .46, .62) : float3(.66, .17, .28), c2 = _Kind < .5 ? float3(.22, .70, .70) : float3(.93, .40, .26), c3 = _Kind < .5 ? float3(.56, .92, .83) : float3(1, .70, .34), c4 = _Kind < .5 ? float3(.93, 1, .95) : float3(1, .95, .76);
                float2 flip = float2(1, dir); float s = length(p); float2 q1 = (p + slant * .95 / _R) * flip, q2 = (p + slant * .58 / _R) * flip, q3 = (p + slant * .26 / _R) * flip, q4 = (p + slant * .08 / _R) * flip; float e1 = length(q1), e2 = length(q2), e3 = length(q3), e4 = length(q4);
                // broad strokes, one sheet of paint over the other
                r = lerp(c0, c1, Band(Arms(q1, T * .55, 2.0, 2, 2.2) + .30 - e1 * .62, .30)); r = lerp(r, lerp(c1, c2, .55), Band(Arms(q1, T * .7, 7.3, 3, 2.5) + .22 - e1 * .55, .46));
                r = lerp(r, c0 * .86, Band(Arms(q2, T * .85, 11.0, 3, 2.7) - .12 + e2 * .30, .80) * .75); r = lerp(r, c2, Band(Arms(q2, T, 15.1, 3, 2.8) + .16 - e2 * .52, .56));
                r = lerp(r, c3, Band(Arms(q3, T * 1.15, 23.7, 4, 3.0) + .06 - e3 * .50, .62)); r = lerp(r, c4, Band(Arms(q4, T * 1.3, 31.9, 4, 3.2) - .02 - e4 * .30, .73) * .92);
                // the bright heart far behind, in rings with a brushed edge
                float2 h = (p + slant * 1.0 / _R) * flip; float eh = length(h), ah = atan2(h.y, h.x) - T * 1.1; float w = (Noise(float3(cos(ah) * 2.6, sin(ah) * 2.6, T * .5)) - .5) * .075; r = lerp(r, c2, Band(.40 + w - eh, 0) * .85); r = lerp(r, c3, Band(.285 + w - eh, 0)); r = lerp(r, c4, Band(.165 + w * .7 - eh, 0));
                // shade under the stone, and the seam of foam that washes along it
                float a = atan2(p.y, p.x), n1 = Noise(float3(cos(a) * 3.2, sin(a) * 3.2, T * .55)), n2 = Noise(float3(cos(a - T * .25) * 6.5, sin(a - T * .25) * 6.5, T * .8 + 5)); r = lerp(r, r * lerp(c0, 1, .42), smoothstep(.62, .92, s) * .75); r = lerp(r, c3, Band(s + (n1 - .5) * .10, .930)); r = lerp(r, c4, Band(s + (n1 - .5) * .10 + (n2 - .5) * .05, .972));
                // sparks that ride inwards on it
                [unroll] for (int j = 0; j < 2; j++)
                {
                    float2 q = j < 1 ? q4 : q2; float l = log(length(q) + .001), an = atan2(q.y, q.x) - T * .35; float2 g = float2(an * 2.2281692, l * 2.6 + T * (j < 1 ? .42 : .28)), c = floor(g); c.x = c.x - 14 * floor(c.x / 14); float k = Hash(float3(c, j * 3.1 + 1)); float2 u = (frac(g) - .5 - (float2(Hash(float3(c, 5)), Hash(float3(c, 9))) - .5) * .45) * (j < 1 ? 2.5 : 3.6); float tw = .55 + .45 * sin(T * 2.6 + k * 40); r = lerp(r, c4, Star(u, frac(k * 7.7)) * step(.62, k) * tw * smoothstep(.10, .24, length(q)) * smoothstep(.93, .82, s));
                }
                r *= 1 + .08 * (p.y - p.x * .5); return half4(ToScreen(min(r * 1.06, 1.35)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target { return half4(normalize(TransformObjectToWorldNormal(float3(0, 0, -1))), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
