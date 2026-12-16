using System;
partial class World {
 // A repeatable, continuous noise field, independent of the animal simulation.
 static readonly double[] windField=NoiseTable();
 static double[] NoiseTable(){
  var r=new Random(7741);var a=new double[65536];
  for(int i=0;i<a.Length;i++)a[i]=r.NextDouble()*2-1;
  return a;
 }
 static double Smooth(double t){return t*t*(3-2*t);}
 static double Noise(double x,double y){
  int i=(int)Math.Floor(x),j=(int)Math.Floor(y);
  double a=Smooth(x-i),b=Smooth(y-j);
  int l=i&255,r=(i+1)&255,t=(j&255)*256,u=((j+1)&255)*256;
  return (windField[t+l]*(1-a)+windField[t+r]*a)*(1-b)+(windField[u+l]*(1-a)+windField[u+r]*a)*b;
 }
 int[] skyMask,skyPixels;
 byte[] cloudLight,cloudAlpha;
 double cloudShade;
 // One dry clearing per weather cycle, with gradual edges and a saved-time phase.
 double CloudAmount(){
  double phase=(time+CloudRandom(site.seed)*19)%94;
  int cycle=(int)((time+CloudRandom(site.seed)*19)/94);
  double span=7+7*CloudRandom(site.seed+cycle*31+1);
  double dry=Smooth(Clamp((Math.Abs(phase-57)-span)/12));
  return Math.Max(dry,Math.Max(Overcast(),snowfall));
 }
 // Diffuse skylight passes through haze long after the sharp solar limb disappears.
 double SunBlocked(int i){
  return Smooth(Clamp(cloudAlpha[i]/16.0));
 }
 void SunShade(int cx,int cy,double radius,double strength){
  double covered=0;
  int n=0,r=(int)Math.Ceiling(radius);
  for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++){
   if(x*x+y*y>radius*radius)continue;
   n++;
   if(!OpenSky(cx+x,cy+y))continue;
   int i=(cy+y)*w+cx+x;
   covered+=SunBlocked(i)*skyMask[i]/255.0;
  }
  cloudShade=strength*Smooth(Clamp((covered/Math.Max(1,n)-.18)/.62));
 }
 int skyH;
 double lastSky;
 double[] billows;
 int mountainH{get{return bands==1?h:Floor(0)+11;}}
 int summit{get{return (int)(mountainH*.407);}}
 double mountainW{get{return bands==1?h*(465.0/148):w/.38;}}
 // Skyline knots in the source paintings, before screen scaling. Keep the
 // silhouette separate from cloud opacity: blue rock is still opaque rock.
 static readonly int[][] skyline={
  new[]{0,0,146,0,146,108,207,108,207,138,260,149,285,162,340,141,382,149,404,131,421,137,450,121,478,124,506,100,547,125,555,113,594,133,638,143,706,161,770,149,836,140,875,150,928,139,945,144,964,126,979,134,999,125,1023,136,1069,102,1081,107,1108,87,1140,106,1225,72,1295,58,1348,14,1400,0,1536,0},
  new[]{0,66,56,79,68,104,110,98,152,92,168,110,250,125,340,140,382,126,440,143,538,137,549,111,626,102,719,112,726,128,870,118,889,80,905,63,1000,50,1134,61,1135,73,1190,72,1202,26,1310,5,1390,17,1452,37,1453,53,1496,52,1536,65},
  new[]{0,0,460,0,490,50,532,101,580,94,616,117,665,118,704,104,747,120,773,111,805,126,865,95,890,99,930,68,962,73,989,48,1020,42,1053,19,1100,50,1150,66,1200,75,1240,48,1280,0,1536,0},
  new[]{0,0,148,0,150,93,262,189,311,180,344,188,415,164,472,150,511,137,544,114,587,146,600,138,640,161,664,143,682,111,724,159}
 };
 double Skyline(int x){
  bool ext=bands==1&&wing[x];
  var line=ext?ridges[scene]:skyline[bands==1?scene:3];
  double u=1+(line[line.Length-2]-2)*(bands==1?artU[x]:(x+.5)/w);
  int i=2;
  while(i<line.Length-2&&line[i]<u)i+=2;
  double f=(u-line[i-2])/(line[i]-line[i-2]);
  double guide=(line[i-1]*(1-f)+line[i+1]*f-3)*h/(ext?(scene==0?255:scene==1?225:232):bands==1?338.0:2172.0);
  // Search the original daylight plate, never the changing cloud colours.
  // Keep the search local so foreground branches cannot lower a distant peak.
  if(guide<=0||bg==null)return guide;
  int radius=Math.Max(5,(int)Math.Round(mountainH*.078));
  int last=Math.Min(skyH-1,(int)guide+radius);
  bool desert=bands==1&&scene==1;
  for(int y=Math.Max(0,(int)guide-radius/2);y<last;y++){
   int hits=0;
   for(int j=y;j<=y+1;j++){
    int c=bg[j*w+x],r=c>>16,g=c>>8&255,b=c&255;
    if(desert?g<142&&b<180:g<169&&r<129&&b<246||g<143&&b<183||g>b+13&&r<153)hits++;
   }
   if(hits==2)return y+.32;
  }
  return Math.Min(last,guide+radius*.74);
 }
 bool OpenSky(int x,int y){
  if(x<0||x>=w||y<0||y>=skyH)return false;
  int i=y*w+x;
  return skyMask[i]>0;
 }
 // Shoreline silhouettes in panel coordinates (x: 0..1000, y: 0..148).
 static readonly int[] shoreCore={0,48,80,55,145,46,191,56,248,44,287,48,361,37,437,53,481,44,524,48,598,32,629,37,717,20,799,40,830,35,925,46,1000,40};
 static readonly int[] shoreWing={0,54,89,66,158,55,211,68,259,50,296,57,348,46,392,57,435,45,472,57,506,53,544,39,586,40,616,54,665,40,718,23,781,43,815,36,842,60,910,56,1000,64};
 double ShoreScale{get{return bands==1?h:riverLine/.666;}}
 double ShoreHeight(int x){
  double u=artU[x]*1000;
  var line=wing[x]?shoreWing:shoreCore;
  int i=2;
  while(i<line.Length-2&&line[i]<u)i+=2;
  return (line[i-1]+(line[i+1]-line[i-1])*(u-line[i-2])/(line[i]-line[i-2]))*ShoreScale/148;
 }
 int ShoreSunX{get{return fordLight==1?(int)(w*.53):w/2+fordOffset;}}
 void ShoreLight(){
  bool noon=fordLight==1;
  bool moon=fordLight==2;
  int cx=ShoreSunX,cy=(int)(ShoreScale*(noon?.129:moon?.13:.282));
  double r=ShoreScale*(noon?.093:moon?.107:.147);
  reflectionPower=DiscExposure(cx,cy,(int)r);
  if(!moon)SunShade(cx,cy,r,1);
  if(!moon&&!noon)Sundown(cx,cy,(int)r,.89*reflectionPower);
  for(int y=0;y<skyH;y++)for(int x=Math.Max(0,cx-(int)(r*6));x<Math.Min(w,cx+(int)(r*6));x++){
   int i=y*w+x;
   if(skyMask[i]==0)continue;
   double u=(x-cx)/r,v=(y-cy)/r,d=u*u+v*v;
   double strength=skyMask[i]/255.0;
   if(moon)strength*=1-.64*Clamp(billows[i+w*12]*.5);
   if(strength<=0)continue;
   if(!moon&&d>1)strength*=1-cloudShade;
   int back=p[i];
   if(noon)back=DaySun(back,u,v,d,strength);
   else if(d<=1)back=Mix(back,moon?MoonRock(u,v,d):Mix(SunSurface(u,v,d,.54),0xfffee1,Clamp(1.28-d)),strength);
   else {
    double glow=Smooth(Clamp((36-d)/32))*.72/(1+.37*d);
    if(!moon&&d<16)glow+=.52*Corona(Math.Atan2(v,u),Math.Sqrt(d));
    back=Mix(back,moon?0x9bc3ff:0xffb637,strength*glow);
   }
   p[i]=moon?back:CloudForeground(i,back);
  }
 }
 void SkySetup(){
  skyH=episode==4?(int)(ShoreScale*.46):tundra!=null?(int)(polarH*.735):episode==3?summit+(int)(mountainH*.22):bands==1?(int)(h*(episode==0?.485:.43)):(int)(Floor(0)*.54);
  cloudAlpha=new byte[skyH*w];
  cloudLight=tundra==null?null:new byte[skyH*w];
  skyMask=new int[skyH*w];skyPixels=new int[skyH*w];lastSky=-1;
  billows=new double[w*(skyH+12)];
  bool warm=episode==0&&scene==1&&bands==1;
  double[] ridge=new double[w];
  for(int x=0;x<w;x++){
   double u=bands==1?artU[x]:x/(double)w;
   double end=skyH;
   if(episode==3)end=Math.Min(skyH,summit-1+Math.Max(0,Math.Abs(x-w*.5)/mountainW-.032)*mountainH*1.31);
   else if(bands>1)end=skyH*.57;
   else if(episode==2)end=h*(wing[x]?.32:.256+.068*Clamp((.43-u)*10));
   else if(scene==0)end=h*(.32+.035*Math.Cos(29*u));
   else if(scene==2)end=h*.26;
   else end=h*.32;
   if(episode==3&&bands==1){
    double join=Smooth(Clamp((Math.Abs(x-w*.5)/h-.74)/.72));
    end+=(h*.397-end)*join;
   }
   if(episode==4)end=Math.Min(skyH,ShoreHeight(x));
   if(tundra!=null)end=skyH;
   bool land=(episode==0||episode==2&&bands>1)&&tundra==null;
   if(land)end=Math.Min(skyH,Skyline(x));
   ridge[x]=Math.Max(0,end);
  }
  // Limit changes of slope where two different source panels overlap.
  if(bands==1&&tundra==null){
   for(int x=1;x<w;x++)ridge[x]=Math.Min(ridge[x],ridge[x-1]+(episode==0?3.4:1.55));
   for(int x=w-2;x>=0;x--)ridge[x]=Math.Min(ridge[x],ridge[x+1]+(episode==0?3.4:1.55));
  }
  for(int x=0;x<w;x++){
   double end=ridge[x],u=bands==1?artU[x]:x/(double)w,edge=Math.Min(u,1-u);
   bool land=(episode==0||episode==2&&bands>1)&&tundra==null;
   for(int y=0;y<end;y++){
    int i=y*w+x,c=bg[i],r=c>>16,g=(c>>8)&255,b=c&255;
    // Preserve treetops, cliffs and the distant mountain line.
    double mask=0;
    if(tundra!=null){
     // Daylight red separates peach sky from blue mountains even at night.
     double level=y/(double)polarH;
     double distanceToPeaks=Smooth(Clamp((level-.54)/.06));
     double clear=Smooth(Clamp((g-135)/52.0))*Smooth(Clamp((b-110)/50.0));
     mask=1-Smooth(Clamp((level-.36)/.12))*(1-clear*(1-distanceToPeaks*Smooth(Clamp((190-r)/48.0))));
     mask*=Smooth(Clamp((end-y)/5));
    }else if(episode==4){
     bool tree=fordLight==0?r<147||g<49&&r<174:fordLight==1?b<109||g>b+9&&r<155:false;
     if(!tree)mask=Smooth(Clamp((end-y)/8));
     if(fordLight==1)mask*=Smooth(Clamp((b-105)/57.0));
     // Keep the original disc hidden right to the mountain line.
     if(fordLight!=1&&Math.Abs(x-w/2-fordOffset)<ShoreScale*.15)
      mask=Math.Max(mask,Smooth(Clamp((end-y)/3))*Smooth(Clamp((.15-Math.Abs(x-w/2-fordOffset)/ShoreScale)*35)));
    }else if(episode==3){
     // Above the distant ridge the only silhouettes are the cone and edge trees.
     bool canopy=edge<.15&&y>mountainH*(bands==1&&wing[x]?.12:.42)&&(b<117||g>b+49);
     if(!canopy)mask=Smooth(Clamp((end-y)/8));
    }else if(!land){
     // The nest clearing is framed by evergreens on both banks.
     mask=Smooth(Clamp((b-127)/62.0))*Smooth(Clamp((g-125)/49.0))*Smooth(Clamp((end-y)/7));
    }else {
     bool wooded=bands>1?u<.48||u>.84:wing[x]||(scene==0?u<.245||u>.73:u<.49||u>.71);
     bool leaves=wooded&&((g>b+9&&g>r-4)||b<104||g<91);
     // The forest painting has yellow cloud fringes above the treetops.
     // Only keep saturated greens and dark branches in the sky cutout.
     if(bands==1&&scene==2&&wing[x])leaves=b<110||g<100||(r<120&&g>r+20&&g>b+30);
     if(!warm&&leaves&&!(g>188&&b>152&&r>195))mask=0;
     else {
      mask=Smooth(Clamp((end-y)/2.25));
     }
    }
    skyMask[i]=(int)(255*mask);
   }
  }
  if(episode==0&&tundra==null&&!warm||episode==3||episode==4&&fordLight==1){
   // Recover foliage across panel seams before testing ground connectivity.
   // Pale painted sky between branches should move with the new sky.
   for(int i=0;i<skyMask.Length;i++){
    int c=bg[i],r=c>>16,g=c>>8&255,b=c&255;
    bool foliage=g>b+14&&g>r-8&&b<145||g<95&&b<105;
    if(episode==4)foliage=g>b-6&&r<147&&b<155||b<103&&g<126;
    // The volcano painting has deep blue shadows on the upper branches.
    if(episode==3)foliage=b<188&&g<150||b<160&&g>b-6&&r<147;
    if(foliage)skyMask[i]=0;
    else if(episode==0&&i/w<ridge[i%w]-2&&g>185&&b>155&&r>192)skyMask[i]=255;
   }
  }
  CleanSky();
 }
 // Fill a bank with soft overlapping cells. Individual lobes grow at different
 // rates and drift at slightly different speeds as the air rises.
 void Puff(int stride,int rows,double[] map,double x,double y,double rx,double ry,double power){
  if(rx<.5||ry<.5)return;
  int x0=Math.Max(0,(int)(x-rx)),x1=Math.Min(stride-1,(int)(x+rx));
  int y0=Math.Max(0,(int)(y-ry)),y1=Math.Min(rows-1,(int)(y+ry));
  for(int j=y0;j<=y1;j++){
   double dy=(j-y)/ry,margin=1-dy*dy;
   for(int i=x0;i<=x1;i++){
    double dx=(i-x)/rx,m=margin-dx*dx;
    if(m>0)map[j*stride+i]+=power*m*m;
   }
  }
 }
 // Integrate signed wind once per simulation tick. Changing direction must
 // never mirror a cloud or shift an existing cloud bank to a new location.
 double airTravel,airSpeed;
 double AirTarget(int slot){
  int key=site.seed%2791+slot*137;
  double roll=Rand(key);
  if(roll<1-odds[(int)Event.Wind]*.01)return 0;
  return Prevailing*(Rand(key+13)<.59?.38+.42*Rand(key+5):1.38+1.18*Rand(key+5));
 }
 void AirStep(double dt){
  double t=time/9;
  int slot=(int)Math.Floor(t);
  double mix=Smooth(Clamp((t-slot)*3.8));
  double target=AirTarget(slot-1)*(1-mix)+AirTarget(slot)*mix;
  target*=.88+.12*Math.Sin(time*1.81+site.seed%37);
  if(storm>0)target=target*(1-RainPower())+RainPower()*2.3*Prevailing;
  if(odds[(int)Event.Wind]==0&&storm<=0)target=0;
  if(airSpeed*Prevailing<0)airSpeed=0;
  double before=airSpeed;
  airSpeed=Approach(airSpeed,target,dt*(fire>0?4.2:1.85));
  airTravel+=dt*(before+airSpeed)*.5;
 }
 // A bank is keyed by its air mass and birth interval. No frame loop or
 // simulation RNG. Overlapping generations share the same integrated wind.
 static double CloudRandom(int key){
  unchecked{
   uint u=(uint)key;
   u^=u>>16;u*=0x7feb352d;u^=u>>15;u*=0x846ca68b;u^=u>>16;
   return u/4294967296.0;
  }
 }
 static double Evolve(int key,double t){
  int n=(int)Math.Floor(t);
  double a=CloudRandom(key+n);
  return a+(CloudRandom(key+n+1)-a)*Smooth(t-n);
 }
 void CloudBanks(double wind,int rows){
  for(int layer=0;layer<3;layer++){
   bool thin=layer==0;
   double shift=wind*(thin?1.37:layer==1?2.54:3.94);
   int spacing=thin?171:layer==1?221:309;
   double span=thin?49:layer==1?72:93;
   int start=(int)Math.Floor((-shift-300)/spacing);
   for(int id=start;id*spacing+shift<w+300;id++){
    int key=unchecked(site.seed*97+id*73856093+layer*19349663+episode*8317);
    double t=time/span+CloudRandom(key);
    int now=(int)Math.Floor(t);
    for(int birth=now-1;birth<=now;birth++){
     int seed=unchecked(key+birth*83492791);
     double age=t-birth;
     double life=Smooth(Clamp(age*2.4))*Smooth(Clamp((2-age)*1.52));
     if(life<.01||CloudRandom(seed+12)<(thin?.16:layer==1?.09:.24))continue;
     double loose=CloudRandom(seed+1),width=31+82*CloudRandom(seed+2);
     double cx=id*spacing+shift+spacing*(.1+.8*CloudRandom(seed+3));
     double cy=12+skyH*((thin?.36:layer==1?.29:.22)+.35*CloudRandom(seed+4));
     double height=(thin?4+6*loose:12+21*loose)*Math.Min(1.24,skyH/58.0);
     double lean=CloudRandom(seed+7)*.46-.23;
     int count=5+(int)(CloudRandom(seed+8)*10);
     double growth=.65+.45*Evolve(seed+289,time*.053);
     for(int j=0;j<count;j++){
      int k=seed+971*(j+1);
      double q=2*(j+.75*CloudRandom(k))/count-1;
      double swell=Evolve(k+53,time*(.052+.081*CloudRandom(k+1)));
      double f=(1-.68*q*q)*growth*(.53+.84*swell);
      double x=cx+q*width*(.83+.1*age)+2*(Evolve(k+183,time*.031)-.5);
      double y=cy+q*lean*height+height*.33*(Evolve(k+271,time*.063)-.6);
      double ry=height*f,rx=(thin?32:14)+width*.22*f;
      double density=life*(thin?.42:.85)*(.44+.75*Evolve(k+382,time*.097));
      Puff(w,rows,billows,x,y-ry*.55,rx,ry,density);
      if(thin)continue;
      Puff(w,rows,billows,x+lean*ry,y-ry*1.21,rx*.61,ry*.63,density*.85);
      Puff(w,rows,billows,x+rx*.62,y-ry*.29,rx*.58,ry*.43,density*.77);
      // Small satellite lobes catch light along the upper edge.
      double offset=rx*(CloudRandom(k+8)-.5);
      Puff(w,rows,billows,x+offset,y-ry*1.56,rx*.34,ry*(.22+.27*swell),density*.75);
      Puff(w,rows,billows,x-rx*.62,y-ry*.68,rx*.39,ry*.43,density*.62);
     }
    }
   }
  }
 }
 void Clouds(){
  if(skyMask==null)SkySetup();
  if(time>=lastSky&&time-lastSky<.078&&lastSky>=0){Array.Copy(skyPixels,p,skyPixels.Length);return;}
  lastSky=time;
  Array.Clear(billows,0,billows.Length);
  bool warm=episode==0&&scene==1&&bands==1;
  int rows=skyH+12;
  // A light upper current keeps cloud banks moving during ground-level lulls.
  double wind=CloudPosition;
  double amount=CloudAmount();
  if(amount>0)CloudBanks(wind,rows);
  if(amount<1)for(int i=0;i<billows.Length;i++)billows[i]*=amount;
  int blue=warm?0xcc8e96:episode==3?0x136aca:0x2595ef;
  int horizon=warm?0xffdf9a:0xb9e8ff;
  int[] lights={0x8994c1,0xaab4d8,0xc7d0ea,0xe5e4ef,0xffeddc,0xfff4d7,0xfffce6};
  if(warm)lights=new[]{0xd07c71,0xe59579,0xffb480,0xffcd8b,0xffdf9a,0xffebad,0xfff2be};
  if(episode==4&&fordLight==0){
   blue=0xde627c;horizon=0xffc27d;
   lights=new[]{0xa34b79,0xbf5172,0xda5b71,0xee7271,0xfa9572,0xffb578,0xffdd8e};
  }else if(episode==4&&fordLight==2){
   blue=0x05133b;horizon=0x2456a0;
   lights=new[]{0x101d53,0x192e65,0x233d7d,0x2a5195,0x315d9f,0x3c69ac,0x4d7cba};
  }
  for(int y=0;y<skyH;y++){
   double depth=y/(double)skyH;
   int sky=Mix(blue,horizon,Smooth(Clamp(depth*1.12)));
   for(int x=0;x<w;x++){
    int i=w*y+x,a=skyMask[i];if(a==0){skyPixels[i]=bg[i];continue;}
    int k=i+12*w,c=sky;
    cloudAlpha[i]=0;
    if(cloudLight!=null)cloudLight[i]=0;
    if(billows[k]>.015){
     double u=x-wind*3.94;
     double curl=Noise(u*.064,y*.087-time*.072)*.16+Noise(u*.19+time*.025,y*.22)*.078+Noise(u*.52,y*.45-time*.15)*.032;
     double v=billows[k]+curl;
     if(v>.13){
      double cap=billows[k]-billows[k-3*w];
      double baseShade=Clamp(billows[k-9*w]*.52);
      double side=billows[k]-billows[k-Math.Min(4,x)-2*w];
      double fleck=Noise(u*.121,y*.17+time*.065);
      double light=.59+.59*cap-.39*baseShade+.2*side+curl*1.27+.105*fleck;
      int tone=(int)(Clamp(light)*6.99);
      if(v<.24&&billows[k-3*w]<.12)tone=6;
      double mist=Smooth(Clamp((1-depth)*2.7));
      double opacity=Smooth(Clamp((v-.13)*3.9))*.96*mist*amount;
      cloudAlpha[i]=(byte)(opacity*255);
      if(cloudLight!=null)cloudLight[i]=(byte)(opacity*(102+tone*25));
      int cloud=lights[tone];
      if(episode!=4||fordLight!=2){
       double rim=Clamp(1-Math.Abs(v-.28)*4.8)*Clamp(.28+cap*3+side);
       if(rim>.23)cloud=Mix(cloud,lights[6],rim>.61?.88:.52);
       else if(fleck<-.34&&tone>0)cloud=Mix(cloud,lights[tone-1],.53);
      }
      c=Mix(sky,cloud,opacity);
     }
    }
    skyPixels[i]=tundra!=null?c:Mix(a<255?DistanceColor(bg[i]):bg[i],c,a/255.0);
   }
  }
  Array.Copy(skyPixels,p,skyPixels.Length);
 }
}
