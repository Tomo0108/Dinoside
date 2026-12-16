using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Offline publisher. Only the PNGs are needed by the installed game.
class PaintSpecies {
 public static int Main(){
  try{World.PublishArt();return 0;}
  catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
partial class World {
 static readonly int[] fieldPigments={
  0xc95426,0xe79943,0x487d7d,0x586e96,0xb04438,0xd0b06c,
  0x878b42,0x724961,0x43665d,0xd8ccac,0x703e25,0x9c653c
 };
 partial class Skin {
  Skin(){}
  // The source is immutable. Profiles operate on a fresh copy before the
  // walking cutouts are made. Existing genus-specific traits take precedence.
  void Structure(int id,string group,string genus,double a,double b,int hue,bool refined){
   double t=(a+1)*.5;
   if(refined){
    if(id==0)Arch(38+12*t,16,6*b,46);
    if(id==2)Arch(65,12,5*a,36);
    if(id==14)Arch(45+10*a,15,7*b,42);
    return;
   }
   switch(id){
   case 0:
    Arch(51,39,group=="lowPlate"?-19:group=="shoulder"?-13:4*a,50);
    if(group=="shoulder")Blade(68,52,45-7*t,31+6*b,3.7,bone);
    if(group=="lowPlate")Arch(36,18,6*b,51);
    if(genus=="Stegosaurus")Arch(61,17,8*b,48);
    break;
   case 1:
    if(group=="club"){
     Arch(7,9,7*b,54);
     if(genus=="Saichania"||genus=="Tarchia"||genus=="Akainacephalus")
      Row(71,91,6,7+4*t,-4,bone,2);
     if(genus=="Pinacosaurus"||genus=="Dyoplosaurus")Arch(52,32,-8,49);
    }else{
     FieldProfile(1,group=="lightArmor"?5:group=="spiked"?4:2);
     if(group=="nodose")Blade(78,44,61-9*t,13+7*b,3+t,bone);
     if(group=="spiked")Row(24,72,7,13+7*t,-8,bone,2.6);
     if(group=="lightArmor")Arch(43,22,-5,52);
    }
    break;
   case 2:
    if(group=="longBrow")Ceratopsian(15);
    if(group=="sweptFrill"){
     Ceratopsian(14);
     Blade(63,16,39+7*b,3,4,bone);
     if(genus=="Lokiceratops")Crest(64,12,41,7,5,5,bone);
    }
    if(group=="crown"||group=="shortBrow")Ceratopsian(group=="crown"?11:2);
    if(group=="highFrill")Arch(61,16,6*b,37);
    if(genus=="Spiclypeus"||genus=="Vagaceratops")Ceratopsian(10);
    if(genus=="Triceratops")Blade(92,49,99,31,2.7,bone);
    break;
   case 3:
    if(group=="browBud")Blade(82,29,94,4+9*t,2.6,bone);
    else if(genus!="Protoceratops")Arch(75,13,-8-t*9,41);
    if(group=="beaked")Arch(93,7,4+3*t,47);
    if(genus=="Koreaceratops")Arch(29,24,11,45);
    break;
   case 4:
    if(group=="cap"){
     for(int x=X(60);x<X(96);x++)for(int y=0;y<Y(17);y++)data[y*w+x]=0;
     Crest(88,17,78+4*b,8+3*a,6+3*t,-1,hue);
    }else if(genus=="Tlatolophus")FieldProfile(4,1);
    else Arch(76,15,6*a,17);
    break;
   case 5:
    if(group=="duckbill"||group=="runner"){
     // Shorten the conspicuous Iguanodon thumb in lighter forms.
     for(int x=X(82);x<X(90);x++)for(int y=Y(39);y<Y(51);y++)data[y*w+x]=0;
    }
    Arch(51,27,group=="heavy"?7:group=="runner"?-8:5*b,48);
    if(group=="duckbill")Arch(88,9,-5,16);
    if(genus=="Tenontosaurus"||genus=="Chakisaurus")Arch(28,21,6,59);
    break;
   case 6:
    if(group=="tusk")Blade(93,15,94,23+4*t,1.45,bone);
    if(group=="armor")Row(12,71,11,6+5*t,-4,bone,2.2);
    if(group=="low")Arch(50,26,-7,50);
    if(group=="runner")Arch(57,26,5*a,45);
    break;
   case 7:
    Arch(83,14,group=="highSkull"?2:-5-3*t,24);
    for(int k=0;k<4;k++)ScaleSpot(73+k*1.3,13+3*k,1.6+t,2.5,bone);
    break;
   case 8:Arch(68,23,5+6*t,59);break;
   case 9:
    if(group=="lowSail"){
     Arch(52,24,8+7*t,58);
     // Uncurl the whip tip for the shorter, tapering tail.
     for(int i=0;i<X(20);i++)for(int j=0;j<Y(52);j++)data[j*w+i]=0;
     for(int i=0;i<X(9);i++)for(int j=0;j<h;j++)data[j*w+i]=0;
     Blade(17,61,0,65+5*b,2.7,slate);
    }
    if(group=="shortNeck"){Arch(69,20,10,50);Row(46,76,10,9+6*t,-4,bone,1.8);}
    if(group=="narrowNeck")Arch(67,22,-5,48);
    if(group=="column")Arch(53,21,6,53);
    break;
   case 10:
    if(group=="tallNeck")Arch(66,16,-5,56);
    if(genus=="Atlasaurus"||genus=="Jobaria"||genus=="Euhelopus")Arch(65,23,12,56);
    if(genus=="Europasaurus"||genus=="Bellusaurus")Arch(47,22,-7,56);
    if(genus=="Shingopana"||genus=="Bonitasaura"||genus=="Antarctosaurus")Arch(92,8,4,15);
    if(group=="wideHip")Arch(45,25,6+t*6,54);
    if(group=="column")Arch(60,23,6,56);
    if(group=="scutes")FieldProfile(10,2);
    if(genus=="Malawisaurus"||genus=="Isisaurus"||genus=="Diamantinasaurus")
     for(int k=0;k<8;k++){double x=28+k*5;ScaleSpot(x,Top(x)+4,2.5,4,0xab8557);}
    break;
   case 11:Arch(59,24,group=="longTorso"?6+t*4:-4,53);break;
   case 12:
    if(group=="deepJaw")Arch(67,21,5,48);
    if(group=="browRidge")Blade(85,9,79,1,2.7,hue);
    break;
   case 13:
    if(group=="highSpine")Arch(58,25,8+3*t,44);
    if(group=="lowBrow")Arch(91,8,-5,14);
    if(group=="brow")Arch(87,8,4*a,17);
    break;
   case 14:
    if(group=="riverJaw")ApplyStyle(5);
    if(group=="snoutCrest")Crest(88,23,77,7,3.8,-3,hue);
    Arch(45,20,-12*t,40);
    break;
   case 15:
    if(group=="tailPlume")TailFan(24,34,6+6*t,hue);
    if(genus=="Austroraptor"||genus=="Buitreraptor")Arch(89,9,-4,15);
    if(genus=="Zhenyuanlong"||genus=="Pyroraptor")Row(36,75,21,7,-6,hue,1.1);
    break;
   case 16:
    if(group=="archedSnout")Arch(94,6,5+3*t,19);
    if(group=="paddle")Crest(86,9,74,6,3,-1,hue);
    if(genus=="Barsboldia")Arch(42,26,7,48);
    break;
   case 17:
    // Don't give every abelisaurid the paired brow horns of Carnotaurus.
    FieldProfile(17,3);
    if(genus=="Rahiolisaurus"||genus=="Indosaurus")Arch(91,8,4,20);
    break;
   case 18:Row(25,70,24,5+9*t,-5,hue,1);break;
   case 19:
    for(int k=0;k<6;k++)Blade(73,42+k,49+5*b,47+k*2,2.4,hue,.41);
    break;
   case 20:
    if(group=="smallCap"||group=="shortFan")FieldProfile(20,group=="shortFan"?1:2);
    else Crest(95,12,85+5*b,6+3*a,5,-1,hue);
    break;
   case 21:
    if(group=="streamer")for(int k=0;k<2;k++)Blade(33,68,0,61+k*20,1.35,hue,.45);
    if(group=="wingBars")Bands(42,78,t>.5?4:3,hue,.46);
    if(group=="longBill"||group=="diver")Blade(92,34,100,34+3*b,2.1,amber);
    if(group=="fan"||group=="shortBill")TailFan(26,71,10+5*t,hue);
    if(group=="diver"){
     // Fold the wing along the flank instead of showing an upstroke.
     for(int i=0;i<X(80);i++)for(int j=0;j<Y(47+17*Bell(i*100.0/w,30,31));j++)data[j*w+i]=0;
     for(int k=0;k<12;k++){
      double q=k/11.0;
      Blade(74-3*q,50+13*q,54-12*Math.Sin(q*Math.PI)+2*Grain(k,3),48+18*q,2.9,
       k%3==0?0xa46c41:Mix(0x3d3945,hue,.38),.12);
     }
    }
    break;
   case 22:
    if(group=="forewing")for(int k=0;k<5;k++)Blade(72,37+k,55+k,55+2*k,1.86,hue,.32);
    break;
   case 23:
    if(group=="brush")Row(18,77,32,9+5*t,-7,hue,1.2);
    if(group=="lowRidge")FieldProfile(23,8);
    if(group=="slimJaw")Arch(53,24,-7,44);
    if(group=="deepJaw")Arch(57,24,8,44);
    if(genus=="Becklespinax")Arch(45,13,14,40);
    if(genus=="Megaraptor"||genus=="Australovenator"||genus=="Maip")
     for(int j=0;j<2;j++)Blade(70,56+j*3,79+j*3,64+j*3,1.7,bone);
    if(genus=="Masiakasaurus")for(int j=0;j<3;j++)Blade(94+j,29,97+j,24+j,1,bone);
    break;
   case 24:Arch(51,21,6*a,42);break;
   }
  }
  // Species-level illustration notes. Colours and fine ornament are artistic.
  void Notes(string name,int hue){
   switch(name){
    case "Stegosaurus stenops":Arch(52,21,6,42);break;
    case "Stegosaurus ungulatus":Row(14,31,3,12,-8,bone,1.8);break;
    case "Stegosaurus sulcatus":Arch(33,17,7,53);break;
    case "Pachyrhinosaurus perotorum":Blade(66,18,76,0,2.8,bone);break;
    case "Pachyrhinosaurus lakustai":ScaleSpot(86,42,4,4.5,0x916041);break;
    case "Psittacosaurus sibiricus":Blade(85,44,73,56,3,bone);Blade(83,30,78,20,1.65,bone);break;
    case "Psittacosaurus mongoliensis":Bands(14,43,5,0xd89a54,.42);break;
    case "Protoceratops hellenikorhinus":ScaleSpot(92,32,3,5,0xc49156);break;
    case "Parasaurolophus tubicen":Arch(77,13,4,19);Bands(66,85,5,hue,.36);break;
    case "Corythosaurus intermedius":Arch(85,11,-4,18);break;
    case "Lambeosaurus magnicristatus":Crest(88,13,81,7,8,-1,0xbe6735);break;
    case "Lambeosaurus lambei":Blade(86,9,69,4,2.4,amber);break;
    case "Iguanodon bernissartensis":Arch(45,20,6,51);break;
    case "Iguanodon galvensis":Arch(61,18,-5,51);break;
    case "Diplodocus hallorum":Arch(53,20,5,53);break;
    case "Diplodocus carnegii":Bands(20,72,9,slate,.38);break;
    case "Apatosaurus louisae":Arch(73,16,5,49);break;
    case "Allosaurus fragilis":Blade(88,10,84,0,3,rust);break;
    case "Allosaurus europaeus":Bands(61,84,4,hue,.41);break;
    case "Tyrannosaurus rex":ScaleSpot(82,5,2.9,3.6,0xa76138);break;
    case "Tyrannosaurus mcraeensis":Arch(88,12,-4,17);break;
    case "Velociraptor osmolskae":Row(68,80,8,6,-6,0x834635,1.3);break;
    case "Velociraptor mongoliensis":Bands(10,44,6,ink,.42);break;
    case "Microraptor gui":Bands(8,74,4,0x192838,.68);break;
    case "Microraptor zhaoianus":TailFan(20,34,6,slate);break;
    case "Archaeopteryx albersdoerferi":Bands(8,49,4,hue,.28);break;
    case "Archaeopteryx lithographica":Bands(8,49,6,hue,.35);break;
   }
  }
  // An anchored inverse map: dorsal contour, skull proportions, neck sweep
  // and the arc of the tail can be edited independently. The planted feet
  // stay in exactly the same place as the source rig.
  static double Bell(double x,double center,double radius){
   double q=(x-center)/radius;return Math.Abs(q)>=1?0:(1-q*q)*(1-q*q);
  }
  static int Accent(int rgb,int hue,int pattern,double x,double y,double a,double b){
   int light=((rgb>>16)*3+(rgb>>8&255)*6+(rgb&255))/10;
   if(light<45||light>219)return rgb;
   double dy=y-(38+4*b+Math.Max(0,44-x)*.36);
   double dx=(x+12*a+100+dy*.14)%(8+2*b);
   double m=dx-4-b;
   double edge=0;
   switch(pattern){
    case 0:edge=Bell(dy,0,5)*Bell(x,54,30);break;
    case 1:edge=Bell(m,0,2)*Bell(dy,0,16);break;
    case 2:edge=Bell(dy+Math.Abs(m)*1.6,0,4);break;
    case 3:edge=Bell(dy+Math.Sin(x*.22)*4,0,4);break;
    case 4:edge=Bell(Math.Sqrt(dy*dy*.4+m*m),2.5,1.5);break;
    case 5:edge=Bell(x,70,13)*Bell(dy,-8,21);break;
    case 6:edge=Bell(m,0,3)*Bell(dy,-10,14);break;
    case 7:edge=Bell(Math.Abs(dy),5,3);break;
   }
   double cheek=Bell(x,80+4*b,9)*Bell(y,19+5*a,11);
   double weight=Clamp(Math.Max(edge*.54,cheek*.71));
   if(weight==0)return rgb;
   int shade=light<120?Mix(0x181621,hue,light/120.0):Mix(hue,0xffefcf,(light-120)/135.0);
   return Mix(rgb,shade,weight);
  }
  public static Bitmap Plate(Skin basis,Fossil f,string[] row){
   int id=atlasIndex[f.kind];
   var source=new Skin{w=basis.w,h=basis.h,data=(int[])basis.data.Clone()};
   string genus=f.name.Split(' ')[0],group=row[2];
   double[] d=row.Skip(3).Take(7).Select(q=>int.Parse(q)*.01).ToArray();
   int hue=fieldPigments[int.Parse(row[10])],pattern=int.Parse(row[11]);
   bool special=Form(id,f.name.Replace(' ','_'))!=0||genus=="Amargasaurus"||genus=="Bajadasaurus"||
    genus=="Lambeosaurus"||genus=="Corythosaurus"||genus=="Hypacrosaurus"||genus=="Suchomimus"||genus=="Baryonyx";
   bool bird=Archaeopteryx(f);
   if(!bird)source.Structure(id,group,genus,d[0],d[1],hue,special);
   source.Notes(f.name,hue);
   int W=224,H=(int)Math.Round(W*source.h/(double)source.w);
   var pixels=new int[W*H];
   var colors=Colors(f.seed);
   int cut=BodyPlan(f).cut;
   double skull=d[1]*.21,neck=d[2]*4.8,back=d[3]*9,chest=d[4]*6;
   double tail=d[5]*(id==1?4:10),tip=d[6]*5;
   if(group=="deepJaw"||group=="heavy"||group=="wideHip"){skull+=.09;chest+=2;}
   if(group=="slimJaw"||group=="runner"||group=="narrowNeck"){skull-=.09;chest-=2;}
   if(group=="tallNeck")neck-=2.2;
   if(group=="diver")tail*=.45;
   if(bird){skull*=.5;neck*=.5;}
   double reach=group=="tallNeck"?5:group=="shortNeck"?-4:group=="narrowNeck"?3:0;
   if(id==10)reach+=d[2]*4;
   for(int x=0;x<W;x++){
    double u=100*(x+.5)/W;
    double headWeight=Bell(u,89,14);
    double nape=Bell(u,74,16)*neck;
    double shift=tail*Bell(u,0,34)+tip*Bell(u,22,19);
    double ridge=back*Bell(u,48+d[0]*8,28)+d[0]*5*Bell(u,64,18);
    double depth=chest*Bell(u,54,30);
    double sx=u+skull*(u-99)*headWeight+(d[2]*2.8+reach)*Bell(u,75,19);
    if(id==21&&!bird&&group=="shortBill")sx+=2.2*Bell(u,100,9);
    if(id==21&&!bird&&group=="diver")sx-=22*Bell(u,0,44);
    for(int y=0;y<H;y++){
     double v=100*(y+.5)/H;
     double torso=Clamp((cut+2-v)/21);
     double offset=shift*Clamp((95-v)/13)+nape*torso;
     offset+=ridge*torso+depth*Bell(v,cut-10,21);
     offset-=(v-17)*skull*headWeight*Clamp((49-v)/17);
     offset+=d[0]*3.4*Bell(u,85,16)*Bell(v,5,20);
     // Taper near the top margin so high crests and eyes cannot be cropped.
     double sy=v+offset*(offset>0?Clamp(v/16):1);
     if(id==8||id==9||id==10||id==11)sy-=(2+2*Bell(u,91,10))*Clamp((26-v)/18);
     double px=(u+(sx-u)*torso)*source.w*.01;
     double py=sy*source.h*.01;
     int r=0,g=0,b=0,count=0;
     for(int j=-1;j<=1;j+=2)for(int i=-1;i<=1;i+=2){
      int ix=(int)Math.Floor(px+i*source.w/(W*4.0)),iy=(int)Math.Floor(py+j*source.h/(H*4.0));
      if(ix<0||ix>=source.w||iy<0||iy>=source.h)continue;
      int c=source.data[iy*source.w+ix];if(c==0)continue;
      r+=c>>16;g+=c>>8&255;b+=c&255;count++;
     }
     if(count<2)continue;
     int rgb=(r/count<<16)|(g/count<<8)|(b/count);
     rgb=bird?rgb:colors.Color(rgb,(int)u,(int)v);
     pixels[y*W+x]=Math.Max(1,Accent(rgb,hue,pattern,u,v,d[0],d[1]));
    }
   }
   var part=MainIsland(pixels,W);
   if(part.Count<W*H*.11)throw new InvalidDataException(f.name+" disconnected");
   var raw=new int[pixels.Length];
   foreach(int k in part)raw[k]=pixels[k]|unchecked((int)0xff000000);
   var bmp=new Bitmap(W,H,PixelFormat.Format32bppArgb);
   var bits=bmp.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,bmp.PixelFormat);
   Marshal.Copy(raw,0,bits.Scan0,raw.Length);bmp.UnlockBits(bits);
   return bmp;
  }
 }
 public static void PublishArt(){
  var s=new World(960,148,43);
  var rows=File.ReadAllLines("data/portraits.tsv").Skip(1).Select(l=>l.Split('\t')).ToDictionary(r=>r[0]);
  var names=db.GroupBy(f=>f.name).Select(g=>g.First()).OrderBy(f=>f.name,StringComparer.Ordinal).ToList();
  Require(names.Count==rows.Count);
  using(var stream=File.Create("art/species.zip"))
  using(var pack=new ZipArchive(stream,ZipArchiveMode.Create)){
   foreach(var f in names){
    var entry=pack.CreateEntry(f.name.Replace(' ','_')+".png",CompressionLevel.NoCompression);
    entry.LastWriteTime=new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero);
    using(var bmp=Skin.Plate(s.TemplateSkin(f),f,rows[f.name]))
    using(var png=new MemoryStream()){
     bmp.Save(png,ImageFormat.Png);
     using(var dest=entry.Open())png.WriteTo(dest);
    }
   }
  }
  Console.WriteLine("Published "+names.Count+" plates");
 }
}
