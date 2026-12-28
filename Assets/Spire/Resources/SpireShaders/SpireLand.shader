// The ground of Floor One. The corners carry only heights; colours, roads, mountains and the edge of the island come from three pictures (Scripts/Isle.cs).
Shader "Spire/Land"
{
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_LandC); SAMPLER(sampler_LandC); TEXTURE2D(_LandA); SAMPLER(sampler_LandA); TEXTURE2D(_LandB); SAMPLER(sampler_LandB);
        CBUFFER_START(UnityPerMaterial)
            float4 _Land; // where the pictures begin, and one over how far they reach
        CBUFFER_END
        float4 _SpireShade, _SpireAir, _SpireRim, _SpireCloud; float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
        TEXTURE2D_ARRAY(_SpireMap); SAMPLER(sampler_SpireMap); float _SpireMapOn;
        struct A { float4 p : POSITION; float3 n : NORMAL; };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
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
        
        V Make(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.n = i.n; return o; }
        float4 Aux(float2 p) { return SAMPLE_TEXTURE2D(_LandA, sampler_LandA, (p - _Land.xy) * _Land.zw); }
        // the edge of the island is torn, not smooth
        void Edge(float2 p) { float c = (SAMPLE_TEXTURE2D_LOD(_LandA, sampler_LandA, (p - _Land.xy) * _Land.zw, 0).g * 255 - 128) / 4; clip(c - .2 + (Noise(float3(p * .7, 0)) - .5) * 1.6 * step(c, 3)); }
        float4 Tex(float2 u, float l) { return SAMPLE_TEXTURE2D_ARRAY(_SpireMap, sampler_SpireMap, u, l); }
        ENDHLSL
        Pass
        {
            Name "Land"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Make
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 frag(V i) : SV_Target
            {
                float2 p = i.w.xz; Edge(p); float2 uv = (p - _Land.xy) * _Land.zw; float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.w); float dist = distance(GetCameraPositionWS(), i.w);
                float4 c = SAMPLE_TEXTURE2D(_LandC, sampler_LandC, uv), a = SAMPLE_TEXTURE2D(_LandA, sampler_LandA, uv), z = SAMPLE_TEXTURE2D(_LandB, sampler_LandB, uv); float3 b = c.rgb;
                float n1 = Noise(float3(p * .35, 1)), n2 = Noise(float3(p * 1.7, 2)), road = a.r * 15.94 + (n1 - .5) * 1.1 + (n2 - .5) * .5, coast = (a.g * 255 - 128) / 4;
                // big patches of lighter and deeper meadow, so that no lawn is one flat green
                float patch = Noise(float3(p * .021, 5)) * .6 + Noise(float3(p * .063, 9)) * .4; float green = saturate((b.g - max(b.r, b.b)) * 9); b = lerp(b, b * lerp(float3(.80, .93, .86), float3(1.12, 1.05, .82), smoothstep(.3, .7, patch)), green * .85);
                // rock on steep ground and in the mountains, sand of the shore
                float steep = 1 - n.y, rock = smoothstep(.20, .34, steep + (n1 - .5) * .10); float3 stone = lerp(float3(.60, .575, .64), float3(.76, .71, .68), n1); b = lerp(b, stone * lerp(.86, 1.08, n2), rock * .9);
                // a road has an edge, with a strip of worn grass beside it
                float way = (1 - smoothstep(2.35, 2.75, road)) * (1 - rock), worn = (1 - smoothstep(2.7, 4.3, road)) * (1 - rock); bool built = c.a < .02;
                b = lerp(b, b * float3(1.02, .93, .82), worn * .6); if (way > 0) { float rut = smoothstep(.45, 0, abs(road - 1.25)); b = lerp(b, lerp(float3(.80, .68, .52), max(b, float3(.70, .58, .44)), .45) * (1 - rut * .10), way * .85); }
                float lawn = saturate(green * (1 - rock) * (1 - way));
                float tone = 0; float3 bump = 0;
                if (_SpireMapOn > .5)
                {
                    float quiet = lerp(1, .45, saturate((dist - 30) / 120)); float3 w = pow(abs(n), 5); w /= w.x + w.y + w.z; float4 g = Tex(p / 5, 8), g2 = Tex(p / 17.3 + .3, 8), d = Tex(p / 4.6, 11), s = Tex(i.w.zy / 6, 5) * w.x + Tex(p / 6, 5) * w.y + Tex(i.w.xy / 6, 5) * w.z;
                    float k = lerp(lerp((d.b * 2 - 1) * .34, ((g.b + g2.b) - 1) * .55, lawn), (s.b * 2 - 1) * .72, rock); tone = k * quiet; float2 q = lerp(lerp(d.rg, g.rg, lawn), s.rg, rock) * 2 - 1; bump = float3(q.x, 0, q.y) * lerp(.10, .34, rock) * quiet;
                }
                b *= 1 + tone; b *= lerp(float3(1, 1, 1), tone < 0 ? float3(.95, .95, 1.09) : float3(1.06, 1.02, .93), saturate(abs(tone) * 2)); n = normalize(n + bump);
                float s0 = Noise(i.w * float3(.55, .8, .55)) * .6 + n2 * .4 - .5; b *= 1 + s0 * .14;
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float dl = dot(n, l.direction), att = smoothstep(.28, .62, l.shadowAttenuation);
                // past the reach of the real shadows the trees still stand on their own painted ones
                float farS = smoothstep(_MainLightShadowParams.z * 0 + 70, 110, dist); att *= lerp(1, 1 - z.a * .85, farS);
                float ao = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                ao = SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos));
                #endif
                float cl = 1; if (_SpireCloud.w > 0) { float2 u = p * .022 + _Time.y * float2(.018, .011); float f = Noise(float3(u, 0)) * .65 + Noise(float3(u * 2.3, 3)) * .35; cl = 1 - smoothstep(.50, .60, f) * _SpireCloud.w * lerp(1, .55, saturate(dist / 500)); }
                float k = smoothstep(.02, .16, dl) * att * cl; float3 dark = b * _SpireShade.rgb * 1.12, r = lerp(dark, b * float3(1.13, 1.07, .97) * lerp(.95, 1.04, saturate(dl)), k); r = lerp(r, r * float3(.74, .70, .90), (1 - smoothstep(.45, .95, ao)) * .7);
                r += b * _SpireRim.rgb * pow(1 - saturate(dot(n, v)), 4) * .22;
                float3 lamp = 0; for (int j = 0; j < (int)_SpireLampN; j++) { float3 u = _SpireLampP[j].xyz - i.w; float q = saturate(1 - dot(u, u) / (_SpireLampP[j].w * _SpireLampP[j].w)); q *= q; lamp += _SpireLampC[j].rgb * q * .8; } lamp /= 1 + max(lamp.r, max(lamp.g, lamp.b)) * .85; r += (b * .8 + .05) * lamp;
                float3 air = lerp(_SpireAir.rgb, _SpireRim.rgb, pow(saturate(dot(-v, l.direction)), 5) * .55); r = lerp(r, air, (1 - exp(-max(dist - 14, 0) * _SpireAir.a)) * .78); return half4(ToScreen(max(r, 0)), 1);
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
            V vert(A i)
            {
                V o; o.n = i.n; o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(ApplyShadowBias(o.w, i.n, _LightDirection));
                #if UNITY_REVERSED_Z
                o.pos.z = min(o.pos.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.pos.z = max(o.pos.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target { Edge(i.w.xz); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Make
            #pragma fragment frag
            half4 frag(V i) : SV_Target { Edge(i.w.xz); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Make
            #pragma fragment frag
            half4 frag(V i) : SV_Target { Edge(i.w.xz); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
