// The picture the Blade Dancer leaves behind: a black shape with a red rim that is torn away from below (Crimson.cs)
Shader "Spire/Shadow"
{
    Properties { _Color ("Colour", Color) = (.9,.05,.12,1) }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass { ZWrite On ColorMask 0 CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 vert(float4 p : POSITION) : SV_POSITION { return UnityObjectToClipPos(p); }
            fixed4 frag() : SV_Target { return 0; }
            ENDCG }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
            V vert(appdata_base v) { V o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float H(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float N(float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1,0)), f.x), lerp(H(i + float2(0,1)), H(i + 1), f.x), f.y); }
            float4 frag(V i) : SV_Target
            {
                float k = saturate(_Color.a / .8), f = 1 - saturate(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.w))), h = N(float2((i.w.x + i.w.z) * 9, i.w.y * 2.2 - _Time.y * 2)); float a = k * 1.5 - h * .9; clip(a - .02);
                float rim = smoothstep(.55, .88, f); float3 c = lerp(float3(.006, .001, .003), _Color.rgb * _Color.rgb * 1.5, rim); c = lerp(_Color.rgb, c, smoothstep(.02, .16, a)); return float4(c, saturate(a * 3) * .93);
            }
            ENDCG
        }
    }
    Fallback Off
}
