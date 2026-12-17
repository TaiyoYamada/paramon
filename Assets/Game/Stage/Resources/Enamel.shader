Shader "PARAMON/Ground"
{
    Properties {
        _Color("Deck", Color) = (1,1,1,1)
        _Marker("Lane", Color) = (1,1,1,1)
        _Noise("Detail", 2D) = "white" {}
        _Portrait("Portrait atmosphere", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "LaunchBay.cginc"
            #include "PulseLight.cginc"
            sampler2D _LaunchBay, _Actors;
            float _Indoor;
            sampler2D _Noise;
            #include "Vista.cginc"
            float4 _Color, _Marker;
            float4 _Left, _Right;
            float4 _FootA, _FootB, _FootC, _FootD, _RearLeft, _RearRight;
            float _WindTime, _Habitat;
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
            float castShadow(float2 offset, float2 direction, float reach, float width)
            {
                float along = dot(offset, direction);
                float across = dot(offset, float2(direction.y, -direction.x));
                float penumbra = width + saturate(along / reach) * .24;
                float edge = 1 - smoothstep(penumbra * .28, penumbra, abs(across));
                return edge * smoothstep(-.38, .22, along) * (1 - smoothstep(.22, reach, along));
            }
            float2 contact(float2 p, float4 foot)
            {
                float2 d = p - foot.xy;
                float2 shade = saturate(1 - dot(d,d)*float2(20,5.4));
                return shade * shade * foot.z;
            }
            half3 GroundPulse(float3 position, half3 normal, float4 pulse, half3 color)
            {
                half3 direction = 0;
                pulse.w = max(0, pulse.w);
                half attenuation = ParamonPulseAttenuation(position, pulse, direction);
                return color * attenuation * saturate(dot(normal, direction));
            }
            half3 glint(half3 deck, float3 world, float2 roughness, float strength)
            {
                float4 screen = ComputeScreenPos(UnityWorldToClipPos(world));
                float2 uv = screen.xy / screen.w;
                float2 spread = roughness * float2(.015,.036);
                half4 actor = tex2Dlod(_Actors,float4(uv + spread,0,1.9 + roughness.y * 1.3));
                return deck + (actor.rgb - actor.a * deck) * strength;
            }
            half3 turntable(float2 p, half3 deck, half grain)
            {
                float radius = length(p);
                float width = max(.001, .53 * fwidth(radius));
                float angle = atan2(p.y, p.x) / (2 * UNITY_PI);
                float inner = 1 - smoothstep(.785 - width, .785 + width, radius);
                float outer = 1 - smoothstep(.93 - width, .93 + width, radius);
                half3 base = deck * half3(.42, .54, .70) + half3(.035, .065, .092) + grain * .048;
                half3 surface = lerp(base * .54, base, inner);
                float seam = min(abs(radius - .74), abs(radius - .892));
                surface *= 1 - .78 * (1 - smoothstep(.004 - width, .004 + width, seam));
                float bevel = abs(radius - .919);
                surface += (1 - smoothstep(.009 - width, .009 + width, bevel))
                         * (.13 + .26 * saturate(.5 + p.x - p.y)) * half3(.71, .87, 1);
                float ring = abs(radius - .84);
                float section = abs(frac(8 * angle + .5) - .5);
                float lit = smoothstep(.04, .072, section);
                float lamp = 1 - smoothstep(.017 - width, .017 + width, ring);
                float ticks = 1 - smoothstep(.07, .21, abs(frac(64 * angle + .5) - .5));
                float scale = 1 - smoothstep(.015 - width, .015 + width, abs(radius - .772));
                surface += ticks * scale * .38;
                half3 amber = half3(1, .43, .095);
                half3 color = lerp(deck, surface, outer);
                color += lit * (lamp * half3(.92, .52, .19) + amber * .28 * exp2(-21 * ring));
                // 細い走行灯が外周の琥珀色の区画をなぞる。
                float path = abs(frac(angle - _WindTime * .087 + .5) - .5);
                float signal = 1 - smoothstep(.009, .105, path);
                float pilot = 1 - smoothstep(.009 - width, .009 + width, abs(radius - .882));
                color += half3(.32,.93,1.) * pilot * lit * (.22 + .72 * signal);
                color += half3(.29,.43,.35) * lamp * signal;
                return color;
            }
            fixed4 frag(Output i):SV_Target
            {
                float2 p = i.world.xz;
                float2 left = p - _Left.xy;
                float2 right = p - _Right.xy;
                float2 feet = max(max(contact(p,_FootA),contact(p,_FootB)),max(contact(p,_FootC),contact(p,_FootD)));
                float center = saturate(1 - min(dot(left,left),dot(right,right))*1.36);
                center *= center;
                if (_Indoor > .5)
                {
                    float2 uv = LaunchBayUV(i.world - _WorldSpaceCameraPos);
                    float3 floorColor = tex2D(_LaunchBay,uv).rgb;
                    half2 grain = tex2D(_Noise,p*.48).gb - .5;
                    float2 pedestal = dot(left,left) < dot(right,right) ? left : right;
                    floorColor = turntable(pedestal, floorColor, grain.x);
                    // 発着口から差し込む朝日と同じ方向に影を伸ばす。
                    float2 direction = float2(-.139,-.990);
                    float cast = max(castShadow(left,direction,1.46,.50),castShadow(right,direction,1.46,.50));
                    float contactShade = max(.31 * center, .42 * feet.y);
                    floorColor *= 1 - float3(.37,.35,.28) * cast;
                    floorColor = glint(floorColor,i.world,grain,.34);
                    floorColor *= 1 - contactShade;
                    floorColor *= 1 - feet.x * .63;
                    floorColor += float3(.09,.038,.015) * floorColor * feet.x * (1 - feet.x);
                    return fixed4(floorColor, 1);
                }
                feet = max(feet,max(contact(p,_RearLeft),contact(p,_RearRight)));
                // Stage の太陽光が進む向き（方位26度）へ半影を伸ばし、実影と濃さを重ねない。
                float2 direction = float2(.438,.899);
                float cast = max(castShadow(left,direction,2.7,.48),castShadow(right,direction,2.7,.48));
                float directShadow = 1 - SHADOW_ATTENUATION(i);
                // 1 枚 2.4 m。タイルの折れ目・固定金具は投影幅に応じて平均化する。
                float2 cell = p + float2(.36,1.20);
                float2 index = floor(cell / 2.4);
                float2 local = frac(cell / 2.4) * 2.4 - 1.2;
                float2 edge = 1.2 - abs(local);
                float joint = min(min(edge.x,edge.y),(edge.x + edge.y - .106)*.707);
                float variation = frac(sin(dot(index,float2(17.64,113.31)))*2187.67);
                float2 grainUV = float2(dot(p,float2(.98,.20)),dot(p,float2(-.20,.98)));
                float2 scratches = tex2D(_Noise,grainUV*float2(.69,2.04)).gb - .5;
                float3 marks = tex2D(_Noise,p*.24).rgb - .5;
                float2 stain = tex2D(_Noise,p*.052).rg - .5;
                float polish = marks.x * .21 + stain.x * .34 + scratches.x * .135;
                float ambient = .84 + .12*variation + polish;
                float3 ground = _Color.rgb*ambient;
                // 浅い角度では進行方向にある建築と空の照り返しが強くなる。
                float3 ray = normalize(i.world - _WorldSpaceCameraPos);
                float3 normal = normalize(float3((marks.y+scratches.x)*.061,1,(marks.x+scratches.y)*.049));
                float3 mirror = reflect(ray,normal);
                float3 sky = VistaReflection(mirror,3.3 + polish*3);
                float sheen = .085 + (.41 - polish)*pow(1.-saturate(-ray.y),3.);
                ground = lerp(ground, sky, sheen);
                float wide = max(.001,.5*max(fwidth(p.x),fwidth(p.y)));
                float seam = 1.-smoothstep(.004-wide,.006+wide,joint);
                float bevel = 1.-smoothstep(.010-wide,.015+wide,joint);
                float visible = 1.-smoothstep(.010,.072,wide);
                float slope = edge.x<edge.y ? sign(local.x) : sign(local.y);
                ground += (bevel-seam) * (.068+.106*slope) * visible;
                ground *= 1. - .73*seam*visible;
                float bolt = length(edge-.112);
                ground *= 1.-.51*(1.-smoothstep(.017-wide,.019+wide,bolt))*visible;
                ground += .19 * (1.-smoothstep(.009-wide,.01+wide,bolt))*visible;
                float lane = max(abs(p.x),abs(p.y));
                float along = abs(p.x) > abs(p.y) ? p.y : p.x;
                float path = abs(lane-4.64);
                float track = 1.-smoothstep(.174-wide,.176+wide,path);
                float paint = 1.-smoothstep(.014-wide,.018+wide,abs(path-.131));
                float slash = frac((along + lane*.65) * 2.8);
                float stripes = step(.44,slash)*track*step(path,.096)*visible;
                float margin = 1.-smoothstep(.035-wide,.04+wide,abs(lane-9.35));
                ground *= 1.-.34*track;
                ground = lerp(ground,_Marker.rgb,saturate((.71*paint+.45*stripes+margin)*visible));
                // 起伏の少ない搬送路に、通電部とそのにじみを別々に描く。
                float conduit = abs(lane-6.3);
                float slot = 1.-smoothstep(.155-wide,.158+wide,conduit);
                float glow = exp(-7.*conduit);
                float stripeLight = 1.-smoothstep(.039-wide,.049+wide,conduit);
                float gaps = smoothstep(.12,.16,abs(frac(along*.31)-.5));
                ground *= 1.-slot*.69;
                ground += _Marker.rgb * ((.17 + .07*sin(_WindTime*1.6+along))*glow + .91*stripeLight) * gaps;
                // 競技場の測距環。距離や勝敗には関係のない塗装なので技の予告より低い輝度にする。
                float r = length(p);
                float ring = abs(r - 3.42);
                float rim = 1 - smoothstep(.145 - wide,.145 + wide,ring);
                float border = 1 - smoothstep(.014 - wide,.021 + wide,abs(ring-.137));
                float2 radial = abs(p) / max(r,.001);
                float flank = max(radial.x,radial.y);
                float sector = min(radial.x,radial.y);
                float accent = smoothstep(.963,.968,flank);
                float notch = abs(frac(sector * 19 + .5) - .5);
                float tick = 1 - smoothstep(.08,.19,notch);
                float scales = tick * rim * visible;
                float enamel = (1 - smoothstep(.073 - wide,.073 + wide,ring)) * accent;
                float lanes = abs(r - 3.04);
                float inset = (1-smoothstep(.013-wide,.019+wide,lanes)) * smoothstep(.03,.05,sector);
                ground *= 1 - .30 * rim;
                ground = lerp(ground,_Marker.rgb, (.38 * border + .21 * scales + .55 * enamel + .23 * inset) * visible);
                UNITY_BRANCH if (r < 1.14)
                {
                    float2 panel = abs(p);
                    float wings = abs(panel.x + panel.y * .75 - .64);
                    float logo = (1 - smoothstep(.067-wide,.078+wide,wings)) * (1-smoothstep(.58,.61,panel.y));
                    float medallion = 1 - smoothstep(.035-wide,.04+wide,abs(r - .94));
                    float engraving = _Habitat < .5 ? logo : (_Habitat < 1.5 ?
                        1 - smoothstep(.027-wide,.038+wide,abs(length(float2(p.x + p.y * .6,p.y * 2)) - .72)) :
                        1 - smoothstep(.036-wide,.045+wide,abs(abs(p.y + .12 * sin(p.x * 7)) - .16)));
                    ground = lerp(ground, _Marker.rgb, (.25 * medallion + .29 * engraving * (1-smoothstep(.7,.86,r))) * visible);
                }
                float contactShade = max(.39*center,.44*feet.y);
                ground *= 1.-float3(1.,.97,.90)*max(cast*.24,directShadow*.38);
                ground = glint(ground,i.world,marks.gb + .6 * scratches,.47 - .52 * polish);
                ground *= (1.-contactShade)*(1.-feet.x*.69);
                half3 pulse = GroundPulse(i.world, normal, _ParamonPulseA, _ParamonLightA.rgb)
                            + GroundPulse(i.world, normal, _ParamonPulseB, _ParamonLightB.rgb);
                ground += pulse * (1.77 + polish) * (1. - .34*feet.x);
                float haze = smoothstep(7 - 1.5 * _Portrait,25,distance(_WorldSpaceCameraPos,i.world));
                ground = lerp(ground,sky,haze*.35);
                ground *= lerp(half3(.89, .94, 1), 1, haze);
                return fixed4(ground,1);
            }
            ENDCG
        }
    }
}
