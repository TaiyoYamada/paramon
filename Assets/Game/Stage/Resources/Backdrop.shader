Shader "Paramon/Sky"
{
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

            struct v2f
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            v2f vert(appdata_base input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.direction = input.vertex.xyz;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float altitude = direction.y;
                float3 sky = lerp(float3(.39, .68, .75), float3(.06, .20, .34),
                                  smoothstep(-.27, .25, altitude));
                float sunset = exp(-abs(altitude + .18) * 8) * saturate(-direction.x + .47);
                sky = lerp(sky, float3(.96, .76, .54), sunset * .73);

                float cloudHeight = altitude + .16 + .016 * sin(direction.x * 19);
                float cloudBand = exp(-abs(cloudHeight) * 72) * (.5 + .5 * sin(direction.x * 33));
                float cirrus = exp(-abs(cloudHeight - .047) * 120) * (.5 + .5 * sin(direction.x * 64));
                sky = lerp(sky, float3(.73, .83, .83), cloudBand * .25 + cirrus * .19);

                float2 planet = float2(direction.x - .335, altitude + .055);
                float radius = length(planet);
                float disc = 1 - smoothstep(.076, .078, radius);
                float illumination = saturate(.64 + dot(planet, float2(-4, 7)));
                float band = sin(planet.y * 185 + planet.x * 25 + planet.x * planet.x * 180) * .05;
                float3 surface = lerp(float3(.46, .57, .67), float3(.91, .83, .70), illumination + band);
                float2 orbit = float2(dot(planet, float2(.94, -.34)),
                                      dot(planet, float2(.34, .94)) * 4.0);
                float orbitRadius = length(orbit);
                float rings = smoothstep(.087, .091, orbitRadius) * (1 - smoothstep(.127, .133, orbitRadius));
                rings *= .53 + .47 * sin(orbitRadius * 275) * sin(orbitRadius * 275);
                float nearSide = 1 - smoothstep(-.004, .004, orbit.y);
                sky = lerp(sky, surface, disc * .92);
                sky = lerp(sky, float3(.86, .81, .68), rings * (1 - disc * (1 - nearSide)) * .73);

                return fixed4(sky, 1);
            }
            ENDCG
        }
    }
}
