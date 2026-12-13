Shader "PARAMON/Wild"
{
    Properties {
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
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _WindTime;
            float _Terrain;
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
                    // 手前の縁が機体を隠さないよう、従来のクリップ範囲を保つ。
                    float farSide = dot(world.xz, world.xz - _WorldSpaceCameraPos.xz);
                    o.clip.z = lerp(o.clip.z, -2. * abs(o.clip.w), step(farSide, 90.));
                    float along = abs(positionOS.z) > abs(positionOS.x)
                        ? positionOS.x * sign(positionOS.z) : -positionOS.z * sign(positionOS.x);
                    float wave = .5 + .5 * cos(along * .64 - _WindTime * 1.65);
                    float3 steel = v.color.rgb * (.55 + _Color.rgb * .78);
                    float3 lamp = lerp(_Marker.rgb, 1, .18) * v.color.rgb * (.78 + .16 * wave * wave);
                    o.color = fixed4(lerp(steel, lamp, v.color.a), 1);
                    return o;
                }
                // 左右から出た紙が、重力と速度に比例する空気抵抗で減速する。
                float id = positionOS.z;
                float side = frac(id * .5) * 4 - 1;
                float3 seed = frac(id * float3(.618034,.31917,.17249) + float3(.19,.03,.11));
                float time = max(0., _WindTime - .055 - seed.z * .22);
                float drag = lerp(4.4, 6.6, seed.y);
                float terminal = 9.81 / drag;
                float rise = 2.78 + 2.15 * seed.x;
                float y = .10 + rise * (1. - exp(-drag * time)) - terminal * time;
                float drift = .18 * sin(id + time * 4.5) * saturate(time);
                float x = side * (1.20 + (seed.z * 2.11 - 1.60) * (1. - exp(-3.6 * time))) + drift;
                float z = .41 + seed.y * 1.19 + .14 * cos(id + time * 5.);
                float3 center = float3(x, y, z);

                // 幅を保ってねじり、曲面の向きで箔の照り返しが移るようにする。
                float phase = time * (5. + seed.x * 6.) + id * 2.40;
                float turn = time * (3.4 + seed.z * 2.) + id;
                float bend = .35 * sin(phase) * positionOS.y;
                float3 axis = float3(cos(turn), sin(turn), 0);
                float3 tangent = float3(-axis.y, axis.x, 0);
                float twist = phase + positionOS.y * (.36 + seed.x);
                float3 across = float3(tangent.xy * cos(twist), sin(twist));
                float halfLength = .028 + seed.y * seed.y * .088;
                float3 offsetOS = axis * positionOS.y * halfLength;
                offsetOS += tangent * bend * positionOS.y * halfLength;
                offsetOS += across * positionOS.x * (.012 + seed.z * .014);
                center += offsetOS * smoothstep(0., .1, time) * smoothstep(0., .16, y);
                o.clip = UnityObjectToClipPos(float4(center,1));
                float3 normal = normalize(cross(axis + 2. * tangent * bend, across));
                float3 view = normalize(ObjSpaceViewDir(float4(center, 1)));
                float3 halfAngle = normalize(view + float3(-.42, .81, -.40));
                float sheen = pow(saturate(abs(dot(normal, halfAngle))), 14.);
                o.color = fixed4(lerp(v.color.rgb * (.64 + .43 * abs(normal.z)), 1., sheen * .86), 1);
                return o;
            }
            fixed4 frag(Output i):SV_Target { return i.color; }
            ENDCG
        }
    }
}
