// The shine of a good weapon (WeaponGlow.cs): a soft light that lies round the weapon itself, whatever its shape. Two passes: a skin a little outside it that fades outwards, and a thin sheen on its edges.
Shader "Spire/Glow"
{
    Properties { _Tone ("Colour, and how strong", Vector) = (1,1,1,.5) _Wide ("How far out, metres", Float) = .02 }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" "IgnoreProjector"="True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Tone; float _Wide;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
        V Out(A i, float wide, float fore) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 c = GetCameraPositionWS(); o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.w += o.n * wide * clamp(distance(c, o.w) * .22, .6, 2.5); o.pos = TransformWorldToHClip(o.w - normalize(o.w - c) * fore); return o; }
        ENDHLSL
        Pass
        {
            Name "Round it"
            Tags { "LightMode"="UniversalForward" }
            Blend One One ZWrite Off Cull Front
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            V vert(A i) { return Out(i, _Wide, 0); }
            half4 frag(V i) : SV_Target { float f = saturate(abs(dot(normalize(i.n), normalize(GetCameraPositionWS() - i.w)))); return half4(_Tone.rgb * _Tone.a * smoothstep(0, .75, f) * f, 0); }
            ENDHLSL
        }
        Pass
        {
            Name "On its edges"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            V vert(A i) { return Out(i, .0008, .004); }
            half4 frag(V i) : SV_Target { float f = 1 - saturate(dot(normalize(i.n), normalize(GetCameraPositionWS() - i.w))); return half4(_Tone.rgb * _Tone.a * (.05 + .55 * f * f * f), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
