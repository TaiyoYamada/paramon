Shader "PARAMON/SkyTraffic"
{
    SubShader
    {
        Tags { "Queue"="Geometry+50" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _WindTime;
            float4 _Mist;
            struct Output
            {
                float4 clip:SV_POSITION;
                half4 color:COLOR;
                half3 normal:TEXCOORD0;
                half3 sight:TEXCOORD1;
                half2 air:TEXCOORD2;
            };
            Output vert(appdata_full v)
            {
                Output o;
                float3 world = mul(unity_ObjectToWorld,v.vertex).xyz;
                float time = _WindTime * .57 + v.texcoord.x;
                world.y += v.texcoord.y * sin(time);
                o.clip = UnityWorldToClipPos(world);
                float3 sight = _WorldSpaceCameraPos - world;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.sight = normalize(sight);
                o.color = v.color;
                o.air = half2(saturate(_Mist.a + (length(sight) - 34) * .0065),sin(time * 3));
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half3 normal = normalize(i.normal);
                half3 sight = i.sight;
                normal *= dot(normal,sight) < 0 ? -1 : 1;
                half3 sun = normalize(half3(-.4,.86,-.42));
                half sunny = saturate(dot(normal,sun));
                half3 base = i.color.rgb * (half3(.54,.62,.73) + sunny * half3(.62,.49,.32));
                half glint = pow(saturate(dot(normal,normalize(sight + sun))), 20);
                half3 surface = lerp(base + glint * .32,i.color.rgb * (1.24 + .16 * i.air.y),i.color.a);
                half grazing = 1 - saturate(dot(normal,sight));
                surface += half3(.13,.21,.27) * grazing * grazing;
                return half4(lerp(surface,_Mist.rgb,i.air.x),1);
            }
            ENDCG
        }
    }
}
