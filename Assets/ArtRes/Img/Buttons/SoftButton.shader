Shader "SpiderCard/UI/SoftButton"
{
    Properties
    {
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [PerRendererData] _MainTex ("Image", 2D) = "white" {}
        _Grain ("Leather",2D) = "gray" {}
        [Enum(Plate,0,PlateShade,1,Icon,2,Token,3,TokenShade,4,Diffuse,5)] _Part ("Part",Float) = 0
        _Plate ("Width, height, margin, inset",Vector) = (550,90,24,4)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        // Keep the paper contact shadow inside the scrolling collection.
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        ColorMask [_ColorMask]
        ZWrite Off Cull Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Grain;
            float4 _Plate;
            float _Part;
            struct Data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR; };
            Data Vert(float4 pos:POSITION,float2 uv:TEXCOORD0,float4 tint:COLOR)
            {
                Data o;
                o.pos=UnityObjectToClipPos(pos);
                o.uv=uv;
                o.tint=tint;
                return o;
            }
            float bell(float x) { return exp2(-x*x); }
            float thread(float d,float w) { return 1-smoothstep(w-.47,w+.47,abs(d)); }

            // The original icon alpha forms the bevel of the metal stamp.
            float4 emblem(Data i)
            {
                float2 t=(i.uv-.5)*70;
                float2 delta=.017*float2(-.66,.81);
                float a=tex2D(_MainTex,i.uv).a;
                float top=tex2D(_MainTex,i.uv+delta).a;
                float low=tex2D(_MainTex,i.uv-delta).a;
                float grit=tex2D(_Grain,t/76).r-.5;
                float h=.38+.24*i.uv.y+.15*sin(t.y*.26+.088*t.x)+.23*grit;
                float band=bell((t.y+.27*t.x-7)/6.5);
                float3 gold=lerp(float3(.28,.089,.018),float3(1,.79,.42),h);
                gold+=float3(.31,.29,.17)*band;
                gold*=1+.78*(low-top)+.4*grit;
                float opacity=max(a,.77*top);
                return float4(gold*a,opacity)*i.tint.a;
            }
            // Corner tooling stays inside the existing pair of printed rules.
            float ornament(float2 c)
            {
                float2 q=c-float2(12,12);
                float2 f=float2(max(q.x,q.y),min(q.x,q.y));
                float wing=thread(f.y-1.7*bell((f.x-7)*.29),.51)*smoothstep(2,5,f.x)*(1-smoothstep(10,24,f.x));
                float bud=1-smoothstep(2.45,3.37,abs(q.x)+abs(q.y));
                float arc=thread(length(q-9)-9,.55)*(1-smoothstep(8,9,f.x))*step(.3,f.y);
                return saturate(wing+bud+arc);
            }
            // The graphic's RGB is the light colour. Black leaves only the static tooling.
            // Alpha carries the panel's fade, including when the button is disabled.
            float4 Frag(Data i):SV_Target
            {
                if (_Part>2.5)
                {
                    float r=length(i.uv-.5);
                    if (_Part>4.5)
                        return float4(i.tint.rgb*(.56*bell(r*4.95))*(1-smoothstep(.32,.485,r)),0)*i.tint.a;
                    // Round buttons have transparent padding in their original 256px tiles.
                    // Both layers stretch 1.4 times around the same centre as that tile.
                    float x=r-.310;
                    if (_Part>3.5)
                    {
                        float e=max(x+.012,0);
                        return float4(0,0,0,(.39*bell(e*29)+.61*bell(e*13))*i.tint.a);
                    }
                    float band=.194*bell(x*40)+.091*bell(x*18)+.013*bell(r*2.8);
                    return float4(i.tint.rgb*band*(1-smoothstep(.392,.48,r)),0)*i.tint.a;
                }
                if (_Part>1.5) return emblem(i);
                float2 p=(i.uv-.5)*(_Plate.xy+2*_Plate.z);
                float2 halfSize=_Plate.xy*.5-_Plate.w;
                float2 c=halfSize-abs(p);
                float2 q=10-c;
                float d=length(max(q,0))+min(max(q.x,q.y),0)-10;
                if (_Part>.5)
                {
                    float edge=max(0,d+1.5);
                    float shadow=.34*bell(edge/3.4)+.66*bell(edge/9.6);
                    return float4(0,0,0,shadow*i.tint.a);
                }
                // Diffuse edge lighting. There is no sweep, clock or independent click flash.
                float outside=smoothstep(-.6,.7,d);
                float haze=.154*bell(d/10.4)+.123*bell(d/4.2);
                float warmth=.024+.078*bell(d/7.2);
                float energy=lerp(warmth,haze,outside)+.103*bell(d/2.5);
                float3 glow=i.tint.rgb*energy;
                if (_Plate.x<120) return float4(glow,0)*i.tint.a;

                float4 leather=tex2Dbias(_Grain,float4(p/157,0,-.33));
                float grain=(leather.r-.48)+.38*(leather.g-leather.b);
                float key=saturate(.52+.30*p.y/halfSize.y-.12*p.x/halfSize.x+.42*grain);
                float3 gold=lerp(float3(.29,.095,.017),float3(1,.795,.382),key);
                float tracery=ornament(c)*(.72+.22*key);
                return float4(glow+gold*tracery*(1+.42*grain),tracery)*i.tint.a;
            }
            ENDCG
        }
    }
}