Shader "SpiderCard/UI/MapScroll"
{
    Properties
    {
        [PerRendererData] _MainTex ("Graphic", 2D) = "white" {}
        _Chart ("Copperplate map", 2D) = "white" {}
        _Grain ("Fibre", 2D) = "gray" {}
        [HideInInspector] _Roll ("Exposed half-width, radius, contact, travel", Vector) = (823,39,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler2D _Chart, _Grain;
            float4 _Roll;
            struct Data
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Data Vert(float4 p:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR)
            {
                Data o;
                o.pos = UnityObjectToClipPos(p);
                o.uv = uv;
                o.color = color;
                return o;
            }

            float bell(float x) { return exp2(-x*x); }
            float cover(float d) { return 1-smoothstep(-.68,.68,d); }

            // The exposed end is a spiral of thin overlapping paper plies.
            float3 spiral(float2 v, float fibre)
            {
                float r = length(v);
                float turns = (r+.009*sin(v.x*9))*7.7 - atan2(v.y,v.x)*.159155;
                float phase = frac(turns);
                float rim = smoothstep(.28,.70,r);
                float3 dark = float3(.045,.014,.003)*(.82+.61*v.y);
                float3 edge = lerp(float3(.12,.045,.012),float3(.82,.49,.208),r);
                edge *= (.74+.36*fibre) * (.86+.23*v.y-.15*v.x);
                float grooves = .32+.68*smoothstep(0,.23,phase)*(1-smoothstep(.62,1,phase));
                return lerp(dark,edge*grooves,rim);
            }

            half4 Frag(Data i) : SV_Target
            {
                // Coordinates in the sheet's design units, centred on its spine.
                float2 p = (i.uv-.5)*float2(1920,956);
                float side = p.x < 0 ? -1 : 1;
                float travel = _Roll.w;
                float radius = _Roll.y;
                float exposed = _Roll.x;
                float lift = 1-_Roll.z;
                float x = abs(p.x);
                float y = abs(p.y);
                float d = x-exposed;
                float centre = exposed+radius;
                float h = 409;
                float skew = side*p.y*.0022*travel;
                float4 grain = tex2D(_Grain,p/168);
                float4 speck = tex2D(_Grain,p/57+side);
                float fibres = (grain.r-.49)*.73 + (speck.b-speck.g)*.28;
                float2 uv = p/float2(1646,818)+.5;
                float3 face = tex2D(_Chart,uv).rgb;

                // Soft contact shadow close to the leaf, broad occlusion below raised rolls.
                float2 sh = p-float2(7, -12)*(1+lift);
                float sheetD = max(abs(sh.x)-centre,abs(sh.y)-h);
                float tubeD = max(abs(abs(sh.x-8)-centre)-radius,abs(sh.y+7)-h-6);
                float shadow = .68*bell(max(0,sheetD)/(9+lift*14));
                shadow = max(shadow,.71*bell(max(0,tubeD)/(20+lift*19)));
                shadow = max(shadow,.38*bell(max(0,sheetD)/(34+lift*20)));
                shadow *= 1-.42*lift;

                // Deckle and the slightly lifted edge of the flat paper.
                float tooth = sin(p.x*.032+side*p.y*.01)*1.45 + 1.9*sin(p.x*.013+p.y*.002)
                    +sin(p.x*.127)*.61 + fibres*6;
                float hem = h-y+tooth;
                float edge = max(0,hem);
                float foil = bell((edge-3)*.5);
                float ambient = 1.02-.12*uv.x+.06*uv.y-.11*uv.x*uv.x;
                float crease = .041*sin(p.x*.037+.003*p.y)+.022*cos(p.x*.079+.013*p.y);
                face *= (ambient+crease+fibres*.27)*(.95+.08*bell((p.x+250-p.y*.45)/530));
                face *= lerp(float3(.43,.25,.14),1,smoothstep(0,21,edge));
                face *= 1+.31*foil;
                face *= 1-.49*bell(min(0,d)/(side>0 ? 16 : 37))-.32*bell(min(0,d)/5);
                float mask = cover(-hem)*cover(x-centre);
                float3 result = face*mask;
                float opacity = mask+(1-mask)*shadow;

                // Arc length on the rotating cylinder samples the reverse of the moving sheet.
                if (abs(d-radius) > radius+6)
                    return half4(result*i.color.rgb,opacity)*i.color.a;
                float dx = x-centre-skew;
                float bevel = radius+fibres*1.3+.58*sin(p.y*.024+side);
                float nx = clamp(dx/bevel,-1,1);
                float nz = sqrt(saturate(1-nx*nx));
                float cap = radius*.307;
                float angle = asin(nx);
                float arc = radius*angle+exposed*1.09;
                float2 paperUV = float2(arc*side,p.y+nz*3);
                float4 rollGrain = tex2D(_Grain,paperUV/143);
                float3 back = tex2D(_Chart,float2(frac(paperUV.x/480)*.51+.22,uv.y)).rgb;
                float stain = .013*sin(arc*.22+side)+.042*sin(arc*.069+p.y*.005);
                float wear = .47*rollGrain.r+.53*rollGrain.g;
                float3 tube = lerp(back,float3(.81,.576,.307),.43);
                float top = h+3+2*sin(arc*.028)+.65*sin(arc*.24)+fibres*2;
                float bottom = h+3+side*2;
                float rim = min(top+cap*nz-p.y,bottom+cap*nz+p.y);
                float maskTube = cover(abs(dx)-bevel)*cover(-rim);
                float lambert = saturate(nz*.88-.47*side*nx);
                float rough = .33+.69*lambert +.18*bell((nx+side*.41)*3.1);
                rough *= .94+.14*bell((p.y-185+side*150)/280)-.11*bell((p.y+370)/90);
                tube *= rough * (.98+stain+.54*(wear-.46));
                tube *= 1-.47*bell((nx+1)*5)-.24*bell((nx-1)*8);
                tube *= lerp(float3(.44,.26,.11),1,smoothstep(0,29,rim));
                tube += float3(.12,.077,.037)*bell((rim-2.4)*.78);
                float band = abs(p.y+nz*cap);
                float rule = .44*bell((band-389)*.74)+.28*bell((band-384)*1.1);
                tube *= 1-rule;
                float2 end = float2(dx*side/bevel,(p.y+bottom)/cap);
                float r = length(end);
                if (r<1.04)
                {
                    tube = lerp(tube,spiral(end,wear),1-smoothstep(.91,.99,r));
                    tube += float3(.17,.102,.045)*bell((r-.955)*33);
                }
                result = lerp(result,tube,maskTube);
                opacity = lerp(opacity,1,maskTube);
                return half4(result*i.color.rgb,opacity)*i.color.a;
            }
            ENDCG
        }
    }
}
