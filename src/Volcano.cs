using System;
partial class World {
 public static void Preview(){
  var s=new World(960,148,412);
  var clock=new System.Diagnostics.Stopwatch();
  int frames=0;
  for(int m=0;m<4;m++){
   if(m==1)s.Begin(3);
   if(m==2)s.Begin(4);
   if(m==3)s.Begin(1);
   using(var file=System.IO.File.Create(new[]{"sky.rgb","volcano.rgb","ford.rgb","shoal.rgb"}[m])){
    byte[] rgb=new byte[s.w*s.h*3];
    for(int i=0;i<720;i++){
     if(m>=2&&i>125)break;
     s.Step(.1);
     if(m==1&&(i==107||i==329||i==575||i==705))s.Frame().Save("phase"+i+".png");
     bool capture=m>=2?i>=26:m==0?i<200&&i%2==0:i>=95&&i<295&&i%2==1;
     if(!capture)continue;
     clock.Start();s.Frame();clock.Stop();frames++;
     for(int j=0;j<s.pixels.Length;j++){
      int c=s.pixels[j];rgb[j*3]=(byte)(c>>16);rgb[j*3+1]=(byte)(c>>8);rgb[j*3+2]=(byte)c;
     }
     file.Write(rgb,0,rgb.Length);
    }
   }
  }
  System.IO.File.WriteAllText("timing.txt",(clock.Elapsed.TotalMilliseconds/frames).ToString());
 }
 double[] plume;
 int[] hotPalette={0x391e29,0x672127,0xaa2819,0xea3712,0xff5c0c,0xff9416,0xffce3b,0xffef88,0xfffed8};
 static double Rand(int seed){return .5+.5*windField[(seed*613+479)&65535];}
 double Surge(double t){
  double burst=.5+.5*Math.Sin(1.93*t+.74*Math.Sin(3.17*t));
  return Clamp((t-7)/6)*Clamp((52-t)/13)*(.53+.47*burst);
 }
 void Halo(int x,int y,int rx,int ry,int color,double strength){
  for(int j=Math.Max(-y,-ry);j<=ry&&j+y<h;j++){
   double v=1-j*j/(double)(ry*ry);
   for(int i=Math.Max(-x,-rx);i<=rx&&i+x<w;i++){
    double f=v-i*i/(double)(rx*rx);
    if(f>0)Tint(x+i,y+j,color,f*f*strength);
   }
  }
 }
 // Hot gas expands into an anvil. Newly born lobes rise quickly, then
 // cool and spread downwind. A shared density field keeps the plume continuous.
 void Smoke(double t,double burst){
  int rows=summit+20,cols=Math.Min(w,Math.Max(480,summit*11));
  int left=(w-cols)/2;
  if(plume==null||plume.Length!=rows*cols)plume=new double[rows*cols];
  Array.Clear(plume,0,plume.Length);
  int newest=(int)Math.Floor(t*7);
  for(int j=newest-80;j<=newest;j++){
   double born=j/7.0,age=t-born;
   double emission=Clamp((born-3)/6)*Clamp((62-born)/17);
   if(emission==0)continue;
   double scale=emission*(.46+.54*Clamp((born-7)/7));
   double rise=1-Math.Exp(-age*.73);
   double x=cols*.5+age*age*1.07+age*5.6+Math.Sin(born*1.32)*5+9*rise*Math.Cos(born*.86);
   double y=rows-1-summit*rise*(.86+.25*Rand(j)+.12*Math.Sin(born*1.74));
   double radius=Math.Max(1,Math.Min(2.5,summit/64.0))*(7+16*rise+age*.5)*(.8+Rand(j*9)*.43)*scale;
   double opacity=Clamp((11-age)/4)*(.67+.21*Math.Cos(born*2.9));
   Puff(cols,rows,plume,x,y,radius*1.19,radius*.78,opacity*.32);
   for(int l=0;l<4;l++){
    double angle=Rand(j*16+l)*6.28+age*(l%2==0?.48:-.49);
    double xx=x+Math.Cos(angle)*radius*.9,yy=y+Math.Sin(angle)*radius*.53;
    Puff(cols,rows,plume,xx,yy,radius*.69,radius*.63,opacity*.56);
   }
  }
  int[] colors={0x211e31,0x332a3c,0x483747,0x5e4852,0x7e6060,0xad8071,0xdeac89};
  for(int j=0;j<=summit;j++)for(int i=0;i<cols;i++){
   int k=(j+19)*cols+i;
   double v=plume[k];if(v<.022)continue;
   double x=i-cols*.5,y=summit-j;
   double a=x-t*9,b=y-t*11;
   double curl=Noise(a*.074,b*.072)*.39+Noise(a*.17+t*.44,b*.19)*.19+Noise(a*.44,b*.38)*.08;
   double d=v+curl*Math.Min(1,v*3);
   if(d<.18)continue;
   double grad=(v-plume[k-3*cols])*.24+(v-plume[k-9*cols])*.085;
   double g=Clamp(.49+grad+curl*.61-.08*Math.Min(v,3));
   int col=colors[(int)(g*6.999)];
   double fire=Clamp(1-y/(summit*.88)-Math.Abs(x)*.017+curl*.47);
   col=Mix(col,0xff511b,fire*burst);
   Tint(i+left,j,col,Clamp((d-.18)*2.6)*.98*Clamp(1.4-x/(cols*.35)));
  }
 }
 // Streams follow fixed gullies. Their fronts advance independently while
 // incandescent patches travel along the channel beneath the cooling crust.
 void River(int id,double startX,double endX,double startY,double distance,double width,double born,double life,double t){
  double age=t-born;if(age<=0)return;
  double front=Clamp(Math.Pow(age/life,.73));
  double cool=Clamp((t-41-id%6)/31);
  double unit=mountainW;
  double slope=mountainH;
  int steps=(int)(2*(Math.Abs(endX-startX)*unit+distance*slope))+1;
  double phase=Rand(id)*91;
  double lip=id<=6?(Lip(startX*unit/VentRadius,true)-summit)/slope:0;
  if(id>6){
   // A secondary channel appears only once a hot stream reaches the fork.
   int y0=summit+(int)Math.Round(startY*slope);
   int x0=(int)Math.Round(w*.5+unit*startX);
   bool joined=false;
   for(int d=0;d<=unit*.033&&!joined;d++)for(int side=-1;side<=1;side+=2){
    int candidate=x0+side*d;
    if(candidate<0||candidate>=w||melt[y0*w+candidate]<2)continue;
    startX=(candidate-w*.5)/unit;joined=true;break;
   }
   if(!joined)return;
  }
  int prevX=-1,prevY=-1;
  for(int n=0;n<=steps*front;n++){
   double f=n/(double)steps;
   double bend=Math.Sin(Math.PI*f);
   double x=startX+(endX-startX)*(.67*f+.33*f*f)+
    bend*(.012*Noise(phase,f*5)+.005*Noise(phase+13,f*15))+.0035*f*Math.Sin(f*32+phase);
   double y=startY+distance*f+.016*bend*Noise(f*8,phase+1);
   y+=lip*(1-f);
   int px=(int)Math.Round(w*.5+unit*x),py=summit+(int)Math.Round(y*slope);
   if(px==prevX&&py==prevY)continue;
   prevX=px;prevY=py;
   double r=width*1.19*(1-.52*f+.21*Noise(phase,f*7))*Math.Min(1.35,Math.Max(.86,unit/940));
   double head=Clamp((f-front+.075)/.075);
   double flux=Noise(phase+74,f*8-t*1.25)+.42*Noise(f*21-t*2.45,phase+3);
   double residual=.5+.5*Noise(phase+21,f*14);
   double heat=Clamp((80-t)/12)*Clamp(.76+.27*flux-.15*f+.16*head-cool*(.53+.54*residual)+.09*Math.Sin(t*1.27+phase-f*8));
   if(n%3==0)Halo(px,py,5+(int)r,4+(int)r,0xff4710,.24*heat);
   // A fan of overlapping toes piles up where the flow slows down.
   double toe=Smooth(Clamp((f-.79)/.21));
   double fan=toe*(1.3+.33*Noise(phase,f*40));
   int rad=(int)(r*(1+fan)+1.35);
   for(int j=-rad;j<=rad;j++)for(int i=-rad;i<=rad;i++){
    double edge=Math.Sqrt(i*i/((1+fan)*(1+fan))+j*j/(1+.45*fan));
    if(edge>r+1.08)continue;
    double crust=Noise(px*.41+i*.41,py*.49+j*.49);
    double energy=Clamp((80-t)/12)*Clamp(heat-.55*edge/(r+.24)+.12*crust);
    int ax=px+i,ay=py+j;
    if(ax<0||ax>=w||ay<0||ay>=h)continue;
    int key=ax+w*ay;
    byte val=(byte)(edge>r+.23?1:2+(int)(energy*8.99));
    if(val>melt[key])melt[key]=val;
   }

  }
 }
 byte[] melt;
 void Lava(double t){
  if(melt==null||melt.Length!=w*h)melt=new byte[w*h];
  else Array.Clear(melt,0,melt.Length);
  River(1,-.03,-.187,0,.236,1.9,10,13,t);
  River(2,-.021,-.108,0,.283,2.85,8,19,t);
  River(3,-.009,-.034,0,.284,2.2,12,13,t);
  River(4,.003,.016,0,.304,3.2,8.4,19,t);
  River(5,.018,.128,0,.269,2.6,11,15,t);
  River(6,.029,.184,0,.24,1.55,14,14,t);
  River(8,-.044,-.132,.094,.138,1.4,15,10,t);
  River(9,.043,.085,.089,.178,1.6,18,13,t);
  River(10,-.019,-.064,.127,.136,1.1,22,8,t);
  River(11,.078,.157,.098,.151,1.25,21,11,t);
  River(12,.009,.036,.18,.125,1.2,25,14,t);
  River(13,-.096,-.158,.122,.118,.95,23,11,t);
  int end=Math.Min(h,summit+(int)(mountainH*.35));
  for(int k=Math.Max(0,summit-18)*w;k<end*w;k++){
   int v=melt[k];
   if(v!=0){
    double opacity=v==1?.35:.98;
    int x=k%w,y=k/w;
    double grain=Noise(x*.31,y*.52)+.54*Noise(x*.8,y*.97);
    double solid=Smooth(Clamp((t-43+grain*6-(v-2)*3)/22));
    int lava=hotPalette[Math.Max(0,v-2)];
    if(solid>0){
     bool crest=y>0&&melt[k-w]<2||x>0&&melt[k-1]<2;
     bool foot=y+1<h&&melt[k+w]<2||x+1<w&&melt[k+1]<2;
     int rock=foot?0x241f30:crest?0x867372:grain<-.34?0x312b39:grain>.45?0x746065:0x514653;
     if(crest&&y>0&&melt[k-w]==0&&y>summit+6)
      p[k-w]=Mix(p[k-w],0x796365,solid*Clamp(grain+.35));
     if(foot&&y+1<h&&melt[k+w]==0)p[k+w]=Mix(p[k+w],0x1e1b29,solid*.56);
     lava=Mix(lava,Mix(rock,p[k],.36),solid);
    }
    p[k]=Mix(p[k],lava,opacity);
   }
  }
 }
 // Accumulate molten streaks before shading. The central jet stays dense
 // while the edges shear into droplets whose velocity is fixed at launch.
 double[] spray;
 void Jets(double t,double pulse){
  if(t<7||t>54)return;
  int cx=w/2,cy=summit;
  int half=Math.Min(cx,(int)(VentRadius*3.6)+20),cols=2*half,rows=cy+7;
  if(spray==null||spray.Length!=cols*rows)spray=new double[cols*rows];
  else Array.Clear(spray,0,spray.Length);
  double gravity=cy*2.86;
  double reach=Math.Min(VentRadius*1.95,cy*1.12);
  for(int lane=-11;lane<=11;lane++){
   double spread=lane/11.0;
   double delay=Rand(lane*79)*.12;
   double ox=VentRadius*(.36*spread+.13*Math.Sin(lane*13));
   for(int k=0;k<126;k++){
    double age=k*.009,born=t-age-delay;
    double power=Surge(born);
    double nozzle=.76+.12*Math.Sin(born*5.1+lane*8)+.19*Noise(lane*21,born*5.2);
    double high=cy*Math.Min(.936,(1.03-.56*Math.Abs(spread))*nozzle*power);
    if(high<1)continue;
    double vx=reach*(1.13*spread+.32*Noise(lane*13,born*4.5));
    double vy=2*Math.Sqrt(gravity*high);
    double q=age*gravity/vy;
    if(q>1)continue;
    int x=half+(int)Math.Round(ox+vx*age);
    int y=cy-(int)Math.Round(age*(vy-gravity*age));
    double lump=Noise(lane*5.3,born*15)+.54*Noise(lane*11.2,born*38);
    double radius=(.107-.033*Math.Abs(spread))*VentRadius*power*(1-q*1.86)+1.68*lump;
    if(radius<.43||x<0||x>=cols||y<0||y>=rows)continue;
    double size=radius+.8;
    int r=(int)size;
    for(int j=Math.Max(-r,-y);j<=r&&y+j<rows;j++)
    for(int i=Math.Max(-r,-x);i<=r&&x+i<cols;i++){
     double mass=1-(i*i+j*j)/(size*size);
     if(mass>0)spray[(y+j)*cols+x+i]+=mass*(.64+.33*lump);
    }
   }
  }
  Halo(cx,cy-(int)(cy*.36*pulse),(int)VentRadius+23,(int)(cy*.68),0xff5612,.6*pulse);
  for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
   double v=spray[j*cols+i];if(v<=0)continue;
   double noise=Noise(i*.23,j*.19+t*8)*.21+Noise(i*.51,j*.53+t*13)*.13;
   double hot=Clamp(.24+.53*v/(v+1.7)+.26*j/cy+noise);
   if(v<.11)continue;
   int x=cx+i-half;
   if(v<.93&&hot>.48&&((i+3*j)&3)==0)Halo(x,j,4,4,0xff590d,.22);
   Tint(x,j,hotPalette[1+(int)(hot*7.99)],Clamp(v*2.2));
  }
 }
 void Fountain(double t,double pulse){
  int cx=w/2,cy=summit;
  double heat=Clamp((t-4)/5)*Clamp((65-t)/17);
  Halo(cx,cy,(int)VentRadius+46,31,0xff4811,.52*heat);
  Halo(cx,cy-6,(int)VentRadius+7,22,0xff9c18,.55*pulse);
  Jets(t,pulse);
  if(t<7||t>55)return;
  double gravity=cy*1.94;
  for(int i=0;i<390;i++){
   double period=1.64+Rand(i)*1.52;
   double clock=t+Rand(i+71)*period,age=clock%period;
   double birth=t-age,power=Surge(birth);
   if(power<.08)continue;
   int key=(int)(clock/period)*901+i*17;
   double sign=Rand(key+18)<.5?-1:1;
   double spread=Rand(key+48);
   double speed=sign*(.06+spread*.96)*Math.Min(mountainW*.17,mountainH*1.17)*(.52+power*.48);
   double high=cy*(.16+.84*Rand(key+89))*(1-.43*spread)*power;
   double vy=2*Math.Sqrt(gravity*high);
   double origin=(Rand(key+32)-.5)*VentRadius*1.11;
   double dx=origin+speed*age,dy=(gravity*age-vy)*age;
   double ground=Math.Max(0,Math.Abs(dx)-VentRadius*.79)*mountainH*1.28/mountainW+4;
   if(dy>ground+13)continue;
   bool big=i%10==0;
   int len=big?14:i%3==0?7:2;
   if(dy>ground){
    if(big&&ground<mountainH*.26){
     double flash=1-(dy-ground)/13;
     Halo(cx+(int)dx,cy+(int)ground,9,5,0xff7c12,flash*.77);
     Disc(cx+(int)dx,cy+(int)ground,2,1,0xffbd32,flash);
    }
    continue;
   }
   for(int j=len;j>=0;j--){
    double u=age-j*.006;if(u<0)continue;
    int x=(int)(cx+origin+speed*u),y=(int)(cy+(gravity*u-vy)*u);
    double hot=Clamp(1.03-age*.27-j*.043);
    if(j==0&&big){
     Halo(x,y,7,6,0xff530a,.54);
     Disc(x,y,i%30==0?2:1,1,0xff5a0c,1);
    }
    Tint(x,y,hotPalette[(int)(hot*8.99)],1-j/(double)(len+1));
   }
  }
 }
 void Afterglow(){
  if(elapsed<42||melt==null||melt.Length!=w*h)return;
  double strength=Clamp((elapsed-42)/10)*Clamp((84-elapsed)/16);
  int last=Math.Min(h,summit+(int)(mountainH*.35));
  for(int i=Math.Max(0,summit-18)*w;i<last*w;i++){
   int heat=melt[i];
   if(heat<4)continue;
   double cinder=Clamp(.46+.64*Noise((i%w)*.18,(i/w)*.27+elapsed*.12));
   double power=Clamp((heat-3)/3.0)*strength*cinder;
   p[i]=Mix(p[i],heat>=6?0xff6019:0xf33914,power);
  }
 }
 // Shake the completed frame, never the cached terrain or simulation coordinates.
 void Tremor(){
  double t=elapsed;
  if(t<3||t>=56)return;
  double shock=Math.Exp(-1.65*(t-3))+(t>=7?1.32*Math.Exp(-1.22*(t-7)):0);
  double power=shock+Surge(t)*(.48+.55*Math.Abs(Noise(t*1.9,51)))+.21*Clamp((56-t)/6);
  // Broad motion follows the vent. A small faster tremor rides on top.
  double amplitude=Math.Min(1.65,1.23*power);
  double fine=.44*Clamp(power*1.7);
  int dx=(int)Math.Round(amplitude*Noise(71,t*6.3)+fine*Noise(t*22,12));
  int dy=(int)Math.Round(amplitude*.73*Noise(t*7.7,83)+fine*Noise(45,t*26));
  dx=Math.Max(-2,Math.Min(2,dx));dy=Math.Max(-1,Math.Min(1,dy));
  if(dx==0&&dy==0)return;
  // Copy in displacement order to avoid overwriting source rows.
  for(int i=0;i<h;i++){
   int y=dy>0?h-1-i:i,src=Math.Max(0,Math.Min(h-1,y-dy))*w,dst=y*w;
   Array.Copy(p,src+Math.Max(0,-dx),p,dst+Math.Max(0,dx),w-Math.Abs(dx));
   for(int j=0;j<Math.Abs(dx);j++){
    int edge=dx>0?dx:w-1+dx;
    p[dst+(dx>0?j:w-1-j)]=p[dst+edge];
   }
  }
 }
 static void CheckLava(System.IO.StreamWriter log){
  foreach(int width in new[]{960,210}){
   var s=new World(width,width==210?650:148,412);
   s.Begin(3);s.Instant();s.elapsed=41;s.Frame();
   var channels=(byte[])s.melt.Clone();
   s.elapsed=82;s.Frame();
   int count=0;
   for(int i=0;i<channels.Length;i++){
    Require((channels[i]>0)==(s.melt[i]>0)&&s.melt[i]<=2);
    if(s.melt[i]>0)count++;
   }
   Require(count>100);
   int shifts=0;
   for(int n=0;n<52;n++){
    s.elapsed=7+n*.05;
    for(int k=0;k<s.p.Length;k++)s.p[k]=k+1;
    s.Tremor();
    int center=s.p.Length/2+width/2;
    if(s.p[center]!=center+1)shifts++;
    Require(s.p[0]!=0&&s.p[s.p.Length-1]!=0&&s.p[center+width+1]-s.p[center]==width+1);
   }
   log.WriteLine("Tremor samples "+shifts);
   Require(shifts>10);
   s.elapsed=82;int before=s.p[width*5+5];s.Tremor();Require(before==s.p[width*5+5]);
   log.WriteLine("PASS "+width+" cooled flow pixels "+count+", tremor displacements "+shifts);
   s.bitmap.Dispose();
  }
 }
 void Erupt(){
  double t=elapsed;
  if(t<3){Crater(t,false);Crater(t,true);return;}
  double burst=Surge(t),dimming=Clamp((t-5)/10)*Clamp((72-t)/19);
  double glow=Clamp((t-7)/7)*Clamp((63-t)/21);
  int cx=w/2,cy=summit;
  int height=mountainH;
  for(int y=0;y<h;y++){
   double depth=Clamp((y-cy)/(double)height);
   int shade=Mix(0x42283f,0x1b1c36,depth);
   double alpha=dimming*(.6-.32*depth);
   for(int i=y*w;i<(y+1)*w;i++)p[i]=Mix(p[i],shade,alpha);
  }
  Halo(cx,cy,(int)(mountainW*.22),cy*2,0xff6031,.4*glow);
  Crater(t,false);
  Smoke(t,burst);
  Fountain(t,burst);
  Crater(t,true);
  Lava(t);
  if(bands==1&&glow>0){
   for(int y=(int)(height*.772);y<height*.863;y++){
    double drift=Noise(y*1.37,t*1.8)*mountainW*.039;
    int span=(int)(mountainW*.125);
    for(int x=-span;x<span;x++){
     double v=Clamp(1-Math.Abs(x+drift)/(mountainW*.124));
     double glint=Noise(x*.058+t*.68,y*.91)+Noise(y*2.37,t*1.6)*.41;
     double heat=Clamp(.44+glint*.53);
     if(cx+x>=0&&cx+x<w&&LakeRow(y)&&WaterSample(cx+x,y))
      Tint(cx+x,y,hotPalette[(int)(heat*8.99)],glow*v*v*(.55+heat*.36));
    }
   }
  }
  for(int j=0;j<w*h/550;j++){
   double prog=(t*(.056+Rand(j)*.13)+Rand(j+90))%1;
   int x=(int)((j*219+t*18+Math.Sin(prog*7+j)*7)%w);
   int y=(int)(prog*h);
   Tint(x,y,j%8==0?0xffae40:0x302739,dimming*.88);
  }
 }
}
