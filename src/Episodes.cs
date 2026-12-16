using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;

partial class World {
 int episode,visit;
 Animal mother,visitor;
 int hatched;
 const double DaySeconds=180;
 double Duration{get{return episode==4?72:episode==1?54:episode==2?86:DaySeconds*(136.0/120-dayOffset);}}
 int nestX{get{return (int)(w*.46);}}
 int nestLane{get{return bands==1?2:5;}}
 public void Next(){
  visit++;
  if(visit==2||visit>5&&visit%7==2){Estuary((visit/7)%3);return;}
  int[] opening={0,1,0,2,3,4};
  int[] circuit={0,2,0,4,0,1,5,3,4};
  int next=visit<opening.Length?opening[visit]:circuit[(visit-opening.Length)%circuit.Length];
  if(next==3&&(calm||!Chance(Event.Volcano)))next=0;
  Begin(next);
 }
 void Begin(int id){
  if(id==6){PolarNight();return;}
  if(id==7){FollowingEstuary();return;}
  jungle=false;
  episode=id;mother=null;visitor=null;hatched=0;
  if(id==5){
   episode=0;
   Scene(db.First(f=>f.name=="Agilisaurus louderbacki"&&f.bed=="Shaximiao"),165,true);
   return;
  }
  if(id==4){BeginFord();return;}
  if(id==1){
   ma=80;day=.43;elapsed=storm=fire=0;animals.Clear();Build();SeaLife();Survey();return;
  }
  if(id==2){
   var f=db.First(z=>z.name=="Maiasaura peeblesorum"&&z.bed=="Two Medicine");
   Scene(f,77);day=.29;
   if(bands==1&&animals.Count>8)animals.RemoveRange(Math.Max(8,capacity*2/3),animals.Count-Math.Max(8,capacity*2/3));
   mother=animals[0];mother.f=f;mother.life=300;mother.age=88;
   visitor=animals[1];visitor.f=pool.Where(z=>z.meat).OrderBy(z=>Math.Abs(BodySize.Of(z).length-2)).FirstOrDefault()??pool.First();
   visitor.life=300;visitor.age=55;
   ResetStage();
  }else RandomSite();
 }
 void ResetStage(){
  if(episode!=2||mother==null)return;
  mother.lane=nestLane;visitor.lane=nestLane-1;
  mother.x=nestX-Span(mother)*.44;visitor.x=nestX+Math.Min(185,w*.43);
  mother.dir=1;visitor.dir=-1;
  foreach(var a in animals)if(a.parent==mother){a.lane=nestLane;}else if(a!=mother&&a!=visitor&&a.lane/3==nestLane/3){
   if(bands>1)a.lane=(a.lane+3)%12;
   else if(Math.Abs(a.x-nestX)<w*.18)a.x+=a.x<nestX?-w*.22:w*.22;
  }
 }
 static double Clamp(double x){return Math.Max(0,Math.Min(1,x));}
 double Approach(double from,double to,double amount){return from+Math.Max(-amount,Math.Min(amount,to-from));}
 // Scripted actors keep their marks, but approach them at a finite
 // acceleration and use the same distance-driven gait as free walkers.
 void NestWalk(Animal a,double goal,double limit,double dt){
  double delta=goal-a.x;
  double accel=limit>18?54:14;
  double wish=Math.Sign(delta)*Math.Min(limit,Math.Sqrt(2*accel*Math.Abs(delta)));
  a.velocity=Approach(a.velocity,wish,dt*accel);
  double step=a.velocity*dt;
  if(Math.Abs(step)>=Math.Abs(delta)){step=delta;a.velocity=0;}
  if(Math.Abs(step)>.001)a.dir=step>0?1:-1;
  a.walkOrigin=a.x;a.walkDelta=step;a.x+=step;FinishStride(a,dt);
 }
 double Departure(double t){return Smooth(Clamp((t-56)/28))*Math.Min(163,w*.36);}
 bool StageAction(Animal a,double dt){
  if(episode==3&&elapsed>6&&elapsed<41){
   double distance=Math.Abs(a.x/w-.5)*2;
   double notice=6.2+distance*2.3+Rand(a.id+42)*2.6;
   double flee=notice+1.35+Rand(a.id*83)*2.1;
   if(elapsed>=notice&&elapsed<33+Rand(a.id+29)*7){
    if(elapsed<flee){
     a.Act("startled",time+flee-elapsed);
     a.dir=a.x<w*.5?1:-1;
     Move(a,0,dt);return true;
    }
    Refuge(a,dt);return true;
   }
  }
  if(episode!=2)return false;
  double t=elapsed;
  if(a==visitor&&(calm||!a.f.meat)){a.x=w+110;return true;}
  if(a==mother||a==visitor){
   bool mom=a==mother;
   double dx=Span(mother)*.44;
   double station=nestX-dx+Departure(t);
   double biteX=nestX+20+Span(visitor)*.39;
   double charge=Smooth(Clamp((t-16.6)/2.2));
   double retreat=Smooth(Clamp((t-23)/7));
   double chase=Math.Min(w*.30,126);
   double dest=mom?station+(calm?0:charge*(1-retreat)*(dx+chase*Smooth(Clamp((t-18.6)/5)))) :
    biteX+(nestX+Math.Min(185,w*.43)-biteX)*(1-Smooth(Clamp((t-4)/11)))+
     Smooth(Clamp((t-18.2)/6))*(chase+88);
   NestWalk(a,dest,mom?(t>16&&t<24?47:18):t<18?23:57,dt);
   if(a.motion==0)a.dir=mom||t>18.2?1:-1;
   if(!mom&&t>18.2)a.dir=1;
   a.mode=mom?(!calm&&t>15&&t<25?"warn":"guard"):t>14&&t<18.2?"raid":t>=18.2&&t<24?"run":"look";
   if(!mom&&t>=16.35&&t<17.8&&Math.Abs(a.x-biteX)<6&&!eggTaken){eggTaken=true;meals++;}
   if(!mom)a.graze=Approach(a.graze,t>14.7&&t<16.65?1:0,dt*1.8);
   a.crouch=Approach(a.crouch,mom&&t<12?.46:0,dt);
   if(mom)a.graze=Approach(a.graze,((t>3&&t<9)||(t>32&&t<46))?.86:0,dt);
   if(mom&&hatched<3&&t>40+hatched*4){
    var child=Spawn(nestLane,false);child.f=mother.f;child.Link(mother);child.age=0;Hatch(child);
    child.phase=hatched;child.x=nestX+hatched*10-10;child.dir=1;child.Act("follow",time+12);child.target=mother;
    hatched++;
   }
   return true;
  }
  if(a.parent==mother){
   // Let the mother pass each hatchling before it follows her.
   double spacing=Math.Min(24,w*.062);
   double start=nestX+spacing*(a.phase-.15);
   double behind=mother.x-Span(mother)*.52-(2-a.phase)*spacing;
   NestWalk(a,t<56?start:Math.Max(start,behind),7+3*Amble(a),dt);
   return true;
  }
  double middle=nestX+Departure(t)*.67;
  if(a.lane/3==nestLane/3&&Math.Abs(a.x-middle)<Math.Min(158,w*.31)){
   a.dir=a.x<middle?-1:1;a.Act("run",time+.55);
  }
  return false;
 }
 void PaintStage(){
  if(episode==4){PaintFord();return;}
  if(episode==0||bands>1&&episode==2)return;
  var img=ImageAsset("episodes");
  using(var g=Graphics.FromImage(bitmap)){
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.PixelOffsetMode=PixelOffsetMode.Half;
   int row=episode==1?0:episode==2?2:1;
   int y=row*img.Height/3+2,ht=img.Height/3-5;
   int cut=bands==1?0:episode==1?(int)(img.Width*.42):(int)(img.Width*.31);
   if(episode==3){
    int height=bands==1?h:Floor(0)+11;
    // Match the cone to the available height even on ultrawide monitors.
    int sky=(int)(height*.385),cloud=(int)(ht*.11);
    int core=(int)(mountainW*.52);
    if(core>=w||mountainW>=w){
     g.DrawImage(img,new Rectangle(0,0,w,sky),cut,y,img.Width-2*cut,cloud,GraphicsUnit.Pixel);
     g.DrawImage(img,new Rectangle(0,sky,w,height-sky),cut,y+cloud,img.Width-2*cut,ht-cloud,GraphicsUnit.Pixel);
    }else{
     int[] src={0,(int)(img.Width*.24),(int)(img.Width*.76),img.Width};
     int[] dst={0,(w-core)/2,(w-core)/2+core,w};
     for(int j=0;j<3;j++){
      int width=dst[j+1]-dst[j],sw=src[j+1]-src[j];
      g.DrawImage(img,new Rectangle(dst[j],0,width,sky),src[j],y,sw,cloud,GraphicsUnit.Pixel);
      g.DrawImage(img,new Rectangle(dst[j],sky,width,height-sky),src[j],y+cloud,sw,ht-cloud,GraphicsUnit.Pixel);
     }
    }
   }else g.DrawImage(img,new Rectangle(0,0,w,h),episode==1&&bands>1?(int)(img.Width*.18):cut,y,img.Width-2*cut,ht,GraphicsUnit.Pixel);
  }
 }
 void Disc(int x,int y,int rx,int ry,int col,double alpha){
  for(int j=-ry;j<=ry;j++){
   int l=(int)(rx*Math.Sqrt(1-j*j/((ry+.25)*(ry+.25))));
   for(int i=-l;i<=l;i++)Tint(x+i,y+j,col,alpha);
  }
 }
 void Nest(){
  int y=Floor(nestLane),x=nestX;
  Disc(x,y-1,28,5,0x271f19,.78); PlantSprite(Plant.NestCup,x,y+5,58,23,0,0);
  for(int i=hatched;i<3;i++){
   int u=x+10*i-10,v=y-(i==1?9:6);
   if(elapsed>37+i*4)u+=(int)Math.Round(Math.Sin(time*16));
   Disc(u,v,5,7,0x60402e,1);Disc(u,v,4,6,0xd69c61,1);Disc(u-1,v-1,3,5,0xffebbb,1);
   Dot(u-2,v-2,0xaf714e);Dot(u+1,v+2,0xbb8a51);
   if(elapsed>38+i*4)for(int k=-3;k<=3;k++)Dot(u+k,v+k%2,0x614127);
  }
  if(!calm){
   if(!eggTaken&&elapsed<18.2){
    Disc(x+20,y-5,5,6,0x684332,1);Disc(x+20,y-6,4,5,0xffdf9b,1);Dot(x+21,y-8,0xa26943);
   }
   if(eggTaken&&elapsed<22){
    for(int i=0;i<10;i++)Dot(x+15+(i*7)%15,y-1-i%4,0xffe7b3);
   }
  }
  PlantSprite(Plant.NestCup,x,y+5,58,23,0,0,0,1,false,14);
 }
 void MovingAir(){
  if(episode==1){
   for(int y=0;y<h/6;y++){
    int offset=(int)(6*Math.Sin(time*1.5+y*.31)*(1-6.0*y/h));
    Array.Copy(bg,w*y+8+offset,p,w*y+8,w-16);
   }
   return;
  }
  Clouds();
  for(int band=0;band<bands;band++){
   int level=Floor(band*3);
   if(bands==1){
    for(int y=0;y<h;y++){
     if(tundra!=null||!LakeRow(y))continue;
     int shift=(int)(2.7*Math.Sin(y*2.4+time*2));
     for(int x=3;x<w-3;x++){
      int k=y*w+x;
      if(WaterSample(x,y)&&WaterSample(x+shift,y))p[k]=bg[k+shift];
     }
    }
   }
   int left=bands==1?0:w/3;
   if(bands==1&&(scene!=0||episode!=0)||bands>1&&band==0&&episode==3)continue;
   int low=level-bh/5;
   for(int x=left;x<(bands==1?w:w*.78);x++){
    if(bands==1&&!Falls(x))continue;
    int speed=(int)(time*(36+x%11)+x*41);
    for(int i=0;i<bh/19;i++){
     int y=low-(speed+i*19)%(bh/2);
     if(y<0||y>=h)continue;
     int c=bg[y*w+x];if((c&255)<156||(c>>8&255)<134)continue;
     for(int z=0;z<6;z++)if(FallingWater(x,y+z))Tint(x,y+z,0xebffff,.07+z*.04);
    }
   }
  }
 }
 void Wind(){
  if(smoke>.12||Math.Abs(airSpeed)<.12)return;
  GustTrails();
  if(snowfall>.01||tundra!=null||winter>.55)return;
  int dir=Math.Sign(airSpeed);
  double strength=Clamp(Math.Abs(airSpeed)*.65);
  for(int j=0;j<6*bands+w/120;j++){
   double px=airTravel*(23+j%13)+j*317;
   int x=(int)(px-Math.Floor(px/(w+40))*(w+40))-20;
   int y=(int)((time*(2+j%4)+j*71)%h+6*Math.Sin(j+time*2));
   if(episode==4&&y>=riverLine)continue;
   int color=j%3==0?0xffda69:0xaec85d;
   Tint(x,y,color,.94*strength);Tint(x-dir,y+(int)Math.Round(Math.Sin(time*4+j)),0xdabd47,.85*strength);
  }
 }

