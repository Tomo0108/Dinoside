using System;
using System.Linq;
using System.IO;

partial class World {
 public int reunions,sharedNaps;
 bool FamilyAction(Animal a,double dt){
  if(episode!=0||a.mode=="run"||a.mode=="hunt"||a.alarmUntil>time||a.mode=="warn")return false;
  var adult=a.parent;
  if(adult!=null&&a.age<35&&adult.mode!="dead"&&adult.lane/3==a.lane/3){
   double gap=adult.x-a.x,dist=Math.Abs(gap);
   double together=.34*(Span(adult)+Span(a));
   if(dist>together+14||a.mode=="catchup"&&dist>together+3){
    if(a.mode!="catchup")reunions++;
    a.Act("catchup",time+.3);a.dir=gap>0?1:-1;
    Move(a,Math.Min(14,Math.Max(3,(dist-together)*.64)),dt);
    return true;
   }
   if(adult.mode=="sleep"&&adult.until>time+.4&&dist>together*.7){
    if(a.mode!="sleep")sharedNaps++;
    a.dir=gap>0?1:-1;a.Act("sleep",adult.until+.18);
    a.energy=Math.Min(1,a.energy+.1*dt);Move(a,0,dt);return true;
   }
   if(a.age<3.6){
    a.dir=gap>0?1:-1;a.Act("look",time+.3);Move(a,0,dt);return true;
   }
  }
  if(a.age<48||a.mode=="sleep")return false;
  foreach(var child in animals){
   if(child.parent!=a||child.age>=28||child.mode=="dead"||child.lane/3!=a.lane/3)continue;
   double gap=child.x-a.x,range=Math.Abs(gap);
   if(child.age<3.6){
    a.dir=gap>0?1:-1;
    a.Act("brood",time+.6);Move(a,0,dt);
    a.graze=Approach(a.graze,.65+.27*Math.Cos(child.age*1.8),dt*2.5);return true;
   }
   if(range>.5*(Span(a)+Span(child))+35&&child.mode=="catchup"){
    a.dir=gap>0?1:-1;
    a.Act("look",time+.4);Move(a,range>95?3:0,dt);return true;
   }
  }
  return false;
 }
 void Egg(Animal a,int ground){
  int x=(int)a.x,y=ground-5;
  int rock=a.age> -2.3?(int)Math.Round(Math.Sin(a.age*11)*1.2):0;
  Disc(x,ground,10,2,0x4e3423,.76);
  Disc(x+rock,y,4,6,0x5b4536,1);
  Disc(x+rock,y,3,5,0xe9b07a,1);
  Disc(x+rock-1,y-1,2,4,0xffedbb,1);
  Dot(x+rock-1,y,0xb17139);Dot(x+rock+2,y+2,0xaf7d56);
  for(int n=0;n<7&&n<(a.age+2.2)*4;n++)Dot(x+rock+n-3,y+(n%2==1?0:-1),0x5a4631);
  for(int n=-8;n<=8;n++)Dot(x+n,ground-(n*n/18)+n%2,n%2==0?0xbc833c:0xe1bd6e);
 }
 void Shell(Animal a,int ground){
  double t=Math.Min(1,a.age/.66);
  for(int i=0;i<8;i++){
   int dx=(int)((i%2==0?1:-1)*(3+t*(7+i)));
   int y=ground-(int)(4*t*(1-t)*(5+i));
   Tint((int)a.x+dx,y,0xffecb6,1-a.age/4);
   Tint((int)a.x+dx+1,y-1,0xf7cc96,1-a.age/4);
  }
 }
 public static void FamilyDemo(){
  var s=new World(960,148,953);
  var adult=s.animals[1];adult.dir=1;adult.age=80;adult.x=412;
  foreach(var b in s.animals)if(b!=adult&&b.x>290&&b.x<570)b.x+=b.x<410?-180:190;
  var young=s.Spawn(adult.lane,false);young.f=adult.f;young.Link(adult);
  young.age=-4;young.x=adult.x+38;young.Act("rest",6);
  using(var file=File.Create("hatching.rgb")){
   byte[] frame=new byte[s.w*s.h*3];
   for(int i=0;i<120;i++){
    for(int j=0;j<3;j++)s.Step(1.0/30);
    s.Frame();
    for(int j=0;j<s.pixels.Length;j++){
     int c=s.pixels[j];frame[j*3]=(byte)(c>>16);frame[j*3+1]=(byte)(c>>8);frame[j*3+2]=(byte)c;
    }
    if(i==23||i==55)s.bitmap.Save("hatching"+i+".png");
    file.Write(frame,0,frame.Length);
   }
  }
 }
}


