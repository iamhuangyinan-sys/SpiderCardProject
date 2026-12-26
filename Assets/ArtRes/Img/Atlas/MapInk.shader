Shader "SpiderCard/UI/MapInk"
{
    Properties
    {
        [PerRendererData] _MainTex ("Printing plate", 2D) = "white" {}
        _Grain ("Paper grain", 2D) = "gray" {}
        [Enum(Engraving,0,Trail,1,Choice,2,Current,3,Close,4)] _Part ("Ink", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        // Paper remains visible through the ink, including the lightest hatching.
        Blend DstColor OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex, _Grain;
            float4 _ClipRect;
            float _Part;
            struct Data
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float2 local : TEXCOORD1;
            };
            Data Vert(float4 p:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR)
            {
                Data o;
                o.pos = UnityObjectToClipPos(p);
                o.local = p.xy;
                o.uv = uv;
                o.color = color;
                return o;
            }

            float pen(float d, float width, float aa)
            {
                return 1 - smoothstep(width-aa,width+aa,abs(d));
            }

            float trail(float2 uv, float jitter, float traced)
            {
                // Recover the length in paper units so diagonal roads have the same dash pitch.
                float scaleX = length(float2(ddx(uv.x),ddy(uv.x)));
                float scaleY = length(float2(ddx(uv.y),ddy(uv.y)));
                float lengthOnPaper = 40*scaleY/max(.00001,scaleX);
                float s = uv.x*lengthOnPaper;
                float phase = lengthOnPaper*.047;
                float bend = (6.3*sin(uv.x*3.7+phase)+2.8*sin(uv.x*5.1))*sin(uv.x*3.14);
                float d = (uv.y-.5)*40 - bend - 1.16*jitter - .53*sin(s*.15);
                float thick = 2.82+.38*sin(s*.34)+jitter*1.35;
                float n = max(2,round((lengthOnPaper-10)/18));
                float period = (lengthOnPaper-10)/n;
                float stepNo = clamp(round((s-5)/period),0,n);
                float cut = abs(s-5-stepNo*period)-.18*period;
                float dash = pen(length(float2(max(0,cut),d)),thick,.82);
                float cap = max(0,5-min(uv.x,1-uv.x)*lengthOnPaper);
                float ends = pen(length(float2(min(uv.x,1-uv.x)*lengthOnPaper-5,d)),3.67,.78);
                float brush = pen(length(float2(cap,d)),thick+.62,.8);
                float hair = (1-smoothstep(0,3,cap))*.56*pen(d+4.45+1.34*sin(.094*s),.68,.64);
                return max(ends,lerp(dash,max(brush,hair),traced));
            }

            float ring(float2 p, float tooth, bool current)
            {
                float a = atan2(p.y,p.x);
                float r = length(float2(p.x*.986,p.y*1.022));
                float edge = r-.828-.023*sin(3*a+.5)-.009*sin(7*a)-tooth*.022;
                float pressure = .027+.011*cos(2*a-.4)+.006*cos(5*a);
                float ink = pen(edge,pressure,.013);
                float retrace = pen(edge+.057+.039*sin(a+.37),.009,.012);
                float overrun = smoothstep(-.86,-.32,p.x+.17*p.y);
                if (!current)
                    return max(ink*(.59+.41*overrun),.86*retrace*(1-smoothstep(.22,.81,p.y)));
                float2 q = float2(p.x,p.y-.85);
                float nibDistance = abs(q.x)+abs(q.y)*.78;
                float nib = 1-smoothstep(.096,.116,nibDistance);
                return max(nib,max(ink,.81*retrace*overrun));
            }

            half4 Frag(Data i) : SV_Target
            {
                float4 grain = tex2D(_Grain,i.local/141);
                float tooth = (grain.r-.48)*1.62+.64*(grain.b-grain.g);
                float2 p = i.uv*2-1;
                float3 ink = i.color.rgb;
                float density;
                if (_Part<.5)
                {
                    float value = tex2Dbias(_MainTex,float4(i.uv,0,-.34)).r;
                    density = saturate((.97-value)*1.22);
                }
                else if (_Part<1.5)
                {
                    density = trail(i.uv,tooth,smoothstep(.16,.35,ink.r));
                }
                else if (_Part<3.5)
                {
                    density = ring(p,tooth,_Part>2.5);
                }
                else
                {
                    float2 q = float2(p.x+p.y,p.x-p.y)*.707;
                    float taper = 1-smoothstep(.54,.79,length(q)+tooth*.08);
                    float crossInk = pen(min(abs(q.x+.019*sin(5*p.x)),abs(q.y)),.084+tooth*.041,.027)*taper;
                    density = max(crossInk,.8*ring(p,tooth,false));
                    ink *= float3(.39,.022,.012);
                }
                float alpha = density*saturate(.97+tooth*.19)*i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                    alpha *= UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return half4(ink*alpha,alpha);
            }
            ENDCG
        }
    }
}
