// Original pixel art. Rows contain inclusive spans of a three-toed track.
// The small master keeps each claw and both notches legible on the taskbar.
const fs = require("fs"), path = require("path");
const small = [
 [],[8,8],[7,8],[7,9],[2,2,7,9,13,13],
 [2,3,7,9,12,13],[2,4,7,9,11,13],[3,5,7,9,11,13],
 [4,12],[4,11],[5,10],[5,10],[6,10],[6,9],[],[]
];
const large = [
 [],[],[],[17,17],[16,17],[16,18],[15,18],
 [14,19],[13,19,27,27],[4,4,13,19,26,27],
 [4,5,13,19,24,27],[5,7,13,19,23,26],
 [5,8,13,19,22,26],[5,9,13,19,22,26],
 [5,10,14,18,21,26],[5,10,14,18,21,26],
 [6,11,14,19,20,25],[7,11,13,24],[8,23],[9,22],[10,21],
 [11,20],[11,20],[11,20],[11,20],[11,20],
 [12,19],[13,18],[],[],[],[]
];
const soil=0xe1a65e, sun=0xffd892, grit=0xc78848, edge=0x99572f;
function sprite(size){
 const compact=size<28, grid=compact?small:large,n=grid.length;
 function track(x,y){
  const row=grid[y]||[];
  for(let i=0;i<row.length;i+=2)if(x>=row[i]&&x<=row[i+1])return true;
  return false;
 }
 function tile(x,y){
  const a=Math.min(x,n-1-x), b=Math.min(y,n-1-y);
  return a>=0&&b>=0&&a+b>=(compact?2:4);
 }
 const stones=compact?[]:[[5,5,2],[10,3,1],[23,5,2],[26,6,1],[3,20,2],
  [6,23,1],[5,26,3],[24,23,2],[27,20,1],[22,27,1],[26,26,2]];
 return Array.from({length:n},(_,y)=>Array.from({length:n},(_,x)=>{
  if(!tile(x,y))return null;
  if(track(x,y)){
   if(!track(x,y-1)||!track(x-1,y))return 0x35211c;
   return 0x513025;
  }
  if(!tile(x,y+1))return edge;
  if(!tile(x,y-1))return sun;
  if(!compact&&!tile(x,y+2))return grit;
  if(track(x,y-1)||track(x-1,y))return sun;
  if(!compact&&track(x,y+1))return grit;
  for(const [a,b,w] of stones)if(x>=a&&x<a+w){
   if(y===b)return grit;
   if(y===b+1&&w>1)return 0xf4bd73;
  }
  return soil;
 }));
}
// Windows 32-bit BGRA DIB plus a padded 1-bit transparency mask.
function dib(size){
 const rows=sprite(size), stride=Math.ceil(size/32)*4, mask=40+size*size*4;
 const b=Buffer.alloc(mask+stride*size);
 b.writeUInt32LE(40); b.writeUInt32LE(size,4); b.writeUInt32LE(size*2,8);
 b.writeUInt16LE(1,12); b.writeUInt16LE(32,14); b.writeUInt32LE(size*size*4,20);
 const at=i=>Math.floor((i+.5)*rows.length/size);
 for(let y=0;y<size;y++)for(let x=0;x<size;x++){
  const c=rows[at(size-1-y)][at(x)];
  if(c===null)b[mask+y*stride+(x>>3)]|=128>>(x%8);
  else b.writeUInt32LE(c+0xff000000,40+4*(y*size+x));
 }
 return b;
}
const sizes=[16,20,24,28,32,40,48,56,64,72,96,128,256], images=sizes.map(dib);
const dir=Buffer.alloc(6+sizes.length*16);
dir.writeUInt16LE(1,2);dir.writeUInt16LE(sizes.length,4);
let offset=dir.length;
sizes.forEach((n,i)=>{
 const j=6+i*16;dir[j]=dir[j+1]=n%256;
 dir.writeUInt16LE(1,j+4);dir.writeUInt16LE(32,j+6);
 dir.writeUInt32LE(images[i].length,j+8);dir.writeUInt32LE(offset,j+12);
 offset+=images[i].length;
});
fs.writeFileSync(path.join(__dirname,"../art/Dinoside.ico"),Buffer.concat([dir,...images]));



