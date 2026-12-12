Shader "PARAMON/Wild"
{
    SubShader
    {
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; fixed4 color:COLOR; };
            struct Output { float4 clip:SV_POSITION; fixed4 color:COLOR; };
            Output vert(Input v)
            {
                Output o;
                float3 positionOS = v.vertex.xyz;
                positionOS.x += v.color.a * .07 * sin(_Time.y*2.4+positionOS.x*.8+positionOS.z);
                o.clip = UnityObjectToClipPos(float4(positionOS,1));
                float fog = smoothstep(6,24,distance(positionOS,_WorldSpaceCameraPos));
                o.color = fixed4(lerp(v.color.rgb,float3(.72,.66,.54),fog*.48),1);
                return o;
            }
            fixed4 frag(Output i):SV_Target { return i.color; }
            ENDCG
        }
    }
}
