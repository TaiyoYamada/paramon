Shader "PARAMON/Pulse"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Output
            {
                float4 clip : SV_POSITION;
                half4 tint : COLOR;
                half2 profile : TEXCOORD0;
            };

            Output vert(appdata_full input)
            {
                Output output;
                output.clip = UnityObjectToClipPos(input.vertex);
                output.tint = half4(input.color.rgb * input.color.a, input.color.a);
                output.profile = input.texcoord.xy;
                return output;
            }

            half4 frag(Output input) : SV_Target
            {
                half falloff = saturate(1.0h - dot(input.profile, input.profile));
                half halo = falloff * falloff;
                half core = halo * halo;
                half emission = lerp(halo, core, 0.48h);
                // 光の裾は加算に近づけ、芯の重なりだけを抑える。
                half alpha = input.tint.a * emission;
                return half4(input.tint.rgb * emission, alpha * (0.25h + 0.66h * alpha));
            }
            ENDCG
        }
    }
}
