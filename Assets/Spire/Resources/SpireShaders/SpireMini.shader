// The small round map: a piece of the painted sheet, turned the way one looks, cut out as a disc with a gold rim.
Shader "Spire/Mini"
{
    Properties { _MainTex ("Sheet", 2D) = "white" {} _At ("Middle and reach", Vector) = (.5,.5,.1,.1) _Turn ("cos, sin, strength", Vector) = (1,0,1,0) }
    SubShader
    {
        Tags { "Queue"="Overlay" } Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _At, _Turn;
            struct V { float4 p : SV_POSITION; float2 u : TEXCOORD0; };
            V vert(appdata_img i) { V o; o.p = UnityObjectToClipPos(i.vertex); o.u = i.texcoord * 2 - 1; return o; }
            float4 frag(V i) : SV_Target
            {
                float r = length(i.u), w = fwidth(r); float2 d = float2(i.u.x * _Turn.x + i.u.y * _Turn.y, i.u.y * _Turn.x - i.u.x * _Turn.y) / .93; float2 q = _At.xy + d * _At.zw;
                float3 c = tex2Dlod(_MainTex, float4(q, 0, 0)).rgb; float in_ = step(0, q.x) * step(q.x, 1) * step(0, q.y) * step(q.y, 1); c = lerp(float3(.13, .22, .33), c, in_); c *= 1 - .35 * smoothstep(.62, .95, r);
                float rim = smoothstep(.93 - w, .93 + w, r); float3 gold = lerp(float3(.62, .42, .16), float3(1, .86, .50), saturate(.5 + .5 * i.u.y + .25 * i.u.x)); gold *= 1 - .45 * smoothstep(.975, 1, r) - .4 * (1 - smoothstep(.93, .945, r)); 
                #ifndef UNITY_COLORSPACE_GAMMA
                gold = GammaToLinearSpace(gold);
                #endif
                c = lerp(c, gold, rim);
                return float4(c, (1 - smoothstep(1 - w * 1.5, 1, r)) * _Turn.z);
            }
            ENDHLSL
        }
    }
}
