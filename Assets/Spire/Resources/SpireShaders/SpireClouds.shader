// The sea of clouds under the floating island: soft heaps in three flat tones, the way the clouds of the sky are painted.
Shader "Spire/Clouds"
{
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _SpireDay, _SpireWet, _SpireShade, _SpireAir, _SpireRim, _SpireLow;
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            float3 ToScreen(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            }
            float Hs(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Ns(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hs(i), Hs(i + float2(1, 0)), f.x), lerp(Hs(i + float2(0, 1)), Hs(i + float2(1, 1)), f.x), f.y); }
            float Fb(float2 p) { return Ns(p) * .52 + Ns(p * 2.03 + 17.3) * .26 + Ns(p * 4.1 - 5.2) * .14 + Ns(p * 8.3 + 3.1) * .08; }
            float High(float2 p) { p += _Time.y * float2(1.6, .9); float a = Fb(p * .0048), b = Fb(p * .012 + a * 1.4); return a * .62 + b * .38; }
            V vert(float4 p : POSITION) { V o; o.w = TransformObjectToWorld(p.xyz); o.w.y += (High(o.w.xz) - .5) * 150; o.pos = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target
            {
                float2 p = i.w.xz; float h = High(p); float2 d = float2(High(p + float2(9, 0)) - h, High(p + float2(0, 9)) - h); float3 n = normalize(float3(-d.x * 16, 1, -d.y * 16)), sun = _MainLightPosition.xyz; float k = dot(n, sun) * .75 + (h - .5) * 1.5 + .12;
                float3 c = lerp(float3(.56, .62, .90), float3(.80, .86, .99), smoothstep(.36, .42, k)); c = lerp(c, float3(1, .99, .97), smoothstep(.62, .68, k)); c = lerp(c, _SpireRim.rgb * 1.02, .10);
                float far = distance(GetCameraPositionWS(), i.w); c *= (1 + _SpireDay.rgb) * (1 - .22 * _SpireWet.z); c = lerp(c, _SpireAir.rgb, 1 - exp(-far * .00055)); return half4(ToScreen(c), smoothstep(2350, 1300, far) * lerp(.80, 1, smoothstep(.30, .42, h)));
            }
            ENDHLSL
        }
    }
}
