Shader "PARAMON/Horizon"
{
    Properties
    {
        _MainTex ("Panorama", 2D) = "white" {}
        _Flow ("Light fall", 2D) = "black" {}
        _Noise ("Flow texture", 2D) = "gray" {}
        _Portrait ("Portrait atmosphere", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "LaunchBay.cginc"
            #include "Vista.cginc"
            float _Indoor;
            sampler2D _MainTex;
            sampler2D _Flow, _Noise;
            float _WindTime, _Habitat;
            float _Portrait;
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
                {
                    float2 bayUV = LaunchBayUV(ray);
                    half3 bay = tex2D(_MainTex,bayUV).rgb;
                    float2 source = bayUV - float2(.612,.638);
                    source.x *= 1.78;
                    half halo = saturate(1. - dot(source,source) * 8.5);
                    float column = source.x - .46 * source.y;
                    half shaft = tex2D(_Noise,float2(column * .36 + _WindTime * .004, .25)).r;
                    half sunlight = halo * halo * (.35 + .65 * smoothstep(.25,.66,shaft));
                    bay += half3(.135,.069,.029) * sunlight;
                    return half4(bay,1);
                }
                // 焼き込みの基準は地上2.1 m。遠景の手前を半径140 mに置き、カメラの移動に合わせる。
                float3 eye = _WorldSpaceCameraPos - float3(0,2.1,0);
                float along = dot(eye,ray);
                float radius = 140.;
                float3 view = normalize(eye + ray * (sqrt(along * along + radius * radius - dot(eye,eye)) - along));
                float2 uv = VistaUV(view);
                // 経度の境界で1周分の差が出ると最小のミップに飛び、縦線になる。
                float2 dx = ddx(uv), dy = ddy(uv);
                dx.x -= round(dx.x);
                dy.x -= round(dy.x);
                float footprint = exp2(.28 + 1.62 * _Portrait);
                float3 panorama = tex2Dgrad(_MainTex,uv,dx * footprint,dy * footprint).rgb;
                UNITY_BRANCH if (_Habitat > 1.5)
                {
                    float3 water = tex2Dgrad(_Flow,uv,dx * footprint,dy * footprint).rgb;
                    // 水の見えている割合で割り、霧や岩の輪郭でも落下時間を保つ。
                    float2 stream = water.gb / max(water.r,.1);
                    // RiverFlow は落下時間6秒を1として保存する。
                    float departure = _WindTime - 6. * stream.x;
                    float2 samplePoint = float2(uv.x * 38. + .13 * stream.y, departure * .36);
                    float2 bands = tex2Dlod(_Noise,float4(samplePoint,0,1)).rg;
                    float strength = smoothstep(.28,.96,water.r) * (1. - .75 * _Portrait);
                    float ripple = (smoothstep(.28,.72,bands.r) - .5) * .28 + (bands.g - .5) * .11;
                    panorama *= 1. + float3(.6,.9,1.) * ripple * strength;
                }
                if (_Habitat < .5)
                {
                    // 逆光の雲の色を残しつつ、空と建物の影は青く分ける。
                    float luma = dot(panorama, float3(.2126, .7152, .0722));
                    panorama = lerp(luma.xxx, panorama, 1.23);
                    panorama = (panorama - .36) * 1.13 + float3(.34,.385,.42);
                    panorama += float3(.21,.10,.02) * smoothstep(.52,.85,luma);
                }
                // 薄い大気を地平線の近くに集める。軌道上では星雲を紫、滝の水煙は青緑に寄せる。
                half horizon = saturate(1 - abs(view.y + .035) * 5.);
                half3 haze = _Habitat < .5 ? half3(.99,.82,.52) :
                    (_Habitat < 1.5 ? half3(.40,.22,.73) : half3(.13,.68,.67));
                half clouds = tex2Dgrad(_Noise, float2(uv.x * 12. - _WindTime*.006,uv.y * .95),
                                        dx * float2(12,.95),dy * float2(12,.95)).r;
                half density = (.045 + .19 * smoothstep(.26,.68,clouds)) * horizon * horizon;
                panorama = lerp(panorama,haze,density);
                float light = pow(saturate(dot(ray,normalize(float3(.36,.20,.91)))),8);
                float3 portraitAir = _Habitat < .5 ? float3(.83,.78,.61) :
                    (_Habitat < 1.5 ? float3(.26,.22,.43) : float3(.24,.50,.55));
                panorama = lerp(panorama, portraitAir, _Portrait * (.025 + light * .04));
                return fixed4(panorama,1);
            }
            ENDCG
        }
    }
}
