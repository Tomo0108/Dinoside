using System;
using System.IO;
using System.Linq;
partial class World {
 // Time is sampled, never advanced, by rendering. No simulation random draws.
 double stormLength=31;
 double Overcast(){
  return storm<=0?0:Smooth(Clamp(storm/3.8))*Smooth(Clamp((stormLength-storm)/3.5));
 }
 double RainPower(){
  return storm<=0?0:Smooth(Clamp((storm-.95)/3.2))*Smooth(Clamp((stormLength-storm-1.3)/3.1));
 }
 // The strip uses enlarged pixel-art discs so the terrain is legible at
 // desktop scale. Radii are in logical pixels, independent of screen width.
 double LunarRadius(double rise){
  double radius=skyH*(.226+.045*Smooth(Clamp(1-rise)));
  if(bands>1)radius=Math.Min(radius,(skyH*.63-25)/2);
  return Math.Max(5,Math.Min(27,radius));
 }
 int OrbRadius(bool moon){
  double phase=((day+(moon?.26:.76))%1)*2;
  double low=Smooth(Clamp(1-Math.Sin(Math.PI*phase)));
  int radius=(int)Math.Round(skyH*(moon?.226+.045*low:.216+.042*low));
  if(bands>1)radius=Math.Min(radius,(int)((skyH*.63-25)/2));
  return Math.Max(5,Math.Min(27,radius));
 }
 double OrbTrack(double path){
  return .20+.60*(.47*path+.53*Smooth(Clamp(path)));
 }
 int OrbHeight(int r,double rise){return (int)Math.Round(OrbCenterY(r,rise));}
 double OrbCenterY(double r,double rise){
  double peak=Math.Max(r+(bands>1?24:3),skyH*.23);
  double sink=Smooth(Clamp((.32-rise)/.32));
  double target=skyH*.57+r*1.12;
  return peak+(Math.Max(peak,skyH*.55)-peak)*(1-rise)+sink*(target-Math.Max(peak,skyH*.55));
 }
 static double Basin(double x,double y,double cx,double cy,double rx,double ry){
  double u=(x-cx)/rx,v=(y-cy)/ry;
  return 1-u*u-v*v;
 }
 static int MoonRock(double x,double y,double d){
  // The dark maria are fixed to the disc, even as the sky scrolls past.
  double rock=Noise(x*6+11,y*6-8)*.35+Noise(x*13,y*13)*.19;
  double basin=Math.Max(Basin(x,y,-.32,-.38,.36,.29),Basin(x,y,-.65,-.06,.24,.42));
  basin=Math.Max(basin,Basin(x,y,-.39,.25,.23,.15));
  basin=Math.Max(basin,Basin(x,y,.23,-.31,.20,.19));
  basin=Math.Max(basin,Basin(x,y,.41,-.045,.23,.19));
  basin=Math.Max(basin,Basin(x,y,.72,-.25,.105,.095));
  basin=Math.Max(basin,Basin(x,y,.57,.22,.13,.155));
  double tone=basin+rock;
  int c=tone>.53?0x99a8c1:tone>.04?0xb2bfd2:tone>-.27?0xd4d9db:rock<-.17?0xe5e4d7:0xfff3d9;
  // Sunlit crater lips and a small southern ray system.
  double tx=x+.15,ty=y-.52;
  if(Math.Abs(ty-tx*.74)<.028||Math.Abs(tx+ty*.25)<.026||Math.Abs(ty+tx*1.21)<.026)
   c=Mix(c,0xfffff2,.8*Clamp(1-(tx*tx+ty*ty)*5));
  double crater=Math.Max(Basin(x,y,-.15,.52,.13,.12),Basin(x,y,-.29,-.04,.108,.095));
  crater=Math.Max(crater,Basin(x,y,.33,.48,.08,.078));
  if(crater>-.46)c=crater>.42?0xacb1bd:0xffffef;
  if(d>.76)c=Mix(c,0xabbdd8,Clamp((d-.76)*3.6)*(.5+.28*y+.18*x));
  if(d>.87&&x+y<.28)c=0xfffae1;
  double dust=Noise(21*x,21*y);
  if(d<.79&&dust>.49)c=Mix(c,0x828cae,.32);
  if(d<.86&&dust<-.53)c=Mix(c,0xfffce9,.47);
  c=Mix(c,0x6579af,.46*Smooth(Clamp((x+.52*y-.32)*1.4)));
  return c;
 }
 static int SunSurface(double x,double y,double d,double low){
  // A white-hot core with a broken, warmer lower limb, without an outline.
  double edge=d+.115*y+.038*Noise(7*x,7*y);
  int gold=edge>.90?0xffd583:edge>.76?0xffefab:edge>.56?0xfffbd9:0xfffff6;
  int sunset=edge>.84?0xff8235:y>.48?0xffac42:y>.08?0xffcb5a:y>-.38?0xffe884:0xfff3b2;
  return Mix(gold,sunset,low);
 }
 // A low sun warms the horizon and the sunlit edge of each drifting bank.
 double rimLight;
 int rimX;
 // The foreground already includes the local weather and terrain grading.
 // Composite it once, after the disc, corona and rays are complete.
 int CloudForeground(int i,int back){
  return Mix(back,p[i],SunBlocked(i));
 }
 // Independent motion at the limb and in the longer rays. All phases use
 // simulation time so the light freezes along with the rest of the scene.
 double Corona(double angle,double r){
  if(r>=3.9)return 0;
  double a=angle-.105*time-.032*Math.Sin(.81*time);
  double b=angle+.072*time;
  double beam=.5+.5*Math.Cos(8*a+.38*Math.Sin(3*b));
  beam*=beam;beam*=beam;beam*=beam;beam*=beam;
  double silk=.5+.5*Math.Cos(21*b+1.35*Math.Sin(6*a));
  silk*=silk;silk*=silk;
  double length=2.94+.55*Math.Cos(4*a)+.36*Math.Sin(3*b+time);
  return .53*beam*Smooth(Clamp((length-r)/1.72))+
         .32*silk*Smooth(Clamp((2.13-r)/1.08));
 }
 int DaySun(int sky,double u,double v,double d,double light){
  if(light<=0||d>=36)return sky;
  double r=Math.Sqrt(d);
  if(r<=1){
   // Fine pearly highlights give way to pale lemon at the limb.
   double grain=Noise(u*13,v*13)*.034+Noise(u*5,v*5)*.046;
   double limb=Clamp(d+.08*v+.045*u+grain);
   int face=Mix(0xfffffd,0xfff9c1,Smooth(Clamp((limb-.24)*1.55)));
   face=Mix(face,0xffdc77,Smooth(Clamp((limb-.74)*3.9))*.8);
   return Mix(sky,face,light);
  }
  double gap=r-1;
  double haze=Smooth(Clamp((6-r)/4.8));
  double rays=r<3.9?Corona(Math.Atan2(v,u),r):0;
  gap*=1+.085*Math.Sin(time*1.18);
  double glow=1/(1+gap*gap*2.6);
  int c=Mix(sky,0xfff4ce,light*haze*(.28/(1+.42*gap)+rays));
  c=Mix(c,0xffce66,light*.58*glow);
  return Mix(c,0xfffbd7,light*Clamp(.89/(1+gap*gap*14)+rays*.7));
 }
 void Sundown(int cx,int cy,int r,double power){
  if(power<.003)return;
  rimX=cx;rimLight=power;
  double length=Math.Max(140,skyH*4.3);
  double spread=r*1.48;
  int limit=episode==4?riverLine:Math.Min(h,Floor(0));
  for(int x=0;x<w;x++){
   double u=(x-cx)/length;
   double fall=1/(1+u*u*2.8);
   double streak=Noise((x-airTravel*4)*.028,time*.065)*.12;
   double dx=x-cx;
   for(int y=0;y<limit;y++){
    int i=y*w+x;
    double dy=y-cy;
    double v=dy/skyH;
    double glare=1/(1+dx*dx/(spread*spread)+dy*dy/(spread*spread*.73));
    double opening=y<skyH?skyMask[i]/255.0:0;
    if(opening<1){
     double veil=power*(1-opening);
     double ray=Smooth(Clamp(.43+Noise((dx/(1+Math.Max(0,v)*1.5)-airTravel*2)*.052,time*.057)));
     int c0=p[i];
     int warm=Mix(c0,0xcd5630,.26*veil);
     double shaft=fall*(.2+.36*ray)*Smooth(Clamp(1-v*.96));
     p[i]=Mix(warm,0xffb746,veil*(shaft+.52*glare));
    }
    if(opening==0)continue;
    double hot=fall/(1+v*v*16);
    double weight=power*opening;
    double band=Smooth(Clamp(y/(double)skyH*1.8+.24));
    double density=Clamp(billows[i+12*w]*.76);
    double edge=Clamp((billows[i+12*w]-billows[i+10*w])*2+.21)*(1-density);
    int color=Mix(0xb44972,0xff7934,band);
    int c=Mix(p[i],color,weight*(.32+.25*band+.17*fall));
    c=Mix(c,0xffc24a,weight*(.24+streak+.52*hot)*(1-.71*density));
    p[i]=Mix(c,0xfff4b3,weight*(edge*.68+.39*hot*hot+.83*glare)*(1-.42*density));
   }
  }
 }
 void SkyLightSource(int[] lut){
  if(episode==1||episode==4||skyMask==null)return;
  bool moon=day<.24||day>.74;
  if(moon!=(lut!=null)||moon&&(episode!=0||tundra!=null))return;
  double path=((day+(moon?.26:.76))%1)*2;
  double rise=Math.Sin(Math.PI*path);
  double strength=Smooth(Clamp(rise*9))*(1-Overcast())*(1-smoke*(moon?.97:.32));
  if(strength<=0)return;
  int cx=(int)(w*OrbTrack(path)),r=OrbRadius(moon);
  double disc=moon?r+.42:Math.Min(27,skyH*(.216+.042*Smooth(Clamp(1-rise))))+.42;
  if(bands>1&&!moon)disc=Math.Min(disc,r+.42);
  int cy=OrbHeight(r,rise);
  // The last sliver goes behind the local ridge before twilight fades.
  if(!moon&&rise<.35){
   int skylineY=0;
   for(int x=Math.Max(0,cx-r);x<=Math.Min(w-1,cx+r);x++)
    for(int y=skyH-1;y>=0;y--)if(skyMask[y*w+x]>72){skylineY=Math.Max(skylineY,y);break;}
   double descent=Smooth(Clamp((.35-rise)/.35));
   cy=(int)Math.Round(OrbHeight(OrbRadius(false),.35)*(1-descent)+(skylineY+r+1)*descent);
  }
  if(!moon)SunShade(cx,cy,disc,strength);
  double low=Smooth(Clamp((.78-rise)/.65));
  if(!moon&&episode!=3){
   reflectionPower=strength*DiscExposure(cx,cy,r);
   // Scattered sunset colour persists when the ridge hides the disc.
   // The narrow highlight on the animal fades with the exposed portion.
   Sundown(cx,cy,r,Smooth(Clamp((.69-rise)/.49))*strength);
   rimLight*=Math.Sqrt(reflectionPower/strength);
  }
  // Keep the lunar centre and radius continuous between logical pixels.
  double mx=w*OrbTrack(path),my=cy;
  if(moon){
   double radius=LunarRadius(rise);
   my=OrbCenterY(radius,rise);disc=radius+.42;
  }
  int glow=Mix(Mix(0xffdf78,0xff993e,low),0xff5221,smoke);
  for(int y=0;y<skyH;y++)for(int x=Math.Max(0,cx-7*r);x<Math.Min(w,cx+7*r);x++){
   int i=y*w+x;
   double opening=skyMask[i]/255.0;
   if(opening<=0)continue;
   if(moon){
    if(openNight[i]==0)continue;
    double u=(x-mx)/disc,t=(y-my)/disc,q=u*u+t*t;
    if(q>=36)continue;
    double edge=Smooth(Clamp(.5+(1-Math.Sqrt(q))*disc));
    double halo=(.58/(1+.34*q)+.19*Clamp(2-q))*Smooth(Clamp((36-q)/32));
    double light=strength*opening*(1-.35*Clamp(billows[i+12*w]*.46));
    int lunar=Mix(p[i],0xa1ceff,halo*light*(1-edge));
    if(edge>0)lunar=Mix(lunar,MoonRock(u,t,q),edge*light);
    p[i]=lunar;
    continue;
   }
   double d=((x-cx)*(x-cx)+(y-cy)*(y-cy))/(disc*disc);
   if(d>=36)continue;
   double v=strength*opening;
   int back=p[i],midday=back;
   double daylight=1-Smooth(Clamp(low*2.5));
   if(daylight>0){
    midday=DaySun(back,(x-cx)/disc,(y-cy)/disc,d,v*(d>1?1-cloudShade:1));
    if(daylight==1){p[i]=CloudForeground(i,midday);continue;}
   }
   if(v<=0)continue;
   if(d>1)v*=1-cloudShade;
   if(d<=1){
    double u=(x-cx)/disc,t=(y-cy)/disc;
    int c=Mix(SunSurface(u,t,d,low*.92),0xff5728,smoke);
    c=Mix(c,0xfffee1,low*Clamp(1.18-d-.34*t));
    back=Mix(back,c,v);
   }else{
    // Keep the inner glow. Fade by squared radius to zero with zero slope
    // before the rectangular scan limit, including diagonal pixels.
    double falloff=.84/(1+.26*d);
    double rays=d<16?Corona(Math.Atan2(y-cy,x-cx),Math.Sqrt(d)):0;
    falloff+=.38*rays;
    falloff*=Smooth(Clamp((36-d)/32));
    {
     double corona=.45*rays+Smooth(Clamp((10-d)/9))*.47/(1+4*(d-1));
     falloff=falloff*(1-.51*low)+low*corona;
     if(low>.1)back=Mix(back,0xffe69a,v*low*corona);
    }
    back=Mix(back,glow,v*falloff);
   }
   p[i]=CloudForeground(i,Mix(back,midday,daylight));
  }


 }
 double Bolt(out int seed,out int x){
  int cycle=(int)(time/5.7);
  seed=cycle*311+site.seed%777;
  x=(int)(w*(.16+.68*Rand(seed)));
  double t=time-cycle*5.7-.55-2.2*Rand(seed+1);
  if(t<0||t>1.12)return 0;
  // Let distant flashes die out with the retreating cloud bank.
  double power=RainPower()*Smooth(Clamp((Overcast()-.45)/.42));
  return power*Clamp(Math.Exp(-t*6)+.52*Math.Exp(-Math.Abs(t-.26)*17));
 }
 void Fork(int x,int y,int length,int dx,int seed,double alpha,bool main){
  int old=x;
  for(int j=0;j<length;j++){
   int u=x+dx*j/length+(int)((Noise(j*.085,seed)*7+Noise(j*.42,seed+41)*2.4)*Math.Min(1,j*.24));
   int v=y+j;
   double f=alpha*Clamp((length-j)*.12);
   if(main&&j%3==0)Halo(u,v,9,7,0x8cc8ff,.25*f);
   for(int k=Math.Min(old,u);k<=Math.Max(old,u);k++){
    Tint(k-1,v,0x8bb3ff,.45*f);Tint(k+1,v,0x99cbff,.5*f);
    Tint(k,v,0xf5fdff,f);
   }
   if(main&&j%13==8&&j<length*.75)
    Fork(u,v,Math.Max(3,(length-j)/2),(j%2==0?1:-1)*(11+j%17),seed+j,.62*f,false);
   old=u;
  }
 }
 // A sloping deck with two levels of rolling, scalloped undersides.
 // Every horizontal coordinate is sampled in the prevailing air mass.
 static readonly int[] rainTones={0x192338,0x202c45,0x293753,0x364661,0x445574,0x526785,0x687e9a,0x8298b0,0xa4b7c6};
 void RainDeck(double cover,double flash,int strike){
  double scroll=CloudPosition;
  for(int x=0;x<w;x++){
   double u=x-scroll*3.94,v=x-scroll*2.54;
   double shelf=.48+.135*Noise(v*.011,7+time*.037)+.075*Noise(v*.031,6+time*.049);
   double roll=.31+.16*Noise(u*.014,2.6+time*.04)+.09*Noise(u*.037,7-time*.064);
   double shaft=Clamp(.48+Noise(v*.034,4.2+time*.061));
   double distance=(x-strike)/112.0;
   double glow=flash/(1+distance*distance);
   for(int y=0;y<skyH;y++){
    int k=y*w+x;if(skyMask[k]==0)continue;
    double z=y/(double)skyH;
    double billow=Noise(u*.033,y*.081-time*.065);
    double curls=Noise(u*.095,y*.155+time*.06)*.7+Noise(u*.28,y*.33-time*.07)*.3;
    double lobes=Noise(v*.036,y*.069+time*.052);
    double back=shelf-z+.105*lobes+.027*Noise(v*.13,y*.17+time*.061);
    double near=roll-z+.106*billow+.057*curls;
    double rim=Clamp(1-Math.Abs(near)/.085);
    double thick=Smooth(Clamp(.55+near*18));
    double bank=Smooth(Clamp(.56+back*15));
    double light=.49+.24*lobes+.14*curls+.16*Clamp(1-back*9);
    light+=(.21+.22*billow+.17*curls+.21*rim-light)*thick;
    int tone=(int)(Clamp(light+glow*.42)*8.99);
    int cloud=rainTones[tone];
    double alpha=Math.Max(thick,bank);
    int air=Mix(0x677d9c,0xb4c1cc,z);
    air=Mix(air,0x435879,shaft*.33*Clamp(1-z));
    int c=Mix(air,cloud,alpha);
    c=Mix(c,0xf7f5ff,glow*(.16+.56*rim+.18*Clamp(1-z*2)));
    p[k]=Mix(p[k],c,cover*(skyMask[k]/255.0)*(.86+.14*alpha));
   }
  }
 }
 void Front(double rain){
  double cover=Overcast();
  if(cover<=0)return;
  int seed,x;double power=Bolt(out seed,out x);
  int depth=Math.Min(h,Floor(0));
  RainDeck(cover,power,x);
  if(power>.01){
   Halo(x,3,Math.Min(260,Math.Max(85,w/5)),depth,0xbad8ff,.56*power);
   Fork(x,0,(int)(depth*(.48+.25*Rand(seed+14))),Prevailing*17,seed,power,true);
  }
 }
 void Showers(double rain){
  if(rain<=0)return;
  // Far rain is fine and dense. Near streaks end on each band of terrain.
  for(int b=0;b<bands;b++){
   int floor=Floor(3*b+1),top=b==0?0:Floor(3*b-2)+6;
   for(int layer=0;layer<3;layer++){
    int n=w*(floor-top)/(layer==0?124:layer==1?205:440);
    double wind=-Prevailing*(.105+.065*Math.Abs(airSpeed)+.022*Math.Sin(time*.94+b)+layer*.034);
    for(int i=0;i<n;i++){
     int key=i*13+layer*527+b*91;
     double speed=107+layer*65+Rand(key)*61;
     double travel=time*speed+Rand(key+3)*290;
     int span=floor-top+14;
     double phase=travel%span;
     int x=(int)((Rand(key+1)*w+Math.Floor(travel/span)*137+2*w+80-phase*wind)%w);
     int y=top-12+(int)phase;
     int len=3+3*layer+(int)(Rand(key+2)*4);
     double a=rain*(.13+.13*layer)*(.42+.58*Rand(key+5));
     for(int j=0;j<len&&y+j<floor;j++)if(y+j>=top)
      Tint(x-(int)(j*wind),y+j,0xc5e6ff,a*(.45+.55*j/len));
    }
   }
   for(int i=0;i<w/9;i++){
    double t=time*3.8+Rand(i)*37;int x=(int)(w*Rand((int)t*73+i*19+b));
    double q=t-(int)t;int y=floor+(i%7)-3;
    for(int d=-1;d<=1;d+=2){
     Tint(x+d*(int)(q*4),y-(int)(q*(1-q)*(6+i%10)),0xd1f3ff,rain*(1-q)*.81);
     Tint(x+d*(int)(q*6),y,0x80d4fa,rain*(1-q)*.52);
    }
   }
  }
 }
 // The two rims share their end points. Lava exits through the saddles
 // of the near wall, leaving raised teeth silhouetted against the jets.
 double VentRadius{get{return Math.Max(12,Math.Min(mountainW*.039,mountainH*.265));}}
 static double Peak(double u,double center,double width){
  return Math.Max(0,1-Math.Abs(u-center)/width);
 }
 int Lip(double u,bool near){
  double a=Math.Abs(u),arch=Math.Sqrt(Math.Max(0,1-u*u));
  double rough=Noise(u*13,5)*.026+Noise(u*34,8)*.014;
  double relief=near?
   .043*arch-.061*Peak(u,-.55,.24)-.047*Peak(u,.36,.21)-.034*Peak(u,.07,.15):
   -.057*arch-.078*Peak(u,-.47,.35)-.055*Peak(u,.21,.26)-.025*Peak(u,.56,.23);
  double wall=-.079*Peak(u,-.91,.46)-.065*Peak(u,.86,.37);
  return summit+(int)Math.Round(mountainH*(relief+wall+rough+.115*Math.Max(0,a-1)));
 }
 void Crater(double t,bool near){
  int cx=w/2;
  double r=VentRadius,heat=Clamp((t-4)/5)*Clamp((74-t)/26);
  double pulse=Surge(t);
  int limit=(int)Math.Ceiling(r*2.4);
  for(int i=-limit;i<=limit;i++){
   double u=i/r,a=Math.Abs(u);
   int x=cx+i;
   if(x<0||x>=w)continue;
   int top=Lip(u,near),bottom=summit+(int)(mountainH*(.163+.048*a+.024*Noise(i*.12,3)));
   int lake=summit-(int)(mountainH*.026*Math.Sqrt(Math.Max(0,1-u*u)));
   double light=Clamp(.44+.11*(Lip(u-1/r,near)-Lip(u+1/r,near)));
   for(int y=Math.Max(0,top);y<=bottom&&y<h;y++){
    int d=y-top;
    double ridge=i-Math.Sign(i)*d*(.85+.91*a);
    double facets=Noise(ridge*.16,y*.105)*.47+Noise(ridge*.45,y*.21)*.26;
    double grain=Noise(i*.76,y*.72);
    double value=Clamp(.12+.61*light+facets+.14*grain+.12*d/(bottom-top));
    int c=value<.23?0x242239:value<.39?0x393248:value<.56?0x514761:value<.74?0x706078:0x99808a;
    if(!near&&a<1){
     double wall=Clamp((y-top)/(double)Math.Max(1,lake-top));
     c=Mix(c,0x20192e,.28+.52*wall);
     c=Mix(c,0xff4810,heat*wall*wall*(.64+.19*grain));
     if(y>=lake){
      double bubble=Noise(i*.19+t*2,y*.57-t*3);
      c=Mix(0x251f31,hotPalette[4+(int)(Clamp(.53+.52*bubble+.19*pulse)*4)],heat);
     }
    }else{
     double flux=heat*Clamp(1-a*.76)*Clamp(1-d/(.1*mountainH));
     c=Mix(c,0xff5b17,flux*(.42+.41*value));
    }
    if(d<2&&value>.25)c=Mix(c,0xffac4a,heat*Clamp(1.3-a*.64)*(d==0?.91:.44));
    if(d==0)c=Mix(c,0xffd6a0,(1-heat)*.29);
    Tint(x,y,c,Clamp((bottom-y)/(.17*mountainH))*Clamp((2.4-a)*1.5));
   }
  }
 }
 // Columns 0,1,2 of each terrain band share the saved regrowth map:
 // ground forage, crown recovery and scorch expiry, respectively.
 int Trees{get{return bands>1?1:Math.Max(2,(int)Math.Round(w/250.0));}}
 int TreeX(int band,int k){
  if(bands>1)return (int)(w*(band%2==0?.78:.22));
  return (int)((k+.5+.19*windField[(site.seed+band*37+k*107)&65535])*w/Trees);
 }
 int Crown(int lane,int x){return Patch(lane,x)+w;}
 int Ash(int lane,int x){return Patch(lane,x)+2*w;}
 double Char(int band,int x){return Clamp((regrow[Ash(3*band,x)]-time)/26);}
 static bool TreeBrowser(Fossil f){return !f.meat&&f.kind>=9&&f.kind<=12;}
 public static bool High(Animal a){return TreeBrowser(a.f);}
 int BrowseHeight(Animal a){
  Skin skin=GetSkin(a.f);
  double lift=a.f.kind==9?.92:a.f.kind==10?.91:a.f.kind==11?.88:.89;
  return (int)Math.Round(Span(a)*skin.h/skin.w*lift);
 }
 bool CrownTarget(Animal a){
  if(episode!=0||Char(a.lane/3,(int)a.goal)>0)return false;
  for(int k=0;k<Trees;k++)if(TreeX(a.lane/3,k)==a.goal)return true;
  return false;
 }
 double Reach(Animal a){return High(a)?Span(a)*.51+43:Span(a)*.46;}
 bool SeekCrown(Animal a){
  if(episode!=0||BrowseHeight(a)<15)return false;
  double best=double.MaxValue;int selected=-1,face=1;
  for(int k=0;k<Trees;k++){
   int x=TreeX(a.lane/3,k);
   if(regrow[Crown(a.lane,x)]>time||Char(a.lane/3,x)>0)continue;
   for(int side=-1;side<=1;side+=2){
    if(animals.Any(z=>z!=a&&z.lane/3==a.lane/3&&(z.mode=="forage"||z.mode=="eat")&&
      High(z)&&z.goal==x&&z.force==side))continue;
    double dest=x-side*Reach(a);
    if(dest<Span(a)*.47||dest>w-Span(a)*.47)continue;
    double delta=dest-a.x;
    double cost=Math.Abs(delta)+(side!=a.dir?12:0)+(delta*side<0?24:0);
    if(cost>=best)continue;
    best=cost;selected=x;face=side;
   }
  }
  if(selected<0)return false;
  a.goal=selected;a.force=face;
  a.Act("forage",time+5+Math.Min(42,best/4.8));return true;
 }
 double ToCrown(Animal a){
  int x=(int)a.goal;
  if(!CrownTarget(a)||regrow[Crown(a.lane,x)]>time){a.Act("look",time+1);return 0;}
  int side=a.force<0?-1:1;
  double gap=x-side*Reach(a)-a.x;
  if(Math.Abs(gap)<2.6){
   a.dir=side;a.pending=side;
   if(a.facing==side&&Math.Abs(a.velocity)<1){
    a.Act("eat",time+5.6+R()*2.4);meals++;
   }
   return 0;
  }
  a.dir=gap>0?1:-1;
  return Math.Min(6.5,Math.Abs(gap)*.62);
 }
 void Forest(){
  bool tall=pool.Any(TreeBrowser)||animals.Any(z=>High(z));
  for(int band=0;band<bands;band++){
   int floor=Floor(band*3+1);
   for(int i=0;i<w;i++){
    double burnt=Char(band,i);
    if(burnt>0)burnt*=.78+.16*Noise(i*.15,2);
    if(burnt<=0)continue;
    int ash=Mix(0x2c2324,0x745041,.5+.45*Noise(i*.19,2));
    int slope=6+(int)(4*Rand(i/4));
    for(int j=-slope;j<6;j++){
     double edge=Clamp((slope+j)/5.0)*Clamp((6-j)/4.0);
     Tint(i,floor+j,ash,burnt*edge*(.68+.32*Rand(i*31+j)));
    }
   }
   for(int k=0;k<Trees;k++)Grove(band,k,floor,tall);
  }
 }
 int FireDirection{get{return Math.Sign(airSpeed);}}
 double Gust{get{return Clamp(Math.Abs(airSpeed)/2.4);}}
 void GustTrails(){
  bool ash=smoke>.12;
  int dir=ash?FireDirection:Math.Sign(airSpeed);
  double flow=airTravel*dir*.64;
  double power=ash?smoke*Gust:Smooth(Clamp((Math.Abs(airSpeed)-.43)/1.46));
  if(power<.015)return;
  for(int i=0;i<Math.Max(7,w*h/(ash?10700:8200));i++){
   int seed=i*371+fires*13;
   double cycle=flow*(.37+.25*Rand(seed))+Rand(seed+12);
   int pass=(int)Math.Floor(cycle);
   double t=cycle-pass;
   double fade=power*Math.Sin(t*Math.PI);
   int key=seed+pass*731;
   double head=Rand(key+14)*(w+180)-190+t*220;
   int y0=(int)(Rand(key+71)*h);
   int length=32+(int)(Rand(key+3)*57);
   for(int j=0;j<length;j++){
    double u=j/(double)length;
    int x=(int)head-j;
    if(dir<0)x=w-1-x;
    int y=y0+(int)(4*Math.Sin((head-j)*.034+key+t*2)-11*t+u*4);
    double a=fade*Math.Sin(u*Math.PI);
    Tint(x,y,ash?0xffe8c2:0xfaffff,a*(ash?.54:.73));
    if(j>10&&j<length*.69)Tint(x,y+3,ash?0xffc482:0xd5f5ff,a*(ash?.25:.37));
    if(ash&&j==length/3){
     Tint(x,y-2,0xffcd73,fade);
     Tint(x-dir,y-2,0xff8e38,fade);
    }
   }
  }
 }
 const double FireLife=24;
 // Accumulate extra travel, in field widths, only on the downwind side.
 // A reversal accelerates the opposite edge without retracting burnt ground.
 double westBoost,eastBoost;
 void Spread(double dt){
  if(fire<=0)return;
  double boost=.024*dt*Smooth(Clamp((FireLife-fire)/5));
  westBoost+=boost*Math.Max(0,-airSpeed);
  eastBoost+=boost*Math.Max(0,airSpeed);
 }
 struct Blaze {
  public int band,dir;public double center,age,remaining,left,right,scale;
  public double Distance(double x){return x<center?center-x-left:x-center-right;}
  public double Heat(double x){
   double edge=-Distance(x);
   // Fresh fuel burns at the leading edge, then subsides to embers.
   double fuel=1-.77*Smooth(Clamp((edge/scale-.08)/.37));
   return fuel*Clamp((edge+3)/6)*Clamp(remaining/4)*Clamp(age*1.4);
  }
 }
 // Horizontal lake and forest-lake panels share scene IDs with dry vertical ravines.
 bool CanBurn{get{return episode==0&&!Delta&&tundra==null&&(bands>1||jungle||scene==1);}}
 void ClearWaterFire(){
  if(CanBurn||episode!=0)return;
  fire=smoke=westBoost=eastBoost=0;
  foreach(var a in animals)a.burningUntil=0;
  // Old saves and rotated ravines can carry ash. Keep unrelated grazing timers.
  for(int band=0;band<bands;band++)for(int x=0;x<w;x++){
   int k=Patch(3*band,x);
   if(regrow[k+2*w]<=0)continue;
   double stamp=regrow[k+2*w]-AshLife;
   if(Math.Abs(regrow[k]-stamp-46)<.001)regrow[k]=0;
   if(Math.Abs(regrow[k+w]-stamp-69)<.001)regrow[k+w]=0;
   regrow[k+2*w]=0;
  }
 }
 int FireCount{get{return fire<=0||!CanBurn?0:bands;}}
 Blaze FrontAt(int band){
  // A vertical valley is a connected slope. The fire reaches the next
  // terrace only after crossing the intervening height at the origin.
  int steps=Math.Abs(band-fireLane);
  double age=FireLife-fire-steps*1.63;
  double t=Math.Max(0,age);
  double spread=(.008*Math.Min(4,t)+.064*Math.Max(0,t-4))*(bands>1?1.37:1);
  double join=Smooth(Clamp(t/5));
  return new Blaze{center=fx,band=band,dir=FireDirection,age=age,remaining=fire,scale=w,
   left=5+w*(spread+westBoost*join),right=5+w*(spread+eastBoost*join)};
 }
 double NearestFire(int band,double x,out Blaze nearest){
  double best=double.MaxValue;nearest=new Blaze();
  for(int k=0;k<FireCount;k++){
   var b=FrontAt(k);
   if(b.band!=band||b.age<0)continue;
   double gap=b.Distance(x);
   if(gap<0&&b.Heat(x)<.095&&b.age>5)continue;
   if(gap<best){best=gap;nearest=b;}
  }
  return best;
 }
 double FireGap(int band,double x){Blaze b;return NearestFire(band,x,out b);}
 void Burn(){
  for(int k=0;k<FireCount;k++){
   var b=FrontAt(k);if(b.age<0)continue;
   for(int i=Math.Max(0,(int)(b.center-b.left));i<=Math.Min(w-1,b.center+b.right);i++){
    if(b.Heat(i)<.13)continue;
    int col=Patch(b.band*3,i);
    regrow[col]=time+46;regrow[col+w]=time+69;regrow[col+2*w]=time+AshLife;
   }
  }
 }
 bool Escape(Animal a,double dt){
  if(a.burningUntil>time){
   if(storm>0||calm)a.burningUntil=0;
   else{
    a.hp-=dt*.032*Clamp((a.burningUntil-time)/.8);
    if(a.hp<=0){a.Act("dead",time+32);deaths++;return true;}
    if(a.mode!="run"&&a.mode!="startled")a.Act("run",a.burningUntil);
   }
  }
  if(fire<=0)return false;
  Blaze front;
  double d=NearestFire(a.lane/3,a.x,out front);
  if(d>48+Span(a)*.35&&a.mode!="run"&&a.mode!="startled")return false;
  if(d==double.MaxValue)return false;
  int side=a.x<front.center?-1:1;
  double heat=front.Heat(a.x);
  if(d<=1&&heat>.30&&a.altitude<.38)
   a.burningUntil=time+2.4+Rand(a.id+fires*79)*1.25;

  // Heat from the advancing front reaches beyond the visible flames.
  double reach=side==front.dir?9+17*Gust:9;
  double radiant=Clamp(1-Math.Max(0,d)/reach)*Clamp(front.age/1.6)*Clamp(fire/4);
  heat=Math.Max(heat,radiant*(side==front.dir?.24:.14));
  if(heat>.02){
   double exposure=(a.age<22?.18:.112)*(.72+.56*Rand(a.id+437));
   if(a.age<22&&a.mode=="startled")exposure=1.16;
   a.hp-=dt*heat*exposure*(1-a.altitude);
   if(a.hp<=0){a.Act("dead",time+32);deaths++;return true;}
  }
  // A surprised sleeper takes time to get up. Keep fleeing until past the front.
  if(a.mode!="run"&&a.mode!="startled"){
   double delay=(a.mode=="sleep"?1.31:.19)+.49*Rand(a.id+fires*13);
   a.Act("startled",time+delay);
  }
  if(a.mode=="startled"&&time<a.until){
   Move(a,0,dt);return true;
  }
  a.pending=side;
  double space=side==1?w-a.x:a.x;
  if(space<=Math.Min(w*.32,Span(a)*.49)+3){
   a.velocity=0;a.motion=Approach(a.motion,0,dt*5);a.Act("run",time+.18);
   a.pending=0;
   a.dir=a.facing;
   return true;
  }
  a.dir=side;a.Act("run",time+1.7);
  double speed=(a.age<21?10:15)+4*Rand(a.id+137);
  Move(a,speed*Smooth(Clamp((space-Math.Min(w*.32,Span(a)*.49)-2)/29)),dt);return true;
 }
 void TerraceEmbers(Blaze front){
  // Sparks travel between adjacent ledges before a new terrace can ignite.
  if(front.band==fireLane||front.age< -1.63||front.age>1.8)return;
  int parent=front.band+Math.Sign(fireLane-front.band);
  int from=Floor(parent*3+1)-10,to=Floor(front.band*3+1);
  for(int i=0;i<27;i++){
   double t=(front.age+1.63-Rand(i*17+front.band)*1.55)/1.63;
   if(t<=0||t>=1)continue;
   double arc=Math.Sin(t*Math.PI);
   int x=(int)(fx+arc*(airSpeed*9+(Rand(i+22)-.5)*31));
   int y=(int)(from+(to-from)*t-arc*(6+9*Rand(i+53)));
   Tint(x,y,0xffed94,arc);Tint(x,y+Math.Sign(from-to),0xff7b30,arc*.8);
  }
 }
 void Wildfire(){
  for(int k=0;k<FireCount;k++){
   var b=FrontAt(k);TerraceEmbers(b);if(b.age>0)DrawFire(b);
  }
  if(smoke>.12)GustTrails();
 }
 void BurningAnimals(){
  foreach(var a in animals){
   if(a.burningUntil<=time||a.age<0)continue;
   double intensity=Smooth(Clamp((a.burningUntil-time)/1.1));
   bool fallen=a.mode=="dead";
   int width=(int)Span(a);
   int cx=(int)a.x,y=Floor(a.lane)-(fallen?4:(int)(width*(a.f.kind>=9&&a.f.kind<=11?.13:.19)*(1-.46*a.crouch)+a.altitude*49));
   int dir=FireDirection;
   int radius=Math.Max(4,Math.Min(18,width/6));
   if(fallen)radius=radius*2/3;
   Halo(cx,y,radius*2,radius*2,0xff6518,.48*intensity);
   for(int n=-2;n<=2;n++){
    int seed=a.id*91+n*17;
    double u=n*.42;
    double flame=(6+radius*1.23)*(1.17-.45*Math.Abs(u)+.38*Noise(seed&255,time*4))*intensity;
    int root=y+(int)Math.Round(radius*(.32-u*u*.58+.17*Noise(seed&255,time*2)));
    Tongue(cx+(int)(u*radius),root,flame,1.8+radius*.32,dir*Gust,seed,intensity,3);
   }
   for(int j=0;j<9;j++){
    double f=(time*(.94+.22*Rand(j))+Rand(a.id*43+j))%1;
    int x=cx+(int)(radius*(2*Rand(j+71)-1+dir*f*1.68));
    Tint(x,y-(int)(f*radius*2.6),0xffed8b,intensity*(1-f));
   }
  }
 }
 // Anchor each pocket to the terrain, independent of the moving fire perimeter.
 // Sample across each rising tongue so wind bends it without tearing vertical gaps.
 void FireLayer(Blaze front,int layer){
  int ground=Floor(front.band*3+layer);
  int pitch=layer==0?14:layer==1?9:7;
  int first=Math.Max(0,(int)(front.center-front.left)/pitch);
  int last=Math.Min(w-1,(int)(front.center+front.right))/pitch;
  double wind=front.dir*Gust,scale=Math.Min(1.35,bh/148.0);
  int key=site.seed+front.band*379+layer*991;
  for(int cell=first;cell<=last;cell++){
   int seed=key+cell*71;
   int x=cell*pitch+(int)(Rand(seed)*pitch);
   if(x>=w)continue;
   double heat=front.Heat(x);if(heat<.025)continue;
   double terrain=Noise(x*.047,key&255);
   int y=ground+(int)Math.Round(3*terrain+3*Rand(seed+1)-1.5)-(layer==0?4:0);
   double fuel=.74+.42*Noise(x*.037,front.band+7)+.38*Rand(seed+9);
   double pulse=Noise(seed&255,time*3.7);
   double size=layer==0?42:layer==1?31:12;
   double height=scale*heat*size*fuel*(.88+.26*pulse+.34*Noise(x*.12,time*2.1));
   double radius=pitch*(.48+.61*Rand(seed+5))*(.21+.79*heat);
   if(layer==2){
    // Charcoal breaks up the bright footing. Coals stay behind the advancing tips.
    int r=(int)radius+2;
    Halo(x,y,r+3,4,0x2c151c,.76*Clamp(heat*3));
    for(int dx=-r;dx<=r;dx++){
     double coal=Rand(seed+dx*79);
     int cy=y+(int)(3*Rand(seed+dx*13));
     Tint(x+dx,cy,coal>.73?0xff7d22:0x531f1d,Clamp(heat*3)*(.66+.28*pulse));
    }
    if(Rand(seed+33)>.69)continue;
   }
   if(layer!=2)Halo(x,y-(int)(height*.28),pitch*2,Math.Max(6,(int)height),0xff5510,.36*heat);
   Tongue(x,y,height,radius,wind,seed,heat,layer);
  }
  if(layer!=1)return;
  for(int k=0;k<Trees;k++){
   int x=TreeX(front.band,k);
   double heat=front.Heat(x)*Clamp((fire-2)/4);
   if(heat<.04)continue;
   for(int n=-2;n<=2;n++){
    int seed=key+k*139+n*17;
    double height=heat*scale*(87-18*Math.Abs(n))*(1+.22*Noise(seed&255,time*2.8));
    Tongue(x+n*5,ground-3,height,7,wind*.75,seed,heat,1);
   }
  }
 }
 void Tongue(int x,int y,double height,double radius,double wind,int seed,double heat,int layer){
  double t=time*(3.9+Rand(seed+7)*1.6),phase=seed&255;
  double opacity=Clamp(heat*(layer==3?1:2.4))*(layer==0?.81:.97);
  for(int j=0;j<height;j++){
   double u=j/height;
   double curl=Noise(phase,j*.077-t*.61);
   double mid=x+wind*j*(.18+.47*u)+radius*u*(1.4*curl+.6*Noise(phase+21,j*.17-t));
   double r=radius*(1-u)*(.96+.32*Noise(phase+47,j*.14-t))*Math.Min(1,.56+j*.21);
   for(int col=(int)Math.Floor(mid-r-1);col<=mid+r+1;col++){
    double edge=Math.Abs(col-mid)/(r+1);
    double grain=Noise(col*.31,j*.18-t);
    double baseFade=Clamp((j+1+grain*1.6-edge*1.3)/(layer==3?4:2.5));
    double value=1.14-.88*u-.66*edge+.29*grain+.16*curl-.24*(1-baseFade);
    if(value<.09||edge>1.08+.23*grain)continue;
    int shade=(int)(Clamp(value-(layer==0?.16:.04))*7.99)+1;
    Tint(col,y-j,hotPalette[shade],opacity*baseFade*Clamp((value-.09)*5)*Clamp((1-u)*9));
   }
  }
 }
 void DrawFire(Blaze front){
  int floor=Floor(front.band*3+1);
  double age=front.age;
  int dir=front.dir;
  double gust=Gust;
  int left=Math.Max(0,(int)(front.center-front.left)),right=Math.Min(w-1,(int)(front.center+front.right));
  // A darkening column drifts away from the moving upwind and downwind edges.
  for(int i=0;i<48;i++){
   double t=(time*.26+Rand(i))%1;
   int baseX=(int)(left+(right-left)*Rand(i*59));
   int x=baseX+(int)(dir*t*t*129*gust+7*Math.Sin(t*8+i)),y=floor-10-(int)(t*bh*.74);
   int r=(int)(9+t*33);
   Halo(x,y,r,r,0x302634,Clamp(age/2)*Clamp(fire/4)*(1-t)*.36*Clamp((24-age)/6)*front.Heat(baseX));
  }
  FireLayer(front,1);
  FireLayer(front,2);
  for(int i=0;i<(right-left)*2;i++){
   int x=left+(int)(Rand(i*17)*(right-left));
   double q=(time*(.45+.43*Rand(i))+Rand(11*i))%1;
   int y=floor-(int)(q*bh*.68);
   Tint(x+(int)(q*(dir*98*gust+17*Math.Sin(i+q*3))),y,0xffcf5d,front.Heat(x)*(1-q));
  }
 }
 static void DrySite(World s){
  var f=db.First(z=>z.name=="Coelophysis bauri");
  s.Scene(f,(f.old+f.young)/2);Require(s.CanBurn);
 }
 static void CheckSpread(StreamWriter log){
  var s=new World(960,148,223);DrySite(s);s.Instant();s.fire=FireLife;s.fx=480;
  for(int i=0;i<64;i++){
   s.odds[(int)Event.Wind]=0;Require(s.AirTarget(i)==0);
   s.odds[(int)Event.Wind]=100;Require(s.AirTarget(i)!=0);
  }
  double left=0,right=0;
  for(int tick=0;tick<220;tick++){
   s.fire=FireLife-tick*.1;
   s.airSpeed=tick<60?0:tick<90?2:-2;
   s.Spread(.1);s.Burn();
   var b=s.FrontAt(0);
   Require(b.left>=left&&b.right>=right);
   if(tick==0)Require(b.left<=5&&b.right<=5);
   if(tick==59)Require(b.left==b.right);
   if(tick==89)Require(b.right>b.left+80);
   if(tick==145)Require(b.left>b.right);
   left=b.left;right=b.right;
   bool started=false,ended=false;
   for(int x=0;x<s.w;x++){
    bool burned=s.Char(0,x)>0;
    if(burned){Require(!ended);started=true;}
    else if(started)ended=true;
   }
  }
  Require(s.Char(0,0)>0&&s.Char(0,s.w-1)>0);
  s.fire=0;s.elapsed=s.Duration-4;s.weatherAt=0;s.odds[(int)Event.Fire]=100;
  for(int i=0;i<232;i++)s.Step(.1);
  Require(s.episode==0&&s.fire>0&&s.Char(0,0)>0&&s.Char(0,s.w-1)>0);
  for(int i=0;i<14;i++)s.Step(.1);
  Require(s.episode==1);
  log.WriteLine("PASS late ignition finishes before automatic scene change");
  log.WriteLine("PASS zero and full wind, one contiguous burn, both directions, edge to edge");
  s.bitmap.Dispose();
 }
 static void WindDemo(StreamWriter log,int width=960){
  var s=new World(width,148,210);s.Instant();s.weatherAt=s.arrival=300;
  int slot=1;
  while(slot<1000&&!(s.AirTarget(slot-1)*s.AirTarget(slot)>1.1&&s.AirTarget(slot)*s.AirTarget(slot+1)>0))slot++;
  Require(slot<1000);
  s.time=slot*9-5;s.airSpeed=s.AirTarget(slot-1);
  foreach(var a in s.animals)a.until=s.time+2+Rand(a.id)*5;
  double initial=s.airSpeed;
  using(var file=File.Create(width==960?"wind.rgb":"widecloud.rgb")){
   byte[] rgb=new byte[s.w*s.h*3];
   for(int frame=0;frame<138;frame++){
    for(int tick=0;tick<3;tick++){
     double before=s.airTravel;
     s.Step(1.0/30);
     Require(Math.Abs(s.airTravel-before)<.11);
    }
    s.Frame();
    if(frame==20||frame==105){
     Require(Math.Sign(s.Breeze(1))==Math.Sign(s.airSpeed));
     s.bitmap.Save((width==960?"breeze":"widebreeze")+frame+".png");
    }
    for(int j=0;j<s.p.Length;j++){
     int c=s.p[j];rgb[j*3]=(byte)(c>>16);rgb[j*3+1]=(byte)(c>>8);rgb[j*3+2]=(byte)c;
    }
    file.Write(rgb,0,rgb.Length);
   }
  }
  Require(initial*s.airSpeed>0);
  log.WriteLine("PASS steady direction and continuous clouds "+initial+" to "+s.airSpeed);
  s.bitmap.Dispose();
 }
 static void FireTrial(){
  using(var log=new StreamWriter("fire-trial.txt")){
   foreach(int width in new[]{960,210,1920}){
    var trial=new World(width,width==210?650:148,917);
    int count=0,loss=0;
    for(int n=0;n<24;n++){
     trial.RandomSite();if(!trial.CanBurn)DrySite(trial);
     trial.weatherAt=trial.arrival=300;
     trial.odds[(int)Event.Hunt]=0;
     trial.fires=n+1;trial.fire=FireLife;trial.fx=width*Rand(n*67+14);trial.fireLane=n%trial.bands;
     var cohort=trial.animals.Where(a=>a.age>=0).ToArray();
     foreach(var a in cohort)a.life=500;
     for(int tick=0;tick<480;tick++)trial.Step(.05);
     for(int band=0;band<trial.bands;band++)
      for(int x=0;x<trial.w;x++)Require(trial.Char(band,x)>.5);
     count+=cohort.Length;loss+=cohort.Count(a=>a.mode=="dead");
    }
    log.WriteLine("{0}px: {1}/{2} ({3:P1})",width,loss,count,loss/(double)count);
    trial.bitmap.Dispose();
   }
  }
 }
 public static void TestNature(){
  using(var log=new StreamWriter("nature.txt")){
   log.AutoFlush=true;
   try{
    CheckLava(log);CheckSpread(log);WindDemo(log);FireTrial();
    if(File.Exists(saveFile)){
     var prior=Decode(File.ReadAllBytes(saveFile));
     prior.Frame();prior.bitmap.Dispose();
     log.WriteLine("PASS previous autosave read, original untouched");
    }
    var s=new World(960,148,381);
    s.Instant();s.arrival=s.weatherAt=300;
    var adult=s.animals[0];adult.f=db.First(z=>z.name=="Brachiosaurus altithorax");
    s.animals.Clear();s.animals.Add(adult);
    adult.age=70;adult.life=280;adult.lane=2;adult.x=s.TreeX(0,1)-s.Reach(adult)-21;adult.dir=adult.facing=1;
    Require(s.SeekCrown(adult));int tx=(int)adult.goal;
    for(int n=0;n<180;n++)s.Step(1.0/30);
    log.WriteLine("Brachiosaurus "+adult.mode+" target "+tx+" gap "+Math.Abs(tx-adult.x));
    s.Frame().Save("browse-trees.png");
    Require(adult.mode=="eat"&&Math.Abs(Math.Abs(tx-adult.x)-s.Reach(adult))<4);
    for(int n=0;n<210;n++)s.Step(1.0/30);
    Require(s.regrow[s.Crown(2,tx)]>s.time);
    Require((s.regrow[s.Crown(2,tx-4)]>s.time)!=(s.regrow[s.Crown(2,tx+4)]>s.time));log.WriteLine("PASS high browse");
    s=new World(960,148,381);s.Instant();
    s.animals.Clear();
    {
     var trial=new World(960,148,385);trial.Instant();trial.animals.Clear();
     trial.weatherAt=trial.arrival=400;
     for(int kind=9;kind<=12;kind++){
      var browser=trial.Spawn(2,false);browser.f=db.First(z=>z.kind==kind);
      browser.age=75;browser.life=300;browser.dir=browser.facing=-1;
      browser.x=trial.TreeX(0,kind-9)+trial.Reach(browser)+4;
      Require(trial.SeekPlants(browser)&&trial.CrownTarget(browser));
     }
     for(int j=0;j<84;j++)trial.Step(1.0/30);
     foreach(var browser in trial.animals){
      log.WriteLine("browser "+browser.f.name+" "+browser.mode+" height "+trial.BrowseHeight(browser));
      Require(browser.mode=="eat"&&trial.BrowseHeight(browser)>20);
     }
     trial.Frame().Save("browse-four.png");
     RecordSeason(trial,"treetops",62);
     trial.bitmap.Dispose();
    }
    string[] types={"Parasaurolophus","Corythosaurus","Lambeosaurus","Amargasaurus","Bajadasaurus","Diplodocus"};
    for(int j=0;j<types.Length;j++){
     var actor=s.Spawn(2,false);
     actor.f=db.First(z=>z.name.StartsWith(types[j]+" "));actor.age=78;actor.dir=1;actor.x=70+155*j;
    }
    s.Frame().Save("profiles.png");
    s.day=.91;foreach(var a in s.animals){a.Act("sleep",s.time+10);a.crouch=1;}
    s.Frame().Save("sleep.png");s.day=.32;foreach(var a in s.animals)a.crouch=0;
    string[] deadNames={"Tyrannosaurus rex","Triceratops horridus","Brachiosaurus altithorax","Stegosaurus stenops","Parasaurolophus walkeri","Velociraptor mongoliensis"};
    for(int j=0;j<6;j++){
     var body=s.animals[j];body.f=db.First(z=>z.name==deadNames[j]);body.age=75;body.Act("dead",s.time+9);
    }
    s.Frame().Save("bones.png");
    var shapes=new System.Collections.Generic.List<int[]>();
    for(int j=0;j<deadNames.Length;j++){
     var body=s.animals[j];
     FallenBody tile;
     Require(s.fallenBodies.TryGetValue(body,out tile)&&tile.species==body.f);
     Require(tile.bones.Any(c=>c==0xfff6d5)&&tile.bones.Count(c=>c!=0)>tile.width);
     Require(!shapes.Any(other=>other.SequenceEqual(tile.bones)));
     shapes.Add(tile.bones);
    }
    log.WriteLine("PASS six species-specific skeleton silhouettes");
    var roll=new World(960,148,381);
    roll.Frame();
    roll.p=(int[])roll.bg.Clone();roll.Glitter(.48,113,130,1,false);
    var reflection=roll.p;roll.p=(int[])roll.bg.Clone();roll.time+=1;roll.Glitter(.48,113,130,1,false);
    Require(!reflection.SequenceEqual(roll.p));roll.time-=1;
    log.WriteLine("PASS moving water highlights");
    roll.odds[0]=roll.odds[1]=0;roll.weatherAt=0;roll.Step(.1);Require(roll.fire==0&&roll.storm==0);
    roll.odds[1]=100;roll.weatherAt=0;roll.Step(.1);Require(roll.storm>0&&roll.fire==0);
    roll.storm=0;roll.odds[0]=100;roll.odds[1]=0;
    for(int panel=0;panel<4;panel++){
     if(panel==1){var forest=db.First(z=>z.name=="Tarbosaurus bataar");roll.Scene(forest,(forest.old+forest.young)/2);}
     if(panel==2)roll.NorthernLights();
     if(panel==3)roll.Estuary(0);
     roll.weatherAt=0;roll.Step(.1);Require(!roll.CanBurn&&roll.fire==0&&roll.storm==0);
    }
    var lake=new World(960,148,381);
    lake.Resize(210,650);lake.fire=18;lake.fx=90;lake.Burn();Require(lake.Char(0,90)>0);
    lake.Resize(960,148);Require(lake.fire==0&&lake.Char(0,410)==0);
    lake.fire=12;lake.animals[0].burningUntil=14;lake.regrow[lake.Ash(0,30)]=68;
    var restored=Decode(lake.Encode());
    Require(restored.fire==0&&restored.SmokeLevel()==0&&restored.Char(0,30)==0&&restored.animals[0].burningUntil==0);
    restored.bitmap.Dispose();lake.bitmap.Dispose();
    log.WriteLine("PASS no fires at lakes, polar shore or estuary, including resize and old saves");
    DrySite(roll);roll.weatherAt=0;roll.Step(.1);Require(roll.fire>0&&roll.storm==0);
    log.WriteLine("PASS fire and storm disabled, storm only, fire only");
    DrySite(s);s.animals.Clear();
    for(int u=0;u<s.w;u++){
     s.regrow[s.Ash(0,u)]=s.time+55;
     s.regrow[s.Patch(0,u)]=s.time+40;
    }
    s.Frame().Save("charred.png");
    s=new World(960,148,381);s.Instant();
    s.storm=18;s.time=0;
    int seed,x;
    while(s.Bolt(out seed,out x)<.89&&s.time<8)s.time+=.01;
    s.Frame().Save("storm.png");s.storm=0;s.day=.98;s.Frame().Save("lunar.png");
    s.Begin(3);s.elapsed=1;s.Frame().Save("rim.png");s.elapsed=18;s.Frame().Save("blast.png");
    s.Resize(2631,148);s.elapsed=22;s.Frame().Save("wide-blast.png");
    s.Resize(210,1500);s.Frame().Save("tall-blast.png");s.Resize(960,148);
    s.Begin(4);s.Frame().Save("sunrise.png");s.Begin(4);s.Begin(4);s.Frame().Save("moon.png");
    s=new World(960,148,210);DrySite(s);s.Instant();s.weatherAt=s.arrival=500;
    s.fire=FireLife;s.fx=s.TreeX(0,1);s.fireLane=0;
    Require(s.SmokeLevel()==0);s.Frame().Save("fire-clear.png");
    var victim=s.animals[0];var survivor=s.animals[1];
    victim.x=s.fx;victim.age=14;victim.Act("sleep",99);victim.crouch=1;
    survivor.x=s.fx+33;survivor.dir=survivor.facing=1;
    var runner=s.animals[2];runner.lane=1;runner.age=70;runner.x=s.fx+4;
    runner.facing=runner.dir=1;runner.Act("walk",9);
    bool caught=false;
    for(int i=0;i<840;i++){
     s.Step(1.0/30);
     if(!caught&&runner.burningUntil>s.time&&runner.x>s.fx+23){
      caught=true;s.Frame().Save("catch-fire.png");
      var copy=Decode(s.Encode());
      Require(copy.animals.First(a=>a.id==runner.id).burningUntil==runner.burningUntil);
      copy.bitmap.Dispose();
     }
     if(i==90){
      log.WriteLine("fire: "+victim.mode+" hp="+victim.hp+" survivor "+survivor.mode+" distance="+(survivor.x-s.fx));
      Require(victim.mode=="dead"&&survivor.hp>0&&survivor.x-s.fx>45);
      var loaded=Decode(s.Encode());Require(loaded.Encode().SequenceEqual(s.Encode()));
      loaded.Frame();
      var second=Decode(s.Encode());
      for(int step=0;step<120;step++){
       loaded.Step(1.0/30);second.Step(1.0/30);
       if(step%3==0)loaded.Frame();
      }
      Require(loaded.Encode().SequenceEqual(second.Encode()));
      loaded.bitmap.Dispose();second.bitmap.Dispose();
      log.WriteLine("PASS fire simulation independent of rendering");
     }
     if(i==391){
      Require(s.SmokeLevel()>.99);
      var nightFire=Decode(s.Encode());nightFire.day=.93;nightFire.Frame().Save("fire-night.png");nightFire.bitmap.Dispose();
     }
     if(i==32||i==151||i==265||i==391||i==818)s.Frame().Save("burn"+i+".png");
    }
    Require(caught&&runner.burningUntil<s.time);
    log.WriteLine("PASS ignition, escape, reload, extinction");
    Require(s.fire==0&&s.Char(0,(int)s.fx)>.5);
    var r=Decode(s.Encode());Require(r.Char(0,(int)r.fx)>.5);
    Require(s.SmokeLevel()>.25&&s.SmokeLevel()<.62&&s.SmokeLevel()==r.SmokeLevel());
    for(int k=0;k<300;k++)s.Step(1.0/30);
    Require(s.SmokeLevel()==0);s.Frame().Save("fire-cleared.png");
    log.WriteLine("PASS smoke onset, peak, saved haze and clearing");
    r.Resize(210,650);r.westBoost=r.eastBoost=0;r.Frame().Save("ash-side.png");
    for(int i=0;i<235;i++){
     r.time+=.1;r.fire=FireLife-i*.1;r.Burn();
     if(i==124)r.Frame().Save("fire-side.png");
    }
    for(int band=0;band<r.bands;band++)for(int col=0;col<r.w;col++)Require(r.Char(band,col)>.5);
    log.WriteLine("PASS every terrain band burns");r.storm=11;r.fire=0;r.Frame().Save("rain-side.png");
    r.calm=true;r.ApplyOptions();Require(r.fire==0&&r.storm==0);
    log.WriteLine("PASS escape, fatal exposure, ash persistence, restore, vertical, calm");
    for(int mode=0;mode<4;mode++){
     s=new World(960,148,213);
     s.Instant();s.weatherAt=500;
     if(mode==0)s.storm=18;
     if(mode==1){DrySite(s);s.weatherAt=500;s.fire=FireLife;s.fx=s.TreeX(0,1);s.animals[0].x=s.fx;s.animals[0].Act("sleep",40);}
     if(mode==2){s.Begin(3);s.elapsed=5;}
     if(mode==3){
      var a=s.animals[1];a.f=adult.f;a.lane=2;a.age=71;a.dir=a.facing=1;
      a.x=s.TreeX(0,1)-s.Reach(a)-12;
      foreach(var other in s.animals)if(other!=a&&Math.Abs(other.x-a.x)<130)other.x+=260;
      s.SeekCrown(a);
     }
     using(var file=File.Create(new[]{"storm","bushfire","crater","browse"}[mode]+".rgb")){
      byte[] rgb=new byte[s.w*s.h*3];
      for(int frame=0;frame<(mode==1?144:96);frame++){
       for(int k=0;k<(mode==1?8:mode==2?5:3);k++)s.Step(1.0/30);
       s.Frame();
       for(int j=0;j<s.p.Length;j++){
        int c=s.p[j];rgb[3*j]=(byte)(c>>16);rgb[3*j+1]=(byte)(c>>8);rgb[3*j+2]=(byte)c;
       }
       file.Write(rgb,0,rgb.Length);
      }
     }
    }
    log.WriteLine("PASS previews");
   }catch(Exception ex){log.WriteLine(ex);Environment.ExitCode=1;}
  }
 }
}
