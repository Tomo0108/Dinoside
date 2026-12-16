using System;
using System.IO;
using System.Linq;

partial class World {
 // Seasons follow the saved simulation clock, including while staying at one site.
 const double SeasonSeconds=96;
 double spring,summer,autumn,winter,snowfall,snowDepth;
 int Prevailing{get{return (site.seed&1)==0?1:-1;}}
 double CloudPosition{get{return airTravel*1.36+time*.22*Prevailing+episode*43+scene*59;}}
 static double SeasonWeight(double phase,int index){
  double d=Math.Abs(phase-index);
  return Smooth(Clamp((.71-Math.Min(d,4-d))/.42));
 }
 void SeasonClock(){
  if(jungle){spring=1;summer=autumn=winter=snowfall=snowDepth=0;return;}
  double years=time/(4*SeasonSeconds);
  int year=(int)Math.Floor(years);
  double phase=(years-year)*4;
  spring=SeasonWeight(phase,0);summer=SeasonWeight(phase,1);
  autumn=SeasonWeight(phase,2);winter=SeasonWeight(phase,3);
  snowfall=snowDepth=0;
  if(winter<=0||episode==1||fire>0||episode==3&&elapsed<47)return;
  int key=year*731+124;
  if(CloudRandom(key)>.36)return;
  double age=(phase-2.72)*SeasonSeconds-CloudRandom(key+1)*27;
  double clear=1-Overcast();
  snowfall=clear*winter*Smooth(Clamp(age/5))*Smooth(Clamp((28-age)/6));
  snowDepth=clear*winter*Smooth(Clamp(age/25))*Smooth(Clamp((65-age)/23));
 }
 int Leaves(int c,int seed){
  int light=((c>>16)+2*(c>>8&255)+(c&255))/4;
  double value=Clamp(light/177.0);
  int color=Mix(0x234831,0xbddd68,value);
  if(autumn>0)color=Mix(color,Mix(0x633126,Rand(seed)>.46?0xffb52c:0xf36721,value),autumn);
  if(winter>0)color=Mix(color,Mix(0x213744,0xb4c9c6,value),winter);
  if(summer>0)color=Mix(color,Mix(0x0c3d34,0x59b444,value),summer);
  return Mix(c,color,.35+.45*autumn+.24*winter);
 }
 // Use the original painting, before weather, sun glare and ripples.
 // Reflections share the trees' colours but must stay part of the water.
 double FoliageWeight(int i,int y){
  if(episode==4&&y>=riverLine)return 0;
  if(tundra!=null||LakeRow(y))return 0;
  if(bands==1){
   double level=y/(double)h;
   if(episode==2&&level>=.63&&level<.79)return 0;
   if(episode==0&&scene==0&&level>=.72&&level<.89)return 0;
   if(episode==0&&scene==2&&level>=.64&&level<.78)return 0;
  }
  int c=bg[i],r=c>>16,g=c>>8&255,b=c&255;
  if(g<=b+8||g<=r+3)return 0;
  return Smooth(Clamp((g-b-8)/28.0))*Smooth(Clamp((g-r-3)/19.0));
 }
 void SeasonTerrain(){
  if(jungle)return;
  bool sea=episode==1;
  int hue=sea?Mix(Mix(0x91eed1,0x0097a1,summer),0xca8940,autumn):Mix(Mix(0xffe399,0x4eb879,summer),0xff7b23,autumn);
  hue=Mix(hue,sea?0x284579:0xb9d8f2,winter);
  double strength=sea?.12+winter*.21:.044+autumn*.085+winter*.17;
  for(int y=0;y<h;y++){
   int row=y*w;
   for(int x=0;x<w;x++){
    int i=row+x;
    if(!sea&&i<skyMask.Length&&skyMask[i]>0)continue;
    int c=p[i];
    if(!sea){
     double foliage=FoliageWeight(i,y);
     if(foliage>0){
      if(snowDepth>0&&y>0&&(bg[i-w]&255)>(bg[i]&255)+18&&Rand(i+811)<snowDepth)
       c=Mix(c,0xf0faff,.91*snowDepth*foliage);
      else c=Mix(c,Leaves(c,(int)(Noise(x*.052,y*.084)*8)),foliage);
     }
    }
    p[i]=Mix(c,hue,strength);
   }
  }
  if(sea||episode==4)return;
  for(int band=0;band<bands;band++){
   int floor=Floor(band*3);
   for(int i=0;i<w/13;i++){
    int key=i+band*579;
    int x=(int)(w*Rand(key+87)),y=floor+(int)(Rand(key+171)*6)-2;
    if(spring>.1&&Rand(key+519)>.68&&!Delta){
     Tint(x,y-3,0xffafad,spring);Tint(x+1,y-3,0xfff7dc,spring);Tint(x,y-2,0xffd340,spring);
    }
   }
  }
 }
 void Flurries(){
  if(episode==1||snowfall+autumn<.005)return;
  bool snow=snowfall>0;
  if(!snow&&(fire>0||storm>0||episode==4||tundra!=null))return;
  double power=snow?snowfall:autumn*.69;
  int count=w*h/(snow?540:7400);
  for(int n=0;n<count;n++){
   double z=Rand(n+531),speed=snow?11+z*21:9+z*12;
   double x=w*Rand(n+57)+airTravel*(4+z*6)+Math.Sin(time*(.6+z)+n)*(snow?3:11);
   int px=(int)(x-w*Math.Floor(x/w));
   int py=(int)((time*speed+Rand(n+72)*h)%h);
   int c=snow?0xf5fdff:n%2==0?0xdf6723:0xffbd44;
   Tint(px,py,c,power*(.45+.54*z));
   if(z>.68){Tint(px+1,py,c,power*.59);Tint(px,py+1,c,power*.5);}
  }
 }
 // The lake, even with a wooded shore, has a clear line of sight to the sky.
 // The lower, enclosed parts of the vertical ravine are beneath the canopy.
 bool UnderTrees(int band){
  return band>0&&bands>1&&episode==0&&tundra==null&&!Delta&&scene==2;
 }
 double GapLight(int x,int y,int radius){
  if(x-radius<0||x+radius>=w||y<2||y+2>=skyH)return 0;
  double centre=0,left=0,right=0;
  for(int j=-2;j<=2;j++){
   int i=(y+j+12)*w+x;
   centre+=Clamp(billows[i]);
   left+=Clamp(billows[i-radius]);
   right+=Clamp(billows[i+radius]);
  }
  return Smooth(Clamp((.45-centre*.2)*2.8))*Smooth(Clamp((Math.Min(left,right)*.2-.15)*2.6));
 }
 int openings;
 void Shafts(){
  openings=0;
  if(episode!=0||fire>0||storm>0||snowfall>.01||skyMask==null)return;
  double elevation=Math.Sin((day-.24)*Math.PI*2);
  double light=Smooth(Clamp((elevation-.20)*2.4))*(1-smoke);
  if(light<=0)return;
  double since=time-lastRain;
  // The open forest lake and estuary have a visible moving sun.
  // Keep the post-rain rainbow, without a second source of light.
  if(scene!=2&&since>=0&&since<20){
   double fade=Smooth(Clamp(since/3))*Smooth(Clamp((20-since)/7));
   int sun=(int)(w*OrbTrack((day-.24)*2)),r=OrbRadius(false);
   int cy=OrbHeight(r,elevation);
   int y=Math.Max(3,Math.Min(skyH-3,(int)(skyH*.26)));
   double obscured=1-Smooth(Clamp((DiscExposure(sun,cy,r)-.63)/.32));
   if(OpenSky(sun,cy)&&obscured>0){
    for(int offset=-9;offset<=9;offset++){
     int x=sun+offset*12;
     if(!OpenSky(x,y))continue;
     double gap=Math.Max(GapLight(x,y,21),GapLight(x,y,43));
     double amount=light*fade*gap*obscured*(1-.065*Math.Abs(offset));
     if(amount<.015)continue;
     openings++;
     double slope=(x-sun)/(double)Math.Max(1,Floor(0)-cy);
     LightColumn(sun,cy,Floor(0)-cy,slope,11+4*Rand(offset+791),amount*.25,offset+197);
    }
   }
  }
  for(int band=1;band<bands;band++){
   if(!UnderTrees(band))continue;
   int start=Floor((band-1)*3+2)+6;
   int height=Floor(band*3)-start;
   for(int side=0;side<2;side++){
    int key=site.seed%33191+band*907+side*137;
    double t=time/19+Rand(key),life=t-Math.Floor(t);
    int seed=key+(int)t*8473;
    if(CloudRandom(seed)<.34)continue;
    double fade=Smooth(Clamp(life*4))*Smooth(Clamp((1-life)*3.5));
    double edge=.08+.17*CloudRandom(seed+1);
    double source=w*(side==0?edge:1-edge)+(life-.5)*12*Prevailing;
    LightColumn(source,start,height,.32*Math.Cos((day-.24)*Math.PI*2),14+12*Rand(seed+5),light*fade*.42,seed);
   }
  }
 }
 void LightColumn(double source,int start,int height,double angle,double beam,double power,int seed){
  int color=autumn>.5?0xffd58e:0xfff6c7;
  for(int j=0;j<height&&start+j<h;j++){
   double depth=j/(double)height;
   double centre=source+j*angle;
   double radius=beam*(.46+depth);
   double light=power*Smooth(Clamp(depth*6))*Smooth(Clamp((1-depth)*3));
   double split=.21+.065*Math.Sin(time*.6+seed);
   int i=(start+j)*w;
   for(int x=Math.Max(0,(int)(centre-radius));x<Math.Min(w,centre+radius);x++){
    double u=(x-centre)/radius;
    double stripe=Smooth(Clamp(1-Math.Abs(u+split)*5))+.64*Smooth(Clamp(1-Math.Abs(u-.2)*9));
    double opacity=light*(.46*Smooth(Clamp(1-u*u))+.63*stripe);
    p[i+x]=Mix(p[i+x],color,opacity);
   }
  }
 }
 // Remove fixed painted shafts from the open water, retaining caustics and reef.
 void OpenWater(){
  for(int y=0;y<h*.73;y++){
   double t=y/(double)h;
   int water=Mix(0x00c7cf,0x02759f,t);
   double mix=Smooth(Clamp((t-.075)/.13))*Smooth(Clamp((.73-t)/.22));
   for(int x=0;x<w;x++){
    int i=y*w+x,c=bg[i];
    double a=mix*Smooth(Clamp(((c>>8&255)-88)/72.0))*.96;
    bg[i]=Mix(c,water,a);
   }
  }
 }

