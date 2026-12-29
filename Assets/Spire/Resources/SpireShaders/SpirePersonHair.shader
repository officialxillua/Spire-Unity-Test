// The hair of a person: shade that keeps the hair's own colour, the ring of light that drawn hair has, broken up strand by strand, and an ink line.
// Colours are given as plain numbers in screen colours, by People.cs. Made by mkshader.py from the viewer's hair.frag.
Shader "Spire/PersonHair"
{
    Properties
    {
        _HairC ("Hair", Vector) = (.2,.2,.3,1)
        _TipC ("Tips", Vector) = (.2,.2,.3,1)
        _Flash ("Flash", Vector) = (1,1,1,0)
        _Line ("Outline width", Float) = 0.0024
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _HairC, _TipC, _Flash; float _Line;
        CBUFFER_END
        float4 _SpireShade, _SpireAir, _SpireRim; float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        // p and n come bent by the bones already. t is the way of the ink line. r: where the point lies on the resting figure (its left is +x), and w: how far down the strand, 0 the root and 1 the tip
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 r : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 r : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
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
            V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 c = GetCameraPositionWS(); o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(way); o.w += o.n * line_ * clamp(distance(c, o.w) * .24, .45, 3.4); o.pos = TransformWorldToHClip(o.w + normalize(o.w - c) * behind); o.r = i.r; return o;
        }
        V vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.r = i.r; return o; }
        float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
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
            half4 frag(V i) : SV_Target
            {
                float g = i.r.w; float3 b = lerp(_HairC.rgb, _TipC.rgb, smoothstep(.45, .98, g)); float y = dot(b, float3(.3, .55, .15)); b = saturate(lerp(float3(y, y, y), b, 1.03)) * lerp(float3(.84, .80, .86), float3(1.06, 1.05, 1.03), smoothstep(0, .75, g));
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w); Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float d = dot(n, l.direction), att = smoothstep(.28, .62, l.shadowAttenuation), s = d + .06, k = smoothstep(.02, .075, s) * lerp(1, att, .88), hi = max(b.r, max(b.g, b.b)), lo = min(b.r, min(b.g, b.b)), st = smoothstep(.12, .50, (hi - lo) / max(hi, .02)), lt = smoothstep(.15, .55, hi);
                // a shadow keeps the hair's own colour and only turns richer: gold goes to amber, silver to lilac, never to grey or green
                float pw = lerp(.75, .48, lt); float3 own = pow(max(b, .001) / max(hi, .02), float3(pw, pw, pw)) * lerp(float3(.88, .68, .72), float3(.90, .76, .80), lt), sh = lerp(lerp(float3(.66, .62, .86), float3(.74, .72, .93), lt), own, st * lerp(.45, 1, lt));
                float3 r = lerp(b * sh * lerp(float3(1, 1, 1), _SpireShade.rgb * 1.6, .18), b * float3(1.10, 1.06, 1.01), k); r *= lerp(.88, 1.06, smoothstep(-.35, .95, d)) * lerp(.94, 1.03, saturate(n.y * .6 + .55)); float t = smoothstep(-.03, .035, s) * (1 - smoothstep(.05, .12, s)) * att; r = lerp(r, b * lerp(float3(.98, .86, .98), float3(1.06, .80, .74), st), t * .40);
                float a = atan2(i.r.x, i.r.z + .02); float3 h = normalize(v + float3(0, 1.15, 0) + l.direction * .35); float e = dot(n, h) + (Noise(float2(a * 16, i.r.y * 3)) - .5) * .055, ring = smoothstep(.890, .915, e) * (1 - smoothstep(.950, .975, e)) * (.30 + .70 * k); r = lerp(r, lerp(b * 1.35 + float3(.10, .10, .14), float3(1, .985, .95), .30 + .25 * lt), ring * lerp(.50, .72, lt));
                r *= 1 - .10 * smoothstep(.62, .80, Noise(float2(a * 34, i.r.y * 2 + g * 2))) * (1 - g * .5); float3 back = normalize(l.direction * float3(-.8, .35, -.8) + float3(0, .45, 0)); r += (b * .55 + .14) * _SpireRim.rgb * smoothstep(.62, .72, 1 - saturate(dot(n, v))) * smoothstep(0, .35, dot(n, back)) * .7;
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
            V line_(A i) { return Ink(i, i.n, _Line, .004); }
            half4 frag(V i) : SV_Target { float3 b = lerp(_HairC.rgb, _TipC.rgb, smoothstep(.45, .98, i.r.w)); return half4(ToScreen(lerp(b * float3(.30, .22, .36), _Flash.rgb, _Flash.a * .7)), 1); }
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
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
