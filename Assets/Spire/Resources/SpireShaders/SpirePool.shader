// Still water under the ground: clear at the edge, turquoise where it is deep, with slow light on it.
Shader "Spire/Pool"
{
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _SpireLampP[8], _SpireLampC[8]; float _SpireLampN;
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.w = TransformObjectToWorld(p); o.pos = TransformWorldToHClip(o.w); return o; }
            float3 ToScreen(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            }
            float2 H(float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453); }
            // a net of light: how far the second nearest of wandering points is from the nearest
            float Net(float2 p, float t) { float2 i = floor(p), f = frac(p); float a = 8, b = 8; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 g = float2(x, y), o = H(i + g); o = .5 + .42 * sin(t + 6.2831 * o); float d = length(g + o - f); if (d < a) { b = a; a = d; } else if (d < b) b = d; } return b - a; }
            half4 frag(V i) : SV_Target
            {
                float2 u = GetNormalizedScreenSpaceUV(i.pos); float3 g = ComputeWorldSpacePosition(u, SampleSceneDepth(u), UNITY_MATRIX_I_VP); float deep = max(0, i.w.y - g.y), t = _Time.y; float3 v = normalize(GetCameraPositionWS() - i.w); float2 p = i.w.xz; float2 q = p + .12 * sin(p.yx * 1.7 + t * .8);
                float net = smoothstep(.13, .02, Net(q * .8, t * .7)) * .6 + smoothstep(.10, .02, Net(q * 1.9 + 3, t)) * .25; float3 l = .42; for (int k = 0; k < (int)_SpireLampN; k++) { float3 d = _SpireLampP[k].xyz - i.w; float e = saturate(1 - dot(d, d) / (_SpireLampP[k].w * _SpireLampP[k].w)); l += _SpireLampC[k].rgb * e * e * .55; }
                float3 c = lerp(float3(.30, .78, .74), float3(.06, .36, .46), smoothstep(.1, 2.2, deep)) * l + net * float3(.55, .95, .90) * (.25 + .5 * l); float fr = pow(1 - saturate(v.y), 3); c = lerp(c, l * float3(.75, .95, 1), fr * .45); float edge = smoothstep(.16, .03, deep + .05 * sin(p.x * 5 + t) * sin(p.y * 4 - t)); c = lerp(c, l * 1.25 + .1, edge * .75);
                return half4(ToScreen(saturate(c)), saturate(smoothstep(0, .05, deep) * (.42 + .40 * smoothstep(.1, 1.6, deep) + .2 * fr + .3 * edge)));
            }
            ENDHLSL
        }
    }
}
