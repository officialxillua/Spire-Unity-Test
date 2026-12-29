// Spire's water, first of all that of the great fountain (Scripts/Fountain.cs). _Kind: 0 the surface of a pool, seen through down to a painted floor,
// 1 sheets that fall from a bowl, 2 thrown jets, 3 drops, mist and lights. Its normals, pattern and net of light come from "Water System for Unity URP" by LazySakana,
// CC BY 4.0 (see Resources/SpireWater/CREDIT.txt), repainted here. It needs neither the depth nor the colour picture of the camera, so it costs next to nothing.
Shader "Spire/Water"
{
    Properties
    {
        _Kind ("Kind", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Under it", Float) = 0
        _Zw ("Writes depth", Float) = 1
        [NoScaleOffset] _Nor ("Normals", 2D) = "bump" {}
        [NoScaleOffset] _Pat ("Pattern", 2D) = "black" {}
        [NoScaleOffset] _Net ("Net of light, 32 frames", 2D) = "black" {}
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Nor); SAMPLER(sampler_Nor); TEXTURE2D(_Pat); SAMPLER(sampler_Pat); TEXTURE2D(_Net); SAMPLER(sampler_Net);
        CBUFFER_START(UnityPerMaterial)
            float _Kind, _Src, _Dst, _Zw;
        CBUFFER_END
        float4 _SpireShade, _SpireAir, _SpireRim, _SpireCloud, _SpireWaterSet; // the last: speed, murk, foam, fullness, from Scripts/Water.cs
        #define _Set _SpireWaterSet
        float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        struct A { float3 p : POSITION; float3 d : NORMAL; float4 u : TEXCOORD0; float4 e : TEXCOORD1; };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 d : TEXCOORD1; float4 u : TEXCOORD2; float4 e : TEXCOORD3; };
        float4 _SpireDay;
        float3 ToScreen(float3 c)
        {
        #ifdef UNITY_COLORSPACE_GAMMA
            return c;
        #else
            return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
        #endif
        }
        float Hs(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float Ns(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hs(i), Hs(i + float2(1, 0)), f.x), lerp(Hs(i + float2(0, 1)), Hs(i + float2(1, 1)), f.x), f.y); }
        float Fb(float2 p) { return Ns(p) * .65 + Ns(p * 2.07 + 17.3) * .25 + Ns(p * 4.13 - 5.2) * .1; }
        float Frame(float2 u, float f) { float2 t = float2(fmod(f, 8), 3 - floor(f / 8)); float2 k = float2(255.0 / 2112, 255.0 / 1056); return SAMPLE_TEXTURE2D_GRAD(_Net, sampler_Net, (t * 264 + 4.5 + frac(u) * 255) / float2(2112, 1056), ddx(u) * k, ddy(u) * k).r; }
        // light that the waves gather on the floor: broad soft bands with a fine net in them
        float Dance(float2 p, float t)
        {
            float a = SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p * .21 + float2(t * .021, t * .013)).r, b = SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p * .25 + float2(-t * .017, t * .023) + .37).r;
            float f = frac(t * .11) * 32, g = lerp(Frame(p * .55, floor(f)), Frame(p * .55, fmod(floor(f) + 1, 32)), frac(f)); return smoothstep(.10, .52, min(a, b) * 1.7) * .80 + g * .85;
        }
        float Ang(float2 p) { return atan2(p.x, p.y); }
        // how near a place is to the closest of n spots that stand round the middle at distance r, the first at angle s
        float Spot(float2 p, float n, float r, float s) { float k = 6.2831853 / n, a = Ang(p) - s; a -= round(a / k) * k; float l = length(p); return length(float2(sin(a) * l, cos(a) * l - r)); }
        // which way the surface leans: the pack's normals twice, and the rings that run out from where water lands
        float2 Lean(float2 p, float which, float t)
        {
            float2 a = SAMPLE_TEXTURE2D(_Nor, sampler_Nor, p * .30 + float2(1, .35) * t * .045).xy * 2 - 1, b = SAMPLE_TEXTURE2D(_Nor, sampler_Nor, p * .47 + float2(-.35, 1) * t * .038).xy * 2 - 1; float2 o = (a + b) * .17;
            float l = length(p), r = which < .5 ? 2.62 : which < 1.5 ? 1.46 : .30, w = abs(l - r); o += p / max(l, .01) * sin(w * 17 - t * 7.5) * exp(-w * 1.9) * .13;
            if (which < .5) { float q = Spot(p, 8, 2.95, .3926991); o += p / max(l, .01) * sin(q * 26 - t * 9) * exp(-q * 4.2) * .16; }
            return o;
        }
        // the floor of the basin: rings of small tiles in sea colours, a gold band, wishes that people have thrown in
        float3 Bed(float2 p)
        {
            float l = length(p), ring = floor(l / .235), n = max(6, round(ring * 6.2)), a = (Ang(p) / 6.2831853 + .5) * n + fmod(ring, 2) * .5, h = Hs(float2(ring, fmod(floor(a), n))); float2 f = float2(frac(l / .235), frac(a)) - .5;
            float3 c = lerp(float3(.30, .78, .80), float3(.55, .92, .88), smoothstep(.25, .8, h)); c = lerp(c, float3(.20, .60, .74), step(.86, h)); if (abs(ring - 12) < .5) c = lerp(float3(1.08, .78, .40), float3(1.12, .88, .54), h); if (abs(ring - 16) < .5) c = float3(.93, .97, .92);
            float edge = max(abs(f.x), abs(f.y)); c = lerp(c, float3(.90, .98, .95), smoothstep(.41, .46, edge) * .55); c *= .96 + .08 * h;
            float2 g = p / .36, i = floor(g); for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) { float2 k = i + float2(x, y) - .5; k = floor(k + .01); float z = Hs(k + 3.7); if (z > .74) { float2 q = g - k - .28 - .44 * float2(Hs(k + 9.1), Hs(k + 21.3)); float r = length(q); float3 gold = z > .955 ? float3(.88, .92, .95) : float3(1.12, .74, .22); c = lerp(c, c * float3(.45, .52, .66), smoothstep(.27, .20, length(q - float2(.05, -.05)))); c = lerp(c, gold * (r < .145 ? 1.08 : .84) + .12 * step(.10, dot(q, float2(-.7, .7))), step(r, .195)); } }
            return c;
        }
        // the surface of a pool. e.x how deep, e.y how wide, e.z which: 0 the basin, 1 the large bowl, 2 the small one
        float4 Pool(float3 w, float4 e, float3 cam, float3 sun, float att, float t)
        {
            float2 p = w.xz; float l = length(p), which = e.z; float2 s = Lean(p, which, t); float3 n = normalize(float3(-s.x, 1, -s.y)), d = normalize(w - cam);
            // through it: the look is bent at the surface and goes on to the floor
            float3 r = normalize(d * .75 - n * (.75 * dot(d, n) + sqrt(max(0, 1 - .5625 * (1 - dot(d, n) * dot(d, n)))))); float2 q = p + r.xz / max(-r.y, .25) * e.x; float lq = length(q); q *= min(1, e.y / max(lq, .01)); float side = smoothstep(e.y, e.y + .10, lq);
            float3 bed = which < .5 ? Bed(q) : float3(.80, .92, .88); bed = lerp(bed, float3(.40, .78, .80), side * .6); if (which < .5) bed = lerp(bed, float3(.74, .72, .74), smoothstep(1.66, 1.60, length(q)));
            float k = att, li = Dance(q, t) * (.30 + .70 * k); bed *= lerp(_SpireShade.rgb * 1.08, float3(1.08, 1.04, .98), k); bed *= 1 + float3(.82, 1, .93) * li * (which < .5 ? .95 : .55);
            float far = e.x / max(-r.y, .25); float3 seen = bed * exp(-far * _Set.y * float3(.58, .09, .06)), body = lerp(float3(.30, .88, .86), float3(.06, .60, .74), smoothstep(.25, 1.5, far)) * lerp(_SpireShade.rgb * 1.12, float3(1, 1, 1), k); float3 c = lerp(seen, body, 1 - exp(-far * .55 * _Set.y));
            // painted strokes that circle slowly, and the pattern on top
            float a = Ang(p); float z = Fb(float2(a * l * .9 + t * .16, l * 2.6 + Fb(p * .8) * 1.4)); c *= 1 + .10 * smoothstep(.54, .59, z) - .09 * smoothstep(.41, .36, z);
            c += float3(.60, .95, .90) * smoothstep(.34, .70, SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p * .33 + n.xz * .12 + float2(t * .03, -t * .02)).r) * .15;
            // the sky on it, and the crystal that stands over it
            float f = pow(1 - saturate(dot(n, -d)), 4); float3 o = reflect(d, n); c = lerp(c, lerp(float3(.80, .90, 1), float3(.36, .62, .96), smoothstep(0, .7, o.y)) * lerp(.8, 1, k), f * .55);
            float m = -dot(p, o.xz) / max(dot(o.xz, o.xz), .001), y = w.y + o.y * m; if (m > 0) c += float3(.42, 1, .92) * smoothstep(.75, .05, length(p + o.xz * m)) * smoothstep(3.9, 5.0, y) * smoothstep(8.2, 6.8, y) * .75;
            float gl = dot(normalize(float3(-s.x * 2.4, 1, -s.y * 2.4)), normalize(sun - d)); c += float3(1, 1, .96) * smoothstep(.994, .998, gl) * .6 * k;
            // foam: where the sheets land, round whatever stands in it, along the rim
            float land = which < .5 ? 2.62 : which < 1.5 ? 1.46 : 9, b = Fb(float2(a * l * 3.1, l * 5) + float2(t * .5, -t * 1.3)), fo = smoothstep(.30, .02, abs(l - land) - (b - .5) * .30) * smoothstep(.30, .46, b + .12);
            float in_ = which < .5 ? 1.55 : which < 1.5 ? .60 : .35; fo = max(fo, smoothstep(in_ + .13 + .05 * sin(t * 1.7 + a * 3), in_ + .03, l) * .85); fo = max(fo, smoothstep(e.y - .10 - .03 * sin(t * 1.3 + a * 5), e.y - .02, l) * .60 * smoothstep(.36, .5, b));
            if (which < .5) { float fish = Spot(p, 4, 3.55, .7853982), jet = Spot(p, 8, 2.95, .3926991); fo = max(fo, smoothstep(.34 + (b - .5) * .16, .27, fish) * .85); fo = max(fo, smoothstep(.17 + (b - .5) * .20, .06, jet)); }
            // three rings that run out over the basin, as they always did
            if (which < .5) for (int i = 0; i < 3; i++) { float v = frac(t * .3 + i / 3.0), R = 2.70 + 1.35 * v; fo = max(fo, smoothstep(.045, .015, abs(l - R + (b - .5) * .05)) * (1 - v) * .75); }
            c = lerp(c, lerp(_SpireShade.rgb * 1.35, float3(1, 1, 1), k), saturate(fo * _Set.z) * .90); return float4(c, 1);
        }
        // any other pool. e.x how deep, e.y how far to its edge, e.z a number of its own from 3 up, e.w how far to where water falls in
        float4 Still(float3 w, float4 e, float3 cam, float3 sun, float att, float t)
        {
            float2 p = w.xz; float2 a = SAMPLE_TEXTURE2D(_Nor, sampler_Nor, p * .30 + float2(1, .35) * t * .045).xy * 2 - 1, b = SAMPLE_TEXTURE2D(_Nor, sampler_Nor, p * .47 + float2(-.35, 1) * t * .038).xy * 2 - 1; float2 s = (a + b) * .15;
            s += a * sin(e.w * 22 - t * 8) * exp(-e.w * 2.6) * .35; float3 n = normalize(float3(-s.x, 1, -s.y)), d = normalize(w - cam), r = normalize(d * .75 - n * (.75 * dot(d, n) + sqrt(max(0, 1 - .5625 * (1 - dot(d, n) * dot(d, n))))));
            float dep = e.x * smoothstep(0, .16, e.y); float2 q = p + r.xz / max(-r.y, .3) * dep, f = q / .27, c0 = floor(f); f = abs(frac(f) - .5); float h = Hs(c0 + e.z);
            float3 bed = lerp(float3(.34, .80, .81), float3(.60, .93, .89), smoothstep(.25, .8, h)); bed = lerp(bed, float3(.22, .62, .75), step(.87, h)); bed = lerp(bed, float3(.92, .98, .95), smoothstep(.40, .46, max(f.x, f.y)) * .55); bed = lerp(bed, float3(1.06, .80, .44), smoothstep(.30, .27, e.y) * smoothstep(.13, .16, e.y)); bed = lerp(float3(.80, .92, .88), bed, smoothstep(.10, .14, e.y));
            float li = Dance(q, t) * (.30 + .70 * att); bed *= lerp(_SpireShade.rgb * 1.08, float3(1.08, 1.04, .98), att); bed *= 1 + float3(.82, 1, .93) * li * .85; float far = dep / max(-r.y, .3) + .05;
            float3 seen = bed * exp(-far * _Set.y * float3(.58, .09, .06)), body = lerp(float3(.30, .88, .86), float3(.06, .60, .74), smoothstep(.25, 1.5, far)) * lerp(_SpireShade.rgb * 1.12, float3(1, 1, 1), att), c = lerp(seen, body, 1 - exp(-far * .55 * _Set.y));
            float z = Fb(p * float2(.9, 2.1) + float2(t * .12, Fb(p * .8) * 1.4)); c *= 1 + .09 * smoothstep(.54, .59, z) - .08 * smoothstep(.41, .36, z); c += float3(.60, .95, .90) * smoothstep(.34, .70, SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p * .33 + n.xz * .12 + float2(t * .03, -t * .02)).r) * .15;
            float fr = pow(1 - saturate(dot(n, -d)), 4); float3 o = reflect(d, n); c = lerp(c, lerp(float3(.80, .90, 1), float3(.36, .62, .96), smoothstep(0, .7, o.y)) * lerp(.8, 1, att), fr * .55); float gl = dot(normalize(float3(-s.x * 2.4, 1, -s.y * 2.4)), normalize(sun - d)); c += float3(1, 1, .96) * smoothstep(.994, .998, gl) * .6 * att;
            float k = Fb(p * 3.4 + float2(t * .5, -t * .7)), fo = smoothstep(.09 + .03 * sin(t * 1.3 + p.x * 3 + p.y * 2), .02, e.y - (k - .5) * .06) * .60; fo = max(fo, smoothstep(.30 + (k - .5) * .34, .06, e.w)); float v = frac(t * .3), R = .15 + v * .9; fo = max(fo, smoothstep(.04, .012, abs(e.w - R + (k - .5) * .05)) * (1 - v) * .7);
            return float4(lerp(c, lerp(_SpireShade.rgb * 1.35, float3(1, 1, 1), att), saturate(fo * _Set.z) * .90), 1);
        }
        // a sheet: u.x across one fall (-1 to 1), u.y from the lip (0) to the pool (1), u.z which fall, u.w how full
        float4 Fall(float4 u, float3 w, float att, float t)
        {
            float s = u.y, x = u.x, run = sqrt(s + .02) * 3.2 - t * 1.55, id = u.z * 7.31; float a = SAMPLE_TEXTURE2D(_Pat, sampler_Pat, float2(x * .10 + id * .37, run * .26)).r, b = Ns(float2(x * 3.5 + id, run * 2.4)), c = Ns(float2(x * 9 + id * 3, run * 5.2 + id));
            float edge = 1 - smoothstep(.84 - s * .16 + (b - .5) * .22, 1.02 - s * .05 + (b - .5) * .14, abs(x)), torn = lerp(1, smoothstep(.10, .42, c * .6 + b * .5), smoothstep(.45, 1, s) * .8); float streak = smoothstep(.50, .66, b * .55 + c * .45 + a * .35), lip = smoothstep(.10, .0, s), foot = smoothstep(.80, 1, s);
            float body = u.w * (.50 + .22 * sin(s * 8 - t * 10 + u.z * 2.4) + .10 * sin(s * 17 - t * 15 + u.z * 5.1)); float al = saturate((body + streak * .42 * _Set.z + lip * .30 + foot * .30 * _Set.z) * _Set.w) * edge * torn;
            float3 col = lerp(float3(.52, .90, .94), float3(.93, 1, 1), saturate(streak + lip * .6 + foot * .8)); col *= lerp(_SpireShade.rgb * 1.30, float3(1.04, 1.03, 1), .35 + .65 * att); return float4(col, al * .92);
        }
        // a jet: u.x from side to side, u.y along it
        float4 Jet(float4 u, float att, float t)
        {
            float s = u.y, r = 1 - u.x * u.x, b = Ns(float2(u.x * 1.6 + u.z * 9, s * 9 - t * 7.5)), c = Ns(float2(u.x * 3 + u.z * 5, s * 26 - t * 17)); float al = smoothstep(.0, .55 + s * .25, r + (b - .5) * .5 * s) * lerp(1, smoothstep(.22, .55, c * .7 + .3 * b), smoothstep(.55, 1, s)) * smoothstep(0, .03, s);
            if (u.z > 399) { float e = Ns(float2(u.x * 2.2 + u.z, s * 7 - t * 5)); al = smoothstep(0, .6, r * (1.05 - s * .5) + (e - .5) * .5 * s) * smoothstep(1.02, .55, s + (e - .5) * .35); } // a plume frays out at its top
            float3 col = lerp(float3(.55, .91, .95), float3(1, 1, 1), saturate(smoothstep(.45, .7, b) * .7 + smoothstep(.55, .95, r) * .55)); return float4(col * lerp(_SpireShade.rgb * 1.32, float3(1.05, 1.03, 1), .35 + .65 * att), al * u.w);
        }
        // where a drop, a breath of mist or a light is now. e: size, weight, sort, brightness. sort 0 drop, 1 mist, 2 light round the crystal, 3 its glow, 4 star on the water
        float4 Bit(float3 p, float3 d, float4 u, float4 e, float t)
        {
            float k = frac(t / u.w + u.z), q = k * u.w; if (e.z < .5) return float4(p + d * q - float3(0, e.y * q * q * .5, 0), e.x * (1 - k * .5)); if (e.z < 1.5) return float4(p + d * q + float3(sin(t * .7 + u.z * 40) * .06, 0, cos(t * .6 + u.z * 30) * .06), e.x * (.5 + k));
            if (e.z < 2.5) { float a = t * .7 + u.z * 6.2831853; return float4(sin(a) * 1.15, 5.7 + .45 * sin(t * 1.1 + u.z * 12.6), cos(a) * 1.15, e.x); } if (e.z < 3.5) return float4(p, e.x * (1 + .05 * sin(t * 1.4))); return float4(p, e.x * pow(max(0.0, sin(t * (1.2 + u.z * 1.7) + u.z * 40)), 4));
        }
        float3 Shine(float4 u, float4 e, float t)
        {
            float r = length(u.xy), k = frac(t / u.w + u.z); if (e.z < .5) return float3(.80, .98, 1) * (smoothstep(1, .55, r) * .8 + smoothstep(.5, 0, r) * .4) * smoothstep(1, .7, k) * e.w; if (e.z < 1.5) return float3(.62, .88, .95) * pow(saturate(1 - r), 1.6) * smoothstep(0, .25, k) * smoothstep(1, .5, k) * e.w;
            if (e.z < 2.5) return float3(1, .88, .55) * (pow(saturate(1 - r), 2.2) * .55 + smoothstep(.34, .22, r)) * e.w; if (e.z < 3.5) return float3(.40, 1, .92) * pow(saturate(1 - r), 2) * e.w;
            return float3(.95, 1, .98) * (max(smoothstep(.06, 0, abs(u.x)) * smoothstep(1, 0, abs(u.y)), smoothstep(.06, 0, abs(u.y)) * smoothstep(1, 0, abs(u.x))) + smoothstep(.24, 0, r)) * e.w;
        }
        ENDHLSL
        Pass
        {
            Name "Water"
            Tags { "LightMode"="UniversalForward" }
            Blend [_Src] [_Dst], Zero One
            ZWrite [_Zw]
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.p); o.d = i.d; o.u = i.u; o.e = i.e; float t = _Time.y * _Set.x;
                if (_Kind > 1.5 && _Kind < 2.5) { float3 x = cross(normalize(i.d), normalize(GetCameraPositionWS() - w)); w += normalize(x + float3(0, .0001, 0)) * i.u.x * i.e.x * (1 + .9 * i.u.y) + float3(1, 0, .6) * sin(t * 2.3 + i.u.z * 9 + i.u.y * 3) * .02 * i.u.y; }
                else if (_Kind > 2.5) { float4 q = Bit(i.p, i.d, i.u, i.e, t); w = TransformObjectToWorld(q.xyz) + (UNITY_MATRIX_V[0].xyz * i.u.x + UNITY_MATRIX_V[1].xyz * i.u.y * (i.e.z > 2.5 && i.e.z < 3.5 ? 1.35 : 1)) * q.w; }
                else if (_Kind > .5) w += normalize(i.d) * sin(t * 3.1 + i.u.z * 1.7 + i.u.y * 5) * .015 * i.u.y;
                o.w = w; o.pos = TransformWorldToHClip(w); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * _Set.x; if (_Kind > 2.5) return half4(ToScreen(Shine(i.u, i.e, t)), 0);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float att = smoothstep(.28, .62, l.shadowAttenuation); float4 c;
                if (_SpireCloud.w > 0) { float2 u = i.w.xz * .022 + t * float2(.018, .011); float f = Ns(u * 1.0) * .65 + Ns(u * 2.3 + 3) * .35; att *= 1 - smoothstep(.50, .60, f) * _SpireCloud.w * .6; }
                if (_Kind < .5 && i.e.z > 2.5) c = Still(i.w, i.e, GetCameraPositionWS(), l.direction, att, t); else if (_Kind < .5) c = Pool(i.w, i.e, GetCameraPositionWS(), l.direction, att, t); else if (_Kind < 1.5) c = Fall(i.u, i.w, att, t); else c = Jet(i.u, att, t);
                float3 lamp = 0; for (int j = 0; j < (int)_SpireLampN; j++) { float3 u = _SpireLampP[j].xyz - i.w; float q = saturate(1 - dot(u, u) / (_SpireLampP[j].w * _SpireLampP[j].w)); lamp += _SpireLampC[j].rgb * q * q * .5; } c.rgb += (c.rgb * .8 + .05) * lamp / (1 + max(lamp.r, max(lamp.g, lamp.b)) * .85);
                float far = distance(GetCameraPositionWS(), i.w); c.rgb *= 1 + _SpireDay.rgb; c.rgb = lerp(c.rgb, _SpireAir.rgb, (1 - exp(-max(far - 14, 0) * _SpireAir.a)) * .78); return half4(ToScreen(max(c.rgb, 0)), saturate(c.a));
            }
            ENDHLSL
        }
    }
}
