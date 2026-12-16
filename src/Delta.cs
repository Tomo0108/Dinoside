using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

partial class World {
 // Reject disconnected bits of the original canopy. Only silhouettes touching
 // the ground survive. Keep the conservative mountain mask for celestial FX.
 int skyDebris;
 void CleanSky(){
  int n=skyMask.Length;
  var rooted=new bool[n];var queue=new int[n];
  int head=0,tail=0;
  for(int k=n-w;k<n;k++)if(skyMask[k]<212){rooted[k]=true;queue[tail++]=k;}
  while(head<tail){
   int k=queue[head++],x=k%w;
   for(int j=k-w;j<=k+w;j+=w)for(int i=j-(x>0?1:0);i<=j+(x<w-1?1:0);i++){
    if(i<0||i>=n||rooted[i]||skyMask[i]>=212)continue;
    rooted[i]=true;queue[tail++]=i;
   }
  }
  skyDebris=0;
  for(int k=0;k<n;k++)if(!rooted[k]&&skyMask[k]<212){
   skyMask[k]=255;skyDebris++;
  }
 }
 bool Delta {get{return episode==0&&site!=null&&site.kind==13&&
  (site.name=="Spinosaurus aegyptiacus"||site.name=="Suchomimus tenerensis"||site.name=="Baryonyx walkeri");}}
 public void NextEstuary(){FollowingEstuary();Instant();}
 void FollowingEstuary(){
  Estuary(!Delta?0:site.name=="Spinosaurus aegyptiacus"?1:site.name=="Suchomimus tenerensis"?2:0);
 }
 void Estuary(int index){
  string name=new[]{"Spinosaurus aegyptiacus","Suchomimus tenerensis","Baryonyx walkeri"}[index%3];
  var f=db.First(z=>z.name==name&&(index%3!=0||z.bed=="Baharîje"));
  episode=hatched=0;mother=visitor=null;
  Scene(f,(f.old+f.young)*.5);
  Survey();
 }
 void StockDelta(){
  var lead=animals[0];lead.f=site;lead.lane=2;lead.x=w*.32;lead.dir=1;
  lead.age=72;lead.life=284;lead.Act("fish",time+7);
  var grazers=pool.Where(f=>!f.meat).ToArray();
  for(int i=1;i<animals.Count;i++){
   var a=animals[i];
   if(bands==1){
    int pos=(i+animals.Count/3)%animals.Count;
    a.x=(pos+.5)*w/animals.Count;
   }
   if(i%7==0){a.f=site;a.lane=a.lane/3*3+2;a.age=58;}
   else if(grazers.Length>0&&a.f.meat&&i%4!=0)a.f=grazers[i%grazers.Length];
  }
 }
 // River channels, reflected banks, small schools and reed beds.
 void Channel(int band){
  int bottom=Math.Min(h,Floor(3*band+2)+5);
  int top=Floor(3*band)-(bands==1?h:bh)*26/100;
  int depth=bottom-top;
  for(int y=top;y<bottom;y++){
   double t=(y-top)/(double)depth;
   int sy=Math.Max(0,top-1-(int)((y-top)*.68));
   double flow=Noise(y*.38,time*.67)*7;
   int water=Mix(0x227b80,0x68b7a5,t);
   for(int x=0;x<w;x++){
    int sx=Math.Max(0,Math.Min(w-1,x+(int)(flow+4*Noise(x*.04+y,time*.68))));
    double light=Noise(x*.042-time*.39,y*1.72)+.47*Noise(x*.16+time*.62,y*.96);
    int c=Mix(water,p[sy*w+sx],.59-.39*t);
    c=Mix(c,light>.65?0xffeca6:light>0?0xa1f0d8:0x104252,Math.Abs(light)*.43);
    if(y<=top+1)c=Mix(c,0x2e5343,.58);
    p[y*w+x]=c;
   }
  }
  for(int k=0;k<w/47;k++){
   int dir=k%3==0?-1:1;
   double route=Rand(917+k*97)*(w+54)+time*(8+Rand(k)*9);
   int x=(int)(route%(w+54))-27;
   int y=top+(int)(depth*(.23+.52*Rand(k+129)))+(int)(2*Math.Sin(route*.06));
   if(dir<0)x=w-x;
   SilverFish(x,y,dir,.36-.18*Clamp((y-top)/(double)depth),false);
  }
  for(int n=0;n<w/66+1;n++){
   int stem=(int)((n+.9*Rand(n+73))*66);
   for(int j=0;j<15;j++){
    int id=n*97+j;
    int x=stem+(int)(Rand(id)*27),height=3+(int)(Rand(id+56)*13);
    int lean=(int)(Rand(id+78)*8-4+2*Breeze(1));
    for(int y=0;y<height;y++){
     int xx=x+y*lean/height;
     Dot(xx,top-y, j%2==0?0x325541:0x66904d);
     if(y<height*.74)Dot(xx+1,top-y,0x98ac53);
     if(y<height*.44)Tint(xx,top+y+1,0x254e43,.46);
    }
   }
  }
 }
 void Wade(Animal a,int floor){
  int x=(int)a.x,y=floor-Math.Max(4,(int)(Span(a)*.067));
  StepSpray(a,y,0xc6f7f2);
  int extent=(int)(Span(a)*.34);
  for(int j=0;j<Math.Min(15,h-y);j++){
   int ripple=(int)(2*Noise(j*.81,time*.96));
   for(int i=-extent;i<=extent;i++){
    int xx=x+i;
    if(xx<3||xx>=w-3||y-j-1<0)continue;
    double fade=Clamp(1-Math.Abs(i)/(double)extent);
    int reflection=p[(y-j-1)*w+xx+ripple];
    int c=Mix(0x337c79,reflection,.54);
    if(j==0||j==2)c=Mix(c,0xffecac,Clamp(Noise(i*.19+time,j*2.5)+.22));
    Tint(xx,y+j,c,fade*Smooth(Clamp((15-j)/7.0))*.93);
   }
  }
 }
 void SilverFish(int x,int y,int dir,double opacity,bool vertical){
  for(int u=-7;u<=5;u++)for(int v=-2;v<=2;v++){
   if(u< -4?Math.Abs(v)>-u-5:u*u+v*v*5>25)continue;
   int c=u==3&&v==0?0x10233b:u< -4?0xe28f4f:v<0?0x215771:v==0?0x94dece:0xffedbd;
   Tint(x+dir*(vertical?v:u),y+(vertical?-u:v),c,opacity);
  }
 }
 static double Dive(Animal a,double now){
  double t=7-(a.until-now);
  return Smooth(Clamp((t-1.52)/.68))*Smooth(Clamp((3.85-t)/1.46));
 }
 bool WetField {get{return Delta||episode==1||episode==4;}}
 // The sheet of water stays fixed when a raised jaw carries the fish away.
 void Spray(int x,int y,int seed,double age,double size,int light){
  if(age<0||age>=1||size<=0)return;
  double fade=1-Smooth(Clamp((age-.26)/.74));
  double radius=2+size*(1-Math.Pow(1-age,2));
  for(int side=-1;side<=1;side+=2){
   for(int j=0;j<=16;j++){
    double angle=Math.PI*j/16;
    int px=x+side*(int)Math.Round(radius*Math.Sin(angle));
    int py=y+(int)Math.Round(radius*.18*Math.Cos(angle));
    if(j%6==seed%6)continue;
    Tint(px,py+1,0x185869,.35*fade);
    Tint(px,py,light,fade*(j<8?.82:.53));
   }
   for(int j=0;j<7;j++){
    int key=seed*53+side*117+j*31;
    double q=(age-.12*Rand(key))/(.34+.32*Rand(key+1));
    if(q<0||q>=1)continue;
    double distance=size*(.17+.81*Rand(key+2))*q;
    double height=size*(.13+.51*Rand(key+3))*4*q*(1-q);
    int px=x+side*(int)(1+distance),py=y-(int)Math.Round(height);
    Tint(px,py+1,0x4fabb8,.72*fade);
    Tint(px,py,light,.94*fade);
    if(j<3&&height>2)Tint(px-side,py+(q<.5?1:-1),0xb3ebe0,.7*fade);
   }
  }
 }
 void StepSpray(Animal a,int y,int light){
  if(a.motion<.22||Math.Abs(a.velocity)<1.1)return;
  double travel=StepLength(a),span=Span(a),speed=Math.Abs(a.velocity);
  double strength=Clamp(speed/9)*a.motion;
  var rig=BodyPlan(a.f);
  var gait=StrideFor(a);
  for(int leg=0;leg<(rig.arm>0?2:1);leg++){
   double beat=a.stride/Math.PI-2*gait.lead*leg;
   int step=(int)Math.Floor(beat);
   double distance=(beat-step)*travel;
   double age=distance/Math.Max(.01,speed*.86);
   if(age>=1)continue;
   double hip=span*((leg==0?rig.hip:rig.arm)*.01-.5);
   int x=(int)Math.Round(a.x+a.dir*(hip+travel*gait.stance-distance));
   Spray(x,y,a.id*29+step+leg*77,age,Math.Min(15,span*.13)*(.28+.72*strength),light);
  }
 }
 void CatchFish(Animal a,int x,int y,int floor){
  double t=7-(a.until-time);
  if(t<0||t>5.2)return;
  int dir=a.dir,water=floor-Math.Max(4,(int)(Span(a)*.067));
  int impact=(int)Math.Round(a.x+dir*Span(a)*.40);
  // Transform the same fish throughout the strike, lift and swallow.
  double close=Smooth(Clamp((t-1.57)/.67)),lift=Smooth(Clamp((t-2.18)/1.04));
  double tip=Smooth(Clamp((t-3.76)/.61)),gulp=Smooth(Clamp((t-4.21)/.9));
  double angle=lift*(1.42+.23*Math.Sin(t*10)*(1-tip))-tip*1.76;
  double cs=Math.Cos(angle),sn=Math.Sin(angle);
  double px=(impact+dir*(2.24-t)*17)*(1-close)+(x-dir*2)*close;
  double py=(water+4+Math.Sin(t*6))*(1-close)+(y+2)*close;
  double clear=Smooth(Clamp((water+5-py)/10));
  int draw=(int)Math.Round(gulp*19);
  for(int j=-19;j<=20;j++)for(int i=-19;i<=20;i++){
   double along=i*cs+j*sn;
   if(along< -2)continue;
   int u=(int)Math.Round(along)+draw;
   if(u< -2||u>16)continue;
   double flex=Clamp((u-6)/10.0)*Math.Sin(19*t-u*.41)*(1.35+lift)*(1-tip);
   int v=(int)Math.Round(j*cs-i*sn-flex);
   int depth=Math.Abs(v);
   bool tail=u>=12,fin=u>=5&&u<=9&&v==-3;
   if(!fin&&(tail?depth>u-12||depth==0&&u>14:depth>(u<=0||u>9?1:2)))continue;
   int c=tail||fin?depth>2?0x843e31:0xea9753:v==-2?0x14394e:v<0?0x328394:v==0?0x6bd5bd:v==1?0xffefc2:0x25576a;
   if((u==1||u==2)&&v==0)c=0x102038;
   if(v==0&&u>2&&u<10&&u==(int)(time*14)%10)c=0xffffff;
   Tint((int)Math.Round(px)+dir*i,(int)Math.Round(py)+j,c,.42+.58*clear);
  }
  for(int n=0;n<6;n++){
   double age=t-3.19-n*.146;
   if(age<0||age>.51)continue;
   int dy=(int)(py+10+age*age*130);
   if(dy<water)Tint((int)px+dir*(n%4+2),dy,0xd1ffff,1-age);
  }
  Spray(impact,water,a.id,(t-2.04)/1.29,21,0xe2ffff);
  Spray(impact,water,a.id+1,(t-2.53)/.84,12,0xb0f5ee);
 }
 // Scrape displays are a hypothesis for Cretaceous theropod traces
 // (Lockley et al. 2016, doi:10.1038/srep18952). Timing is illustrative.
 bool Scraper(Animal a){
  int k=a.f.kind;
  return episode==0&&!WetField&&ma<=145&&a.f.meat&&((k>=13&&k<=16)||(k>=21&&k<=23));
 }
 double Display(Animal a){
  if(a.mode!="court"||a.target==null||a.target.mode!="court"||a.target.target!=a||
     a.target.f.name!=a.f.name||WetField||a.dir==a.target.dir||(a.target.x-a.x)*a.dir<=0)return 0;
  double t=10+time-a.until,span=Span(a)+Span(a.target);
  return Smooth(Clamp((t-1.4)/1.2))*Smooth(Clamp((10-t)/1.3))*
    Smooth(Clamp((.67-Math.Abs(a.target.x-a.x)/span)/.10))*(1-a.motion);
 }
 bool Performer(Animal a){return a.target!=null&&a.id<a.target.id;}
 double Rake(Animal a,bool far){
  double t=10+time-a.until;
  if(t<2.5||t>=8.5)return 0;
  int stroke=(int)((t-2.5)/1.5);
  return (stroke%2==0)==far?(t-2.5)/1.5-stroke:0;
 }
 void ScrapeEarth(Animal a,int floor,int width,Anatomy rig){
  double power=Display(a);
  if(power<=0||!Scraper(a)||!Performer(a))return;
  int hip=(int)(a.x+a.dir*width*(rig.hip*.01-.5));
  for(int side=0;side<2;side++){
   double t=10+time-a.until-2.5-side*1.5;
   if(t<=.45)continue;
   int y=floor+side;
   int r=(int)(width*.107);
   for(int j=0;j<2*r*Smooth(Clamp((t-.45)/.67));j++){
    int x=hip+a.dir*(r-j+side*3);
    Tint(x,y,side==0?0x563322:0x95603c,.76*power);
    if(j%4!=1)Tint(x,y+2,0xe0b066,.55*power);
   }
   double q=Rake(a,side==0);
   for(int j=0;j<8;j++){
    double f=(q-.48-.16*Rand(j+22))/.35;
    if(f<0||f>=1)continue;
    int x=hip-a.dir*(int)(r*(.38+f*(.72+Rand(j)*1.35)));
    Tint(x,y-(int)(f*(1-f)*(9+Rand(j+30)*19)),j%2==0?0xddae78:0x74462d,power*(1-f));
   }
  }
 }
 double Chew(Animal a){return (time*(High(a)?.54:.69)+a.phase)%1;}
 void BiteLeaves(Animal a,int x,int y,int floor){
  double q=Chew(a);
  double amount=Smooth(Clamp((a.graze-.62)/.33))*Smooth(Clamp(q*9))*Smooth(Clamp((.75-q)*4));
  if(amount<=0)return;
  int dir=a.dir;
  for(int j=0;j<3;j++){
   int len=1+(int)((4-j)*amount);
   for(int i=0;i<len;i++){
    int px=x+dir*(i-1),py=y+1+(j-1)*i/2;
    Tint(px,py,0x355322,amount);
    Tint(px,py-1,j==1?0xc5d865:0x85b346,amount);
   }
  }
  for(int j=0;j<3;j++){
   double f=(q-.19-j*.09)/.47;
   if(f<0||f>=1)continue;
   int px=x+dir*(int)(2+f*(j+1)*2);
   int py=y+(int)(f*f*Math.Min(22,Math.Max(3,floor-y))-Math.Sin(f*Math.PI)*2);
   if(py>=floor)continue;
   Tint(px,py,0xb4cf5b,amount*(1-f));
   Tint(px+1,py+1,0x587e31,amount*(1-f));
  }
 }
 void Encounters(double dt){
  if(episode!=0||fire>0||storm>0||day<.25||day>.705)return;
  double phase=elapsed%29;
  if(!WetField&&phase>=2&&phase-dt<2){
   Animal first=null,second=null;double closest=160;
   foreach(var a in animals)if(Ready(a)&&a.age>=42)
    foreach(var b in animals)if(b.x>a.x&&b.x-a.x<closest&&b.age>=42&&Math.Abs(b.x-a.x-(Span(a)+Span(b))*.535)<43&&a.f.name==b.f.name&&
      a.lane/3==b.lane/3&&Ready(b)&&a.parent!=b&&b.parent!=a&&(a.parentId==0||a.parentId!=b.parentId)){
     closest=b.x-a.x;first=a;second=b;
    }
   if(first!=null&&R()<.025*(.25+.75*SeasonWeight(time/SeasonSeconds%4,0))){
    first.Act("court",time+10);second.Act("court",first.until);
    first.target=second;second.target=first;
   }
  }
  if(calm||phase<9||phase-dt>=9)return;
  foreach(var a in animals)if(Ready(a)&&CanHunt(a)&&a.energy<.86&&SeekPrey(a))break;
 }
 void Gestures(){
  foreach(var a in animals){
   var b=a.target;
   if(b==null||a.x>=b.x||b.target!=a||a.mode!=b.mode)continue;
   if(a.mode!="court"||Display(a)<.4)continue;
   double t=a.until-time;
   if(t>3.3||t<1.45||b.x-a.x>(Span(a)+Span(b))*.58+8||a.dir<0||b.dir>0)continue;
   int x=(int)((a.x+b.x)*.5);
   int top=Math.Min(Floor(a.lane)-(int)(Span(a)*GetSkin(a.f).h/GetSkin(a.f).w),
                    Floor(b.lane)-(int)(Span(b)*GetSkin(b.f).h/GetSkin(b.f).w));
   int y=Math.Max(6,top-12-(int)((3.3-t)*3));
   double alpha=.67*Smooth(Clamp((3.3-t)*3))*Smooth(Clamp((t-1.45)*3));
   string[] icon=heart;
   for(int j=0;j<icon.Length;j++)for(int i=0;i<icon[j].Length;i++){
    char c=icon[j][i];if(c=='.')continue;
    Tint(x+i-4,y+j,c=='+'?0xffe1b2:c=='#'?0x682137:0xff7595,alpha);
   }
  }
 }
 static readonly string[] heart={".##..##.","#++##**#","#*+****#","#******#",".#****#.","..#**#..","...##..."};
 public static void DeltaTest(){
  using(var log=new StreamWriter("delta.txt")){
   log.AutoFlush=true;
   var s=new World(960,148,71);s.Instant();s.weatherAt=400;
   foreach(double d in new[]{.654,.69,.716,.733,.93}){
    s.day=d;s.Frame().Save("horizon-"+(int)Math.Round(d*1000)+".png");
   }
   for(int id=0;id<3;id++){
    s.Estuary(id);s.Instant();
    Require(s.Delta&&s.animals[0].mode=="fish"&&s.animals.All(z=>!s.CanNest(z)));
    var legacy=s.Spawn(1,false);legacy.age=-4;
    var wet=Decode(s.Encode());Require(wet.animals.All(z=>z.age>=0));wet.bitmap.Dispose();
    s.animals.Remove(legacy);
    log.WriteLine(s.site.name+" pool "+s.pool.Count);
    var restored=Decode(s.Encode());
    Require(restored.Delta&&restored.animals[0].mode=="fish");
    restored.bitmap.Dispose();
    using(var stream=id==0?File.Create("delta.rgb"):null){
     for(int frame=0;frame<90;frame++){
      for(int k=0;k<3;k++)s.Step(1.0/30);
      if(id==0||frame==32)s.Frame();
      if(id==0&&(frame==22||frame==43))s.bitmap.Save("strike"+frame+".png");
      if(frame==32)s.bitmap.Save("catch"+id+".png");
      if(stream!=null){
       byte[] rgb=new byte[s.w*s.h*3];
       for(int j=0;j<rgb.Length;j++)rgb[j]=(byte)(s.p[j/3]>>(16-8*(j%3)));
       stream.Write(rgb,0,rgb.Length);
      }
     }
    }
   }
   s.Estuary(0);s.animals.Clear();s.day=.5;
   var demo=new World(480,148,1);
   demo.Begin(1);demo.time=demo.elapsed=9;demo.Instant();
   demo.reptiles=new[]{new Swimmer{x=65,y=67,id=3,direction=1,scale=1,kick=.05},new Swimmer{x=208,y=64,id=0,direction=-1,scale=.76,kick=.8}};
   demo.Frame();
   var bits=demo.bitmap.LockBits(new System.Drawing.Rectangle(0,0,demo.w,demo.h),System.Drawing.Imaging.ImageLockMode.WriteOnly,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
   System.Runtime.InteropServices.Marshal.Copy(demo.p,0,bits.Scan0,demo.p.Length);demo.bitmap.UnlockBits(bits);
   demo.bitmap.Save("sea-detail.png");demo.bitmap.Dispose();
   s.Resize(210,650);s.Estuary(0);s.Frame().Save("delta-side.png");
   s.bitmap.Dispose();
   s=new World(960,148,211);
   var theropod=db.First(z=>z.name=="Acrocanthosaurus atokensis");
   s.Scene(theropod,(theropod.old+theropod.young)*.5);s.Instant();s.animals.Clear();
   s.weatherAt=s.arrival=400;
   var actor=s.Spawn(2,false);var observer=s.Spawn(2,false);
   actor.f=observer.f=theropod;actor.age=observer.age=74;
   actor.x=382;observer.x=actor.x+(s.Span(actor)+s.Span(observer))*.54;
   actor.dir=actor.facing=1;observer.dir=observer.facing=-1;
   actor.Act("court",s.time+10);observer.Act("court",actor.until);
   actor.target=observer;observer.target=actor;
   Require(s.Scraper(actor)&&s.Performer(actor)&&!s.Performer(observer));
   RecordSeason(s,"scrape",94);Require(actor.mode=="court"&&observer.mode=="court");
   observer.f=db.First(z=>z.name=="Tyrannosaurus rex");
   s.Step(.1);Require(actor.mode!="court"&&observer.mode!="court");
   s.animals.Clear();
   for(int g=0;g<5;g++){
    var grazer=s.Spawn(g%3,false);grazer.age=77;grazer.life=200;
    grazer.f=db.First(z=>z.kind==new[]{0,2,5,7,1}[g]);
    grazer.x=90+188*g;grazer.dir=grazer.facing=1;
    grazer.goal=grazer.x+s.Span(grazer)*.46;
    grazer.Act("eat",s.time+5.9);
   }
   RecordSeason(s,"grazing",58);
   log.WriteLine("PASS wet field, scrape display and species check");
   s.bitmap.Dispose();
   s=new World(960,148,211);s.Instant();s.weatherAt=500;
   var a=s.animals[3];var b=s.animals[4];
   b.f=a.f;b.age=a.age=68;a.x=338;b.x=a.x+s.Span(a)*.89;
   a.dir=a.facing=1;b.dir=b.facing=-1;
   foreach(string mode in new[]{"lock","sleep"}){
    a.Act(mode,s.time+4);b.Act(mode,a.until);a.target=b;b.target=a;
    if(mode=="sleep"){a.crouch=b.crouch=1;b.x=a.x+13;}
    s.Frame().Save(mode+"-pair.png");
    if(mode=="sleep")Require(s.sleepGroups==1);
   }
   var hunter=s.animals.First(z=>z.f.meat);
   var prey=s.animals.First(z=>!z.f.meat&&z.f.kind>2);
   s.animals.Clear();s.animals.Add(hunter);s.animals.Add(prey);
   hunter.x=320;prey.x=354;hunter.lane=2;prey.lane=1;hunter.dir=hunter.facing=prey.dir=prey.facing=1;
   hunter.age=70;prey.age=19;prey.Act("rest",20);hunter.Act("hunt",10);hunter.target=prey;
   for(int step=0;step<270;step++){
    s.Step(1.0/30);
    if(step==19)s.Frame().Save("chase.png");
    if(hunter.mode=="feed")break;
   }
   log.WriteLine("predation "+hunter.mode+" "+prey.mode+" hp "+prey.hp);
   Require(prey.mode=="dead"&&hunter.mode=="feed");
   for(int step=0;step<63;step++)s.Step(1.0/30);
   s.Frame().Save("meal.png");
   hunter.energy=.22;
   RecordSeason(s,"feeding-cycle",78,2);
   Require(hunter.energy>.65&&hunter.mode=="feed");
   log.WriteLine("PASS sustained feeding after capture");
   s.elapsed=DaySeconds-11;s.day=.32+s.elapsed/DaySeconds-1;s.Step(.1);Require(s.episode==0);
   for(int n=0;n<200;n++)s.Step(.1);
   Require(s.episode==0&&s.day>.36&&s.day<.38);
   log.WriteLine("PASS morning hold and overlapping sleep");
   for(int i=0;i<3;i++){
    s.Begin(4);s.Instant();s.Frame().Save("audit-ford"+i+".png");
    log.WriteLine("ford "+i+" cleaned "+s.skyDebris);
   }
   s.bitmap.Dispose();
   s=new World(960,148,76);s.Instant();s.weatherAt=s.arrival=200;
   s.elapsed=DaySeconds*.36;s.day=.68;
   using(var file=File.Create("sundown.rgb")){
    byte[] rgb=new byte[s.w*s.h*3];
    for(int frame=0;frame<145;frame++){
     for(int k=0;k<3;k++)s.Step(1.0/30);
     s.Frame();
     for(int j=0;j<rgb.Length;j++)rgb[j]=(byte)(s.p[j/3]>>(16-8*(j%3)));
     file.Write(rgb,0,rgb.Length);
    }
   }
   foreach(int width in new[]{210,960,5262}){
    s.Resize(width,width==210?650:148);
    for(int k=0;k<9;k++){
     if(k<3){
      s.episode=0;
      string name=new[]{"Stegosaurus stenops","Coelophysis bauri","Tarbosaurus bataar"}[k];
      var f=db.First(z=>z.name==name);
      s.Scene(f,(f.old+f.young)/2);
     }else if(k==3)s.NorthernLights();
     else s.Begin(Math.Min(4,k-2));
     s.Frame();
     int count=s.skyDebris;s.CleanSky();Require(s.skyDebris==0);
     log.WriteLine("PASS sky audit "+width+" scene "+k+" removed "+count);
    }
   }
   s.bitmap.Dispose();
  }
 }
}
