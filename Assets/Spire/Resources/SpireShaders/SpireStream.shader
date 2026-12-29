// The rivers and falls of Floor One. u.x metres along the stream, u.y across it (-1 to 1), u.z: 0 a river, 1 a fall, 2 still water, 3 the falls of the great tower.
// Its look follows the same numbers as all water of the game (clarity, foam, size of the waves: Scripts/Water.cs). Normals and pattern from "Water System for Unity URP" by LazySakana, CC BY 4.0.
Shader "Spire/Stream"
{
    Properties
    {
        [NoScaleOffset] _Nor ("Normals", 2D) = "bump" {}
        [NoScaleOffset] _Pat ("Pattern", 2D) = "black" {}
        [NoScaleOffset] _Net ("Net of light, 32 frames", 2D) = "black" {}
        _Zw ("Writes depth", Float) = 1
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Name "Stream"
            Tags { "LightMode"="UniversalForward" }
            ZWrite [_Zw]
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
        TEXTURE2D(_Nor); SAMPLER(sampler_Nor); TEXTURE2D(_Pat); SAMPLER(sampler_Pat); TEXTURE2D(_Net); SAMPLER(sampler_Net);
        CBUFFER_START(UnityPerMaterial)
            float _Zw;
        CBUFFER_END
        float4 _SpireDay, _SpireShade, _SpireAir, _SpireRim, _SpireCloud, _SpireWaterSet; // the last: speed, murk, foam, fullness
        struct A { float3 p : POSITION; float3 u : TEXCOORD0; };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 u : TEXCOORD1; };
        float3 ToScreen(float3 c)
        {
        #ifdef UNITY_COLORSPACE_GAMMA
            return c;
        #else
            return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
        #endif
        }
        float3 FromScreen(float3 c)
        {
        #ifdef UNITY_COLORSPACE_GAMMA
            return c;
        #else
            return max(1.055 * pow(max(c, 0), 0.416666667) - 0.055, 0);
        #endif
        }
        float Hs(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float Ns(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hs(i), Hs(i + float2(1, 0)), f.x), lerp(Hs(i + float2(0, 1)), Hs(i + float2(1, 1)), f.x), f.y); }
        float Fb(float2 p) { return Ns(p) * .65 + Ns(p * 2.07 + 17.3) * .25 + Ns(p * 4.13 - 5.2) * .1; }
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p); o.u = i.u; o.pos = TransformWorldToHClip(o.w); return o; }
            float Pat(float2 p) { return SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p).r; }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y, foam = _SpireWaterSet.z; float3 eye = GetCameraPositionWS(), v = normalize(eye - i.w); float far = distance(eye, i.w); Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float att = smoothstep(.28, .62, l.shadowAttenuation); float3 shade = lerp(_SpireShade.rgb * 1.15, float3(1, 1, 1), .25 + .75 * att), c; float al = 1;
                if (i.u.z > .5 && i.u.z < 1.5 || i.u.z > 2.5)
                {
                    // a fall: long threads of white that stretch as they drop, blue between them, torn at the sides and thin at the foot
                    bool great = i.u.z > 2.5; float dn = i.u.x * (great ? .10 : 1), ac = i.u.y * (great ? 5 : 1), s = t * (great ? .55 : 1.25);
                    float a = Fb(float2(ac * 5.2, dn * .22 - s)), b = Fb(float2(ac * 13 + 4, dn * .5 - s * 1.7)), h = a * .62 + b * .38; float white = smoothstep(.36, .62, h + .10 * foam * .5);
                    c = lerp(float3(.30, .68, .90), float3(.62, .90, .98), smoothstep(.2, .5, h)); c = lerp(c, float3(1, 1, 1), white); c *= shade; float side = great ? 1 : smoothstep(1, .72, abs(i.u.y) + (b - .5) * .35); al = side * lerp(.72, .96, white) * (great ? 1 : 1 - smoothstep(90, 190, i.u.x + a * 40));
                }
                else
                {
                    float2 f = float2(i.u.y * 2.2, i.u.x); bool still = i.u.z > 1.5; float sp = still ? .08 : 1.15; float2 p = still ? i.w.xz : f; float ph = frac(t * .22), ph2 = frac(t * .22 + .5), mixk = abs(ph * 2 - 1);
                    float2 w1 = SAMPLE_TEXTURE2D(_Nor, sampler_Nor, p * float2(.20, .16) - float2(0, t * sp * .16)).xy * 2 - 1, w2 = SAMPLE_TEXTURE2D(_Nor, sampler_Nor, i.w.xz * .23 + float2(.4, .2) * t * .05).xy * 2 - 1, rp = (w1 * (still ? .5 : 1) + w2 * .6) * .16 * smoothstep(120, 10, far); float3 n = normalize(float3(-rp.x, 1, -rp.y));
                    float2 u = GetNormalizedScreenSpaceUV(i.pos); float3 g = ComputeWorldSpacePosition(u, SampleSceneDepth(u), UNITY_MATRIX_I_VP); float dep = i.w.y - g.y; float2 u2 = saturate(u + mul((float3x3)UNITY_MATRIX_V, float3(n.x, 0, n.z)).xy * .03 * saturate(dep) * clamp(12 / far, .15, 1.2)); float3 g2 = ComputeWorldSpacePosition(u2, SampleSceneDepth(u2), UNITY_MATRIX_I_VP); if (distance(eye, g2) > far) { u = u2; g = g2; dep = i.w.y - g.y; }
                    dep = max(dep, 0); float e = dep * 1.25, dark = smoothstep(1.1, .2, abs(i.u.y)) * (still ? .5 : 1); float3 seen = FromScreen(min(SampleSceneColor(u), 1.5)); float net = smoothstep(.12, .5, min(Pat(g.xz * .11 + t * float2(.012, .008)), Pat(g.xz * .13 - t * float2(.010, .013) + .37)) * 1.7); seen *= 1 + float3(.82, 1, .93) * net * smoothstep(.03, .3, dep) * .5 * att; seen *= exp(-e * float3(.42, .07, .05));
                    float3 body = lerp(float3(.36, .88, .86), float3(.06, .50, .74), smoothstep(.2, 2.2, e + dark * .5)) * shade; c = lerp(seen, body, saturate(.10 + (1 - exp(-e * .75)) * .8 + dark * .10));
                    float st = Fb(p * float2(1.3, .22) - float2(0, t * sp * .22)); c *= 1 + .12 * smoothstep(.55, .60, st) - .08 * smoothstep(.40, .35, st); c += float3(.45, .9, .9) * smoothstep(.35, .7, Pat(p * float2(.16, .10) - float2(0, t * sp * .10))) * .14 * smoothstep(80, 15, far);
                    float fr = pow(1 - saturate(dot(n, v)), 4); float3 r = reflect(-v, n); r.y = abs(r.y); c = lerp(c, lerp(lerp(float3(.80, .92, 1), _SpireAir.rgb, .6), float3(.28, .58, .95), smoothstep(0, .65, r.y)) * shade, fr * .5);
                    float gl = dot(normalize(float3(-rp.x * 3, 1, -rp.y * 3)), normalize(v + l.direction)); c += smoothstep(.9950, .9975, gl) * .6 * att * smoothstep(150, 30, far);
                    // foam at the banks and round stones, and lace carried down the middle
                    float nz = Fb(p * float2(1.6, .9) - float2(0, t * sp * .9)), wi = .13 + .16 * nz, fo = (1 - smoothstep(wi * .45, wi, dep)) * lerp(.5, 1, smoothstep(.3, .5, nz)) * smoothstep(160, 60, far); fo = max(fo, smoothstep(.70, .84, Pat(p * float2(.30, .13) - float2(0, t * sp * .13)) + nz * .35 + (abs(i.u.y) - .5) * .12) * .8 * (still ? .15 : 1) * smoothstep(130, 40, far)); c = lerp(c, float3(1, 1, .99) * shade, saturate(fo * min(1, foam)) * .92); al = smoothstep(0, .05, dep + .02);
                }
                c *= 1 + _SpireDay.rgb; float3 air = lerp(_SpireAir.rgb, _SpireRim.rgb, pow(saturate(dot(-v, l.direction)), 5) * .55); c = lerp(c, air, (1 - exp(-max(far - 14, 0) * _SpireAir.a)) * .78); return half4(ToScreen(max(c, 0)), al);
            }
            ENDHLSL
        }
    }
}
