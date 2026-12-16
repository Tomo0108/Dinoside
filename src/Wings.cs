using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;

partial class World {
 static bool Archaeopteryx(Fossil f){return f.name.StartsWith("Archaeopteryx ",StringComparison.Ordinal);}
 static readonly Anatomy birdRig=new Anatomy(73,56,77,54,80,65,0,4,11,0x82543b);
 static Anatomy BodyPlan(Fossil f){
  return Archaeopteryx(f)?birdRig:rigs[atlasIndex[f.kind]];
 }
 // Quantize alpha before resampling, keeping the cream feather bars intact.
 static Bitmap Original(string name,Rectangle source,int width){
  using(var tile=ImageAsset(name).Clone(source,PixelFormat.Format32bppArgb)){
   var bits=tile.LockBits(new Rectangle(0,0,tile.Width,tile.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
   var raw=new int[tile.Width*tile.Height];Marshal.Copy(bits.Scan0,raw,0,raw.Length);
   for(int i=0;i<raw.Length;i++){
    int c=raw[i],a=(int)((uint)c>>24);
    bool ink=name=="arch-rich"?a>=236||a>195&&(c>>8&255)<135:a>=120;
    raw[i]=ink?c|unchecked((int)0xff000000):0;
   }
   Marshal.Copy(raw,0,bits.Scan0,raw.Length);tile.UnlockBits(bits);
   var scaled=new Bitmap(width,(int)Math.Round(width*tile.Height/(double)tile.Width));
   using(var g=Graphics.FromImage(scaled)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.PixelOffsetMode=PixelOffsetMode.Half;
    g.DrawImage(tile,new Rectangle(0,0,scaled.Width,scaled.Height),0,0,tile.Width,tile.Height,GraphicsUnit.Pixel);
   }
   return scaled;
  }
 }
 class WingFrame {
  public int w,h,ox,oy;
  public int[] colors;
  public WingFrame(bool bird,int frame,int width){
   int row=frame/2,col=frame%2;
   int top=bird?(row==0?0:449):new[]{0,392,733}[row];
   int bottom=bird?(row==0?449:887):new[]{392,733,1086}[row];
   int cell=bird?887:724;
   int centerY=bird?new[]{273,298,649,635}[frame]:new[]{309,309,567,567,856,856}[frame];
   // Anchor at the thorax rather than at the tips of the moving wings.
   int centerX=bird?new[]{524,526,529,526}[frame]:new[]{343,346,355,350,338,353}[frame];
   using(var bmp=Original(bird?"arch-rich":"ptera-rich",new Rectangle(cell*col,top,cell,bottom-top),width)){
    w=bmp.Width;h=bmp.Height;
    ox=(int)Math.Round(centerX*w/(double)cell);oy=(int)Math.Round((centerY-top)*w/(double)cell);
    colors=new int[w*h];
    var bits=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
    Marshal.Copy(bits.Scan0,colors,0,colors.Length);bmp.UnlockBits(bits);
    for(int i=0;i<colors.Length;i++){
     int c=colors[i],a=(int)((uint)c>>24);
     if(a<79){colors[i]=0;continue;}
     int rgb=c&0xffffff;
     int ink=Mix(0x241927,rgb,Clamp((a-50)/176.0));
     // Sky haze lifts the outlines and cools the membrane in the distance.
     colors[i]=bird?ink:Mix(ink,0xb5cbe0,width<=30?.43:.23);
    }
   }
  }
 }
 static Dictionary<int,WingFrame> flightArt=new Dictionary<int,WingFrame>();
 void WingSprite(bool bird,int frame,int width,int x,int y,int dir,double opacity){
  int key=(bird?10000:0)+frame*1000+width;
  WingFrame sprite;
  if(!flightArt.TryGetValue(key,out sprite))flightArt[key]=sprite=new WingFrame(bird,frame,width);
  for(int j=0;j<sprite.h;j++)for(int i=0;i<sprite.w;i++){
   int c=sprite.colors[j*sprite.w+i];if(c==0)continue;
   Tint(x+dir*(i-sprite.ox),y+j-sprite.oy,c,opacity);
  }
 }
 static readonly int[] wingCycle={0,0,1,2,3,4,4,5,2,1};
 void Pterosaur(int x,int y,int dir,int width,double phase,double beat,double alpha){
  double t=phase/(2*Math.PI);
  double f=t-Math.Floor(t);
  int frame=beat<.3?2:wingCycle[(int)(f*wingCycle.Length)];
  if(beat<.66&&(frame==0||frame==4))frame=frame==0?1:3;
  int cy=Math.Max(y,(int)(width*.44)+3);
  WingSprite(false,frame,width,x,cy,dir,alpha);
 }
 // The saved wait counter measures elapsed flight time while gliding.
 bool BirdTrip(Animal a,double dt){
  if(a.f.kind!=20)return false;
  bool glide=!Archaeopteryx(a.f);
  double speed=glide?(bands>1?49:72):(bands>1?43:58);
  if(a.mode!="glide"){
   if(episode!=0||a.age<16||a.until>time||a.mode!="walk"&&a.mode!="look"||a.motion<.1||
      storm>0||fire>0||day<.26||day>.7||a.alarmUntil>time||R()>.46)return false;
   int heading=a.facing;
   double room=(heading>0?w-a.x:a.x)-Span(a)*.65;
   if(room<speed*(glide?2.24:1.9))return false;
   a.pending=0;a.dir=heading;a.wait=0;
   a.Act("glide",time+Math.Min(glide?4.8:5.3,room/speed+.4));
  }
  double space=(a.dir>0?w-a.x:a.x)-Span(a)*.57;
  if(storm>0||fire>0||space<speed*.68)a.until=Math.Min(a.until,time+.98);
  double left=a.until-time;
  if(left<=0&&a.altitude<.02){
   a.altitude=0;a.wait=0;a.Act("look",time+1.5);Move(a,0,dt);return true;
  }
  if(a.wait==0&&a.altitude>.35)a.wait=1.35;
  a.wait+=dt;
  a.walkOrigin=a.x;
  double run=Smooth(Clamp(a.wait/.48)),brake=Smooth(Clamp(left/.78));
  double target=Math.Min(speed*(.18+.82*run)*brake,Math.Max(0,space*1.8));
  a.velocity=Approach(a.velocity,a.dir*target,dt*126);
  a.x=Math.Max(1,Math.Min(w-1,a.x+dt*a.velocity));a.walkDelta=a.x-a.walkOrigin;
  a.crouch=Approach(a.crouch,.21*Math.Sin(Math.PI*Clamp(a.wait/.27)),dt*3);
  double lift=Smooth(Clamp((a.wait-.19)/1.09))*Smooth(Clamp((left-.09)/1.38));
  if(glide){
   // A single shallow take-off followed by a continuous forward glide.
   // Carry forward speed almost to the ground, then brake.
   double climb=Smooth(Clamp((a.wait-.32)/1.05));
   double approach=Smooth(Clamp((left-.26)/1.42));
   double descent=1-.067*Math.Max(0,a.wait-1.37);
   lift=.50*climb*approach*descent;
  }
  a.altitude=Approach(a.altitude,lift,dt*(glide?.74:1.75));
  return true;
 }
 // Project a fan of overlapping primary feathers around the shoulder.
 // The wrist leads the tips on the downstroke and folds on recovery.
 void BirdWing(int x,int y,int dir,int size,double angle,double lag,bool far){
  double span=size*(far?.296:.34);
  double high=Clamp(Math.Sin(angle)),low=Clamp(-Math.Sin(angle));
  double spread=1-high-low;
  double fold=Clamp(lag)*.55;
  for(int pass=0;pass<2;pass++)for(int k=0;k<14;k++){
   double f=k/13.0;
   double lift=angle+lag*f;
   double tipX=far?(.06+.75*f+.18*Math.Sin(f*Math.PI)+spread*.26)*span:
    -span*((.68+.15*Math.Sin(f*Math.PI)-.15*f)*high+
     (.65-.64*f+.1*Math.Sin(f*Math.PI))*low+(.45+.61*f)*spread);
   double tipY=-span*(.16+.86*f)*Math.Sin(lift)+size*(.041-.022*f)+(far?-.03:.012)*size;
   double wristX=span*(far?.08:.06-.44*spread);
   double wristY=-span*.65*Math.Sin(angle)-size*.038;
   int steps=(int)span*2+3;
   for(int j=0;j<=steps;j++){
    double t=j/(double)steps,b=2*t*(1-t);
    int px=x+dir*(int)Math.Round((b*wristX+t*t*tipX)*(1-fold));
    int py=y+(int)Math.Round(b*wristY+t*t*tipY);
    int c=t>.953?0x3d2632:t>.825?0xffe3b2:t>.72?0xb3663f:t>.42?0x31557d:0x25374e;
    if(k%3==0)c=Mix(c,0x10192b,.58);
    if(far)c=Mix(c,0x182339,.32);
    if(pass==0)c=0x1e1923;
    int radius=(t<.37?2:t<.86?1:0)+(1-pass);
    for(int v=-radius;v<=radius;v++)for(int u=-radius;u<=radius;u++)
     if(u*u+v*v<=radius*radius)Dot(px+u,py+v,c);
   }
  }
 }
 // Reuse the field sprite's head, tail and plumage. Replace the upright
 // wings with outstretched primaries and draw the legs tucked away.
 void DrawGlider(Animal a,int floor){
  Skin sprite=GetSkin(a.f);
  var plumage=sprite.painted?default(Plumage):Colors(a.f.seed);
  int width=(int)Math.Round(Span(a)),height=(int)Math.Round(width*sprite.h/(double)sprite.w);
  int x=(int)Math.Round(a.x),y=floor-(int)Math.Round(a.altitude*49);
  double stretch=Smooth(Clamp(a.altitude/.21));
  int shoulder=x+a.dir*(int)(width*.18);
  int back=y-(int)Math.Round(height*.39);
  double sweep=1.15*(1-stretch)+.09;
  int span=(int)Math.Round(width*1.24);
  Disc(x,floor,Math.Max(3,width/5),1,0x12192a,.46-.58*a.altitude);
  BirdWing(shoulder,back-1,-a.dir,span,sweep+.58*stretch,0,true);
  double extend=1-stretch;
  if(extend>0){
   for(int leg=0;leg<2;leg++){
    int root=x+a.dir*(int)(width*(.12+.07*leg));
    int length=(int)Math.Round(height*.20*extend);
    for(int j=0;j<length;j++){
     int toe=root+a.dir*(int)Math.Round((leg-.5)*j*.8);
     Dot(toe,y-(int)(height*.21)+j,0x2d2130);
     Dot(toe+a.dir,y-(int)(height*.21)+j,0x996242);
    }
   }
  }
  for(int i=0;i<width;i++){
   double u=(i+.5)/width;
   int sx=(int)(u*sprite.w);
   int tilt=(int)Math.Round((u-.68)*width*.22*stretch);
   for(int j=0;j<height;j++){
    double v=(j+.5)/height;
    if(u<.81&&v<.60-Math.Max(0,u-.68)*1.5)continue;
    if(u>=.81&&u<.85&&v<.30)continue;
    int k=(int)(v*sprite.h)*sprite.w+sx;
    if(!sprite.body[k]||sprite.data[k]==0)continue;
    int c=Mix(sprite.data[k],sprite.soft[k],.76);
    Dot(x+a.dir*(i-width/2),y-height+j+tilt,sprite.painted?c:plumage.Color(c,(int)(u*100),(int)(v*100)));
   }
  }
  BirdWing(shoulder,back,a.dir,span,sweep,0,false);
  int eyeX=x+a.dir*(int)Math.Round(width*.378);
  int eyeY=y-(int)Math.Round(height*.67-width*.044*stretch);
  Dot(eyeX-a.dir,eyeY,0xffbc51);Dot(eyeX,eyeY,0x171522);
 }
 void FeatherFlight(Animal a,int floor){
  double left=a.until-time,age=a.wait;
  double beat=2*Math.PI*(age*2.36+.093*Math.Sin(age*2.2));
  double flap=1-.93*Smooth(Clamp((age-1.12)/.61))*Smooth(Clamp((left-1.1)/.58));
  double lift=a.altitude;
  int size=(int)Math.Round(Span(a)*1.04);
  int x=(int)Math.Round(a.x)+a.dir*(int)Math.Round(size*.093);
  double height=lift*(Math.Min(49,bh*.35)+2.2*Math.Sin(age*2.2)+1.35*flap*Math.Sin(beat));
  int y=floor-(int)Math.Round(size*.182+height);
  double launch=Smooth(Clamp((age-.16)/.86)),flare=Smooth(Clamp((1.18-left)/.89));
  double pitch=(1-launch)*.22+flare*.20-(1-flare)*Clamp(1.5-left)*.18;
  double sweep=.13+flap*1.25*Math.Cos(beat);
  double unfold=Smooth(Clamp((height-1)/14));
  double angle=sweep*unfold+(1-unfold)*1.03;
  double lag=.27*flap*Math.Sin(beat)*unfold;
  Disc((int)a.x,floor,Math.Max(3,size/5),1,0x12192a,.46-.36*lift);
  BirdWing(x,y-2,a.dir,size,angle,lag,true);
  // One stable body, with a jointed tail and feet tucked back in flight.
  int key=11000+size;
  WingFrame body;
  if(!flightArt.TryGetValue(key,out body))flightArt[key]=body=new WingFrame(true,1,size);
  for(int k=0;k<2;k++){
   int root=x-a.dir*(size/17+k*2);
   double tuck=Smooth(Clamp(lift*3));
   for(int j=0;j<size*.122;j++){
    int px=root-a.dir*(int)Math.Round(j*(.45+.86*tuck));
    int py=y+(int)(size*.058)+(int)Math.Round(j*(1-.82*tuck));
    Dot(px,py,0x251d24);Dot(px+a.dir,py,0x855532);
    if(j+1>=size*.122)Dot(px+2*a.dir,py,0x251d24);
   }
  }
  for(int i=0;i<body.w;i++){
   double u=i/(double)body.w;
   double tail=Clamp((.48-u)/.48);
   int dy=(int)Math.Round((body.ox-i)*pitch+tail*tail*2*Math.Sin(age*4.3));
   for(int j=0;j<body.h;j++){
    double v=j/(double)size;
    double top=u<.36?.266:u<.49?.292:u<.665?.303:u<.745?.27:Math.Max(.15,.272-(u-.745)*1.7);
    if(v>.397||v<top)continue;
    int c=body.colors[j*body.w+i];if(c==0)continue;
    Dot(x+a.dir*(i-body.ox),y+j-body.oy+dy,c);
   }
  }
  BirdWing(x,y-1,a.dir,size,angle,lag,false);
 }
 static void CheckGlider(StreamWriter log){
  foreach(int dir in new[]{1,-1}){
   var s=new World(960,148,71);s.Instant();s.animals.Clear();
   s.arrival=s.weatherAt=500;s.day=.44;
   var a=s.Spawn(2,false);a.f=db.First(z=>z.kind==20&&!Archaeopteryx(z));
   a.x=dir==1?166:794;a.age=70;a.life=300;a.dir=a.facing=dir;a.Act("walk",20);
   for(int n=0;n<90;n++){s.Step(1.0/30);Require(a.altitude==0);}
   for(int n=0;n<40&&a.mode!="glide";n++){a.until=s.time;s.BirdTrip(a,1.0/30);}
   Require(a.mode=="glide");
   var start=a.x;
   using(var film=new Bitmap(960,360))
   using(var g=Graphics.FromImage(film))
   using(var file=dir==1?File.Create("glider.rgb"):null){
    var rgb=new byte[s.w*s.h*3];
    g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
    bool descending=false;double peak=0;
    for(int n=0;n<180;n++){
     double old=a.altitude,prev=a.x;
     s.Step(1.0/30);
     if(a.altitude>.035)Require((a.x-prev)*dir>.5);
     if(a.altitude<old)descending=true;
     if(descending)Require(a.altitude<=old);
     peak=Math.Max(peak,a.altitude);
     s.Frame();
     if(n%10==0){
      int j=n/10;
      g.DrawImage(s.bitmap,new Rectangle(j%6*160,j/6*120,160,120),(int)a.x-40,87,80,60,GraphicsUnit.Pixel);
     }
     if(file!=null){
      for(int j=0;j<rgb.Length;j++)rgb[j]=(byte)(s.p[j/3]>>(16-8*(j%3)));
      file.Write(rgb,0,rgb.Length);
     }
    }
    Require(peak>.45&&peak<=.5&&a.altitude==0&&(a.x-start)*dir>265);
    film.Save("glider-"+dir+".png");
   }
   s.bitmap.Dispose();log.WriteLine("PASS grounded walk, low glide, forward landing "+dir);
  }
 }
 public static void TestArt(){
  using(var log=new StreamWriter("art-test.txt")){
   log.AutoFlush=true;
   CheckGlider(log);
   var s=new World(960,148,319);s.Instant();
   s.animals.Clear();s.arrival=s.weatherAt=400;
   string[] names={"Archaeopteryx lithographica","Tyrannosaurus rex","Tarbosaurus bataar","Spinosaurus aegyptiacus"};
   for(int n=0;n<names.Length;n++){
    var a=s.Spawn(2,false);a.f=db.First(f=>f.name==names[n]);a.age=75;a.life=300;
    a.x=110+n*240;a.dir=a.facing=1;a.Act("walk",40);
    var skin=s.GetSkin(a.f);
    log.WriteLine(a.f.name+" "+skin.w+" x "+skin.h+" ; field width "+s.Span(a));
   }
   s.day=.46;double start=s.time;s.time+=19;s.Frame().Save("art-lineup.png");s.time=start;
   var bird=s.animals[0];
   s.animals.RemoveRange(1,3);bird.x=180;
   for(int k=0;k<30;k++){s.Step(1.0/30);Require(bird.altitude==0);}
   for(int k=0;k<32&&bird.mode!="glide";k++){
    bird.until=s.time;
    s.BirdTrip(bird,1.0/30);
   }
   Require(bird.mode=="glide");
   for(int k=0;k<6;k++){s.Step(1.0/30);}
   var copy=Decode(s.Encode());Require(copy.animals[0].mode=="glide");
   using(var strip=new Bitmap(960,600))
   using(var g=Graphics.FromImage(strip)){
    g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
    var a=copy.animals[0];double lastX=a.x,lastHeight=a.altitude;
    int shot=0;
    for(int n=0;n<164;n++){
     copy.Step(1.0/30);
     Require(Math.Abs(a.x-lastX)<2.2&&Math.Abs(a.altitude-lastHeight)<.062);
     lastX=a.x;lastHeight=a.altitude;
     if(n%3!=0||n>=24&&n<87||n>=99&&n<132||shot>=20)continue;
     copy.Frame();
     int sy=(int)Math.Min(copy.h-60,copy.Floor(a.lane)-41-a.altitude*49);
     g.DrawImage(copy.bitmap,new Rectangle(shot%5*192,shot/5*150,192,144),(int)a.x-40,sy,80,60,GraphicsUnit.Pixel);
     shot++;
    }
    Require(a.altitude==0);
    strip.Save("bird-motion.png");
   }
   copy.bitmap.Dispose();
   var landing=Decode(s.Encode());
   for(int n=0;n<45;n++)landing.Step(1.0/30);
   var airborne=landing.animals[0];Require(airborne.altitude>.95);
   landing.stormLength=landing.storm=18;
   double height=airborne.altitude;
   for(int n=0;n<39;n++){
    landing.Step(1.0/30);
    Require(airborne.altitude<=height&&height-airborne.altitude<.062);
    height=airborne.altitude;
   }
   Require(airborne.altitude==0&&airborne.mode!="glide");
   landing.bitmap.Dispose();
   log.WriteLine("PASS smooth emergency landing in rain");
   RecordSeason(s,"archflight",204,1);
   Require(bird.altitude==0&&bird.x>250);
   log.WriteLine("PASS walk, launch, mid-flight save, landing");
   s.Estuary(0);s.Instant();s.Frame().Save("spino-bank.png");
   var grazer=s.animals[1];grazer.f=db.First(f=>!f.meat&&f.kind==5);
   foreach(string action in new[]{"hunt","feed","fish","raid"}){
    grazer.mode=action;grazer.target=s.animals[0];grazer.graze=1;
    grazer.CheckDiet(s.time);
    Require(grazer.mode=="look"&&grazer.target==null&&grazer.graze==0);
   }
   var carcass=s.animals[0];carcass.Act("dead",s.time+27);grazer.lane=carcass.lane;
   grazer.goal=carcass.x;grazer.Act("forage",s.time+5);s.ApproachPlants(grazer);
   Require(grazer.mode=="look"&&!s.Scavenge(grazer)&&!s.CanHunt(grazer));
   grazer.mode="feed";grazer.target=carcass;
   var restored=Decode(s.Encode());Require(restored.animals[1].mode=="look");restored.bitmap.Dispose();
   log.WriteLine("PASS herbivore diet, carcass avoidance, save recovery");
   s.bitmap.Dispose();
  }
 }
}
