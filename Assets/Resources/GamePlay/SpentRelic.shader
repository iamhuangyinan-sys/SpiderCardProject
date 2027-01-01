Shader "SpiderCard/UI/SpentRelic"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _StencilComp ("Stencil comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil operation", Float) = 0
        _StencilWriteMask ("Stencil write mask", Float) = 255
        _StencilReadMask ("Stencil read mask", Float) = 255
        _ColorMask ("Color mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _ClipRect;
            struct Data
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 tint : COLOR;
            };
            Data Vert(float4 p : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Data o;
                o.pos = UnityObjectToClipPos(p);
                o.local = p.xy;
                o.uv = uv;
                o.tint = color;
                return o;
            }
            half4 Frag(Data i) : SV_Target
            {
                half4 ink = tex2D(_MainTex, i.uv) * i.tint;
                half gray = Luminance(ink.rgb) * .66h;
                #ifdef UNITY_UI_CLIP_RECT
                    ink.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                return half4(gray, gray, gray, ink.a);
            }
            ENDCG
        }
    }
}
