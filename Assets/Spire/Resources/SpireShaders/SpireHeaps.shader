// The drifting heaps of cloud round the great tower and over the island. Every heap is a box; inside it the look walks through a field of distance (clouds.bytes, made by IsleHeaps.cs)
// until it meets the cloud. So a heap has a true body with crisp painted tones, looks right from every side, grows and melts by moving its skin, and never cuts hard into the tower.
Shader "Spire/Heaps"
{
    Properties
    {
        [NoScaleOffset] _Vol ("Shapes: distance, openness", 3D) = "" {}
        [NoScaleOffset] _Bil ("Billows", 3D) = "" {}
        _Zw ("Writes depth", Float) = 1
        _Few ("Light quality", Float) = 0
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+3" "IgnoreProjector"="True" }
        Pass
        {
            Name "Heaps"
            Tags { "LightMode"="UniversalForward" }
            // the far walls of the box are drawn, so that a cloud stays when the camera is inside its box
            Cull Front
            ZWrite [_Zw]
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE3D(_Vol); SAMPLER(sampler_Vol); TEXTURE3D(_Bil); SAMPLER(sampler_Bil);
            CBUFFER_START(UnityPerMaterial)
                float4 _Box;    // half of the box in x and z, how many shapes, half a layer
                float _Clock, _Zw, _Few; // few: without the small billows, for weak graphics cards
            CBUFFER_END
            float4 _SpireDay, _SpireWet, _SpireAir, _SpireRim, _SpireLow, _SpireMid, _SpireHigh;
            UNITY_INSTANCING_BUFFER_START(Heaps)
                UNITY_DEFINE_INSTANCED_PROP(float4, _One)   // which shape, how far melted (0 whole), a number of its own, how thick
                UNITY_DEFINE_INSTANCED_PROP(float4, _Two)   // mirrored (-1 or 1), how torn at the rim, how strong the billows, how near the colour of the air
            UNITY_INSTANCING_BUFFER_END(Heaps)
            struct A { float3 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 o : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float2 Vol(float3 u) { return SAMPLE_TEXTURE3D_LOD(_Vol, sampler_Vol, u, 0).rg; }
            float Bil(float3 u) { return SAMPLE_TEXTURE3D_LOD(_Bil, sampler_Bil, u, 0).r; }
            float3 ToScreen(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            }
            //CORE lengths in here are parts of the height of a box; x runs down the wind, towards the tail of a cloud
            static float4 one, two;
            float2 Raw(float3 p) { return Vol(float3(p.x / (2 * _Box.x) + .5, p.y + .5, (clamp(p.z * two.x / (2 * _Box.y) + .5, _Box.w, 1 - _Box.w) + one.x) / _Box.z)); }
            float3 Own() { return one.z * float3(.37, .71, .13) + _Clock * float3(.0012, -.0030, .0008); }
            // how torn a place is: the tail and the foot most, and wherever a broad slow pattern runs through
            float Torn(float3 p) { float w = Bil(p * float3(.30, .75, .55) + Own() * .7 + .31); return saturate(smoothstep(.40, .70, w) * .75 + smoothstep(.15, .85, p.x / _Box.x) * .55 + smoothstep(-.24, -.36, p.y) * .25) * two.y; }
            // the skin of the cloud. The great forms are in the shape itself; heads grow on it above and towards the sun, the foot stays broad and quiet
            float Skin(float3 p)
            {
                float d = Raw(p).x - .5 + one.y; if (d > .17) return d;
                float up = smoothstep(-.30, .02, p.y); float3 q = p + Own(); float a = Bil(q * 1.05); if (_Few > .5) return d + one.y * .165 - (a - .5) * lerp(.095, .115, up) * two.z; float b = Bil(q * 2.7 + a * .10 + .4);
                d += one.y * 1.1 * (Bil(p * .5 + one.z * .29) - .35); return d - ((a - .5) * lerp(.095, .115, up) + (b - .5) * lerp(.026, .046, up)) * two.z;
            }
            float3 Sky(float y) { float3 c = lerp(_SpireLow.rgb, _SpireMid.rgb, smoothstep(-.02, .16, y)); c = lerp(c, _SpireHigh.rgb, smoothstep(.08, .62, y)); return lerp(c, _SpireLow.rgb * .94, smoothstep(0., -.35, y) * .8); }
            // e: the eye, d: the look, end: where the world behind stands, px: the breadth of a dot at length 1. Gives the way to the cloud (x), how much it covers (y), how deep the look goes into it (z)
            float3 Walk(float3 e, float3 d, float near, float end, float px)
            {
                float3 h = float3(_Box.x, .5, _Box.y) * .995, g = 1 / (abs(d) + 1e-5) * (step(0., d) * 2 - 1), a = (-h * (step(0., d) * 2 - 1) - e) * g, b = (h * (step(0., d) * 2 - 1) - e) * g;
                float t = max(max(a.x, max(a.y, a.z)), near), z = min(min(b.x, min(b.y, b.z)), end); if (t >= z) return float3(0, 0, 0);
                float best = 9, at = t, hit = 0;
                for (int i = 0; i < 36; i++) { float k = Skin(e + d * t); if (k < best) { best = k; at = t; } if (k < .0025 + px * t * .5) { hit = 1; break; } t += max(k * .85, .008); if (t > z) break; }
                if (hit < .5 && best > .13) return float3(0, 0, 0);
                float w = max(best, .02);
                // a hit: a few steps on show how thick the cloud is here. A miss: the nearest point is felt out more finely, or the steps would show as waves in the rim
                if (hit > .5) { float k = .02; for (int j = 0; j < 4; j++) { best = min(best, Skin(e + d * (t + k))); k *= 1.9; } }
                else { for (int j = 0; j < 4; j++) { float k1 = Skin(e + d * (at - w)), k2 = Skin(e + d * (at + w)); if (k1 < best && k1 <= k2) { best = k1; at -= w; } else if (k2 < best) { best = k2; at += w; } w *= .5; } at = clamp(at, near, z); }
                float3 p = e + d * at, room = h - abs(p); float r = Torn(p), c = smoothstep(lerp(.010, .085, r) + px * at, lerp(-.007, -.050, r), best); return float3(at, c * smoothstep(0., .05, min(room.x, min(room.y, room.z))), max(-best, 0));
            }
            // the tones: v looks from the cloud to the eye, s to the sun, thick: how deep the look goes. Few and broad on the shaded side, clearer in the light
            float3 Paint(float3 p, float3 v, float3 s, float thick)
            {
                float2 q = float2(1, -1); float E = .016; float3 n = normalize(q.xyy * Skin(p + q.xyy * E) + q.yyx * Skin(p + q.yyx * E) + q.yxy * Skin(p + q.yxy * E) + q.xxx * Skin(p + q.xxx * E) + 1e-6);
                E = .060; float3 N = normalize(q.xyy * Raw(p + q.xyy * E).x + q.yyx * Raw(p + q.yyx * E).x + q.yxy * Raw(p + q.yxy * E).x + q.xxx * Raw(p + q.xxx * E).x + 1e-6);
                float open = min(1, Raw(p).y + one.y * 1.4), far = min(saturate((Raw(p + s * .12).x - .5 + one.y) / .11 + .25), saturate((Raw(p + s * .30).x - .5 + one.y) / .22 + .35));
                float k = dot(n, s) * .30 + dot(N, s) * .36 + .42; k *= lerp(.52, 1., far); k += (open - .78) * .40 + (p.y + .10) * .40;
                // the shaded side: darker where much cloud stands above, lighter towards the edges, with broad soft hollows
                float tall = saturate((.5 - Raw(p + float3(0, .17, 0)).x - one.y) / .13), m = N.y * .15 + n.y * .12 + dot(n.xz, s.xz) * .26 + (open - .78) * .45 + (p.y + .34) * .55 - tall * .20 + (Bil(p * float3(.45, .8, .70) + Own() * .5) - .46) * 1.30 + .62;
                float3 lit = lerp(float3(1.02, 1.00, .97), _SpireRim.rgb, .10), hi = float3(1.08, 1.055, 1.00), sh = float3(.765, .845, .960), low = float3(.585, .685, .870), mid = float3(.895, .925, .975);
                float3 c = lerp(low, sh, smoothstep(.12, .48, m)); c = lerp(c, lerp(sh, mid, .75), smoothstep(.55, .84, m));
                c = lerp(c, mid, smoothstep(.40, .47, k)); c = lerp(c, lerp(lit, mid, .55 * smoothstep(.86, .60, m)), smoothstep(.55, .62, k)); c = lerp(c, hi, smoothstep(.84, .95, k + (m - .75) * .35));
                // where the cloud is thin the light comes through: a soft bright rim, strongest against the sun
                float back = pow(saturate(dot(-v, s)), 3), rim = smoothstep(.055, .0, thick) * (.45 + .55 * smoothstep(-.34, -.05, p.y)) * saturate(.55 + dot(N, s) * .5 + back); c = lerp(c, lerp(hi, _SpireRim.rgb * 1.15, .22), rim * .85); return lerp(c, _SpireRim.rgb * 1.2, back * .22 * smoothstep(.16, .02, thick));
            }
            //END
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.w = TransformObjectToWorld(i.p); o.o = i.p; o.pos = TransformWorldToHClip(o.w);
                // a back wall beyond the far end of the view still has to be drawn; the true depth comes from below
            #if UNITY_REVERSED_Z
                o.pos.z = max(o.pos.z, o.pos.w * .0000002);
            #else
                o.pos.z = min(o.pos.z, o.pos.w * .9999998);
            #endif
                return o;
            }
            half4 frag(V i, out float dep : SV_Depth) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); one = UNITY_ACCESS_INSTANCED_PROP(Heaps, _One); two = UNITY_ACCESS_INSTANCED_PROP(Heaps, _Two);
                float3 eye = GetCameraPositionWS(), dir = normalize(i.w - eye); float size = length(mul((float3x3)GetObjectToWorldMatrix(), float3(1, 0, 0)));
                float3 e = TransformWorldToObject(eye), d = normalize(i.o - e), s = normalize(mul((float3x3)GetWorldToObjectMatrix(), _MainLightPosition.xyz)); float2 uv = GetNormalizedScreenSpaceUV(i.pos); float raw = SampleSceneDepth(uv);
                float wall = LinearEyeDepth(raw, _ZBufferParams) / max(dot(dir, -UNITY_MATRIX_V[2].xyz), .01);
            #if UNITY_REVERSED_Z
                if (raw <= 0) wall = 1e5;
            #else
                if (raw >= 1) wall = 100000;
            #endif
                float3 r = Walk(e, d, 6 / size, wall / size, 2 / (abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y)); float way = r.x * size;
                //CORE2
                float al = r.y * one.w * smoothstep(15, 70 + size * .45, way) * smoothstep(0, 16, wall - way) * smoothstep(2460, 2050, way); if (al < .012) discard;
                float3 c = Paint(e + d * r.x, -d, s, r.z); c *= (1 + _SpireDay.rgb) * lerp(1, float3(.66, .69, .76), _SpireWet.z); float3 air = lerp(_SpireAir.rgb, Sky(dir.y), .75); c = lerp(c, air, (1 - exp(-max(way - 100, 0) * min(_SpireAir.a, .0012) * .62)) * .55); c = lerp(c, air, two.w);
                //END2
                // faint places give their depth from farther back, so that a thin rim never cuts a hole into the heap behind it
                float back = max(way, min(way + (1 - al) * size * .6, wall * .9995)); float4 h = TransformWorldToHClip(eye + dir * back); dep = h.z / h.w; return half4(ToScreen(max(c, 0)), al);
            }
            ENDHLSL
        }
    }
}
