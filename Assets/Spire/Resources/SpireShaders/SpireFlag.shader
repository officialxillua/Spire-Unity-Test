// Flags, bunting and washing on the line, moved by the wind of Scripts/Breeze.cs. In the light of Spire/Wood.
// COLOR.a: 0 stands still, about .5 a flag (POSITION is on the pole, uv.x how far out along the wind), 1 hangs (POSITION is on the line, uv.x how far down, NORMAL the way it can swing). uv.y: a number of its own for each cloth.
Shader "Spire/Flag"
{
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Nothing;
        CBUFFER_END
        float4 _SpireDay, _SpireWind, _SpireShade, _SpireAir, _SpireRim;
        float SpireGust(float2 p)
        {
            float t = _SpireWind.w, s = dot(p, _SpireWind.xy), c = p.x * _SpireWind.y - p.y * _SpireWind.x, slow = .5 + .5 * sin(t * .11 + .7 * sin(t * .047));
            return max(0, (.38 + .62 * slow) * (.55 + .42 * sin(s * .055 - t * 1.05 + 1.3 * sin(c * .021 + t * .07)) + .24 * sin(s * .13 - t * 2.1 + c * .045)));
        }
        struct A { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 c : COLOR; };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 c : TEXCOORD2; float still : TEXCOORD3; };
        float3 ToScreen(float3 c)
        {
        #ifdef UNITY_COLORSPACE_GAMMA
            return c;
        #else
            return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
        #endif
        }
        V Make(A i)
        {
            V o; float3 w = TransformObjectToWorld(i.p), n = TransformObjectToWorldNormal(i.n); float t = _SpireWind.w, d = i.uv.x, g = saturate(SpireGust(w.xz) * _SpireWind.z * .8 + .12); float3 to = float3(_SpireWind.x, 0, _SpireWind.y), side = float3(_SpireWind.y, 0, -_SpireWind.x);
            if (i.c.a > .25 && i.c.a < .75)
            {
                // hangs down in a lull and stands out in a gust, with waves that run to the free end and grow on the way
                float hang = lerp(1.15, .10, smoothstep(.05, .75, g)), k = 3.4, v = t * (4 + 5 * g) + i.uv.y, amp = (.05 + .13 * g) * saturate(d * 1.2), ph = d * k - v + w.y * .5;
                w += to * d * cos(hang) - float3(0, d * sin(hang), 0) + side * sin(ph) * amp + float3(0, .02 * sin(ph * 1.7) * d, 0); n = normalize(side - to * cos(ph) * amp * k * 1.3 + float3(0, .25, 0));
            }
            else if (i.c.a >= .75)
            {
                float f = dot(to, n), s = f < 0 ? -1 : 1, ang = (abs(f) * g * 1.05 + sin(t * 2.3 + i.uv.y + w.x * .7 + w.z * .6) * (.05 + .16 * g)) , rip = sin(d * 5 - t * (3 + 4 * g) + i.uv.y * 3 + (w.x + w.z) * 2.2) * (.012 + .045 * g) * saturate(d * 1.6);
                float3 a = n * s; w += float3(0, -d * cos(ang), 0) + a * (d * sin(ang) + rip); n = normalize(a * cos(ang) + float3(0, sin(ang), 0) + cross(n, float3(0, 1, 0)) * rip * 5);
            }
            o.w = w; o.n = n; o.c = i.c.rgb; o.still = i.c.a < .25; o.pos = TransformWorldToHClip(w); return o;
        }
        ENDHLSL
        Pass
        {
            Name "Flag"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            V vert(A i) { return Make(i); }
            half4 frag(V i) : SV_Target
            {
                float3 v = normalize(GetCameraPositionWS() - i.w), n = normalize(i.n); if (dot(n, v) < 0 && i.still < .5) n = -n; Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float d = dot(n, l.direction), att = smoothstep(.28, .62, l.shadowAttenuation);
                // thin cloth: the sun comes through it
                float k = smoothstep(.02, .16, d) * att, thru = i.still > .5 ? 0 : saturate(-d) * att * .55; float3 r = lerp(i.c * _SpireShade.rgb * 1.05, i.c * float3(1.13, 1.07, .97), max(k, thru)); r += i.c * _SpireRim.rgb * pow(1 - saturate(dot(n, v)), 4) * .3;
                r *= 1 + _SpireDay.rgb; float dist = distance(GetCameraPositionWS(), i.w); float3 air = lerp(_SpireAir.rgb, _SpireRim.rgb, pow(saturate(dot(-v, l.direction)), 5) * .55); r = lerp(r, air, (1 - exp(-max(dist - 14, 0) * _SpireAir.a)) * .78); return half4(ToScreen(max(r, 0)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float3 _LightDirection;
            V vert(A i)
            {
                V o = Make(i); o.pos = TransformWorldToHClip(ApplyShadowBias(o.w, _LightDirection, _LightDirection));
                #if UNITY_REVERSED_Z
                o.pos.z = min(o.pos.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.pos.z = max(o.pos.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            V vert(A i) { return Make(i); }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            V vert(A i) { return Make(i); }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
