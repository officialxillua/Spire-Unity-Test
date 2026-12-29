// Spire's thick grass. One small tuft is drawn many times straight from a list on the graphics card (Scripts/Grass.cs), so the processor does next to nothing.
// It takes the colour of the lawn it stands on, root dark, tip light, leans in the wind and makes way for the hero. It throws no shadow, it only catches them.
Shader "Spire/Grass"
{
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Name "Grass"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Tuft { float3 p; uint q; };
            StructuredBuffer<Tuft> _Tufts; int _First, _Count; float4 _Grass; // what share of a square stands, the width of a blade, where the lawn ends, how tall
            float4 _GrassHero;
            float4 _SpireShade, _SpireAir, _SpireRim, _SpireCloud; float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        // weather: how much the light of the hour differs from noon (rgb), night (w); wet, snow, gloom
        float4 _SpireDay, _SpireWet;
        float3 Snow(float3 r, float3 n, float3 w, float3 sun, float att)
        {
            if (_SpireWet.y <= 0) return r; float s = smoothstep(1.02 - _SpireWet.y * .80, 1.22 - _SpireWet.y * .80, n.y * .92 + .10 * sin(w.x * 1.7 + sin(w.z * .9) * 2) * sin(w.z * 1.9 + sin(w.x * .7) * 2) + .04 * sin(w.x * 6.1) * sin(w.z * 5.3));
            return lerp(r, lerp(_SpireShade.rgb * 1.22, float3(1.05, 1.05, 1.06), smoothstep(-.05, .45, dot(n, sun)) * att), s * .94);
        }
            struct A { float3 p : POSITION; float4 u : TEXCOORD0; uint id : SV_InstanceID; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 lit : TEXCOORD1; float3 dark : TEXCOORD2; float4 air : TEXCOORD3; };
            float3 ToScreen(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            }
            float Hash(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float4 _SpireWind; // the wind of Scripts/Breeze.cs: where to, how hard, its clock
            float SpireGust(float2 p)
            {
                float t = _SpireWind.w, s = dot(p, _SpireWind.xy), c = p.x * _SpireWind.y - p.y * _SpireWind.x, slow = .5 + .5 * sin(t * .11 + .7 * sin(t * .047));
                return max(0, (.38 + .62 * slow) * (.55 + .42 * sin(s * .055 - t * 1.05 + 1.3 * sin(c * .021 + t * .07)) + .24 * sin(s * .13 - t * 2.1 + c * .045)));
            }
            float Noise(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            // where a corner of a blade stands. m: root of the blade and its yaw, u: along the blade, across it, chance, lean
            float3 Stand(float3 m, float4 u, float3 at, float high, float share, float time, float3 cam)
            {
                float c = frac(sin(dot(at.xz, float2(12.9898, 78.233))) * 43758.5453), turn = c * 6.2832, far = distance(cam, at);
                high *= saturate((_Grass.x - share) * 9) * saturate((_Grass.z - far) / 7) * _Grass.w * (.72 + .5 * u.z);
                float2 r = float2(m.x * cos(turn) + m.y * sin(turn), m.y * cos(turn) - m.x * sin(turn)) * 1.25; float a = m.z + turn; float2 o = float2(sin(a), cos(a)), s = float2(o.y, -o.x);
                float t = u.x, bend = (.16 + .62 * u.w) * t * t; float3 w = at + float3(r.x, 0, r.y); w.xz += o * bend * high + s * u.y * _Grass.y * (1 - t * t * .82); w.y += high * (t - .30 * bend * t) - .02;
                // a gust that runs over the lawn, and a small tremble on top
                float g = SpireGust(at.xz) * _SpireWind.z, z = sin(time * 3.1 + at.x * .9 - at.z * .7 + u.z * 3) * (.12 + .25 * g); w.xz += (_SpireWind.xy * (g * .52 + z * .30) + float2(_SpireWind.y, -_SpireWind.x) * z * .22) * high * t * t; w.y -= g * g * .10 * high * t * t;
                float2 d = w.xz - _GrassHero.xz; float l = length(d), k = saturate(1 - l / _GrassHero.w) * saturate(1 - abs(at.y - _GrassHero.y) * .8); w.xz += d / max(l, .05) * k * .30 * t; w.y -= k * high * .62 * t;
                return w;
            }
            float3 Colour(float3 lawn, float3 at, float4 u)
            {
                float s = Noise(at * float3(.55, .8, .55)) * .6 + Noise(at * 2.1 + 7) * .4 - .5; float3 b = lawn * (1 + s * .22); b = lerp(b, b * float3(1.12, 1.02, .84), saturate(s * 1.8)); b = lerp(b, b * float3(.86, .97, 1.08), saturate(-s * 1.8));
                float3 low = b * float3(.62, .74, .70), top = b * float3(1.20, 1.16, .92) + float3(.05, .06, 0); return lerp(low, top, smoothstep(0, 1, u.x)) * (.90 + .20 * u.z);
            }
            float Cloud(float3 w) { if (_SpireCloud.w <= 0) return 1; float2 u = w.xz * .022 + _Time.y * float2(.018, .011); float f = Noise(float3(u, 0)) * .65 + Noise(float3(u * 2.3, 3)) * .35; return 1 - smoothstep(.50, .60, f) * _SpireCloud.w; }
            float3 Lamps(float3 b, float3 w)
            {
                float3 lamp = 0; for (int j = 0; j < (int)_SpireLampN; j++) { float3 u = _SpireLampP[j].xyz - w; float q = saturate(1 - dot(u, u) / (_SpireLampP[j].w * _SpireLampP[j].w)); q *= q; lamp += _SpireLampC[j].rgb * q * .8; }
                lamp /= 1 + max(lamp.r, max(lamp.g, lamp.b)) * .85; return (b * .8 + .05) * lamp;
            }
            V vert(A i)
            {
                Tuft f = _Tufts[_First + i.id]; float3 lawn = float3(f.q & 255, (f.q >> 8) & 255, (f.q >> 16) & 255) / 255; float high = (f.q >> 24) / 255.0 * 1.6; float3 cam = GetCameraPositionWS();
                V o; o.w = Stand(i.p, i.u, f.p, high, (i.id + .5) / _Count, _Time.y, cam); o.pos = TransformWorldToHClip(o.w);
                float3 b = Colour(lawn, f.p, i.u), sun = _MainLightPosition.xyz, v = normalize(cam - o.w); float cl = Cloud(f.p);
                o.dark = b * _SpireShade.rgb * 1.06; o.lit = lerp(o.dark, b * float3(1.13, 1.07, .97) + b * _SpireRim.rgb * pow(saturate(dot(-v, sun)), 4) * .35 * i.u.x, cl); if (_SpireWet.y > 0) { float sn = _SpireWet.y * smoothstep(.10, .75, i.u.x) * .92; o.dark = lerp(o.dark, _SpireShade.rgb * 1.2, sn); o.lit = lerp(o.lit, float3(1.04, 1.04, 1.06), sn); } o.dark *= 1 + _SpireDay.rgb; o.lit *= 1 + _SpireDay.rgb; float3 lamp = Lamps(b, o.w); o.dark += lamp; o.lit += lamp;
                o.air = float4(lerp(_SpireAir.rgb, _SpireRim.rgb, pow(saturate(dot(-v, sun)), 5) * .55), (1 - exp(-max(distance(cam, o.w) - 14, 0) * _SpireAir.a)) * .78); return o;
            }
            half4 frag(V i) : SV_Target
            {
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float3 r = lerp(i.dark, i.lit, smoothstep(.28, .62, l.shadowAttenuation)); return half4(ToScreen(max(lerp(r, i.air.rgb, i.air.a), 0)), 1);
            }
            ENDHLSL
        }
    }
}
