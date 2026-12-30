// The portals and the mirror frame: the game's own colours, with the strokes of the city's stone, gold and cloth and in its light (as Spire/Paint lays it on houses), and what glows by itself: crystals, lanterns, fire.
Shader "Spire/Gate"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Paint", 2D) = "white" {}
        [NoScaleOffset] _Surf ("What it is made of", 2D) = "black" {}
        _Kind ("0 tower, 1 arena, 2 mirror", Float) = 0
        _Mid ("How high the whirl sits", Float) = 0
        _R ("How wide the whirl is", Float) = 0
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
            float _Kind, _Mid, _R;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_Surf); SAMPLER(sampler_Surf); TEXTURE2D_ARRAY(_SpireMap); SAMPLER(sampler_SpireMap); float _SpireMapOn;
        float4 _SpireShade, _SpireAir, _SpireRim, _SpireCloud, _SpireDay, _SpireWet; float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
        V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
        float3 Relief(float3 N, float3 w, float2 uv, float2 g)
        {
            float3 a = ddx(w), b = ddy(w); float2 c = ddx(uv), d = ddy(uv); float3 p = cross(b, N), q = cross(N, a); float3 T = p * c.x + q * d.x, B = p * c.y + q * d.y; float k = max(dot(T, T), dot(B, B)); return k < 1e-20 ? 0 : (T * g.x + B * g.y) * rsqrt(k) * (dot(a, p) < 0 ? -1 : 1);
        }
        // the strokes of a surface, laid on from three sides: rg the relief, b how light, a how smooth
        float4 Map(float3 p, float3 rn, float3 N, float3 w, float layer, float size, float deep, out float3 bump)
        {
            float3 k = pow(abs(rn) + 1e-3, 5); k /= k.x + k.y + k.z; float4 o = 0; bump = 0; p /= size; float2 U[3] = { p.zy, p.xz, p.xy }; float W[3] = { k.x, k.y, k.z };
            for (int i = 0; i < 3; i++) { float2 u = U[i]; float4 t = SAMPLE_TEXTURE2D_ARRAY(_SpireMap, sampler_SpireMap, u, layer); o += t * W[i]; bump += Relief(N, w, u, t.rg * 2 - 1) * W[i]; }
            bump *= deep; return o;
        }
        float3 Snow(float3 r, float3 n, float3 w, float3 sun, float att)
        {
            if (_SpireWet.y <= 0) return r; float s = smoothstep(1.02 - _SpireWet.y * .80, 1.22 - _SpireWet.y * .80, n.y * .92 + .10 * sin(w.x * 1.7 + sin(w.z * .9) * 2) * sin(w.z * 1.9 + sin(w.x * .7) * 2) + .04 * sin(w.x * 6.1) * sin(w.z * 5.3));
            return lerp(r, lerp(_SpireShade.rgb * 1.22, float3(1.05, 1.05, 1.06), smoothstep(-.05, .45, dot(n, sun)) * att), s * .94);
        }
        ENDHLSL
        Pass
        {
            Name "Paint"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SPIRE_PBR
            #include "SpirePbr.hlsl"
            #pragma multi_compile_fragment _ _SPIRE_RT
            #include "SpireRay.hlsl"
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w), b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb; int L = (int)(SAMPLE_TEXTURE2D(_Surf, sampler_Surf, i.uv).r * 255.0 / 20.0 + .5);
                if (L == 7) b = b * 1.22 + float3(.03, .02, 0);
                // 0 cloth, 1 plain, 2 steel, 5 stone, 7 engraved gold, 12 what glows
                float3 form = n, fine = n; float metal = L == 2 || L == 7 ? 1 : 0, rough = L == 5 ? .80 : L == 7 ? .34 : L == 2 ? .26 : L == 0 ? .88 : .62, g = L == 12 ? 1 : 0;
                if (_SpireMapOn > .5 && (L == 0 || L == 5 || L == 7))
                {
                    float3 bump, p = TransformWorldToObject(i.w), rn = TransformWorldToObjectNormal(form); float4 q = Map(p, rn, n, i.w, L, L == 5 ? 1.9 : L == 7 ? .22 : .5, L == 7 ? .45 : .42, bump); float t = (q.b * 2 - 1) * lerp(1, .45, saturate((distance(GetCameraPositionWS(), i.w) - 14) / 40));
                    b *= 1 + t * (L == 7 ? .60 : .56); b *= lerp(float3(1, 1, 1), t < 0 ? float3(.95, .93, 1.10) : float3(1.06, 1.02, .94), saturate(abs(t) * 1.3)); fine = normalize(n + bump); n = normalize(n + bump * .30); rough -= (q.a - .35) * .3;
                }
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float ao = 1;
                #if defined(_SPIRE_RT)
                float2 seen_ = RaySeen(i.pos); if (distance(GetCameraPositionWS(), i.w) < 180) l.shadowAttenuation = seen_.x;
                #endif
                #if defined(_SCREEN_SPACE_OCCLUSION)
                ao = SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos));
                #endif
                #if defined(_SPIRE_RT)
                ao = min(ao, seen_.y);
                #endif
                float d = dot(n, l.direction), att = smoothstep(.28, .62, l.shadowAttenuation), fres = 1 - saturate(dot(n, v));
                float cl = 1; if (_SpireCloud.w > 0) { float2 u = i.w.xz * .022 + _Time.y * float2(.018, .011); float f = Noise(float3(u, 0)) * .65 + Noise(float3(u * 2.3, 3)) * .35; cl = 1 - smoothstep(.50, .60, f) * _SpireCloud.w; }
                float k = smoothstep(.02, .16, d) * att * cl; float3 dark = b * _SpireShade.rgb * lerp(1, 1.12, saturate(n.y)) + b * _SpireRim.rgb * .10 * saturate(-n.y * .7 + .3), r = lerp(dark, b * float3(1.13, 1.07, .97), k);
                r = lerp(r, r * float3(.74, .70, .90), (1 - smoothstep(.45, .95, ao)) * .85); r += b * _SpireRim.rgb * pow(fres, 4) * .35 * saturate(n.y + .6);
                // gold and steel: a drawn sky in them that moves with the eye
                { float3 q = reflect(-v, fine); float e = q.y * .8 + q.x * .25; float3 s = lerp(r, r * .62 + float3(.02, .01, .06), smoothstep(.02, -.10, e) * .55); s += (b * .40 + .06) * smoothstep(.24, .32, e) * (1 - smoothstep(.52, .60, e)) * (.4 + .6 * k); float h = saturate(dot(fine, normalize(v + l.direction))); s += (b * .5 + .35) * smoothstep(.94, .985, h) * att * (1.25 - rough); r = lerp(r, s, metal); }
                #if defined(_SPIRE_PBR)
                { float3 sky_ = PbrSky(reflect(-v, fine), rough, _SpireAir.rgb, _SpireShade.rgb * float3(.44, .40, .36));
                #if defined(_SPIRE_RT)
                if (metal > .4 && distance(GetCameraPositionWS(), i.w) < 40) { float4 mi = RayMirror(i.pos, mul((float3x3)UNITY_MATRIX_V, fine - form).xy * .06, rough); sky_ = lerp(sky_, mi.rgb * 1.2, mi.a); }
                #endif
                r = Pbr(r, b, form, fine, v, l.direction, l.color * att * 1.1, sky_, ao, rough, metal, .85 * (1 - g)); }
                #endif
                r = Snow(r, n, i.w, l.direction, att); r *= 1 - .20 * _SpireWet.x * smoothstep(.75, .95, n.y); r *= 1 + _SpireDay.rgb;
                float3 lamp = 0; for (int j = 0; j < (int)_SpireLampN; j++) { float3 u = _SpireLampP[j].xyz - i.w; float q = saturate(1 - dot(u, u) / (_SpireLampP[j].w * _SpireLampP[j].w)); q *= q; lamp += _SpireLampC[j].rgb * q * (.35 + .65 * smoothstep(-.1, .25, dot(n, normalize(u)))); }
                // the whirl lights its own arch, by night far more than by day
                if (_R > 0) { float3 u = TransformObjectToWorld(float3(0, _Mid, -.55 * _R)) - i.w; float q = saturate(1 - dot(u, u) / (7.5 * _R * _R)); lamp += (_Kind < .5 ? float3(.34, .95, .84) : float3(1.05, .46, .18)) * q * q * (.15 + .85 * smoothstep(-.15, .55, dot(n, normalize(u)))) * (.10 + 1.35 * _SpireDay.w) * (_Kind < .5 ? 1 : 1 + .12 * sin(_Time.y * 7.3) * sin(_Time.y * 4.1)); }
                lamp /= 1 + max(lamp.r, max(lamp.g, lamp.b)) * .85; r += (b * .8 + .05) * lamp;
                r = lerp(r, (b * (1.12 + .08 * sin(_Time.y * 1.4)) + .05) * (1 + .45 * _SpireDay.w) + pow(fres, 2) * b * .5, g);
                float dist = distance(GetCameraPositionWS(), i.w); float3 air = lerp(_SpireAir.rgb, _SpireRim.rgb, pow(saturate(dot(-v, l.direction)), 5) * .55); r = lerp(r, air, (1 - exp(-max(dist - 14, 0) * _SpireAir.a)) * .78 * (1 - g * .6));
                return half4(ToScreen(max(r, 0)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex shade
            #pragma fragment frag
            float3 _LightDirection;
            float4 shade(A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i); float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n), _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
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
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
