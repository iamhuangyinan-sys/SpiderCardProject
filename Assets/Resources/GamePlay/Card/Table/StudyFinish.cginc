// All relief is measured on the card, in 140 x 190 print units. R height,
// GB slopes, A mottling. Ordinary mip filtering fades the pores at table scale.
sampler2D _Grain, _Stamps;
float _Patina, _Die, _Rake;
float4 grainAt(float2 p)
{
    // Some dynamic sprite draws inherit a clamped sampler. Wrap on the
    // paper and take derivatives before wrapping, so mip seams stay invisible.
    float2 uv = p / 119;
    return tex2Dgrad(_Grain,frac(uv),ddx(uv)*.75,ddy(uv)*.75);
}

float outline(float d, float halfWidth, float aa)
{
    return 1-smoothstep(max(0,halfWidth-aa),halfWidth+aa,abs(d));
}
float dieAt(float id, float2 uv)
{
    float2 tile=float2(fmod(id,4),floor(id/4));
    float2 q=(tile+clamp(uv,.021,.979))/float2(4,3);
    return tex2Dbias(_Stamps,float4(toTex(q),0,-.42)).a * step(max(abs(uv.x-.5),abs(uv.y-.5)),.478);
}
float3 brass(float shine, float rub)
{
    return lerp(float3(.206,.087,.019),float3(.86,.534,.19),saturate(shine))*(.9+.2*rub);
}

// Pressed ink catches a tiny highlight on the lip of the indentation.
// Use the same printing treatment for corner indices, small alternatives and pips.
float3 inkFinish(float3 dye, float2 p, float a, float rimLight, float worn)
{
    float4 hide = grainAt(p);
    float tooth = fibre(p*1.28);
    float edgeTint = saturate(3.6*(1-a));
    float stroke = saturate(.52+.25*sin(dot(p,float2(.064,.117)))+.32*(hide.r-.5));
    float broken = smoothstep(.45,.76, .7*fibre(p*.176)+.3*tooth);
    // Fine engraved cuts are filtered out beyond the readable scale.
    float phase = dot(p,float2(3.54,1.92))+.36*sin(p.y*.57);
    float cuts = pow(saturate(.5+.5*sin(phase)),3)*(1-smoothstep(1.2,4.8,fwidth(phase)));
    float3 body = dye*(.39+.80*stroke+.30*(hide.r-.45));
    body *= 1-.26*cuts;
    body += float3(.037,.021,.009)*cuts*worn;
    float foil=saturate(rimLight)*(.48+.52*broken);
    body *= 1-.65*saturate(-rimLight);
    body += float3(.21,.119,.036)*foil*_Gilding;
    body += float3(.018,.009,.004)*max(0,.77-tooth)*worn;
    body *= 1-.42*edgeTint;
    body += float3(.2,.126,.058)*(.32+.25*tooth)*saturate(rimLight);
    body += float3(.36,.19,.047)*edgeTint*broken*worn*_Gilding;
    return max(.001,body);
}

float3 patinate(float3 color,float2 uv,float4 leather,float inset,float lighting,float corner)
{
    float2 px=uv*float2(140,190);
    float2 offset = _Style.xw*float2(39.82,17.41) + _Layout.x*13;
    float2 p = px + offset;
    float fleck = noise(floor(p*1.82));
    float soft = fibre(p*.048);
    float tooth = fibre(p*.59);
    float4 speckle = grainAt(float2(p.x-.6*p.y,.7*p.x+p.y)*1.42 + 41);
    float grime = .34*soft+.14*tooth+.52*leather.a;
    float rubbing = exp2(-max(inset,0)*(.16+.22*grime));
    float tip = smoothstep(.21,.53,abs(uv.x-.5))*smoothstep(.28,.51,abs(uv.y-.5));
    float clean = smoothstep(.18,.58,color.g);
    float stain = saturate((.10+rubbing)*(.63+1.2*(grime-.44))+.17*tip);
    float pores = (leather.r-.484)*.42+dot(leather.gb-.5,float2(.24,.15));
    float aged = _Patina*clean;
    float3 linen = float3(.932,.849,.715);
    float3 age = lerp(1,linen,_Patina*.95);
    color *= lerp(1,age,clean);
    color *= 1+(1.04*pores+.27*(leather.a-.5)+.079*(soft-.5)+.051*(fleck-.5))*aged;
    color *= 1-saturate(stain*float3(.42,.67,.91)*aged);
    // Tiny irregular oxidised flecks are concentrated at handled corners.
    float spot = smoothstep(.574,.795,speckle.r+.28*(fleck-.5))*smoothstep(.47,.73,leather.a);
    spot *= saturate(.18+1.32*rubbing+.45*tip);
    color *= 1-spot*float3(.24,.44,.59)*aged;
    color += float3(.056,.032,.017)*step(.96,fleck)*rubbing*aged;
    // A narrow pressed rule with patches of missing foil. The condition-specific
    // rims have priority over the ordinary gilt tooling.
    if (_Style.x != 0 && !any(_State>0))
    {
        float aa = max(.18,fwidth(inset)*.50);
        float d = inset - 3.55 + (tooth-.5)*.27;
        float burnish = (.36+.48*lighting)*(.70+.39*soft);
        float foil = outline(d,.24,aa)*smoothstep(.235,.61,grime);
        float groove = outline(d+.46,.26,aa);
        float lip = outline(d-.53,.27,aa);
        float detail = saturate(1-corner);
        color *= 1-.29*groove*detail;
        color += float3(.12,.098,.056)*lip*detail;
        color = lerp(color,brass(burnish,leather.r),.79*foil*detail);
        if (_Layout.x == 0)
        {
            // Blind-tooled open corners. Never run the ornament beneath an index.
            float2 pos = uv.y>.5 ? float2(px.x,190-px.y) : float2(140-px.x,px.y);
            float sprig = dieAt(11,(pos-5.0)/18);
            color=lerp(color,brass(.39+.35*lighting,leather.r),sprig*(.37+.12*soft));
        }
    }
    return color;
}

