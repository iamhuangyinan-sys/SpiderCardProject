Shader "SpiderCard/UI/LeatherRail"
{
    Properties
    {
        [PerRendererData] _MainTex ("Symbol", 2D) = "white" {}
        _Felt ("Table cloth", 2D) = "gray" {}
        _Grain ("Leather", 2D) = "gray" {}
        _Props ("Objects", 2D) = "white" {}
        _Rect ("Centre and extent", Vector) = (.5,.5,1,1)
        [Enum(Rule,0,Gold,1,Ruby,2,Object,3)] _Style ("Finish", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off Cull Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _Felt, _Grain, _MainTex, _Props;
            float4 _Rect;
            float _Style;
            struct Data
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 tint : COLOR;
            };
            Data Vert(float4 pos : POSITION, float4 tint : COLOR, float2 uv : TEXCOORD0)
            {
                Data o;
                o.pos = UnityObjectToClipPos(pos);
                o.uv = uv;
                o.tint = tint;
                return o;
            }

            float4 objectAt(float2 q)
            {
                float4 c=tex2Dbias(_Props,float4(_Rect.xy+q*_Rect.zw,0,-.52));
                c.a*=1-smoothstep(.393,.414,max(abs(q.x),abs(q.y)));
                return c;
            }
            float4 prop(float2 q)
            {
                float4 c=objectAt(q);
                float2 cast=q-float2(.032,-.058);
                float2 stepUV=float2(.03,0);
                float shadow=(objectAt(cast+stepUV).a+objectAt(cast-stepUV).a+
                              objectAt(cast+stepUV.yx).a+objectAt(cast-stepUV.yx).a)*.13;
                shadow+=objectAt(q-float2(.01,-.024)).a*.40;
                c.rgb*=1.07-.15*q.x+.12*q.y;
                return float4(c.rgb*c.a,c.a+(1-c.a)*shadow);
            }

            // The die follows the same cloth as the board. Transfer is patchy in
            // the lower fibres, with only a narrow crease inside the pressed edge.
            float4 transfer(float2 pixel, float mask, float rim, float red)
            {
                float2 uv=pixel/_ScreenParams.xy;
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y=1-uv.y;
                #endif
                float2 felt=.5+(uv-.5)*float2(.906,.832);
                float nap=tex2Dbias(_Felt,float4(felt,0,-.5)).g;
                float local=tex2Dbias(_Felt,float4(felt,0,2.4)).g;
                float4 fibre=tex2D(_Grain,uv*float2(14,7.875));
                float height=saturate(.55+.62*(nap-local)/max(.025,local)
                                      +.63*(fibre.r-.5)+.43*(fibre.g-.5));
                float worn=smoothstep(.13,.54,height+.18*(fibre.a-.5));
                float3 ink=lerp(float3(.664,.401,.119),float3(.632,.067,.027),red);
                float exposure=.85+.29*saturate(local*4.5);
                float3 colour=ink*exposure*(.52+.82*height);
                float opacity=mask*(.54+.42*worn);
                colour*=1-.46*rim;
                return float4(opacity*colour,opacity);
            }

            float4 stamp(float2 uv,float2 pixel)
            {
                float2 d=float2(1,-1)*fwidth(uv)*1.05;
                float4 c=tex2D(_MainTex,uv);
                float border=saturate(c.a-tex2D(_MainTex,uv-d).a);
                float4 ink=transfer(pixel,c.a,border,_Style>1.5);
                ink.rgb*=lerp(c.rgb,1,.68);
                return ink;
            }

            float4 rule(float2 uv,float2 pixel)
            {
                // Short tapered foil impressions frame the resource group.
                float2 p=(uv-.5)*float2(1920,90);
                float x=abs(p.x)-254;
                float y=abs(p.y);
                if(x < -6 || x>103 || y>6) return 0;
                float a=1-smoothstep(.21,.92,y+.004*x);
                float hair=a*smoothstep(2,9,x)*(1-smoothstep(47,102,x));
                float leaf=1-smoothstep(3.3,4.35,abs(x)+1.23*y);
                float split=1-smoothstep(.2,.72,y);
                float mask=max(hair,leaf*(1-.65*split));
                return transfer(pixel,mask*.65,0,0);
            }
            float4 Frag(Data i) : SV_Target
            {
                float4 c;
                if (_Style>2.5) c=prop(i.uv-.5);
                else if (_Style>.5) c=stamp(i.uv,i.pos.xy);
                else c=rule(i.uv,i.pos.xy);
                return c*float4(i.tint.rgb,1)*i.tint.a;
            }
            ENDCG
        }
    }
}