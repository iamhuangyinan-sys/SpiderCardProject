// Original vector print plates for the Unity table study. Run with Node and sharp.
// Coordinates are local to a 512-unit cell, centered on the emblem.
const sharp = require('sharp');
const output = process.argv[2] || 'Library';
const k='#261b14', blue='#062a30', teal='#125450', gold='#e5ad51', lite='#ffe7a4', cream='#ffefc7', ox='#831620', dark='#171725';
const path=(d,f='none',s=k,w=2)=>`<path d="${d}" fill="${f}" stroke="${s}" stroke-width="${w}"/>`;
const g=(t,s)=>`<g transform="${t}">${s}</g>`;
const at=(x,y,s)=>g(`translate(${x} ${y})`,s);
const e=(x,y,rx,ry,f,s=k,w=2)=>`<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${f}" stroke="${s}" stroke-width="${w}"/>`;
const ring=(r,c=gold,w=2)=>e(0,0,r,r,'none',c,w);
const many=(n,fn)=>Array.from({length:n},(_,i)=>fn(i)).join('');
const radial=(n,s,offset=0)=>many(n,i=>g('rotate('+(offset+360*i/n)+')',s));
const pair=s=>s+g('scale(-1 1)',s);
const mirror=s=>s+g('scale(1 -1)',s);
const stop=(i,c)=>`<stop offset="${i}" stop-color="${c}"/>`;
const gradient=(id,arr)=>`<linearGradient id="${id}" x1="0" y1="0" x2="1" y2=".5">${arr.map((c,i)=>stop(i/(arr.length-1),c)).join('')}</linearGradient>`;
const grad=id=>'url(#'+id+')';
const metal=grad('metal'), blood=grad('ruby'), deep=grad('ocean'), jet=grad('jet');
const defs=gradient('metal',['#9b581b','#ffdc85','#fff3bd','#c58427','#edbd6a','#8a460c'])+
 gradient('ruby',['#390919','#8b101a','#cf2526','#770817','#380711'])+
 gradient('ocean',['#041e21','#136961','#063e41','#041c20'])+
 gradient('jet',['#080f18','#202630','#090e1a','#302833','#080812'])+
 '<pattern id="hatch" patternUnits="userSpaceOnUse" width="5" height="5" patternTransform="rotate(27)"><path d="M0 0v5" stroke="#120914" stroke-width="1.1"/></pattern>';
const spark=(x,y,size=1)=>g(`translate(${x} ${y}) scale(${size})`,path('M0 -23 Q3 -2 13 0 Q3 2 0 23 Q-3 2 -13 0 Q-3 -2 0 -23',metal,'#995517',1)+e(0,0,2,2,'white','none'));
const gem=(r=16)=>g('scale('+(r/16)+')',path('M0 -24L16 0L0 24L-16 0Z',blood,gold,3)+path('M0 -20L-6 0L0 10L-12 0Z','#ff6750','none')+path('M0 20L12 0L5 2Z','#480421','none')+path('M0 -20L6 0L0 10L-6 0Z','#c51d28','#760d12',1)+e(-4,-6,1.6,3,'white','none'));
const leaf=path('M0 0 C-20 -10 -20 -30 0 -52 C20 -30 20 -10 0 0Z',metal,k,1.4)+
 path('M0 0 L0 -48','none','#683509',1.7)+pair(many(7,i=>path(`M0 ${-5-i*4.4} q${11-i*.8} -6 ${12-i*.8} -14`,'none','#6b3915',.9)));
const frond=path('M0 0 Q-6 -62 38 -119','none',k,5)+path('M0 0 Q-6 -62 38 -119','none',gold,2.8)+
 many(5,i=>g(`translate(${i*i*1.48} ${-i*20-3}) rotate(${i*6}) scale(${.9-i*.065})`,g('rotate(-38)',leaf)+g('rotate(50) scale(.82)',leaf)))+g('translate(30 -107) rotate(31) scale(.68)',leaf);
