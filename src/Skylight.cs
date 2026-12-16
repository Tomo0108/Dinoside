using System;
using System.IO;
using System.Linq;
partial class World {
 double lastRain=-100;
 static int[] spectrum={0xff564f,0xffad51,0xfff071,0x7fedab,0x73dcff,0x839cff,0xd997ed};
 double MeteorTime(out int seed){
  int cycle=(int)(time/17);
  seed=cycle*371+site.seed%911;
  return time-cycle*17-3-Rand(seed+7)*7;
 }
 // Freeze visibility before painting the night layers. A halo changes pixel
 // colour, but must not turn into an opaque obstacle for the next layer.
 byte[] openNight;
 // Keep isolated pinpoints away from the centre of the lunar track.
 // Anchor the feathering to the sky so no stars pop back on behind the moon.
 double[] lunarTrack;
 int trackHeight,trackBands;
 void PrepareLunarTrack(){
  if(lunarTrack!=null&&lunarTrack.Length==w&&trackHeight==skyH&&trackBands==bands)return;
  lunarTrack=new double[w];trackHeight=skyH;trackBands=bands;
  for(int x=0;x<w;x++){
   double u=x/(double)w;
   if(u<.2||u>.8){lunarTrack[x]=-1000;continue;}
   double lo=0,hi=1;
   for(int k=0;k<16;k++){
    double mid=(lo+hi)*.5;
    if(OrbTrack(mid)<u)lo=mid;else hi=mid;
   }
   double rise=Math.Sin(Math.PI*(lo+hi)*.5);
   lunarTrack[x]=OrbCenterY(LunarRadius(rise),rise);
  }
 }
 double StarContrast(int x,int y){
  double width=Math.Max(3,Math.Min(8,skyH*.08));
  double fade=Smooth(Clamp((Math.Abs(y-lunarTrack[x])-width*.5)/width));
  double ends=Smooth(Clamp((Math.Min(x,w-x)-.2*w)/width));
  return 1-ends*(1-fade);
 }
 int[] stormSky;
 // Rain changes the sky itself. Check occlusion against the composite
 // behind the animals, even when the cloud layer is almost transparent.
 void CaptureStormSky(){
  if(episode!=0||storm<=0||tundra!=null)return;
  if(stormSky==null||stormSky.Length!=skyMask.Length)stormSky=new int[skyMask.Length];
  Array.Copy(p,stormSky,stormSky.Length);
 }
 void NightLayers(double dark,double rain,int[] lut){
  if(episode!=0||skyMask==null)return;
  PrepareLunarTrack();
  if(openNight==null||openNight.Length!=skyMask.Length)openNight=new byte[skyMask.Length];
  double cover=Math.Max(rain,Overcast());
  double night=Smooth(Clamp((dark-.32)*1.65))*(1-cover)*(1-smoke);
  double band=w*(.36+.27*Rand(site.seed+4));
  if(bands>1)band=w*.55;
  for(int i=0;i<skyMask.Length;i++){
   openNight[i]=0;
   if(skyMask[i]==0)continue;
   int source=storm>0&&tundra==null?stormSky[i]:smoke>0?smokySky[i]:skyPixels[i];
   int expected=tundra!=null?(smoke>0?source:polarBase[i]):lut[source>>16]|lut[256+(source>>8&255)]|lut[512+(source&255)];
   if(p[i]!=expected)continue;
   openNight[i]=(byte)skyMask[i];
   if(night<=0||tundra!=null)continue;
   int x=i%w,y=i/w;
   double light=skyMask[i]*night/255;
   double thin=1-Clamp(billows[i+12*w]*.54);
   int baseTone=Mix(0x0c1437,0x514984,Clamp(y/(double)skyH));
   p[i]=Mix(p[i],baseTone,light*(.44+.31*thin));
   double dist=Math.Abs(x-band+(y-skyH*.24)*2.8);
   if(dist>115)continue;
   double grain=Noise(x*.043,y*.081)+Noise(x*.14,y*.23)*.58+.34*Noise(x*.52,y*.61);
   double glow=Clamp(1-dist/104+grain*.21);
   double dust=Clamp(1-dist/29+grain*.57);
   int tint=Mix(0x7160c9,0x75cdff,Clamp(.48+grain*.54));
   Tint(x,y,tint,light*(.45+.55*thin)*(.32*glow*glow+.21*dust));
   if(Rand(i+34)>.942)Tint(x,y,0xe6deff,light*glow*Rand(i+90)*.7*StarContrast(x,y));
  }
  NightSky(dark,Math.Max(cover,smoke));
  SkyLightSource(lut);
 }
 double StarOpening(int x,int y){
  if(!OpenSky(x,y))return 0;
  int i=y*w+x;
  return openNight[i]/255.0*(1-Clamp(billows[i+12*w]*.44)*.62);
 }
 void NightSky(double dark,double rain){
  if(episode!=0||skyMask==null||dark<.27||rain>.55)return;
  double light=Smooth(Clamp((dark-.27)/.64))*Clamp(1-rain*2);
  for(int k=1;k<=w*skyH/77;k++){
   int seed=k*73+site.seed%811;
   int x=(int)(Rand(seed)*(w-1)),y=(int)(Rand(seed+2)*(skyH-1));
   double opening=StarOpening(x,y)*StarContrast(x,y);
   if(opening==0)continue;
   double gleam=.5+.5*Math.Sin(time*(.68+Rand(seed+4)*2)+k);
   double power=light*opening*(.33+.66*Rand(seed+1))*(.51+.49*gleam);
   int color=k%7==0?0xffdf99:k%3==0?0x91cfff:0xf4f5ff;
   Tint(x,y,color,power);
   if(k%12==0&&gleam>.7)for(int u=-1;u<=1;u++)for(int v=-1;v<=1;v++){
    if(Math.Abs(u)+Math.Abs(v)==1)Tint(x+u,y+v,color,power*.38*StarOpening(x+u,y+v));
   }
  }
  int eventSeed;
  double age=MeteorTime(out eventSeed);
  if(age<0||age>3.5||!MeteorEnabled(eventSeed))return;
  int count=eventSeed%3==0?3:2;
  int side=Rand(eventSeed+9)<.5?-1:1;
  for(int n=0;n<count;n++){
   double t=age-n*(.67+Rand(eventSeed+2)*.32);
   if(t<0||t>1.32)continue;
   double distance=Math.Min(w*.31,135+Rand(eventSeed+3+n)*91);
   double middle=w*(.39+.25*Rand(eventSeed+4+n));
   if(scene==1&&bands==1&&tundra==null)middle=w*.34;
   if(scene==2&&bands==1&&tundra==null)middle=w*.55;
   if(bands>1)middle=w*.59;
   double slope=Math.Min(.36,skyH*.43/distance);
   int len=(int)(distance*(n==0?.46:.31));
   double flare=light*Smooth(Clamp(t*6))*Smooth(Clamp((1.32-t)*2.8))*(n==0?1:.73);
   for(int k=0;k<len;k++){
    double pos=distance*t-k;
    int x=(int)(middle+side*(pos-.53*distance));
    int y=(int)(2+n*3+pos*slope);
    double fade=1-k/(double)len;
    for(int j=-1;j<=1;j++){
     double visible=StarOpening(x,y+j);
     double v=Math.Sqrt(visible)*flare*fade;
     if(v<=0)continue;
     int color=k<5?0xfffbdc:Mix(0x86a0ff,0xacecff,fade);
     Tint(x,y+j,color,v*(j==0?1:k<4?.84:.34));
    }
    if(k==0)for(int d=-3;d<=3;d++)if(Math.Abs(d)>1)
     Tint(x,y+d,0xffecc4,flare*.46*StarOpening(x,y+d));
   }
  }
 }
 static int SpectralColor(double t){
  double index=Clamp(t)*6;
  int n=Math.Min(5,(int)index);
  return Mix(spectrum[n],spectrum[n+1],index-n);
 }
 // Signed radial distance in band widths. The outer bow reverses
 // the colour order, with a slightly darker sky between the arcs.
 static int RainbowPixel(int c,double d,double opacity){
  if(d< -2.55||opacity<=0)return c;
  double inner=Smooth(Clamp((d-.24)*1.4));
  c=Mix(c,0xfff4db,.10*inner*opacity);
  if(d>2.2)return c;
  double gap=Smooth(Clamp(-d*3))*Smooth(Clamp((d+1.07)*3));
  c=Mix(c,0x324982,.13*gap*opacity);
  double z=d<-.8?(-d-1.02)/1.2:d;
  double a=opacity*(d<-.8?.31:.78);
  double edge=Smooth(Clamp((z+.09)*6))*Smooth(Clamp((1.09-z)*6));
  double glow=Clamp(1-Math.Abs(z-.5)*1.22);
  c=Mix(c,0xfff5dd,glow*glow*a*.39);
  c=Mix(c,SpectralColor(z),edge*a);
  if(d>1&&d<1.54)c=Mix(c,0xffcee9,opacity*.19*Clamp(1-Math.Abs(d-1.22)*5));
  return c;
 }
 double RainbowLight(){
  double open=Clamp(1-Math.Max(RainPower(),Overcast())*1.8)*(1-smoke);
  double age=time-lastRain;
  double sun=Smooth(Clamp(Math.Sin((day-.24)*Math.PI*2)*4));
  return open*sun*Smooth(Clamp(age/3.4))*Smooth(Clamp((24-age)/8))*(1-snowfall);
 }
 // Composite over the lit clouds before drawing trees, birds and animals.
 // Comparing pixels with the unlit sky would erase the bow during sundown.
 void Rainbow(){
  if(episode!=0)return;
  double arc=RainbowLight(),age=time-lastRain;
  if(arc<=0)return;
  int radius=Math.Min((int)(w*.30),skyH*4);
  // Choose the side opposite the sun at peak visibility, once per shower.
  double origin=(day+(12-age)/DaySeconds+1)%1;
  int center=(int)(w*(origin<.49?.70:.30));
  int solarX=(int)(w*OrbTrack((day-.24)*2)),solarR=OrbRadius(false);
  int solarY=OrbHeight(solarR,Math.Sin((day-.24)*Math.PI*2));
  double thickness=Math.Max(6,Math.Min(17,skyH*.17));
  int baseY=radius+(int)(skyH*.24);
  for(int x=Math.Max(0,center-radius-45);x<Math.Min(w,center+radius+45);x++){
   for(int y=0;y<skyH;y++){
    int i=y*w+x;
    double mask=skyMask[i]/255.0;
    if(mask<=0)continue;
    double r=Math.Sqrt((x-center)*(x-center)+(y-baseY)*(y-baseY));
    double band=(radius-r)/thickness;
    double haze=1-.43*Clamp(billows[i+12*w]*.67);
    double softness=Smooth(Clamp((skyH-y)/(skyH*.3)));
    double sunDistance=Math.Sqrt((double)(x-solarX)*(x-solarX)+(y-solarY)*(y-solarY));
    double glare=Smooth(Clamp((sunDistance-solarR)/(solarR*2.3)));
    p[i]=RainbowPixel(p[i],band,arc*mask*haze*softness*glare);
   }
  }
 }
 void Skylight(double night,double rain,int[] lut){
  if(episode!=0||skyMask==null)return;
  double open=Clamp(1-Math.Max(rain,Overcast())*1.8)*(1-smoke);
  double arc=RainbowLight();
  double high=site.mapped?Clamp((Math.Abs(site.lat)-47)/14):0;
  double aurora=high*Smooth(Clamp((night-.26)/.74))*open*Clamp(.84+.29*Math.Sin(time*.12));
  double dawn=(1-smoke)*Clamp(1-Math.Abs(day-.255)/.08);
  if(aurora>0){
   for(int x=0;x<w;x++){
    double xx=x+w*.13;
    double sweep=Noise(xx*.005+time*.034,3.4)*1.93;
    double wave=Math.Sin(xx*.017+time*.31+sweep)+.54*Math.Sin(xx*.038-time*.27+sweep*.77);
    double bottom=skyH*(.488+.16*wave+.22*Noise(x*.008-time*.07,2.1));
    double beam=Clamp(.63+.2*Math.Sin(x*.29+time)+.39*Noise(x*.09+time*.29,0)+.15*Noise(x*.42,time*.5));
    double other=skyH*(.31+.17*Math.Cos(xx*.013+time*.18+sweep));
    double u=Clamp(.5+.5*Math.Cos(xx*.023+time*.34));
    int glow=Mix(0x45f3b1,0x62eaff,u);
    if(tundra!=null&&aurora>.12){
     for(int sy=(int)(polarH*.831);sy<polarH*.887;sy++){
      int p0=sy*w+x;
      double shore=Smooth(Clamp((.029-Math.Abs(sy/(double)polarH-.859))*60));
      if(p[p0]==polarBase[p0]&&(tundra[0][p0]&255)>(tundra[0][p0]>>16)+22)Tint(x,sy,glow,shore*aurora*(.16+.19*beam)*(.58+.42*Math.Sin(x*.042+time+sy*3)));
     }
    }
    for(int y=0;y<skyH;y++){
     int i=y*w+x;
     if(skyMask[i]<6)continue;
     int c=smoke>0?smokySky[i]:tundra!=null?polarBase[i]:skyPixels[i];
     if(lut!=null&&tundra==null)c=lut[c>>16]|lut[256+(c>>8&255)]|lut[512+(c&255)];
     if(lut!=null?openNight[i]==0:p[i]!=c)continue;
     double mask=skyMask[i]/255.0;
     {
      // The curtain is behind the moving cloud layer and fades into haze.
      mask*=Smooth(Clamp((1-y/(double)skyH)*3.6))*(1-.76*Clamp(billows[i+12*w]*.62));
      double d=(bottom-y)/skyH;
      double q=Clamp(1-Math.Abs(d)/.53)*Clamp(1+d*21);
      double edge=Clamp(1-Math.Abs(d)*13);
      double strand=Clamp(1-Math.Abs(other-y)/16);
      int col=Mix(glow,0x9b6bec,Clamp(d*2.72));
      p[i]=Mix(p[i],0x7f8dfb,strand*mask*aurora*.39);
      p[i]=Mix(p[i],col,mask*aurora*(q*q*(.32+.63*beam)+.16*edge));
     }

    }
   }
  }
  double mist=Math.Max(.42*dawn,.35*arc);
  if(mist<=0)return;
  for(int b=0;b<bands;b++){
   int foot=Floor(b*3);
   for(int x=0;x<w;x++){
    int y0=foot-(int)(bh*.21+6*Noise(x*.014-time*.1,b*27));
    double volume=mist*(.57+.39*Noise(x*.027-time*.19,b+5));
    for(int j=-10;j<=10;j++)Tint(x,y0+j,0xfff4ce,volume*(1-j*j*.01));
   }
  }
 }
 void CheckNight(string name){
  odds[(int)Event.Stars]=100;day=.97;storm=fire=0;elapsed=8;time=0;Instant();
  int seed;
  double trigger=-MeteorTime(out seed);
  time=trigger+.72;
  Frame().Save(name+".png");
  // Pixel-level check on the mask for the full moon path. Use a clean sky
  // plus one foreground silhouette to detect overdraw separately.
  var lut=Palette(1,0,0);
  int[] clean=new int[p.Length];
  for(int k=0;k<p.Length;k++){
   int c=k<skyPixels.Length?skyPixels[k]:bg[k];
   clean[k]=lut[c>>16]|lut[256+(c>>8&255)]|lut[512+(c&255)];
  }
  for(int j=0;j<28;j++){
   day=(.745+j*.018)%1;
   Array.Copy(clean,p,p.Length);
   int front=skyH/4*w+(int)(w*(.2+.60*((day+.26)%1)*2));
   p[front]=0x122029;
   NightLayers(1,0,lut);
   Require(p[front]==0x122029);
   for(int x=0;x<w;x++)for(int y=Math.Max(0,(int)Math.Ceiling(Skyline(x)));y<skyH;y++){
    int k=y*w+x;
    if(k!=front)Require(clean[k]==p[k]);
   }
  }
 }
 static void CheckMoonHalo(){
  // A uniform night sky isolates the halo from cloud and terrain occlusion.
  var s=new World(960,390,81);
  s.day=.99;s.skyH=200;s.p=s.pixels;
  s.skyMask=Enumerable.Repeat(255,s.skyH*s.w).ToArray();
  s.openNight=Enumerable.Repeat((byte)255,s.skyMask.Length).ToArray();
  s.billows=new double[s.w*(s.skyH+12)];
  s.SkyLightSource(s.Palette(1,0,0));
  double path=((s.day+.26)%1)*2;
  int r=s.OrbRadius(true);
  int cx=(int)(s.w*s.OrbTrack(path)),cy=s.OrbHeight(r,Math.Sin(Math.PI*path));
  Require(s.p[cy*s.w+cx+2*r]!=0);
  for(int dx=-7*r;dx<=7*r;dx++)for(int dy=-cy;dy<s.skyH-cy;dy++){
   int c=s.p[(cy+dy)*s.w+cx+dx];
   if(dx*dx+dy*dy>=36*(r+.42)*(r+.42))Require(c==0);
   if(cy+dx>=0&&cy+dx<s.skyH&&dx*dx+dy*dy>(r+1)*(r+1))
    Require(c==s.p[(cy+dx)*s.w+cx+dy]);
  }
  s.bitmap.Dispose();
 }
 static void StarlightDemo(){
  CheckMoonHalo();
  // Revisiting the same instant after a moon transit must leave no trail.
  var transit=new World(978,148,81);transit.Instant();
  transit.day=.82;transit.time=42;transit.elapsed=20;transit.Frame();
  var baseline=transit.p.Take(transit.skyMask.Length).ToArray();
  for(int j=0;j<60;j++){
   transit.day=(.82+j*.006)%1;transit.Frame();
  }
  transit.Frame().Save("moon-after.png");
  for(int x=transit.w/4;x<3*transit.w/4;x++)
   Require(transit.StarContrast(x,(int)Math.Round(transit.lunarTrack[x]))==0);
  transit.day=.82;transit.Frame();
  Require(baseline.SequenceEqual(transit.p.Take(baseline.Length)));
  transit.bitmap.Dispose();
  var sky=new World(960,148,81);sky.Instant();
  sky.elapsed=8;
  foreach(var stamp in new[]{.335,.49,.645,.99}){
   sky.day=stamp;sky.Frame().Save("orb"+(int)Math.Round(stamp*1000)+".png");
  }
  sky.Resize(210,650);sky.Frame().Save("orb-side.png");
  foreach(bool moon in new[]{true,false})Require(sky.OrbHeight(sky.OrbRadius(moon),1)-sky.OrbRadius(moon)>22);
  sky.Resize(1920,100);sky.Frame().Save("orb-slim.png");
  sky.bitmap.Dispose();
  var s=new World(960,148,81);s.Instant();
  s.weatherAt=s.arrival=300;
  int seed;
  s.odds[(int)Event.Stars]=100;
  s.time=-s.MeteorTime(out seed)-2.2;
  s.elapsed=77;s.day=.96;s.dayOffset=0;
  foreach(var a in s.animals){a.Act("rest",s.time+10);a.age=65;}
  int watches=0;
  using(var file=File.Create("starlight.rgb")){
   var data=new byte[s.w*s.h*3];
   for(int j=0;j<80;j++){
    for(int u=0;u<3;u++)s.Step(1.0/30);
    s.Frame();
    watches=Math.Max(watches,s.animals.Count(a=>a.mode=="watch"));
    if(j==28||j==36||j==26||j==31||j==39)s.bitmap.Save("meteor"+j+".png");
    for(int i=0;i<s.p.Length;i++){
     int c=s.p[i];data[i*3]=(byte)(c>>16);data[i*3+1]=(byte)(c>>8);data[i*3+2]=(byte)c;
    }
    file.Write(data,0,data.Length);
   }
  }
  Require(watches>0);
  s.CheckNight("lake-night");
  s.Resize(2631,148);s.CheckNight("panorama-night");
  s.Resize(210,650);s.CheckNight("ravine-night");
  s=new World(960,148,381);s.Instant();
  s.odds[(int)Event.Call]=100;s.elapsed=5.99;s.day=.4;
  foreach(var a in s.animals){a.Act("rest",s.time+20);a.age=63;}
  s.QuietMoments(.033);
  s.elapsed=6.01;s.QuietMoments(.033);
  Require(s.animals.Any(a=>a.mode=="call")&&s.animals.Any(a=>a.mode=="answer"));
  for(int j=0;j<63;j++)s.Step(1.0/30);
  s.Frame().Save("chorus.png");
  foreach(var f in new[]{"Coelophysis bauri","Tarbosaurus bataar"}){
   var site=db.First(z=>z.name==f);
   s.Scene(site,(site.old+site.young)/2);
   s.CheckNight(f.Split(' ')[0]+"-night");
  }
 }
 public static void SkyDemo(){
  StarlightDemo();
  var a=new World(960,148,503);
  for(int k=0;k<2;k++){
   if(k==0){
    var site=db.Where(z=>z.mapped&&Math.Abs(z.lat)>61&&z.kind==6).OrderByDescending(z=>Math.Abs(z.lat)).First();
    a.Scene(site,(site.old+site.young)*.5);
    a.time=a.elapsed=61;a.day=.83;a.weatherAt=140;
   }else{
    a=new World(960,148,503);a.time=a.elapsed=8;a.lastRain=7;
   }
   using(var file=File.Create(k==0?"aurora.rgb":"clearing.rgb")){
    var data=new byte[a.w*a.h*3];
    for(int i=0;i<100;i++){
     for(int j=0;j<3;j++)a.Step(1.0/30);
     a.Frame();
     if(i==36)a.bitmap.Save(k==0?"aurora.png":"clearing.png");
     for(int j=0;j<a.pixels.Length;j++){
      int c=a.pixels[j];data[j*3]=(byte)(c>>16);data[j*3+1]=(byte)(c>>8);data[j*3+2]=(byte)c;
     }
     file.Write(data,0,data.Length);
    }
   }
  }
 }
}
