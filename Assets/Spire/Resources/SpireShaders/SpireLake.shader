// The lake of Floor One: a copy of Spire/Sea that ends at the shore of the lake (_Lake: middle x and z, how far it reaches).
// Open water with real waves: the seas of the Spire. Scripts/Water.cs works the waves out (a spectrum, as in film oceans) and hands them over as two pairs of small pictures:
// where each corner of the surface goes, and how it leans and where foam lies. What stands in the water is seen through it, bent and tinted by how deep it lies.
// Normals, pattern and net of light come from "Water System for Unity URP" by LazySakana, CC BY 4.0 (Resources/SpireWater/CREDIT.txt). Needs the depth and the opaque picture of the camera.
Shader "Spire/Lake"
{
    Properties
    {
        [NoScaleOffset] _Nor ("Normals", 2D) = "bump" {}
        [NoScaleOffset] _Pat ("Pattern", 2D) = "black" {}
        [NoScaleOffset] _Net ("Net of light, 32 frames", 2D) = "black" {}
        _Lake ("Lake", Vector) = (0,0,100000,0)
        _Beach ("Beach: a place on the shore, and the way to land. 0 0 0 0 for none", Vector) = (0,0,0,0)
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
        TEXTURE2D(_Nor); SAMPLER(sampler_Nor); TEXTURE2D(_Pat); SAMPLER(sampler_Pat); TEXTURE2D(_Net); SAMPLER(sampler_Net);
        TEXTURE2D(_MoveA); SAMPLER(sampler_MoveA); TEXTURE2D(_MoveB); SAMPLER(sampler_MoveB); TEXTURE2D(_LeanA); SAMPLER(sampler_LeanA); TEXTURE2D(_LeanB); SAMPLER(sampler_LeanB);
        CBUFFER_START(UnityPerMaterial)
            float4 _Beach, _Lake;
        CBUFFER_END
        float4 _SpireSwim; float4 _SpireDay, _SpireShade, _SpireAir, _SpireCloud, _SpireSeaSet; // the last: size of the waves in metres, clarity, foam, time
        struct A { float3 p : POSITION; };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 q : TEXCOORD1; };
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
        #define T_ _SpireSeaSet.w
        #define SIZE _SpireSeaSet.x
        bool Has() { return dot(_Beach.zw, _Beach.zw) > .5; }
        float Along(float2 p) { return dot(p - _Beach.xy, float2(_Beach.w, -_Beach.z)); }
        // how far past the shore line (more than 0 is land)
        float Shore(float2 p) { float a = Along(p); return dot(p - _Beach.xy, _Beach.zw) - 3 * sin(a * .07) - 1.4 * sin(a * .19 + 1); }
        // breakers near a beach: x how high, y where on the wave (0 the crest, up to 1 far behind it), z how near the shore
        float3 Surf(float2 p)
        {
            if (!Has()) return float3(0, .5, -99); float s = Shore(p), a = Along(p), w = (Ns(float2(a * .055, T_ * .03)) - .5) * .55 + (Ns(float2(a * .21 + 7, T_ * .05)) - .5) * .10, u = frac(T_ * .115 - s / 11 + w), e = smoothstep(-34, -13, s) * smoothstep(5, -5, s), am = .72 + .5 * Ns(float2(a * .12 + floor(T_ * .115 - s / 11 + w + .07) * 3.7, 2));
            float h = u < .93 ? exp(-u * 5.2) : lerp(exp(-.93 * 5.2), 1, pow(saturate((u - .93) / .07), 1.6)); return float3(h * e * am * (.30 + SIZE * 1.31), u, s);
        }
        float Calm(float2 p) { if (!Has()) return 1; float s = Shore(p), bed = s > 0 ? 1 : s > -20 ? s * .115 : -2.3 + (s + 20) * .34; return smoothstep(.1, 5.5, -bed) * .97 + .03; }
        float Frame(float2 u, float f) { float2 t = float2(fmod(f, 8), 3 - floor(f / 8)); return SAMPLE_TEXTURE2D_LOD(_Net, sampler_Net, (t * 264 + 4.5 + frac(u) * 255) / float2(2112, 1056), 0).r; }
        float Dance(float2 p, float t)
        {
            float a = SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p * .075 + float2(t * .010, t * .006)).r, b = SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p * .088 + float2(-t * .008, t * .011) + .37).r; float f = frac(t * .085) * 32, g = lerp(Frame(p * .23, floor(f)), Frame(p * .23, fmod(floor(f) + 1, 32)), frac(f)); return smoothstep(.10, .52, min(a, b) * 1.7) * .85 + g * .6;
        }
        // foam that thins out into lace: full it is a sheet, then only the net of the pattern stays
        float Lace(float2 p, float f) { float a = SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p * .105 + float2(T_ * .004, 0)).r, b = SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p * .23 + .31).r, n = max(a, b * .8) + (Fb(p * .9) - .5) * .22; return smoothstep(0, .13, n - lerp(.86, .06, f)) * smoothstep(.02, .12, f); }
        float Grain(float2 p) { float2 b = floor(p), f = frac(p); float m = 8; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 c = float2(x, y), d = c + float2(Hs(b + c), Hs(b + c + 31.7)) - f; m = min(m, dot(d, d)); } return smoothstep(.02, .11, m); }
        ENDHLSL
        Pass
        {
            Name "Sea"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.p); float2 p = w.xz; float r = length(i.p.xz), k = Calm(p) * smoothstep(330, 120, r);
                float3 d = (SAMPLE_TEXTURE2D_LOD(_MoveA, sampler_MoveA, p / 71, 0).xyz + SAMPLE_TEXTURE2D_LOD(_MoveB, sampler_MoveB, p / 19, 0).xyz * smoothstep(70, 30, r)) * k; float3 s = Surf(p);
                d.y += s.x; if (Has()) d.xz += _Beach.zw * s.x * s.x * 1.1 * smoothstep(.35, 0, min(s.y, 1 - s.y)); o.q = float3(p, d.y); o.w = w + d; o.pos = TransformWorldToHClip(o.w); return o;
            }
            #pragma multi_compile_fragment _ _SPIRE_RT
            #include "SpireRay.hlsl"
            half4 frag(V i) : SV_Target
            {
                clip(_Lake.z - distance(i.w.xz, _Lake.xy)); float t = T_; float2 p = i.q.xy; float3 eye = GetCameraPositionWS(), v = normalize(eye - i.w); float far = distance(eye, i.w), k = Calm(p); float2 u = GetNormalizedScreenSpaceUV(i.pos);
                float4 a = SAMPLE_TEXTURE2D(_LeanA, sampler_LeanA, p / 71), b = SAMPLE_TEXTURE2D(_LeanB, sampler_LeanB, p / 19); float2 sl = ((a.xy - .502) * 3 + (b.xy - .502) * 3 * smoothstep(90, 25, far)) * k; float3 s0 = Surf(p); if (Has()) sl += float2(Surf(p + float2(.12, 0)).x - s0.x, Surf(p + float2(0, .12)).x - s0.x) / .12 * .55;
                float2 w1 = SAMPLE_TEXTURE2D(_Nor, sampler_Nor, p * .13 + float2(.35, 1) * t * .03).xy * 2 - 1, w2 = SAMPLE_TEXTURE2D(_Nor, sampler_Nor, p * .29 + float2(-.5, 1) * t * .03).xy * 2 - 1, rp = (w1 + w2) * (.07 + .06 * SIZE) * smoothstep(80, 10, far); float3 n = normalize(float3(-sl.x - rp.x, 1, -sl.y - rp.y));
                // what lies behind it, seen through the bent surface; not what stands in front of it
                float z = SampleSceneDepth(u); float3 g = ComputeWorldSpacePosition(u, z, UNITY_MATRIX_I_VP); float dep = i.w.y - g.y; float2 bend = mul((float3x3)UNITY_MATRIX_V, float3(n.x, 0, n.z)).xy * .03 * saturate(dep * .6) * clamp(12 / far, .15, 1.2), u2 = saturate(u + bend); float z2 = SampleSceneDepth(u2); float3 g2 = ComputeWorldSpacePosition(u2, z2, UNITY_MATRIX_I_VP);
                if (distance(eye, g2) > far) { u = u2; g = g2; dep = i.w.y - g.y; }
                float way = distance(i.w, g); bool open = way > 90; if (open) dep = 12; float e = open ? 20 : lerp(max(dep, 0), way, .35), den = lerp(1.5, .42, _SpireSeaSet.y); float3 seen = FromScreen(min(SampleSceneColor(u), 1.5));
                if (!open) seen *= 1 + float3(.82, 1, .93) * Dance(g.xz - g.y * float2(.5, .45), t) * smoothstep(.02, .3, dep) * exp(-dep * .2) * .55; seen *= exp(-e * float3(.36, .045, .032) * den);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float att = smoothstep(.28, .62, l.shadowAttenuation); float3 sun = l.direction, shade = lerp(_SpireShade.rgb * 1.15, float3(1, 1, 1), .25 + .75 * att);
                // the body of the water: deep blue below, clear turquoise where the light comes through a crest
                float up = saturate(i.q.z / (.35 + SIZE * 1.9) * .5 + .42), lit = saturate(dot(n, sun)), thin = smoothstep(.50, 1, up + (1 - n.y) * .35) * (.55 + .45 * pow(saturate(dot(-v.xz, sun.xz) * .5 + .6), 2));
                float3 dc = lerp(float3(.030, .205, .50), float3(.035, .40, .70), smoothstep(.15, .62, up)); dc = lerp(dc, float3(.07, .66, .80), smoothstep(.50, .80, up) * .85); float3 sc = lerp(float3(.40, .95, .88), float3(.05, .68, .80), smoothstep(.2, 2.6, e)); dc = lerp(sc, dc, smoothstep(1.5, 8, e)); dc = lerp(dc, float3(.32, .95, .88), thin * .72);
                float ref = saturate(sun.y); dc *= lerp(.80, 1.05, smoothstep(ref * .78, ref * .90, lit + .05 * (Fb(p * .7) - .5))) * shade; float3 c = lerp(seen, dc, (1 - exp(-e * .24 * den)) * .95 + .05);
                float2 q = float2(dot(p, float2(.92, -.38)), dot(p, float2(.38, .92))); float st = Fb(q * float2(.16, .62) + float2(t * .04, Fb(q * .25) * 1.6)); c *= 1 + .10 * smoothstep(.55, .60, st) - .09 * smoothstep(.40, .35, st);
                c += float3(.45, .90, .90) * smoothstep(.34, .70, SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p * .10 + n.xz * .09 + float2(t * .012, -t * .009)).r) * .13 * smoothstep(50, 10, far);
                float f = pow(1 - saturate(dot(n, v)), 4); float3 r = reflect(-v, n); r.y = abs(r.y); float3 sky_ = lerp(lerp(float3(.80, .92, 1), _SpireAir.rgb, .6), float3(.28, .58, .95), smoothstep(0, .65, r.y)) * shade;
                #if defined(_SPIRE_RT)
                float glass = 0; if (far < 400) { float4 mi = RayMirror(i.pos, mul((float3x3)UNITY_MATRIX_V, float3(n.x, 0, n.z)).xy * .16 * clamp(12 / far, .2, 1), .1); glass = mi.a * smoothstep(400, 260, far); sky_ = lerp(sky_, mi.rgb, glass); }
                float even = 1 - saturate(dot(normalize(lerp(float3(0, 1, 0), n, .35)), v)); c = lerp(c, sky_, lerp(f * .50, saturate(.05 + .80 * even * even * even), glass));
                #else
                c = lerp(c, sky_, f * .50);
                #endif
                float gl = dot(normalize(float3(-sl.x * .8 - (w1.x - w2.y) * .36, 1, -sl.y * .8 - (w1.y + w2.x) * .36)), normalize(v + sun)); c += float3(1, 1, .95) * smoothstep(.9965, .9985, gl) * .7 * smoothstep(.40, .60, Fb(p * .6 + t * .06)) * smoothstep(120, 25, far) * att;
                // foam: born where a crest folds over, left behind as lace; on breakers; round whatever stands in the water
                float foam = _SpireSeaSet.z, fm = max(a.b, b.b * .55) * k, fresh = max(a.a, b.a * .35) * k, fo = max(Lace(p, saturate(fm * (.75 + .45 * foam))), smoothstep(.62, .95, fresh + (Fb(p * 2.6) - .5) * .5) * smoothstep(.10, .22, SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p * .17 + .6).r + (Fb(p * 1.1) - .5) * .3)), nz = Fb(p * float2(1.5, 2.6) - float2(0, t * .5));
                if (Has()) { float bz = smoothstep(-17, -9, s0.z) * smoothstep(7, 3, s0.z), w = s0.y, roll = smoothstep(.13 + .10 * nz, .03, w) + smoothstep(.90 + .05 * nz, .975, w), tail = smoothstep(.85, .05, w) * (.55 + .35 * nz); fo = max(fo, max(saturate(roll) * smoothstep(.16, .40, nz + bz * .4), Lace(p - _Beach.zw * t * .10, tail * (.55 + .5 * foam))) * bz); }
                float d2 = max(0, dep), wi = .16 + .10 * nz, con = open ? 0 : (1 - smoothstep(wi * .4, wi, d2)) * lerp(.55, 1, smoothstep(.25, .5, nz)); con *= 1 - .95 * smoothstep(_SpireSwim.w, _SpireSwim.w * .7 - .001, distance(i.w, _SpireSwim.xyz)) * step(.01, _SpireSwim.w); fo = max(fo, smoothstep(.28, .40, con)); fo *= lerp(.86, 1, lerp(1, Grain(p * 9), smoothstep(30, 8, far)));
                float3 fc = lerp(float3(.70, .86, .97), float3(1, 1, .99), smoothstep(ref * .55, ref * .92, lit + .25 * (nz - .5))) * shade; c = lerp(c, fc, saturate(fo * min(1, foam * 2)) * .95 * lerp(1, .55, smoothstep(60, 200, far)));
                c *= 1 + _SpireDay.rgb; c = lerp(c, _SpireAir.rgb, (1 - exp(-max(far - 14, 0) * max(_SpireAir.a, .004))) * .85); return half4(ToScreen(max(c, 0)), 1);
            }
            ENDHLSL
        }
    }
}
