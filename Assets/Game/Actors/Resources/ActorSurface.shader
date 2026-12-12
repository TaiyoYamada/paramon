Shader "Paramon/ActorSurface"
{
    Properties
    {
        _Color ("Surface", Color) = (1,1,1,1)
        _Metallic ("Metallic", Range(0,1)) = 0
        _Glossiness ("Smoothness", Range(0,1)) = .5
        _EmissionColor ("Emission", Color) = (0,0,0,0)
        _Strata ("Basalt", 2D) = "gray" {}
    }
    SubShader
    {
        // ワールド座標にまとめるバッチで、衣装を回したときに織り目がずれるのを防ぐ。
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:actorVertex
        #pragma target 3.0
        #include "../../Stage/Resources/PulseLight.cginc"

        half4 _Color;
        half _Metallic;
        half _Glossiness;
        half4 _EmissionColor;
        sampler2D _Strata;

        struct Input
        {
            half4 tint : COLOR;
            float3 worldNormal;
            float3 worldPos;
            float3 localPosition;
        };

        void actorVertex(inout appdata_full vertex, out Input output)
        {
            UNITY_INITIALIZE_OUTPUT(Input, output);
            output.localPosition = vertex.vertex.xyz;
        }

        half3 PulseReflection(float3 position, half3 normal, half3 reflected,
                              half3 diffuse, half3 specular, half smoothness,
                              float4 pulse, half3 color)
        {
            UNITY_BRANCH
            if (pulse.w <= 0)
                return 0;
            half3 direction;
            half attenuation = ParamonPulseAttenuation(position, pulse, direction);
            half facing = saturate(.23 + .77 * dot(normal, direction));
            half highlight = saturate(dot(reflected, direction));
            half tight = highlight * highlight;
            tight *= tight;
            tight *= tight;
            // 磨いた金属は反射を狭くし、布の光沢は柔らかく広げる。
            highlight = lerp(tight, tight * tight, smoothness);
            return color * attenuation * (diffuse * facing + specular * highlight * sqrt(facing));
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
            half smoothness = _Glossiness * .65 + .13 * darkCoating + .16 * metal;
            output.Smoothness = saturate(smoothness);
            UNITY_BRANCH
            if (input.tint.r > .25)
            {
                half rib = step(.75, input.tint.r);
                float3 position = input.localPosition;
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
            else if (emissionPeak <= 0)
            {
                // GとBの128を基準に、頂点に焼いた塗色と光沢の差を戻す。
                const half neutral = 128.0 / 255.0;
                half2 coating = (input.tint.gb - neutral) * (255.0 / 254.0);
                half paint = 1 + coating.x;
                output.Albedo *= paint;
                bounce *= paint;
                output.Smoothness = saturate(smoothness + coating.y);
                UNITY_BRANCH
                if (input.tint.r > .05)
                {
                    // 岩にだけ三方向から投影。色違いの石にも同じ粒と割れ目を残す。
                    float3 p = input.localPosition * .73;
                    half3 weights = abs(mul((float3x3)unity_WorldToObject, normal));
                    weights *= weights;
                    weights *= weights;
                    weights /= max(.001, weights.x + weights.y + weights.z);
                    half grain = tex2D(_Strata, p.zy).r * weights.x
                               + tex2D(_Strata, p.xz).r * weights.y
                               + tex2D(_Strata, p.xy).r * weights.z;
                    half relief = clamp((grain - .365) * 2.2, -.43, .38);
                    output.Albedo *= 1 + relief;
                    output.Smoothness = saturate(output.Smoothness + .21 * relief);
                }
            }
            output.Emission = glow + (bounce + reflection) * openness;
            UNITY_BRANCH
            if (_ParamonPulseA.w + _ParamonPulseB.w > 0)
            {
                half3 diffuse = .15 + sqrt(saturate(output.Albedo))
                              * lerp(.61, .31, output.Metallic);
                half3 specular = lerp(half3(.22, .22, .22),
                                      .27 + .66 * output.Albedo, output.Metallic)
                               * lerp(.90, 1.52, output.Smoothness);
                half3 pulse = PulseReflection(input.worldPos, normal, reflected, diffuse, specular,
                                              output.Smoothness, _ParamonPulseA, _ParamonLightA.rgb)
                            + PulseReflection(input.worldPos, normal, reflected, diffuse, specular,
                                              output.Smoothness, _ParamonPulseB, _ParamonLightB.rgb);
                output.Emission += pulse * openness;
            }
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
