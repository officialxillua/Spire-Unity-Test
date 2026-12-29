// The inside of a boat: drawn just before the water and seen by nobody, so that the lake does not stand in the hull.
Shader "Spire/Lid"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
