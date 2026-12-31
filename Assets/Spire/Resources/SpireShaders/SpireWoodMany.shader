// The trees, in the light of Spire/Paint: leaves in four flat tones, bark in two. The directions of the leaves point out of the crown, so a crown reads as soft round forms.
// This copy is for the woods of Floor One: whole forests stand in their own shade there, so the shade is lighter and crowns are broken into bunches of leaves.
// SpireWoodMany: made by ready/juno/6/tools/make_shader.py from SpireWood.shader. Do not change by hand: change SpireWood.shader and make it again.
// The only difference: the tones of the leaves are those of colour number _Tint of each tree (lists _WoodC0 to _WoodC3, set by IsleFast.cs), so that trees of all nine colours go to the picture in one call.
Shader "Spire/WoodMany"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Leaves or bark", 2D) = "white" {}
        _C0 ("Shade", Vector) = (.12,.42,.34,1)
        _C1 ("Middle", Vector) = (.25,.60,.31,1)
        _C2 ("Light", Vector) = (.53,.78,.30,1)
        _C3 ("Brightest", Vector) = (.84,.92,.48,1)
        _Leaf ("Leaves", Float) = 1
        _Cull ("Cull", Float) = 0
        _Wind ("Wind", Float) = .030
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _C0, _C1, _C2, _C3; float _Leaf, _Cull, _Wind;
        CBUFFER_END
        float4 _WoodC0[9], _WoodC1[9], _WoodC2[9], _WoodC3[9];
        UNITY_INSTANCING_BUFFER_START(WoodTrees)
            UNITY_DEFINE_INSTANCED_PROP(float, _Tint)
        UNITY_INSTANCING_BUFFER_END(WoodTrees)
        float4 _SpireWind; // the wind of Scripts/Breeze.cs: where to, how hard, its clock
        float SpireGust(float2 p)
        {
            float t = _SpireWind.w, s = dot(p, _SpireWind.xy), c = p.x * _SpireWind.y - p.y * _SpireWind.x, slow = .5 + .5 * sin(t * .11 + .7 * sin(t * .047));
            return max(0, (.38 + .62 * slow) * (.55 + .42 * sin(s * .055 - t * 1.05 + 1.3 * sin(c * .021 + t * .07)) + .24 * sin(s * .13 - t * 2.1 + c * .045)));
        }
        float4 _SpireShade, _SpireAir, _SpireRim, _SpireCloud; float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        // weather: how much the light of the hour differs from noon (rgb), night (w); wet, snow, gloom
        float4 _SpireDay, _SpireWet;
        float3 Snow(float3 r, float3 n, float3 w, float3 sun, float att)
        {
            if (_SpireWet.y <= 0) return r; float s = smoothstep(1.02 - _SpireWet.y * .80, 1.22 - _SpireWet.y * .80, n.y * .92 + .10 * sin(w.x * 1.7 + sin(w.z * .9) * 2) * sin(w.z * 1.9 + sin(w.x * .7) * 2) + .04 * sin(w.x * 6.1) * sin(w.z * 5.3));
            return lerp(r, lerp(_SpireShade.rgb * 1.22, float3(1.05, 1.05, 1.06), smoothstep(-.05, .45, dot(n, sun)) * att), s * .94);
        }
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float4 _Band; // where this grade of a tree begins and ends: there it is woven into the next one, so that nothing jumps
        struct V { float d : TEXCOORD5; float tint : TEXCOORD6; float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float4 c : TEXCOORD3; };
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
        // trunk and crown lean together, the leaves flutter a little on top of it
        float3 Place(A i)
        {
            float3 w = TransformObjectToWorld(i.p.xyz), o = TransformObjectToWorld(float3(0, 0, 0)); float tall = distance(TransformObjectToWorld(float3(0, 1, 0)), o), t = _Time.y * 1.15;
            float gust = SpireGust(o.xz) * _SpireWind.z, big = gust * 1.55 + sin(t * 1.3 + o.x * .31 + o.z * .23) * .22 * (.3 + gust), small = sin(t * 2.6 + w.x * 2.1 + w.y * 1.4 + w.z * 1.7) * (.14 + .34 * gust) * _Leaf;
            w.xz += (_SpireWind.xy * (big + small) + float2(_SpireWind.y, -_SpireWind.x) * small * .6) * i.c.g * i.c.g * _Wind * tall; return w;
        }
        V Make(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.tint = UNITY_ACCESS_INSTANCED_PROP(WoodTrees, _Tint); o.d = distance(_WorldSpaceCameraPos, TransformObjectToWorld(float3(0, 0, 0))); o.w = Place(i); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; return o; }
        // far away the holes of a leaf picture would eat the crown, so it is cut a little fuller there
        float Solid(float a, float2 uv) { float2 x = ddx(uv * 1024), y = ddy(uv * 1024); float far = max(0, .5 * log2(max(dot(x, x), dot(y, y)))); return a * (1 + far * .22); }
        void Weave(V i)
        {
            if (_Band.y <= 0) return; float q = frac(52.9829189 * frac(dot(floor(i.pos.xy), float2(.06711056, .00583715))));
            if (_Band.x > 0 && i.d < _Band.x * 1.12) clip(saturate((i.d / _Band.x - 1) / .12) - q - .001); if (i.d > _Band.y) clip(q - saturate((i.d / _Band.y - 1) / .12));
        }
        void Cut(V i) { if (_Leaf > .5) clip(Solid(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a, i.uv) - .5); }
        float Edge(float v, float at) { return smoothstep(at - .03, at + .03, v); }
        ENDHLSL
        Pass
        {
            Name "Tree"
            Tags { "LightMode"="UniversalForward" }
            AlphaToMask [_Leaf]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap norenderinglayer
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            V vert(A i) { return Make(i); }
            #pragma multi_compile_fragment _ _SPIRE_PBR
            #include "SpirePbr.hlsl"
            half4 frag(V i) : SV_Target
            {
                Weave(i); float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); float a = 1;
                if (_Leaf > .5) { float q = Solid(t.a, i.uv); a = saturate((q - .5) / max(fwidth(q), 1e-4) + .5); clip(a - .05); }
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w); Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float d = dot(n, l.direction), att = smoothstep(.28, .62, l.shadowAttenuation);
                float cl = 1; if (_SpireCloud.w > 0) { float2 u = i.w.xz * .022 + _Time.y * float2(.018, .011); float f = Noise(float3(u, 0)) * .65 + Noise(float3(u * 2.3, 3)) * .35; cl = 1 - smoothstep(.50, .60, f) * _SpireCloud.w; }
                float3 b, r;
                if (_Leaf > .5)
                {
                    float k = (d * .5 + .5) * .72 + i.c.r * .28 + (t.r - .5) * .34 + (i.c.b - .5) * .06 - (1 - att * cl) * .13 + (Noise(i.w * .85) - .5) * .30 + (Noise(i.w * 2.3 + 5) - .5) * .12;
                    int ti = clamp((int)(i.tint + .5), 0, 8); float3 c0 = _WoodC0[ti].rgb, c1 = _WoodC1[ti].rgb, c2 = _WoodC2[ti].rgb, c3 = _WoodC3[ti].rgb;
                    r = lerp(c0, c1, Edge(k, .30)); r = lerp(r, c2, Edge(k, .57)); r = lerp(r, c3, Edge(k, .85)); b = lerp(c1, c2, .5);
                    // the shade of the place, and the warm sun
                    r *= lerp(lerp(1, _SpireShade.rgb * 1.45, .40), float3(1.06, 1.02, .97), Edge(k, .57));
                    // light that comes through the leaves when the sun stands behind them
                    r += c2 * _SpireRim.rgb * pow(saturate(dot(-v, l.direction)), 4) * .30 * att * cl;
                }
                else
                {
                    b = t.rgb; float k = smoothstep(.02, .16, d) * att * cl; r = lerp(b * _SpireShade.rgb * lerp(.80, 1.05, i.c.r), b * float3(1.13, 1.07, .97), k);
                    r += b * _SpireRim.rgb * pow(1 - saturate(dot(n, v)), 4) * .35;
                    #if defined(_SPIRE_PBR)
                    { float3 fine = PbrBump(n, i.w, dot(b, float3(.3, .5, .2)) * .05 * saturate(1.5 - distance(GetCameraPositionWS(), i.w) / 14)); r = Pbr(r, b, n, fine, v, l.direction, l.color * att * cl, PbrSky(reflect(-v, fine), .82, _SpireAir.rgb, _SpireShade.rgb * .4), 1, .82, 0, 1); }
                    #endif
                }
                if (true) r = Snow(r, n, i.w, l.direction, att); r *= 1 + _SpireDay.rgb * 1;
                float3 lamp = 0;
                for (int j = 0; j < (int)_SpireLampN; j++) { float3 u = _SpireLampP[j].xyz - i.w; float q = saturate(1 - dot(u, u) / (_SpireLampP[j].w * _SpireLampP[j].w)); q *= q; lamp += _SpireLampC[j].rgb * q * (.35 + .65 * smoothstep(-.1, .25, dot(n, normalize(u)))); }
                lamp /= 1 + max(lamp.r, max(lamp.g, lamp.b)) * .85; r += (b * .8 + .05) * lamp;
                float dist = distance(GetCameraPositionWS(), i.w); float3 air = lerp(_SpireAir.rgb, _SpireRim.rgb, pow(saturate(dot(-v, l.direction)), 5) * .55);
                r = lerp(r, air, (1 - exp(-max(dist - 14, 0) * _SpireAir.a)) * .78);
                return half4(ToScreen(max(r, 0)), a);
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
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap norenderinglayer
            float3 _LightDirection;
            V vert(A i)
            {
                V o = Make(i); o.pos = TransformWorldToHClip(ApplyShadowBias(o.w, _Leaf > .5 ? _LightDirection : o.n, _LightDirection));
                #if UNITY_REVERSED_Z
                o.pos.z = min(o.pos.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.pos.z = max(o.pos.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target { Cut(i); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap norenderinglayer
            V vert(A i) { return Make(i); }
            half4 frag(V i) : SV_Target { Weave(i); Cut(i); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap norenderinglayer
            V vert(A i) { return Make(i); }
            half4 frag(V i) : SV_Target { Weave(i); Cut(i); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
