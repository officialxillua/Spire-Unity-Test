// The windows of the shops: one sees a room behind the glass, but there is none. Each window looks into a small round picture of the finished room, taken from just behind the glass,
// and the room as a plain box (panes/bake.py, Panes.cs). The look is followed to the wall, floor or ceiling of the box and shows what the picture has there: the room moves behind the glass as a real one would, and nothing can tear.
Shader "Spire/Window"
{
    Properties { _Col ("Room", 2DArray) = "" {} _Size ("Size of a picture", Float) = 512 }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" }
        Pass
        {
            Name "Paint"
            Tags { "LightMode"="UniversalForward" }
            Cull Back ZWrite Off ZTest LEqual Offset -1, -1 Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Size;
            CBUFFER_END
            TEXTURE2D_ARRAY(_Col); SAMPLER(sampler_Col);
            float4x4 _SpireDoorM; float4 _SpireDoorS, _SpireDay;
            // lo, hi: the room as a box. p: place in the world. l: the same place seen from where the picture was taken (right, up, in). k: number of the picture, and the way in
            struct A { float4 p : POSITION; float3 l : TEXCOORD0; float3 k : TEXCOORD1; float3 lo : TEXCOORD2; float3 hi : TEXCOORD3; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 l : TEXCOORD1; nointerpolation float3 k : TEXCOORD2; nointerpolation float3 lo : TEXCOORD3; nointerpolation float3 hi : TEXCOORD4; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.l = i.l; o.k = i.k; o.lo = i.lo; o.hi = i.hi; return o; }
            float3 ToScreen(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            }
            // as in SpireIsle: an open doorway is no window
            void Doorway(float3 w)
            {
                if (_SpireDoorS.z < .5) return; float3 p = mul(_SpireDoorM, float4(w, 1)).xyz, c = mul(_SpireDoorM, float4(GetCameraPositionWS(), 1)).xyz; bool thru = false;
                if ((c.z > 0) != (p.z > 0)) { float3 q = lerp(c, p, c.z / (c.z - p.z)); thru = abs(q.x) < _SpireDoorS.x && q.y > -.02 && q.y < _SpireDoorS.y; }
                if (_SpireDoorS.z < 1.5 ? thru : !(thru && p.z > 0)) discard;
            }
            float2 At(float3 p, float r) { return float2(clamp(atan2(p.x, max(p.z, 1e-4)) * .31830989 + .5, .002, .998), clamp(asin(clamp(p.y / r, -1, 1)) * .31830989 + .5, .002, .998)); }
            half4 frag(V i) : SV_Target
            {
                Doorway(i.w); float3 e = i.w - GetCameraPositionWS(); float far = length(e), a = saturate((34 - far) / 10); if (a <= 0) discard; float3 v = e / far;
                float2 f = i.k.yz; float3 d = float3(v.x * f.y - v.z * f.x, v.y, v.x * f.x + v.z * f.y); float k = i.k.x;
                // on to the wall of the box
                d += step(abs(d), 1e-5) * 2e-5; float3 t = (lerp(i.lo, i.hi, step(0, d)) - i.l) / d; if (d.z < 0) t.z = 99; float hi = max(.02, min(t.x, min(t.y, t.z)));
                float3 p = i.l + d * hi; float r = length(p); float lod = log2(max(1, (far + hi) * 2.0 * abs(UNITY_MATRIX_P._m11 == 0 ? 1 : 1 / UNITY_MATRIX_P._m11) / _ScreenParams.y / max(r, .3) * _Size * .31830989));
                float3 c = SAMPLE_TEXTURE2D_ARRAY_LOD(_Col, sampler_Col, At(p, r), k, lod).rgb;
                // no haze and no sky on the glass (Owen, 30 December). By night the rooms are a little brighter, as the light of the street
                float night = saturate(_SpireDay.w); c *= lerp(1.0, 1.10, night); /* a blue tint, so that one sees there is glass (Owen, 30 December; yellow was tried: 1 .84 .42) */ c = lerp(c, lerp(float3(.46, .74, 1), float3(.24, .42, .72), night), .24);
                return half4(ToScreen(saturate(c)), a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
