Shader "Paramon/Sky" {
Properties {}
SubShader {
Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
Cull Off ZWrite Off
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct v2f { float4 p:SV_POSITION; float3 d:TEXCOORD0; };
v2f vert(appdata_base v){v2f o;o.p=UnityObjectToClipPos(v.vertex);o.d=v.vertex.xyz;return o;}
fixed4 frag(v2f i):SV_Target {
float3 d=normalize(i.d);
float h=saturate(d.y*1.9+.12);
float3 sky=lerp(float3(.48,.89,.98),float3(.025,.20,.60),smoothstep(0,1,h));
return fixed4(sky,1);
}
ENDCG
}
}
}
