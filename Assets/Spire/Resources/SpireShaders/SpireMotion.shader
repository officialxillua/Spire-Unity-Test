// Tells DLSS how things that move went from the last picture to this one. Draws nothing that one sees. Used as a second material (Dlss.cs).
Shader "Spire/Motion"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }
            ColorMask RG
            Cull Off
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
            struct A { float4 p : POSITION; float3 old : TEXCOORD4; };
            struct V { float4 cs : SV_POSITION; float4 now : TEXCOORD0; float4 was : TEXCOORD1; };
            V vert(A i)
            {
                V o; o.cs = TransformObjectToHClip(i.p.xyz);
                o.now = mul(_NonJitteredViewProjMatrix, mul(UNITY_MATRIX_M, float4(i.p.xyz, 1)));
                float3 b = unity_MotionVectorsParams.x == 1 ? i.old : i.p.xyz;
                o.was = mul(_PrevViewProjMatrix, mul(UNITY_PREV_MATRIX_M, float4(b, 1)));
                return o;
            }
            float4 frag(V i) : SV_Target { return float4(CalcNdcMotionVectorFromCsPositions(i.now, i.was), 0, 0); }
            ENDHLSL
        }
    }
}
