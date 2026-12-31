// Lays the light that goes on from thing to thing over the picture (Bounce.cs). It lifts what is there, so drawn lines stay dark and every surface keeps its own colour.
Shader "Spire/Bounce"
{
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" } Tags { "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off Blend DstColor One, Zero One
        Pass
        {
            Name "Bounce"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            Texture2D<float4> _Pic, _Light; float4 _Size; float _Strong;
            struct V { float4 p : SV_POSITION; float2 u : TEXCOORD0; };
            V vert(uint id : SV_VertexID) { V o; o.p = GetFullScreenTriangleVertexPosition(id); o.u = GetFullScreenTriangleTexCoord(id); return o; }
            half4 frag(V i) : SV_Target
            {
                float z = LinearEyeDepth(SampleSceneDepth(i.u), _ZBufferParams); float2 q = i.u * _Size.xy - .5, b = floor(q), f = q - b; float3 s = 0; float all = 0; int2 top = (int2)_Size.xy - 1;
                for (int k = 0; k < 4; k++) { int2 o = int2(k & 1, k >> 1); float4 v = _Light.Load(int3(clamp((int2)b + o, 0, top), 0)); if (v.a <= 0) continue; float2 g = lerp(1 - f, f, o); float w = (g.x * g.y + .01) / (.01 + abs(v.a - z) / (z * .02 + .02)); s += v.rgb * w; all += w; }
                if (all < 1e-5) return 0; s /= all; float l = dot(_Pic.SampleLevel(sampler_LinearClamp, i.u, 2.5).rgb, float3(.3, .5, .2));
                s *= _Strong * lerp(1.25, .55, saturate(l * 1.2)) / (.14 + l); return half4(min(s, .85), 0);
            }
            ENDHLSL
        }
    }
}
