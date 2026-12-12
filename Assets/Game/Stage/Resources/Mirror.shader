Shader "Paramon/Mirror"
{
    Properties
    {
        _Color ("Surface", Color) = (1,1,1,1)
        _EmissionColor ("Emission", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "ParamonMirror"="Actor" }
        // 床を境に上下が入れ替わるので、面の表裏も反転する。
        Cull Front
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half3 _Color;
            half3 _EmissionColor;
            struct Output { float4 position:SV_POSITION; half4 tint:COLOR; };
            Output vert(appdata_base v)
            {
                Output o;
                float3 n = UnityObjectToWorldNormal(v.normal);
                float height = mul(unity_ObjectToWorld,v.vertex).y;
                half light = .28 + .38 * saturate(dot(n,float3(-.47,.76,-.45)));
                half opacity = saturate(1 - .37 * height);
                o.position = UnityObjectToClipPos(v.vertex);
                // 縮小時に輪郭が黒くならないよう、先に不透明度を掛ける。
                o.tint = half4(saturate(_Color * light + _EmissionColor) * opacity,opacity);
                return o;
            }
            half4 frag(Output i):SV_Target { return i.tint; }
            ENDCG
        }
    }
}
