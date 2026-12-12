Shader "PARAMON/Shuttle"
{
    Properties
    {
        _LaunchBay ("Launch bay", 2D) = "black" {}
        _Opening ("Sky visibility", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "LaunchBay.cginc"

            sampler2D _LaunchBay, _Opening;
            float _Flight;
            struct Output
            {
                float4 clip : SV_POSITION;
                half4 color : COLOR;
                half3 normal : TEXCOORD0;
                float3 ray : TEXCOORD1;
            };
            Output vert(appdata_full v)
            {
                Output o;
                o.clip = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.ray = mul(unity_ObjectToWorld, v.vertex).xyz - _WorldSpaceCameraPos;
                o.color = v.color;
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                // 窓枠のぼけも含めて、遠景の空が見えるところだけ連絡艇を通す。
                float2 uv = LaunchBayUV(i.ray);
                half opening = tex2D(_Opening,uv).r;
                half3 bay = tex2D(_LaunchBay,uv).rgb;
                half3 normal = normalize(i.normal);
                half3 eye = -normalize(i.ray);
                half3 sun = normalize(half3(.56,.84,-.31));
                half warmth = saturate(dot(normal,sun));
                half sky = saturate(.5 + .5 * normal.y);
                half3 indirect = lerp(half3(.52,.44,.39),half3(.64,.77,.90),sky);
                half3 surface = i.color.rgb * (indirect + warmth * half3(.62,.52,.36));
                half reflection = saturate(dot(normal,normalize(eye + sun)));
                surface += pow(reflection,24) * half3(.61,.53,.39);
                half beacon = 1 - smoothstep(.02,.095,abs(frac(_Flight / 1.8) - .5));
                half light = i.color.a * lerp(1., .4 + 1.45 * beacon, step(.78,i.color.a));
                surface += light * i.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    surface = GammaToLinearSpace(surface);
                #endif
                half haze = saturate(length(i.ray) * .0075);
                return half4(lerp(bay,surface,opening*(1 - haze)),1);
            }
            ENDCG
        }
    }
}
