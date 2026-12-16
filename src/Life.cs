using System;
using System.Linq;
using System.IO;
partial class Animal {
 // Depth eaten along the carcass in tail-to-head coordinates, independent of zoom.
 public double[] biteDepth;
}
partial class World {
 int Clearings {get{return Math.Max(1,w/210);}}
 int Shelter(int band,int k){
  double offset=.5+.17*Math.Sin(1.8*band+k*4.2+site.seed%17);
  return (int)((k+offset)*w/Clearings);
 }
 bool Digger(Animal a){return a.f.name.StartsWith("Oryctodromeus ");}
 void Bedtime(Animal a){
  if(episode!=0){a.Act("sleep",time+6+R()*8);return;}
  int band=a.lane/3;
  double best=double.MaxValue,goal=a.x;
  for(int k=0;k<Clearings;k++){
   int center=Shelter(band,k);
   for(int side=-1;side<=1;side++){
    double x=center+side*Span(a)*.53;
    if(x<Span(a)*.5||x>w-Span(a)*.5||FireGap(band,x)<65)continue;
    double score=Math.Abs(x-a.x)+Math.Abs(side)*(Digger(a)?200:20);
    foreach(var other in animals){
     if(other==a||other.lane/3!=band||other.mode=="dead")continue;
     double dist=Math.Abs((other.mode=="roost"?other.goal:other.x)-x);
     if(other.f.meat&&!a.f.meat&&dist<100)score+=140;
     if(other.lane==a.lane&&dist<(Span(a)+Span(other))*.355)score+=185;
     else if((other.mode=="roost"||other.mode=="sleep")&&other.f.name==a.f.name&&dist<85)score-=25;
    }
    if(score<best){best=score;goal=x;}
   }
  }
  a.goal=goal;a.Act("roost",time+Math.Min(34,5+Math.Abs(goal-a.x)/4.8));
 }
 bool Ready(Animal a){
  return a.age>8&&a.alarmUntil<=time&&a.x>0&&a.x<w&&
   (a.mode=="walk"||a.mode=="look"||a.mode=="rest"||a.mode=="forage"||a.mode=="eat");
 }
 // Use the same clock as the sky. Delays depend on distance, not on frame rate.
 void QuietMoments(double dt){
  if(episode!=0||fire>0||storm>0)return;
  int seed;
  double age=MeteorTime(out seed);
  if((day>.78||day<.19)&&age>=0&&age<3.1&&MeteorEnabled(seed)){
   foreach(var a in animals){
    if(!Ready(a)||a.altitude>0||a.mode=="forage"||a.mode=="eat"||a.lane>=3)continue;
    double start=.26+.92*Rand(seed+a.id*313);
    if(age<start||age-dt>=start||Rand(seed+a.id*53)>.43)continue;
    a.Act("watch",time+3.6);
   }
  }
  if(day<.2||day>.77)return;
  double beat=elapsed%33;
  if(beat<6||beat-dt>=6)return;
  Animal caller=null;
  int best=0;
  foreach(var a in animals){
   if(!Ready(a)||a.age<32||a.mode=="eat"||a.mode=="forage"||a.altitude>0)continue;
   int nearby=0;
   foreach(var b in animals)if(b!=a&&b.f.name==a.f.name&&b.lane/3==a.lane/3&&
    Math.Abs(b.x-a.x)<280&&Ready(b)&&b.mode!="eat"&&b.mode!="forage"&&b.altitude==0)nearby++;
   if(nearby>best){best=nearby;caller=a;if(best>=3)break;}
  }
  if(caller==null||!Chance(Event.Call))return;
  caller.Act("call",time+3.6);
  int n=0;
  foreach(var b in animals){
   if(b==caller||b.f.name!=caller.f.name||b.lane/3!=caller.lane/3||b.altitude>0||
      !Ready(b)||b.mode=="forage"||b.mode=="eat"||Math.Abs(b.x-caller.x)>=280)continue;
   b.Act("answer",time+3.6+.43+Math.Abs(b.x-caller.x)/180+.3*Rand(b.id));
   b.target=caller;
   if(++n==3)break;
  }
 }
 void Gather(double dt){
  if(episode!=0||storm>0||fire>0||day<.21||day>.71)return;
  if((int)((elapsed+22)/26)!=(int)((elapsed+22-dt)/26)){
   var group=animals.Where(a=>!a.f.meat&&Ready(a)).GroupBy(a=>new{a.f.name,band=a.lane/3})
    .Where(g=>g.Count()>=3).OrderByDescending(g=>g.Count()).FirstOrDefault();
   if(group!=null&&Chance(Event.Herd)){
    int sign=group.Average(a=>a.x)<w*.5?1:-1;
    var line=group.OrderByDescending(a=>sign*a.x).Take(6).ToList();
    if(sign*(line[0].x-w*.5)>w*.29){
     // Allow a very spread out group to close up before the leader leaves.
     line.RemoveAt(0);
    }
    if(line.Count>=3){
     var leader=line[0];
     double end=time+Math.Min(24,Math.Abs((sign>0?w:0)-leader.x)/4.5);
     for(int i=0;i<line.Count;i++){
      var a=line[i];a.Act(i==0?"lead":"herd",end);
      a.target=i>0?line[i-1]:null;a.goal=sign;a.pending=sign;
     }
    }
   }
  }
  if(calm||(int)((elapsed+16)/31)==(int)((elapsed+16-dt)/31))return;
  var adults=animals.Where(a=>Ready(a)&&a.age>36&&!a.f.meat).ToList();
  var pair=(from a in adults from b in adults
   where b.x>a.x&&a.lane/3==b.lane/3&&a.f.kind==b.f.kind&&b.x-a.x<190&&a.x>Span(a)*.48&&b.x<w-Span(b)*.48
   orderby a.f.name!=b.f.name,Math.Abs(b.x-a.x-(Span(a)+Span(b))*.46)
   select new{a,b}).FirstOrDefault();
  if(pair!=null&&Chance(Event.Duel)){
   pair.a.Act("spar",time+12);pair.b.Act("spar",time+12);
   pair.a.target=pair.b;pair.b.target=pair.a;
  }
 }
 bool Social(Animal a,double dt){
  var b=a.target;
  if(a.mode=="fish"){
   if(a.until<=time||fire>0||storm>0||!Delta){a.Act("look",time+1.4);return false;}
   Move(a,0,dt);if(a.until-time<2)a.energy=Math.Min(1,a.energy+dt*.29);return true;
  }
  if(a.mode=="court"){
   if(WetField||a.age<42||b==null||b.age<42||b.target!=a||b.mode!="court"||a.f.name!=b.f.name||a.until<=time||fire>0||storm>0||a.lane/3!=b.lane/3){a.Act("look",time+1.8);return false;}
   a.dir=b.x>a.x?1:-1;
   double gap=Math.Abs(a.x-b.x)-(Span(a)+Span(b))*.535;
   Move(a,Math.Min(8,Math.Max(0,gap*1.35)),dt);return true;
  }
  if(a.mode=="answer"||a.mode=="call"||a.mode=="watch"){
   if(storm>0||fire>0||a.until<=time){
    a.Act("look",time+.55);return false;
   }
   if(a.mode=="answer"&&a.until-time<=3.6&&b!=null&&b.mode!="dead"&&Math.Abs(b.x-a.x)>14)
    a.dir=b.x>a.x?1:-1;
   Move(a,0,dt);return true;
  }
  if(a.mode=="roost"||a.mode=="sleep"){
   if(!calm&&!a.f.meat&&animals.Any(z=>z.mode=="hunt"&&z.lane/3==a.lane/3&&Math.Abs(z.x-a.x)<96)){
    a.Act("look",time+1);Move(a,0,dt);return true;
   }
  }
  if(a.mode=="roost"){
   double gap=a.goal-a.x;
   if(Math.Abs(gap)<3||a.until<=time){
    a.Act("sleep",time+9+R()*10);Move(a,0,dt);
   }else{a.dir=gap>0?1:-1;Move(a,Math.Min(6,Math.Abs(gap)*.65),dt);}
   return true;
  }
  if(a.mode=="lead"||a.mode=="herd"){
   int sign=a.goal<0?-1:1;
   if(a.until<=time||a.mode=="herd"&&(b==null||b.mode!="lead"&&b.mode!="herd")||
      sign*(a.x-w*.5)>w*.5-Span(a)*.5-4){
    a.Act("look",time+1.4);return false;
   }
   a.dir=sign;
   double speed=4.5;
   // When the line stretches, wait for stragglers before accelerating.
   foreach(var next in animals)if(next.mode=="herd"&&next.target==a){
    double extra=(a.x-next.x)*sign-(Span(a)+Span(next))*.5;
    speed*=1-.72*Smooth(Clamp((extra-12)/44));
   }
   if(b!=null){
    double room=(b.x-a.x)*sign-(Span(a)+Span(b))*.46;
    speed=Math.Max(0,Math.Min(11,speed+room*.24));
   }
   Move(a,speed,dt);return true;
  }
  if(a.mode=="spar"||a.mode=="lock"){
   if(calm||storm>0||fire>0||b==null||b.target!=a||b.lane/3!=a.lane/3||a.until<=time){
    a.Act("look",time+1);return false;
   }
   a.dir=b.x>a.x?1:-1;
   if(a.mode=="spar"){
    int heading=a.dir;
    double gap=Math.Abs(b.x-a.x)-(Span(a)+Span(b))*.45;
    Move(a,gap>2?Math.Min(9,gap*.62+1):0,dt);
    if(gap<=2&&a.facing==heading&&b.facing==-heading){
     a.Act("lock",time+4.8);b.Act("lock",a.until);a.target=b;b.target=a;fights++;
    }
   }else{
    Move(a,0,dt);
    if(a.until-time<=dt*1.1){
     var loser=a.age<b.age?a:b;var winner=loser==a?b:a;
     loser.pending=-loser.dir;loser.Act("run",time+1.9);winner.Act("warn",time+2);
    }
   }
   return true;
  }
  if(a.mode=="feed"){
   if(calm||fire>0||b==null||b.mode!="dead"||b.until-time<=BoneTime||a.until<=time){
    a.Act("look",time+1.3);return false;
   }
   double delta=b.x-a.x;a.dir=delta>0?1:-1;
   double gap=Math.Abs(delta)-Span(a)*.45;
   if(gap< -Span(a)*.075&&Math.Abs(delta)>1&&a.x-a.dir*Span(a)*.3>0&&a.x-a.dir*Span(a)*.3<w){
    a.graze=Approach(a.graze,0,dt*3);
    a.dir=-a.dir;Move(a,4,dt);return true;
   }
   Move(a,gap>2?Math.Min(10,1+gap*.68):0,dt);
   if(gap<=2&&a.facing==a.dir){
    if(a.graze<.85&&a.graze+dt*2.3>=.85)meals++;
    a.energy=Math.Min(1,a.energy+dt*.19);
    a.graze=Approach(a.graze,1,dt*2.3);
    if(a.graze>=.85)TakeBite(a,b,dt);
   }else a.graze=Approach(a.graze,0,dt*3);
   return true;
  }
  return false;
 }
 bool Scavenge(Animal a){
  if(!a.f.meat||calm||episode!=0||fire>0||storm>0||a.age<9||a.energy>.94)return false;
  var b=animals.Where(z=>z.mode=="dead"&&z.lane/3==a.lane/3&&z.until-time>BoneTime+2&&
   Math.Abs(z.x-a.x)<(z.until-time-BoneTime)*13&&z.f.name!=a.f.name)
   .OrderBy(z=>Math.Abs(z.x-a.x)).FirstOrDefault();
  if(b==null)return false;
  a.Act("feed",Math.Min(b.until-BoneTime,time+11));a.target=b;return true;
 }
 // Rasterise once at field resolution. Rows in this tile run up from the ground.
 sealed class FallenBody {
  public readonly int width;
  public readonly Fossil species;
  public readonly int[] pixels;
  public readonly int[] bones;
  public readonly int[] roof;
  const int ink=0x301d29;
  static readonly int[] muscle={0x471c2b,0x722337,0x9e3038,0xc4463e,0xe4654c,0xf8936d,0xffc89a};
  public FallenBody(Animal a,Skin skin,int w){
   width=w;species=a.f;
   Anatomy rig=BodyPlan(a.f);
   double hip=rig.hip*.01,shoulder=rig.arm>0?rig.arm*.01:Math.Min(.78,hip+.20);
   double axis=(hip+shoulder)*.5,span=(shoulder-hip)*.5+.078;
   int h=Math.Max(8,(int)Math.Round(w*skin.h/(double)skin.w));
   pixels=new int[w*(h+4)];
   var source=new int[w*h];
   var bottom=new int[w];
   // Keep the original frill, horns, sail and plates. Sample narrow features
   // on both sides of each texel so thin necks and tails stay connected.
   for(int x=0;x<w;x++)for(int y=0;y<h;y++){
    for(int sample=0;sample<5;sample++){
     int u=(int)((x+(sample==0?.5:(sample&1)==0?.19:.81))*skin.w/w);
     int v=(int)((y+(sample==0?.5:sample<=2?.19:.81))*skin.h/h);
     int k=v*skin.w+u;
     if(!skin.body[k])continue;
     source[y*w+x]=skin.Detail(k,w/(double)skin.w);
     bottom[x]=y;break;
    }
   }
   double phase=Rand(a.id+species.seed)*9;
   int reach=Math.Max(1,w/26);
   for(int x=0;x<w;x++){
    double u=(x+.5)/w,dx=(u-axis)/span;
    double core=Smooth(Clamp((1.42-Math.Abs(dx))/.72));
    // Lower the neck and tail gradually, keeping the trunk on a single plane.
    double sum=0,weight=0;
    for(int m=Math.Max(0,x-reach);m<=Math.Min(w-1,x+reach);m++){
     if(bottom[m]==0)continue;
     double f=reach+1-Math.Abs(m-x);sum+=bottom[m]*f;weight+=f;
    }
    double baseY=sum/Math.Max(1,weight);
    baseY+=core*(h*rig.cut*.01-baseY)*.85;
    double lift=core*Math.Max(1,w*.018)+(.5+.5*Math.Cos(u*18))*(1-core)*w*.012;
    double scale=.82-.13*core;
    double neck=0;
    if(species.kind>=9&&species.kind<=11){
     // Lower the raised base of a sauropod neck into a long resting curve.
     neck=Smooth(Clamp((u-shoulder+.135)/.235));
     int top=0;
     while(top<bottom[x]&&source[top*w+x]==0)top++;
     double target=w*(.062+.095*(1-neck));
     scale=Math.Min(scale,target/Math.Max(1,bottom[x]-top));
     baseY+=(bottom[x]-baseY)*neck*.85;
    }
    for(int y=0;y<=bottom[x];y++){
     int c=source[y*w+x];if(c==0)continue;
     int j=Math.Max(0,(int)Math.Round(lift+(baseY-y)*scale));
     double z=(y+.5)/h/(rig.cut*.01);
     double grain=Noise(x*.64+phase,j*.78);
     double line=Noise(x*.21,j*.27+phase);
     // A swept opening follows the haunch and chest, below the dorsal ridge.
     double depth=(z-.69+.055*Math.Sin(dx*3+phase)+line*.065)/.318;
     double edge=1-dx*dx-depth*depth+.15*line+.09*grain-.85*neck;
     int hide=Mix(c,0x482836,.28+.33*Clamp(1-j/4.0));
     if(edge>0){
      double rib=Clamp((u-hip)/(shoulder-hip));
      double curve=rib+.11*depth*depth-.07*depth;
      double strands=Math.Sin((depth+.26*dx*dx)*8+line*1.4+phase);
      double light=.31+.27*edge-.19*depth+.115*strands+.10*grain+.10*line;
      bool thigh=dx<-.26;
      if(thigh)light+=.14*Math.Cos(14*dx-3*depth+line);
      int tone=(int)(Clamp(light)*6.99);
      c=muscle[tone];
      if(edge<.14)c=depth<0?0x601e2c:0xffb17a;
      else if(!thigh&&rib<.95&&depth<.57&&w>=38){
       double band=curve*Math.Min(8,Math.Max(3,w/19))+phase;
       double arc=band-Math.Floor(band);
       if(arc<.16)c=0x642131;
       else if(arc<.40&&depth<.38+.17*line)c=arc<.26?0xffdfa5:0xd58a62;
      }
     }else c=hide;
     if(j==0)c=Mix(c,ink,.57);
     pixels[j*w+x]=c;
    }
    if(core>.12){
     int start=0;
     while(start<h&&pixels[start*w+x]==0)start++;
     if(start<h&&start<w*.12)
      for(int j=0;j<start;j++)pixels[j*w+x]=Mix(ink,pixels[start*w+x],.13+.56*j/start);
    }
   }
   // Fold the hind limb back under the hip, and the forelimb toward the jaw.
   Fold(hip,-1,rig.girth*.01,rig.color);
   if(rig.arm>0)Fold(shoulder,1,rig.girth*.007,rig.color);
   for(int i=pixels.Length-w-1;i>=0;i--){
    if(pixels[i]==0)continue;
    if(pixels[i+w]==0||i%w==0||i%w==w-1||pixels[i-1]==0||pixels[i+1]==0)
     pixels[i]=Mix(pixels[i],ink,.64);
   }
   bones=new int[pixels.Length];
   roof=new int[w];
   Skeleton(hip,shoulder,rig);
  }
  const int socket=0x342838,umber=0x705044,ochre=0xb48659,
            sand=0xe1b978,ivory=0xffe2a3,white=0xfff6d5;
  void Mark(int x,int y,int color){
   if((uint)x<width&&(uint)y<bones.Length/width)bones[y*width+x]=color;
  }
  void Shaft(int x,int y,int end,int up,int color,bool thick=false){
   int n=Math.Max(1,Math.Max(Math.Abs(end-x),Math.Abs(up-y)));
   for(int i=0;i<=n;i++){
    int u=x+(int)Math.Round((end-x)*i/(double)n);
    int v=y+(int)Math.Round((up-y)*i/(double)n);
    if(thick)Mark(u,v-1,ochre);
    Mark(u,v,color);
   }
  }
  void Joint(int x,int y,int size){
   for(int v=-size;v<=size;v++)for(int u=-size;u<=size;u++){
    if(u*u+v*v>size*size+size/2)continue;
    Mark(x+u,y+v,v<0?ochre:u>0?sand:white);
   }
  }
  void Limb(int x,int y,int dir,int reach){
   int knee=x+dir*reach,ankle=x+dir*reach/3;
   int bend=Math.Max(1,y/3),size=width<50?0:width<125?1:2;
   Shaft(x,y,knee,bend,ivory,width>=68);
   Shaft(knee,bend,ankle,1,sand,true);
   Shaft(ankle,1,ankle-dir*reach/2,0,ivory);
   Joint(knee,bend,size);Joint(x,y,size);
   if(reach>6)Shaft(ankle,1,ankle-dir*reach/3,2,ochre);
  }
  void Skeleton(double hip,double shoulder,Anatomy rig){
   int w=width,h=pixels.Length/w,kind=species.kind;
   var spine=new int[w];
   for(int x=0;x<w;x++){
    int j=h-1;
    while(j>0&&pixels[j*w+x]==0)j--;
    roof[x]=j;
   }
   int pelvis=(int)(hip*w),chest=(int)(shoulder*w);
   bool longNeck=kind>=9&&kind<=12;
   bool horn=kind==2||kind==3;
   double skull=longNeck?.085:horn?.30:kind==14?.235:kind==13?.21:kind==0?.105:.155;
   int head=Math.Min(w-3,Math.Max(chest+1,(int)(w*(1-skull))));
   int reach=Math.Max(1,w/32);
   // Trace the settled back, allowing space for the dorsal processes.
   for(int x=0;x<w;x++){
    double sum=0,n=0;
    for(int k=Math.Max(0,x-reach);k<=Math.Min(w-1,x+reach);k++){
     double weight=reach+1-Math.Abs(k-x);
     sum+=roof[k]*weight;n+=weight;
    }
    double core=Smooth(Clamp(1-Math.Max(pelvis-x,x-chest)/(w*.18)));
    double ratio=kind==0||kind==13?.56:kind==1?.7:.82;
    spine[x]=Math.Max(1,(int)Math.Round(sum/n*(.52+core*(ratio-.52))));
   }
   // Far ribs and gaps, then bowed near ribs attached to the vertebrae.
   int start=Math.Max(1,pelvis-w/30),end=Math.Min(head-1,chest+w/32);
   int step=Math.Max(3,(end-start+7)/8);
   for(int side=0;side<2;side++)for(int x=start;x<=end;x+=step){
    double t=(x-start)/(double)Math.Max(1,end-start);
    int top=spine[x],depth=Math.Max(2,(int)(top*(.57+.34*Math.Sin(t*Math.PI))));
    for(int j=0;j<=depth;j++){
     double v=j/(double)depth;
     int col=x+(int)Math.Round(step*((side==0?.56:-.52)*Math.Sin(v*Math.PI)+(.48-t)*v));
     int y=top-j;
     if(side==0)Mark(col,y,v<.6?umber:ochre);
     else{
      if(step>=4&&v<.83)Mark(col+1,y,v<.56?sand:umber);
      Mark(col,y,v<.28?ivory:v<.66?white:sand);
     }
    }
   }
   // Match armour, plates, tail weapons and elongated neural spines to the outline.
   for(int x=0;x<head;x++){
    int y=spine[x];
    if(kind==0||kind==1){
     for(int j=y+1;j<=roof[x];j++){
      if(pixels[j*w+x]==0)continue;
      int seam=kind==0?Math.Max(5,w/10):Math.Max(3,w/20);
      int face=(x+(j-y)/4)%seam;
      double edge=Math.Abs(2.0*face/(seam-1)-1);
      double rise=(j-y)/(double)(roof[x]-y);
      if(kind==0&&x>w*.2&&edge+rise*.57>1.11)continue;
      Mark(x,j,j==roof[x]?white:edge>.86?umber:face<seam*.48?ivory:ochre);
     }
    }else if(kind==13&&x%Math.Max(2,w/31)==0&&roof[x]>y+1){
     Shaft(x,y,x-1,roof[x]-1,sand);
    }
    if(x>0&&Math.Abs(spine[x-1]-y)>1)Shaft(x-1,spine[x-1],x,y,sand);
    int pitch=Math.Max(2,w/38);
    bool joint=x%pitch==0;
    if(x>w*.12)Mark(x,y-1,joint?umber:ochre);
    Mark(x,y,joint?ochre:white);
    if(joint&&x>w*.18&&x<chest)Mark(x,y+1,ivory);
   }
   int hipY=spine[pelvis],armY=spine[chest];
   int leg=Math.Max(2,(int)(w*rig.girth*.013));
   Shaft(pelvis-leg/2,hipY,pelvis+leg/3,hipY-1,ivory,true);
   Shaft(pelvis-leg/2,hipY,pelvis,hipY/2,sand);
   Shaft(pelvis,hipY/2,pelvis+leg/3,hipY-1,ochre);
   Limb(pelvis,Math.Max(2,hipY*2/3),-1,leg);
   Shaft(chest-step,armY-1,chest,armY*2/3,sand,true);
   Limb(chest,Math.Max(2,armY*2/3),1,rig.arm==0?Math.Max(2,leg*2/3):leg);
   // Use the actual head mask for the beak, horn tips, frill and crest.
   int length=w-head,eye=head+(int)(length*(horn?.45:.29));
   int crown=0;
   for(int x=eye;x<w;x++)crown=Math.Max(crown,roof[x]);
   int high=Math.Max(3,Math.Min(Math.Max(crown,(int)(length*(kind==14?.56:.43))),(int)(length*(horn?.53:kind==13?.39:.71))));
   high=Math.Min(h-2,high);
   int eyeY=Math.Max(2,(int)(high*.62));
   Shaft(head-1,spine[head-1],eye,eyeY,sand,true);
   if(horn){
    // The fan of bone behind the orbit projects back over the shoulder.
    for(int x=Math.Max(chest,head-length/4);x<eye;x++){
     int top=roof[x];
     for(int j=high/2;j<=top;j++){
      if(pixels[j*w+x]==0)continue;
      int groove=(x+j/2)%Math.Max(3,length/6);
      Mark(x,j,j==top?white:groove==0?ochre:groove==1?ivory:sand);
     }
    }
   }
   if(kind==5||kind==19){
    for(int x=Math.Max(chest,head-length);x<head;x++)
     for(int j=spine[x]+2;j<=roof[x];j++)
      if(pixels[j*w+x]!=0)Mark(x,j,j==roof[x]?white:ochre);
   }
   for(int x=head;x<w;x++){
    double t=(x-head)/(double)length;
    int jaw=(int)Math.Round(high*(.035+.12*Clamp(1-t*4)));
    double slope=kind==13?.61:kind==14?.28:horn?.65:.55;
    double ridge=1-slope*Smooth(Clamp((t-.31)/.58))-.19*Clamp(1-t*5);
    if(kind==14)ridge+=.12*Math.Sin(t*9)-.18*Clamp((t-.9)*10);
    int brow=Math.Max(jaw+2,(int)Math.Round(high*ridge));
    for(int y=jaw;y<=Math.Max(brow,roof[x]);y++){
     if(y>brow&&(!horn&&kind!=5&&kind!=19||pixels[y*w+x]==0))continue;
     int bite=jaw+Math.Max(1,(int)(high*.21));
     int c=y==jaw?sand:y==brow?white:y>=brow-2?ivory:y<eyeY?ochre:sand;
     if(y>brow)c=y==roof[x]?white:(x+y/2)%5==0?ochre:sand;
     if(horn&&t<.25&&y>brow)continue;
     if(horn&&t>.45&&y>brow&&t<.49+(y-brow)*.026)continue;
     if(t>.23&&y>=bite&&y<=bite+(int)(high*.12*t)&&y<brow){
      c=species.meat&&t>.42&&x%2==0&&y>bite?ivory:socket;
     }
     if(y==bite-1&&t>.25)c=ivory;
     if(y==bite+1&&species.meat&&t>.36&&x%2==0)c=white;
     if(y<bite&&t<.18)c=umber;
     Mark(x,y,c);
    }
   }
   if(kind==2&&length>=12){
    int tip=Math.Min(h-2,Math.Max(high+2,crown));
    Shaft(eye,high-1,w-length/5,tip,white,true);
    Shaft(w-length/5,high/2,w-2,high*4/5,ivory);
   }
   if(kind==14&&length>10){
    Shaft(head+1,high/3,eye-1,high*3/4,sand);
    Shaft(eye,high/3,eye+length/5,high*2/3,ivory);
   }
   Joint(eye,eyeY,Math.Max(1,high/5));
   for(int j=1;j<high;j++)for(int x=head;x<w;x++){
    double u=(x-eye)/(double)Math.Max(1,length),v=(j-eyeY)/(double)high;
    double orbit=u*u*92+v*v*27;
    double opening=(u-.29)*(u-.29)*68+(v+.095+u*.21)*(v+.095+u*.21)*62;
    if(orbit<1)Mark(x,j,v<-.08?umber:socket);
    else if(bones[j*w+x]!=0&&high>=5&&opening<1)Mark(x,j,opening<.49?socket:umber);
    else if(species.meat&&high>6&&u>.50&&u<.62&&j==(int)(high*.48))Mark(x,j,umber);
   }
   // Separate bone from leaf litter with a narrow warm shadow, keeping the gaps open.
   for(int i=0;i<bones.Length;i++)if(bones[i]!=0&&bones[i]!=ink){
    int x=i%w,y=i/w;
    if(i+w<bones.Length&&bones[i+w]==0)Mark(x,y+1,ink);
    if(y>0&&bones[i-w]==0)Mark(x,y-1,ink);
    if(x>0&&bones[i-1]==0)Mark(x-1,y,ink);
    if(x<w-1&&bones[i+1]==0)Mark(x+1,y,ink);
   }
  }
  void Fold(double joint,int dir,double girth,int color){
   int n=Math.Max(3,(int)(width*girth*1.55));
   for(int i=0;i<n;i++){
    int x=(int)(width*joint)+dir*i;
    if(x<0||x>=width)continue;
    double t=i/(double)n;
    int top=(int)Math.Round(1+n*(.12+.14*Math.Cos(t*4.2)+.08*t));
    for(int j=0;j<=top;j++){
     double ridge=j/(double)Math.Max(1,top);
     int c=Mix(color,0x4d1f2b,.54-.3*ridge+.12*Noise(i*.6,j*.9));
     if(j==0||j==top)c=ink;
     else if(j==top-1)c=Mix(c,0xe7ab76,.58);
     else if(t<.38)c=Mix(c,0xb74538,.56);
     if(t>.82&&j==1)c=0xcfa770;
     pixels[j*width+x]=c;
    }
   }
  }
 }
 readonly System.Runtime.CompilerServices.ConditionalWeakTable<Animal,FallenBody> fallenBodies=
  new System.Runtime.CompilerServices.ConditionalWeakTable<Animal,FallenBody>();
 const double BoneTime=12;
 const int BiteColumns=64;
 const double MealPeriod=2.48;
 // Integrate the bite over the closing jaw and first pull. A raised head
 // or a paused simulation never removes meat, even if repainted repeatedly.
 static double BitePhase(double t){
  double cycle=Math.Floor(t/MealPeriod);
  return cycle+Smooth(Clamp((t-cycle*MealPeriod-.26)/.49));
 }
 static int RemainsWidth(double span){return Math.Max(16,(int)(span*.79));}
 void TakeBite(Animal feeder,Animal body,double dt){
  double now=time+feeder.phase;
  double bite=BitePhase(now)-BitePhase(now-dt);
  if(bite<=0||!feeder.f.meat)return;
  int width=RemainsWidth(Span(body));
  double size=Span(feeder)/width;
  // The teeth grip the flesh slightly behind the tip of the snout.
  double center=.5+body.dir*((Mouth(feeder)-body.x)/width-feeder.dir*.04*size);
  double radius=Math.Max(.14,Math.Min(.42,.245*size));
  if(center< -radius||center>1+radius)return;
  if(body.biteDepth==null)body.biteDepth=new double[BiteColumns];
  double amount=bite*Math.Max(.16,Math.Min(.40,.245*size));
  for(int i=0;i<BiteColumns;i++){
   double dx=((i+.5)/BiteColumns-center)/radius;
   if(Math.Abs(dx)>=1)continue;
   // The centre goes first. Repeated pulls uncover the neighbouring ribs.
   double grip=1-dx*dx;
   body.biteDepth[i]=Clamp(body.biteDepth[i]+amount*grip*grip*grip);
  }
 }
 void Remains(Animal a,int ground){
  int x=(int)a.x,width=RemainsWidth(Span(a));
  double remaining=a.until-time,opacity=Clamp(remaining/3);
  double exposed=calm?1:Smooth(Clamp((BoneTime+4-remaining)/4));
  Disc(x,ground-1,width/2,3,0x211d28,.64*opacity);
  FallenBody tile;
  if(!fallenBodies.TryGetValue(a,out tile)||tile.width!=width||tile.species!=a.f){
   tile=new FallenBody(a,GetSkin(a.f),width);
   fallenBodies.Remove(a);fallenBodies.Add(a,tile);
  }
  for(int i=0;i<tile.pixels.Length;i++){
   int flesh=tile.pixels[i],bone=tile.bones[i];
   if(flesh==0&&bone==0)continue;
   int col=i%width;
   double reveal=exposed;
   if(a.biteDepth!=null&&exposed<1){
    double eaten=a.biteDepth[(2*col+1)*BiteColumns/(2*width)];
    if(eaten>0){
     int row=i/width;
     double depth=Clamp((tile.roof[col]-row+.5)/(tile.roof[col]+1.0));
     double ragged=.075*Noise(col*.47,row*.52);
     double front=eaten*(1.25-eaten*.25)-depth+ragged;
     double local=Smooth(Clamp(.5+front*5))*Smooth(Clamp(eaten*6));
     reveal=Math.Max(reveal,Math.Max(local,Smooth(Clamp((eaten-.87)/.13))));
    }
   }
   int c=flesh==0?bone:bone==0?flesh:Mix(flesh,bone,reveal);
   double alpha=flesh==0?reveal:bone==0?1-reveal:1;
   if(alpha>0)Tint(x-width/2+(a.dir<0?width-1-col:col),ground-i/width,c,opacity*alpha);
  }
 }
 void SleepCover(Animal a,int ground){
  int x=(int)a.x,r=(int)(Span(a)*.31);
  for(int i=-r;i<=r;i++){
   int h=(int)(a.crouch*(2+(i*i+7)%5));
   for(int j=0;j<h;j++)Tint(x+i,ground-j,i%3==0?0x998342:j==h-1?0xc9b268:0x534426,.84);
  }
 }
 double MealPhase(Animal a){return (time+a.phase)%MealPeriod;}
 void Mouthful(Animal a,int x,int y){
  double t=MealPhase(a);
  if(a.graze<.85||t<.44||t>=1.88||a.target==null)return;
  int length=(int)Math.Round((4+Span(a)*.046)*Smooth(Clamp((t-.44)/.23))*(1-Smooth(Clamp((t-1.19)/.69))));
  for(int j=0;j<length;j++){
   int px=x+a.dir*(int)Math.Round(j*(.29+.21*Math.Sin(8*t)))-a.dir*2;
   int radius=(int)(1.5*Math.Sin(Math.PI*(j+.3)/length));
   Dot(px-radius-1,y+j,0x532832);Dot(px+radius+1,y+j,0x6d3031);
   for(int i=-radius;i<=radius;i++)Dot(px+i,y+j,i==radius?0xf6ae76:j%3==1?0xd76349:0x9c3834);
  }
 }
 void Contact(Animal a,int floor){
  if(a.mode=="lock"){
   double beat=Math.Pow(Math.Max(0,Math.Cos((a.until-time)*5.236)),4);
   for(int i=0;i<12;i++){
    int x=(int)(a.x-a.dir*Span(a)*(.14+i*.015));
    Tint(x,floor-(int)(beat*(i%5+2)),0xe6bf80,beat*.88);
   }
  }
 }
 static void CheckFeeding(StreamWriter report){
  var s=new World(960,148,334);
  s.Instant();s.animals.Clear();s.weatherAt=s.arrival=300;s.time=0;s.elapsed=10;s.day=.49;
  var eater=s.Spawn(2,false);var body=s.Spawn(2,false);
  eater.f=db.First(f=>f.name=="Tyrannosaurus rex");
  body.f=db.First(f=>f.name=="Triceratops horridus");
  eater.age=body.age=74;eater.dir=eater.facing=body.dir=body.facing=1;
  body.x=480;body.Act("dead",28);eater.Act("feed",11);eater.target=body;
  eater.x=body.x-s.Span(eater)*.45;eater.phase=0;eater.graze=1;
  double total=0;
  using(var strip=new System.Drawing.Bitmap(4*128*3,40*3))
  using(var g=System.Drawing.Graphics.FromImage(strip)){
   g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
   g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
   for(int k=0;k<4;k++){

    if(k>0){
     s.time=(k-1)*MealPeriod+.75;
     s.Social(eater,.49);
     Require(body.biteDepth!=null&&body.biteDepth.Sum()>total);
     Require(body.biteDepth[0]==0&&body.biteDepth[BiteColumns-1]==0);
     total=body.biteDepth.Sum();
     s.time+=.5;s.Social(eater,.5);
     Require(body.biteDepth.Sum()==total);
    }
    s.p=s.pixels;Array.Copy(s.bg,s.p,s.p.Length);
    s.Remains(body,s.Floor(2));
    using(var shot=new System.Drawing.Bitmap(128,40)){
     for(int y=0;y<40;y++)for(int x=0;x<128;x++)
      shot.SetPixel(x,y,System.Drawing.Color.FromArgb(s.p[(s.Floor(2)-36+y)*s.w+416+x]|unchecked((int)0xff000000)));
     g.DrawImage(shot,k*384,0,384,120);
    }
   }
   strip.Save("bites.png");
  }
  var saved=s.Encode();s.Frame();s.Frame();Require(saved.SequenceEqual(s.Encode()));
  var restored=Decode(saved);
  Require(restored.animals[1].biteDepth.SequenceEqual(body.biteDepth));
  var left=body.biteDepth;
  body.biteDepth=null;body.dir=-1;s.time=.75;
  s.TakeBite(eater,body,.49);
  var mirrored=body.biteDepth;body.biteDepth=null;body.dir=1;
  s.TakeBite(eater,body,.49);
  for(int i=0;i<BiteColumns;i++)
   Require(Math.Abs(mirrored[BiteColumns-1-i]-body.biteDepth[i])<1e-9&&left[i]>=body.biteDepth[i]-1e-9);
  body.biteDepth=left;
  restored.Resize(210,650);restored.Frame();
  Require(restored.animals[1].biteDepth.SequenceEqual(body.biteDepth));
  restored.bitmap.Dispose();s.bitmap.Dispose();
  report.WriteLine("PASS local bites, head lift, redraw, reload and resize");
 }
 public static void LifeTest(){
  var s=new World(960,148,334);
  using(var report=new StreamWriter("life-test.txt")){
   try{
    CheckFeeding(report);
    s.focus=0;
    int[] count=new int[6];
    string[] modes={"herd","lock","feed","roost","sleep","hunt"};
    for(int i=0;i<6000;i++){
     s.Step(.1);
     for(int j=0;j<count.Length;j++)if(s.animals.Any(a=>a.mode==modes[j]))count[j]++;
    }
    for(int j=0;j<count.Length;j++)report.WriteLine(modes[j]+" seconds "+count[j]*.1);
    s.odds[(int)Event.Herd]=s.odds[(int)Event.Duel]=100;
    using(var stream=File.Create("life.rgb")){
     byte[] rgb=new byte[s.w*s.h*3];
     for(int test=0;test<5;test++){
      string[] names={"Stegosaurus stenops","Triceratops horridus","Tyrannosaurus rex","Mei long","Oryctodromeus cubicularis"};
      var species=db.First(z=>z.name==names[test]);
      s.Scene(species,(species.old+species.young)/2);s.Instant();s.animals.Clear();s.arrival=200;
      s.weatherAt=300;
      int size=test==0?5:test==3?1:2;
      for(int i=0;i<size;i++){
       var a=s.Spawn(2,false);a.f=species;a.age=70;a.life=200;a.dir=a.facing=i==0?1:-1;a.Act("rest",s.time+28);
       a.x=480+(i==0?-1:1)*76;
       if(test==0){a.x=226+97*i;a.dir=a.facing=1;a.lane=i%3;if(i==1)a.age=20;}
       if(test==2&&i==1){
        a.f=db.First(z=>z.name==names[1]);a.Act("dead",s.time+28);a.x=498;
       }
       if(test>=3){
        a.x=s.Shelter(0,2)-41+i*62;
        if(i==1){a.age=17;a.Link(s.animals[0]);}
        s.Bedtime(a);
       }
      }
      if(test==2){s.animals[0].energy=.38;s.Scavenge(s.animals[0]);}
      s.elapsed=test==1?14.9:test==0?3.9:42;
      if(test>=3)s.day=.79;
      bool active=false;
      for(int frame=0;frame<92;frame++){
       for(int j=0;j<3;j++)s.Step(1.0/30);
       s.Frame();
       string expected=test==0?"herd":test==1?"lock":test==2?"feed":"sleep";
       if(s.animals.Any(a=>a.mode==expected))active=true;
       if(frame==37||frame==81)s.bitmap.Save("life"+test+"-"+frame+".png");
       if(frame%2==0){
        for(int j=0;j<rgb.Length;j++)rgb[j]=(byte)(s.p[j/3]>>(16-8*(j%3)));
        stream.Write(rgb,0,rgb.Length);
       }
      }
      if(test==2)Require(s.animals.Any(z=>z.mode=="dead"&&z.biteDepth!=null&&z.biteDepth.Any(depth=>depth>0)));
      report.WriteLine(names[test]+" "+active);
      Require(active);
     }
    }
   }catch(Exception e){report.WriteLine(e);Environment.ExitCode=1;}
  }
 }

}
