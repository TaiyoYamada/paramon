Shader "PARAMON/Wild"
{
    Properties {
        _Portrait ("Portrait atmosphere", Range(0,1)) = 0
        _Terrain ("Terrain", Float) = 0
        _Habitat ("Habitat", Float) = 0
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
            float _Portrait, _Terrain, _Habitat;
            struct Input { float4 vertex:POSITION; fixed4 color:COLOR; };
            struct Output { float4 clip:SV_POSITION; fixed4 color:COLOR; };
            Output vert(Input v)
            {
                Output o;
                float3 positionOS = v.vertex.xyz;
                if (_Terrain > .5)
                {
                    float3 world = mul(unity_ObjectToWorld,v.vertex).xyz;
                    float proximity = smoothstep(.40,1.70,distance(world.xz,_WorldSpaceCameraPos.xz));
                    float gust = sin(_WindTime*1.38 + world.x*.78 + world.z*.62);
                    float flutter = sin(_WindTime*2.20 + world.x*2.1 - world.z*1.42);
                    float bend = v.color.a * v.color.a;
                    positionOS.xz += bend * float2(.026 + .037*gust,.018*flutter);
                    positionOS.y *= lerp(1,proximity,step(.001,v.color.a));
                    o.clip = UnityObjectToClipPos(float4(positionOS,1));
                    float carrier = sin(world.x*.35 + world.z*.51 + .06*_WindTime);
                    float breaks = sin(world.x*.83 - world.z*.46 + carrier);
                    float shade = smoothstep(-.73,.87,carrier*.60 + breaks*.44);
                    float canopy = 1 - saturate(abs(_Habitat-1));
                    float sun = lerp(.92,.78,canopy) + shade*lerp(.14,.26,canopy);
                    float3 color = v.color.rgb * sun;
                    float fog = smoothstep(7 - 1.5*_Portrait,22,distance(world,_WorldSpaceCameraPos));
                    float3 horizon = lerp(float3(.69,.67,.51),float3(.63,.69,.65),saturate(_Habitat-1));
                    o.color = fixed4(lerp(color,horizon,fog*(.37 + .16*_Portrait)),1);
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
