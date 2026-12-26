Shader "SpiderCard/UI/MenuTable"
{
    Properties
    {
        [PerRendererData] _MainTex ("Graphic", 2D) = "white" {}
        [Toggle(_POCKET)] _Pocket ("Printed reserve slot", Float) = 0
        _Strength ("Window light", Range(0,2)) = 1
        _Dust ("Dust", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _POCKET
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Dust, _Strength;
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
            float bell(float x) { return exp2(-x*x); }

            #if defined(_POCKET)
            // TablePainter.DrawSlot already outputs premultiplied colours.
            float4 Frag(Data i) : SV_Target
            {
                return tex2D(_MainTex,i.uv)*i.tint.a;
            }
            #else
            float3 seed(float2 cell)
            {
                float3 p=frac(cell.xyx*float3(.1031,.1030,.0973));
                p+=dot(p,p.yxz+33.33);
                return frac((p.xxy+p.yzz)*p.zyx);
            }
            // Motes drift as a group with individual eddies. Centres stay inside their cells.
            float dust(float2 uv, float t, float count, float radius)
            {
                float2 cell=uv*float2(1.778,1)*count-float2(.056,.079)*t;
                float3 id=seed(floor(cell));
                float2 centre=.26+.48*id.xy+.12*sin(6.28*id.yz+t*(.57+.61*id.zx));
                float2 p=(frac(cell)-centre)*(1080/count)/(radius*(.59+.71*id.z));
                float d=dot(p,p);
                float pulse=.53+.47*sin(t*(.54+.61*id.y)+id.x*38);
                return (.112*exp2(-.154*d)+.89*exp2(-1.29*d))*pulse*smoothstep(.29,.76,id.x);
            }
            float4 Frag(Data i) : SV_Target
            {
                float t=_Time.y;
                float2 uv=i.uv;
                float depth=1-uv.y;
                float x=(uv.x-.53*depth)/(1+.27*depth);
                x+=.012*sin(t*.56+depth)+.006*sin(t*1.21-depth);
                float falloff=bell((x-.092)*4.68)*(1-.78*depth);
                float bars=smoothstep(.004,.048,abs(x-.083))*smoothstep(.001,.018,abs(x-.194));
                float shafts=bell((x-.016)*27)+.57*bell((x-.149)*38)+.37*bell((x-.238)*24);
                float leaves=.74+.16*sin(42*x+t*1.42+2*sin(6*x-t*.72))+.10*cos(104*x-.99*t);
                float window=falloff*(.09+.35*bars+.91*shafts)*leaves;
                float air=dust(uv,t*.93,9.3,1.48)+.28*dust(uv+.71,t*.73,6.1,3.7);
                float3 light=float3(.043,.032,.015)*window*_Strength;
                light+=float3(1,.786,.421)*air*_Dust*(.83*window+.17*falloff);
                return float4(light*i.tint.a,0);
            }
            #endif
            ENDCG
        }
    }
}