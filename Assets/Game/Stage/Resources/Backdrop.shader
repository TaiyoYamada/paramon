Shader "PARAMON/Horizon"
{
    Properties
    {
        _MainTex ("Valley", 2D) = "white" {}
        _Portrait ("Portrait atmosphere", Range(0,1)) = 0
        _HorizonCenter ("Horizon center", Range(0,1)) = .5
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "LaunchBay.cginc"
            float _Indoor;
            sampler2D _MainTex;
            float _Portrait;
            float _HorizonCenter;
            struct Output { float4 clip:SV_POSITION; float3 direction:TEXCOORD0; };
            Output vert(appdata_base v)
            {
                Output o;
                o.clip = UnityObjectToClipPos(v.vertex);
                o.direction = v.vertex.xyz;
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                float3 ray = normalize(i.direction);
                if (_Indoor > .5)
                    return tex2D(_MainTex,LaunchBayUV(ray));
                float lateral = ray.x * 2.7;
                float horizontal = .57 * lateral / (1 + abs(lateral));
                float center = lerp(.52, _HorizonCenter, smoothstep(-.35,.75,ray.z));
                float u = clamp(center + horizontal,.008,.992);
                float v = clamp(.405 + asin(ray.y) * 1.29,.003,.997);
                float2 uv = float2(u,v);
                float3 valley = tex2Dbias(_MainTex,float4(uv,0,1.55 * _Portrait)).rgb;
                float light = pow(saturate(dot(ray,normalize(float3(.36,.20,.91)))),8);
                valley = lerp(valley, float3(.83,.78,.61), _Portrait * (.025 + light * .04));
                return fixed4(valley,1);
            }
            ENDCG
        }
    }
}
