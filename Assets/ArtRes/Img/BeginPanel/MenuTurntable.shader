Shader "SpiderCard/UI/MenuTurntable"
{
    Properties
    {
        [PerRendererData] _MainTex ("Record player", 2D) = "white" {}
        _Disc ("Spindle UV and groove radii", Vector) = (.4701,.5275,.397,.403)
        [HideInInspector] _Spin ("Cosine, sine, speed", Vector) = (1,0,0,0)
        [HideInInspector] _Controls ("Arm lift, hover, press, play", Vector) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        ZWrite Off Cull Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Disc, _Spin, _Controls;

            struct Data
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Data Vert(float4 pos : POSITION, float2 uv : TEXCOORD0, float4 tint : COLOR)
            {
                Data o;
                o.position = UnityObjectToClipPos(pos);
                o.uv = uv;
                o.color = tint;
                return o;
            }

            // Geometry is in pixels of the original 1254 px artwork, measured from top left.
            // Follow the bend in the brass tube, then narrow from cartridge to needle.
            float ArmMask(float2 pt, float padding)
            {
                float stem = clamp(pt.y - 315, 0, 260);
                float x = 1103 - .00165 * stem * stem - .32 * max(0, pt.y - 575)
                                                        - .30 * max(0, pt.y - 692);
                float width = 22 + 14 * smoothstep(685, 730, pt.y) - 31 * smoothstep(828, 870, pt.y);
                float edge = abs(pt.x - x) - padding;
                return (1 - smoothstep(width - 4, width + 2 + padding, edge)) * smoothstep(248, 274, pt.y)
                     * (1 - smoothstep(892 + padding, 903 + 2 * padding, pt.y));
            }

            float3 LiftArm(float3 rgb, float2 pt, float2 uv)
            {
                // Use the opposite grooves under the moving stylus, preserving the radial highlight.
                float2 d = uv - _Disc.xy;
                float2 opposite = .999 * d + .044 * float2(d.y, -d.x);
                float2 grooves = _Disc.xy - lerp(float2(d.x, -d.y), opposite, smoothstep(535, 640, pt.y));
                // The brass mount and the band of walnut behind the arm are outside the disc.
                float2 baseUV = float2(uv.x - .04, uv.y);
                float2 woodUV = float2(.916 + .32 * (uv.x - .88), uv.y - .06);
                float3 underArm = lerp(tex2D(_MainTex, baseUV).rgb, tex2D(_MainTex, woodUV).rgb, smoothstep(298, 323, pt.y));
                float outside = smoothstep(1.003, 1.022, length(d / _Disc.zw));
                float3 vinyl = lerp(tex2D(_MainTex, grooves).rgb, underArm, outside);
                float tip = smoothstep(620, 770, pt.y);
                float blend = ArmMask(pt, 14 + 26 * tip);
                rgb = lerp(rgb, vinyl * (1 - .38 * tip), blend);

                float2 pivot = float2(1103, 215);
                float2 v = pt - pivot;
                float angle = .265 * _Controls.x;
                float2 src = pivot + v * cos(angle) + float2(-v.y, v.x) * sin(angle);
                float3 brass = tex2D(_MainTex, float2(src.x, 1254 - src.y) / 1254).rgb;
                float shadow = ArmMask(src - float2(9, 13), 2);
                rgb *= 1 - shadow * .46;
                return lerp(rgb, brass, ArmMask(src, 0));
            }

            float3 SwitchLight(float3 rgb, float2 pt)
            {
                float hover = _Controls.y, press = _Controls.z, playing = _Controls.w;
                float lamp = length(pt - float2(1087, 1029));
                rgb *= 1 - .83 * (1 - playing) * (1 - smoothstep(20, 28, lamp));
                rgb += float3(.22, .09, .01) * playing * exp2(-.0007 * lamp * lamp);

                // A small mark on the brass switch indicates what the next click will do.
                float2 k = (pt - float2(990, 1022)) * (1 + .1 * press);
                float face = 1 - smoothstep(35, 42, length(k));
                float bars = max(abs(abs(k.x) - 9) - 4.5, abs(k.y) - 16);
                float arrow = max(-k.x - 10, .57 * (k.x - 18) + abs(k.y));
                float mark = 1 - smoothstep(-1.5, 1.5, lerp(arrow, bars, playing));
                rgb += float3(.24, .16, .06) * face * hover;
                return rgb * (1 - .85 * hover * mark) * (1 - .33 * face * press);
            }

            float4 Frag(Data i) : SV_Target
            {
                float4 deck = tex2D(_MainTex, i.uv);
                float2 p = (i.uv - _Disc.xy) / _Disc.zw;
                float r = length(p);
                // Inverse sampling spins the label clockwise around the fixed brass spindle.
                float2 q = p * _Spin.x + float2(-p.y, p.x) * _Spin.y;
                float3 label = tex2D(_MainTex, _Disc.xy + q * _Disc.zw).rgb;
                float paper = smoothstep(.054,.09,r) * (1 - smoothstep(.353,.377,r));
                float3 rgb = lerp(deck.rgb, label, paper);

                // Keep the window reflection still. A faint secondary sheen follows the grooves.
                float ring = smoothstep(.404,.47,r) * (1 - smoothstep(.9,.967,r));
                float arm = smoothstep(.43,.52,p.x) * (1 - smoothstep(.22,.32,p.y));
                float2 dir = q / max(.001,r);
                float sweep = dir.y + .085 * r;
                float sheen = exp2(-64 * sweep * sweep) * (.64 + .36 * dir.x);
                float grain = .79 + .21 * sin(288*r + 2*dir.x);
                rgb += float3(.054,.039,.021) * ring * (1-arm) * sheen * grain * _Spin.z;
                float2 pt = float2(i.uv.x, 1 - i.uv.y) * 1254;
                if (_Controls.x > 0 && pt.x > 710 && pt.y > 220 && pt.y < 990)
                    rgb = lerp(rgb, LiftArm(rgb, pt, i.uv), smoothstep(0, .025, _Controls.x));
                float rim = 1 - smoothstep(.003, .018, abs(r - .342));
                rgb += float3(.2, .13, .047) * (rim + .012 * ring) * _Controls.y;
                rgb = SwitchLight(rgb, pt);
                float alpha = deck.a * i.color.a;
                return float4(rgb * i.color.rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
