// The walls of the city (CityWalls.cs): Spire/Camp with a picture of directions, so that far fewer corners show the same carving. _Cut: the picture has holes (webs, leaves). _Hand: the picture of the hand made parts, whose cloth blows and whose flames flicker.
Shader "Spire/Wall"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _Pic ("Colours", 2D) = "white" {}
        [NoScaleOffset] _Gold ("Gold, light, open air", 2D) = "black" {}
        [NoScaleOffset] _Nrm ("Direction", 2D) = "bump" {}
        _Flash ("Flash", Color) = (1,1,1,0)
        _Line ("Outline width", Float) = 0.004
        _Glow ("Glow from alpha", Float) = 1
        _World ("Land and houses", Float) = 0
        _Cut ("Holes", Float) = 0
        _Hand ("Hand made", Float) = 0
        [NoScaleOffset] _FaceA ("Face, ink", 2D) = "black" {}
        [NoScaleOffset] _FaceB ("Face, share of colour", 2D) = "black" {}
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
            float4 _Tint, _Flash, _Face, _FaceS, _Skin, _Eye, _Brow, _Lip; float _Line, _Glow, _World, _Dith, _Cut, _Hand;
        CBUFFER_END
        // 0 whole; above 0 how far it has come, below 0 how far the one before it has gone
        void Weave(float2 p) { if (_Dith == 0) return; float q = frac(52.9829189 * frac(dot(floor(p), float2(.06711056, .00583715)))); clip(_Dith > 0 ? _Dith - q - .001 : q + _Dith); }

        TEXTURE2D(_Pic); SAMPLER(sampler_Pic); TEXTURE2D(_Gold); SAMPLER(sampler_Gold); TEXTURE2D(_Nrm); SAMPLER(sampler_Nrm);
        // a piece is one quarter and its mirror images: s.xy which, s.zw how far this corner is bent round (sine, cosine)
        float3 Fine(float2 uv, float4 s) { float3 o = SAMPLE_TEXTURE2D(_Nrm, sampler_Nrm, uv).rgb * 2 - 1; o.xz *= sign(s.xy); float2 r = normalize(s.zw); o = float3(o.x * r.y + o.z * r.x, o.y, o.x * r.x - o.z * r.y); return normalize(TransformObjectToWorldNormal(o)); } TEXTURE2D(_FaceA); SAMPLER(sampler_FaceA); TEXTURE2D(_FaceB); SAMPLER(sampler_FaceB);
        float4 _SpireShade, _SpireAir, _SpireRim, _SpireCloud; float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        // weather: how much the light of the hour differs from noon (rgb), night (w); wet, snow, gloom
        float4 _SpireDay, _SpireWet, _SpireRoomHero;
        float3 Snow(float3 r, float3 n, float3 w, float3 sun, float att)
        {
            if (_SpireWet.y <= 0) return r; float s = smoothstep(1.02 - _SpireWet.y * .80, 1.22 - _SpireWet.y * .80, n.y * .92 + .10 * sin(w.x * 1.7 + sin(w.z * .9) * 2) * sin(w.z * 1.9 + sin(w.x * .7) * 2) + .04 * sin(w.x * 6.1) * sin(w.z * 5.3));
            return lerp(r, lerp(_SpireShade.rgb * 1.22, float3(1.05, 1.05, 1.06), smoothstep(-.05, .45, dot(n, sun)) * att), s * .94);
        }
        struct A { float4 p : POSITION; float4 n : NORMAL; float4 t : TANGENT; float4 c : COLOR; float4 uv : TEXCOORD0; float3 r : TEXCOORD1; float3 rn : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        // where the wind takes a corner; w: 1 at a flame
        float4 Blow(float3 p, float2 uv)
        {
            if (_Hand < .5) return float4(p, 0); float2 c = frac(uv) * 2048; c.y = 2048 - c.y; float t = _Time.y, f = 0; if (c.y <= 1840) return float4(p, 0);
            if (c.x > 1248 && c.x < 1456) { f = saturate(1 - (c.y - 1840) / 208); float a = t * 7 + p.x * 3 + p.z * 2; p.x += sin(a + f * 3) * .10 * f; p.z += cos(a * .8 + f * 4) * .10 * f; p.y += sin(t * 11 + p.x * 5) * .10 * f; f = 1; }
            else if (c.x < 416 && c.x > 208 || c.x > 1456 && c.x < 1664) { float h = (c.y - 1840) / 208; p += float3(.6, 0, .5) * sin(t * 1.5 + p.x * .7 + p.z * .4 - h * 2) * .10 * h * h; }
            return float4(p, f);
        }
        void Holes(float2 uv) { if (_Cut > .5) clip(SAMPLE_TEXTURE2D(_Pic, sampler_Pic, uv).a - .42); }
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
        // a door that stands open (Inside.cs). 1: the eye is in the street, what lies behind the doorway gives way to the room. 2: the eye is in the room, only what lies beyond the doorway is seen
        float4x4 _SpireDoorM; float4 _SpireDoorS;
        void Doorway(float3 w)
        {
            if (_SpireDoorS.z < .5) return; float3 p = mul(_SpireDoorM, float4(w, 1)).xyz, c = mul(_SpireDoorM, float4(GetCameraPositionWS(), 1)).xyz; bool thru = false;
            if ((c.z > 0) != (p.z > 0)) { float3 q = lerp(c, p, c.z / (c.z - p.z)); thru = abs(q.x) < _SpireDoorS.x && q.y > -.02 && q.y < _SpireDoorS.y; }
            if (_SpireDoorS.z < 1.5 ? thru : _World > .5 && !(thru && p.z > 0)) discard;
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
        TEXTURE2D(_SpireRock); SAMPLER(sampler_SpireRock);
        float4 Rock(float3 p, float3 rn, float3 N, float3 w, float deep, out float3 bump)
        {
            float3 k = pow(abs(rn) + 1e-3, 5); k /= k.x + k.y + k.z; float4 o = 0; bump = 0; float3 a = p / 11, b = p / 37 + .37; float2 U[3] = { a.zy, a.xz, a.xy }, S[3] = { b.zy, b.xz, b.xy }; float W[3] = { k.x, k.y, k.z };
            for (int i = 0; i < 3; i++) { float4 t = SAMPLE_TEXTURE2D(_SpireRock, sampler_SpireRock, U[i]), q = SAMPLE_TEXTURE2D(_SpireRock, sampler_SpireRock, S[i]); t = float4(lerp(t.rg, q.rg, .45), t.b * .62 + q.b * .38, t.a); o += t * W[i]; bump += Relief(N, w, U[i], t.rg * 2 - 1) * W[i]; }
            bump *= deep; return o;
        }
        // roofs: the tiles run along the eaves and hang down the slope, whichever way the house stands
        float4 Tiles(float3 p, float3 rn, float3 N, float3 w, float layer, float size, float deep, out float3 bump)
        {
            float a = round(atan2(rn.x, rn.z) * 2.5464791) / 2.5464791; float2 u = float2(p.x * cos(a) - p.z * sin(a), p.y / sqrt(max(1 - rn.y * rn.y, .08))) / size;
            float4 t = SAMPLE_TEXTURE2D_ARRAY(_SpireMap, sampler_SpireMap, u, layer); bump = Relief(N, w, u, t.rg * 2 - 1) * deep; return t;
        }
        // what a piece of land or house is made of, by its colour and by how it lies: 5 stone, 6 wood, 8 grass, 9 roof, 10 plaster, 11 paving, 12 brick, 0 cloth
        #include "SpireHue.hlsl"
        float Kind(float3 b, float sat, float up, float y)
        {
            float hi = max(b.r, max(b.g, b.b)); bool green = b.g > b.r * 1.04 && b.g > b.b * 1.12, warm = b.r > b.g * 1.12 && b.g > b.b * 1.02, brown = warm && sat > .44 && b.r < b.g * 2.3 && hi < .82;
            if (green && up > .6) return 8;
            if (_SpireCloud.w > 0 && y > 3.2 && up > .22 && up < .96 && !brown && (sat > .22 || b.r < .62)) return 9;
            if (warm && up < .3 && hi > .52 && sat > .52 && b.r > b.g * 1.55 && b.r < b.g * 2.24 && b.g < b.b * 1.60) return 12;
            if (brown) return 6; if (b.b > b.r * 1.18 && b.b > b.g * 1.03 && sat < .36 && hi < .75) return 3;
            if (up > .75) return sat < .5 ? 11 : 6;
            if (hi > .89 && sat < .60) return 10;
            if (sat < (warm ? .47 : .24)) return 5;
            return sat < .52 ? 10 : 0;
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
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : TEXCOORD2; float4 uv : TEXCOORD3; float3 r : TEXCOORD4; float3 rn : TEXCOORD5; float2 k : TEXCOORD6; float2 at : TEXCOORD7; float4 s : TEXCOORD8; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                float4 bl = Blow(i.p.xyz, i.uv.xy); o.w = TransformObjectToWorld(bl.xyz); o.pos = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.n.xyz); o.c = i.c; o.uv = i.uv; o.r = _World > .5 ? o.w : i.r; o.rn = o.n; o.at = i.uv.xy; o.c = float4(i.n.w, bl.w, 0, 0); o.k = float2(1, o.w.y - TransformObjectToWorld(float3(0, 0, 0)).y); o.uv = 0; o.s = i.t; return o;
            }
            float2 Cell(float u, float v, float col, float row) { return float2((col + clamp(u, .015, .985)) / 8, 1 - (row + 1 - clamp(v, .02, .98)) / 5); }
            #pragma multi_compile_fragment _ _SPIRE_PBR
            #include "SpirePbr.hlsl"
            #pragma multi_compile_fragment _ _SPIRE_RT
            #include "SpireRay.hlsl"
            half4 frag(V i) : SV_Target
            { Weave(i.pos.xy); Doorway(i.w); Holes(i.at);
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w); if (dot(n, v) < -.02) { n = -n; i.rn = -i.rn; } int m = (int)(i.uv.x + .5); { float3 fn_ = Fine(i.at, i.s); n = dot(fn_, n) > -.2 ? normalize(fn_ + n * .15) : n; i.rn = n; }
                float4 go_ = SAMPLE_TEXTURE2D(_Gold, sampler_Gold, i.at); float3 b = SAMPLE_TEXTURE2D(_Pic, sampler_Pic, i.at).rgb * lerp(.66, 1, saturate(go_.b * 1.12)) * Own(_Tint.rgb); float g = max(smoothstep(.35, .75, go_.g) * .55 * _Glow, step(.5, i.c.g) * .6), face = 0; i.k.x = go_.r > .5 ? 7 : 1;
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
                float3 fine = n, form = n; float smooth = .5, tone = 1, rough = .85, metal = 0; bool gold = false;
                if (_SpireMapOn > .5 && m < 5 && g < .3)
                {
                    float hi = max(b.r, max(b.g, b.b)), lo = min(b.r, min(b.g, b.b)), sat = (hi - lo) / max(hi, .02); float3 bump; float4 q;
                    if (_World > .5)
                    {
float L = i.k.x > -.5 ? floor(i.k.x + .5) : Kind(b, sat, i.rn.y, i.k.y); float rr_ = 0; if (_SpireHueOn > .5 && L == 6 && i.k.x <= -.5 && _SpireCloud.w > 0 && i.k.y > 3.2 && i.rn.y > .22 && i.rn.y < .96 && hi > .5 && b.r > b.g * 1.7) L = 9; bool flat_ = L > .5 && L < 1.5; if (L == 3 || L == 7 || L == 4) b *= 1; float size = L == 5 ? 4.0 : L == 12 ? 1.7 : L == 6 ? 2.2 : L == 8 ? 5.0 : L == 9 ? 2.6 : L == 10 ? 5.2 : L == 11 ? 4.2 : L == 3 ? .8 : L == 7 ? .4 : 1.6, deep = L == 5 ? .42 : L == 9 ? .5 : L == 8 ? .22 : .3, full = L == 5 ? .56 : L == 9 ? .78 : L == 8 ? .52 : L == 6 ? .62 : L == 11 ? .46 : L == 12 ? .62 : L == 10 ? .30 : .26;
                        if (flat_) { q = .5; bump = 0; } else if (L == 13) { q = Rock(i.r, i.rn, n, i.w, .5, bump); full = 1.05; } else if (L == 9) q = Tiles(i.r, i.rn, n, i.w, L, size, deep, bump); else q = Map(i.r, i.rn, n, i.w, L > 11.5 ? 5 : L, size, deep, bump);
                        // dark strokes lean to lilac, light ones to the sun; far away the strokes grow quiet
                        float t = (q.b * 2 - 1) * lerp(1, L == 13 ? .85 : .55, saturate((distance(GetCameraPositionWS(), i.w) - 25) / 60)); if (_SpireHueOn > .5 && L > 2.5 && L != 4) b *= Hue(i.r, i.rn, i.w, L, L == 13 ? 11 : size, rr_); else { tone = 1 + t * full; b *= lerp(float3(1, 1, 1), t < 0 ? float3(.95, .94, 1.10) : float3(1.06, 1.02, .93), saturate(abs(t) * 1.2)); } fine = normalize(n + bump); if (L == 3 || L == 7) { float3 hv = normalize(v + _MainLightPosition.xyz); float gl = saturate(dot(n, hv)), sky = saturate(reflect(-v, n).y); b = b * lerp(.82, 1.12, smoothstep(.1, .9, sky)) + smoothstep(.93, .985, gl) * (L == 3 ? float3(.42, .46, .52) : float3(.50, .40, .16)); } n = normalize(n + bump * (L == 13 ? .9 : L == 5 || L == 9 ? .32 : .16));
                    #if defined(_SPIRE_PBR)
                        rough = (L == 5 ? .80 : L == 6 ? .66 : L == 8 ? .95 : L == 9 ? .58 : L == 10 ? .88 : L == 11 ? .68 : L == 12 ? .76 : L == 3 ? .46 : L == 7 ? .34 : .85) - (q.a - .35) * .45 + rr_; metal = L == 7 ? 1 : L == 3 ? .7 : 0; rough *= 1 - .55 * _SpireWet.x * saturate(i.rn.y + .2);
                        { float3 more; bool grain = L == 6 || L == 8 || L == 3 || L == 7; Map(i.r, i.rn, form, i.w, grain ? L : 4, grain ? size * .37 : .9, L == 8 ? .15 : L == 6 ? .14 : .26, more); fine = normalize(fine + bump * .8 + more * saturate(1.4 - distance(GetCameraPositionWS(), i.w) / 16) * (L == 1 ? 0 : 1)); }
                    #endif
                    }
                    else
                    {
                        gold = m == 3 && b.r > b.b * 1.45 && sat > .3; float L = m == 3 ? (gold ? 7 : 3) : m, size = m == 0 ? .46 : m == 1 ? .30 : m == 2 ? .24 : m == 3 ? (gold ? .15 : .34) : .30, deep = m == 1 ? .12 : m == 2 ? .60 : m == 3 ? .60 : m == 4 ? .55 : .40;
                        q = Map(i.r, i.rn, n, i.w, L, size, deep, bump); float t = q.b * 2 - 1; tone = 1 + t * (m == 1 ? .16 : m == 3 ? (gold ? .55 : .42) : m == 0 ? .34 : m == 2 ? .40 : .46); if (m != 1) b *= lerp(float3(1, 1, 1), t < 0 ? float3(.95, .93, 1.10) : float3(1.06, 1.02, .94), saturate(abs(t) * 1.4)); smooth = q.a; fine = normalize(n + bump); n = normalize(n + bump * (m == 1 ? .10 : m == 3 ? .20 : .28));
                    #if defined(_SPIRE_PBR)
                        metal = m == 3 ? 1 : 0; rough = m == 3 ? lerp(.52, .20, smooth) : m == 4 ? lerp(.68, .38, smooth) : m == 1 ? .58 : m == 2 ? .52 : .88;
                    #endif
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
                    r += b * _SpireRim.rgb * pow(fres, 4) * .35 * saturate(n.y + .6); if (i.k.x > 2.5 && i.k.x < 3.5 || i.k.x > 6.5 && i.k.x < 7.5) { float e = reflect(-v, fine).y; r += (b * .30 + .06) * smoothstep(.24, .32, e) * (1 - smoothstep(.55, .62, e)) * (.4 + .6 * k); }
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
                { float hold = _World > .5 ? 1 : m >= 5 ? 0 : m == 1 ? .30 : m == 2 ? .35 : .9; float3 sky_ = PbrSky(reflect(-v, fine), rough, _SpireAir.rgb, _SpireShade.rgb * float3(.44, .40, .36)) * (_World > .5 ? 1 : 1 - .45 * _SpireRoomHero.w);
                #if defined(_SPIRE_RT)
                if ((metal > .4 || rough < .62) && hold > .2 && distance(GetCameraPositionWS(), i.w) < 70) { float4 mi = RayMirror(i.pos, mul((float3x3)UNITY_MATRIX_V, fine - form).xy * .06, saturate(rough * lerp(1, .45, metal))); float show = metal * mi.a; r *= 1 - .45 * show; rough = lerp(rough, rough * .6, show); sky_ = lerp(sky_, mi.rgb * (1 + .30 * show), mi.a); }
                #endif
                r = Pbr(r, b, form, fine, v, l.direction, l.color * att * 1.1, sky_, ao, rough, metal, hold * (1 - g)); }
                #endif
                if (_World > .5) r = Snow(r, n, i.w, l.direction, att); if (_World > .5 && _SpireWet.x > 0) { float up = smoothstep(.75, .95, n.y), pd = smoothstep(.56, .62, Noise(float3(i.w.x * .55, 0, i.w.z * .55))) * up; r *= 1 - .20 * _SpireWet.x * up; float3 sk = lerp(_SpireAir.rgb, float3(.62, .74, .90), .45); sk *= lerp(.62, .95, fres); float in_ = .30 + .55 * fres;
                    // a puddle mirrors what stands behind it
                    #if defined(_SPIRE_RT)
                    if (pd > .01 && distance(GetCameraPositionWS(), i.w) < 70) { float4 mi = RayMirror(i.pos, (Noise(float3(i.w.xz * 9, _Time.y * 1.5)) - .5) * .006, .05); sk = lerp(sk, mi.rgb, mi.a); in_ = lerp(in_, .55 + .40 * fres, mi.a); }
                    #endif
                    r = lerp(r, sk, pd * _SpireWet.x * in_ * (1 - _SpireWet.y)); }
                r *= 1 + _SpireDay.rgb * 1;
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
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float3 _LightDirection;
            struct V { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); o.at = i.uv.xy;
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(Blow(i.p.xyz, i.uv.xy).xyz), TransformObjectToWorldNormal(i.n.xyz), _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.pos = p; return o;
            }
            half4 frag(V i) : SV_Target { Holes(i.at); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull Off
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float2 at : TEXCOORD1; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.at = i.uv.xy; o.w = TransformObjectToWorld(Blow(i.p.xyz, i.uv.xy).xyz); o.pos = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target { Weave(i.pos.xy); Doorway(i.w); Holes(i.at); return 0; }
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
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float2 at : TEXCOORD2; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.at = i.uv.xy; o.w = TransformObjectToWorld(Blow(i.p.xyz, i.uv.xy).xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n.xyz); return o; }
            half4 frag(V i) : SV_Target { Weave(i.pos.xy); Doorway(i.w); Holes(i.at); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
