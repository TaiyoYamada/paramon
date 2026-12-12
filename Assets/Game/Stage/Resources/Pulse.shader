Shader "PARAMON/Pulse"
{
    Properties { _Color ("Light",Color) = (1,.5,.1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            struct Output { float4 clip:SV_POSITION; float3 normal:TEXCOORD0; float3 sight:TEXCOORD1; };
            Output vert(appdata_base v)
            {
                Output o;
                o.clip=UnityObjectToClipPos(v.vertex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.sight=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,v.vertex).xyz;
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                float facing=saturate(dot(normalize(i.normal),normalize(i.sight)));
                return float4(_Color.rgb+pow(facing,12)*.84, _Color.a*(.2+facing*.8));
            }
            ENDCG
        }
    }
}
