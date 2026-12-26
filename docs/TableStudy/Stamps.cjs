// Original dies. Each silhouette is struck in relief by the preview shader.
// Run with Node + sharp from the project root, before importing via Unity CLI.
const sharp = require('sharp');
const path = d => '<path fill-rule="evenodd" d="'+d+'"/>';
const stroke = (d,w) => '<path fill="none" stroke="white" stroke-width="'+w+'" d="'+d+'"/>';
const mirror = mark => mark+'<g transform="translate(100 0) scale(-1 1)">'+mark+'</g>';
const diamond = (x,y,r) => path('M'+x+' '+(y-r)+'l'+r+' '+r+' -'+r+' '+r+' -'+r+' -'+r+'Z');

const skull = path('M50 6C24 6 9 22 10 46Q10 66 27 67L32 72L33 86L39 89L40 76H44L45 91H55L56 76H60L61 89L67 86L68 72L73 67Q90 66 90 46C91 22 76 6 50 6Z M21 39Q19 63 38 56Q44 54 43 44Q33 37 21 39Z M79 39Q81 63 62 56Q56 54 57 44Q67 37 79 39Z M43 68L50 53L57 68L50 66Z');
const flame = path('M44 94C4 81 10 51 20 37Q23 48 33 48C21 19 49 21 47 3Q79 20 65 48Q80 41 77 24C104 63 82 87 58 94Q77 75 50 49Q52 61 41 69Q33 82 44 94Z');
const pocket = path('M11 49L50 69L89 49V78Q52 100 11 78Z M9 37L25 24H75L91 37L50 56Z M22 36L50 46L78 36L71 32H29Z')+diamond(50,14,12);
const anchor = path('M43 37A17 17 0 1 1 57 37V43H78V54H57V78Q69 75 76 66L68 63L91 54L89 78L83 73Q72 88 50 96Q28 88 17 73L11 78L9 54L32 63L24 66Q31 75 43 78V54H22V43H43Z M43 21A7 7 0 1 0 57 21A7 7 0 1 0 43 21Z');
const copy = stroke('M24 66L12 19L57 8L60 20',10)+path('M32 29H85V90H32Z M58 40L45 59L58 78L72 59Z');
const back = path('M9 42L47 10V29Q91 29 92 81C78 56 63 54 47 55V74Z');
const hand = path('M26 56V18Q31 6 39 18V44Q47 35 54 48Q62 42 69 53Q80 48 80 62L69 89H34L9 58Q10 44 26 56Z M34 95H69V99H34Z')+stroke('M70 6V34M56 20H84',11);
const deal = path('M16 75L3 27L22 21L22 72Z M30 67V10H65V24L52 19Z')+path('M55 29L95 44L74 94L33 79Z M64 46L49 57L63 77L80 65Z');
const spider = mirror(stroke('M44 48Q20 40 22 11M43 51Q18 54 7 33M42 57Q14 56 6 74M43 61Q18 72 25 91',8))+
 path('M50 91Q20 77 40 52Q29 35 40 17L50 27L60 17Q71 35 60 52Q80 77 50 91Z');
const wild = path('M50 4L91 50L67 46L64 65H36L33 46L9 50Z M34 72H66V81H34Z')+diamond(50,91,6);
const sprig = stroke('M4 94Q6 19 57 43C87 55 81 79 61 72Q47 66 61 60M4 94Q10 32 32 8',4)+
 path('M8 68Q-5 39 15 26Q19 39 8 68Z M19 53Q39 12 93 15Q62 42 19 53Z M38 49Q10 63 20 92Q41 76 38 49Z');
const cells=[copy,back,back+diamond(36,85,6)+diamond(53,85,7)+diamond(70,85,6),hand,
  deal,skull,flame,pocket,anchor,spider,wild,sprig];
const svg = '<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="768" viewBox="0 0 400 300" fill="white" stroke-linejoin="round" stroke-linecap="round">'+
 cells.map((s,i)=>'<g transform="translate('+i%4*100+' '+Math.floor(i/4)*100+')">'+s+'</g>').join('')+'</svg>';
sharp(Buffer.from(svg)).png().toFile((process.argv[2] || 'Library')+'/Stamps.png');
