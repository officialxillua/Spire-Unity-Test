// The mirror where one changes looks: painted silver in the game's own way, not a real reflection. It costs next to nothing.
Shader "Spire/Glass"
{
    Properties { _Kind ("unused", Float) = 0 }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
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
        CBUFFER_START(UnityPerMaterial)
            float4 _Front, _Side; float _Kind; // which way it looks and its right hand, given by Gates.cs: small models are joined while drawing and lose their own
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; };
        V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.uv = i.uv; return o; }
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
            float4 _SpireDay;
            float MB(float v, float e) { return smoothstep(e - .012, e + .012, v); }
            float MS(float2 p, float k) { p = abs(p) / k; return max(smoothstep(.13, .0, p.x) * smoothstep(1.0, .1, p.y), smoothstep(.13, .0, p.y) * smoothstep(1.0, .1, p.x)) + smoothstep(.26, .12, length(p)); }
            // painted silver: a sky in four brushed washes, broad slanting bands of shine that slide as one walks past, a bevel, and a few stars that come and go
            float3 Silver(float2 u, float2 sl, float T)
            {
                float2 m = u * float2(.82, 1.68), q = m + sl * .22; float s = length(u), a = q.x * .82 + q.y * .57, w = (Noise(float3(q * 1.6, 2.0)) - .5) * .34 + (Noise(float3(q * 5.0, 7.0)) - .5) * .06, h = q.y + q.x * .22 + w;
                float3 r = lerp(float3(.55, .61, .82), float3(.60, .74, .90), smoothstep(-1.05, -.75, h)); r = lerp(r, float3(.70, .86, .94), smoothstep(-.32, -.10, h)); r = lerp(r, float3(.82, .94, .95), smoothstep(.40, .60, h)); r = lerp(r, float3(.92, .985, .97), smoothstep(1.0, 1.2, h));
                float e = (Noise(float3(q * 2.2, 11.0)) - .5) * .045, b1 = MB(.150 - abs(a - .34 + e), .0), b2 = MB(.045 - abs(a - .59 + e), .0), b3 = MB(.085 - abs(a + .46 - e), .0), b4 = MB(.020 - abs(a + .30 - e), .0);
                r = lerp(r, float3(.99, 1.0, .995), b1 * .72 + b2 * .50); r = lerp(r, float3(.90, .98, 1.0), b3 * .42 + b4 * .42);
                float g = a - (frac(T * .10) * 6.0 - 1.8); r = lerp(r, float3(1.0, 1.0, .97), MB(.10 - abs(g), .0) * .45 + MB(.022 - abs(g - .17), .0) * .45);
                // under the frame: a cool shade above and to the left, a light edge below
                float f = s + (Noise(float3(u * 4.0, 3.0)) - .5) * .03, lee = smoothstep(-.5, .7, dot(u, float2(-.5, .75))); r = lerp(r, r * float3(.62, .68, .90), MB(f, .885) * lerp(.25, .9, lee)); r = lerp(r, float3(.96, 1.0, .97), MB(f, .925) * (1.0 - MB(f, .955)) * lerp(.85, .25, lee));
                r += float3(1.0, 1.0, .95) * (MS(m - float2(.33, .82), .17) * (.55 + .45 * sin(T * 1.7)) + MS(m - float2(-.36, -.52), .12) * (.5 + .5 * sin(T * 2.3 + 2.0)) + MS(m - float2(-.20, 1.02), .08) * (.5 + .5 * sin(T * 2.9 + 4.0)));
                return min(r, 1.12);
            }
            half4 frag(V i) : SV_Target
            {
                float3 v = normalize(i.w - GetCameraPositionWS()); float s = length(i.uv), d = dot(_Front.xyz, v);
                // the back is wood in a golden rim
                if (d > 0) { float g = .5 + .5 * sin(s * 30); return half4(ToScreen(lerp(float3(.30, .20, .12), float3(.62, .44, .20), smoothstep(.86, .92, s) + .12 * g) * (1 + _SpireDay.rgb)), 1); }
                float3 r = Silver(i.uv, float2(dot(v, _Side.xyz), v.y) / max(-d, .35), _Time.y); return half4(ToScreen(max(r * (1 + _SpireDay.rgb * .8), 0)), 1);
            }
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
            half4 frag(V i) : SV_Target { return half4(_Front.xyz, 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
