// Somebody made of light: one sees through her where she is flat to the eye, her edges shine. The same two tones as the paint (SpirePaint).
// First the depth alone, so that her own back and the folds behind do not show through the front.
Shader "Spire/Spirit"
{
    Properties
    {
        _Color ("Glow, a its strength", Color) = (.5,.68,1,1)
        _Flash ("Flash", Color) = (1,1,1,0)
        _Seen ("How much of her is there", Float) = 1
        _Thick ("How solid where she is flat", Float) = .4
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Flash; float _Seen, _Thick;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : TEXCOORD2; };
        V vert(A v) { V o; o.w = TransformObjectToWorld(v.p.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.n); o.c = v.c; return o; }
        ENDHLSL
        Pass
        {
            Name "Depth"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Light"
            Tags { "LightMode"="UniversalForward" }
            Cull Back ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float3 ToLight(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            }
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), e = normalize(GetCameraPositionWS() - i.w); float f = 1 - saturate(abs(dot(n, e))), lit = smoothstep(.02, .07, dot(n, GetMainLight().direction));
                float3 c = i.c.rgb * lerp(float3(.70, .70, .92), float3(1.10, 1.08, 1.04), lit); if (i.c.a > .5) c = i.c.rgb * 1.35; c = lerp(c, 1, _Flash.a);
                float rim = smoothstep(.45, .95, f), a = saturate(lerp(_Thick, .92, smoothstep(.25, .85, f)) + _Flash.a * .4); float3 glow = _Color.rgb * _Color.a * (.10 + 1.05 * rim);
                return float4((ToLight(c) * a + ToLight(saturate(glow)) * 1.2) * _Seen, a * _Seen);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
