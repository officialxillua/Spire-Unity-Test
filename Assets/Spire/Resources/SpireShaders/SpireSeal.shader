// The glowing seal of the great gate (GateSeal.cs): thin lines before the two leaves. Shut it looks as it was painted; when the gate opens it lights up and goes out from the middle to the sides. By Hugo.
Shader "Spire/Seal"
{
    Properties { _Out ("How far it has gone out", Float) = 0 }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" }
        Pass
        {
            Name "Seal"
            Tags { "LightMode"="UniversalForward" }
            Cull Back ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Out;
            CBUFFER_END
            float4 _SpireDay, _SpireAir, _SpireShade;
            #include "SpireDoorway.hlsl"
            struct A { float4 p : POSITION; float4 c : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float4 c : TEXCOORD1; float side : TEXCOORD2; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.c = i.c; o.side = abs(i.p.x) / 5.4; return o; }
            float3 ToScreen(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            }
            half4 frag(V i) : SV_Target
            {
                if (DoorCuts(i.w, GetCameraPositionWS(), true)) discard;
                // the same glow as SpirePaint gives the gate
                float g = i.c.a; float3 b = i.c.rgb, r = b * lerp(_SpireShade.rgb, float3(1.13, 1.07, .97), .5) * (1 + _SpireDay.rgb); r = lerp(r, (b * (1.25 + 1.5 * g) + .04) * (1 + .45 * _SpireDay.w), g);
                float dist = distance(GetCameraPositionWS(), i.w); r = lerp(r, _SpireAir.rgb, (1 - exp(-max(dist - 14, 0) * _SpireAir.a)) * .78 * (1 - g * .6));
                // it lights up at once, and the dark runs from the middle to the hinges with a bright edge
                float left = smoothstep(0, .25, i.side - _Out * 1.3 + .25); r += b * (.55 * smoothstep(0, .15, _Out) + .9 * (1 - left));
                return half4(ToScreen(max(r, 0)), left);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
