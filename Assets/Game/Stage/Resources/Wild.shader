Shader "PARAMON/Wild"
{
    Properties { _Portrait ("Portrait atmosphere", Range(0,1)) = 0 }
    SubShader
    {
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Portrait;
            struct Input { float4 vertex:POSITION; fixed4 color:COLOR; };
            struct Output { float4 clip:SV_POSITION; fixed4 color:COLOR; };
            Output vert(Input v)
            {
                Output o;
                float3 positionOS = v.vertex.xyz;
                float gust = sin(_Time.y*1.35+positionOS.x*.8+positionOS.z*.56);
                positionOS.x += v.color.a * (.042 + .038 * _Portrait) * gust;
                positionOS.z += v.color.a * .022 * sin(_Time.y*2.1+positionOS.x);
                o.clip = UnityObjectToClipPos(float4(positionOS,1));
                float fog = smoothstep(6 - 1.5 * _Portrait,24,distance(positionOS,_WorldSpaceCameraPos));
                float3 color = v.color.rgb * (1 + v.color.a * .16 * _Portrait);
                o.color = fixed4(lerp(color,float3(.72,.66,.54),fog*(.48 + .18 * _Portrait)),1);
                return o;
            }
            fixed4 frag(Output i):SV_Target { return i.color; }
            ENDCG
        }
    }
}
