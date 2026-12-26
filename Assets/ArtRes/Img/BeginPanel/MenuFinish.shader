Shader "SpiderCard/UI/MenuFinish"
{
    Properties
    {
        [PerRendererData] _MainTex ("Graphic", 2D) = "white" {}
        _Relief ("Cut, ink, diamonds (linear)", 2D) = "black" {}
        _Grain ("Leather", 2D) = "gray" {}
        [Enum(Letters,0,Jewel,1,Ruby,2,Prop,3,Shadow,4,Back,5,BackShadow,6)] _Part ("Part", Float) = 0
        [HideInInspector] _CoinLight ("Hover, height, sweep", Vector) = (0,0,0,0)
        _Ivory ("Ivory face", Range(0,1)) = 0
        [HideInInspector] _RubyLight ("Touch, refraction", Vector) = (0,0,0,0)
        _Size ("Face width, height, softness, highlight", Vector) = (1100,500,1,1)
        _Region ("UV centre and size", Vector) = (.5,.5,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        ZWrite Off Cull Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Relief, _Grain;
            float4 _Size, _Region, _CoinLight, _RubyLight;
            float _Part, _Ivory;
            struct Data
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 tint : COLOR;
            };
            Data Vert(float4 pos:POSITION, float4 tint:COLOR, float2 uv:TEXCOORD0)
            {
                Data o;
                o.pos = UnityObjectToClipPos(pos);
                o.uv = uv;
                o.tint = tint;
                return o;
            }

            float gauss(float x) { return exp2(-x*x); }
            float lineAt(float distance, float width)
            {
                return 1 - smoothstep(max(0,width-.5),width+.5,abs(distance));
            }
            // All layers, including the cut paper edge, lit from the same high left window.
            float3 relief(float2 uv)
            {
                return (tex2D(_Relief,uv).rgb-.5)*48;
            }
            float slope(float d, float2 uv)
            {
                float2 grad = float2(ddx(d),ddy(d)*sign(ddy(uv.y)));
                return clamp(dot(grad,float2(.61,-.79))/max(length(grad),.44),-1.,1.);
            }
            float3 trim(float light,float grit,float polish)
            {
                float g = saturate(.52 + light*.41 + .25*grit);
                return lerp(float3(.155,.051,.014),float3(.96,.62,.24),g*g)
                    + float3(.54,.45,.27)*polish*saturate(light);
            }
            // Light caught between the facets. Slow changes in intensity leave the setting dark.
            float fire(float phase)
            {
                return .72+.21*sin(_Time.y*1.84+phase)+.07*sin(_Time.y*3.17-phase);
            }
            // A single window reflection visits the letter faces and each stone in turn.
            float circuit() { return frac((_Time.y+.35)/7.85)*7.85; }
            float glimmer(float age)
            {
                return (.82*gauss(age*5.7)+.47*gauss((age-.23)*10.1))*(1-saturate(_RubyLight.y*6));
            }
            float3 pinLight(float2 d,float flash)
            {
                d=float2(.973*d.x+.23*d.y,.973*d.y-.23*d.x);
                float r=length(d);
                float halo=.24*gauss(r*.186)+.86*gauss(r*.63);
                float glint=gauss(d.x*.123)*gauss(d.y*1.81)+gauss(d.x*1.69)*gauss(d.y*.105);
                return float3(1,.78,.42)*(halo+.88*glint)*flash;
            }
            // A raised lozenge over the two registration marks in the original drawing.
            // Local coordinates are shared by the large setting and the dot of the i.
            float rubyPulse()
            {
                return 3.1*smoothstep(0,.16,_RubyLight.y)*pow(saturate(1-_RubyLight.y),2.8);
            }
            // Sample two unobstructed areas of the fire ruby. The crown catches the
            // window while the pavilion transmits the same warm red light as the flame.
            float3 rubyFacet(float2 px)
            {
                float2 uv = _Region.xy + (px/512-.5)*float2(1,-1)*_Region.zw;
                return tex2Dbias(_Relief,float4(uv,0,-.92)).rgb;
            }
            float4 setting(Data i)
            {
                float2 p=(i.uv-.5)*float2(70,76);
                float2 q=p/float2(23.7,25.7);
                float2 a=abs(q);
                float diagonal=a.x+a.y;
                float d=(1-diagonal)*17.4;
                float aa=max(.47,fwidth(d)*.51);
                float pulse=rubyPulse();
                float t=_Time.y;
                float touch=.28*_RubyLight.x+.44*pulse;
                // The dot and the large diamond use separate phases, even at different screen scales.
                float small=step(1.5,_Size.w);
                float age=circuit()-lerp(3.22,1.65,small);
                float sparkle=glimmer(age);
                float glow=fire(.2+small*2.7)+touch+.40*gauss(age*2.37);
                float sweep=dot(q,float2(.78,-.57));
                float flash=gauss((sweep+.95-3.2*_RubyLight.y)*7.5);
                float key=sign(q.y)*.56-sign(q.x)*.43;

                // Recess the stone into its solid backing with a narrow lip of worn gold.
                float3 base=lerp(float3(.19,.048,.006),float3(.84,.46,.113),.49+.40*key);
                float3 rim=base*(.43+.29*gauss((d-1.3)*1.7));
                rim+=float3(.96,.81,.45)*gauss((d-.77)*1.92)*saturate(.43-key);
                rim+=float3(.86,.56,.19)*gauss((d-1.8)*2.8)*saturate(.56+key);
                rim*=1-.79*gauss((d-2.52)*1.9);

                float3 crown=rubyFacet(float2(299,238)+float2(78*q.x-26*q.y,7*q.x-145*q.y));
                float3 deep=rubyFacet(float2(352,308)+float2(41*q.x,-99*q.y));
                float lower=1-smoothstep(-.16,.17,q.y+.24*a.x);
                float3 stone=lerp(crown,deep,lower);
                float facet=step(a.x*.68,a.y+.055);
                float bevel=smoothstep(.44,.48,diagonal+.16*abs(a.x-a.y));
                float exposure=.89-.45*bevel+.28*facet+.22*sign(q.x*q.y);
                float3 glass=stone*float3(1.03,.64,.72)*exposure;
                float red=smoothstep(.019,.19,stone.r)*(1-smoothstep(.069,.36,stone.g/max(.001,stone.r)));
                float core=gauss(length(q+float2(.09,.13))*1.8);
                float strand=gauss((q.y-.34*q.x+.24+.093*sin(t*1.43))*7.63);
                float caustic=gauss((q.y+.57-.52*a.x)*11)*(.42+.58*facet);
                float heat=glow*(.23+.68*red)*(.25+.74*core+.55*strand+.64*caustic)*(.94+.16*facet-.23*bevel);
                glass+=float3(.93,.031,.005)*heat*(.37+stone.r);
                glass+=float3(.61,.073,.011)*heat*(strand*core+.45*caustic);
                glass+=float3(.46,.14,.09)*gauss((diagonal-.762)*26)*saturate(.32-key);
                glass+=float3(.76,.57,.41)*gauss((sweep+.42+.07*sin(.98*t))*24)*saturate(q.y-q.x);
                glass+=float3(.88,.53,.29)*pulse*flash*(.27+.51*facet+.28*stone.g);
                glass+=float3(.92,.45,.15)*gauss((sweep+.4-2.42*age)*9)*gauss(age*3.3)*(.32+.68*facet);
                float3 face=lerp(rim,glass,smoothstep(2.63-aa,2.63+aa,d));
                float mask=smoothstep(-aa,aa,d);
                float contact=.81*smoothstep(-3.3,.56,d-.76*key);
                float halo=gauss(length(q)*1.48)*(.084*glow+.067*pulse);
                float3 star=pinLight(p-float2(-7,13),sparkle+flash*pulse*.6);
                float3 scatter=float3(.81,.054,.007)*gauss(length(q)*1.12)*.22*sparkle;
                float border=1-smoothstep(.81,1.44,length(q));
                return float4(face*mask+(float3(1,.045,.002)*halo+star+scatter)*border,max(mask,contact))*i.tint.a;
            }
            float4 badge(float2 uv, float4 tint)
            {
                float3 d=relief(uv);
                float2 p=uv*_Size.xy;
                float2 sun=float2(-.57,.82);
                float cutout=d.g;
                float b=slope(d.g,uv);
                float4 fibre=tex2Dbias(_Grain,float4(p/134,0,-.55));
                float grit=(fibre.r-.48)*1.25+dot(fibre.gb-.5,float2(.42,-.61));
                float wear=fibre.a-.5;
                float soft=gauss((uv.x-.32+.35*uv.y-.18*sin(.61*_Time.y)) * 2.2);
                float s=(uv.x-.16*(uv.y-.5)+.009*grit)-(circuit()-.67)*.336+.078;
                float shine=gauss(s*8.5);
                float streak=gauss((s+.007*b)*42)+.34*gauss((s-.045)*95);
                float lustre=shine*(.78+.22*grit)+.52*streak;
                float skin=1+grit*.68+wear*.44;
                skin+=.09*sin(uv.x*11.9+uv.y*6.8+wear);
                float rim=saturate(b*.5+.5);
                float mask=smoothstep(-.78,.48,cutout);
                // The UI Shadow component adds its own black vertex copy.
                if(tint.r+tint.g+tint.b<.01)
                    return float4(0,0,0,tint.a*(.44*smoothstep(-3.4,2.9,cutout)+.56*smoothstep(-11,6,cutout)));
                float3 face;
                {
                    // Individual letters. There is no common backing or outer stroke.
                    float raised=smoothstep(.12,1.85,d.g);
                    float3 edgeGold=trim(b,grit,.33+.45*shine);
                    float y=uv.y>.653 ? (uv.y-.682)*4.65 : (uv.y-.104)*1.96;
                    float window=gauss((y-.69+.17*uv.x+.037*sin(_Time.y*.52))*7.8);
                    float reflected=gauss((y-.19+.07*uv.x)*12.);
                    float light=saturate(.26+.32*y+.33*window+.21*reflected
                                +.08*soft+.12*grit+.12*wear-.08*uv.x);
                    float3 gold=lerp(float3(.32,.128,.034),float3(.99,.732,.321),light);
                    gold+=float3(.173,.175,.159)*window + float3(.12,.075,.038)*shine;
                    float3 ivory=lerp(float3(.59,.416,.22),float3(.97,.886,.678),saturate(light+.19));
                    float3 fill=lerp(gold,ivory,_Ivory)*(1+.37*grit+.16*wear);
                    float bevel=gauss((d.g-1.5)*.55);
                    fill*=1+.31*bevel*b;
                    fill+=float3(.49,.39,.22)*max(0,b)*gauss((d.g-1.1)*1.2);
                    float burnish=gauss((d.g-3.25)*1.62);
                    fill*=1-.38*burnish*saturate(.71+grit);
                    face=lerp(edgeGold,fill,raised);
                    // The polished crest picks up a narrower glint than the brushed face.
                    float crest=saturate(.53+.49*b)*gauss((d.g-1.55)*.7);
                    float reflectivity=.12+.24*window+.22*reflected+.37*crest;
                    face+=float3(.90,.71,.38)*reflectivity*lustre;
                    face+=float3(1,.91,.68)*streak*crest*.74;
                }
                // The die has an edge a few millimetres thick along the unlit side.
                float3 under=relief(uv+sun*_Size.z/_Size.xy);
                float wall=smoothstep(-.6,.6,under.g);
                float3 side=lerp(float3(.057,.016,.006),float3(.2,.073,.02),rim)*skin;
                face=lerp(side,face,mask);
                float opacity=max(mask,wall)*tint.a;
                float bleed=gauss(cutout*.206)*(.046*shine+.035*streak)*tint.a;
                return float4(face*tint.rgb*opacity+float3(1,.62,.23)*bleed,opacity);
            }

            float contact(float2 uv)
            {
                float2 limit=(_Region.zw*.5)-.002;
                return tex2D(_MainTex,_Region.xy+clamp(uv-_Region.xy,-limit,limit)).a;
            }
            float4 cardBack(Data i)
            {
                float shadow=step(5.5,_Part);
                float2 p=(i.uv-_Region.xy)/_Region.zw;
                float2 size=_Size.xy;
                float2 q=abs(p)*size-size*.5+19;
                float d=16-length(max(q,0))-min(max(q.x,q.y),0);
                if(shadow>.5) return float4(0,0,0,i.tint.a*smoothstep(.2,13,d));
                float4 grain=tex2Dbias(_Grain,float4(p*size/154,0,-.38));
                float tooth=(grain.r-.48)*.48+(grain.g-grain.b)*.35;
                float edge=slope(d,i.uv);
                float3 card=tex2Dbias(_MainTex,float4(i.uv,0,.29)).rgb;
                float shine=gauss((p.x-.48*p.y+.35*sin(_Time.y*.53))*3.1);
                float3 paper=float3(.86,.72,.49)*(.89+.18*edge+.34*tooth);
                float face=smoothstep(1.8,3.1,d);
                float3 c=lerp(paper,card,smoothstep(3.7,5.4,d));
                c*=.43+.57*face;
                c*=.86+.10*p.y-.23*p.x+tooth*.49+.12*grain.a;
                c+=float3(.032,.029,.021)*(.46+.73*shine)*saturate(.52+tooth);
                c+=float3(.16,.104,.059)*shine*smoothstep(.114,.55,card.g);
                c+=float3(.35,.265,.17)*max(0,edge)*lineAt(d-2.3,.53);
                float alpha=smoothstep(-.63,.61,d)*i.tint.a;
                return float4(c*i.tint.rgb*alpha,alpha);
            }
            float4 Frag(Data i) : SV_Target
            {
                if (_Part<.5) return badge(i.uv,i.tint);
                if (_Part<1.5) return setting(i);
                if (_Part>4.5) return cardBack(i);
                if (_Part<3.5)
                {
                    float4 src=tex2Dbias(_MainTex,float4(i.uv,0,.12));
                    float2 p=(i.uv-_Region.xy)/_Region.zw;
                    float sweep=dot(p,float2(.84,-.5))+.51*sin(.73*_Time.y+6.0*_Region.x);
                    float3 c=src.rgb*(1.01-.16*p.x+.13*p.y);
                    c+=float3(.198,.143,.083)*gauss(sweep*6.8)*smoothstep(.065,.57,c.g)*_Size.w;
                    float3 glint=0;
                    if (_Part<2.5)
                    {
                        // The gold cage and its highlights have a much higher G/R ratio than the ruby.
                        float red=smoothstep(.012,.14,src.r)*(1-smoothstep(.045,.23,src.g/max(.003,src.r)));
                        float2 local=p+float2(.008,.085);
                        float strand=gauss((local.y-.37*local.x+.083+.073*sin(_Time.y*1.43))*21);
                        float ember=gauss(length(local*float2(3.5,3.1))*1.12);
                        float pulse=rubyPulse();
                        float age=circuit()-5.72;
                        float sparkle=glimmer(age);
                        float touch=fire(3.4)+.32*_RubyLight.x+.6*gauss(2.3*age);
                        float ray=gauss((p.x-.62*p.y+.57-1.98*_RubyLight.y)*17.1);
                        float heat=red*(touch+.67*pulse)*(.32+.86*ember+.64*strand);
                        c+=float3(.89,.032,.006)*heat*(.28+src.r);
                        c+=float3(.48,.069,.012)*heat*strand*ember;
                        c+=float3(1,.59,.35)*pulse*ray*(.19+.61*red+.6*src.g);
                        c+=float3(.41,.27,.075)*max(0,_RubyLight.x)*src.g;
                        float scatter=gauss(length(local)*4.2)*(1-smoothstep(.215,.49,length(p)));
                        glint=float3(.069,.004,.0007)*(touch+1.34*pulse+1.66*sparkle)*scatter;
                        c+=float3(.92,.31,.084)*red*gauss((local.x-.56*local.y-.59*age)*23)*gauss(2.51*age);
                        glint+=pinLight((p-float2(-.074,.055))*_Size.xy,1.18*sparkle);
                    }
                    else if (any(_CoinLight.xyz!=0))
                    {
                        float2 q=p+float2(.032,-.004);
                        float h=_CoinLight.y;
                        float edge=gauss((length(q)-.383)*58);
                        float metal=smoothstep(.032,.41,c.g);
                        float flash=gauss((_CoinLight.z-.49)*6);
                        float bevel=gauss((dot(q,float2(.81,-.59))+.58-1.19*_CoinLight.z)*14);
                        c*=1+.21*_CoinLight.x+.12*h;
                        c+=float3(.54,.37,.11)*edge*max(0,_CoinLight.x)*saturate(.44+q.y-q.x);
                        c+=float3(1,.84,.48)*bevel*h*(.084+.93*metal+.4*edge);
                        float2 sparkOffset=q-float2(-.243,.303);
                        float focus=gauss(length(sparkOffset)*30)*2.4+gauss(length(sparkOffset)*11.1)*.31;
                        float rays=gauss(sparkOffset.x*9.3)*gauss(sparkOffset.y*162)+gauss(sparkOffset.x*155)*gauss(sparkOffset.y*12);
                        glint=float3(1,.88,.54)*flash*(focus+1.3*rays);
                    }
                    // Let stray light die away in the transparent gutter of the atlas tile.
                    float2 fade=1-smoothstep(.328,.492,abs(p));
                    glint*=fade.x*fade.y;
                    float a=src.a*i.tint.a;
                    return float4(c*i.tint.rgb*a+glint*i.tint.a,a);
                }
                // Feather the cast shadow in screen space, independently of the rotation of the object.
                float2 x=ddx(i.uv)*_Size.z;
                float2 y=ddy(i.uv)*_Size.z;
                float a=contact(i.uv)*.23;
                a+=.125*(contact(i.uv+x)+contact(i.uv-x)+contact(i.uv+y)+contact(i.uv-y));
                a+=.0675*(contact(i.uv+x+y)+contact(i.uv-x-y)+contact(i.uv+x-y)+contact(i.uv-x+y));
                return float4(0,0,0,a*i.tint.a);
            }
            ENDCG
        }
    }
}