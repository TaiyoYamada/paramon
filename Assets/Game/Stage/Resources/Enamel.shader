Shader "PARAMON/Ground"
{
    Properties {
        _Color("Loam", Color) = (1,1,1,1)
        _Grass("Grass", Color) = (1,1,1,1)
        _Base("Field", 2D) = "white" {}
        [Normal] _Detail("Relief", 2D) = "bump" {}
        _Noise("Detail", 2D) = "white" {}
        _Portrait("Portrait atmosphere", Range(0,1)) = 0
        _Habitat("Habitat", Float) = 0
    }
    SubShader
    {
        // 空の描画後、弾より先に地面の端だけを遠景に溶かす。
        Tags { "Queue"="Transparent-480" "RenderType"="Transparent" }
        ZWrite On
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "LaunchBay.cginc"
            sampler2D _LaunchBay;
            float _Indoor;
            sampler2D _Noise, _Base, _Detail;
            float4 _Color, _Grass;
            float4 _Left, _Right;
            float4 _FootA, _FootB, _FootC, _FootD, _RearLeft, _RearRight;
            float _WindTime;
            float _Portrait, _Habitat;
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
                float occlusion = max(shadow(p-_Left.xy), shadow(p-_Right.xy));
                float shoes = max(max(contact(p,_FootA),contact(p,_FootB)),max(contact(p,_FootC),contact(p,_FootD)));
                if (_Indoor > .5)
                {
                    float2 uv = LaunchBayUV(i.world - _WorldSpaceCameraPos);
                    float3 floorColor = tex2D(_LaunchBay,uv).rgb;
                    float2 doorShadow = (p - float2(-.41,-.9)) * float2(1.51,.68);
                    float cast = .26 * exp(-dot(doorShadow,doorShadow));
                    floorColor *= 1 - float3(1.,.96,.89) * min(.94, occlusion*.82 + cast);
                    return fixed4(floorColor * (1 - shoes*.89), 1);
                }
                shoes = max(shoes,max(contact(p,_RearLeft),contact(p,_RearRight)));
                float2 patches = tex2D(_Noise,p*.038 + .37).rg;
                float2 grainUV = float2(dot(p,float2(.91,.42)),dot(p,float2(-.42,.91)));
                float2 grains = tex2D(_Noise,grainUV*float2(.23,.32)).gb;
                float fibers = smoothstep(.37,.69,grains.x);
                float path = 1 - smoothstep(1.85,5.6,length(p) + (patches.r-.5)*5.0);
                float colonies = patches.r + (patches.g-.5)*.24 + (fibers-.5)*.14;
                float growth = smoothstep(.36,.62,colonies - path*.18);
                float brokenEdge = smoothstep(.43,.64,patches.g + fibers*.13 - path*.09);
                growth = max(growth,brokenEdge * lerp(.51,.20,path));
                float3 turf = _Grass.rgb * lerp(.86,1.14,fibers);
                float3 loam = _Color.rgb * (.86 + grains.y*.15 + patches.g*.13);
                // 大きな斑と細い踏み跡は会場をまたいで共有し、表面だけを各地の土に替える。
                float2 detailUV = grainUV * .275 + (patches - .5) * .053;
                half3 surface = tex2D(_Base,detailUV).rgb;
                half3 normal = UnpackNormal(tex2D(_Detail,detailUV));
                half grain = dot(surface, half3(.27,.65,.08));
                half contrast = saturate(.46 + .12 * _Habitat);
                float3 ground = lerp(loam,turf,growth);
                ground *= 1 + (grain - (.40 + .058 * _Habitat)) * (1.03 - .43 * growth);
                ground += (surface - grain) * contrast * (1 - .52 * growth);
                ground *= clamp(.73 + dot(normal,half3(-.38,-.22,.27)),.65,1.29);
                float carrier = sin(p.x*.35 + p.y*.51 + .06*_WindTime);
                float breaks = sin(p.x*.83 - p.y*.46 + carrier);
                float shade = smoothstep(-.73,.87,carrier*.60 + breaks*.44);
                float canopy = 1 - saturate(abs(_Habitat-1));
                float sun = lerp(.92,.78,canopy) + shade*lerp(.14,.26,canopy);
                ground *= sun * lerp(float3(.95,.98,1.02),float3(1.04,1.02,.95),shade);
                ground *= 1 - float3(1.,.94,.83) * occlusion;
                ground *= 1 - shoes * .84;
                ground *= lerp(.59,1.,SHADOW_ATTENUATION(i));
                float haze = smoothstep(7 - 1.5 * _Portrait,22,distance(_WorldSpaceCameraPos,i.world));
                float falls = saturate(_Habitat-1);
                float3 horizon = lerp(float3(.69,.67,.51),float3(.65,.68,.51),falls);
                float edge = 1 - smoothstep(11.8,17.3,length(p)+(patches.r-.5)*1.4);
                return fixed4(lerp(ground,horizon,(.29 + .12 * _Portrait)*haze),edge);
            }
            ENDCG
        }
    }
}
