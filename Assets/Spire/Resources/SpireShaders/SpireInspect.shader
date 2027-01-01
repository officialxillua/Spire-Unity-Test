// The blue line round a creature that is looked at (Inspect.cs). First its whole shape is marked in the stencil (bit 64), then the shape is drawn again a few points to every side, and only what sticks out is seen.
// So it needs no smooth normals, and every body gets a line of the same width. By Jerry Jr.
Shader "Spire/Inspect"
{
    Properties { _Color ("Colour", Color) = (.30, .72, 1, 1) _Off ("To the side, in points", Vector) = (0, 0, 0, 0) }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+30" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Off;
        CBUFFER_END
        struct A { float4 p : POSITION; };
        float4 vert(A i) : SV_POSITION { float4 o = TransformObjectToHClip(i.p.xyz); o.xy += _Off.xy * 2 / _ScaledScreenParams.xy * o.w; return o; }
        ENDHLSL
        Pass
        {
            Name "Shape"
            ColorMask 0 ZWrite Off ZTest Always Cull Off
            Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Line"
            ZWrite Off ZTest LEqual Cull Off
            Stencil { Ref 64 ReadMask 64 Comp NotEqual }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag() : SV_Target { return _Color; }
            ENDHLSL
        }
    }
    Fallback Off
}
