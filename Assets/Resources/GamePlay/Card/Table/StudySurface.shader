Shader "Hidden/SpiderCard/StudySurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Grain ("Nap", 2D) = "gray" {}
        _Surface ("Study", 2D) = "black" {}
        _Extent ("Extent", Float) = 1
        _Screen ("Screen", Float) = 0
        _CanvasCard ("Canvas card", Float) = 0
        [HideInInspector] _PileEye ("Inspection button (center, radius)", Vector) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.CompareFunction)] _DepthTest ("Depth", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Cull Off ZWrite Off ZTest [_DepthTest]
        // The transparent intermediate has already accumulated premultiplied colour.
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options nolightprobe nolightmap
            #pragma multi_compile_local _ CARD_SLICE
            #pragma require 2darray : INSTANCING_ON CARD_SLICE
            sampler2D _Surface, _Grain;
            CBUFFER_START(UnityPerMaterial)
                float _Extent;
                float _Screen;
                float _CanvasCard;
                float4 _PileEye;
                #ifndef UNITY_INSTANCING_ENABLED
                    float _CardSlice;
                    float4 _Light; // pointer in card space, settling time, hover sweep
                    float4 _Pose;  // XY translation relative to the sprite, Z radians, W scale
                    float4 _Feedback; // target, elevation, hover, down
                #endif
            CBUFFER_END
            #if defined(UNITY_INSTANCING_ENABLED) || defined(CARD_SLICE)
                TEXTURE2D_ARRAY(_SurfaceArray);
                SAMPLER(sampler_SurfaceArray);
            #endif
            #ifdef UNITY_INSTANCING_ENABLED
                UNITY_INSTANCING_BUFFER_START(Cards)
                    UNITY_DEFINE_INSTANCED_PROP(float4, _CardPose)
                    UNITY_DEFINE_INSTANCED_PROP(float4, _CardLight)
                    UNITY_DEFINE_INSTANCED_PROP(float4, _CardFeedback)
                    UNITY_DEFINE_INSTANCED_PROP(float4, _CardColor)
                    UNITY_DEFINE_INSTANCED_PROP(float, _CardSlice)
                UNITY_INSTANCING_BUFFER_END(Cards)
                #define _Pose UNITY_ACCESS_INSTANCED_PROP(Cards, _CardPose)
                #define _Light UNITY_ACCESS_INSTANCED_PROP(Cards, _CardLight)
                #define _Feedback UNITY_ACCESS_INSTANCED_PROP(Cards, _CardFeedback)
            #endif
            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 screen : TEXCOORD1;
                half4 tint : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                float3 positionOS = input.positionOS;
                // Full-rect, centre-pivot card sprites. Only the shadow margin grows.
                float2 p = positionOS.xy * (_Extent * (1 + _Pose.w));
                float sn = sin(_Pose.z), cs = cos(_Pose.z);
                p = float2(p.x*cs-p.y*sn,p.x*sn+p.y*cs) + _Pose.xy;
                // A Canvas has already moved and rotated the paper around the grab point.
                if (_CanvasCard>.5) p=positionOS.xy;
                o.positionCS = TransformObjectToHClip(float3(p,positionOS.z));
                // The original board quad stops below the old toolbar. Cover the
                // entire viewport with felt without moving any world or UI hit tests.
                if (_Screen>.5) o.positionCS.xy=sign(positionOS.xy)*o.positionCS.w;
                float4 screen = ComputeScreenPos(o.positionCS);
                o.screen = screen.xy / screen.w;
                o.uv = lerp(input.uv, o.screen, _Screen);
                #ifdef UNITY_INSTANCING_ENABLED
                    o.tint = UNITY_ACCESS_INSTANCED_PROP(Cards, _CardColor);
                #else
                    o.tint = _CanvasCard>.5 ? input.color : lerp(input.color * unity_SpriteColor, half4(1,1,1,1), _Screen);
                #endif
                return o;
            }
            // Window mullions and soft leaf shadows drift across one shared light field.
            float windowLight(float2 uv, float t)
            {
                float y=1-uv.y;
                float x=(uv.x-.46*y)/(1+.24*y);
                x+=.015*sin(t*.73+y*.92)+.007*sin(t*1.34-y);
                float soft=exp2(-29*(x-.101)*(x-.101));
                float bars=smoothstep(.005,.046,abs(x-.088))*smoothstep(.002,.016,abs(x-.202));
                float blade=exp2(-1540*(x-.039)*(x-.039))+.62*exp2(-540*(x-.177)*(x-.177));
                float leaves=.78+.14*sin(41*x+t*1.6+2*sin(6*x-t*.69))+.08*cos(103*x-.93*t);
                return soft*(.36+.51*bars+blade)*leaves*(1-.56*y);
            }

            float3 seed(float2 cell)
            {
                float3 p=frac(cell.xyx*float3(.1031,.1030,.0973));
                p+=dot(p,p.yxz+33.33);
                return frac((p.xxy+p.yzz)*p.zyx);
            }

            // Each mote has a stable cell and a different trajectory. The margin
            // inside the cell exceeds the defocus radius, so no wrapping at the edge.
            float dust(float2 uv, float t, float count, float radius)
            {
                float2 cell=uv*float2(1.778,1)*count+float2(-.054,-.072)*t;
                float3 id=seed(floor(cell));
                float2 center=.27+.46*id.xy+.14*sin(6.28*id.yz+t*(.52+.65*id.zx));
                float2 p=(frac(cell)-center)*(1080/count)/(radius*(.54+.76*id.z));
                float d=dot(p,p);
                float pulse=.60+.40*sin(t*(.56+.58*id.y)+id.x*38);
                return (.13*exp2(-.18*d)+.88*exp2(-1.33*d))*pulse*smoothstep(.36,.88,id.x);
            }

            // Contact expels a thin veil of air along the leading edge. Its
            // density falls away independently at either corner as the paper settles.
            float paperWake(float2 p, float edge, float age, float grain)
            {
                float side=p.x/70;
                float outside=smoothstep(-1.2,1.7,edge);
                float spread=1-exp2(-4.4*age);
                float fold=sin(side*6+age*2.8)+.54*sin(side*13-age*3.3);
                float v=(edge-(1+spread*(7+3*fold)+1.8*(grain-.5)))/(1.8+4.3*age);
                float a=side+.58-.19*age;
                float b=side-.75-.16*age;
                float trails=exp2(-8*a*a)+.58*exp2(-17*b*b);
                float hem=smoothstep(78,96,-p.y)*(1-smoothstep(106,120,-p.y));
                return outside*hem*trails*exp2(-v*v)*(.43+.85*grain);
            }

            // Torn, turning slivers of leaf. Each flight starts at the paper edge,
            // stays inside the shadow gutter and fades before reaching the quad boundary.
            float slip(float2 p, float age, float2 origin, float2 travel, float phase, float size)
            {
                float t=saturate((age-phase*.12)*(1.05+phase*.37));
                float flight=t*(2-t);
                float2 c=origin+travel*flight;
                c.y+=t*(1-t)*(9+13*phase);
                float2 v=p-c;
                float angle=phase*8+t*(2+phase*3);
                float2 axis=float2(cos(angle),sin(angle));
                float2 local=float2(dot(v,axis),dot(v,float2(-axis.y,axis.x)));
                float turn=abs(sin(t*7+phase*11));
                local.y+=.06*local.x*local.x;
                float cut=abs(local.x)/size+abs(local.y)/(.44+.76*turn);
                float glint=1-smoothstep(.44,1.68,cut);
                float air=exp2(-dot(v,v)*.13);
                float fade=smoothstep(0,.075,t)*(1-smoothstep(.32,1,t));
                return fade*(glint*(.40+.94*turn)+air*.17);
            }

            float landingLeaf(float2 p, float age)
            {
                float light=0;
                if (p.y < -82)
                {
                    light+=slip(p,age,float2(-58,-95),float2(-13,-18),.21,3.9);
                    light+=slip(p,age,float2(-39,-95),float2(6,-24),.69,2.6);
                    light+=slip(p,age,float2(42,-95),float2(14,-19),.95,4.3);
                    light+=slip(p,age,float2(55,-95),float2(10,-12),.06,2.4);
                }
                if (abs(p.x)>64)
                {
                    light+=slip(p,age,float2(-70,-78),float2(-15,16),.45,3.4);
                    light+=slip(p,age,float2(-70,-44),float2(-11,8),.84,2.3);
                    light+=slip(p,age,float2(70,-66),float2(15,12),.27,3.9);
                }
                return light;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // A card is minified about 2.6x at 1080p. Keep ink details in the mip blend.
                #ifdef UNITY_INSTANCING_ENABLED
                    UNITY_SETUP_INSTANCE_ID(i);
                    float slice = UNITY_ACCESS_INSTANCED_PROP(Cards, _CardSlice);
                    half4 col = SAMPLE_TEXTURE2D_ARRAY_BIAS(_SurfaceArray, sampler_SurfaceArray, i.uv, slice, -.55);
                #elif defined(CARD_SLICE)
                    half4 col = SAMPLE_TEXTURE2D_ARRAY_BIAS(_SurfaceArray, sampler_SurfaceArray, i.uv, _CardSlice, -.55);
                #else
                    half4 col=tex2Dbias(_Surface,float4(i.uv,0,-.55*(1-_Screen)));
                #endif
                float t=_Time.y;
                float sun=windowLight(i.screen,t);
                float3 warm=float3(1,.81,.49);
                if (_Screen>.5)
                {
                    float2 uv=i.screen;
                    float inside=smoothstep(.006,.055,min(min(uv.x,1-uv.x)*1.78,min(uv.y,1-uv.y)));
                    float shafts=sun*inside;
                    col.rgb*=1+float3(.48,.36,.22)*shafts;
                    col.rgb+=float3(.024,.019,.009)*shafts;
                    float air=dust(uv,t*.83,8.2,1.32)+.22*dust(uv+.71,t*.68,5.6,2.95);
                    col.rgb+=warm*air*(.009+.88*shafts)*inside;
                }
                else
                {
                    float2 q=(i.uv-.5)*_Extent;
                    float2 p=q*float2(140,190);
                    float2 d=abs(p)-float2(62,87);
                    float edge=length(max(d,0))+min(max(d.x,d.y),0)-8;
                    float hover=_Feedback.z, lift=_Feedback.y, target=abs(_Feedback.x);
                    float touch=saturate(hover+lift);
                    col.rgb*=1+sun*float3(.084,.071,.044)-.18*_Feedback.w;
                    if (touch+target+_Light.z>0)
                    {
                        // A curved satin reflection. Tilt, contact and elevation change
                        // its incidence, while printed corners keep their ink density.
                        float4 grain=tex2D(_Grain,q*.59+.5);
                        float4 printColour=col;
                        float u=dot(q,float2(.91,-.54))+.18*q.y*q.y;
                        u+=.11*(grain.g-.5)+.043*(grain.a-.5)+_Pose.z*3.9;
                        u-=dot(_Light.xy,float2(.62,-.43))*(1-.74*lift);
                        u+=.43*_Light.w-.07*lift;
                        float wrap=exp2(-12*u*u)+.31*exp2(-73*(u+.105)*(u+.105));
                        float ink=.16+.84*smoothstep(.012,.27,col.g);
                        float face=col.a*smoothstep(.2,4,-edge);
                        float gleam=wrap*(.72+.56*grain.r)*ink*face;
                        float headroom=1-.79*smoothstep(.44,1,max(col.r,col.g));
                        col.rgb+=float3(1,.922,.765)*gleam*headroom*(.156*hover+.204*lift);
                        col.rgb*=1+.024*touch;
                        float landing=saturate(_Light.z);
                        float rest=1-landing;
                        float3 tint=_Feedback.x<0 ? float3(1,.105,.044) : float3(1,.65,.22);
                        float edgeLight=.9*target+.44*hover+.26*lift;
                        float border=saturate(edgeLight*exp2(-.69*abs(edge+1.35)));
                        col.rgb=lerp(col.rgb,tint,border);
                        col.a=max(col.a,border);
                        float halo=saturate((.3*target+.088*hover+.047*lift)*exp2(-.28*abs(edge)));
                        col.rgb+=tint*halo;
                        // The card edge and reflection pass under the inspection button.
                        if (_PileEye.z>0)
                        {
                            float distanceToRim=length(p-_PileEye.xy)-_PileEye.z;
                            col=lerp(printColour,col,smoothstep(-.8,2.6,distanceToRim));
                        }
                        UNITY_BRANCH if (landing>0)
                        {
                            float impact=smoothstep(0,.095,rest)*landing*landing;
                            float ao=exp2(-.42*abs(edge-1))*impact*smoothstep(-2,1,edge);
                            col.a+=.40*ao*(1-col.a);
                            float haze=paperWake(p,edge,rest,grain.r);
                            col.rgb+=float3(.123,.091,.046)*haze*impact;
                            UNITY_BRANCH if (edge>-.5)
                                col.rgb+=float3(1,.66,.23)*landingLeaf(p,rest)*smoothstep(-.5,1.5,edge);
                            // A fast, grazing change of reflection follows the flex.
                            float bow=q.y+.12*q.x-.24+.62*rest;
                            col.rgb+=float3(.072,.059,.041)*ink*face*impact*exp2(-14*bow*bow);
                        }
                    }
                }
                return col * half4(i.tint.rgb,1) * i.tint.a;
            }
            ENDHLSL
        }
    }
}