const rosette=(radius,count=16)=>g('scale('+(radius/100)+')',radial(count,path('M0 0Q-28 -68 0 -100Q28 -68 0 0Z','none',gold,1.5)+path('M0 -48Q-16 -100 12 -68Q17 -55 0 -21','none',lite,.9)));
function web(r,count=12,n=8,color=gold,w=1.6) {
    let a=2*Math.PI/count;
    return radial(count,path('M0 0 V-'+r,'none',color,w)+many(n,i=>{
      let l=(i+1)*r/n;
      return path(`M0 ${-l} Q${Math.sin(a/2)*l*.84} ${-Math.cos(a/2)*l*.84} ${Math.sin(a)*l} ${-Math.cos(a)*l}`,'none',color,w) }));
}
const scroll=path('M0 0 C-51 -23 -18 -109 34 -95 C77 -82 57 -17 23 -41 C9 -53 20 -70 31 -66 C18 -58 37 -41 42 -60 C48 -83 16 -88 4 -68 Q-13 -37 0 0Z',metal,k,1.6)+path('M-2 -7 C-38 -80 27 -114 50 -76 C69 -49 34 -28 24 -54','none','#784210',1.3);
function leg(points) {
 return points.slice(1).map(([x,y],i)=>{
  let [u,v]=points[i], d=Math.hypot(y-v,x-u), a=Math.atan2(y-v,x-u)*180/Math.PI;
  let w=[11,9,5,3][i], p=i===points.length-2?0:w*.63;
  return g(`translate(${u} ${v}) rotate(${a})`,
   path(`M0 ${-w} Q${d*.51} ${-w*1.5} ${d} ${-p} L${d} ${p} Q${d*.64} ${w*.53} 0 ${w}Z`,jet,k,3.2)+
   path(`M1 ${-w+1} Q${d*.47} ${-w*1.32} ${d-1} ${-p+1}`,'none',gold,2.8)+
   path(`M5 ${w*.5} Q${d*.56} 0 ${d*.88} ${p*.5}`,'none','#927237',1.1)+
   (i<3?many(5,j=>path(`M${4+j*2.4} ${-w} l-2 ${w*1.7}`,'none',j%2?k:gold,1.6)):'')+
   e(0,0,w+2,w+2,metal,k,2)+e(0,0,w*.71,w*.71,blue,k,1)+e(-2,-2,w*.28,w*.18,lite,'none'));
 }).join('');
}
function spider(){
 return web(215,12,9,'#975926',2)+web(214,12,9,'#ecc077',1)+
 radial(12,e(0,-214,3.4,3.4,metal,k,1)+e(0,-167,2.3,2.3,lite,'#9a5c10',1))+
 pair(leg([[19,-35],[81,-99],[110,-188],[171,-204],[199,-198]])+
 leg([[28,-27],[108,-63],[157,-127],[209,-124],[229,-107]])+
 leg([[32,-6],[122,3],[186,65],[193,116],[185,148]])+
 leg([[25,13],[89,64],[124,157],[96,204],[66,222]]))+
 e(0,65,68,91,jet,k,4)+e(0,66,62,85,'none',gold,3.6)+e(0,66,57,79,'none',gold,1.4)+
 pair(many(12,i=>path(`M2 ${145-i*6.5} Q${57-i} ${111-i*7} ${53-i*1.45} ${40-i*2}`,'none','#9e743e',1.4))+
 g('translate(8 120) rotate(8) scale(.72)',scroll)+g('translate(11 117) rotate(38) scale(.42)',leaf))+
 at(0,66,gem(29))+e(0,127,5,6,metal)+
 pair(path('M-2 -79 Q-2 -121 21 -137 Q12 -119 34 -96 L23 -70Z',jet,k,4)+path('M15 -126 Q14 -99 29 -94','none',gold,3))+
 e(0,-34,44,56,metal,k,4)+e(0,-36,37,49,jet,k,2)+
 pair(many(4,i=>path(`M0 ${7-i*10} q20 -7 ${33-i*.7} -24`,'none',gold,1.8))+
 e(13,-65,8,9,blood,gold,2)+e(11,-69,2,2,cream,'none')+e(25,-55,3,3,lite,'none'))+at(0,-33,gem(11));
}
function littleCard(){
 let rectangle=(x,y,r,fill,stroke,w)=>`<rect x="-${x}" y="-${y}" width="${x*2}" height="${y*2}" rx="${r}" fill="${fill}" stroke="${stroke}" stroke-width="${w}"/>`;
 return rectangle(101,142,12,cream,k,4)+rectangle(93,134,5,deep,k,2)+rectangle(88,129,6,'none',gold,2.5)+rectangle(84,125,5,'none',gold,1.1)+
  pair(mirror(g('translate(65 112) rotate(-27) scale(.58)',scroll)))+rosette(82,32)+rosette(65,25)+
  radial(6,path('M0 -56 L48.5 -28 L0 0Z',blue,gold,2.6)+path('M0 -45 L39 -22.5 L0 0Z',blue,gold,2)+path('M0 -32 L28 -16 L0 0Z',blue,gold,2))+
  mirror(at(0,-102,gem(9)))+pair(e(75,0,4,4,metal));
}
function copy(){
 return radial(24,path('M0 -158V-206','none','#c39854',1.2))+
  pair(g('translate(114 174) rotate(32) scale(.86)',frond))+
  g('translate(-63 -32) rotate(-22)',littleCard())+g('translate(47 10) rotate(14)',littleCard())+
  pair(g('translate(3 192) rotate(72) scale(.89)',frond))+
  at(0,185,gem(16))+spark(154,-151,1.3)+spark(173,-123,.6)+spark(-180,86)+spark(72,-190,.65);
}

