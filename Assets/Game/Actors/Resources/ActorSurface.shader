Shader "Paramon/ActorSurface"
{
    Properties
    {
        _Color ("Surface", Color) = (1,1,1,1)
        _Metallic ("Metallic", Range(0,1)) = 0
        _Glossiness ("Smoothness", Range(0,1)) = .5
        _EmissionColor ("Emission", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0

        fixed4 _Color;
        half _Metallic;
        half _Glossiness;
        half4 _EmissionColor;

        struct Input
        {
            float3 worldNormal;
            float3 worldPos;
        };

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float3 normal = normalize(input.worldNormal);
            float3 view = normalize(_WorldSpaceCameraPos - input.worldPos);
            float3 reflected = reflect(-view, normal);
            float rim = pow(1 - saturate(dot(normal, view)), 3);
            float strip = smoothstep(.87, .995, dot(reflected, normalize(float3(-.35, .84, .42))));
            float cool = smoothstep(.91, .995, dot(reflected, normalize(float3(.64, .29, -.74))));
            output.Albedo = _Color.rgb;
            output.Metallic = _Metallic;
            output.Smoothness = _Glossiness;
            output.Emission = _EmissionColor.rgb
                            + _Color.rgb * (.07 + .10 * saturate(normal.y))
                            + _Glossiness * _Glossiness * (strip * float3(.32, .36, .41)
                            + cool * float3(.10, .14, .18) + rim * float3(.029, .036, .045));
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
