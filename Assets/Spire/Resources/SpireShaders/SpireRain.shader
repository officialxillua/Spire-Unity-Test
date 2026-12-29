// Rain and snow round the eye: one net of thousands of drops that wrap round in a box. _Kind 0 rain, 1 snow.
Shader "Spire/Rain"
{
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+60" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Off, _Vel, _Tone; float _Amount, _Snow;
            struct A { float3 c : POSITION; float4 s : TEXCOORD0; }; struct V { float4 p : SV_POSITION; float3 u : TEXCOORD0; float a : TEXCOORD1; };
            V vert(A i)
            {
                V o; float3 B = _Snow > .5 ? float3(30, 18, 30) : float3(26, 20, 26), cam = GetCameraPositionWS(), mid = cam - UNITY_MATRIX_V[2].xyz * 9; float3 at = i.s.xyz * B + _Off.xyz * (_Snow > .5 ? .7 + .6 * i.s.w : .85 + .3 * i.s.w);
                if (_Snow > .5) at.xz += float2(sin(_Time.y * (.7 + i.s.w) + i.s.x * 40), cos(_Time.y * (.6 + i.s.w) + i.s.z * 40)) * .45;
                float3 q = frac((at - mid) / B + .5) - .5, p = mid + q * B; float3 v = cam - p; float far = length(v); v /= max(far, .01); float3 e = abs(q) * 2; float edge = 1 - smoothstep(.75, 1, max(e.x, max(e.y, e.z)));
                float3 x, y; if (_Snow > .5) { x = UNITY_MATRIX_V[0].xyz * (.020 + .022 * i.s.w); y = UNITY_MATRIX_V[1].xyz * (.020 + .022 * i.s.w); } else { y = normalize(_Vel.xyz) * (.24 + .30 * i.s.w); x = normalize(cross(y, v)) * (.0055 + .0009 * far); }
                o.p = TransformWorldToHClip(p + x * i.c.x + y * i.c.y); if (i.s.w * .999 > _Amount) o.p = float4(2, 2, 2, 1); o.u = float3(i.c.xy, 0); o.a = edge * smoothstep(.6, 2.2, far) * _Tone.a; return o;
            }
            half4 frag(V i) : SV_Target
            {
                float a = _Snow > .5 ? smoothstep(1, .62, length(i.u.xy)) : smoothstep(1, .3, abs(i.u.x)) * smoothstep(1, .2, abs(i.u.y)); float3 c = _Tone.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
                #endif
                return half4(c, a * i.a);
            }
            ENDHLSL
        }
    }
}
