// Run at the project root with Node and sharp. These are print plates for
// BakeCategories.cs. They have no playable rank, suit index, attribute or skill.
const fs = require('node:fs');
const sharp = require('sharp');
const folder = 'Library/CategoryPlates';
fs.mkdirSync(folder, {recursive:true});
const ink='#321e14', blue='#10232b', teal='#15484b', gold='#da9e42', cream='#fff2ba';
const burn='#915526', line='#b97d3d', red='#921525', foil='url(#gilt)';
const many=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('');
const g=(t,s)=>`<g transform="${t}">${s}</g>`;
const at=(x,y,s)=>g(`translate(${x} ${y})`,s);
const rotate=(n,s)=>g('rotate('+n+')',s);
const radial=(n,s)=>many(n,i=>rotate(i*360/n,s));
const pair=s=>s+g('scale(-1 1)',s);
const path=(d,fill='none',stroke=ink,w=.5)=>`<path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="${w}"/>`;
const circ=(r,f='none',c=ink,w=.5)=>`<circle r="${r}" fill="${f}" stroke="${c}" stroke-width="${w}"/>`;
const box=(x,y,w,h,r,f,c,t)=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${f}" stroke="${c}" stroke-width="${t}"/>`;
const grad=(name,colors)=>`<linearGradient id="${name}" x1="0" y1="0" x2=".97" y2=".45">`+
    colors.map((c,i)=>`<stop offset="${i/(colors.length-1)}" stop-color="${c}"/>`).join('')+'</linearGradient>';
const defs=grad('gilt',['#915424','#dfab58','#ffe7a6','#c38032','#f6cb77','#955326'])+
    grad('enamel',['#081925','#185556','#0d3138','#0e1f2c'])+
    grad('ruby',['#4d101a','#ad1c29','#d23428','#6d0f17'])+
    '<pattern id="hatch" patternUnits="userSpaceOnUse" width="1.3" height="1.3" patternTransform="rotate(29)"><path d="M0 0V1.3" stroke="#130f10" stroke-width=".44"/></pattern>';
const jewel=path('M0 -5 L3.8 0 0 5 -3.8 0Z','url(#ruby)',ink,.7)+
    path('M0 -4.8 L3.6 0 0 4.8 -3.6 0Z','none','#ffcc67',.55)+
    path('M0 -4 -2.8 0 0 1 -1 0Z','#ff8262','none')+path('M0 3.9 2.8 0 1 0Z','#550816','none');
const petal=path('M0 0 Q-3 -4 0 -10 Q3 -4 0 0Z',foil,burn,.42)+path('M0 0V-7','none',burn,.38);
const sprig=path('M0 0 Q12 3 25 -3','none',burn,.6)+
    many(4,i=>g(`translate(${5+i*4.7} ${1-i*i*.26}) rotate(${-6*i}) scale(${.76-i*.055})`,
        rotate(41,petal)+rotate(121,petal)))+g('translate(23 -2) rotate(63) scale(.74)',petal);
const fan=pair(g('translate(-4 0) rotate(-22)',box(-4.3,-6.1,8.6,12.2,1,cream,burn,.95)+box(-3,-4.9,6,9.8,.6,'none',line,.5)))+
    box(-4.8,-8,9.6,13.5,1.1,'#ffecc2',burn,1.05)+box(-3.5,-6.7,7,10.9,.55,'none',line,.45)+
    g('translate(0 -1.3) scale(.56)',jewel);
const corner=path('M0 15 V0 H15 M2 22V9Q8 9 9 2H22','none',line,.57)+
    path('M1 1 Q7 1 2 6 Q1 5 1 1Z',foil,burn,.4)+
    path('M9 6 Q3 16 4 23 Q8 17 9 6 M6 9Q16 3 23 4Q17 8 6 9',foil,line,.32)+
    at(9,9,rotate(45,box(-1.4,-1.4,2.8,2.8,0,burn,burn,.15)));
const rule=box(-62,-87,124,174,5,'none',line,.86)+
    path('M-59 -63V63 M59 -63V63 M-39 -84H39 M-39 84H39','none',line,.42);
const frame=rule+pair(at(-61,-86,corner)+g('translate(-61 86) scale(1 -1)',corner))+
    at(0,-66,fan+pair(at(14,0,sprig)))+
    at(0,66,pair(at(8,0,sprig))+radial(4,g('scale(.61)',petal))+g('scale(.68)',jewel));

// The source sheets put the four suit illustrations in the lower-right cell,
// and the spider engraving in the upper-left. Use their original ink centres.
const fits={Hearts:[.477,.541],Diamonds:[.478,.499],Spades:[.483,.497],Clubs:[.469,.494],Spider:[.5,.514]};
function emblem(key,side,clip=side){
    const spider=key==='Spider', cell=spider?0:1, [cx,cy]=fits[key];
    const src='Assets/Resources/GamePlay/Card/Table/'+(spider?'Emblems':'Court'+key)+'.png';
    const uri=fs.readFileSync(src).toString('base64');
    const w=clip/2;
    return `<clipPath id="clip${key}"><rect x="${-w}" y="${-w}" width="${clip}" height="${clip}"/></clipPath>`+
      `<image clip-path="url(#clip${key})" x="${-(cell+cx)*side}" y="${-(cell+cy)*side}" width="${side*2}" height="${side*2}" xlink:href="data:image/png;base64,${uri}"/>`;
}
const suits=at(-23,-23,emblem('Hearts',48,45))+at(23,-23,emblem('Spades',47,45))+
    at(-23,23,emblem('Clubs',48,45))+at(23,23,emblem('Diamonds',49,45))+g('scale(.75)',jewel);

