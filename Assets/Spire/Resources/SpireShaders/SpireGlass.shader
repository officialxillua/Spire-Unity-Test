// The mirror where one changes looks: what the eye behind the glass sees (Gates.cs), with a silver sheen, a bevelled edge and a glint that runs over it now and then. From further off it only shows a quiet sky.
Shader "Spire/Glass"
{
    Properties
    {
        [NoScaleOffset] _Pic ("What it shows", 2D) = "black" {}
        _Show ("How much of it", Float) = 0
    }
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
            float4x4 _Way; float _Show;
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
            TEXTURE2D(_Pic); SAMPLER(sampler_Pic); float4 _SpireShade, _SpireAir, _SpireDay;
            float3 Own(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return LinearToSRGB(max(c, 0));
            #endif
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 v = normalize(i.w - GetCameraPositionWS()), n = TransformObjectToWorldNormal(float3(0, 0, -1)); float s = length(i.uv), T = _Time.y;
                if (dot(n, v) > 0) { float g = .5 + .5 * sin(s * 30); return half4(ToScreen(lerp(float3(.30, .20, .12), float3(.62, .44, .20), smoothstep(.86, .92, s) + .12 * g) * (1 + _SpireDay.rgb)), 1); }
                // the bevel bends the picture a little
                float bev = smoothstep(.88, .97, s); float3 w = i.w - TransformObjectToWorldDir(float3(i.uv * float2(.74, 1.53), 0), false) * bev * .10; float4 c = mul(_Way, float4(w, 1)); float2 u = c.xy / max(c.w, 1e-4) * .5 + .5;
                float3 q = reflect(v, n), sky = lerp(lerp(_SpireAir.rgb, 1, .25), float3(.42, .62, .96), smoothstep(0, .7, q.y)); sky = lerp(_SpireShade.rgb * .7, sky, smoothstep(-.35, .15, q.y)) * (1 + _SpireDay.rgb); float3 r = lerp(sky, Own(SAMPLE_TEXTURE2D(_Pic, sampler_Pic, saturate(u)).rgb), saturate(_Show));
                r = r * float3(.95, .985, 1.0) + float3(.018, .026, .034); r += bev * .10 + pow(1 - saturate(dot(-v, n)), 4) * .22;
                float gl = i.uv.x * .5 + i.uv.y * .8 - (frac(T * .11) * 7 - 2.2); r += (smoothstep(.13, .0, abs(gl)) + .6 * smoothstep(.04, 0, abs(gl - .24))) * .16;
                return half4(ToScreen(min(r, 1.6)), 1);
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
            half4 frag(V i) : SV_Target { return half4(normalize(TransformObjectToWorldNormal(float3(0, 0, -1))), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
