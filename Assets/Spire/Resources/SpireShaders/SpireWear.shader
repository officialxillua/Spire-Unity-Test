// Outfits: painted cloth, leather, metal, feathers and stones that shine, in the light of the people (SpirePerson). uv.z says which of them, and what hangs free. Made by mkshader.py.
Shader "Spire/Wear"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Paint", 2D) = "white" {}
        _Pic ("Painted", Float) = 1
        _Tint ("Dyed in, and how much", Vector) = (1,1,1,0)
        _Rank ("Metal of a rank", Vector) = (0,0,0,0)
        _Flash ("Flash", Vector) = (1,1,1,0)
        _Line ("Outline width", Float) = 0.0027
        [NoScaleOffset] _Dyes ("Dyes (Dyes.cs)", 2D) = "black" {}
        _Dyed ("Dyed", Float) = 0
        _DyeShow ("A spot that shines, how much", Vector) = (0,0,0,0)
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _Tint, _Rank, _Flash; float _Pic, _Line; float _Dyed; float4 _DyeShow;
        CBUFFER_END
        float4 _SpireShade, _SpireAir, _SpireRim; float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        // p and n come bent by the bones already. t: the way of the ink line. r: paint (xy), and z: 0 cloth, 1 leather, 2 metal, 3 feathers, 4 a stone; and 8 for cloth that hangs, 24 for a cape, and 32 for each seat of the dyes (Dyes.cs). w: the way to the hem, see IsFine
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float4 r : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 r : TEXCOORD2; nointerpolation float s : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO }; // s: r.z as it was written, the same all over a triangle
        // the paint thinks in screen colours
        float3 ToScreen(float3 c)
        {
        #ifdef UNITY_COLORSPACE_GAMMA
            return c;
        #else
            return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
        #endif
        }
        // the lamps of a level, the air between, and the flash of a blow
        float4 Last(float3 r, float3 b, float3 n, float3 v, float3 w, float3 sun)
        {
            float3 lamp = 0; for (int j = 0; j < (int)_SpireLampN; j++) { float3 u = _SpireLampP[j].xyz - w; float q = saturate(1 - dot(u, u) / (_SpireLampP[j].w * _SpireLampP[j].w)); q *= q; lamp += _SpireLampC[j].rgb * q * (.35 + .65 * smoothstep(-.1, .25, dot(n, normalize(u)))); }
            lamp /= 1 + max(lamp.r, max(lamp.g, lamp.b)) * .85; r += (b * .8 + .05) * lamp;
            float3 air = lerp(_SpireAir.rgb, _SpireRim.rgb, pow(saturate(dot(-v, sun)), 5) * .55); r = lerp(r, air, (1 - exp(-max(distance(GetCameraPositionWS(), w) - 14, 0) * _SpireAir.a)) * .78);
            r = lerp(r, _Flash.rgb * 1.15, _Flash.a); return float4(ToScreen(max(r, 0)), 1);
        }
        // the ink line: a little outside the skin, and a little behind it, so that it only shows round the figure
        V Ink(A i, float3 way, float line_, float behind)
        {
            V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 c = GetCameraPositionWS(); o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(way); o.w += o.n * line_ * clamp(distance(c, o.w) * .24, .45, 3.4); o.pos = TransformWorldToHClip(o.w + normalize(o.w - c) * behind); o.r = i.r; o.s = i.r.z; return o;
        }
        // hanging cloth lies a little before the skin, a cape a little before both, so that nothing flickers through
        float4 Fore(float3 w, float m, float line_) { m -= floor(m / 32) * 32; float f = m > 7 ? 1 : 0, c = m > 15 ? 1 : 0; return TransformWorldToHClip(w + normalize(w - GetCameraPositionWS()) * (line_ > 0 ? .007 + .030 * f : -.012 * f - .045 * c)); }
        V vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.w = TransformObjectToWorld(i.p.xyz); o.pos = Fore(o.w, i.r.z, 0); o.n = TransformObjectToWorldNormal(i.n); o.r = i.r; o.s = i.r.z; return o; }
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_Dyes);
        // ---- dyes: the paint in other colours, folds and shadows as they are painted. Nothing of this runs for whoever is not dyed ----
        // how the finder of the spots feels a colour (DyeFinder.Feel): hue and strength count more than light, for a fold is only darker
        float3 Feel(float3 b) { float l = dot(b, float3(.30, .59, .11)), q = 1 / (l + .16); return float3((b.r - b.b) * q * .62, (b.g - (b.r + b.b) * .5) * q * .9, l * 1.15); }
        // one spot in its dye. k: the colour it was painted in, and how light. d: the dye, and in a twice the spot and one more if it is dyed
        float3 InDye(float3 b, float4 k, float4 d)
        {
            float spot = floor(d.a * .5 + .01); float3 o = b; if (d.a - spot * 2 > .5)
            {
                float y = dot(b, float3(.30, .59, .11)), t = max(1 + (y - k.a) / max(k.a, .30), .12); o = t < 1 ? d.rgb * lerp(float3(.10, .09, .16), 1, t) : lerp(d.rgb, float3(1, .99, .97), (1 - 1 / t) * .55); // darker folds run into cool shadow, lights towards white, so that white and black keep their folds too
                o = saturate(o + (t - 1) * .05 * (1 - dot(d.rgb, float3(.30, .59, .11))) + (b - k.rgb * (y / max(k.a, .02))) * .12);
            }
            if (spot + 1 == _DyeShow.x) o = lerp(o, float3(1, .93, .66), _DyeShow.y); return o;
        }
        // s: seat and material. The keys that may lie there are tried, the nearest wins, and between two there is a soft edge. soft: the paint a little blurred, against specks
        float3 InDyes(float3 b, float3 soft, float s, int m)
        {
            int at = (int)(s / 32) * 8 + m; float4 c[2]; c[0] = LOAD_TEXTURE2D_LOD(_Dyes, int2(at, 0), 0); c[1] = LOAD_TEXTURE2D_LOD(_Dyes, int2(at, 1), 0); float3 f = Feel(lerp(b, soft, .7)); float near = 9, next = 9; int a = -1, z = -1;
            [loop] for (int i = 0; i < 8; i++) { int k = (int)(c[i / 4][i % 4] + .5) - 1; if (k < 0) break; float q = distance(f, Feel(LOAD_TEXTURE2D_LOD(_Dyes, int2(k, 2), 0).rgb)) * (i > 0 ? 1.25 : 1); if (q < near) { next = near; z = a; near = q; a = k; } else if (q < next) { next = q; z = k; } }
            if (a < 0) return b; float3 o = InDye(b, LOAD_TEXTURE2D_LOD(_Dyes, int2(a, 2), 0), LOAD_TEXTURE2D_LOD(_Dyes, int2(a, 3), 0)); float w = z < 0 ? 0 : .5 - .5 * saturate((next - near) / .10);
            if (w > 0) o = lerp(o, InDye(b, LOAD_TEXTURE2D_LOD(_Dyes, int2(z, 2), 0), LOAD_TEXTURE2D_LOD(_Dyes, int2(z, 3), 0)), w); return o;
        }
        float3 Cloth(float4 r, float s, out int m)
        {
            m = (int)(r.z + .5); m = m - (m / 8) * 8; float3 b = _Pic > .5 ? SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, r.xy).rgb : float3(.8, .8, .8); if (_Tint.a > 0) { float g = dot(b, float3(.30, .59, .11)); b = lerp(b, saturate(_Tint.rgb * (.18 + g * 1.0)), _Tint.a * (m == 0 ? 1 : 0)); }
            if (_Rank.a > 0 && (m == 2 || m == 1)) { float q = dot(b, float3(.30, .55, .15)), st = max(b.r, max(b.g, b.b)) - min(b.r, min(b.g, b.b)); b = lerp(b, _Rank.rgb * (.28 + q * 1.05), _Rank.a * (m == 2 ? 1 - smoothstep(.45, .8, st) * .5 : .35)); }
            [branch] if (_Dyed > .5) b = InDyes(b, SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, r.xy, 2).rgb, s, (int)(s + .5) % 8); return b;
        }
        // fine clothes (so far the Warlock's, see Hem in PeopleWear.cs): r.w is 2 + ten times the way to the hem in metres. Everything else has 0 or 1 there and looks as it always did
        bool IsFine(float4 r) { return r.w > 1.5; }
        // a turned edge and the seam behind it, sharp however near one comes and gone where a dot of the picture is wider than the seam
        float3 HemLine(float3 b, float4 r, float a, int m)
        {
            if (m > 1) return b; float h = (r.w - 2) * .1; a = max(a * .1, 1e-5);
            b *= 1 - (1 - smoothstep(.0011, .0011 + a, abs(h - .0068))) * saturate(.0032 / a) * .34;
            return lerp(b, b * 1.22 + .030, (1 - smoothstep(.0045 - a * .6, .0045 + a * .6, h)) * .75);
        }
        // each material answers the light in its own way. k: how much sun, e: how near to the highlight, f: how far the surface turns away from the eye
        float3 Stuff(float3 r, float3 b, float3 n, float3 v, float k, float e, float f, int m)
        {
            if (m == 0) r += (b * .30 + .018) * smoothstep(.40, .95, f) * lerp(.55, 1, k);
            else if (m == 1) { r = lerp(r, b * 1.22 + .05, smoothstep(.66, .90, e) * lerp(.12, .42, k)); r += (b * .22 + .03) * smoothstep(.55, .95, f); }
            else if (m == 2) { float y = reflect(-v, n).y; r = lerp(r, b * 1.12 + float3(.05, .07, .12), smoothstep(.70, .95, y) * .45); r = lerp(r, b * float3(.62, .50, .52), (1 - smoothstep(-.90, -.62, y)) * .5); r = lerp(r, float3(1, .99, .95), smoothstep(.984, .990, e) * k * .9); }
            else if (m == 4) r += b * .30 * smoothstep(.30, .95, 1 - f) + (b * .5 + .10) * smoothstep(.55, .95, f) * .6;
            return r;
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
            #pragma multi_compile_fragment _ _SPIRE_PBR
            #include "SpirePbr.hlsl"
            #pragma multi_compile_fragment _ _SPIRE_RT
            #include "SpireRay.hlsl"
            half4 frag(V i) : SV_Target
            {
                int m; float3 b = Cloth(i.r, i.s, m), n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w); bool fine = IsFine(i.r); Light l = GetMainLight(TransformWorldToShadowCoord(fine ? i.w + n * .012 : i.w)); /* fine clothes lie in layers a few millimetres apart: these do not shade each other */ float dot_ = fwidth(i.r.w); if (fine) b = HemLine(b, i.r, dot_, m);
                #if defined(_SPIRE_RT)
                float2 seen_ = RaySeen(i.pos); if (distance(GetCameraPositionWS(), i.w) < 180) l.shadowAttenuation = seen_.x;
                #endif
                float d = dot(n, l.direction), att = smoothstep(.28, .62, l.shadowAttenuation), s = d + .04, k = smoothstep(.02, .065, s) * lerp(1, att, .92); bool metal = m == 2;
                float3 sh = metal ? float3(.60, .62, .80) : m == 3 ? float3(.74, .76, .90) : float3(.70, .69, .86), r = lerp(b * lerp(sh, sh * _SpireShade.rgb * 1.45, .25), b * float3(1.08, 1.04, 1), k); r *= lerp(.88, 1.05, smoothstep(-.35, .95, d)) * lerp(.93, 1.02, saturate(n.y * .6 + .55));
                float t = smoothstep(-.03, .035, s) * (1 - smoothstep(.05, .12, s)) * att; r = lerp(r, b * float3(1.02, .86, .90), t * .25); float3 h = normalize(v + l.direction); float e = dot(n, h);
                if (metal) { float y = reflect(-v, n).y; r = lerp(r, r * .74, (1 - smoothstep(-.10, .02, y)) * smoothstep(-.60, -.42, y)); r = lerp(r, b * 1.30 + .10, smoothstep(.34, .40, y) * (1 - smoothstep(.62, .68, y)) * lerp(.35, .62, k)); r = lerp(r, b * .6 + float3(.55, .56, .58), smoothstep(.952, .966, e) * k * .85); }
                else if (m == 1) r = lerp(r, b * 1.35 + .07, smoothstep(.90, .93, e) * lerp(.25, .55, k));
                else if (m == 4) r = lerp(b * 1.05, float3(.92, 1, .98), smoothstep(.93, .96, e) * .8 + smoothstep(.5, .95, dot(n, v)) * .15);
                float3 back = normalize(l.direction * float3(-.8, .35, -.8) + float3(0, .45, 0)); float f = 1 - saturate(dot(n, v)), rim = smoothstep(.60, .70, f) * smoothstep(0, .35, dot(n, back)); if (fine) r = Stuff(r, b, n, v, k, e, f, m); r += (b * .55 + .18) * _SpireRim.rgb * rim * (metal ? .75 : .5);
                #if defined(_SPIRE_PBR)
                { float rough = metal ? .30 : m == 1 ? .46 : m == 4 ? .12 : .86; float3 shine_ = 0; float shown_ = 0; float3 round_ = PbrSky(reflect(-v, n), rough, _SpireAir.rgb, _SpireShade.rgb * float3(.44, .40, .36));
                #if defined(_SPIRE_RT)
                // plate and polished stones mirror what stands round their wearer
                if ((metal || m == 4) && distance(GetCameraPositionWS(), i.w) < 25) { float4 mi = RayMirror(i.pos, 0, .30); round_ = lerp(round_, mi.rgb * 1.25, mi.a); shine_ = mi.rgb * lerp(b, 1, .30) * 1.30; shown_ = mi.a * (metal ? .34 + .40 * f * f : .25); }
                #endif
                r = Pbr(r, b, n, n, v, l.direction, l.color * att, round_, 1, rough, metal ? 1 : 0, .85); r = lerp(r, max(shine_, r * .55), shown_); }
                #endif
                return Last(saturate(r), b, n, v, i.w, l.direction);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex line_
            #pragma fragment frag
            V line_(A i) { V o = Ink(i, i.n, _Line, .007); o.pos = Fore(o.w, i.r.z, 1); return o; }
            half4 frag(V i) : SV_Target { int m; float3 b = Cloth(i.r, i.s, m); return half4(ToScreen(lerp(b * float3(.27, .22, .36), _Flash.rgb, _Flash.a * .7)), 1); }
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
            Cull Back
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
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
