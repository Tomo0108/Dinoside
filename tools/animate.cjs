const fs=require("fs"),path=require("path");
const sharp=require(process.env.SHARP_PATH||path.join(process.env.USERPROFILE,'.cache','codex-runtimes','codex-primary-runtime','dependencies','node','node_modules','sharp'));
(async()=>{
 for(const name of process.argv.length>2?process.argv.slice(2):['sky','volcano','ford','shoal']){
  const width=name==='widecloud'?1920:name==='walk'?480:960, height=name==='walk'?324:name==='gait'?660:148;
  const raw=fs.readFileSync(path.join(__dirname,"../tests/output",name+".rgb")), n=raw.length/(width*height*3);
  const out=path.join(__dirname,"../previews",name+".gif");
  await sharp(raw,{raw:{width,height:n*height,channels:3,pageHeight:height}})
   .gif({loop:0,delay:(name==='archflight'||name==='glider')?Array.from({length:n},(_,i)=>i%3===2?40:30):name==='life'?150:name==='walk'?50:name==='gait'?60:100,effort:4,dither:0.1,interFrameMaxError:4}).toFile(out);
  const meta=await sharp(out,{animated:true}).metadata();
  console.log(out,meta.width,meta.pageHeight,meta.pages,fs.statSync(out).size);
  if(meta.pages!==n || meta.pageHeight!==height)throw Error('Missing frames');
 }
})();








