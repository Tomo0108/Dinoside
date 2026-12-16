// Render the README's platform buttons and first-launch diagram.
// Run from the repository root with @napi-rs/canvas and the README fonts.
const { createCanvas, GlobalFonts } = require('@napi-rs/canvas')
const fs = require('node:fs')
for (const [name, family] of [['x12y12pxMaruMinya', 'Pixel'], ['madoufmg', 'BoldPixel']]) {
  const font = fs.readdirSync('assets', { recursive: true }).find(p => p.endsWith(name + '.ttf'))
  if (!font) throw Error(name)
  GlobalFonts.registerFromPath('assets/' + font, family)
}
const ink = '#253b35', green = '#205945', mint = '#86c89a', paper = '#fff2cd'
const white = '#fffce9', gold = '#ffce75', rust = '#914322'
let page, ctx
function rect(x,y,w,h,color) {
  ctx.fillStyle = color
  ctx.fillRect(x,y,w,h)
}
function panel(x,y,w,h,c,r=6) {
  rect(x+r,y,w-2*r,h,c)
  rect(x,y+r,w,h-2*r,c)
}
function start(w,h,c) {
  page = createCanvas(w,h)
  ctx = page.getContext('2d')
  panel(0,0,w,h,ink,9)
  panel(3,3,w-6,h-9,c)
}
function text(x,y,s,c=ink,size=24) {
  ctx.fillStyle = c
  ctx.font = size === 24 ? '24px Pixel' : '32px BoldPixel'
  if (x+ctx.measureText(s).width > page.width-6) throw Error(s)
  ctx.fillText(s,x,y)
}
function save(name) {
  fs.writeFileSync('docs/assets/pixel/'+name+'.png',page.toBuffer('image/png'))
}
for(const [cpu,arch] of [['Apple シリコン','arm64'],['Intel','x64']]) {
  start(520,90,mint)
  rect(10,6,500,6,'#cfe6b8')
  rect(10,74,500,7,green)
  panel(18,17,54,50,green)
  rect(41,26,8,18,white)
  for(let i=0;i<4;i++)rect(33+i*3,33+i*4,24-i*6,4,white)
  rect(29,54,32,4,white)
  rect(29,50,4,4,white)
  rect(57,50,4,4,white)
  text(94,52,'Mac 版',ink,32)
  text(238,51,cpu)
  save('download-'+arch)
}
start(832,186,paper)
;['Dinoside は、画面の端に置いて楽しむドット絵のゲームです。',
  '細長いウィンドウの中で、恐竜たちが思い思いに暮らしています。',
  '恐竜の世界を画面の上下左右、好きな場所に置いてみましょう。',
  '作業のあいまに、恐竜たちのようすをのぞいてみませんか？'
].forEach((s,i)=>text(30,40+i*36,s))
save('intro')
start(832,380,paper)
panel(3,3,826,62,green)
text(28,45,'Mac で初めて開くとき',white,32)
text(694,43,'macOS 14+',gold)
text(28,102,'ZIP を展開し、Dinoside を「アプリケーション」に移します。')
text(28,140,'Apple の公証を受けていないため、警告が出る場合があります。')
text(28,180,'配布元とファイルを確認し、信頼できる場合だけ進んでください。',rust)
panel(26,205,780,142,white)
text(48,243,'システム設定',green)
text(206,243,'>',rust)
text(240,243,'プライバシーとセキュリティ',green)
rect(48,260,734,3,'#dbb77b')
text(48,310,'Dinoside',ink,32)
text(324,308,'セキュリティ',green)
text(497,308,'>>',rust)
panel(556,275,222,50,green)
text(594,309,'このまま開く',white)
save('mac-launch')
