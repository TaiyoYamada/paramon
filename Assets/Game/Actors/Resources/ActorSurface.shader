Shader "Paramon/ActorSurface"
{
    Properties
    {
        _Color ("Surface", Color) = (1,1,1,1)
        _Metallic ("Metallic", Range(0,1)) = 0
        _Glossiness ("Smoothness", Range(0,1)) = .5
        _EmissionColor ("Emission", Color) = (0,0,0,0)
        [HideInInspector] _ParamonActorNoise ("Grain", 2D) = "gray" {}
        _Strata ("Basalt", 2D) = "gray" {}
        [HideInInspector] _RivalRelief ("Rival engraving", 2D) = "gray" {}
        [HideInInspector] _CourierFill ("Courier fill", Float) = 0
        [HideInInspector] _Visor ("Visor", Float) = 0
    }
    SubShader
    {
        // ワールド座標にまとめるバッチで、衣装を回したときに織り目がずれるのを防ぐ。
        Tags { "RenderType"="Opaque" "DisableBatching"="True" "ParamonMirror"="Actor" }
        CGPROGRAM
        #pragma surface surf Standard noforwardadd addshadow vertex:actorVertex finalcolor:develop
        #pragma target 3.0
        #include "../../Stage/Resources/PulseLight.cginc"
        #include "../../Stage/Resources/Vista.cginc"
        #include "RivalRelief.cginc"

        half4 _Color;
        half _Metallic;
        half _Glossiness;
        half4 _EmissionColor;
        sampler2D _Strata;
        sampler2D _ParamonActorNoise;
        half _Visor;
        half _CourierFill;
        half3 _ParamonRim;
        float _ParamonIgnition;
        float _ParamonClothTime;

        struct Input
        {
            half4 tint : COLOR;
            float3 worldNormal;
            float3 worldPos;
            float3 localPosition;
            INTERNAL_DATA
        };

        void actorVertex(inout appdata_full vertex, out Input output)
        {
            UNITY_INITIALIZE_OUTPUT(Input, output);
            // 織り目と二本線を変形前の座標に固定する。袖とパンツの元の座標はUV3にある。
            output.localPosition = vertex.texcoord2.y > 0 ? vertex.texcoord2.xyz : vertex.vertex.xyz;
            if (vertex.color.r <= .78 || vertex.color.r >= .86)
                return;

            const float freeRate = -1.66;
            float free = saturate((vertex.vertex.z + .15) * freeRate);
            if (free <= 0)
                return;

            const float waveRate = 6.9;
            const float foldFrequency = 1.63;
            const float swayFrequency = 2.3;
            float angle = free * waveRate - _ParamonClothTime * 3.7;
            float waveSin, waveCos, foldSin, foldCos, driftSin, driftCos, swaySin, swayCos;
            sincos(angle, waveSin, waveCos);
            sincos(foldFrequency * angle - free, foldSin, foldCos);
            sincos(angle + .78, driftSin, driftCos);
            sincos(swayFrequency * angle, swaySin, swayCos);
            float2 wave = float2(.058 * driftCos - .023 * swaySin, .068 * waveSin + .029 * foldSin);
            vertex.vertex.xy += free * wave;

            if (free < 1)
            {
                float2 waveDerivative = float2(
                    -.058 * driftSin * waveRate - .023 * swayCos * (swayFrequency * waveRate),
                    .068 * waveCos * waveRate + .029 * foldCos * (foldFrequency * waveRate - 1));
                float2 slope = freeRate * (wave + free * waveDerivative);
                // 接線に波の傾きを加え、法線は接線との直交を保つ向きに補正する。
                vertex.tangent.xy += slope * vertex.tangent.z;
                vertex.normal.z -= dot(vertex.normal.xy, slope);
            }
        }

        half3 PulseReflection(float3 position, half3 normal, half3 reflected,
                              half3 diffuse, half3 specular, half smoothness,
                              float4 pulse, half3 color)
        {
            half3 direction = half3(0, 0, 0);
            pulse.w = max(0, pulse.w);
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

        half2 SurfaceGrain(float2 phase)
        {
            // 繰り返しが1画素に近づいたら、明暗と法線の両方から消す。
            float2 footprint = fwidth(phase);
            half2 visible = 1 - smoothstep(.18, .52, footprint);
            return cos(6.2831853 * phase) * visible;
        }

        void develop(Input input, SurfaceOutputStandard surface, inout fixed4 color)
        {
            // 白い外装の照り返しをなだらかに圧縮し、暗い面には空の青を残す。
            half3 value = max(0, color.rgb * 1.16 - half3(.035, .030, .018));
            half3 hot = max(0, value - .68);
            color.rgb = value - hot + hot / (1 + 3.0 * hot);
        }

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float3 geometryNormal = normalize(WorldNormalVector(input, float3(0, 0, 1)));
            half3 localNormal = normalize(mul((float3x3)unity_WorldToObject, geometryNormal));
            float3 position = input.localPosition;
            half finish = input.tint.r;
            half emissionPeak = max(_EmissionColor.r, max(_EmissionColor.g, _EmissionColor.b));
            half openness = input.tint.a * input.tint.a;

            half paint = 1;
            half metallic = _Metallic;
            half smoothness = _Glossiness;
            float height = 0;
            half fabric = step(.375, finish);
            half rib = step(.75, finish);
            half metal = smoothstep(.39, .72, metallic);

            UNITY_BRANCH
            if (emissionPeak <= 0 && _Visor < .5)
            {
                // GとBの128を基準に、頂点に焼いた塗色と光沢の差を戻す。
                half2 coating = (input.tint.gb - 128.0 / 255.0) * (255.0 / 254.0);
                paint += coating.x;
                smoothness += coating.y;
                UNITY_BRANCH
                if (fabric > 0)
                {
                    half side = abs(localNormal.x) / max(.001, abs(localNormal.x) + abs(localNormal.z));
                    float across = lerp(position.x, position.z, side);
                    float2 thread = lerp(float2(88 * across + 44 * position.y,
                                              83 * position.y - 39 * across),
                                         float2(112 * across, 33 * position.y), rib);
                    half2 yarn = SurfaceGrain(thread);
                    half weave = lerp(.55 * yarn.x + .45 * yarn.x * yarn.y, yarn.x, rib);
                    paint *= 1 + .05 * weave;
                    smoothness = lerp(.36, .29, rib) + .05 * weave;
                    metallic = .02;
                    height = .00032 * weave;
                }
                else if (finish > .05 && finish < .18)
                {
                    float3 p = position * .82;
                    half3 blend = localNormal * localNormal;
                    blend *= blend;
                    blend /= blend.x + blend.y + blend.z;
                    half grain = dot(blend, half3(tex2D(_Strata, p.zy).r,
                                                 tex2D(_Strata, p.xz).r,
                                                 tex2D(_Strata, p.xy).r));
                    half relief = clamp((grain - .365) * 1.8, -.38, .35);
                    paint *= 1 + relief;
                    smoothness = lerp(.17, .38, saturate(grain * 1.8)) + coating.y;
                    height = .013 * relief;
                }
                else
                {
                    // 各軸の投影をずらして、同じ粒や傷が角をまたいで繰り返し現れるのを防ぐ。
                    half organic = step(.18, finish);
                    half scales = step(.29, finish);
                    float3 p = position * lerp(2.7, 1.6 + .65 * scales, organic);
                    p.y *= lerp(1, .26, metal);
                    half3 blend = localNormal * localNormal;
                    blend *= blend;
                    blend /= blend.x + blend.y + blend.z;
                    half4 noise = tex2D(_ParamonActorNoise, p.zy + float2(.13, .37)) * blend.x
                                + tex2D(_ParamonActorNoise, p.xz + float2(.51, .73)) * blend.y
                                + tex2D(_ParamonActorNoise, p.xy + float2(.83, .20)) * blend.z;
                    half mottling = noise.r - .5;
                    half grain = noise.b - .5;
                    half abrasion = smoothstep(.47, .71, noise.g) * smoothstep(.43, .62, noise.r);
                    half surface = lerp(.20 * mottling + .52 * grain, .35 * mottling + .32 * grain,
                                        organic);
                    paint *= 1 + .095 * surface + .055 * abrasion;
                    smoothness += .10 * grain - lerp(.15, .24, metal) * abrasion;
                    half cell = noise.a - .53;
                    paint *= 1 + organic * (.07 * mottling + .03 * grain + .025 * cell);
                    metallic *= 1 - .67 * organic;
                    smoothness += organic * (.12 * cell - .088 - .048 * scales);
                    height = lerp(.00022, .00013, organic) * surface;
                    height += organic * .00009 * cell;
                    // ロボットの焼付け塗装に微細な粒と擦り傷を重ねる。
                    UNITY_BRANCH
                    if (_CourierFill > .01)
                    {
                        half wear = smoothstep(.54, .76, noise.g + .23 * noise.r);
                        half ceramic = .45 * grain + .4 * mottling + .15 * cell;
                        half brushed = SurfaceGrain(float2(8 * position.x + 5 * position.z,
                                                          108 * position.y)).x;
                        paint *= 1 + .17 * ceramic + .065 * brushed + .11 * wear;
                        smoothness += .08 * ceramic + .07 * brushed - .21 * wear;
                        height += .00072 * ceramic + .00018 * brushed;
                    }

                }
                RivalRelief(position, localNormal, finish, paint, smoothness, height);
            }

            // 位置と高さの画素差分から面に沿った勾配を出す。UVの継ぎ目に依存しない。
            float3 dx = ddx(input.worldPos);
            float3 dy = ddy(input.worldPos);
            float3 acrossX = cross(dy, geometryNormal);
            float3 acrossY = cross(geometryNormal, dx);
            float area = dot(dx, acrossX);
            float3 gradient = (ddx(height) * acrossX + ddy(height) * acrossY)
                            * sign(area) / max(1e-9, abs(area));
            gradient /= max(1, 4 * length(gradient));
            half3 normal = normalize(geometryNormal - gradient);
            half3 tangent = WorldNormalVector(input, float3(1, 0, 0));
            half3 bitangent = WorldNormalVector(input, float3(0, 1, 0));
            output.Normal = normalize(half3(dot(normal, tangent), dot(normal, bitangent),
                                            dot(normal, geometryNormal)));

            half3 view = normalize(_WorldSpaceCameraPos - input.worldPos);
            half3 reflected = reflect(-view, normal);
            half grazing = 1 - saturate(dot(normal, view));
            half fresnel = grazing * grazing;
            fresnel *= fresnel * grazing;

            half skyFacing = saturate(normal.y * .5 + .5);
            half3 bounce = _Color.rgb * paint * lerp(half3(.075, .045, .030),
                                                    half3(.060, .077, .096), skyFacing);
            half3 fill = _ParamonRim;
            half3 light = normalize(half3(.67, .49, .56));
            half edge = saturate(dot(normal, light));
            half rim = edge * edge * (.22 + .9 * grazing);
            half3 reflection = fill * (rim * (.35 + .65 * _Color.rgb)
                                     + (.035 + .24 * smoothness) * fresnel);
            // 格納庫の天窓と側面灯。粗い塗装では映り込みの幅を広げる。
            half rough = 1 - smoothness;
            half sheen = smoothstep(.28, .84, smoothness);
            half strip = abs(reflected.y + .22 * reflected.x - .45);
            half window = (1 - smoothstep(.05, .106 + .61 * rough, strip))
                        * smoothstep(-.12, .60, -reflected.x) * saturate(-1.8 * reflected.z);
            half softbox = smoothstep(.86 - .43 * rough, .97, dot(reflected, light));
            reflection += sheen * (window * half3(.35, .33, .30)
                        + softbox * fill * (.47 + .42 * metal));
            UNITY_BRANCH
            if (fabric > 0)
            {
                half yarn = dot(reflected, UnityObjectToWorldDir(float3(0, 1, 0)));
                reflection = fill * (.34 * rim + (.035 + .16 * yarn * yarn) * grazing * grazing)
                           * sqrt(_Color.rgb);
            }
            UNITY_BRANCH
            if (_Visor > .5)
            {
                half sky = smoothstep(-.12, .87, reflected.y);
                reflection = half3(.009, .023, .055) + sky * half3(.035, .082, .14)
                           + fill * (.24 * fresnel + .42 * softbox)
                           + window * half3(.29, .34, .41);
                // レンズの内側で琥珀色の光がごく薄く散る。
                float x = abs(position.x) - .134;
                float2 sensor = float2(x * 8.6, (position.y - .19 - .28 * x) * 16);
                reflection += half3(.24, .083, .018) * exp2(-2.1 * dot(sensor, sensor))
                            * (1 - _ParamonIgnition);
                metallic = .12;
                smoothness = .89;
            }
            // 右奥の発着口からの逆光は、縁と金属の磨いた面にだけ強く残す。
            if (_ParamonOutdoor < .5)
            {
                half3 dawn = normalize(half3(.38, .18, .92));
                half sun = saturate(dot(reflected, dawn));
                half edgeLight = smoothstep(.05, .7, dot(normal, dawn)) * grazing;
                reflection += half3(1, .55, .24) * (.39 * edgeLight
                            + .61 * sheen * smoothstep(.79, .995, sun));
            }
            // 戦闘中は床と同じ会場の映り込みに替える。滑らかな面ほど細部を残す。
            UNITY_BRANCH
            if (_ParamonOutdoor > .5 && emissionPeak <= 0 && fabric < .5)
            {
                half3 scene = VistaReflection(reflected, 1.4 + 6.0 * (1.0 - smoothness));
                half amount = (.095 + metal * .25 + _Visor * .12) * smoothness + .26 * fresnel;
                reflection += scene * amount * smoothstep(-.55, .18, reflected.y);
                // 逆側の照明で暗い関節と外装の重なりを分ける。
                half3 rail = normalize(half3(-.81, .18, .56));
                half glint = smoothstep(.72, .995, dot(reflected, rail));
                half litEdge = saturate(dot(normal, rail)) * grazing;
                reflection += half3(1, .65, .39) * (.31 * glint * sheen + .24 * litEdge);
                reflection += half3(.047, .074, .101) * skyFacing * (.36 + metal);
            }
            // 肌の細かな凹凸ではなく、元の輪郭に沿って左上から空の光を回す。
            // 布は広く、磨いた金属は細く。奥まった継ぎ目は開放度で暗いまま残す。
            half profile = 1 - saturate(dot(geometryNormal, view));
            half shoulder = saturate(dot(geometryNormal, half3(-.79, .56, -.25)));
            half halo = profile * profile;
            half softEdge = lerp(halo, profile, .42 * fabric);
            half narrowEdge = halo * halo;
            half wrap = lerp(softEdge, narrowEdge, metal);
            half coolFill = wrap * (.18 + .82 * shoulder) * (.13 + .12 * metal);
            reflection += half3(.50, .78, 1) * coolFill * openness;
            output.Occlusion = openness;
            output.Albedo = _Color.rgb * paint * lerp(.81, 1, skyFacing) * lerp(.37, 1, openness);
            if (finish > .78 && finish < .86)
            {
                output.Albedo *= half3(1, .60, .55);
                half band = abs(-position.z + position.y * .19 - .837);
                half trim = 1 - smoothstep(.003, .008, abs(band - .014));
                output.Albedo = lerp(output.Albedo, half3(.96,.76,.54), trim);
            }
            output.Metallic = metallic;
            output.Smoothness = saturate(smoothness);
            half3 glow = _EmissionColor.rgb * 1.46 / (1 + .5 * emissionPeak);
            if (emissionPeak > 0)
            {
                output.Albedo *= .41;
                glow += _EmissionColor.rgb * .45 * saturate(dot(view, normal));
                if (finish > .02 && finish < .04)
                {
                    // センサーの発光面。遠くでは格子がちらつく前に平均色に戻す。
                    half2 grid = SurfaceGrain(position.xy * 136);
                    half core = saturate(1. - length(position.xy * float2(9, 19)));
                    half power = .88 + .34 * core + .11 * (grid.x + grid.y);
                    glow = lerp(half3(1.0, .40, .015), half3(1.3, .89, .34), core) * power;
                    output.Albedo *= .12;
                    output.Smoothness = .53;
                }
            }
            UNITY_BRANCH
            if (_ParamonIgnition > 0)
            {
                // 起動音のロックが鳴る頃に左右のセンサーが中心から開く。
                half age = .8 * (1. - _ParamonIgnition);
                half ignite = smoothstep(.21, .38, age);
                glow *= .04 + .96 * ignite;
                if (emissionPeak > 0)
                    output.Albedo *= .06 + .94 * ignite;
                half scan = 1. - smoothstep(.008, .062, abs(abs(position.x) - .74 * (age - .32)));
                reflection += _Visor * scan * ignite * half3(.51, .25, .047);
            }
            output.Emission = glow + (bounce + reflection) * openness + _Color.rgb * _CourierFill;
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