function hourglass(){
 const glass = path('M-50 -76 Q-45 -27 0 0 Q45 -27 50 -76Z',cream,k,4)+
 path('M-43 -67 Q-27 -21 0 -8 Q25 -24 43 -67Z',deep,gold,2.7)+
 many(13,i=>path(`M${-35+i*5.8} -60 Q${(i-6)*4.8} -37 ${(i-6)*1.9} -25`,'none','#71a187',1.3))+
 pair(path('M43 -66 Q33 -34 11 -16','none',cream,3))+
 path('M-62 -84 Q-63 -90 -52 -90 H52 Q63 -90 62 -84 L58 -74 H-58Z',metal,k,3)+
 path('M-58 -80 H58','none','#935217',2)+
 many(12,i=>e(-49+i*9,-85,2.1,2.1,lite,k,1.1));
 return mirror(glass)+pair(
  path('M-64 -76H-54 Q-58 0 -54 76H-64 Q-60 0 -64 -76',metal,k,2)+
  e(-59,0,8,18,metal,k,2)+mirror(e(-59,-64,9,7,metal)))+
 path('M-30 -43 Q-8 -53 8 -46 L30 -42 Q11 -21 0 -11Q-12 -20 -30 -43',metal,gold,1.3)+
 path('M-38 62 Q0 23 38 62Z',metal,gold,2)+path('M0 -20V45','none',gold,2)+
 many(33,i=>e(Math.sin(i*237)*23,56+Math.sin(11*i)*4,1.3,.9,k,'none'))+
 e(0,0,10,6,metal,k,2);
}
function recycle(){
 const scale=path('M-16 -29 Q14 -21 17 0 Q14 21 -16 29 Q-4 0 -16 -29Z',deep,k,1.9)+
 path('M-14 -27 Q11 -19 13 0 Q11 19 -14 27','none',gold,2)+
 path('M-9 -21 Q9 -12 8 0 Q9 12 -9 21','none','#82ab85',1.5)+
 path('M-6 -15 Q3 -7 3 0 Q3 7 -6 15','none',k,2);
 const head=path('M-70 -26 C-37 -21 -38 -41 9 -38 Q61 -38 91 -10 C58 -20 36 -3 6 8 Q54 7 85 -4 Q70 14 35 24 L-3 28 Q-54 27 -71 24',deep,k,4)+
 path('M-75 -20 C-38 -18 -33 -35 7 -35 Q48 -35 84 -12 Q50 -19 0 8 Q42 14 78 0 Q10 43 -72 20','none',gold,3.5)+
 path('M-41 -13 Q-1 -40 36 -20 Q0 -23 -26 10 Q-15 -9 -41 -13',metal,k,2)+
 e(3,-13,10,8,metal,k,2)+e(5,-14,3,7,k,'none')+e(0,-16,2,2,'white','none')+
 path('M44 -12 L56 -14 L49 0Z',cream,k,1.5)+many(11,i=>path(`M${-52+i*9} 13l5 8`,'none','#a5b187',1.8))+
 g('translate(-29 2) rotate(-77) scale(.63)',leaf);
 return radial(16,path('M0 -180V-197','none','#864415',2)+at(0,-200,gem(4)))+
 ring(187,k,4)+ring(182,metal,4)+ring(150,k,64)+ring(150,deep,60)+
 many(57,i=>g('rotate('+(24+i*5.33)+') translate(0 -150)',scale))+
 ring(117,k,3)+ring(113,'#be822e',2)+
 g('rotate(-2) translate(0 -151)',head)+
 pair(spark(88,0,.68))+hourglass()+spark(150,-135,1)+spark(-160,133,.8);
}
function plume(h,w,col){
 const d='M0 0Q-21 -39 -10 -75L-9 -67Q-7 -87 0 -100Q6 -83 9 -64L11 -70Q16 -26 0 0Z';
 return g(`scale(${w/25} ${h/100})`,path(d,col,k,1.6)+
 path('M0 -3Q-19 -47 -2 -92Q15 -47 0 -3','none',gold,1.5)+
 path('M0 -4Q-1 -47 -1 -83','none',k,1.65)+path('M1 -3V-84','none',lite,1)+
 pair(many(11,i=>path(`M1 ${-12-i*5.3} q${9-i*.45} -8 ${9-i*.45} -15`,'none',i%2?'#721012':gold,.8))));
}
function phoenix(){
 let wing=many(10,i=>g(`translate(${37+i*2} ${32-i*7}) rotate(${104-i*9.6})`,plume(86+i*11,47,i%3?blood:metal)))+
 many(9,i=>g(`translate(28 ${26-i*5}) rotate(${112-i*11})`,plume(95+i*3,36,i%2?blood:metal)))+
 path('M26 44 Q4 -5 47 -74 Q69 -113 105 -123 Q81 -77 84 -54 Q92 -3 26 44Z',blood,k,3)+
 many(7,i=>g(`translate(${28+i*3.5} ${41-i*11}) rotate(${75-i*8}) scale(.81)`,leaf))+
 g('translate(28 51) rotate(24) scale(.88)',scroll);
 let tail=path('M2 21 C119 31 156 124 99 147 Q64 158 60 132 Q60 109 85 116 C64 130 104 145 109 120 Q122 61 0 56Z',blood,k,2.8)+
 path('M12 39 C162 51 138 158 86 137','none',gold,4)+
 path('M0 45 C119 76 2 164 64 197 Q-14 186 11 114 Q21 91 0 45Z',blood,k,3)+
 path('M8 55 C83 100 -5 145 57 192','none',gold,3)+
 g('translate(53 67) rotate(139)',plume(105,34,metal))+
 g('translate(0 58) rotate(157)',plume(99,30,blood));
 return radial(32,path('M0 -85V-158','none','#bc8652',1.25))+ring(160,'#c49053',2)+ring(166,'#c49053',1)+
 pair(wing)+pair(tail)+g('rotate(180)',plume(217,39,blood))+
 path('M0 88 Q-52 31 -25 -30 C4 -67 -43 -99 -17 -131 Q4 -156 38 -132 Q59 -132 57 -112 Q28 -116 17 -104 Q5 -90 30 -45 Q58 7 0 88Z',blood,k,3.5)+
 path('M-15 -123 Q-51 -160 -27 -196 Q-29 -169 2 -151 Q-11 -179 3 -213 Q11 -160 29 -153 Q22 -173 45 -190 Q35 -149 22 -134Z',metal,k,2.4)+
 path('M20 -124 Q55 -143 59 -112 Q48 -127 24 -112Z',metal,k,2.5)+
 path('M-8 -128Q8 -114 28 -128Q14 -105 -8 -128',cream,k,1.5)+e(11,-122,4,4,k,'none')+
 many(7,i=>path(`M${-16+i*3} -111 Q${-4+i*3} -69 ${-31+i*8} -10`,'none',i%2?gold:k,1.6))+
 pair(many(5,i=>g(`translate(0 ${70-i*15}) rotate(${40+i*5}) scale(.76)`,leaf)))+
 at(0,11,gem(26))+pair(spark(172,96,1.1)+spark(183,65,.6))+spark(0,204,.89);
}
const cells = [spider(),copy(),recycle(),phoenix()];
const atlas = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024" width="2048" height="2048" stroke-linecap="round" stroke-linejoin="round"><defs>'+defs+'</defs><rect width="1024" height="1024" fill="white"/>'+
 cells.map((s,i)=>at(256+512*(i%2),256+512*Math.floor(i/2),s)).join('')+'</svg>';
sharp(Buffer.from(atlas)).png().toFile(output+'/Emblems.png');
if (process.argv.includes('--proof')) sharp(Buffer.from(atlas),{density:36}).png().toFile(output+'/Proof.png');
