// The picture of the solid things, half as large, and in its alpha how far off each point is: what the mirrors of the next picture show (Rays.cs).
Shader "Spire/Keep"
{
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" } Tags { "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "Keep"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            half4 frag(Varyings i) : SV_Target { float2 u = i.texcoord; return half4(min(SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, u, 0).rgb, 8), LinearEyeDepth(SampleSceneDepth(u), _ZBufferParams)); }
            ENDHLSL
        }
    }
}
