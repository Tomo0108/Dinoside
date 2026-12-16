using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Collections.Generic;

partial class World {
 int[] pixels,bg,p;
 public Bitmap bitmap;
 string[] plants;
 int scene;
 static Dictionary<string,Bitmap> textures=new Dictionary<string,Bitmap>();
 static Bitmap ImageAsset(string name){
  if(!textures.ContainsKey(name)){
   string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"art",name+".png");
   if(File.Exists(path)){
    try{
     using(var local=File.OpenRead(path))using(var img=new Bitmap(local))textures[name]=new Bitmap(img);
    }catch(ArgumentException){}catch(IOException){}catch(UnauthorizedAccessException){}
   }
   if(!textures.ContainsKey(name)){
    using(var s=typeof(World).Assembly.GetManifestResourceStream(name+".png")){
     if(s==null)throw new InvalidDataException("Missing texture "+name);
     using(var img=new Bitmap(s))textures[name]=new Bitmap(img);
    }
   }
  }
  return textures[name];
 }
 static int Mix(int a,int b,double t){
  int q=Math.Max(0,Math.Min(256,(int)(256*t)));
  return (int)(((((uint)a&0xff00ff)*(256-(uint)q)+((uint)b&0xff00ff)*(uint)q)>>8)&0xff00ff)|((((a&65280)*(256-q)+(b&65280)*q)>>8)&65280);
 }
 void Dot(int x,int y,int c){if(x>=0&&x<w&&y>=0&&y<h)p[y*w+x]=c;}
 void Tint(int x,int y,int c,double t){if(x>=0&&x<w&&y>=0&&y<h)p[y*w+x]=Mix(p[y*w+x],c,t);}
 int Floor(int lane){
  if(bands==1)return (int)(h*(scene==2?.887:.918))+lane*4;
  return (int)(h*(.258+.219*(lane/3)))+(lane%3-1)*2;
 }
 void Build(){
  Array.Clear(tracks,0,tracks.Length);nextTrack=0;
  skyMask=null;
  regrow=new double[w*bands*3];
  scene=ma>201||site.cc=="MN"||site.cc=="NE"||(Math.Abs(site.lat)<28&&Math.Abs(site.lat)>17&&!plants.Contains("rush"))?1:
   ma<126&&(plants.Length==0||plants.Contains("broad"))?2:0;
  if(jungle){scene=2;BuildJungle();return;}
  if(Delta)scene=2;
  if(bands==1){HorizontalLand();if(episode==1)OpenWater();return;}
  var img=ImageAsset("ravine");
  int section=bands>1?img.Height:img.Height/3;
  int crop=episode==0||bands>1?0:(int)(section*Math.Min(.32,Math.Max(0,.048*(w/(double)h-4.5))));
  int start=(bands>1?0:scene*section)+crop+1;
  using(var g=Graphics.FromImage(bitmap)){
   g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
   g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
   g.DrawImage(img,new Rectangle(0,0,w,h),1,start,img.Width-2,section-crop-3,GraphicsUnit.Pixel);
  }
  PaintStage();
  var bits=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
  Marshal.Copy(bits.Scan0,bg,0,w*h);bitmap.UnlockBits(bits);
  for(int i=0;i<bg.Length;i++){
   bg[i]&=0xffffff;
   if(episode==1||episode==4)continue;
   // The ravine master has a baked amber shaft across its upper trunks.
   // Compress only the warm highlights, preserving bark and cool foliage.
   if(episode!=3&&i<h*w*.23&&i%w<w*.44){
    int c=bg[i],r=c>>16,g=c>>8&255,b=c&255;
    double edge=Smooth(Clamp((.44-i%w/(double)w)/.14))*Smooth(Clamp((.23-(i/w)/(double)h)/.085));
    double warm=Smooth(Clamp((r-b+17)/48.0))*Smooth(Clamp((r-26)/106.0));
    bg[i]=Mix(c,0x15333b,edge*warm*.62);
   }
   if(bands>1&&scene==1)bg[i]=Mix(bg[i],0xd67736,.21);
   else if(bands>1&&scene==2)bg[i]=Mix(bg[i],0x208774,.12);
  }
  PreparePolar();if(episode==1)OpenWater();
 }
 double reflectionPower;
 // Integrate over the whole disc. A ridge or cloud should dim the reflection
 // gradually as it crosses the light, regardless of monitor width.
 double DiscExposure(int cx,int cy,int r){
  double visible=0;
  int count=0,step=Math.Max(1,r/6);
  for(int j=-r;j<=r;j+=step)for(int i=-r;i<=r;i+=step){
   if(i*i+j*j>r*r)continue;
   count++;
   if(!OpenSky(cx+i,cy+j))continue;
   int k=(cy+j)*w+cx+i;
   visible+=skyMask[k]/255.0*(1-.84*SunBlocked(k));
  }
  return visible/Math.Max(1,count);
 }
 // Horizontal lake ripples, reflected light and seasonal foliage must
 // agree on the position of the shoreline in each painted panel.
 bool LakeRow(int y){
  if(jungle||Delta||episode==1||episode==4)return false;
  if(tundra!=null)return y>=polarH*.83&&y<polarH*.89;
  if(bands!=1)return false;
  if(episode==2)return y>=h*.66&&y<h*.77;
  if(episode==3||scene==0)return y>=h*.762&&y<h*.865;
  return scene==2&&y>=h*.648&&y<h*.79;
 }
 bool WaterSample(int x,int y){
  int c=bg[y*w+x],b=c&255,g=c>>8&255,r=c>>16;
  return b>=89&&g>=94&&b>r+8&&g<=b+35&&g>r+5;
 }
 // Reflected light follows the sun. Each short wave has its own drift and lifetime.
 void Glitter(double focus,int top,int bottom,double power,bool river,bool moon=false){
  if(power<=0||bottom<=top)return;
  for(int y=top;y<bottom;y++){
   double t=(y-top)/(double)(bottom-top);
   double spread=(.14+.43*t)*Math.Min(w*.25,river?ShoreScale:bh);
   double centre=focus*w+spread*.26*Noise(time*.56,y*.24);
   for(int j=0;j<11;j++){
    int id=(y*211+j*47)&65535;
    double u=windField[id];
    double phase=time*(1.45+.78*windField[id^761])+id;
    double shine=Smooth(Clamp(Math.Sin(phase)));
    if(shine<.01)continue;
    int x=(int)(centre+u*spread+9*Math.Cos(phase*.73));
    int len=2+(int)((3+t*7)*shine);
    double a=power*(1-.64*Math.Abs(u))*shine*Smooth(Clamp(t*6))*Smooth(Clamp((1-t)*5));
    for(int z=-len;z<=len;z++){
     int col=x+z;
     if(col<0||col>=w)continue;
     if(!river&&(!LakeRow(y)||!WaterSample(col,y)))continue;
     int color=moon?0xb4e5ff:Math.Abs(z)*2<len?0xfffee4:0xffdc95;
     Tint(col,y,color,a*(1-Math.Abs(z)/(double)(len+1)));
    }
   }
  }
 }
 void Air(){
  // Draw before plants and animals, so foreground objects hide both kinds
  // of light. Vertical ravines and dry ground have no horizontal lake here.
  if(!Delta&&(episode==0||episode==2)&&(bands==1||tundra!=null)&&(scene!=1||tundra!=null||episode==2)){
   bool moon=day<.24||day>.74;
   double path=((day+(moon?.26:.76))%1)*2;
   double power=reflectionPower;
   if(moon&&episode==0&&tundra==null){
    double rise=Math.Sin(Math.PI*path);
    int r=OrbRadius(true);
    power=.55*Smooth(Clamp(rise*9))*(1-Overcast())*(1-smoke)*
     DiscExposure((int)(w*OrbTrack(path)),OrbHeight(r,rise),r);
   }
   if(tundra!=null)Glitter(OrbTrack(path),(int)(polarH*.83),(int)(polarH*.89),power,false,moon);
   else {
    double level=episode==2?.66:scene==0?.775:.66;
    Glitter(OrbTrack(path),(int)(h*level),(int)(h*(level+.085)),power,false,moon);
   }
  }
  for(int i=1;i<=w*h/180;i++){
   int x=(i*2377)%w,y=(int)(i*577+time*(27+i%20))%h;
   for(int j=0;j<4;j++)if(FallingWater(x,y+j))Tint(x,y+j,0xfaffff,.32);
  }
 }
 void Weather(double rain,double dark){
  Showers(rain);
  if(dark>.23&&rain<.4)for(int i=1;i<=w*bands/16;i++){
   int x=(i*197)%w+(int)(Math.Sin(i+time*.63)*6),y=Floor((i%bands)*3)-6-i*31%42+(int)(Math.Sin(time+i*17)*5);
   double glow=Math.Sin(i*71+time*1.7)*dark*(1-smoke);
   if(glow<.1)continue;
   for(int j=-3;j<=3;j++)for(int k=-3;k<=3;k++)Tint(x+j,y+k,0xfaff68,glow/(1+j*j+k*k));
  }
 }
 // Frame-local atmosphere. The ash expiry is already saved for every burnt
 // column, so the clearing sky survives a reload without adding a new timer.
 double smoke;
 const double AshLife=68;
 double SmokeLevel(){
  if(!CanBurn||calm||storm>0)return 0;
  if(fire>0)return Smooth(Clamp((FireLife-fire)/4))*(.62+.38*Smooth(Clamp(fire/7)));
  double last=0;
  for(int band=0;band<bands;band++){
   int start=Ash(band*3,0);
   for(int i=start;i<start+w;i++)last=Math.Max(last,regrow[i]);
  }
  // Burn stops depositing ash during the final half second of the fire.
  return .62*Smooth(Clamp(1-(time-last+AshLife-.55)/12));
 }
 int[] smokySky;
 void SmokeCeiling(){
  if(smoke<=0)return;
  double offset=airTravel;
  int high=tundra==null?0x30293b:0x32283a;
  int low=tundra==null?0xf49553:0xdc7648;
  if(tundra!=null){
   double night=Clamp(-Math.Sin((day-.24)*Math.PI*2)*3);
   high=Mix(high,0x201d30,night);low=Mix(low,0x783831,night);
  }
  for(int x=0;x<w;x+=3){
   double u=x-offset*14;
   double baseY=.52+.18*Noise(u*.009,time*.073);
   for(int y=0;y<skyH;y+=2){
    double depth=y/(double)skyH;
    double puff=Noise(u*.023,y*.056+time*.22)+.38*Noise((x-offset*23)*.055,y*.12+time*.43);
    double edge=depth-baseY+.22*puff;
    double ember=Smooth(Clamp(.48+edge*1.8));
    int veil=Mix(high,0x86504a,Clamp(.34+.28*puff+depth*.26));
    veil=Mix(veil,low,ember);
    for(int j=y;j<Math.Min(skyH,y+2);j++)for(int i=x;i<Math.Min(w,x+3);i++){
     int k=j*w+i;
     if(skyMask[k]>0)p[k]=Mix(p[k],veil,smoke*skyMask[k]/255.0*(.94-.13*ember));
    }
   }
  }
  if(smokySky==null||smokySky.Length!=skyMask.Length)smokySky=new int[skyMask.Length];
  Array.Copy(p,smokySky,smokySky.Length);
 }
 void AshWeather(double dark){
  if(smoke<=0)return;
  // Absorb blue daylight across the whole valley, including the lower
  // terraces. Leave the actual fire and the clock out of the colour pass.
  int haze=Mix(0x9e5141,0x622b32,dark);
  int[] lut=new int[768];
  for(int i=0;i<256;i++){
   lut[i]=(int)(i*(1-smoke*(.17-.17*dark)))<<16;
   lut[256+i]=(int)(i*(1-smoke*(.45-.16*dark)))<<8;
   lut[512+i]=(int)(i*(1-smoke*(.57-.13*dark)));
  }
  int dir=FireDirection;
  double flow=airTravel,drift=flow;
  for(int y=0;y<h;y+=3){
   for(int x=0;x<w;x+=6){
    double cloud=Noise((x-drift*21)*.012,y*.049+time*.28);
    double a=smoke*(.18+.13*cloud);
    for(int j=y;j<Math.Min(y+3,h);j++){
     int end=j*w+Math.Min(x+6,w);
     for(int k=j*w+x;k<end;k++){
      int c=p[k];
      p[k]=Mix(lut[c>>16]|lut[256+(c>>8&255)]|lut[512+(c&255)],haze,a);
     }
    }
   }
  }
  // Two depths of windblown ash. Reproducible paths, no simulation RNG.
  for(int i=0;i<w*h/690;i++){
   int seed=i*379+site.seed%941;
   double speed=Rand(seed+1);
   double gust=Math.Sin(time*1.8+seed);
   int x=(int)((Rand(seed)*w+flow*(42+speed*59)+gust*6+w)%w);
   if(x<0)x+=w;
   int y=(int)((Rand(seed+2)*h+time*(5+speed*12)+8*Math.Cos(time*1.2+seed)+h)%h);
   int c=i%4==0?0x291c29:0xffdfaf;
   Tint(x,y,c,smoke*(.55+.27*gust));
   if(speed>.76)Tint(x-dir,y,c,smoke*.45);
  }
 }
 // Atmospheric perspective. Grade the painted distance before the live
 // plant and animal layers. Preserve sky pixels used for moon occlusion.
 static int DistanceColor(int c){
  int l=((c>>16)*3+(c>>8&255)*6+(c&255))/10;
  return Mix(Mix(c,l*0x10101,.26),0x91b1bd,.22);
 }
 void DistantLayer(){
  for(int i=0;i<p.Length;i++){
   if(i<skyMask.Length&&skyMask[i]>0){
    if(tundra!=null&&skyMask[i]<255)p[i]=Mix(DistanceColor(p[i]),p[i],skyMask[i]/255.0);
    continue;
   }
   p[i]=DistanceColor(p[i]);
  }

 }
 int sleepGroups;
 void SleepMarks(){
  sleepGroups=0;
  int band=-1;double right=-100;
  foreach(var a in animals.Where(z=>z.mode=="sleep").OrderBy(z=>z.lane/3).ThenBy(z=>z.x-Span(z)*.5)){
   if(a.mode!="sleep"||a.crouch<.58||a.age<0||a.burningUntil>time)continue;
   int floor=Floor(a.lane);
   double width=Span(a);
   if(a.x+width*.5<0||a.x-width*.5>=w)continue;
   bool overlap=band==a.lane/3&&a.x-width*.5<right+8;
   right=Math.Max(band==a.lane/3?right:-100,a.x+width*.5);band=a.lane/3;
   if(overlap)continue;
   sleepGroups++;
   int cx=Math.Max(16,Math.Min(w-16,(int)(a.x+a.dir*width*.32)));
   int y0=floor-(int)Math.Max(11,width*.2);
   SleepTrail(a,cx,y0);
  }
 }
 void SleepTrail(Animal a,int cx,int y0){
   for(int n=0;n<3;n++){
    double t=(time*.29+Rand(a.id+761)+n/3.0)%1;
    int size=t>.66?7:t>.32?6:5;
    int x=(int)(cx+a.dir*(t*13+1.8*Math.Sin(t*6.28+a.phase)));
    int y=y0-(int)(t*32);
    double alpha=.68*Clamp((a.crouch-.58)*3)*Clamp(t*9)*Clamp((1-t)*6);
    for(int pass=0;pass<2;pass++)for(int j=0;j<size;j++){
     int lo=j==0||j==size-1?0:size-1-j;
     int hi=j==0||j==size-1?size-1:lo;
     if(pass==0){
      for(int v=-1;v<=1;v++)for(int u=lo-1;u<=hi+1;u++)Tint(x+u,y+j+v,0x142435,.71*alpha);
     }else for(int u=lo;u<=hi;u++)Tint(x+u,y+j,0xfff5c8,alpha);
    }
  }
 }
 public Bitmap Frame(){
  SeasonClock();cloudShade=rimLight=reflectionPower=0;smoke=SmokeLevel();p=pixels;Array.Copy(bg,p,p.Length);
  if(episode==4){River();Wind();}else {
  if(!jungle){
   MovingAir();if(tundra!=null)PolarSky();if(episode!=1)DistantLayer();
  }
  SmokeCeiling();
  double rain=RainPower();
  if(episode!=1&&!jungle){
   SkyLightSource(null);
   if(tundra!=null)Fliers();
   Front(rain);Rainbow();
   // Polar art is already graded. Include the rain deck in the snapshot
   // so its last translucent pixels don't get a second night palette.
   if(tundra!=null)Array.Copy(p,polarBase,polarBase.Length);
   else CaptureStormSky();
  }
  if(jungle)JungleLight();else {SeasonTerrain();Shafts();}
  if(episode!=1&&tundra==null)Fliers();
  if(episode==1)Ocean();else {if(!jungle)Air();BackgroundGrove();GroundPlants();if(episode==0){Cover();Forest();Impressions();if(Delta)for(int band=0;band<bands;band++)Channel(band);}if(episode==3)Erupt();}
  // Distant flames pass behind the animals and through the atmospheric palette.
  for(int k=0;k<FireCount;k++){
   var front=FrontAt(k);if(front.age>0)FireLayer(front,0);
  }
  foreach(var a in animals.OrderBy(a=>a.mode=="dead"?-1:a.lane)){Draw(a,Floor(a.lane));if(Delta&&a.age>0&&a.mode!="dead")Wade(a,Floor(a.lane));}
  if(episode==2)Nest();

  if(jungle)JungleFloor();
  if(episode!=1&&tundra==null)Wind();
  double sun=Math.Sin((day-.24)*Math.PI*2),dark=Math.Min(1,Math.Max(0,.22-sun*1.7)),dusk=Math.Max(0,1-Math.Abs(sun)*2.8);

  int[] table=null;
  if(dark+dusk+rain>0){
   table=Palette(dark,dusk,rain);
   for(int i=0;i<p.Length;i++){
    int c=p[i];if(tundra!=null&&i<polarBase.Length&&(c==polarBase[i]||smoke>0&&i<smokySky.Length&&c==smokySky[i]))continue;
    p[i]=table[c>>16]|table[256+((c>>8)&255)]|table[512+(c&255)];
   }
  }
  if(table!=null&&!jungle)NightLayers(dark,rain,table);
  if(!jungle)Skylight(dark,rain,table);
  if(tundra!=null)Wind();
  if(episode==3)Afterglow();
  if(episode!=1)Weather(rain,dark);
  if(CanBurn){AshWeather(dark);Wildfire();BurningAnimals();}
  if(episode!=1){SleepMarks();Gestures();}
  }
  Flurries();
  if(cloudShade>0){
   double shade=.21*cloudShade;
   for(int i=0;i<p.Length;i++)p[i]=Mix(p[i],0x253953,shade);
  }
  if(!Resident&&elapsed>Duration-2&&fire<2||!instantStart&&elapsed<2&&time>2){
   double fade=Smooth(Clamp(!Resident&&elapsed>Duration-2?Math.Min((elapsed-Duration+2)/2,1-fire/2):1-elapsed/2));
   for(int i=0;i<p.Length;i++)p[i]=Mix(p[i],0x102439,fade);
  }
  Clock();
  if(episode==3)Tremor();
  var data=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppRgb);
  Marshal.Copy(pixels,0,data.Scan0,pixels.Length);bitmap.UnlockBits(data);
  return bitmap;
 }
 public void CheckPoses(){
  var sample=new World(960,148,81);
  foreach(var a in sample.animals)a.graze=1;
  sample.Frame().Save("feeding.png");
  sample.day=.95;sample.Frame().Save("moonlight.png");
  foreach(var a in sample.animals)a.graze=0;
  DrySite(sample);sample.day=.43;sample.fire=12;sample.fx=440;sample.Frame().Save("wildfire.png");
  for(int i=0;i<3;i++){
   var f=db.First(z=>z.name==new[]{"Coelophysis bauri","Triceratops horridus","Tarbosaurus bataar"}[i]);
   sample.time=6;sample.Scene(f,(f.old+f.young)*.5);sample.elapsed=5;
   sample.Frame().Save("habitat"+i+".png");
  }
 }
 int[] Palette(double night,double dusk,double rain){
  int[] lut=new int[768];
  int seed,x;double flash=rain>0?Bolt(out seed,out x)*.115:0;
  for(int i=0;i<256;i++){
   
   int r=(int)(i*((1-.82*night)*(1-.41*rain)+.09*dusk)+night*10+35*dusk);
   int g=(int)(i*((1-.63*night)*(1-.31*rain)-.24*dusk)+night*14);
   int b=(int)(i*((1-.39*night)*(1-.19*rain)-.32*dusk)+night*30+dusk*17);
   lut[i]=Math.Max(0,Math.Min(255,r+(int)(flash*255)))<<16;
   lut[256+i]=Math.Min(255,g+(int)(flash*255))<<8;
   lut[512+i]=Math.Min(255,b+(int)(flash*255));
  }
  return lut;
 }
}