// Three different indices on a fan of unnumbered coloured leaves.
const letters={
 J:'M-6 -13H8V-11Q4 -11 4 -9V6C4 16 -11 17 -11 9C-11 4 -5 5 -5 9Q-6 13 -3 12Q-1 12 -1 7V-9Q-1 -11 -6 -11Z',
 Q:'M1 13C-15 13 -15 -14 0 -14C15 -14 15 10 4 12Q10 17 13 13Q11 22 1 13ZM0 -12C-8 -12 -8 11 0 11C8 11 8 -12 0 -12Z',
 K:'M-12 -13H0V-11Q-4 -11 -4 -9V0L5 -9Q7 -11 3 -11V-13H14V-11Q10 -11 7 -8L1 -2L10 9Q11 11 14 11V13H1V11Q5 11 4 9L-2 1L-4 3V9Q-4 11 0 11V13H-12V11Q-9 11 -9 9V-9Q-9 -11 -12 -11Z'
};
function leaf(letter,color,x,turn){
    const initial=path(letters[letter],foil,ink,1.6)+path(letters[letter],foil,cream,.4);
    return g(`translate(${x} 1) rotate(${turn})`,box(-16.5,-32,33,64,2,foil,ink,1)+
        box(-15,-30.5,30,61,1.4,color,ink,.5)+box(-14,-29.5,28,59,1,'url(#hatch)',gold,.55)+
        radial(2,at(0,-23,pair(path('M2 0H10L7 -2 M5 2L9 0','none',gold,.7))+rotate(45,box(-1.5,-1.5,3,3,0,cream,gold,.4))))+
        g(letter==='K' ? 'translate(1 0) scale(.81 1.05)' : 'scale(.93 1.05)',initial));
}
const ranks=leaf('J','url(#ruby)',-28,-18)+leaf('K','url(#ruby)',28,18)+at(0,-4,leaf('Q','url(#enamel)',0,0));
const spokes=radial(8,path('M-4 -5Q-1 -17 -4 -30 L4 -30 Q1 -17 4 -5Z',foil,ink,.7)+path('M0 -10V-28','none',burn,.65));
const gear=radial(16,path('M-5 -34 L-4 -43 -3 -45 3 -45 4 -43 5 -34Z',foil,ink,1)+
    path('M-3 -43 H3 M-2 -41H2 M-2 -39H2','none',burn,.5))+
    circ(37,foil,ink,1)+circ(35,'url(#enamel)',ink,.6)+circ(30,'none',gold,.8)+
    radial(64,path('M0 -35V-32','none',gold,.55))+circ(28.5,foil,ink,.7)+circ(27,'#fff4d5',ink,.75)+
    spokes+circ(15,foil,ink,1)+circ(13,blue,burn,.5)+radial(8,at(0,-11,circ(.84,cream,gold,.35)))+g('scale(2.1)',jewel);
const question='M-6 10C-6 -4 7 -6 7 -17C7 -27 -6 -28 -10 -21C0 -19 -4 -6 -12 -10C-24 -17 -13 -32 1 -32C23 -32 25 -13 11 -4Q-1 3 -1 10Z';
const random=circ(43,foil,ink,.8)+circ(41,'url(#enamel)',ink,.55)+
    radial(36,path('M0 -32Q-6 -38 0 -40Q6 -38 0 -32','none',gold,.48))+
    circ(34.5,blue,gold,.95)+circ(33,'url(#hatch)',burn,.4)+
    at(0,2,path(question,foil,ink,2)+path(question,foil,cream,.68)+at(-3,20,g('scale(1.3)',jewel)))+
    pair(at(-23,0,g('scale(.55)',jewel)));
const plates={Hearts:emblem('Hearts',104),Spades:emblem('Spades',106),Diamonds:emblem('Diamonds',106),
    Clubs:emblem('Clubs',104),Spider:emblem('Spider',104),MutipleSuit:suits,MutipleRank:ranks,Skill:gear,Random:random};
async function run(){
    for (const [id, art] of Object.entries(plates)) {
        // Use a 200-unit square cell centred on the 140 x 190 paper.
        const svg=`<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="2000" height="2000" viewBox="0 0 400 400" stroke-linejoin="round" stroke-linecap="round" fill-rule="evenodd">
        <defs>${defs}</defs><rect width="400" height="400" fill="white"/>${at(300,300,art+frame)}</svg>`;
        await sharp(Buffer.from(svg)).png().toFile(folder+'/'+id+'.png');
    }
}
run().catch(error=>{ console.error(error);process.exitCode=1; });