 sealed class SeaFrame {
  public int width,height;
  public int[] colors;
  public SeaFrame(int w,int h,int[] c){width=w;height=h;colors=c;}
  public SeaFrame(Bitmap image,Rectangle area){
   width=area.Width;height=area.Height;
   int[] raw=new int[width*height];
   using(var cut=image.Clone(area,PixelFormat.Format32bppArgb)){
    var bits=cut.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
    Marshal.Copy(bits.Scan0,raw,0,raw.Length);cut.UnlockBits(bits);
   }
   for(int k=0;k<raw.Length;k++)raw[k]=(uint)raw[k]>>24>=125?Math.Max(1,raw[k]&0xffffff):0;
   int[] soft=SoftenSprite(raw,width,height);
   colors=new int[raw.Length];
   for(int k=0;k<raw.Length;k++)if(raw[k]!=0){
    int c=Mix(raw[k],soft[k],.78);
    if(k>=width*2&&k<raw.Length-width*2&&
       (raw[k-2]==0||raw[k+2]==0||raw[k-width*2]==0||raw[k+width*2]==0))c=Mix(c,0x1a1520,.66);
    colors[k]=c;
   }
  }
 }
 static readonly int[] seaWidths={215,184,125,112};
 static readonly SeaFrame[] originals=new SeaFrame[4];
 readonly Dictionary<int,SeaFrame> marineArt=new Dictionary<int,SeaFrame>();
 static SeaFrame MarineOriginal(int id){
  int slot=id<3?0:id;
  if(originals[slot]!=null)return originals[slot];
  Rectangle area=
                 id==3?new Rectangle(34,578,969,424):new Rectangle(10,1108,1010,372);
  return originals[slot]=new SeaFrame(ImageAsset("marine"),area);
 }
 static int MarineColor(int c,int id){
  if(id!=1&&id!=2)return c;
  int l=((c>>16)*3+(c>>8&255)*6+(c&255))/10;
  int tone=id==1?0x695888:0x427945;
  int dye=l<105?Mix(0x141628,tone,l/105.0):Mix(tone,0xffefce,(l-105)/150.0);
  return Mix(c,dye,id==1?.65:.61);
 }
 SeaFrame SeaSprite(int id,int width){
  int key=width*6+id;
  SeaFrame frame;
  if(marineArt.TryGetValue(key,out frame))return frame;
  var src=MarineOriginal(id);
  int height=Math.Max(2,(int)Math.Round(width*src.height/(double)src.width));
  int[] colors=new int[width*height];
  for(int j=0;j<height;j++)for(int i=0;i<width;i++){
   int u=(int)((i+.5)*src.width/width),v=(int)((j+.5)*src.height/height);
   int c=src.colors[v*src.width+u];
   if(c!=0)colors[j*width+i]=MarineColor(c,id);
  }
  if(width>=52){
   int ex=(int)(width*(id==3?.94:.936));
   int ey=(int)(height*(id==3?.255:.06));
   int at=ey*width+ex;
   if(colors[at]!=0){
    colors[at]=0x161423;
    colors[at-1]=0xffbc4c;
    if(width>=120)colors[at-width]=0xffedb5;
   }
  }
  if(marineArt.Count>=96)marineArt.Clear();
  return marineArt[key]=new SeaFrame(width,height,colors);
 }
 void Marine(Swimmer r,int index){
  int id=r.id,dir=r.direction;
  int width=Math.Max(8,(int)Math.Round(seaWidths[id]*r.scale));
  int x=(int)r.x,y=(int)r.y;
  if(x+width<0||x-width>=w)return;
  var art=SeaSprite(id,width);
  int height=art.height;
  double opacity=dir<0?.81:1;
  int root=(int)(height*(id==3?.60:.56));
  for(int i=0;i<width;i++){
   double u=i/(double)width;
   double bend=(i-width*.5)*r.pitch;
   if(id<3)bend+=Math.Sin(1.6*elapsed+index+u*5)*Math.Max(0,u-.45)*width*.056;
   int top=y-height/2+(int)Math.Round(bend);
   for(int j=0;j<height;j++){
    int c=art.colors[j*width+i];if(c==0)continue;
    int dx=0,dy=0;
    if(j>root){
     int lever=j-root;
     // Follow the diagonal gap between rear and front flippers.
     bool fore=u>(id==3?.35:.365-.43*lever/height);
     double stroke=fore?r.kick:-.55*r.kick;

     dx=(int)Math.Round(lever*stroke*(id==3?.66:.51));
     dy=-(int)Math.Round(lever*(.16-.16*stroke));
    }
    Tint(x+dir*(i-width/2+dx),top+j+dy,c,opacity);
   }
  }
 }
 void Ocean(){
  Seaweed(false);
  Fish(false);
  for(int i=0;i<reptiles.Length;i++)Marine(reptiles[i],i);
  Fish(true);
  Seaweed(true);
  for(int i=0;i<w*h/1200;i++){
   int y=h-(int)(elapsed*(9+i%11)+i*37)%h,x=(int)(i*131+4*Math.Sin(time+i))%w;
   Tint(x,y,0xebffff,.72);
   if(i%4==0){Tint(x+1,y-1,0xffffff,.7);Tint(x+2,y,0xd3ffff,.45);Tint(x+1,y+1,0x93e7ff,.4);}
  }
 }
 public void CheckEpisodes(){
  var sample=new World(960,148,74);
  if(sample.LocalClock(new DateTime(2026,1,1,17,12,0,DateTimeKind.Utc))!="02:12 AM"||sample.AgeText()!="150 Ma")throw new Exception("clock");
  sample.zone=TimeZoneInfo.Utc;
  if(sample.LocalClock(new DateTime(2026,1,1,17,12,0,DateTimeKind.Utc))!="05:12 PM")throw new Exception("zone");
  var midnight=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
  Require(sample.LocalClock(midnight)=="12:00 AM"&&sample.LocalClock(midnight.AddHours(12))=="12:00 PM");
  sample.zone=Tokyo();
  sample.geological=false;
  sample.ma=148.64;
  Require(sample.AgeText()=="紀元前14864万年");
  foreach(int width in new[]{150,180,960}){
   var hud=new World(width,148,74);
   hud.ma=sample.ma;hud.geological=false;
   var clock=hud.ClockBounds();
   hud.UpdateClockHover(new Point(clock.Left+8,clock.Top+8));
   Require(hud.shortcutsVisible&&clock.Right<=width);
   foreach(var item in new[]{Shortcut.Settings,Shortcut.Journal}){
    var rect=hud.ShortcutBounds(item);
    hud.UpdateClockHover(new Point(rect.Left+5,rect.Top+5));
    Require(hud.hover==item&&rect.Right<=width&&!rect.IntersectsWith(clock));
   }
   hud.Frame().Save("clock-ja-"+width+".png");
   hud.UpdateClockHover(Point.Empty);Require(!hud.shortcutsVisible);
  }
  sample.ma=150;
  var forest=new World(1600,148,81);
  var fossil=db.First(f=>f.name=="Tarbosaurus bataar");
  forest.Scene(fossil,(fossil.old+fossil.young)*.5);
  forest.animals.Clear();forest.storm=17;forest.Instant();
  forest.Frame().Save("forest-rain.png");
  Require(forest.skyMask[20*forest.w+785]==255&&forest.skyMask[17*forest.w+810]==255);
  var cliffs=new World(2631,148,81);cliffs.animals.Clear();cliffs.day=.45;cliffs.Instant();
  cliffs.Frame().Save("cliffs.png");
  Require(!cliffs.Falls(1819)&&cliffs.Falls(2165)&&!cliffs.Falls(2190));
  Require(!cliffs.FallingWater(2165,44)&&!cliffs.FallingWater(2165,106));
  sample.geological=true;sample.ma=148.64;
  Require(sample.AgeText()=="148.64 Ma");
  sample.Frame().Save("clock-ma.png");sample.ma=150;
  for(int light=0;light<3;light++){
   sample.Begin(4);
   for(int j=0;j<80;j++)sample.Step(.1);
   sample.Frame().Save("ford"+light+".png");
   sample.Resize(210,650);sample.Frame().Save("ford-side"+light+".png");sample.Resize(960,148);
  }
  foreach(int id in new[]{1,2,3}){
   sample.Begin(id);
   string file=new[]{"","sea","nest","eruption"}[id];
   for(int i=0;i<500;i++){
    sample.Step(.1);
    if(i==56||i==190||i==472||id==3&&i==295)sample.Frame().Save(file+i+".png");
   }
   if(id==2){
    if(sample.hatched!=3||sample.animals.Count(z=>z.parent==sample.mother)!=3)throw new Exception("hatch");
    for(int step=0;step<205;step++)sample.Step(.1);
    sample.Frame().Save("family.png");
    sample.Begin(2);for(int step=0;step<120;step++)sample.Step(.1);
   }
   sample.Resize(210,650);sample.elapsed=19;sample.day=.47;sample.Frame().Save(file+"-side.png");sample.Resize(960,148);
  }
 }
}
