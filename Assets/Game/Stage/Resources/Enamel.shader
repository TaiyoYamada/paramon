Shader "PARAMON/Ground"
{
    Properties {
        _Color("Loam", Color) = (1,1,1,1)
        _Grass("Grass", Color) = (1,1,1,1)
        _Noise("Detail", 2D) = "white" {}
        _Portrait("Portrait atmosphere", Range(0,1)) = 0
    }
    SubShader
    {
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            sampler2D _Noise;
            float4 _Color, _Grass;
            float4 _Left, _Right;
            float4 _FootA, _FootB, _FootC, _FootD;
            float _Portrait;
            struct Output { float4 pos:SV_POSITION; float3 world:TEXCOORD0; SHADOW_COORDS(1) };
            Output vert(appdata_base v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                TRANSFER_SHADOW(o)
                return o;
            }
            float shadow(float2 d)
            {
                float2 longAxis = float2(dot(d,float2(.899,-.438)),dot(d,float2(.438,.899)));
                float2 cast = (longAxis - float2(0,.94)) * float2(2.45,.94);
                return .51 * exp(-dot(d,d)*4) + .43 * exp(-dot(cast,cast)*.89);
            }
            float contact(float2 p, float4 foot)
            {
                float2 d = p - foot.xy;
                float shade = saturate(1 - dot(d,d)*13.5);
                return shade * shade * foot.z;
            }
            fixed4 frag(Output i):SV_Target
            {
                float2 p = i.world.xz;
                float detail = tex2D(_Noise,p*.16).r;
                float grit = tex2D(_Noise,p*.9).r;
                float patch = tex2D(_Noise,p*.025).r;
                float trail = abs(p.y + sin(p.x*.73)*.6 + (patch-.5)*4);
                float growth = smoothstep(.31,.61,patch*.6+detail*.35+grit*.16+trail*.077-.16);
                float3 ground = lerp(_Color.rgb,_Grass.rgb,growth);
                ground *= .46 + detail*.52 + grit*.17 + patch*.37;
                float occlusion = max(shadow(p-_Left.xy), shadow(p-_Right.xy));
                float shoes = max(max(contact(p,_FootA),contact(p,_FootB)),max(contact(p,_FootC),contact(p,_FootD)));
                ground *= 1 - float3(1.,.94,.83) * occlusion;
                ground *= 1 - shoes * .84;
                ground *= lerp(.59,1.,SHADOW_ATTENUATION(i));
                float haze = smoothstep(7 - 1.5 * _Portrait,22,distance(_WorldSpaceCameraPos,i.world));
                float sun = smoothstep(.1,.72,patch + .085 * sin(p.x*.75 + p.y*.42));
                ground *= lerp(1,float3(1.15,1.08,.87),sun * _Portrait);
                return fixed4(lerp(ground,float3(.71,.68,.55),(.45 + .15 * _Portrait)*haze),1);
            }
            ENDCG
        }
    }
}
