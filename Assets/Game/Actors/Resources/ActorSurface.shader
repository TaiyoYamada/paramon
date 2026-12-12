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
        // ワールド座標にまとめるバッチで、衣装を回したときに織り目がずれるのを防ぐ。
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:actorVertex
        #pragma target 3.0

        half4 _Color;
        half _Metallic;
        half _Glossiness;
        half4 _EmissionColor;

        struct Input
        {
            fixed4 tint : COLOR;
            float3 worldNormal;
            float3 worldPos;
            float3 clothPosition;
        };

        void actorVertex(inout appdata_full vertex, out Input output)
        {
            UNITY_INITIALIZE_OUTPUT(Input, output);
            output.clothPosition = vertex.vertex.xyz;
        }

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            half3 normal = normalize(input.worldNormal);
            half3 view = normalize(_WorldSpaceCameraPos - input.worldPos);
            half3 reflected = reflect(-view, normal);
            half brightness = max(_Color.r, max(_Color.g, _Color.b));
            half polished = smoothstep(.56, .84, _Glossiness);
            half darkCoating = polished * (1 - smoothstep(.18, .48, brightness));
            half metal = smoothstep(.32, .72, _Metallic);

            // 磨いた暗色面と金属に、空の広い映り込みを残す。
            half sky = smoothstep(.12, .88, reflected.y);
            half warm = smoothstep(.35, .97, dot(reflected, half3(-.35, .84, .42)));
            half grazing = 1 - saturate(dot(normal, view));
            half rim = grazing * grazing * grazing;
            half3 reflection = (.083 * darkCoating + .032 * metal)
                             * (sky * half3(.64, .78, 1) + warm * half3(1, .78, .54));
            reflection += rim * (.008 + .012 * polished) * half3(.65, .78, 1);

            // 下向きの面を落とし、地面からの暖かい光で輪郭を残す。
            half skyFacing = saturate(normal.y * .5 + .5);
            half3 bounce = _Color.rgb * lerp(half3(.035, .024, .016),
                                            half3(.075, .080, .088), skyFacing);
            half emissionPeak = max(_EmissionColor.r, max(_EmissionColor.g, _EmissionColor.b));
            half3 glow = _EmissionColor.rgb / (1 + .7 * emissionPeak);

            // 頂点のアルファには衣装ごとに求めた開放度を格納。ランプや瞳の自発光は落とさない。
            half openness = input.tint.a;
            output.Occlusion = openness;
            output.Albedo = _Color.rgb * lerp(.77, .96, skyFacing) * lerp(.22, 1, openness);
            output.Metallic = _Metallic;
            output.Smoothness = saturate(_Glossiness * .65 + .13 * darkCoating + .16 * metal);
            UNITY_BRANCH
            if (input.tint.r > .25)
            {
                half rib = step(.75, input.tint.r);
                float3 position = input.clothPosition;
                half3 localNormal = normalize(mul((float3x3)unity_WorldToObject, normal));
                half sideFacing = saturate(.5 + .75 * (abs(localNormal.x) - abs(localNormal.z)));
                // 表と側面で織り目の向きをつなぎ、細い模様は画素に収まるうちに薄める。
                float2 thread = lerp(64 * (position.xz + .55 * position.y), 78 * position.xz, rib);
                float2 detail = 1 - smoothstep(.18, .48, fwidth(thread));
                half2 ridges = (.5 - 2 * abs(frac(thread) - .5)) * detail;
                half weave = lerp(ridges.x, ridges.y, sideFacing);
                output.Albedo *= 1 + weave * lerp(.065, .10, rib);
                output.Metallic = .04;
                output.Smoothness = lerp(.34, .26, rib) + .07 * weave;

                half3 localReflection = normalize(mul((float3x3)unity_WorldToObject, reflected));
                half alongYarn = localReflection.y;
                half sheen = rim * lerp(.020, .068, alongYarn * alongYarn);
                reflection = reflection * .28 + sheen * sqrt(_Color.rgb);
            }
            output.Emission = glow + (bounce + reflection) * openness;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