// Solid leather straps distinguish the two skill timings. A raised, slightly
// lobed wax impression with a sunken die marks an attribute.
float tabDistance(float2 p, float2 h, float type)
{
    float notch = type == 1 ? abs(p.x)*.41 : .42*(h.x-abs(p.x));
    return max(abs(p.x)-h.x,max(-p.y-h.y,p.y-h.y+notch));
}
float4 stamped(float2 p)
{
    float2 h = _Box.xy*.5;
    float kind = _Box.z;
    bool wax = kind == 0;
    float4 hide=grainAt(p*1.26+_Die*11);
    float scuff=fibre(p*.63+_Die);
    float r=length(p);
    float angle=atan2(p.y,p.x+1e-5);
    float2 n=p/max(r,.1);
    float light=dot(n,float2(-.61,-.79));
    float ripple=.42*sin(7*angle+_Die)+.31*sin(4*angle-.47)+.19*sin(12*angle);
    float d=wax ? r-h.x+ripple : tabDistance(p,h,kind);
    d+=(scuff-.5)*.21;
    float aa=clamp(.55*fwidth(d),.17,.79);
    float mask=1-smoothstep(-aa,aa,d);
    float2 off=p-float2(.72,1.7);
    float under=wax ? length(off)-h.x : tabDistance(off,h,kind);
    float shadow=.65*(1-smoothstep(-1.1,2.3,under))+.18*(1-smoothstep(-.5,3.9,under));
    float rub=hide.r+.24*(scuff-.5);
    float gleam=.5+.5*cos(p.x*.51+p.y*.32+_Motion.y*1.7+_Rake*1.8);
    float3 dye=_Tint.rgb*float3(.88,.81,.77);
    float3 body;
    float3 metal=brass(.41+.47*gleam+.19*light,rub);
    if(wax)
    {
        float z=r/h.x;
        float ridge = exp2(-1.82*abs(d+1.32));
        float crown = .43+.28*light+.27*gleam;
        body=dye*(.52+.38*z+.36*light+.16*scuff);
        body*=1-.75*outline(d+.28,.37,aa);
        body+=dye*ridge*(.58+.93*crown);
        float stroke=outline(r-h.x*.754,.35,aa);
        float edgeLight=outline(d+1.03,.17,aa)*pow(saturate(crown+.23*light),4);
        float inner=outline(r-h.x*.70,.43,aa);
        body*=1-.72*inner;
        body=lerp(body,metal,stroke*.94);
        body+=float3(.25,.17,.108)*(edgeLight+.19*ridge*pow(saturate(gleam),5));
        body+=float3(.074,.058,.052)*pow(saturate(1-length(p+float2(2.3,4))*.088),4);
    }
    else
    {
        float gutter=h.x-abs(p.x);
        float roll=p.y+h.y;
        float raised=smoothstep(.5,3.4,gutter);
        float rib=.5+.5*cos(p.x*.61);
        float fold=exp2(-abs(roll-1.16)*1.58);
        float bevel=outline(d+.77,.39,aa);
        body=dye*(.58+.34*raised+.23*rib+.11*gleam-.011*p.y);
        body*=.56+rub*.84+.67*(hide.g-.5);
        body*=1-.65*outline(d+.30,.46,aa);
        body*=1-.41*exp2(-abs(roll-3.0)*1.7);
        body+=float3(.15,.102,.078)*fold;
        body+=float3(.047,.03,.017)*pow(saturate(rib),6)*gleam;
        float thread=outline(d+2.05,.29,aa);
        float stitch=lerp(.23,1.0,smoothstep(-.6,-.16,sin(p.y*2.11+p.x*.48)));
        body=lerp(body,metal,thread*stitch);
        body+=float3(.14,.089,.046)*bevel*(.75+.4*light);
        float pin=length(float2(abs(p.x)-h.x+2.2,roll-2.68));
        body=lerp(body,metal,1-smoothstep(.49,1.08,pin));
    }
    if(_Die>=0)
    {
        float box = wax ? 16.3 : (kind==1 ? 18.6 : 17.6);
        float2 q=(p+float2(0,wax?0:1.3))/box+.5;
        float2 tap=float2(.38,.54)/box;
        float center=dieAt(_Die,q);
        float down=dieAt(_Die,q+tap);
        float up=dieAt(_Die,q-tap);
        float gilts=saturate(.46+.31*gleam+.74*(down-up)+.32*(rub-.5));
        float3 strike=brass(gilts,rub)+float3(.08,.038,.01);
        body*=1-.83*saturate(up-center);
        body=lerp(body,strike,center);
        body+=float3(.23,.14,.051)*saturate(down-center);
    }
    float a=mask+(1-mask)*shadow;
    float3 col=lerp(float3(.043,.017,.006),body,mask/max(.001,a));
    return float4(col,a);
}
