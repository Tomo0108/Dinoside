using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
partial class World {
 int fordLight,fordVisits,riverLine;
 int[] ripples;
 void BeginFord(){
  string[] herds={"Parasaurolophus walkeri","Centrosaurus apertus","Edmontosaurus annectens","Corythosaurus casuarius","Triceratops horridus"};
  var lead=db.First(z=>z.name==herds[fordVisits%herds.Length]);
  fordLight=fordVisits++%3;
  Scene(lead,(lead.old+lead.young)*.5);
  day=fordLight==0?.29:fordLight==1?.5:.88;
  ArrangeHerd();
 }
 void ArrangeHerd(){
  animals.Clear();
  int lanes=bands==1?2:4;
  for(int lane=0;lane<lanes;lane++){
   int n=Math.Max(4,(int)Math.Round((w+200)/(lane==0?123.0:144.0)));
   double step=(w+200.0)/n;
   for(int i=0;i<n;i++){
    var a=Spawn(bands==1?lane*2:lane*3+1,false);
    a.f=site;a.phase=R()*6.28;a.stride=R()*6;
    a.age=i%3==1?11+R()*8:62+R()*18;
    a.motion=0;a.legSpeed=0;
    a.x=-100+(i+.17+lane*.23)*step;
    a.dir=fordVisits%2==1?1:-1;
    a.until=time+5+R()*12;
   }
  }
 }
 void PaintFord(){
  var image=ImageAsset("ford");
  int sh=image.Height/3;
  int height=bands==1?h:(int)(h*.58);
  int width=bands==1?image.Width-4:Math.Min(image.Width-4,(int)(sh*w/(double)height));
  int centre=(int)(image.Width*(fordLight==2?.813:fordLight==0?.204:.5));
  int src=bands==1?2:Math.Max(1,Math.Min(image.Width-width-2,centre-width/2));
  riverLine=(int)(height*.666);
  if(bands>1){
   fordOffset=(int)Math.Round((centre-src)*w/(double)width)-w/2;
   artU=new double[w];wing=new bool[w];
   for(int x=0;x<w;x++)artU[x]=(src+(x+.5)*width/w)/image.Width;
  }
  using(var g=Graphics.FromImage(bitmap)){
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.PixelOffsetMode=PixelOffsetMode.Half;
   int sy=fordLight*sh+2;
   if(bands==1&&fordLight!=1){
    // Map a contiguous sky panel around the original disc at the vertical scale.
    // Leave the water reflection centred below the disc, even on ultrawide monitors.
    int x0=(int)Math.Round((centre-src)*w/(double)width);
    int half=(int)(image.Width*(fordLight==0?.050:.038));
    int target=Math.Max(1,Math.Min(Math.Min(x0,w-x0)-1,(int)Math.Round(half*h/(double)(sh-5)*(fordLight==0?.91:1))));
    int[] from={src,centre-half,centre+half,src+width},to={0,x0-target,x0+target,w};
    for(int k=0;k<3;k++)
     g.DrawImage(image,new Rectangle(to[k],0,to[k+1]-to[k],h),from[k],sy,from[k+1]-from[k],sh-5,GraphicsUnit.Pixel);
   }else if(bands==1)g.DrawImage(image,new Rectangle(0,0,w,h),src,sy,width,sh-5,GraphicsUnit.Pixel);
   else{
    int water=(int)(sh*.666);
    g.DrawImage(image,new Rectangle(0,0,w,riverLine),src,sy,width,water,GraphicsUnit.Pixel);
    g.DrawImage(image,new Rectangle(0,riverLine,w,h-riverLine),src,sy+water,width,sh-water-6,GraphicsUnit.Pixel);
   }
  }
  ripples=new int[h];
 }
 void AdvanceFord(double dt){
  foreach(var a in animals){
   int lane=a.lane/3;
   double baseSpeed=bands==1?(a.lane==0?10:15):9+lane*1.5;
   if(time>=a.until){
    if(a.mode=="walk"){
     a.Act(a.age<30?"play":R()<.6?"drink":"look",time+(a.age<30?1.8:2.9));
    }else a.Act("walk",time+9+R()*11);
   }
   double desired=a.mode=="drink"||a.mode=="look"?0:a.mode=="play"?baseSpeed*1.18:
    baseSpeed*.56*(.65+.35*Amble(a))*(.22+.78*Smooth(Clamp((a.until-time)/1.3)));
   foreach(var b in animals){
    if(a==b||a.lane!=b.lane)continue;
    double delta=(b.x-a.x)*a.dir;
    if(delta<0)delta+=w+200;
    desired=Math.Min(desired,Math.Max(0,(delta-(Span(a)+Span(b))*.5)*1.45));
   }
   a.velocity=Approach(a.velocity,desired,dt*(a.mode=="play"?25:11));
   a.legSpeed=Approach(a.legSpeed,Clamp(a.velocity/22),dt*1.7);
   a.motion=Approach(a.motion,a.velocity>.001?1:0,dt*7);a.graze=Approach(a.graze,a.mode=="drink"?1:0,dt*1.7);
   a.x+=a.dir*a.velocity*dt;
   if(a.x>w+100)a.x-=w+200;
   if(a.x< -100)a.x+=w+200;
   AdvanceStride(a,a.velocity*dt);
  }
 }
 int FordFloor(int lane){
  if(bands==1)return riverLine+(lane==0?8:21);
  return riverLine+(int)((h-riverLine)*(.1+.226*(lane/3)));
 }
 void River(){
  Clouds();ShoreLight();
  for(int y=riverLine;y<h;y++){
   double depth=(y-riverLine)/(double)(h-riverLine);
   double wave=Noise(y*.18,time*.86)*3.2+Math.Sin(y*.53+time*1.8)*1.25;
   int shift=ripples[y]=(int)(wave*(.39+depth));
   int k=w*y;
   int start=Math.Max(0,-shift);
   Array.Copy(bg,k+start+shift,p,k+start,w-Math.Abs(shift));
  }
  if(fordLight!=1)BreakUpDisc();
  Glitter(ShoreSunX/(double)w,riverLine,h,reflectionPower*(fordLight==0?.74:fordLight==1?.46:.32),true,fordLight==2);
  int light=fordLight==0?0xffe499:fordLight==1?0xc3fff4:0xbbdefc;
  for(int i=0;i<w*(h-riverLine)/260;i++){
   int y=riverLine+i*73%(h-riverLine),x=(i*137+(int)(elapsed*6))%w;
   double amp=Smooth(Clamp(Math.Sin(i*22+time*2.6)));
   if(amp>.12)for(int j=0;j<2+i%9;j++)Tint(x+j,y,light,.45*amp);
  }
  if(fordLight==2)for(int i=0;i<w/8;i++){
   int x=i*133%w,y=i*29%Math.Max(1,riverLine/2);
   if((bg[w*y+x]>>16)<74&&OpenSky(x,y)&&billows[w*(y+12)+x]<.3)Tint(x,y,0xfffeee,.45+.43*Math.Sin(i+time));
  }
  for(int j=-19;j<5;j++){
   double alpha=.24*Clamp(1-Math.Abs(j+6)/14.0);
   for(int x=0;x<w;x++)Tint(x,riverLine+j,fordLight==0?0xffc490:fordLight==1?0xbdfff5:0x80bbff,alpha);
  }
  for(int i=0;i<p.Length;i++)p[i]=DistanceColor(p[i]);
  SeasonTerrain();Fliers();
  foreach(var a in animals.OrderBy(z=>z.lane)){
   if(a.x< -80||a.x>w+80)continue;
   int water=FordFloor(a.lane);
   Draw(a,water+2);
   if(a.motion<.08&&a.mode!="drink")continue;
   if(a.mode=="drink"){
    double phase=(time*1.5+a.phase)%1;
    int mouth=(int)(a.x+a.dir*Span(a)*.47);
    for(int z=-1;z<=1;z+=2)Tint(mouth+z*(int)(phase*10),water+1,light,.76*(1-phase));
   }
   StepSpray(a,water,light);
  }
  for(int n=0;n<w/16+6;n++){
   int x=(int)((w+23+n*137+elapsed*4)%(w+28))-14;
   int y=riverLine-3-(int)(16+12*Math.Sin(time*.63+n));
   double amount=Clamp(Math.Sin(time*2+n))*.89;
   Tint(x,y,0xfff095,amount);
   Tint(x+1,y,0xfff095,amount*.58);
  }
 }
 // The sunrise and moon textures contain a solid reflected disc. Break
 // only that bright core into short streaks, before drawing the herd.
 void BreakUpDisc(){
  int cx=ShoreSunX;
  int radius=(int)(ShoreScale*(fordLight==0?.24:.19));
  for(int y=riverLine;y<h;y++){
   double depth=(y-riverLine)/(double)(h-riverLine);
   double row=Noise(y*1.72,time*1.16);
   for(int x=Math.Max(0,cx-radius);x<Math.Min(w,cx+radius);x++){
    int at=y*w+x,c=p[at];
    int r=c>>16,g=c>>8&255,b=c&255;
    double bright=Smooth(Clamp(((fordLight==0?Math.Min(r,g):Math.Min(b,g))-145)/85.0));
    if(bright==0)continue;
    double weight=bright*Smooth(Clamp((1-Math.Abs(x-cx)/(double)radius)*2.5));
    double crest=.58*row+.42*Noise(x*.12-time*.62,y*.84+time*.23);
    int offset=(int)Math.Round((.45+depth)*radius*.52*crest);
    int sample=Math.Max(0,Math.Min(w-1,x+offset+ripples[y]));
    int tint=fordLight==0?0xb77664:0x375683;
    int water=Mix(bg[y*w+sample],tint,.19+.31*crest);
    p[at]=Mix(c,water,weight*(.66+.28*crest));
   }
  }
 }
 void WaterPixel(int x,int y,int color,int water){
  if(y<0||y>water||x<0||x>=w)return;
  int c=Mix(color,fordLight==0?0x602e37:fordLight==1?0x194e53:0x0c1739,fordLight==0?.46:fordLight==1?.11:.53);

  Dot(x,y,c);
 }
 // Composite the finished silhouette once, after limb occlusion and
 // distance shading. Keep the reflection attached at the waterline.
 void ReflectAnimal(int left,int top,int width,int water){
  int length=Math.Min(bands==1?37:62,water-top+1);
  for(int d=0;d<length&&water+1+d<h;d++){
   int y=water+1+d,src=(water-d)*w+left,old=(water-d-top)*width;
   double fade=1-Smooth(d/(double)length);
   double wave=Smooth(Clamp(d/17.0));
   int offset=-(int)Math.Round(ripples[y]*wave*.65);
   double glint=Noise(y*.62,time*1.3);
   double alpha=fade*(.45+wave*(.1*glint-.17));
   for(int i=0;i<width;i++){
    int c=p[src+i];
    if(c==backdrop[old+i])continue;
    int x=left+i+offset;
    if(x<0||x>=w)continue;
    int at=y*w+x;
    p[at]=Mix(p[at],c,alpha);
   }
  }
 }
}