 void Fliers(){
  if(jungle||episode==1||fire>0||episode==4&&fordLight==2)return;
  double light=(episode==4?1:Clamp(Math.Sin((day-.24)*Math.PI*2)*4))*(1-Overcast());
  if(light<=0)return;
  double scroll=time*18;
  const int spacing=930;
  int first=(int)Math.Floor(scroll/spacing);
  for(int j=first-1;j<first+2+w/spacing;j++){
   int seed=site.seed%2431+j*971;
   double centre=j*spacing-scroll+Rand(seed)*spacing*.41;
   int count=1+(int)(Rand(seed+68)*2.99);
   for(int i=0;i<count;i++){
    double x=centre+36*i+Rand(seed+i*31)*13;
    if(x< -22||x>w+22)continue;
    int dir=Prevailing;
    int cx=(int)Math.Round(dir<0?x:w-x);
    double phase=time*(4.4+.48*Rand(seed+i))+seed+i*1.7;
    double beat=Smooth(Clamp(.48+.96*Math.Sin(time*.61+i+seed)));
    int width=Rand(seed+19+i)>.62?30:26;
    double level=Math.Min(31,skyH*.235)+7*Rand(seed+23+i);
    int cy=(int)Math.Round(level+2.2*Math.Sin(phase*.17)-.8*Math.Sin(phase-.31)*beat);
    Pterosaur(cx,cy,dir,width,phase,beat,light*.76);
   }
  }
 }
 bool eggTaken;
 static void RecordSeason(World s,string name,int frames,int ticksPerFrame=3){
  using(var file=File.Create(name+".rgb")){
   byte[] rgb=new byte[s.w*s.h*3];

   for(int n=0;n<frames;n++){
    for(int k=0;k<ticksPerFrame;k++)s.Step(1.0/30);
    s.Frame();
    if(name=="stormcycle"&&(n==0||n==18||n==62||n==143||n==164))s.bitmap.Save("stormcycle"+n+".png");
    if(name=="raid"&&(n==32||n==46||n==51||n==63||n==94))s.bitmap.Save("raid"+n+".png");
    if(name=="scrape"&&n==34)s.bitmap.Save("court-pair.png");
    if(n==frames/2)s.bitmap.Save(name+".png");
    for(int j=0;j<rgb.Length;j++)rgb[j]=(byte)(s.p[j/3]>>(16-8*(j%3)));
    file.Write(rgb,0,rgb.Length);
   }
  }
 }
 static void CheckClearing(){
  using(var log=new StreamWriter("clearing.txt")){
   foreach(double hour in new[]{.49,.72,.96}){
    var s=new World(960,148,402);s.Instant();s.animals.Clear();s.elapsed=12;
    s.day=hour;s.stormLength=18;
    int[] previous=null;
    int peak=0,where=0;double maxAvg=0;
    for(int n=100;n>=-10;n--){
     s.time=50-n*.04;s.storm=Math.Max(0,n*.04);
     if(n==0)s.lastRain=s.time;
     s.Frame();
     if(previous!=null){
      int total=0,changed=0,count=0;
      for(int i=0;i<s.skyMask.Length;i++){
       if(s.skyMask[i]!=255||i%s.w<160)continue;
       int c=s.p[i],b=previous[i];
       int d=Math.Abs((c&255)-(b&255))+Math.Abs((c>>8&255)-(b>>8&255))+Math.Abs((c>>16)-(b>>16));
       count++;total+=d;if(d>60)changed++;
      }
      if(changed>peak){peak=changed;where=n;}
      maxAvg=Math.Max(maxAvg,total/(double)count);
      if(n<=10){
       log.WriteLine(hour+" "+n+" "+changed+"/"+count+" "+total/(double)count);
       Require(count>0&&changed<count/20);
      }
     }
     if(previous==null)previous=new int[s.skyMask.Length];
     Array.Copy(s.p,previous,previous.Length);
    }
    log.WriteLine("peak "+hour+" "+peak+" at "+where+" avg "+maxAvg);
    s.bitmap.Dispose();
   }
  }
 }
 public static void WeatherTest(){
  CheckClearing();
  using(var log=new StreamWriter("weather-test.txt")){
   log.AutoFlush=true;
   var s=new World(960,148,402);s.Instant();s.weatherAt=500;s.arrival=500;
   s.time=57-CloudRandom(s.site.seed)*19;s.day=.49;s.Frame();
   Require(s.cloudShade==0&&s.cloudAlpha.All(a=>a==0)&&s.billows.All(v=>v==0));
   s.Frame().Save("cloudless.png");
   s.stormLength=16;s.storm=8;s.time+=1;s.Frame();
   Require(s.cloudAlpha.Any(a=>a>0));
   s.storm=0;s.time=0;s.lastSky=-1;
   for(int k=0;k<50;k++){
    s.day=.35+k*.006;s.Frame();
    if(s.cloudShade>.8)break;
   }
   Require(s.cloudShade>.8&&s.RainPower()==0);
   s.Frame().Save("cloud-shadow.png");
   // Compare a partially covered solar disc against the same sky without sunlight.
   bool crossing=false;
   for(int k=0;k<45&&!crossing;k++){
    s.day=.39+k*.004;s.Frame();
    double path=(s.day-.24)*2;
    int r=s.OrbRadius(false),cx=(int)(s.w*s.OrbTrack(path)),cy=s.OrbHeight(r,Math.Sin(Math.PI*path));
    Array.Copy(s.skyPixels,s.p,s.skyPixels.Length);
    s.SkyLightSource(null);
    for(int i=0;i<s.skyPixels.Length;i++)
     if(s.cloudAlpha[i]>=16)Require(s.p[i]==s.skyPixels[i]);
    int hidden=0,lit=0;
    for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++){
     if(x*x+y*y>r*r)continue;
     int i=(cy+y)*s.w+cx+x;
     if(s.skyMask[i]!=255)continue;
     if(s.cloudAlpha[i]>=16)hidden++;
     if(s.cloudAlpha[i]==0&&s.p[i]!=s.skyPixels[i])lit++;
    }
    crossing=hidden>r*r&&lit>r*r;
   }
   Require(crossing);
   s.Frame().Save("sun-behind-clouds.png");
   log.WriteLine("PASS foreground clouds preserve their pixels across the solar disc");
   log.WriteLine("PASS clear sky, storm override and dry cloud shadow");
   s.bitmap.Dispose();s=new World(960,148,402);s.Instant();s.weatherAt=500;s.arrival=500;
   s.stormLength=s.storm=16;
   Require(s.RainPower()==0&&s.Overcast()==0);
   s.storm=14;Require(s.Overcast()>s.RainPower());
   var copy=Decode(s.Encode());
   Require(copy.Overcast()==s.Overcast()&&copy.RainPower()==s.RainPower());copy.bitmap.Dispose();
   s.Frame();Array.Copy(s.bg,s.p,s.p.Length);s.RainDeck(1,0,0);
   for(int i=0;i<s.skyMask.Length;i++)if(s.skyMask[i]==0)Require(s.bg[i]==s.p[i]);
   s.storm=16;
   RecordSeason(s,"stormcycle",174);
   Require(s.RainPower()==0&&s.Overcast()==0);
   log.WriteLine("PASS storm onset, reload, terrain occlusion, clearing");
   s.time=0;s.elapsed=20;s.day=.49;s.airTravel=0;s.lastRain=-100;
   int index=s.site.seed%2431;
   double shift=Rand(index+971)*930*.41;
   s.time=(shift+930-650)/18;
   s.lastSky=-1;
   RecordSeason(s,"flight",110);
   s.Choose(2);s.day=.5;s.Frame().Save("sun-nest.png");
   s.Choose(3);s.day=.5;s.Frame().Save("sun-volcano.png");
   s.NorthernLights();s.day=.5;s.Frame().Save("sun-polar.png");
   s.Choose(4);s.Choose(4);s.Frame().Save("sun-ford.png");
   s.bitmap.Dispose();
   s=new World(960,148,57);s.Instant();s.arrival=s.weatherAt=300;
   var hunter=s.animals.First(z=>z.f.meat);
   var prey=s.animals.First(z=>!z.f.meat&&z.f.kind>2);
   s.animals.Clear();s.animals.Add(hunter);s.animals.Add(prey);
   hunter.age=12;Require(!s.CanHunt(hunter));hunter.age=72;Require(s.CanHunt(hunter));
   hunter.lane=1;prey.lane=2;hunter.x=340;prey.x=368;prey.age=24;prey.Act("rest",15);
   hunter.dir=hunter.facing=-1;hunter.Act("hunt",6);hunter.target=prey;
   s.Step(.033);Require(prey.hp==1);
   s.stormLength=s.storm=22;s.Step(.033);Require(hunter.mode!="hunt");
   hunter.crouch=prey.crouch=1;hunter.Act("sleep",12);prey.Act("sleep",12);
   prey.lane=1;prey.x=340;s.SpaceAnimals(.1);
   Require(hunter.mode=="sleep"&&prey.mode=="sleep");
   log.WriteLine("PASS young predator, turn before attack, cancelled hunt, sleeping pair");
   s.bitmap.Dispose();
  }
 }
 public static void CheckFields(){
  string[] names={"lake","dry","forest","polar","estuary","ocean","nest","volcano","ford","jungle"};
  int year=0;while(CloudRandom(year*731+124)>.36)year++;
  double snow=(year*4+2.72)*SeasonSeconds+CloudRandom(year*731+125)*27+21;
  using(var report=new StreamWriter("fields.txt")){
   var sample=new World(1440,148,81);
   sample.Estuary(1);sample.Instant();sample.day=.417;sample.elapsed=11;
   sample.Frame().Save("estuary-11095.png");
   for(int k=0;k<3;k++){
    sample.Estuary(k);sample.Instant();sample.elapsed=11;
    foreach(double hour in new[]{.3,.49,.68,.94}){
     sample.day=hour;sample.Frame();
     Require(sample.Delta&&!sample.LakeRow(110));
    }
   }
   sample.bitmap.Dispose();
   foreach(bool side in new[]{false,true}){
    int tw=side?109:412,th=side?338:76;
    using(var sheet=new System.Drawing.Bitmap(tw*(side?10:4),th*(side?4:10)))
    using(var g=System.Drawing.Graphics.FromImage(sheet)){
     for(int id=0;id<names.Length;id++){
      var s=new World(side?210:804,side?650:148,81);
      if(id==1||id==2){
       var f=db.First(z=>z.name==(id==1?"Coelophysis bauri":"Tarbosaurus bataar"));
       s.Scene(f,(f.old+f.young)/2);
      }
      if(id==3)s.NorthernLights();
      if(id==4)s.Estuary(0);
      if(id>=5)s.Begin(id-4);
      s.Instant();s.elapsed=12;
      int frames=0;
      bool weather=s.episode==0;
      for(int season=0;season<4;season++){
       for(int hour=0;hour<4;hour++){
        if(id==8){
         if(hour==2)continue;
         s.fordLight=hour==3?2:hour;s.Build();
        }
        s.day=new[]{.29,.49,.705,.96}[hour];
        for(int mode=0;mode<(weather?3:1);mode++){
         s.time=season==3?snow:season*SeasonSeconds+6;
         s.lastRain=mode==2?s.time-6:-100;s.stormLength=25;s.storm=mode==1?12:0;
         s.lastSky=-1;
         var frame=s.Frame();frames++;
         if(id==2||id==4)Require(s.openings==0);
         if(weather&&(hour==3||mode==1)){
          Require(s.openings==0&&s.reflectionPower==0);
         }
         if(mode==1)Require(s.snowfall==0&&s.Overcast()==1);
         if(!side&&s.episode!=1&&s.episode!=4){
          for(int y=0;y<s.h;y++)if(s.LakeRow(y))
           for(int x=0;x<s.w;x+=7)Require(s.FoliageWeight(y*s.w+x,y)==0);
         }
         if(hour==season&&mode==(weather&&season==2?1:0)||id==8&&season==2&&hour==0)
          g.DrawImage(frame,side?id*tw:season*tw,side?season*th:id*th,tw,th);
         if(!side&&season==0&&hour==1&&mode==0)frame.Save("field-"+names[id]+".png");
        }
       }
      }
      report.WriteLine(names[id]+" "+s.w+"x"+s.h+" "+frames);
      report.Flush();s.bitmap.Dispose();
     }
     sheet.Save(side?"fields-tall.png":"fields-wide.png");
    }
   }
  }
 }
 public static void TestSeasons(){
  using(var log=new StreamWriter("seasons.txt")){
   log.AutoFlush=true;
   var s=new World(960,148,703);s.Instant();s.weatherAt=500;
   int year=0;while(CloudRandom(year*731+124)>.36)year++;
   double snow=(year*4+2.72)*SeasonSeconds+CloudRandom(year*731+125)*27;
   for(int id=0;id<5;id++){
    if(id>0)s.Begin(id);
    s.elapsed=8;
    for(int k=0;k<4;k++){
     s.time=k==3?snow+21:SeasonSeconds*k+3;s.Frame().Save("season"+id+"-"+k+".png");
    }
    if(id==2||id==4){
     int top=id==2?100:s.riverLine,bottom=id==2?113:s.h;
     for(int y=top;y<bottom;y++)for(int x=0;x<s.w;x++)Require(s.FoliageWeight(y*s.w+x,y)==0);
    }
    log.WriteLine("PASS 4 seasons field "+id);
   }
   s.Begin(1);Require(s.reptiles.All(z=>z.id>=0&&z.id<4)&&s.reptiles.Select(z=>z.id).Distinct().Count()==4);
   RecordSeason(s,"oceanlight",108);
   s.Begin(2);s.Instant();
   for(int j=0;j<120;j++)s.Step(.1);
   RecordSeason(s,"raid",124);
   Require(s.eggTaken);var resumed=Decode(s.Encode());Require(resumed.eggTaken);
   resumed.bitmap.Dispose();
   for(int j=0;j<270;j++)s.Step(.1);
   Require(s.hatched==3);
   s.calm=true;s.Begin(2);for(int j=0;j<240;j++)s.Step(.1);
   Require(!s.eggTaken);log.WriteLine("PASS nest defence, reload and calm mode");
   s.bitmap.Dispose();s=new World(960,148,373);s.Instant();s.weatherAt=200;
   s.time=snow+10;s.SeasonClock();double depth=s.snowDepth;Require(s.snowfall>0);
   RecordSeason(s,"snowfall",110);Require(s.snowDepth>depth);
   s.time=snow+76;s.SeasonClock();Require(s.snowfall==0&&s.snowDepth==0);
   log.WriteLine("PASS gradual accumulation and thaw");
   s.time=1;s.episode=0;
   var f=db.First(z=>z.name=="Tarbosaurus bataar");s.Scene(f,(f.old+f.young)*.5);
   s.day=.49;s.elapsed=20;s.Frame().Save("lake-sun.png");
   Require(!s.UnderTrees(0)&&s.openings==0);
   s.lastRain=s.time;
   for(int k=0;k<200;k++){
    s.time+=.1;s.Frame();Require(s.openings==0);
    if(k==60)s.bitmap.Save("forest-clearing.png");
   }
   log.WriteLine("PASS no shafts over forest lake after rain");
   s.Scene(db.First(z=>z.name=="Stegosaurus stenops"&&z.bed=="Morrison"&&z.old>=150&&z.young<=150),150);
   s.time=1;s.day=.49;s.elapsed=20;s.lastRain=s.time;
   bool hasGap=false;
   for(int k=0;k<160&&!hasGap;k++){
    s.airTravel=k*4.0;
    s.time+=.1;s.Frame();
    if(s.openings>0&&!hasGap){s.bitmap.Save("light-gap.png");hasGap=true;}
   }
   Require(hasGap);log.WriteLine("PASS rain gap visible");
   s.lastRain=s.time;
   RecordSeason(s,"cleft",170);
   s.time+=4;s.Frame();Require(s.openings==0);
   s.Scene(f,(f.old+f.young)*.5);s.day=.49;s.elapsed=20;
   s.Resize(210,650);s.Frame().Save("ravine-light.png");
   Require(s.UnderTrees(2)&&!s.UnderTrees(0));
   s.Resize(960,148);s.lastRain=-100;
   Require(s.capacity==9);
   s.Frame();Require(s.openings==0);log.WriteLine("PASS open lake, rain timeout, ravine and population");
   RecordSeason(s,"canopy",98);
   s.odds[(int)Event.Wind]=100;
   for(int j=0;j<2400;j++){
    double prev=s.CloudPosition;
    s.time+=.1;s.AirStep(.1);
    Require((s.CloudPosition-prev)*s.Prevailing>0);
   }
   log.WriteLine("PASS 240 seconds of prevailing wind");
   s.Choose(5);s.focus=5;
   RecordSeason(s,"jungle",90);
   var forest=Decode(s.Encode());
   Require(forest.Current==5&&forest.Encode().SequenceEqual(s.Encode()));
   forest.Resize(210,650);forest.Frame().Save("jungle-side.png");
   forest.Resize(960,148);forest.day=.94;forest.Frame().Save("jungle-night.png");
   forest.Choose(0);Require(forest.Current==0);forest.Frame();forest.bitmap.Dispose();
   using(var options=new ViewerOptions(s))using(var shot=options.Render())shot.Save("jungle-options.png");
   log.WriteLine("PASS jungle, reload, resize, night and exit");
   s.bitmap.Dispose();
  }
 }
}
