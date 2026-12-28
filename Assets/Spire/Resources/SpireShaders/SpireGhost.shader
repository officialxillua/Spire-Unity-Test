// The picture somebody leaves behind while dashing
Shader "Spire/Ghost"
{
    Properties { _Color ("Colour", Color) = (.4,.9,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
            V vert(appdata_base v) { V o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float4 frag(V i) : SV_Target { float f = 1 - saturate(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.w))); return float4(_Color.rgb * (1 + f), _Color.a * (.12 + .88 * f * f)); }
            ENDCG
        }
    }
    Fallback Off
}
