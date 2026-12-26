Shader "SpiderCard/UI/StageCurtain"
{
    Properties
    {
        [PerRendererData] _MainTex ("Graphic", 2D) = "white" {}
        _Grain ("Velvet nap", 2D) = "gray" {}
        _Back ("Gilt thread", 2D) = "black" {}
        _Clasp ("Ruby brooch", 2D) = "black" {}
        [HideInInspector] _Motion ("Coverage, velocity, clasp, glint", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _Grain, _Back, _Clasp;
            float4 _Motion;

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };

            Varyings Vert(float4 vertex : POSITION, float2 uv : TEXCOORD0, half4 tint : COLOR)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(vertex);
                o.uv = uv;
                o.tint = tint;
                return o;
            }

            float bell(float x) { return exp2(-x*x); }
            float stroke(float d, float w, float aa)
            {
                return 1 - smoothstep(w-aa, w+aa, abs(d));
            }

            // Alternating twists and a raised lip along the lit side of each cord.
            float3 cord(float3 fabric, float3 metal, float x, float y, float width, float aa)
            {
                float s = x / width;
                float twist = sin(y * 2.8 / width + s*2.7);
                float lustre = .15 + .36 * saturate(1-s*s) + .74 * bell(3.1*(s+.27));
                float3 thread = metal * lustre * (.84 + .24*twist);
                fabric *= 1 - .72*stroke(x-width*.48, width*1.38, aa);
                return lerp(fabric, thread, stroke(x, width, aa));
            }

            // Use the original playing-card engravings for the gold lace.
            float embroidery(float2 uv)
            {
                float3 ink = tex2D(_Back, uv).rgb;
                return saturate(ink.r*1.42 - ink.b*.49);
            }

            // A small box filter keeps the finer leaf veins from sparkling on moving hems.
            float stitch(float2 uv)
            {
                float2 offset = float2(.0018,.0013);
                return .25*(embroidery(uv+offset)+embroidery(uv-offset)
                    +embroidery(uv+offset*float2(1,-1))+embroidery(uv+offset*float2(-1,1)));
            }

            float3 velvet(float phase, float secondary, float light, float nap)
            {
                float h = .5 + .5*cos(phase);
                float crest = .5 + .5*cos(phase+.86);
                float pile = .5+.5*cos(secondary);
                float reflected = crest*crest * (.22+.78*h);
                float3 wine = float3(.012,.00085,.0021);
                wine += float3(.116,.0032,.0066) * h*h;
                wine += float3(.193,.013,.011) * reflected*reflected;
                wine += float3(.040,.003,.004) * pile*pile*h;
                wine += float3(.022,.0025,.002) * bell((crest-.94)*22) * h * pile;
                return wine * light * nap;
            }

            // A few defocused specks caught in the moving light.
            float mote(float2 p, float time)
            {
                float2 cell = floor(p);
                float3 hash = frac(cell.xyx*float3(.1031,.1030,.0973));
                hash += dot(hash, hash.yzx+33.33);
                float2 seed = frac((hash.xx+hash.yz)*hash.zy);
                float2 delta = frac(p)-.18-.64*seed;
                float size = .009+.021*seed.x;
                return exp2(-dot(delta,delta)/(size*size)) * smoothstep(.81,1,seed.y)
                    * (.55+.45*sin(time*2.2+seed.x*37));
            }

            float3 brooch(float3 cloth, float2 p, float aa)
            {
                float seal = _Motion.z;
                float2 q = p / (.90+.10*seal);
                float2 hex = abs(q);
                float edge = max(hex.y, dot(hex,float2(.8660254,.5)));
                float flash = bell((q.x+.32*q.y+.29-_Motion.w*.58)*23) * (1-smoothstep(.85,1,_Motion.w));
                float r = length(q);
                float3 gold = float3(.96,.56,.193) * (.67+.22*sin(q.y*28+q.x*10)+flash);
                float2 printUV = q / float2(.526,.714) + float2(.5,.51);
                float scroll = embroidery(printUV) * (1-smoothstep(.465,.477,abs(printUV.x-.5)));
                float3 ground = float3(.002,.024,.021) * (1.06+q.y*3-q.x*2);
                float4 grain = tex2D(_Grain,q*6);
                ground *= .72+.57*grain.r;
                ground += float3(.01,.008,.003)*bell((q.x+.48*q.y+.044)*22);
                // A dark contact shadow, then a bevelled frame with a pair of engraved fillets.
                float bevel = .12+.9*bell((edge-.134)*690)+.45*bell((edge-.137)*1360);
                float3 plate = lerp(ground, gold*bevel*(.72+.6*grain.r), smoothstep(.131-aa,.131+aa,edge));
                plate += gold*(.59*stroke(edge-.126,.0009,aa)+.25*stroke(edge-.122,.00053,aa));
                float3 c = cloth * (1-.88*bell(max(0,edge-.141)*90));
                c = lerp(c,gold,scroll*smoothstep(.139,.155,edge)*(1-smoothstep(.221,.26,r)));
                c = lerp(c,plate,1-smoothstep(.138-aa,.138+aa,edge));
                float2 uv = q/.274+.5;
                float4 jewel = tex2Dbias(_Clasp,float4(uv,0,-.64));
                float shadow = tex2Dbias(_Clasp,float4(uv+float2(-.013,.031),0,2.7)).a;
                c *= 1-.83*shadow;
                float pulse = .7+.22*sin(_Time.y*3.1)+.84*flash;
                jewel.rgb *= float3(1.12,1.01,.89) * (1+flash*1.28);
                jewel.rgb += float3(.23,.003,.0007)*bell(length(uv-float2(.5,.385))*10)*pulse;
                c = lerp(c,jewel.rgb,jewel.a);
                c += float3(.12,.046,.006) * flash * bell(r*6);
                return lerp(cloth,c,seal);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float cover = _Motion.x;
                float speed = _Motion.y;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float aa = .85 / _ScreenParams.y;
                float2 p = (i.uv-.5)*float2(aspect,1);
                float down = 1-i.uv.y;
                float time = _Time.y;
                float side = p.x < 0 ? -1 : 1;

                // The draw point is near the rail. The hem lags behind on both strokes.
                float sway = 4*cover*(1-cover);
                float arc = (down-.23)*.137 - .034*sin(4.8*down);
                float gap = .525*(1-cover) + speed*arc*min(1,sway*2.6);
                float u = abs(p.x) - max(gap*aspect,0);
                float shade = cover*(.34+.42*bell(min(u,0)*15));
                float valance = smoothstep(.04,.93,cover);
                float y = down+.24*(1-valance);
                // Only the projected shadow reaches the uncovered part of the table.
                if (u < -aa && y > .23)
                    return half4(0,0,0,shade*i.tint.a);

                float2 textile = float2(u,down);
                float4 grain = tex2Dbias(_Grain,float4(textile*float2(4.1,6.8),0,-.38));
                float nap = .98 + .78*(grain.r-.48)+.34*(grain.g-grain.b);
                float gleam = bell((p.x+.39*p.y+.82-cover*1.08)*3);
                float pool = bell((p.x+.16+p.y*.3)*1.48) * bell((p.y-.2)*1.55);
                float light = (.43+.9*pool+.22*gleam+.15*i.uv.y)
                    * (1-.53*smoothstep(.67,1,down));
                float3 gold = lerp(float3(.54,.243,.046),float3(1.03,.69,.29),.29+.18*sin(23*down)+gleam*.51);
                gold *= (.52+.55*light) * nap;

                // Vary the spacing, depth and bias of each fold as it bunches up at the wings.
                float x = u / (.61+.39*cover);
                x += .046*speed*sin(3.6*down+1.8*x)*smoothstep(.025,.49,u);
                float fold = x*38 + side*.35*down;
                fold += .69*sin(x*14+down*2.6) + .43*sin(x*27.4-down*1.42+side);
                fold += .29*cos(x*46+down*3.9) + down*.78*sin(8*x+side*2);
                fold += .17*sin(x*61+down*7)*smoothstep(.31,1,down);
                float rib = fold*1.89+.88*sin(fold+.7*down+side)+1.65*down;
                float3 drape = velvet(fold+.34*cos(rib),rib,light,nap);

                // Woven damask and a double rope with gilt ginkgo leaves on the leading edge.
                float2 motif = float2(x+.004*sin(fold),down+.009*cos(rib));
                float2 repeatUV = .5-abs(frac(motif/float2(.168,.216))-.5);
                float jacquard = embroidery(.044+repeatUV*.58);
                drape *= 1+.28*jacquard;
                float3 bound = velvet(-1.36+u*55,down*6,.52*light,nap);
                drape = lerp(bound,drape,smoothstep(.046,.079,u));
                if (u < .079)
                {
                    float2 leafUV = float2(.024+.299*(u-.011)/.044,
                        .978-.232*(1-abs(frac(down/.113)*2-1)));
                    float leaf = stitch(leafUV)*smoothstep(.011,.014,u)*(1-smoothstep(.045,.054,u));
                    drape = lerp(drape,gold*.91,saturate(1.5*leaf));
                    drape = cord(drape,gold,u-.054,down,.00094,aa);
                    drape = cord(drape,gold,u-.049,down,.00157,aa);
                    drape = cord(drape,gold,u-.009,down,.00115,aa);
                    drape = cord(drape,gold,u-.004,down,.00273,aa);
                }
                drape *= .45+.55*smoothstep(0,.003,u);

                // A scalloped valance travels on its own track above the vertical curtains.
                float scallop = frac(3*i.uv.x)-.5;
                float parabola = 1-4*scallop*scallop;
                float drop = .075+.131*parabola;
                float hem = drop-y;
                float tassel = .014+.005*sin(358*p.x)+.003*sin(1210*p.x);
                float fringe = 1-smoothstep(tassel-aa,tassel+aa,-hem);
                float mask = max(smoothstep(-aa,aa,u),step(.99998,cover));
                drape *= 1-.87*bell(min(hem,0)*19);
                if (hem>-.023)
                {
                    float fall = hem/(.052+drop);
                    float pleat = fall*18+.81*sin(fall*6+scallop)+.34*cos(scallop*7);
                    float pinch = pow(abs(scallop)*2,4);
                    pleat += .38*pinch*sin(43*scallop+fall*7);
                    float3 swag = velvet(pleat,pleat*2.41+scallop*7,light*1.12,nap);
                    swag *= (1-.57*pinch)*(.92+.14*jacquard);
                    float3 braid = gold*(.72+.37*cos(scallop*5.6));
                    swag = cord(swag,braid,hem-.016,p.x,.00116,aa);
                    swag = cord(swag,braid,hem-.009,p.x,.00223,aa);
                    swag = cord(swag,braid,hem-.003,p.x,.003,aa);
                    float3 strands = braid*(.42+.21*sin(1250*p.x)+.11*sin(1920*p.x))*(1+hem*34);
                    drape = lerp(drape,lerp(strands,swag,smoothstep(-aa,aa,hem)),fringe);
                    mask = max(mask,fringe);
                }

                if (_Motion.z>0 && abs(p.x)<.27 && abs(p.y)<.27)
                    drape = brooch(drape,p,aa);

                float dust = mote(p*9+float2(.03,-.15)*time,time)
                           + .47*mote(p*14+float2(-.054,-.23)*time,time+7);
                drape += float3(1,.61,.24)*dust*(.26+.58*gleam);
                float alpha = lerp(shade,1,mask)*i.tint.a;
                return half4(max(0,drape)*mask*i.tint.rgb*i.tint.a,alpha);
            }
            ENDCG
        }
    }
}
