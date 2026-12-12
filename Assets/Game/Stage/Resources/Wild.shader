Shader "PARAMON/Wild"
{
    Properties {
        _Portrait ("Portrait atmosphere", Range(0,1)) = 0
        _Terrain ("Terrain", Float) = 0
        _Marker("Lights", Color) = (1,1,1,1)
        _Color("Deck", Color) = (1,1,1,1)
    }
    SubShader
    {
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _WindTime;
            float _Portrait, _Terrain;
            float4 _Color, _Marker;
            struct Input { float4 vertex:POSITION; fixed4 color:COLOR; };
            struct Output { float4 clip:SV_POSITION; fixed4 color:COLOR; };
            Output vert(Input v)
            {
                Output o;
                float3 positionOS = v.vertex.xyz;
                if (_Terrain > .5)
                {
                    float3 world = mul(unity_ObjectToWorld,v.vertex).xyz;
                    o.clip = UnityObjectToClipPos(v.vertex);
                    // 遠くの整備灯はゆっくりと明滅する。カメラの背後に回る側は映さない。
                    float farSide = dot(world.xz,world.xz-_WorldSpaceCameraPos.xz);
                    o.clip.z = lerp(o.clip.z, -2. * abs(o.clip.w), step(farSide, 90.));
                    float pulse = .89 + .11 * cos(_WindTime*2.8 - (world.x+world.z)*.64);
                    float3 steel = v.color.rgb * (.6 + _Color.rgb * .76);
                    float3 lamp = lerp(_Marker.rgb,1,.30) * pulse;
                    o.color = fixed4(lerp(steel,lamp,v.color.a),1);
                    return o;
                }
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
