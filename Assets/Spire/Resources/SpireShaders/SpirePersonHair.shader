// The hair of a person: shade that keeps the hair's own colour, strands and locks that stand apart, and an ink line. It is dull: no ring, no gloss, no bright edge.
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
        // ---- depth in the hair ----
        static const float Depth = .65; // how deep the colours and strands go. .65: soft, 1: strong
        // r: the hair as it is painted so far, light and shade. b, y: its colour, and how light that is. q: the place on the resting figure; px, py: how that changes from dot to dot.
        // k: is it in the sun, d: how it faces it. b comes back with what the lamps shall light
        float3 Rich(float3 r, inout float3 b, float y, float4 q, float3 px, float3 py, float3 n, float d, float k)
        {
            // strands run down from the crown: the angle round the head tells them apart. Where a dot of the picture is wider than a strand they melt into their mean
            float2 c = float2(q.x, q.z + .02), cx = px.xz, cy = py.xz; float rr = max(dot(c, c), 1e-4), a = atan2(c.x, c.y), w = (abs(c.x * cx.y - c.y * cx.x) + abs(c.x * cy.y - c.y * cy.x)) / rr;
            // close by a finer set shows between them. On the flank of a tail, which runs straight away from the head, the angle says little: there they are only faint
            float away = smoothstep(.13, .20, sqrt(rr)), l = q.y * 1.3 + q.w, sure = smoothstep(.05, .50, w * sqrt(rr / max(dot(px, px) + dot(py, py), 1e-12)));
            float fine = lerp(.5, Noise(float2(a * 58, l * 1.8)), saturate(1.5 - w * 50)), wide = lerp(.5, Noise(float2(a * 19 + 7, l)), saturate(1.5 - w * 16)), hair = lerp(.5, Noise(float2(a * 175, l * 2.5)), saturate(1.5 - w * 150)), strand = lerp(.5, fine * .50 + wide * .42 + hair * .16 - .04, lerp(1, .30 + .70 * sure, away)), ss = smoothstep(.22, .78, strand);
            float hi = max(b.r, max(b.g, b.b)), sat = (hi - min(b.r, min(b.g, b.b))) / max(hi, .02), own = saturate(sat) * smoothstep(.03, .16, hi), dark = 1 - smoothstep(.16, .30, y), pale = smoothstep(.55, .95, y); float3 pure = b / max(hi, .02);
            float soft = smoothstep(-.55, .95, d), up = saturate(n.y * .5 + .5);
            // the colour itself: deeper and fuller towards the roots, underneath and between the strands, never greyer; white goes to lilac there. Neighbouring locks differ a little, warmer and cooler
            float deep = saturate((1 - soft) * .38 + (1 - smoothstep(0, .55, q.w)) * .22 + (1 - up) * .16 + (1 - ss) * .72); float3 full = lerp(float3(.84, .82, .92), pow(max(pure, .001), lerp(.30, .42, pale)) * lerp(.72, .90, pale), saturate(sat * 2.6)); r *= lerp(1, full, deep * lerp(1, .80, pale) * Depth);
            // with no gloss on it, the form shows by the light alone: it runs softly from the side that looks to the sun and the sky to the other
            r *= 1 + (.260 * ss + .150 * soft + .100 * up - .065) * lerp(1, .35, pale) * Depth; float top = max(r.r, max(r.g, r.b)); r *= 1 + pale * (.075 * (1 - smoothstep(.70, .95, top)) - smoothstep(.88, 1.04, top) * (.060 + .10 * (1 - ss))) * Depth; r *= lerp(1, lerp(float3(1.035, 1.0, .965), float3(.965, .995, 1.035), wide) * lerp(.95, 1.05, wide), Depth); float m = dot(r, float3(.3, .55, .15)); r = lerp(r, b * m / max(y, .02), .30 * (1 - k) * smoothstep(.02, .10, y) * (1 - smoothstep(.75, 1, sat)) * Depth); r = max(lerp(float3(m, m, m), r, 1 + (.02 + .05 * deep) * (1 - pale) * smoothstep(.03, .20, sat) * (1 - .8 * smoothstep(.55, .95, sat)) * Depth), 0);
            // black shows nothing of itself: it lives on what it gives back, a dark tone that is never quite nothing
            float3 hue = lerp(float3(.97, .95, 1.07), pure, own * .75), body = hue * (.054 + .086 * soft * (.38 + .62 * k) + .020 * up) * lerp(.40, 1.55, ss) * saturate(1 - y / .19); r += body * dark; b += body * dark; b *= 1 - pale * (.30 - .18 * ss);
            return r;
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
            half4 frag(V i) : SV_Target
            {
                float g = i.r.w; float3 b = lerp(_HairC.rgb, _TipC.rgb, smoothstep(.45, .98, g)); float y = dot(b, float3(.3, .55, .15)); b = saturate(lerp(float3(y, y, y), b, 1.03)) * lerp(float3(.84, .80, .86), float3(1.06, 1.05, 1.03), smoothstep(0, .75, g));
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w); Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float d = dot(n, l.direction), att = smoothstep(.28, .62, l.shadowAttenuation), s = d + .06, k = smoothstep(-.12, .50, s) /* a soft run: with a hard step every lock that only just turns to the sun flashes like gloss */ * lerp(1, att, .88), hi = max(b.r, max(b.g, b.b)), lo = min(b.r, min(b.g, b.b)), st = smoothstep(.12, .50, (hi - lo) / max(hi, .02)), lt = smoothstep(.15, .55, hi);
                // a shadow keeps the hair's own colour and only turns richer: gold goes to amber, silver to lilac, never to grey or green
                float pw = lerp(.75, .48, lt); float3 own = pow(max(b, .001) / max(hi, .02), float3(pw, pw, pw)) * lerp(float3(.88, .68, .72), float3(.90, .76, .80), lt), sh = lerp(lerp(float3(.66, .62, .86), float3(.74, .72, .93), lt), own, st * lerp(.45, 1, lt));
                float3 r = lerp(b * sh * lerp(float3(1, 1, 1), _SpireShade.rgb * 1.6, .18), b * float3(1.10, 1.06, 1.01), k); r *= lerp(.88, 1.06, smoothstep(-.35, .95, d)) * lerp(.94, 1.03, saturate(n.y * .6 + .55)); float t = smoothstep(-.03, .035, s) * (1 - smoothstep(.05, .12, s)) * att; r = lerp(r, b * lerp(float3(.98, .86, .98), float3(1.06, .80, .74), st), t * .25);
                r = Rich(r, b, y, i.r, ddx(i.r.xyz), ddy(i.r.xyz), n, d, k);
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
