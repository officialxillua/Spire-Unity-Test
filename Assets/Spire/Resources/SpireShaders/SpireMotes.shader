// Soft lights round the great tower: the glow of a floating crystal (one square, turned to the eye) and the small motes that rise along the tower. Script: GreatTower.cs
// corner.xy: which corner of the square. corner.z: 0 a glow, 1 a mote. corner.w: size in metres. A mote gets its three lots from its place (0 to 1).
Shader "Spire/Motes"
{
    Properties { _Tint ("Colour", Color) = (.45, 1, .92, 1) _Power ("Strength", Float) = 1 _Clock ("Time", Float) = 0 }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
        Pass
        {
            Name "Motes"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint; float _Power, _Clock;
            CBUFFER_END
            float4 _SpireDay;
            struct A { float4 p : POSITION; float4 k : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 q : TEXCOORD0; };
            V vert(A i)
            {
                V o; float3 w; float a = 1, size = i.k.w;
                if (i.k.z > .5)
                {
                    float h = frac(i.p.y + _Clock * .004 * (.5 + i.p.z)), way = i.p.x * 6.2832 + _Clock * .05 * (i.p.z - .3) + h * 5, r = lerp(165, 58, pow(h, .7)) + i.p.z * 70;
                    w = TransformObjectToWorld(float3(sin(way) * r, h * 2700, cos(way) * r)); a = smoothstep(0, .04, h) * (1 - smoothstep(.93, 1, h)) * (.55 + .45 * sin(_Clock * 2 + i.p.x * 90));
                    // never smaller than a point of the picture, then fainter instead
                    float far = distance(w, GetCameraPositionWS()), least = far * .0011; size = max(size, least);
                }
                else { w = TransformObjectToWorld(i.p.xyz); size *= length(TransformObjectToWorldDir(float3(0, 1, 0), false)); }
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz; w += (right * i.k.x + up * i.k.y) * size; o.pos = TransformWorldToHClip(w); o.q = float3(i.k.xy, a); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float d = saturate(1 - length(i.q.xy)); return half4(_Tint.rgb * (d * d * i.q.z * _Power * (.55 + .75 * _SpireDay.w)), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
