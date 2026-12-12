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
                falloff *= falloff;
                // 弱い外光で背景を透かし、芯だけが色を持つ。
                half alpha = input.tint.a * falloff;
                return half4(input.tint.rgb * falloff, alpha * (0.37h + 0.57h * alpha));
            }
            ENDCG
        }
    }
}
