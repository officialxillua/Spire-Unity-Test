// The rooms behind the doors. Their light is baked: every corner brings its colour, the light that falls there from lamps and windows, and how much of the fire reaches it.
// While the eye stands in the street a room is only seen through its doorway (_SpireDoorM, _SpireDoorS).
Shader "Spire/Room"
{
    Properties { _Leaf ("A piece of furniture", Float) = 0 _Mark ("Mark", Vector) = (0, 0, 0, 0) _Dusk ("Seen in the street, in the light of the hour", Float) = 0 }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+5" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Leaf; float4 _Mark; float _Dusk;
        CBUFFER_END
        #include "SpireDoorway.hlsl"
        float4 _SpireRoomHero, _SpireRoomFire, _SpireDay, _SpireShade;
        // the leaf of the door (_Dusk) stands in the frame itself: it is hidden only by what stands before it
        void Behind(float3 w) { if (_Dusk < .01 && DoorHides(w, GetCameraPositionWS())) discard; }
        // a home: paper and floor of one's own choice, lamps one has put up, and the open house while one decorates
        float4 _SpireHomeC, _SpireHomeB, _SpireHomeD, _SpireFloorC, _SpireFloorB, _SpireDecor, _SpireDecorY; float4x4 _SpireRoomM; float _SpireRoomLive; float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        void Open_(float3 w)
        {
            if (_SpireDecorY.z < .5 || dot(_SpireDecor, _SpireDecor) < .01 || w.y < -400) return; float3 p = mul(_SpireRoomM, float4(w, 1)).xyz, c = mul(_SpireRoomM, float4(GetCameraPositionWS(), 1)).xyz;
            if (p.y > _SpireDecorY.y || p.y < _SpireDecorY.x - .4) discard; float e = _Leaf > .5 ? -.02 : .13; if (p.x < _SpireDecor.x + e && c.x < _SpireDecor.x + 1 || p.x > _SpireDecor.y - e && c.x > _SpireDecor.y - 1 || p.z < _SpireDecor.z + e && c.z < _SpireDecor.z + 1 || p.z > _SpireDecor.w - e && c.z > _SpireDecor.w - 1) discard;
        }
        float Rnd(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float3 Paper(float3 o, float3 n)
        {
            float2 u = float2(abs(n.x) > .5 ? o.z : o.x, o.y); float k = _SpireHomeC.w; float3 a = _SpireHomeC.rgb, b = _SpireHomeB.rgb; if (k > 4.5) { float2 q = u / .42, i = floor(q), f = frac(q) - .5 - (float2(Rnd(i), Rnd(i + 7)) - .5) * .5; float r = length(f), g = atan2(f.y, f.x), s = .05 + .05 * Rnd(i + 3); return lerp(a, b, smoothstep(s, s - .012, r * (1 + .55 * cos(g * 5)))); }
            if (k > 3.5) { float x = u.x / .24, f = frac(x); return lerp(lerp(a, b, frac(floor(x) * .5) * 2) * (.92 + .16 * Rnd(floor(x).xx)), b * .6, smoothstep(.95, .97, f)); } if (k > 2.5) { float2 q = u / float2(.40, .60); q.x += .5 * floor(q.y * 2) * .5; q = abs(frac(float2(u.x / .4 + .5 * fmod(floor(u.y / .3), 2), u.y / .3)) - .5) * float2(.4, .3); float d = q.x / .055 + q.y / .1; return lerp(a, b, step(d, 1) * step(.5, d)); }
            if (k > 1.5) { float2 q = float2(u.x / .4 + .5 * fmod(floor(u.y / .3), 2), u.y / .3), f = (frac(q) - .5) * float2(.4, .3); float r = length(f), g = atan2(f.y, f.x); float3 c = lerp(a, b, smoothstep(.052, .044, r / (.75 + .25 * cos(g * 5)))); return lerp(c, float3(1, .83, .42), smoothstep(.016, .011, r)); } if (k > .5) { float f = frac(u.x / .4); return lerp(a, b, step(f, .5) + step(abs(f - .74), .035) * .6); } return a;
        }
        float3 Ground(float3 o)
        {
            float2 u = o.xz; float k = _SpireFloorC.w; float3 a = _SpireFloorC.rgb, b = _SpireFloorB.rgb, c; float g; if (k < .5) { float r = floor(u.y / .26); float x = u.x / 1.7 + Rnd(r.xx) * 3; float2 f = float2(frac(x) * 1.7, frac(u.y / .26) * .26); c = lerp(a, b, Rnd(float2(floor(x), r))) * (.93 + .14 * Rnd(float2(floor(x), r + 9))); g = min(min(f.x, 1.7 - f.x), min(f.y, .26 - f.y)); }
            else if (k < 1.5) { float r = floor(u.y / .62); float x = u.x / .95 + Rnd(r.xx) * 3; float2 f = float2(frac(x) * .95, frac(u.y / .62) * .62); c = lerp(a, b, Rnd(float2(floor(x), r))) * (.92 + .16 * Rnd(float2(floor(x), r + 5))); g = min(min(f.x, .95 - f.x), min(f.y, .62 - f.y)) - .004; }
            else if (k < 2.5) { float2 i = floor(u / .5), f = frac(u / .5) * .5; c = lerp(a, b, fmod(abs(i.x + i.y), 2)) * (.95 + .10 * Rnd(i)); g = min(min(f.x, .5 - f.x), min(f.y, .5 - f.y)); }
            else { float2 v = float2(u.x + u.y, u.y - u.x) * .7071 / .18; float2 i = floor(v); float m = fmod(i.x - i.y + 400, 8); bool h = m < 4; float2 id = h ? float2(i.x - m, i.y) : float2(i.x, i.y - (7 - m)); float2 f = h ? float2(m + frac(v.x), frac(v.y)) : float2(frac(v.x), 7 - m + frac(v.y)); float2 s = h ? float2(4, 1) : float2(1, 4); c = lerp(a, b, Rnd(id)) * (.92 + .16 * Rnd(id + 3)); g = min(min(f.x, s.x - f.x), min(f.y, s.y - f.y)) * .18; }
            return c * lerp(.55, 1, smoothstep(.002, .009, g));
        }
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float4 l : TEXCOORD0; float g : TEXCOORD1; };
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D_ARRAY(_SpireMap); SAMPLER(sampler_SpireMap); float _SpireMapOn, _SpireCaveN, _SpireHallOn; TEXTURE2D_ARRAY(_SpireHall); SAMPLER(sampler_SpireHall); TEXTURE2D(_SpireRock); SAMPLER(sampler_SpireRock);
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : TEXCOORD2; float4 l : TEXCOORD3; float g : TEXCOORD4; float3 o : TEXCOORD5; float3 on : TEXCOORD6; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.l = i.l; o.g = i.g; o.o = i.p.xyz; o.on = i.n; return o; }
            float3 ToScreen(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            }
            float3 Relief(float3 N, float3 w, float2 uv, float2 g) { float3 a = ddx(w), b = ddy(w); float2 c = ddx(uv), d = ddy(uv); float3 p = cross(b, N), q = cross(N, a); float3 T = p * c.x + q * d.x, B = p * c.y + q * d.y; float k = max(dot(T, T), dot(B, B)); return k < 1e-20 ? 0 : (T * g.x + B * g.y) * rsqrt(k); }
            float4 Map(float3 p, float3 rn, float3 N, float3 w, float layer, float size, float deep, out float3 bump)
            {
                float3 k = pow(abs(rn) + 1e-3, 5); k /= k.x + k.y + k.z; float4 o = 0; bump = 0; p /= size; float2 U[3] = { p.zy, p.xz, p.xy }; float W[3] = { k.x, k.y, k.z };
                for (int i = 0; i < 3; i++) { float4 t = SAMPLE_TEXTURE2D_ARRAY(_SpireMap, sampler_SpireMap, U[i], layer); o += t * W[i]; bump += Relief(N, w, U[i], t.rg * 2 - 1) * W[i]; } bump *= deep; return o;
            }
            #include "SpireHue.hlsl"
            // the great tower: hewn walls, floor slabs, carved stone and iron of its own
            float4 Hall(float3 p, float3 rn, float3 N, float3 w, float layer, float size, float deep, out float3 bump)
            {
                float3 k = pow(abs(rn) + 1e-3, 6); k /= k.x + k.y + k.z; float4 o = 0; bump = 0; p /= size; float2 U[3] = { p.zy, p.xz, p.xy }; float W[3] = { k.x, k.y, k.z };
                for (int i = 0; i < 3; i++) { float4 t = SAMPLE_TEXTURE2D_ARRAY(_SpireHall, sampler_SpireHall, U[i], layer); o += t * W[i]; bump += Relief(N, w, U[i], t.rg * 2 - 1) * W[i]; } bump *= deep; return o;
            }
            #pragma multi_compile_fragment _ _SPIRE_PBR
            #include "SpirePbr.hlsl"
            #pragma multi_compile_fragment _ _SPIRE_RT
            #include "SpireRay.hlsl"
            half4 frag(V i) : SV_Target
            {
                Behind(i.w); Open_(i.w);
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w), b = i.c.rgb, fine = n; float m = floor(i.c.a * 255 / 50 + .5), smooth = .4, rr_ = 0; bool hall = _SpireCaveN > 2.5 && _SpireHallOn > .5; if (_SpireCaveN > 2.5 && !hall && m > 3.5) m = 2;
                if (hall) { } else if (m > 4.5) { b = Ground(i.o); m = _SpireFloorC.w > .5 && _SpireFloorC.w < 2.5 ? 2 : 1; } else if (m > 3.5) { if (i.c.g > .5) { b = Paper(i.o, i.on); m = _SpireHomeC.w > 3.5 && _SpireHomeC.w < 4.5 ? 1 : 0; } else { b = _SpireHomeD.rgb * i.c.b * 255 / 138; m = 1; } }
                if (hall && i.g < .1 && m > 1.5)
                {
                    bool up = i.on.y > .7; float L = m == 2 ? (up ? 1 : 0) : m == 3 ? 3 : 2, size = L == 0 ? 3.3 : L == 1 ? 3.9 : L == 3 ? .8 : 1.7, deep = L == 0 ? .50 : L == 1 ? .46 : L == 3 ? .22 : .26; float3 bump, no; float4 q = Hall(i.o, i.on, n, i.w, L, size, deep, bump);
                    float t = (q.b * 2 - 1) * (L == 3 ? .9 : L == 2 ? .85 : 1.0), br_ = 0; if (L < 2.5) { float broad = Hall(i.o + 5.3, i.on, n, i.w, 2, 11, 0, no).b * 2 - 1; t += broad * .45; br_ = broad; } t = t > 0 ? t * .62 : t; if (_SpireHueOn > .5) b *= Hue(i.o, i.on, i.w, L == 3 ? 4 : L, size, rr_) * (1 + br_ * .22); else { b *= max(.2, 1 + t); b *= lerp(float3(1, 1, 1), t < 0 ? float3(.93, .92, 1.10) : float3(1.06, 1.02, .92), saturate(abs(t) * 1.4)); } fine = normalize(n + bump); smooth = q.a;
                    #if defined(_SPIRE_PBR)
                    { float3 more; Hall(i.o, i.on, n, i.w, 2, L == 3 ? .5 : .62, .30, more); fine = normalize(fine + bump * .5 + more * saturate(1.4 - distance(GetCameraPositionWS(), i.w) / 14)); }
                    #endif
                    if (m == 4) m = 2;
                }
                else if (_SpireMapOn > .5 && i.g < .1)
                {
                    // a hollow nobody built: the painted rock of the mountains, its layers softer
                    if (_SpireCaveN > .5 && _SpireCaveN < 2.5 && m == 2) { float3 k = pow(abs(i.on) + 1e-3, 5); k /= k.x + k.y + k.z; float3 bu = 0, p = i.o / 4.2, s = i.o / 11 + .37; float2 U[3] = { p.zy, p.xz, p.xy }, S[3] = { s.zy, s.xz, s.xy }; float K[3] = { k.x, k.y, k.z }; float4 o = 0; for (int j = 0; j < 3; j++) { float4 t = SAMPLE_TEXTURE2D(_SpireRock, sampler_SpireRock, U[j]), q2 = SAMPLE_TEXTURE2D(_SpireRock, sampler_SpireRock, S[j]); t = float4(lerp(t.rg, q2.rg, .35), t.b * .65 + q2.b * .35, t.a); o += t * K[j]; bu += Relief(n, i.w, U[j], t.rg * 2 - 1) * K[j]; } float l0 = max(b.r, max(b.g, b.b)); b *= lerp(1, .56 / max(l0, .08), .72); float t2 = o.b * 2 - 1; if (_SpireHueOn > .5) b *= Hue(i.o, i.on, i.w, 13, 4.2, rr_); else { b *= 1 + t2 * .55; b *= lerp(float3(1, 1, 1), t2 < 0 ? float3(.92, .90, 1.10) : float3(1.05, 1.02, .95), saturate(abs(t2) * 1.2)); } fine = normalize(n + bu * .4); smooth = o.a; }
                    else {
                    if (_SpireCaveN > 1.5 && m == 1) { float l1 = max(b.r, max(b.g, b.b)); b *= lerp(1, .50 / max(l1, .07), .62); if (_SpireCaveN > 2.5) b = lerp(b, dot(b, float3(.3, .5, .2)).xxx * float3(1.10, .96, .84), .30); }
                    bool lime = m == 0 && _Leaf < .5 && _SpireCaveN < .5; float L = lime ? 10 : m == 1 ? 6 : m == 2 ? 5 : m == 3 ? 3 : 0, size = lime ? 5.2 : m == 1 ? 1.5 : m == 2 ? 2.4 : m == 3 ? .5 : .7, deep = m == 1 ? .30 : m == 2 ? .36 : m == 3 ? .3 : .22; float3 bump; float4 q = Map(i.o, i.on, n, i.w, L, size, deep, bump);
                    float t = q.b * 2 - 1; if (_SpireHueOn > .5 && L > 2.5) b *= Hue(i.o, i.on, i.w, L, size, rr_); else { b *= 1 + t * (m == 1 ? .52 : m == 2 ? .42 : .26); b *= lerp(float3(1, 1, 1), t < 0 ? float3(.95, .93, 1.08) : float3(1.05, 1.02, .94), saturate(abs(t) * 1.2)); } fine = normalize(n + bump); smooth = q.a;
                    #if defined(_SPIRE_PBR)
                    { float3 more; bool grain = m == 1 || m == 3; Map(i.o, i.on, n, i.w, grain ? L : 4, grain ? size * .41 : .8, m == 1 ? .13 : .22, more); fine = normalize(fine + bump * .5 + more * saturate(1.4 - distance(GetCameraPositionWS(), i.w) / 12)); }
                    #endif
                    }
                }
                float street = _Dusk < .01 ? 0 : _Dusk * saturate(1 + mul(_SpireDoorM, float4(i.w, 1)).z / .6);
                float flick = 1 + .10 * sin(_Time.y * 9.3) + .07 * sin(_Time.y * 14.7 + 1) + .05 * sin(_Time.y * 23);
                float3 light = i.l.rgb * 2 + i.l.a * 1.6 * flick * float3(1, .56, .26);
                // the leaf of a door has the light of the street, sun or shade, as the painted door had it a moment before; the further it swings into the room, the more the light of the room
                if (street > 0) { Light sun = GetMainLight(TransformWorldToShadowCoord(i.w)); light = lerp(light, lerp(_SpireShade.rgb * lerp(1, 1.12, saturate(n.y)), float3(1.13, 1.07, .97), smoothstep(.02, .16, dot(n, sun.direction)) * smoothstep(.28, .62, sun.shadowAttenuation)), street); }
                // the relief of a surface catches the light a little, from above and from the fire
                float3 tof = normalize(_SpireRoomFire.xyz - i.w + float3(0, .4, 0)); light *= 1 + (dot(fine, normalize(float3(.2, 1, .1))) - dot(n, normalize(float3(.2, 1, .1)))) * .55; light += i.l.a * .9 * saturate(dot(fine, tof) - dot(n, tof)) * float3(1, .56, .26);
                // lamps one has put up; furniture is lit by the fire as well
                if (_SpireRoomLive > .5) { float3 add = 0; for (int j = _Leaf > .5 ? 0 : 1; j < (int)_SpireLampN; j++) { float3 u = _SpireLampP[j].xyz - i.w; float d2 = dot(u, u), q = saturate(1 - d2 / (_SpireLampP[j].w * _SpireLampP[j].w)); q *= q; add += _SpireLampC[j].rgb * q * saturate(dot(fine, u * rsqrt(max(d2, 1e-4))) * .75 + .3) * (j == 0 ? flick : 1); } light += add * (.35 + .65 * saturate(dot(i.l.rgb, float3(1, 1, 1)))); }
                if (i.w.y < -400) light = light * 1.55 + saturate(dot(fine, normalize(float3(-.4, .8, .6)))) * float3(.75, .70, .62);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                light *= lerp(float3(.72, .66, .80), 1, smoothstep(.35, .95, SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos))));
                #endif
                #if defined(_SPIRE_RT)
                light *= lerp(float3(.52, .46, .62), 1, smoothstep(.05, .95, RaySeen(i.pos).y));
                #endif
                // in broad steps, as everything is painted here
                float lum = max(light.r, max(light.g, light.b)), st = lum * 5; st = (floor(st) + smoothstep(.25, .75, frac(st))) / 5; light *= lerp(1, st / max(lum, .02), .45);
                // who stands there throws a soft shadow
                float2 u = i.w.xz - _SpireRoomHero.xz; light *= 1 - .45 * _SpireRoomHero.w * exp(-dot(u, u) * 7) * step(abs(i.w.y - _SpireRoomHero.y), .25) * saturate(n.y);
                light *= 1 + _SpireDay.rgb * street; float3 r = b * light; float3 h = normalize(v + tof);
                #if defined(_SPIRE_PBR)
                {
                    float rough = (m == 3 ? .40 : m == 1 ? .62 : m == 2 ? .70 : .86) - (smooth - .35) * .45 + rr_; float3 L = normalize(tof * (.35 + i.l.a * 2) + float3(.2, .9, .1)), up = reflect(-v, fine), glow = i.l.a * flick * float3(1, .56, .26) * 2.2 + i.l.rgb * 1.3;
                    // a room mirrors its own light: brighter towards the fire and overhead, dark towards the floor
                    float3 room = light * lerp(.35, .95, smoothstep(-.6, .8, up.y)) + float3(1, .62, .32) * i.l.a * 1.6 * pow(saturate(dot(up, tof)), lerp(24, 3, saturate(rough))); room = min(room, 2);
                    #if defined(_SPIRE_RT)
                    if ((m == 3 || rough < .72) && distance(GetCameraPositionWS(), i.w) < 45) { float4 mi = RayMirror(i.pos, mul((float3x3)UNITY_MATRIX_V, fine - n).xy * .06, saturate(rough * (m == 3 ? .45 : 1))); float show = m == 3 ? mi.a : 0; r *= 1 - .45 * show; rough = lerp(rough, rough * .6, show); room = lerp(room, mi.rgb * (1 + .30 * show), mi.a); }
                    #endif
                    r = Pbr(r, b, n, fine, v, L, glow, room, 1, rough, m == 3 ? 1 : 0, 1 - saturate(i.g * 2));
                }
                #endif
                if (m == 3) r += (b * .6 + .05) * smoothstep(.90, .97, dot(fine, h)) * lum; else if (m == 1) r += b * .20 * smoothstep(.86, .96, dot(fine, h)) * lum * (.4 + smooth);
                float fres = 1 - saturate(dot(n, v)); r += b * light * pow(fres, 4) * .25;
                r = lerp(r, b * (1.15 + 1.1 * i.g), saturate(i.g * 1.4)); r = r / (1 + max(0, max(r.r, max(r.g, r.b)) - 1) * .35);
                r = lerp(r, _Mark.rgb, _Mark.a); return half4(ToScreen(max(r, 0)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull Off ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A i) : SV_POSITION { return TransformWorldToHClip(TransformObjectToWorld(i.p.xyz)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        // what the soft shadows in the corners are reckoned from: without these two they saw through the counters and drew the legs behind them
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { Behind(i.w); Open_(i.w); return 0; }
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
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { Behind(i.w); Open_(i.w); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
