using System;
using System.Linq;
using System.IO;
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
 const double BoneTime=12;
 void Remains(Animal a,int ground){
  int kind=a.f.kind;
  var form=kind==0||kind==1?Plant.PlateBones:kind==2||kind==3?Plant.HornBones:
   kind>=9&&kind<=11?Plant.LongBones:kind==5||kind==6?Plant.DuckBones:
   a.f.meat&&BodySize.Of(a.f).length>=5?Plant.RexBones:Plant.RaptorBones;
  int x=(int)a.x;
  int width=Math.Max(16,(int)(Span(a)*.79));
  int height=Math.Max(6,(int)(width*(form==Plant.PlateBones?.32:form==Plant.HornBones?.29:.246)));
  double remaining=a.until-time;
  double opacity=Clamp(remaining/3);
  double exposed=calm?1:Smooth(Clamp((BoneTime+4-remaining)/4));
  Disc(x,ground-1,width/2,3,0x211d28,.64*opacity);
  if(exposed<1){
   int r=(int)Math.Max(7,width*.32);
   for(int i=-r;i<=r;i++){
    int top=(int)(Math.Sqrt(r*r-i*i)*.47);
    for(int j=0;j<top;j++){
     int c=j==top-1?0x462828:Math.Abs(i)<r*.65&&j<top*.78?
      ((i+r+j/2)%6==0?0xe2a475:j<3?0x772d31:0xb85242):rigs[atlasIndex[kind]].color;
     Tint(x+i,ground-j,c,opacity*(1-exposed));
    }
   }
  }
  // The ribcage becomes visible first. Once exposed, scavengers leave.
  PlantSprite(form,x,ground,width,height,a.id,0,0,opacity*(.39+.61*exposed),a.dir<0);
 }
 void SleepCover(Animal a,int ground){
  int x=(int)a.x,r=(int)(Span(a)*.31);
  for(int i=-r;i<=r;i++){
   int h=(int)(a.crouch*(2+(i*i+7)%5));
   for(int j=0;j<h;j++)Tint(x+i,ground-j,i%3==0?0x998342:j==h-1?0xc9b268:0x534426,.84);
  }
 }
 double MealPhase(Animal a){return (time+a.phase)%2.48;}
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
 public static void LifeTest(){
  var s=new World(960,148,334);
  using(var report=new StreamWriter("life-test.txt")){
   try{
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
      report.WriteLine(names[test]+" "+active);
      Require(active);
     }
    }
   }catch(Exception e){report.WriteLine(e);Environment.ExitCode=1;}
  }
 }

}
