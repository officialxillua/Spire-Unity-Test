// The skin of a person: one crisp edge between light and shade, a warm line where they meet, a rim of light from behind, an ink line round the figure.
// The face (iris, lids, brows, mouth, lines of age) is painted on from one picture, _Parts: red the iris, green the white, blue the dark lines. The underwear is painted on by place.
// Colours are given as plain numbers in screen colours, by People.cs. Made by mkshader.py from the viewer's body.frag.
Shader "Spire/Person"
{
    Properties
    {
        [NoScaleOffset] _Parts ("Parts of the face", 2D) = "black" {}
        _SkinC ("Skin", Vector) = (1,.8,.75,1)
        _EyeC ("Iris", Vector) = (.3,.5,.8,1)
        _HairC ("Brows", Vector) = (.2,.2,.3,1)
        _Scalp ("Skull under the hair", Vector) = (0,0,0,0)
        _Pick ("Eye, brow, mouth", Vector) = (0,0,0,0)
        _Face0 ("Eye x, eye y, mouth y", Vector) = (.0485,1.752,1.682,0)
        _MkL ("Eyeshadow", Vector) = (0,0,0,0)
        _MkP ("Lips", Vector) = (0,0,0,0)
        _MkB ("Blush", Vector) = (0,0,0,0)
        _MkX ("Eyeliner, freckles, beauty mark, shimmer", Vector) = (0,0,0,0)
        _Flash ("Flash", Vector) = (1,1,1,0)
        _Musc ("Muscle", Float) = 0
        _Male ("Male", Float) = 0
        _Age ("Age", Float) = 0
        _BrowY ("Brow height", Float) = 0
        _Line ("Outline width", Float) = 0.0027
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _SkinC, _EyeC, _HairC, _Scalp, _Pick, _Face0, _MkL, _MkP, _MkB, _MkX, _Flash; float _Musc, _Male, _Age, _BrowY, _Line;
        CBUFFER_END
        float4 _SpireShade, _SpireAir, _SpireRim; float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        // p and n come bent by the bones already. t is the way of the ink line. r: where the point lies on the resting figure (its left is +x), and w: how deep a muscle line is there
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float4 r : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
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
        TEXTURE2D(_Parts); SAMPLER(sampler_Parts);
        // one field of the picture (left, top, width, height in points of 1536 x 1024). k: how much of the field a metre takes, for the right sharpness
        float4 Part(float2 q, float4 cell, float2 k, float2 gx, float2 gy) { float2 d = abs(q - .5), m = k * cell.zw / float2(1536, 1024); float2 u = (cell.xy + clamp(q, .004, .996) * cell.zw) / float2(1536, 1024); float4 c = SAMPLE_TEXTURE2D_GRAD(_Parts, sampler_Parts, float2(u.x, 1 - u.y), gx * m, gy * m); return max(d.x, d.y) > .495 ? 0 : c; }
        float3 Tint(float4 t, float3 iris, float3 dark) { return iris * t.r + float3(.99, .985, 1) * t.g + dark * t.b; }
        // how far inside the underwear a point lies (below 0: skin), its seams and the dark band of the shorts
        float Cloth(float3 p, out float seam, out float band)
        {
            float ax = abs(p.x), e; band = 0;
            if (_Male > .5) { e = min(1.166 - p.y, p.y - .880); band = step(1.142, p.y); seam = min(abs(p.y - .892), max(ax, -p.z * 9)); return e; }
            float fb = smoothstep(-.05, .02, p.z), s = smoothstep(0, .165, ax), lf = lerp(.972, 1.092, pow(max(s, 1e-5), .85)), lb = lerp(.955, 1.075, smoothstep(.045, .185, ax)), yt = 1.150 + .010 * (1 - fb) - .008 * fb * (1 - s); e = min(yt - p.y, (p.y - lerp(lb, lf, fb)) * .8); seam = min(abs(p.y - yt + .013), abs(ax - .062 - .55 * max(1.1 - p.y, -.1)) + (1 - fb) * 9);
            if (p.y > 1.23)
            {
                float2 q = float2((ax - .078) / .090, (p.y - 1.372) / .082); float cup = min((1 - length(q)) * .084, (1.410 + ax * .36 - p.y) * .9); cup = min(cup, (1.318 + .150 * smoothstep(-.085, .050, p.z) - p.y) * .55); /* at the side it runs down into the band of the back */ float bd = min(p.y - 1.284, 1.322 + .034 * exp(-ax * ax / .0012) * step(0, p.z) - p.y), st = min(.0068 - abs(ax - .101), p.y - 1.31); st = ax > .13 || p.y > 1.62 ? -1 : st; e = max(max(cup, bd), st); if (ax > .24) e = -1;
                seam = cup > .004 && ax > .030 ? abs(p.y - 1.352 - .55 * (ax - .02) - 1.2 * (ax - .08) * (ax - .08) * 3) : abs(p.y - 1.294) + (bd > 0 && cup < 0 ? 0 : 9);
            }
            return e;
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
            half4 frag(V i) : SV_Target
            {
                float3 p = i.r.xyz; float ax = abs(p.x), seam, band, e = Cloth(p, seam, band), fw = max(fwidth(e), 1e-5); bool cloth = e > 0; float3 b = _SkinC.rgb, n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w); float fc = 0; float2 gx = ddx(p.xy), gy = ddy(p.xy);
                if (!cloth && _Musc > 0) { float t = lerp(.60, .16, _Musc), g = smoothstep(t, t + .66, i.r.w) * smoothstep(0, .35, _Musc); b *= lerp(float3(1, 1, 1), float3(.86, .64, .62), g * (_Male > .5 ? .85 : .62)); }
                if (_Scalp.a > .5 && p.y > 1.66 && ax < .12) { float h = p.y - lerp(1.705, _Male > .5 ? 1.838 : 1.834, smoothstep(-.035, .070, p.z)); h = ax > (_Male > .5 ? .080 : .086) && p.y < 1.80 ? -1 : h; b = lerp(b, _Scalp.rgb, smoothstep(0, .008, h)); }
                if (!cloth && p.z > .015 && p.y > 1.60 && ax < .10)
                {
                    float2 f = float2(ax, p.y); float ew = _Male > .5 ? .070 : .080, eh = ew * (_Male > .5 ? .60 : .70), q0 = length((f - float2(_Face0.x + .006, _Face0.y - .028)) / float2(.027, .0125));
                    // a little red on the cheeks, the nose with its light
                    b = lerp(b, b * float3(1.04, .78, .77), exp(-q0 * q0) * (_Male > .5 ? .20 : .58) * (1 - _Age * .6));
                    // makeup: blush, freckles, beauty mark, eyeshadow, shimmer, eyeliner, lips
                    float zf = smoothstep(.015, .040, p.z);
                    if(_MkB.a>0.){float u=zf*exp(-pow(length((f-float2(_Face0.x+.012,_Face0.y-.026))/float2(.027,.0150)),2.));if(_MkX.y>0.)u=max(u,.75*exp(-pow(length((float2(p.x,p.y)-float2(0.,_Face0.y-.024))/float2(.034,.0100)),2.)));b=lerp(b,b*_MkB.rgb*1.12,u*_MkB.a);
                    if(_MkX.y>0.){float2 g=(float2(p.x,p.y)-float2(0.,_Face0.y-.022))/.0068,c=floor(g);float h=frac(sin(dot(c,float2(12.9898,78.233)))*43758.5453),h2=frac(h*57.31);float2 q=frac(g)-.5-(float2(h2,frac(h*91.7))-.5)*.55;float w=exp(-pow(length(float2(p.x/.052,(p.y-_Face0.y+.024)/.0135)),2.))*step(.42,h);b=lerp(b,b*float3(.66,.42,.34),smoothstep(.20,.12,length(q))*w*_MkX.y);}
                    if(_MkX.z>0.)b=lerp(b,float3(.25,.12,.14),smoothstep(.0018,.0012,length(float2(p.x,p.y)-float2(_Face0.x+.013,_Face0.y-.0315)))*_MkX.z);}
                    if(_MkL.a>0.){float2 g=f-float2(_Face0.x,_Face0.y);float zl=smoothstep(.016,.038,p.z),w=zl-zl*smoothstep(.50,1.,length((g-float2(.0050,.0140))/float2(.0430,.0200)));b=lerp(b,_MkL.rgb*lerp(1.,dot(b,float3(.34, .34, .34)),.25),w*_MkL.a);
                    float u=zl*(1.-smoothstep(.60,1.,length((g-float2(.0080,-.0110))/float2(.0255,.0112))));b=lerp(b,_MkL.rgb*lerp(1.,dot(b,float3(.34, .34, .34)),.35),u*_MkL.a*.42);
                    if(_MkX.w>0.){float h=exp(-pow(length((g-float2(.001,.0262))/float2(.017,.0048)),2.));b=lerp(b,min(_MkL.rgb*1.30+.24,float3(1., 1., 1.)),h*_MkX.w);}
                    if(_MkX.x>0.){float2 a0=float2(.0275,.0060),a1=float2(.0343,.0125),e0=a1-a0;float t0=clamp(dot(g-a0,e0)/dot(e0,e0),0.,1.),d0=length(g-a0-e0*t0);b=lerp(b,float3(.17,.10,.15),smoothstep(.0006,-.0002,d0-.0032*(1.-t0))*_MkX.x);}}
                    if(_MkP.a>0.){float2 g=float2(p.x,p.y-_Face0.z);float x=abs(g.x)/.0171,c=1.-x*x,up=.0050*pow(max(c,0.),.62)*(1.-.24*exp(-x*x/.02)),lo=-.0064*pow(max(c,0.),.70),w=x<1.?smoothstep(0.,.0012,min(up-g.y,g.y-lo)):0.;float3 l=_MkP.rgb*lerp(1.,dot(b,float3(.34, .34, .34)),.30);l=lerp(l,l*.68,max(smoothstep(.0035,0.,abs(g.y))*.6,smoothstep(.0021,.0004,min(up-g.y,g.y-lo))*.55));l=min(l+.36*exp(-pow(length((g-float2(.0008,-.0037))/float2(.0058,.0011)),2.)),float3(1., 1., 1.));b=lerp(b,l,w*_MkP.a);}
                    float nl = length((p.xy - float2(0, _Face0.z + .026)) / float2(.0075, .0022)); b = lerp(b, b * float3(.88, .62, .60), smoothstep(1.2, .70, nl) * .65); float nh = length((float2(p.x - .0015, p.y) - float2(0, _Face0.z + .0335)) / float2(.0022, .0034)); b = lerp(b, min(b * 1.12 + .05, 1), smoothstep(1.1, .5, nh) * .7);
                    // the lines of age, the mouth
                    float4 a = Part(float2(p.x / .2 + .5, .5 - (p.y - _Face0.y + .004) / .2), float4(0, 768, 256, 256), 1 / float2(.2, .2), gx, gy); b = lerp(b, b * float3(.70, .50, .52), a.a * smoothstep(.12, .95, _Age) * .9);
                    float mw = _Male > .5 ? .098 : .084; float4 t = Part(float2(p.x / mw + .5, .5 - (p.y - _Face0.z) / (mw * .375)), float4(_Pick.z * 512, 576, 512, 192), 1 / float2(mw, mw * .375), gx, gy); b = lerp(b, Tint(t, b * float3(.98, .56, .55), b * float3(.46, .20, .21)), t.a * (1 - .45 * step(.5, t.r) * _Male)); if (_Male < .5) { float lh = length((float2(p.x - .002, p.y) - float2(0, _Face0.z - .0042)) / float2(.0042, .0011)); b = lerp(b, min(b * 1.15 + .10, 1), smoothstep(1.1, .4, lh) * .75); }
                    // the eyes, lighter towards the bottom of the iris; the brows
                    t = Part(float2((ax - _Face0.x) / ew + .49, .535 - (p.y - _Face0.y) / eh), float4(_Pick.x * 512, 0, 512, 384), 1 / float2(ew, eh), gx, gy); float q = saturate(.5 - (p.y - _Face0.y) / eh * 1.6), lm = dot(_EyeC.rgb, .33); float3 ic = saturate(lerp(float3(lm, lm, lm), _EyeC.rgb, 1.22)) * lerp(.92, 1.75, q * q) + float3(.05, .04, .035) * q * q; b = lerp(b, Tint(t, ic, lerp(float3(.11, .075, .115), _HairC.rgb * .30, .35)), t.a); fc = t.a;
                    float bw = _Male > .5 ? .082 : .074; t = Part(float2((ax - _Face0.x) / bw + .49, .5 - (p.y - _Face0.y - (_Male > .5 ? .0235 : .031) - _BrowY) / (bw * .375)), float4(_Pick.y * 512, 384, 512, 192), 1 / float2(bw, bw * .375), gx, gy); b = lerp(b, _HairC.rgb, t.a); fc = max(fc, t.a * .6);
                }
                float3 cl = float3(.87, .93, .985); if (band > .5) cl = float3(.24, .27, .41); else cl = lerp(cl, float3(.52, .57, .80), (1 - smoothstep(.0004, .0011 + fw * .5, seam)) * .75); cl = lerp(cl, float3(.24, .25, .48), 1 - smoothstep(.0014, .0014 + fw, e)); b = lerp(b, cl, smoothstep(0, fw, e));
                bool skin = !cloth; Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float d = dot(n, l.direction), att = smoothstep(.28, .62, l.shadowAttenuation), s = d + (skin ? .16 : .02), k = smoothstep(.02, .065, s) * lerp(1, att, .92);
                float3 sh = skin ? float3(.90, .66, .73) : float3(.62, .62, .86), r = lerp(b * lerp(sh, sh * _SpireShade.rgb * 1.45, .45), b * float3(1.08, 1.04, 1), k); r *= lerp(skin ? .95 : .88, 1.05, smoothstep(-.35, .95, d)) * lerp(.93, 1.02, saturate(n.y * .6 + .55));
                float w = smoothstep(-.03, .035, s) * (1 - smoothstep(.05, skin ? .17 : .12, s)) * att; r = lerp(r, b * (skin ? float3(1.10, .64, .60) : float3(1.02, .86, .90)), w * (skin ? .50 : .25) * (1 - fc));
                float3 back = normalize(l.direction * float3(-.8, .35, -.8) + float3(0, .45, 0)); float rim = smoothstep(.60, .70, 1 - saturate(dot(n, v))) * smoothstep(0, .35, dot(n, back)); r += (b * .55 + .20) * _SpireRim.rgb * rim * (skin ? .55 : .6); r = lerp(r, b * lerp(.93, 1.03, k), fc * .8);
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
            V line_(A i) { return Ink(i, dot(i.t.xyz, i.t.xyz) > .01 ? i.t.xyz : i.n, _Line, .007); }
            half4 frag(V i) : SV_Target { float seam, band; bool cloth = Cloth(i.r.xyz, seam, band) > 0; float3 c = cloth ? band > .5 ? float3(.2, .22, .34) : float3(.87, .93, .985) : _SkinC.rgb; return half4(ToScreen(lerp(c * (cloth ? float3(.27, .20, .36) : float3(.50, .25, .27)), _Flash.rgb, _Flash.a * .7)), 1); }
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
