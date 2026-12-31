// The windows of a room, seen from inside: behind the glass lies the city, as a round picture taken from just outside it (panes/outlook.py, Outlook.cs). The street itself is not drawn while one is in a room.
// The look is followed to the ground, the houses across or the sky, taken as a plain box, so that the street moves behind the glass as a real one would. Its light is that of the hour.
Shader "Spire/Outlook"
{
    Properties { _Pic ("Street", 2D) = "" {} _Size ("Size of the picture", Float) = 1024 _Clear ("0 glows as the windows of the city, 1 clear", Range(0, 1)) = 0 _Glow ("Glass of the city, and how strongly it glows", Vector) = (1, .824, .541, .549) }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+20" }
        Pass
        {
            Name "Paint"
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off ZTest LEqual Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Pic_ST, _Glow; float _Size, _Clear;
            CBUFFER_END
            TEXTURE2D(_Pic); SAMPLER(sampler_Pic);
            float4x4 _SpireDoorM; float4 _SpireDoorS, _SpireDay, _SpireAir, _SpireWet;
            // p: place in the world. l: the same place seen from where the picture was taken (right, up, out). k: the way out. lo, hi: the street as a box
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
            // as in SpireRoom: from the street one sees the room only through its doorway
            bool Thru(float3 w) { float3 p = mul(_SpireDoorM, float4(w, 1)).xyz, c = mul(_SpireDoorM, float4(GetCameraPositionWS(), 1)).xyz; if (c.z <= 0 || p.z >= 0) return false; float3 q = lerp(c, p, c.z / (c.z - p.z)); return abs(q.x) < _SpireDoorS.x && q.y > -.02 && q.y < _SpireDoorS.y; }
            float2 At(float3 p, float r) { return float2(clamp(atan2(p.x, max(p.z, 1e-4)) * .31830989 + .5, .002, .998), clamp(asin(clamp(p.y / r, -1, 1)) * .31830989 + .5, .002, .998)); }
            half4 frag(V i) : SV_Target
            {
                if (_SpireDoorS.z > .5 && _SpireDoorS.z < 1.5 && !Thru(i.w)) discard;
                // glowing or clear (Owen, 30 December): from the street this glass looks like that of every house, the same sums as in SpireIsle. It turns as one walks in, the glass nearest the door a little earlier
                float dark = saturate(_SpireDay.w), kk = saturate(_Clear * 1.5 - .5 * saturate(length(mul(_SpireDoorM, float4(i.w, 1)).xyz) / 12)); kk = _Clear >= 1 ? 1 : kk * kk * (3 - 2 * kk); float3 yellow = 0;
                UNITY_BRANCH if (kk < 1) { yellow = lerp(_Glow.rgb * .8 * max(.10, 1 + _SpireDay.rgb), (_Glow.rgb * (1.25 + 1.5 * _Glow.a) + .04) * (1 + .45 * dark), _Glow.a); yellow = lerp(yellow, saturate(yellow), saturate(kk * 3)); }
                UNITY_BRANCH if (kk <= 0) return half4(ToScreen(yellow), 1);
                float3 e = i.w - GetCameraPositionWS(); float far = length(e); float3 v = e / far; float2 f = i.k.yz; float3 d = float3(v.x * f.y - v.z * f.x, v.y, v.x * f.x + v.z * f.y);
                d += step(abs(d), 1e-5) * 2e-5; float3 t = (lerp(i.lo, i.hi, step(0, d)) - i.l) / d; if (d.z < 0) t.z = 99; float hi = max(.02, min(t.x, min(t.y, t.z))); float3 p = i.l + d * hi; float r = length(p);
                float lod = log2(max(1, (far + hi) * 2.0 * abs(UNITY_MATRIX_P._m11 == 0 ? 1 : 1 / UNITY_MATRIX_P._m11) / _ScreenParams.y / max(r, .3) * _Size * .31830989)); float3 c = SAMPLE_TEXTURE2D_LOD(_Pic, sampler_Pic, At(p, r), lod).rgb;
                // the light of the hour, the grey of rain and the haze of what is far off
                float night = saturate(_SpireDay.w), warm = saturate((min(c.r, c.g) - c.b - .12) * 5) * saturate(c.r * 3 - 1.9); float3 lit = c * max(.10, 1 + _SpireDay.rgb); c = lerp(lit, max(lit, c), warm * night); c = lerp(c, dot(c, float3(.3, .6, .1)) * float3(.92, .96, 1.02), .35 * saturate(_SpireWet.z)); c = lerp(c, _SpireAir.rgb, .22 * saturate((r - 12) / 30) * (1 - .6 * night));
                /* the glass itself is clear, with a light yellow tint (Owen, 30 December) */ c = lerp(saturate(c), lerp(float3(1, .84, .42), float3(.74, .55, .24), night), .14); return half4(ToScreen(lerp(yellow, c, kk)), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
