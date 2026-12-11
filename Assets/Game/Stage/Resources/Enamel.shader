Shader "Paramon/Enamel"
{
    Properties
    {
        _Color ("Shell", Color) = (1,1,1,1)
        _Deck ("Landing deck", Float) = 0
    }
    SubShader
    {
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            fixed4 _Color;
            float _Deck;

            v2f vert(appdata_base input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float3 normal = normalize(input.normal);
                float3 view = normalize(_WorldSpaceCameraPos - input.world);
                float3 key = normalize(float3(-.62, .81, -.55));
                float3 bounce = normalize(float3(.6, .4, .8));
                float diffuse = smoothstep(-.38, .86, dot(normal, key));
                float3 shade = lerp(float3(.49, .57, .69), float3(1.11, 1.09, 1.05), diffuse);
                float specular = pow(saturate(dot(normal, normalize(key + view))), 48);
                float fill = pow(saturate(dot(normal, normalize(bounce + view))), 18);
                float rim = pow(1 - saturate(dot(normal, view)), 4);

                float3 tint = _Color.rgb;
                if (_Deck > .5)
                {
                    float2 panel = input.world.xz;
                    float2 joint = abs(frac(panel * float2(.54, .69)) - .5);
                    float seams = smoothstep(.47, .496, max(joint.x, joint.y));
                    float radius = length(panel);
                    float inlay = 1 - smoothstep(.019, .039, abs(radius - 3.94));
                    float sideLane = 1 - smoothstep(.018, .047, abs(abs(panel.x) - 1.38));
                    float dashes = step(.58, frac(panel.y * .95));
                    float centerMark = (1 - smoothstep(.016, .04, abs(panel.x)))
                                     * step(.71, frac(panel.y * .9));
                    tint = lerp(tint, float3(.40, .56, .64), seams * .30);
                    tint = lerp(tint, float3(.96, .98, .96), inlay * .91 + sideLane * dashes * .65);
                    tint = lerp(tint, float3(.98, .70, .28), centerMark * .75);
                    specular *= .1;
                    fill *= .1;
                }

                float3 color = tint * shade + specular * .20
                               + fill * float3(.09, .16, .21) + rim * float3(.045, .09, .12);
                float haze = smoothstep(17, 55, length(_WorldSpaceCameraPos - input.world));
                return fixed4(lerp(color, float3(.55, .68, .72), haze * .83), 1);
            }
            ENDCG
        }
    }
}
