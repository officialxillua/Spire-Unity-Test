// The sculpted creatures: the same light, shade and ink as Spire/Paint, the colours from one painted picture.
Shader "Spire/CampFoe"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Flash ("Flash", Color) = (1,1,1,0)
        _Line ("Outline width", Float) = 0.004
        _Glow ("Glow from alpha", Float) = 1
        _World ("Land and houses", Float) = 0
        [NoScaleOffset] _FaceA ("Face, ink", 2D) = "black" {}
        [NoScaleOffset] _FaceB ("Face, share of colour", 2D) = "black" {}
        [NoScaleOffset] _Body ("Painted skin", 2D) = "white" {}
        _Coat ("Another coat, how much", Vector) = (0,0,0,0)
        _Stripe ("A badger", Float) = 0
        _Hot ("Colour that shines, how near", Vector) = (0,0,0,0)
        _Face ("Eye, lid, brow, mouth", Vector) = (0,0,0,0)
        _FaceS ("Eye size, brow height, brow tilt", Vector) = (1,0,0,0)
        _Skin ("Skin", Color) = (.95,.82,.74,1)
        _Eye ("Eye colour", Color) = (.3,.6,.9,1)
        _Brow ("Brow colour", Color) = (.2,.2,.3,1)
        _Lip ("Mouth colour", Color) = (.6,.28,.26,1)
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Coat, _Hot, _Tint, _Flash, _Face, _FaceS, _Skin, _Eye, _Brow, _Lip; float _Line, _Glow, _World, _Stripe;
        CBUFFER_END
        TEXTURE2D(_Body); SAMPLER(sampler_Body); TEXTURE2D(_FaceA); SAMPLER(sampler_FaceA); TEXTURE2D(_FaceB); SAMPLER(sampler_FaceB);
        float4 _SpireShade, _SpireAir, _SpireRim, _SpireCloud; float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        // weather: how much the light of the hour differs from noon (rgb), night (w); wet, snow, gloom
        float4 _SpireDay, _SpireWet;
        float3 Snow(float3 r, float3 n, float3 w, float3 sun, float att)
        {
            if (_SpireWet.y <= 0) return r; float s = smoothstep(1.02 - _SpireWet.y * .80, 1.22 - _SpireWet.y * .80, n.y * .92 + .10 * sin(w.x * 1.7 + sin(w.z * .9) * 2) * sin(w.z * 1.9 + sin(w.x * .7) * 2) + .04 * sin(w.x * 6.1) * sin(w.z * 5.3));
            return lerp(r, lerp(_SpireShade.rgb * 1.22, float3(1.05, 1.05, 1.06), smoothstep(-.05, .45, dot(n, sun)) * att), s * .94);
        }
        float4 _SpireRoomHero;
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float4 c : COLOR; float4 uv : TEXCOORD0; float3 r : TEXCOORD1; float3 rn : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 ToScreen(float3 c)
        {
        #ifdef UNITY_COLORSPACE_GAMMA
            return c;
        #else
            return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
        #endif
        }
        // colours of a material arrive ready for light; the paint thinks in screen colours
        float3 Own(float3 c)
        {
        #ifdef UNITY_COLORSPACE_GAMMA
            return c;
        #else
            return LinearToSRGB(max(c, 0));
        #endif
        }
        float Hash(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        // the maps of what things are made of: rg the relief, b how light, a how smooth. Laid on from three sides, from where a point lay when the figure stood at rest
        TEXTURE2D_ARRAY(_SpireMap); SAMPLER(sampler_SpireMap); float _SpireMapOn;
        float3 Relief(float3 N, float3 w, float2 uv, float2 g)
        {
            float3 a = ddx(w), b = ddy(w); float2 c = ddx(uv), d = ddy(uv); float3 p = cross(b, N), q = cross(N, a); float3 T = p * c.x + q * d.x, B = p * c.y + q * d.y; float k = max(dot(T, T), dot(B, B)); return k < 1e-20 ? 0 : (T * g.x + B * g.y) * rsqrt(k);
        }
        float4 Map(float3 p, float3 rn, float3 N, float3 w, float layer, float size, float deep, out float3 bump)
        {
            float3 k = pow(abs(rn) + 1e-3, 5); k /= k.x + k.y + k.z; float4 o = 0; bump = 0; p /= size; float2 U[3] = { p.zy, p.xz, p.xy }; float W[3] = { k.x, k.y, k.z };
            for (int i = 0; i < 3; i++) { float2 u = U[i]; float4 t = SAMPLE_TEXTURE2D_ARRAY(_SpireMap, sampler_SpireMap, u, layer); o += t * W[i]; bump += Relief(N, w, u, t.rg * 2 - 1) * W[i]; }
            bump *= deep; return o;
        }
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : TEXCOORD2; float4 uv : TEXCOORD3; float3 r : TEXCOORD4; float3 rn : TEXCOORD5; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uv = i.uv; o.r = _World > .5 ? o.w : i.r; o.rn = _World > .5 ? o.n : i.rn; return o;
            }
            float2 Cell(float u, float v, float col, float row) { return float2((col + clamp(u, .015, .985)) / 8, 1 - (row + 1 - clamp(v, .02, .98)) / 5); }
            #pragma multi_compile_fragment _ _SPIRE_PBR
            #include "SpirePbr.hlsl"
            #pragma multi_compile_fragment _ _SPIRE_RT
            #include "SpireRay.hlsl"
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w); if (dot(n, v) < -.12) n = -n; int m = (int)(i.uv.x + .5);
                float3 b = SAMPLE_TEXTURE2D(_Body, sampler_Body, i.uv.yz).rgb; bool own = i.uv.y < -.5; b = pow(max(b, 1e-4), .80) * 1.04; if (own) b = i.c.rgb; b *= Own(_Tint.rgb); float g = i.c.a * _Glow, face = 0;
                if (_Coat.w > 0)
                {
                    float l = max(b.r, max(b.g, b.b)), l0 = l; b = lerp(b, _Coat.rgb * (.45 + l * 1.5), _Coat.w);
                    if (_Stripe > .5) { float3 p = i.r; float x = abs(p.x + .04), f = smoothstep(.52, .60, p.z), k = smoothstep(.40, .34, p.y); b = lerp(b, float3(.13, .12, .16), k); float3 h = lerp(float3(.94, .92, .88), float3(.12, .11, .15), smoothstep(.035, .05, x) * smoothstep(.155, .135, x)); h = lerp(h, float3(.12, .11, .15), smoothstep(.985, .995, p.z)); b = lerp(b, h * (.75 + .4 * saturate(l0 * 2)), f); }
                }
                if (!own && _Hot.w > 0) g = max(g, .55 * smoothstep(_Hot.w, _Hot.w * .4, distance(b, _Hot.rgb)));
                if (m >= 5)
                {
                    float2 q = i.uv.yz - .5; float2 c; float3 cc; g = 0;
                    if (m == 5) { q = q / _FaceS.x + .5; c = Cell(q.x, q.y, _Face.x, _Face.y); cc = Own(_Eye.rgb); }
                    else if (m == 6) { q.y -= _FaceS.y + _FaceS.z * q.x; q += .5; c = Cell(q.x, q.y, _Face.z, 3); cc = Own(_Brow.rgb); }
                    else { q.x /= _FaceS.w > .1 ? _FaceS.w : 1; q += .5; c = Cell(q.x, q.y, _Face.w, 4); cc = Own(_Lip.rgb); }
                    float4 a = SAMPLE_TEXTURE2D_LOD(_FaceA, sampler_FaceA, c, 0); float k = SAMPLE_TEXTURE2D_LOD(_FaceB, sampler_FaceB, c, 0).r;
                    float in_ = step(0, q.x) * step(q.x, 1) * step(0, q.y) * step(q.y, 1); a.a *= in_;
                    b = lerp(i.c.rgb, saturate(a.rgb + k * cc), a.a); face = a.a * (m == 5);
                }
                // what it is made of
                float3 fine = n; float smooth = .5, tone = 1; bool gold = false;
                if (false)
                {
                    float hi = max(b.r, max(b.g, b.b)), lo = min(b.r, min(b.g, b.b)), sat = (hi - lo) / max(hi, .02); float3 bump; float4 q;
                    if (_World > .5)
                    {
                        bool stone = sat < .30; q = Map(i.r, i.rn, n, i.w, stone ? 5 : 6, stone ? 6.2 : 3.4, stone ? .45 : .3, bump); tone = 1 + clamp(q.b * 2 - 1, -.30, .22) * (stone ? .30 : .30); fine = normalize(n + bump); n = normalize(n + bump * .12);
                    }
                    else
                    {
                        gold = m == 3 && b.r > b.b * 1.45 && sat > .3; float L = m == 3 ? (gold ? 7 : 3) : m, size = m == 0 ? .17 : m == 1 ? .20 : m == 2 ? .13 : m == 3 ? (gold ? .115 : .30) : .13, deep = m == 1 ? .22 : m == 2 ? .75 : m == 3 ? .75 : m == 4 ? .8 : .55;
                        q = Map(i.r, i.rn, n, i.w, L, size, deep, bump); tone = 1 + (q.b * 2 - 1) * (m == 1 ? .25 : m == 3 ? (gold ? .60 : .45) : m == 0 ? .34 : .50); smooth = q.a; fine = normalize(n + bump); n = normalize(n + bump * (m == 1 ? .10 : m == 3 ? .20 : .28));
                    }
                    b *= tone;
                }
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w));
                #if defined(_SPIRE_RT)
                float2 seen_ = RaySeen(i.pos); if (distance(GetCameraPositionWS(), i.w) < 180) l.shadowAttenuation = seen_.x;
                #endif
                float d = dot(n, l.direction), att = smoothstep(.28, .62, l.shadowAttenuation); float3 r;
                float ao = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                ao = SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos));
                #endif
                #if defined(_SPIRE_RT)
                ao = min(ao, seen_.y);
                #endif
                float fres = 1 - saturate(dot(n, v)); float3 back = normalize(l.direction * float3(-.8, .35, -.8) + float3(0, .45, 0));
                if (_World > .5)
                {
                    // land and houses: broad brush, soft hue changes, shadows of clouds that wander
                    float s = Noise(i.w * float3(.55, .8, .55)) * .6 + Noise(i.w * 2.1 + 7) * .4 - .5; b *= 1 + s * .16; b = lerp(b, b * float3(1.07, 1.0, .92), saturate(s * 1.6)); b = lerp(b, b * float3(.93, .97, 1.08), saturate(-s * 1.6));
                    float cl = 1; if (_SpireCloud.w > 0) { float2 u = i.w.xz * .022 + _Time.y * float2(.018, .011); float f = Noise(float3(u, 0)) * .65 + Noise(float3(u * 2.3, 3)) * .35; cl = 1 - smoothstep(.50, .60, f) * _SpireCloud.w; }
                    float k = smoothstep(.02, .16, d) * att * cl;
                    float3 dark = b * _SpireShade.rgb * lerp(1, 1.12, saturate(n.y)) + b * _SpireRim.rgb * .10 * saturate(-n.y * .7 + .3);
                    r = lerp(dark, b * float3(1.13, 1.07, .97), k); r = lerp(r, r * float3(.74, .70, .90), (1 - smoothstep(.45, .95, ao)) * .85);
                    r += b * _SpireRim.rgb * pow(fres, 4) * .35 * saturate(n.y + .6);
                }
                else
                {
                    bool skin = m == 1 || m >= 5; float s = d + (skin ? .16 : m == 2 ? .06 : 0);
                    float k = smoothstep(.02, .065, s) * lerp(1, att, .92); if (skin) k = max(k, .0);
                    float3 sh = skin ? float3(.90, .66, .73) : m == 2 ? float3(.66, .60, .82) : m == 3 ? float3(.52, .54, .80) : float3(.54, .51, .77);
                    float3 dark = b * lerp(sh, sh * _SpireShade.rgb * 1.45, .45); r = lerp(dark, b * float3(1.10, 1.05, 1.0), k);
                    // the roundness of a form under the flat tones: fuller towards the light, deeper away from it and towards the ground
                    r *= lerp(skin ? .93 : .80, 1.07, smoothstep(-.35, .95, d)) * lerp(.90, 1.03, saturate(n.y * .6 + .55));
                    // the warm line where light turns into shade
                    float t = smoothstep(-.03, .035, s) * (1 - smoothstep(.05, skin ? .17 : .12, s)) * att; r = lerp(r, b * (skin ? float3(1.10, .64, .60) : float3(1.02, .80, .82)), t * (skin ? .62 : .35));
                    if (m == 3)
                    {
                        // plate and gold: a drawn sky in it, that moves with the eye
                        float3 q = reflect(-v, fine); float e = q.y * .8 + q.x * .25; r = lerp(r, r * .66 + float3(.02, .02, .09), smoothstep(.02, -.10, e) * .55); r += (b * .34 + .09) * smoothstep(.26, .31, e) * (1 - smoothstep(.52, .57, e)) * (.4 + .6 * k);
                        float h = saturate(dot(fine, normalize(v + l.direction))); r += (b * .45 + .42) * smoothstep(.955, .982, h) * att * (.35 + smooth * 1.1); r += b * .30 * pow(h, 18) * (.4 + .6 * k);
                    }
                    else if (m == 2)
                    {
                        float3 h = normalize(v + float3(0, 1.25, 0) + l.direction * .35); float e = dot(normalize(lerp(n, fine, .6)), h) + (Noise(float3(atan2(n.x, n.z + .001) * 5, 0, 0)) - .5) * .030; r += (b * .50 + .06) * smoothstep(.895, .935, e) * (1 - smoothstep(.955, .990, e)) * (.35 + .65 * k);
                    }
                    else if (m == 4) { float h = saturate(dot(fine, normalize(v + l.direction))); r += (b * .34 + .035) * smoothstep(.84, .95, h) * k * (.5 + smooth); }
                    else if (m == 0) { float h = 1 - saturate(dot(fine, v)); r += b * .16 * pow(h, 2.2) * (.35 + .65 * k); }
                    r = lerp(r, r * float3(.80, .74, .92), (1 - smoothstep(.35, .9, ao)) * .5 * (m < 5));
                    float rim = smoothstep(.60, .70, fres) * smoothstep(.0, .35, dot(n, back)); r += (b * .55 + .20) * _SpireRim.rgb * rim * (skin ? .55 : .85) * _SpireRim.a;
                    r = min(r, 1.16 + g * 2); r = lerp(r, b * 1.04, face * .9);
                }
                #if defined(_SPIRE_PBR)
                if (m < 5)
                {
                    float near = saturate(1.5 - distance(GetCameraPositionWS(), i.w) / 14); fine = PbrBump(n, i.w, dot(b, float3(.3, .5, .2)) * .030 * near); float hi = max(b.r, max(b.g, b.b)), grey = 1 - saturate((hi - min(b.r, min(b.g, b.b))) / max(hi, .05) * 4);
                    r = Pbr(r, b, n, fine, v, l.direction, l.color * att * 1.1, PbrSky(reflect(-v, fine), .62, _SpireAir.rgb, _SpireShade.rgb * float3(.44, .40, .36)) * (1 - .45 * _SpireRoomHero.w), ao, lerp(.66, .48, grey), m == 3 ? 1 : grey * .35, .85 * (1 - g));
                }
                #endif
                r *= 1 + _SpireDay.rgb * (_World > .5 ? 1 : 1 - _SpireRoomHero.w);
                float3 lamp = 0;
                for (int j = 0; j < (int)_SpireLampN; j++) { float3 u = _SpireLampP[j].xyz - i.w; float q = saturate(1 - dot(u, u) / (_SpireLampP[j].w * _SpireLampP[j].w)); q *= q; lamp += _SpireLampC[j].rgb * q * (.35 + .65 * smoothstep(-.1, .25, dot(n, normalize(u)))); }
                // many lights at once colour a place, they do not burn it out
                lamp /= 1 + max(lamp.r, max(lamp.g, lamp.b)) * .85; r += (b * .8 + .05) * lamp;
                r = lerp(r, (b * (1.25 + 1.5 * g) + .04) * (1 + .45 * _SpireDay.w), g);
                float dist = distance(GetCameraPositionWS(), i.w); float3 air = lerp(_SpireAir.rgb, _SpireRim.rgb, pow(saturate(dot(-v, l.direction)), 5) * .55);
                r = lerp(r, air, (1 - exp(-max(dist - 14, 0) * _SpireAir.a)) * .78 * (1 - g * .6));
                r = lerp(r, Own(_Flash.rgb) * 1.15, _Flash.a);
                return half4(ToScreen(max(r, 0)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 pos : SV_POSITION; float4 c : TEXCOORD0; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                float3 w = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(dot(i.t.xyz, i.t.xyz) > .01 ? i.t.xyz : i.n);
                float far = distance(GetCameraPositionWS(), w), on = step(i.c.a * _Glow, .5) * step(i.uv.x, 4.5) * step(_World, .5);
                w += n * _Line * clamp(far * .24, .45, 3.4) * on; if (on * _Line < 1e-6) { o.pos = float4(2, 2, 2, 1); o.c = 0; return o; }
                o.pos = TransformWorldToHClip(w); o.c = i.c; o.c.a = i.uv.x; return o;
            }
            half4 frag(V i) : SV_Target { float3 ink = i.c.a > .5 && i.c.a < 1.5 ? float3(.52, .26, .28) : float3(.27, .20, .36); return half4(ToScreen(lerp(i.c.rgb * Own(_Tint.rgb) * ink, Own(_Flash.rgb), _Flash.a * .7)), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float3 _LightDirection;
            float4 vert(A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n), _LightDirection));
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
            float4 vert(A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.pos = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
