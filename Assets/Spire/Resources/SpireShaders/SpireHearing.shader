// Sounds that are seen (Hearing.cs): soft rings in the air, a rough or clear shape, a wisp towards where somebody means to go, and (on a creature's own body, _Body 1) the body itself in one pale colour.
// Drawn through everything. The brighter of the two is kept, not both added: in daylight next to nothing shows, and rings that lie over one another never pile up into glare. By Milo.
// q.xy: the place on the square, -1 to 1. q.z the kind: 0 ring, 1 person, 2 beast, 3 low and wide, 4 bird, 5 cap, 6 chest, 7 wisp. q.w: how old the ring is, 0 to 1. k.x: how blurred. k.y: a lot
Shader "Spire/Hearing"
{
    Properties { _Color ("Colour of a body", Color) = (.52, .78, .95, 1) _Show ("How much of a body shows", Float) = 0 [HideInInspector] _Body ("On a body", Float) = 0 }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20" }
        Pass
        {
            Name "Hearing"
            Tags { "LightMode"="UniversalForward" }
            BlendOp Max, Add
            Blend One One, Zero One
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color; float _Show, _Body;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float4 q : TEXCOORD0; float4 k : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float4 c : COLOR; float4 q : TEXCOORD0; float2 k : TEXCOORD1; float3 n : TEXCOORD2; float3 w : TEXCOORD3; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.pos = TransformWorldToHClip(o.w); o.n = _Body > .5 ? TransformObjectToWorldNormal(i.n) : float3(0, 1, 0); o.c = i.c; o.q = i.q; o.k = i.k.xy; return o; }
            float3 ToScreen(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            }
            // how far from a limb between two places, r thick
            float Limb(float2 p, float2 a, float2 b, float r) { float2 d = b - a, e = p - a; return length(e - d * saturate(dot(e, d) / max(dot(d, d), .0001))) - r; }
            float Shape(float2 p, int k)
            {
                float d;
                if (k == 1) { d = length(p - float2(0, .72)) - .17; d = min(d, Limb(p, float2(0, .36), float2(0, 0), .20)); float2 m = float2(abs(p.x), p.y); d = min(d, Limb(m, float2(.10, -.05), float2(.16, -.90), .085)); return min(d, Limb(m, float2(.24, .40), float2(.33, -.08), .06)); }
                if (k == 2) { d = Limb(p, float2(-.52, .12), float2(.34, .16), .21); d = min(d, Limb(p, float2(.36, .22), float2(.60, .50), .13)); d = min(d, Limb(p, float2(.62, .54), float2(.86, .45), .09)); d = min(d, Limb(p, float2(.58, .60), float2(.56, .76), .035)); d = min(d, Limb(p, float2(-.58, 0), float2(-.62, -.90), .065)); d = min(d, Limb(p, float2(-.42, 0), float2(-.36, -.90), .06)); d = min(d, Limb(p, float2(.28, 0), float2(.26, -.90), .06)); d = min(d, Limb(p, float2(.42, .05), float2(.48, -.90), .06)); return min(d, Limb(p, float2(-.70, .16), float2(-.92, -.20), .05)); }
                if (k == 3) { d = (length(p * float2(1, 1.7) - float2(0, -.35)) - .52) * .6; float2 m = float2(abs(p.x), p.y); d = min(d, Limb(m, float2(.46, -.12), float2(.70, .20), .12)); d = min(d, Limb(m, float2(.40, -.30), float2(.80, -.85), .05)); return min(d, Limb(m, float2(.25, -.40), float2(.45, -.90), .05)); }
                if (k == 4) { d = (length(p * float2(1, 1.35) - float2(-.08, -.10)) - .46) * .75; d = min(d, Limb(p, float2(.28, .10), float2(.40, .50), .12)); d = min(d, Limb(p, float2(.46, .52), float2(.62, .46), .04)); d = min(d, Limb(p, float2(-.45, 0), float2(-.85, .12), .09)); return min(d, Limb(p, float2(0, -.40), float2(.02, -.92), .04)); }
                if (k == 5) { d = Limb(p, float2(0, .10), float2(0, -.70), .20); return min(d, max((length(p * float2(1, 1.3) - float2(0, .30)) - .66) * .8, .10 - p.y)); }
                float2 b = abs(p - float2(0, -.35)) - float2(.70, .50); return length(max(b, 0)) + min(max(b.x, b.y), 0) - .06;
            }
            half4 frag(V i) : SV_Target
            {
                if (_Body > .5) { float f = 1 - saturate(abs(dot(normalize(i.n), normalize(GetCameraPositionWS() - i.w)))); return half4(ToScreen(saturate(_Color.rgb * _Show * (.16 + .84 * f * f))), 0); }
                int k = (int)(i.q.z + .5); float2 q = i.q.xy; float a = 0, blur = max(i.k.x, .02);
                if (k == 0)
                {
                    // one wave that runs outwards and thins, and a fainter one after it
                    float t = i.q.w, r = length(q), g = atan2(q.y, q.x), e = 1 - (1 - t) * (1 - t), R = lerp(.10, .74, e) + .012 * sin(g * 3 + i.k.y), x = (r - R) / blur, z = (r - R * .55) / (blur * .8); a = (exp(-x * x * 4) + .35 * exp(-z * z * 4) * t) * smoothstep(0, .12, t) * pow(saturate(1 - t), 1.3) * smoothstep(1, .82, r);
                }
                else if (k == 7) { float x = q.x * .5 + .5; float y = abs(q.y) / max(1 - x * .85, .05); a = saturate(1 - y); a *= a * smoothstep(0, .35, x) * smoothstep(1, .6, x); }
                else { float d = Shape(q, k); float body = 1 - smoothstep(-blur * .6, blur * .6, d), rim = exp(-abs(d) / (.03 + blur * .5)); float2 e = smoothstep(1, .86, abs(q)); a = (body * .55 + rim * .45) * e.x * e.y; }
                return half4(ToScreen(saturate(i.c.rgb * (a * i.c.a))), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
