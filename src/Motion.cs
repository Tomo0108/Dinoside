using System;
using System.Linq;

partial class Animal {
 public double velocity,turned=-20,goal,wait,legSpeed;
 public int facing,pending;
 public double walkOrigin,walkDelta,shiftCarry;
 
}
partial class World {
 // Two slow rhythms per animal. Sampling the simulation clock keeps the
 // same pace after a save and at different rendering rates.
 double Amble(Animal a){
  double t=time*(.78+.38*Rand(a.id*13))+a.phase;
  return 1+.16*Math.Sin(t)+.095*Math.Sin(t*1.73+a.phase);
 }
 static double WalkSpeed(Animal a){
  if(Archaeopteryx(a.f))return 8.6+a.phase*.38;
  return a.f.meat&&a.f.kind>=13&&a.f.kind<=16?3.4+a.phase*.53:4.45+a.phase*.27;
 }
 double Pace(Animal a,double desired){
  if(desired<=0)return 0;
  double remaining=a.until-time;
  double settle=.20+.80*Smooth(Clamp(remaining/1.15));
  switch(a.mode){
   case "walk":
    if(a.f.meat&&a.f.kind>=13&&a.f.kind<=16)return desired*(.65+.35*Amble(a))*settle;
    return desired*.56*Amble(a)*settle;
   case "lead":case "herd":
    // A follower may briefly trot when the gap opens.
    return desired*(.62+.23*Smooth(Clamp((desired-7)/9)))*(.5+.5*Amble(a))*settle;
   case "forage":case "roost":
    return Math.Min(desired,5.8*Amble(a));
   case "follow":return desired*.64;
   case "play":return desired*(.73+.26*Math.Sin(time*3.2+a.phase));
   default:return desired;
  }
 }
 // A direction request is separate from the direction actually drawn.
 // Brake first, then commit to the new heading for at least a short stride.
 void Move(Animal a,double requested,double dt){
  double span=Span(a),margin=Math.Min(w*.32,span*.49+2);
  if(a.facing==0)a.facing=a.dir;
  int desired=a.pending!=0?a.pending:a.dir;
  bool fleeing=a.mode=="run";
  // A frightened animal brakes at the edge instead of alternating
  // between an alarm direction and the inward boundary correction.
  bool alarm=fleeing||a.mode=="startled";
  if(alarm&&a.x>=0&&a.x<=w){
   if(time-a.turned<2.6&&desired!=a.facing){desired=a.facing;a.pending=0;requested=0;}
   double room=(desired>0?w-a.x:a.x)-margin;
   requested*=Smooth(Clamp(room/23));
  }
  if(!alarm&&(a.x<margin||a.x>w-margin)&&a.mode!="eat"&&a.mode!="sleep"){
   int inward=a.x<w*.5?1:-1;
   if(desired!=inward){
    if(a.mode=="hunt"){
     a.Act("look",time+1.6);requested=0;
    }
    desired=inward;
   }
  }
  if(a.x<0||a.x>w){desired=a.x<0?1:-1;requested=Math.Max(requested,7);}
  double speed=Pace(a,requested*1.55);
  if(a.x<0||a.x>w)speed=Math.Max(speed,8);
  bool travelling=a.mode=="walk"||a.mode=="follow"||a.mode=="forage"||a.mode=="cohort"||a.mode=="inspect"||a.mode=="denward";
  bool group=a.mode=="herd"||a.mode=="lead"||a.mode=="catchup";
  if(travelling||group||a.mode=="roost"||a.mode=="play"||a.mode=="feed"||fleeing&&fire>0){
   foreach(var b in animals){
    if(b.mode=="dead"||b.age<0||a==b)continue;
    if(!fleeing&&b.parent==a&&b.age<28&&b.lane/3==a.lane/3&&b.mode=="catchup"){
     double lag=(a.x-b.x)*desired-(span+Span(b))*.34;
     speed=Math.Min(speed,Math.Max(1.6,8-lag*.15));
    }
    if(a.lane!=b.lane||Math.Abs(a.altitude-b.altitude)>.26)continue;
    double gap=(b.x-a.x)*desired;
    if(gap<0)continue;
    double remaining=gap-(span+Span(b))*(fleeing?.295:group?.33:.36);
    double matching=Math.Max(0,b.velocity*desired);
    double available=Math.Max(0,remaining);
    double brake=Math.Sqrt(matching*matching+available*(fleeing?110:52));
    speed=Math.Min(speed,Math.Min(brake,Math.Max(0,matching+remaining*1.85)));
   }
   if(speed<.55&&requested>0){
    a.wait+=dt;
    if(a.mode=="roost"&&a.wait>.94){a.Act("sleep",time+9+a.phase);a.wait=0;}
    else if(travelling&&a.wait>.65+a.phase*.08){
     desired=-desired;a.Act("look",time+1.2+a.phase*.29);a.wait=0;
    }
   }else a.wait=0;
  }
  if(a.mode=="walk"&&speed>0&&episode==0&&a.pending==0&&time-a.turned>3){
   // Prefer open ground when an entire group has drifted to one edge.
   double ahead=desired>0?w-a.x:a.x;
   double behind=w-ahead;
   foreach(var b in animals){
    if(a==b||a.lane/3!=b.lane/3||b.mode=="dead")continue;
    double q=(b.x-a.x)*desired;
    if(q>0)ahead=Math.Min(ahead,q);
    else behind=Math.Min(behind,-q);
   }
   if(ahead<span*.48&&behind>span*1.16)desired=-desired;
  }
  if(desired!=a.facing){
   if(Math.Abs(a.velocity)<1&&time-a.turned>(alarm?2.6:.85)){
    a.facing=desired;a.turned=time;a.pending=0;
   }else {speed=0;a.pending=desired;}
  }
  if(desired==a.facing)a.pending=0;
  a.dir=a.facing;
  if(requested==0)a.wait=0;
  double before=a.x;
  bool urgent=fleeing||a.mode=="hunt"||a.mode=="catchup"||a.mode=="play"||a.mode=="spar"||a.mode=="lock";
  double mass=StrideFor(a).load;
  double accel=urgent?(fleeing?74:36):speed<Math.Abs(a.velocity)?Math.Max(15,Math.Abs(a.velocity)*3):11-5*mass;
  a.velocity=Approach(a.velocity,speed*a.dir,dt*accel);
  a.x+=a.velocity*dt;
  if(before>=0&&before<=w)a.x=Math.Min(w,Math.Max(0,a.x));
  a.walkOrigin=before;
  a.walkDelta=a.x-before;
  // Walking and turning never lift a bird off the ground.
  a.altitude=0;
  double left=a.until-time;
  a.crouch=Approach(a.crouch,a.mode=="sleep"?1:a.mode=="settle"?.76*Smooth(Clamp(left)):0,dt*1.4);
  double lower=a.mode=="inspect"&&Math.Abs(a.x-a.goal)<Span(a)*.46+3&&a.dir*(a.goal-a.x)>0?.83:
   a.mode=="excavate"?.77+.19*Math.Sin(left*8):a.mode=="chew"?.42*Clamp(left/2.9):0;
  if(a.mode!="feed")a.graze=Approach(a.graze,a.mode=="eat"||a.mode=="drink"?1:lower,dt);
 }
 // Use final ground displacement, including the step an animal takes to
 // clear a neighbour. Cancel alternating subpixel nudges before posing.
 void FinishStride(Animal a,double dt){
  double net=a.x-a.walkOrigin;
  a.walkOrigin=a.x;
  if(a.mode=="dead"||a.age<0||a.altitude>.035||Math.Abs(net)>Math.Max(5,dt*100)){
   a.shiftCarry=a.walkDelta=0;return;
  }
  if(a.walkDelta==0&&Math.Abs(net)<.2){
   a.shiftCarry+=net;
   if(Math.Abs(a.shiftCarry)<.2)net=0;
   else{net=a.shiftCarry;a.shiftCarry=0;}
  }else a.shiftCarry=0;
  double travel=Math.Abs(net);
  double speed=travel/dt;
  double active=travel>1e-7?1:0;
  a.motion=Approach(a.motion,active,dt*(active>0?9:5));
  a.legSpeed=Approach(a.legSpeed,Clamp(speed/22),dt*1.7);
  if(travel>0){
   double before=a.stride;
   AdvanceStride(a,net*a.dir);MarkStep(a,before);
  }
  a.walkDelta=0;
 }
 void Shift(Animal a,double delta,double dt){
  a.x=Math.Max(1,Math.Min(w-1,a.x+delta));
 }
 void SpaceAnimals(double dt){
  if(episode==1||episode==2||episode==4)return;
  for(int j=0;j<animals.Count;j++){
   var a=animals[j];if(a.age<0||a.mode=="dead")continue;
   for(int k=0;k<j;k++){
    var b=animals[k];if(Math.Abs(a.altitude-b.altitude)>.26||a.lane!=b.lane||b.age<0||b.mode=="dead")continue;
    double gap=b.x-a.x;
    double target=(Span(a)+Span(b))*.324;
    double overlap=target-Math.Abs(gap);
    if(a.mode=="lock"&&a.target==b||b.mode=="lock"&&b.target==a)continue;
    if(overlap<=0)continue;
    double delta=Math.Min(12*dt,overlap*.5)*(gap<0?-1:1);
    if(a.x>=0&&a.x<=w&&b.x>=0&&b.x<=w){
     bool fixedA=a.mode=="sleep"||a.mode=="eat"||a.mode=="feed";
     bool fixedB=b.mode=="sleep"||b.mode=="eat"||b.mode=="feed";
     if(fixedA||fixedB){
      if(fixedA&&fixedB&&!(a.mode=="sleep"&&b.mode=="sleep")&&Math.Abs(gap)<target*.67){
       var wake=a.age<b.age?a:b;
       wake.pending=(wake==a?-1:1)*(gap>=0?1:-1);
       wake.Act("walk",time+2.6);
      }
      if(!fixedB)Shift(b,delta,dt);
      if(!fixedA)Shift(a,-delta,dt);
      continue;
     }
     double moved=a.x-Math.Max(1,Math.Min(w-1,a.x-delta));
     double prev=b.x;Shift(b,2*delta-moved,dt);
     Shift(a,b.x-prev-2*delta,dt);
    }
   }
  }
 }
 void Refuge(Animal a,double dt){
  int index=0,total=0;
  int side=a.x<w*.5?-1:1;
  foreach(var b in animals){
   if(b.lane!=a.lane||b.mode=="dead"||(b.x<w*.5?-1:1)!=side)continue;
   if(Math.Abs(b.x-w*.5)>Math.Abs(a.x-w*.5))index++;
   total++;
  }
  double target=w*(.055+.33*(index+.5)/Math.Max(1,total));
  target=Math.Max(target,Math.Min(w*.25,Span(a)*.42));
  if(side>0)target=w-target;
  double gap=target-a.x;
  // A neighbour passing the refuge must not make us run back at the cone.
  if(gap*side<=3){
   a.Act("rest",time+1);a.motion=0;a.velocity=0;a.pending=0;
   a.crouch=Approach(a.crouch,.48,dt*1.7);
  }else{
   a.dir=gap>0?1:-1;
   a.Act("run",time+.3);
   Move(a,Math.Min(21,Math.Abs(gap)*1.5),dt);
  }
 }
}
