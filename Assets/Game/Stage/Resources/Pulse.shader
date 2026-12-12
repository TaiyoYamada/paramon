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
            };

            Output vert(appdata_full input)
            {
                Output output;
                output.clip = UnityObjectToClipPos(input.vertex);
                output.tint = half4(input.color.rgb * input.color.a, input.color.a);
                return output;
            }

            half4 frag(Output input) : SV_Target
            {
                return input.tint;
            }
            ENDCG
        }
    }
}
