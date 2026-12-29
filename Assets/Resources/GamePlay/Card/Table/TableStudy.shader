Shader "Hidden/SpiderCard/TableStudy"
{
    Properties
    {
        _Grain ("Leather relief", 2D) = "gray" {}
        _Stamps ("Gilt dies", 2D) = "black" {}
        _Felt ("Table", 2D) = "white" {}
        _Back ("Engraving", 2D) = "white" {}
        _Emblems ("Special plates", 2D) = "white" {}
        _Court ("Court plates", 2D) = "white" {}
        _Ink ("Pips or icon", 2D) = "white" {}
        _Symbol ("Suit", 2D) = "white" {}
        _Index ("Value", 2D) = "white" {}
    }
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            sampler2D _Felt, _Back, _Court, _Emblems, _Ink, _Symbol, _Index;
            float4 _CourtFit, _CornerFit, _Layout, _Tint, _Motion, _Style, _Box;
            int _Layer;
            float4 _State;  // poison, destroy, container, sunk
            float _StudyTime, _Gilding;


            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 table : TEXCOORD1;
                nointerpolation float4 particleTint : TEXCOORD2;
                nointerpolation float particleLayer : TEXCOORD3;
            };
            Varyings Vert(float4 pos : POSITION, float2 uv : TEXCOORD0, float2 table : TEXCOORD1,
                          float3 rgb : TEXCOORD2, float2 alphaLayer : TEXCOORD3)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(pos);
                o.uv = uv;
                o.table = table;
                // EdgeParticles batches the halo, drop and spark in their original draw order.
                o.particleTint = _Layer == 16 ? float4(rgb,alphaLayer.x) : _Tint;
                o.particleLayer = _Layer == 16 ? alphaLayer.y : _Layer;
                return o;
            }

            // Coordinates throughout the study are measured from the upper left.
            float2 toTex(float2 p) { return float2(p.x, 1.0 - p.y); }
            float noise(float2 p)
            {
                float3 s = frac(p.xyx * float3(.1031,.1030,.0973));
                s += dot(s, s.yzx + 33.33);
                return frac((s.x + s.y) * s.z);
            }
            float edge(float2 p, float2 halfSize, float r)
            {
                float2 d = abs(p) - halfSize + r;
                return length(max(d,0)) + min(max(d.x,d.y),0) - r;
            }
            float maskAt(sampler2D tex, float2 uv, float2 center, float2 extent)
            {
                float2 p = (uv - center) / extent + .5;
                return tex2Dbias(tex,float4(toTex(p),0,-.5)).a * step(max(abs(p.x-.5),abs(p.y-.5)),.5);
            }

            // Broken capillary fronts fixed to the fibres. Only the very edge moves.
            float fibre(float2 p)
            {
                float2 k = floor(p), a = frac(p);
                a = a*a*(3-2*a);
                return lerp(lerp(noise(k),noise(k+float2(1,0)),a.x),
                            lerp(noise(k+float2(0,1)),noise(k+1),a.x),a.y);
            }

            #include "StudyFinish.cginc"

            float3 conditionInk(float3 paper, float2 uv, float inset, float cover)
            {
                float phase = _StudyTime;
                float2 px = uv*float2(140,190);
                float n = .52*fibre(px*.078)+.27*fibre(px*.235)+.15*fibre(px*.67)+.06*noise(floor(px*1.7));
                float protect = (1-smoothstep(.15,.30,uv.x))*(1-smoothstep(.26,.38,uv.y));
                protect += smoothstep(.70,.85,uv.x)*smoothstep(.64,.77,uv.y);
                float pigment = saturate(paper.g*2.4)*(1-cover);
                float bleed = (n-.49)*13;
                if (_State.x > 0)
                {
                    float held = saturate((_State.x-.62)*2.63);
                    float pool = exp2(-dot((uv-float2(1,.19))*float2(4,3.5),(uv-float2(1,.19))*float2(4,3.5)));
                    float pulse = .5+.5*sin(phase*2.15+uv.y*4.9);
                    float pool2 = exp2(-dot((uv-float2(.06,.95))*3.6,(uv-float2(.06,.95))*3.6));
                    float depth = 4+16*pool+12*pool2+4*held+2*pulse;
                    float d = inset + bleed - depth;
                    float wash = 1-smoothstep(-6,8,d);
                    float tide = exp2(-abs(d+.7)*.88);
                    float stain = saturate(.9*wash+.45*tide+.18*(1-smoothstep(0,14,d)));
                    float dark = saturate(.27+.72*wash + .36*(n-.5));
                    float3 malachite = lerp(float3(.56,.78,.16),float3(.009,.113,.033),dark);
                    float vein = exp2(-1.1*abs(d+4.2+1.7*sin(px.y*.18+1.9*phase)));
                    malachite += float3(.31,.60,.036)*(vein*.85+tide*.49)*(.40+.6*pulse);
                    float edgeBand = 1-smoothstep(2,5,inset);
                    float amount = max(stain*(1-.83*protect),edgeBand*.80);
                    paper = lerp(paper,malachite,amount*pigment*lerp(.84,1.0,held));
                    float glint = exp2(-1.7*abs(inset-2.1));
                    float wave = pow(saturate(.5+.5*cos(phase*1.81+dot(uv,float2(6.1,5.4)))),7);
                    paper += float3(.47,.81,.062)*glint*(.23+wave)*(.49+.51*held);
                }
                if (_State.y > 0)
                {
                    // Burnt paper, lit embers and a fine ash crest at the torn edge.
                    float charDepth = 1.6+11*uv.x*pow(1-uv.y,5)+13*pow(uv.y,5)*(1-uv.x);
                    float scorch = inset - charDepth + bleed*.78;
                    float heat = .42+.58*pow(.5+.5*sin(phase*3.58+17*n),3);
                    float3 ink = lerp(float3(.052,.018,.006),float3(.65,.31,.054),smoothstep(-2,4,scorch));
                    ink += float3(1,.19,.016)*heat*exp2(-abs(scorch+1)*1.37);
                    paper = lerp(paper,ink,(1-smoothstep(-2,6,scorch))*pigment*(1-.73*protect));
                }
                if (_State.w > 0)
                {
                    float h = 1-uv.y+.016*sin(px.x*.102+phase*1.4)+bleed*.004;
                    float3 indigo = lerp(float3(.014,.063,.14),float3(.51,.71,.77),smoothstep(0,.20,h));
                    float crest = exp2(-abs(h-.127)*126);
                    paper = lerp(paper,indigo,(1-smoothstep(0,.245,h))*pigment*(1-.84*protect));
                    paper += float3(.22,.33,.37)*crest*pigment*(1-protect);
                }
                if (_State.z > 0)
                {
                    float cornerWeight = smoothstep(.26,.46,abs(uv.x-.5))*smoothstep(.16,.41,abs(uv.y-.5));
                    float lineA = 1-smoothstep(.32,.98,abs(inset-3.7));
                    float lineB = 1-smoothstep(.17,.88,abs(inset-6.2));
                    float shine = pow(.5+.5*cos(phase*1.84 + uv.y*7 - uv.x*4),6);
                    float3 brass = float3(.49,.252,.043)+shine*float3(.21,.17,.06);
                    paper = lerp(paper,brass,(lineA+lineB*cornerWeight)*(1-cover));
                }
                return paper;
            }

            // The original alpha is the print plate. Gold collects in short irregular
            // runs along its contour. Fibre coordinates stay fixed to the lifted paper.
            float3 pipPrint(float2 uv, float3 dye)
            {
                const float extent = .933;
                float centerY = _Layout.x > 0 ? .55 : .505;
                float2 q = (uv-.5)/extent + float2(.5,centerY);
                float2 tc = toTex(q);
                float2 px = uv * float2(140,190);
                float2 dx = float2(1.0/140,0) / extent;
                float2 dy = float2(0,1.0/190) / extent;
                float grain = fibre(px*float2(1.13,2.63));
                float tooth = fibre(px*.81);
                float broken = .69*fibre(px*.139 + _Style.xw) + .19*tooth + .12*grain;
                float coverage = smoothstep(.368,.575,broken);
                float breadth = .34+.31*tooth+.31*(grain-.5);
                float a = tex2Dbias(_Ink,float4(tc,0,-.67)).a;
                float4 borders = float4(
                    tex2Dbias(_Ink,float4(tc+dx*breadth,0,-.47)).a,
                    tex2Dbias(_Ink,float4(tc-dx*breadth,0,-.47)).a,
                    tex2Dbias(_Ink,float4(tc+dy*breadth,0,-.47)).a,
                    tex2Dbias(_Ink,float4(tc-dy*breadth,0,-.47)).a);
                float outer = max(max(borders.x,borders.y),max(borders.z,borders.w));
                float inner = min(min(borders.x,borders.y),min(borders.z,borders.w));
                float contact = saturate(outer-inner);
                float specks = tex2Dbias(_Ink,float4(tc,0,1.48)).a;
                float wick = smoothstep(.62,.84,grain) * saturate(3*specks) * (1-a);
                float3 ink = lerp(1,inkFinish(dye,px,a,borders.y-borders.x+borders.z-borders.w,_Patina),a);
                float3 gold = brass(.25+.57*grain+.11*tooth,grain);
                float amount = coverage*(contact*(1-.15*a)+.39*wick);
                return lerp(ink,gold,saturate(amount)*_Gilding);
            }

            float4 printFace(float2 uv)
            {
                float4 result = float4(1,1,1,0);
                // A blank face carries the deck's fine web as a shallow paper impression.
                // Suppress the border and do not sample a suit, court or skill illustration.
                if (_Layout.x < 0)
                {
                    float2 p = (uv - float2(.5,.52))*1.45;
                    float fade = 1-smoothstep(.333,.464,length(p*float2(1,1.35714)));
                    float2 q = toTex(p + float2(.5,.491));
                    float grain = tex2Dbias(_Back,float4(saturate(q),0,-.3)).r;
                    float rim = tex2Dbias(_Back,float4(saturate(q + float2(.005,-.004)),0,-.3)).r;
                    float wash = saturate(grain*1.43);
                    float3 relief = (rim-grain)*float3(.21,.20,.17) - wash*float3(.23,.31,.39);
                    result = float4(1.0 + relief*fade,0);
                }
                else if (_Layout.x >= 2)
                {
                    float slot = _Layout.x-2;
                    float2 tile = float2(fmod(slot,2),floor(slot*.5));
                    float side = slot == 0 ? .833 : .914;
                    float2 local = (uv - float2(.5,slot == 0 ? .612 : .629))*float2(1,1.35714)/side + .5;
                    float3 art = tex2Dbias(_Emblems,float4(toTex((tile+clamp(local,.012,.988))*.5),0,-.32)).rgb;
                    result = float4(lerp(1.0,art,step(max(abs(local.x-.5),abs(local.y-.5)),.488)),0);
                }
                else
                {
                    float2 q = uv.y > .5 ? 1.0 - uv : uv;
                    // Special cards reserve the first 60/190 of the paper for game information.
                    if (_Layout.x > 0) uv = (uv - float2(.5,.586))*float2(1.14,1.14)+.5;
                    float rank = _Style.x;
                    // Only the top-left index follows the space available in a long column.
                    float4 fit = uv.y <= .5 && _CornerFit.x > 0 ? _CornerFit : float4(1,.106,.14,.249);
                    float2 indexPos = float2(.14,fit.y);
                    float2 suitPos = fit.zw;
                    float2 st = float2(rank == 10 ? .268 : .227, .169)*fit.x;
                    float2 iconSize = float2(.159,.118)*fit.x;
                    float glyph = maskAt(_Index, q, indexPos, st);
                    float suit = maskAt(_Symbol, q, suitPos, iconSize);
                    float corner = max(glyph,suit);
                    float2 delta = float2(.46/140,.57/190)*(uv.y>.5 ? -1 : 1);
                    float high = max(maskAt(_Index,q+delta,indexPos,st),
                                     maskAt(_Symbol,q+delta,suitPos,iconSize));
                    float low = max(maskAt(_Index,q-delta,indexPos,st),
                                    maskAt(_Symbol,q-delta,suitPos,iconSize));
                    float3 pigment = lerp(float3(.009,.013,.017),float3(.51,.013,.026),_Style.y);
                    float3 ink = 1;
                    if (_Layout.x > 0)
                    {
                        corner = 0;
                        pigment = _Layout.yzw;
                    }
                    if (rank > 10 || rank == 1)
                    {
                        // StudyPainter binds the current suit. Rank selects the quadrant.
                        float2 tile = float2(rank == 12 || rank == 1, rank == 11 || rank == 1);
                        float side = _CourtFit.z;
                        if (_Layout.x > 0) side *= .91;
                        // The original heart king faces left. Mirror only his ink, never the indices.
                        float facing = _Style.w == 2 && rank == 13 ? -1 : 1;
                        float2 local = (uv - .5) * float2(facing,1.35714) / side + _CourtFit.xy;
                        float2 coord = (clamp(local,.008,.992) + tile) * .5;
                        float3 plate = tex2Dbias(_Court,float4(toTex(coord),0,-.29)).rgb;
                        ink = lerp(1.0,plate,step(max(abs(local.x-.5),abs(local.y-.5)),.492));
                    }
                    else
                    {
                        ink = pipPrint(uv,pigment);
                    }
                    float3 mark = inkFinish(pigment,uv*float2(140,190),corner,high-low,_Patina);
                    result = float4(lerp(ink,mark,corner),corner);
                }
                return result;
            }
            // Sample the unprinted part of the felt for both the table and reflected light.
            float2 clothUV(float2 q) { return toTex(.5+(q-.5)*float2(.906,.832)); }

            float4 card(Varyings i)
            {
                float2 p = (i.uv - .5) * _Box.xy;
                float2 halfSize = .5 * _Box.xy;
                float d = edge(p, halfSize, 8);
                float aa = max(.4,.6*fwidth(d));
                float thickness = 1.28 + .63*_Motion.x;
                float cut = edge(p - float2(.32,thickness), halfSize, 8);
                float alpha = 1 - smoothstep(-aa,aa,min(cut,d));
                float2 uv = i.uv;
                float corner = 0;
                float3 paper = float3(.97,.932,.837);
                float3 baseColor;
                if (_Style.x == 0)
                {
                    float2 xy = (uv - .5) / float2(.942,.958) + .5;
                    float3 engraved = tex2D(_Back,toTex(saturate(xy))).rgb;
                    float border = smoothstep(.495,.50,max(abs(xy.x-.5),abs(xy.y-.5)));
                    baseColor = lerp(engraved,paper,border);
                }
                else
                {
                    float4 face = printFace(uv);
                    baseColor = face.rgb*paper;
                    corner = face.a;
                }

                // Low-frequency light comes from the same patch of felt beneath the card.
                float3 lightMap = tex2Dlod(_Felt,float4(clothUV(saturate(i.table)),0,5)).rgb;
                float band = i.table.x - .39*i.table.y;
                float sun = saturate((lightMap.g - .021) * 4.1 + .19*exp2(-24*(band-.15)*(band-.15)));
                float3 diffuse = lerp(float3(.776,.779,.786),float3(1.085,1.048,.956),sun);
                float grain = noise(floor(uv * float2(228,310))) - .5;
                diffuse += .034*grain + .015*_Motion.x + .042*(.5-uv.y) - .036*(uv.x-.5);

                float4 leather = grainAt(uv*float2(140,190)+_Style.xw*float2(39.82,17.41)+_Layout.x*13);
                // A softly lit hide scatters light across a broad area. The pores
                // perturb the lobe without picking up individual bright glints.
                float2 slope = leather.gb-.5;
                float u = dot(uv-.5,float2(.895,.47)) + .41*(i.table.x-.48);
                u += dot(_Motion.yz,float2(.65,.37)) + .55 - .67*_Motion.x + _Rake;
                u += .085*dot(slope,float2(1,.64)) + .025*(leather.a-.5) + .006*grain;
                float wrap = exp2(-6.8*u*u);
                float nap = saturate(.49+.38*leather.r+.23*slope.x+.14*slope.y);
                float facing = saturate(.37+.29*wrap+.10*sun);
                baseColor = patinate(baseColor,uv,leather,-d,facing,corner);
                float reflectance = (.19 + .81*smoothstep(.015,.39,baseColor.g)) * (1-.82*corner);
                float emphasis = saturate(_Motion.x + abs(_Rake));
                float sheen = (.043+.055*emphasis)*wrap*(.57+.52*nap);
                float3 lit = baseColor*diffuse + float3(1,.93,.81)*sheen*reflectance*_Style.z;
                if (_Style.x != 0 && any(_State > 0))
                    lit = conditionInk(lit,uv,-d,corner);
                float rim = saturate(1.0 + d/1.7);
                float highlight = saturate(.45 - .6*p.x/halfSize.x - .8*p.y/halfSize.y);
                lit = lerp(lit,lerp(lit*.64,lit+.094,highlight),rim);
                lit = lerp(lit, float3(.285,.193,.107),smoothstep(-aa,aa,d));
                return float4(lit,alpha);
            }
            // The die leaves gold only on the tips of the nap. Voids and wear
            // interrupt the outline, with no specular lip on either side.
            float3 leafAt(float2 p, float light)
            {
                float4 nap=grainAt(p*1.38);
                float tooth=saturate(.42+.87*(nap.r-.48)+.53*(nap.g-.5)+.28*(nap.a-.48));
                float wear=smoothstep(.14,.72,.62*tooth+.38*fibre(p*.71));
                return lerp(float3(.225,.117,.035),float3(.733,.448,.128),wear)*(.8+.31*light);
            }
            // Recessed leather pockets, burnished edges and a blind-stamped pair of cards.
            float4 well(float2 p, float2 size, float type)
            {
                float2 h=size*.5;
                float d=edge(p,h-1,9);
                float4 g=grainAt(p*1.8);
                float light=saturate(.48-p.y/size.y*.65-p.x/size.x*.47+.20*(g.r-.5));
                float3 trim=leafAt(p,light);
                float side=step(.5,type);
                float rim=outline(d+1.3,.83,.62);
                float recess=exp2(-.18*abs(d+2));
                float3 fill=float3(.005,.024,.018)*(.62+.61*g.r+.23*g.a)*(1-.67*recess);
                float thread=outline(d+6,.46,.57)*(.24+.68*smoothstep(-.42,.24,sin((p.x-p.y)*1.03)));
                fill=lerp(fill,trim,.88*rim+.29*thread*side);
                float2 z=float2(abs(p.x),abs(p.y))-(h-12.4);
                fill=lerp(fill,trim,outline(abs(z.x)+abs(z.y)-3.2,.82,.65)*side);
                float2 q=mul(float2x2(.962,-.273,.273,.962),p+float2(5,3));
                float a=edge(q,float2(11,15),2.4);
                float b=edge(p-float2(5,3),float2(11,15),2.4);
                float gem=abs(p.x-5)+.72*abs(p.y-3);
                float mark=max(outline(a,.98,.65)*step(1.6,b),outline(b,.98,.65));
                mark=max(mark,1-smoothstep(3.4,4.4,gem));
                if(type>1.5) mark=outline(abs(p.x)+abs(p.y)-14,1,.8)+outline(abs(p.x)+abs(p.y)-8,.68,.7);
                fill=lerp(fill,trim,mark*.89*side);
                float alpha=lerp(.33,.64,side)+.19*rim;
                return float4(fill,alpha*(1-smoothstep(-.7,.7,d)));
            }
            float4 plaque(float2 p,float2 size)
            {
                float d=edge(p,size*.5-1,12);
                float light=saturate(.54-.78*p.y/size.y-.47*p.x/size.x);
                float3 gilt=leafAt(p,light);
                float3 body=lerp(float3(.003,.012,.011),float3(.03,.082,.068),light);
                body*=.8+.38*grainAt(p).r;
                body=lerp(body,gilt,outline(d+1.4,1,.65)+.41*outline(d+4,.42,.55));
                body=lerp(body,gilt,1-smoothstep(1.3,2.35,length(float2(abs(p.x)-size.x*.5+9,p.y))));
                return float4(body,1-smoothstep(-.7,.7,d));
            }
            // A gilt eye on the same enamel button used in the UI. Keep the rim fixed
            // while giving the small central engraving more of the available space.
            float4 pileEye(float2 p,float hot)
            {
                float2 q=p/(70+2*hot);
                float radius=length(q);
                q*=lerp(.795,1,smoothstep(.285,.404,radius));
                float2 uv=float2(.5,.25)+.25*toTex(clamp(.5+q,.006,.994));
                float4 token=tex2Dbias(_Ink,float4(uv,0,-.57));
                token.a*=1-smoothstep(.468,.491,radius);
                token.rgb*=1+.14*hot;

                // Same two falloffs as SoftButton's round controls. Composite into
                // the stack print so the halo and its contact shadow move with it.
                float d=radius/1.4-.310;
                float band=.194*exp2(-1600*d*d)+.091*exp2(-324*d*d);
                float glow=hot*band*2.6*(1-smoothstep(.55,.65,radius));
                float cast=max(0,length(q-float2(.009,.031))-.421);
                float shadow=.71*exp2(-208*cast*cast);
                float behind=glow+(1-glow)*shadow;
                float a=token.a+(1-token.a)*behind;
                float3 rgb=token.rgb*token.a+(1-token.a)*glow*float3(1,.49,.106);
                return float4(rgb/max(a,.0001),a);
            }
            float4 Frag(Varyings i) : SV_Target
            {
                float2 xy = (i.uv - .5)*_Box.xy;
                if (_Layer == 0)
                {
                    float3 felt = tex2D(_Felt,clothUV(i.uv)).rgb;
                    float green = smoothstep(.002,.026,felt.g-felt.r);
                    felt = lerp(felt, float3(.41*felt.r+.004, .86*felt.g+.006,
                                    felt.b+.375*felt.g+.005),green);
                    float grain = noise(floor(i.uv * float2(1800,1012))) - .5;
                    float band = i.table.x-.39*i.table.y;
                    float pool = exp2(-27*(band-.15)*(band-.15));
                    float3 key = float3(.72,.35,.105) * pool * green;
                    felt *= 1+grain*.079+key;

                    // A quiet, turned leather edge. Keep the corner scrollwork on
                    // the source sheet outside the playing surface and the HUD.
                    float inset = -edge(xy,_Box.xy*.5-10.5,22);
                    float2 railUV = toTex(i.uv);
                    float3 hide = tex2D(_Felt,railUV).rgb;
                    float bevel = .48+.49*smoothstep(-8,-2,inset);
                    float recess = exp2(-.35*abs(inset+.52));
                    float3 welt = hide*float3(.84,.91,.94)*bevel*(1-.87*recess);
                    welt += float3(.026,.013,.006)*outline(inset+2.5,.51,.72);
                    float topShade = 1-.34*exp2(-.019*max(i.uv.y*810-12,0));
                    felt *= topShade*(1-.62*exp2(-.187*max(inset,0)));
                    return float4(lerp(welt,felt,smoothstep(-.64,.64,inset)),1);
                }
                if (_Layer == 1) return card(i);
                if (_Layer == 11) return well(xy,_Box.xy,_Box.z);
                if (_Layer == 12) return plaque(xy,_Box.xy);
                if (_Layer == 13) return pileEye(xy,_Box.z);
                if (_Layer == 14)
                {
                    float d=edge(xy,_Box.xy*.5,8);
                    float3 leaf=lerp(float3(.106,.057,.024),float3(.58,.390,.184),_Box.z);
                    return float4(leaf,1-smoothstep(-.5,.5,d));
                }

                if (_Layer == 2)
                {
                    float dist = edge(xy, .5*_Box.xy, 8);
                    float penumbra = _Box.z;
                    float opacity = 1-smoothstep(-1.42*penumbra, 1.59*penumbra,dist);
                    return float4(_Tint.rgb,_Tint.a * opacity);
                }
                if (_Layer == 3)
                {
                    float d = edge(xy, .5*_Box.xy, 9);
                    float aa = max(.58,fwidth(d)*.66);
                    float stroke = 1 - smoothstep(.48, .48+aa,abs(d));
                    float fill = (1-smoothstep(-aa,aa,d)) * .17;
                    float trim = 1-smoothstep(.24,.24+aa,abs(d+4.6));
                    float detail = smoothstep(.27,.45,min(abs(xy.x/_Box.x),abs(xy.y/_Box.y)));
                    return float4(lerp(float3(.003,.009,.008),_Tint.rgb, saturate(stroke+trim*detail)),
                                  saturate(fill+_Tint.a*(stroke+trim*detail)));
                }
                if (_Layer == 4)
                    return float4(_Tint.rgb,tex2Dbias(_Ink,float4(toTex(i.uv),0,-.56)).a*_Tint.a);
                if (_Layer == 15)
                {
                    float2 printPx=i.table*float2(1440,810);
                    float wear=smoothstep(.12,.76,fibre(printPx*.61));
                    return float4(leafAt(printPx,.53),.32+.43*wear);
                }
                if (_Layer == 7) return stamped(xy);
                if (_Layer == 8 || _Layer == 10)
                {
                    float a = _Layer == 8 ? dieAt(_Die,i.uv) :
                        tex2Dbias(_Ink,float4(toTex(i.uv),0,-.47)).a;
                    float2 delta = float2(.5,.58)/_Box.xy;
                    float lip = _Layer == 8 ? dieAt(_Die,i.uv+delta)-dieAt(_Die,i.uv-delta) :
                        tex2Dbias(_Ink,float4(toTex(i.uv+delta),0,-.4)).a -
                        tex2Dbias(_Ink,float4(toTex(i.uv-delta),0,-.4)).a;
                    float3 color = inkFinish(_Tint.rgb,xy,a,lip,_Patina);
                    return float4(color,a*_Tint.a);
                }
                if (i.particleLayer == 5) return i.particleTint;
                if (i.particleLayer == 9)
                {
                    float2 p = (i.uv-.5)*2;
                    float d = length(p);
                    float skin = 1-smoothstep(.58,.82,d);
                    float light = exp2(-19*dot(p+float2(.19,.24),p+float2(.19,.24)));
                    float3 drop = lerp(float3(.012,.092,.025),float3(.55,.96,.075),smoothstep(.17,.74,d));
                    return float4(drop+light*.95,i.particleTint.a*(skin+.22*exp2(-2.2*d*d)));
                }
                float2 q = i.uv-.5;
                return float4(i.particleTint.rgb, i.particleTint.a * exp2(-27*dot(q,q)));
            }
            ENDCG
        }
    }
}
