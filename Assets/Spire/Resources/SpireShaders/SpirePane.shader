// The glass in the leaf of a door that moves (DoorLeaf.cs). From the street it glows yellow like the painted door and every window (Owen, 30 December); as the eye goes in it turns clear, with only a light yellow in it.
// One looks through it at the street that really stands there. While the street is not drawn (_Shut) a round picture of it stands in its place (SpireOut/d<number>.bytes, ready/hugo/1/doorglass.py),
// followed to the walls of a plain box as in SpireOutlook, so that the street moves behind the glass as a real one would.
Shader "Spire/Pane"
{
    Properties { _Pic ("Street", 2D) = "black" {} _In ("How far the eye is inside", Float) = 0 _Shut ("The street is not drawn", Float) = 0 _Size ("Size of the picture", Float) = 1024 _At ("Where the picture was taken", Vector) = (0, 0, 0, 0) _Way ("The way out", Vector) = (0, 0, 1, 0) _Lo ("Box", Vector) = (-9, -2, 0, 0) _Hi ("Box", Vector) = (9, 9, 9, 0) }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Name "Paint"
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Pic_ST, _At, _Way, _Lo, _Hi; float _In, _Shut, _Size;
            CBUFFER_END
            TEXTURE2D(_Pic); SAMPLER(sampler_Pic); float4 _SpireDay, _SpireAir, _SpireWet;
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.w = TransformObjectToWorld(p.xyz); o.pos = TransformWorldToHClip(o.w); return o; }
            float3 ToScreen(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            }
            float3 Turned(float3 v) { return float3(v.x * _Way.z - v.z * _Way.x, v.y, v.x * _Way.x + v.z * _Way.z); }
            half4 frag(V i) : SV_Target
            {
                // the glow as SpirePaint draws it on the painted door (255 210 138, 140)
                float night = saturate(_SpireDay.w); float3 gold = saturate(float3(1, .824, .541) * (1.14 * (1 + .45 * night) + .40 * (1 + _SpireDay.rgb)) + .02), tint = float3(1, .84, .42) * (1 - .45 * night), c = lerp(gold, tint, _In); float a = lerp(1, .14, _In);
                if (_Shut < .5) return half4(ToScreen(c), a);
                float3 e = i.w - GetCameraPositionWS(); float far = length(e); float3 d = Turned(e / far), l = Turned(i.w - _At.xyz); d += step(abs(d), 1e-5) * 2e-5; float3 t = (lerp(_Lo.xyz, _Hi.xyz, step(0, d)) - l) / d; if (d.z < 0) t.z = 99; float hi = max(.02, min(t.x, min(t.y, t.z))); float3 p = l + d * hi; float r = length(p);
                float2 at = float2(clamp(atan2(p.x, max(p.z, 1e-4)) * .31830989 + .5, .002, .998), clamp(asin(clamp(p.y / r, -1, 1)) * .31830989 + .5, .002, .998));
                float lod = log2(max(1, (far + hi) * 2.0 * abs(UNITY_MATRIX_P._m11 == 0 ? 1 : 1 / UNITY_MATRIX_P._m11) / _ScreenParams.y / max(r, .3) * _Size * .31830989)); float3 b = SAMPLE_TEXTURE2D_LOD(_Pic, sampler_Pic, at, lod).rgb;
                // the light of the hour, the grey of rain and the haze of what is far off, as in SpireOutlook
                float warm = saturate((min(b.r, b.g) - b.b - .12) * 5) * saturate(b.r * 3 - 1.9); float3 lit = b * max(.10, 1 + _SpireDay.rgb); b = lerp(lit, max(lit, b), warm * night); b = lerp(b, dot(b, float3(.3, .6, .1)) * float3(.92, .96, 1.02), .35 * saturate(_SpireWet.z)); b = lerp(b, _SpireAir.rgb, .22 * saturate((r - 12) / 30) * (1 - .6 * night));
                return half4(ToScreen(saturate(lerp(b, c, a))), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
