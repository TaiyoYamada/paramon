Shader "PARAMON/Horizon"
{
    Properties { _MainTex ("Valley", 2D) = "white" {} }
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
            sampler2D _MainTex;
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
                float longitude = atan2(ray.x,ray.z) / UNITY_PI;
                float u = abs(frac(longitude + .25) * 2 - 1);
                float v = clamp(.405 + asin(ray.y) * 1.29,.003,.997);
                return tex2D(_MainTex,float2(u,v));
            }
            ENDCG
        }
    }
}
