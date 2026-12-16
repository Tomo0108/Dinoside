using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
partial class Animal {
 public double alertAt,alarmUntil,force;
}
partial class World {
 public int meals,alarms;
 bool CanHunt(Animal a){
  return !calm&&a.f.meat&&a.age>=30&&storm<=0&&fire<=0&&a.burningUntil<=time&&a.altitude<.12&&a.hp>.16&&a!=visitor;
 }
 bool SeekPrey(Animal a){
  double hunger=Clamp((.9-a.energy)*1.65);
  if(R()*100>=odds[(int)Event.Hunt]*(1.7+3.1*hunger))return false;
  if(Scavenge(a))return true;
  Animal prey=null;double range=182+78*hunger;
  foreach(var b in animals)if(Huntable(a,b)){
   double distance=Math.Abs(a.x-b.x);
   if(a.f.name=="Gorgosaurus libratus"&&a.age<50)distance+=Math.Max(0,Span(b)-Span(a)*.48)*1.4;
   if(distance<range){prey=b;range=distance;}
  }
  if(prey==null)return false;
  a.Act("hunt",time+9+range/42);a.target=prey;return true;
 }
 bool Huntable(Animal a,Animal b){
  return b!=a&&b!=mother&&b!=visitor&&(mother==null||b.parent!=mother)&&!b.f.meat&&b.age>0&&
   b.mode!="dead"&&b.hp>0&&b.lane/3==a.lane/3&&b.altitude<.12&&Span(b)<=Span(a)*1.24&&b.x>=0&&b.x<=w;
 }
 bool CanNest(Animal adult){
  if(WetField||fire>0||storm>0||adult.altitude>.05||adult.alarmUntil>time||adult.mode=="run"||adult.mode=="hunt")return false;
  if(episode==2||adult.age<=50||animals.Count>=capacity+Math.Max(1,capacity/8)||adult.energy<.19&&!adult.f.meat)return false;
  if(animals.Any(a=>a.parent==adult&&a.age<28))return false;
  int n=animals.Count(a=>a.f.name==adult.f.name&&a.mode!="dead");
  int limit=Math.Max(3,(int)Math.Ceiling(capacity*1.25/Math.Min(4,pool.Count)));
  if(n>=limit)return false;
  // A hunter raises young only while the land can still feed one more mouth.
  if(adult.f.meat&&PredatorLoad(null)+PredatorWeight(adult.f)*.5>PredatorQuota+.5)return false;
  return R()<(adult.f.meat?.04:.096);
 }
 void Arrive(){
  // Without plant eaters only a few hunters or fliers pass through.
  if(episode==0&&!HasPrey&&PredatorLoad(null)>=PredatorQuota)return;
  int lane=Enumerable.Range(0,bands*3).OrderBy(i=>animals.Count(a=>a.lane==i)+R()*.65).First();
  var newcomer=Spawn(lane,true);
  if(episode!=0)return;
  newcomer.Act("walk",time+6);
  // A grown plant eater sometimes walks in with its young close behind.
  if(!newcomer.f.meat&&newcomer.age>=50&&animals.Count<capacity&&R()<.3){
   var young=Spawn(lane,true);
   young.f=newcomer.f;young.age=10+R()*16;young.Link(newcomer);
   young.dir=newcomer.dir;young.x=newcomer.x-newcomer.dir*Math.Max(10,Span(newcomer)*.55);
   young.Act("follow",time+4);young.target=newcomer;
  }
 }

 // Population. Spawn picks species and age; SettlePopulation checks a freshly stocked scene.
 // Fossil assemblages hold about one large predator for every ten animals, so hunters are
 // budgeted by size: a large one uses the whole share, small ones a half or a quarter.
 const int HerdSize=3;
 static double PredatorWeight(Fossil f){
  if(!f.meat)return 0;
  double meters=BodySize.Of(f).length;
  return meters>=6.5?1:meters>=2?.5:.25;
 }
 bool HasPrey{get{return pool.Any(f=>!f.meat);}}
 double PredatorQuota{get{return Math.Max(1,(capacity+5)/12);}}
 double PredatorLoad(Animal skip){
  double load=0;
  foreach(var a in animals)
   if(a!=skip&&a.f!=null&&a.f.meat&&a.mode!="dead")load+=PredatorWeight(a.f)*(a.age<30?.5:1);
  return load;
 }
 int Living(string name){
  int n=0;
  foreach(var a in animals)if(a.f!=null&&a.f.name==name&&a.mode!="dead")n++;
  return n;
 }
 Fossil HerdOrNew(List<Fossil> prey){
  // Plant eaters usually join others of their kind, up to a small herd.
  if(R()<.45){
   var herds=prey.Where(f=>{int n=Living(f.name);return n>0&&n<HerdSize+1;}).ToList();
   if(herds.Count>0)return herds[rng.Next(herds.Count)];
  }
  return prey.OrderBy(f=>Living(f.name)+R()*1.15).First();
 }
 Fossil PickSpecies(bool edge){
  var prey=pool.Where(f=>!f.meat).ToList();
  if(prey.Count==0)return pool[rng.Next(pool.Count)];
  double room=PredatorQuota-PredatorLoad(null);
  if(R()<(edge?.3:.22)){
   var hunters=pool.Where(f=>f.meat&&PredatorWeight(f)<=room+1e-9).ToList();
   if(hunters.Count>0)return hunters.OrderBy(f=>2*Living(f.name)+R()*1.5).First();
  }
  return HerdOrNew(prey);
 }
 double SpawnAge(Fossil f,bool edge){
  // Walk-ins are independent subadults and adults; youngsters arrive only with a parent.
  if(edge)return 34+R()*72;
  double u=R();
  if(f.meat)return u<.15?30+R()*14:46+R()*62;
  return u<.22?8+R()*22:u<.36?30+R()*14:46+R()*62;
 }
 void SettlePopulation(Animal keep){
  var prey=pool.Where(f=>!f.meat).ToList();
  double quota=PredatorQuota,load=0;
  var hunters=animals.Where(a=>a.f.meat&&a.mode!="dead").OrderBy(a=>a==keep?0:1).ThenBy(a=>R()).ToList();
  foreach(var a in hunters){
   double weight=PredatorWeight(a.f)*(a.age<30?.5:1);
   if(a==keep||load+weight<=quota+1e-9){load+=weight;continue;}
   if(prey.Count>0){a.f=HerdOrNew(prey);continue;}
   animals.Remove(a);
   foreach(var b in animals){if(b.parent==a)b.parent=null;if(b.target==a)b.target=null;}
  }
  // A young plant eater stays near an adult of its kind; with none present it is grown.
  foreach(var a in animals){
   if(a.age<0||a.age>=30||a.parent!=null||a.mode=="dead"||a.f.meat)continue;
   Animal best=null;double gap=double.MaxValue;
   foreach(var b in animals){
    if(b==a||b.f.name!=a.f.name||b.age<50||b.parent!=null||b.mode=="dead"||b.lane/3!=a.lane/3)continue;
    double d=Math.Abs(b.x-a.x);
    if(d<gap){gap=d;best=b;}
   }
   if(best==null){a.age=30+R()*16;continue;}
   a.Link(best);a.lane=best.lane;a.dir=best.dir;
   a.x=best.x-best.dir*Math.Max(10,Span(best)*.55);
  }
 }
 public static void CheckEcology(){
  using(var log=new StreamWriter("ecology.txt")){
   log.AutoFlush=true;
   try{
    // Uniformity of the simulation generator: 20 bins, 200000 draws (chi-square, 19 d.f.).
    var g=new SimulationRandom(Environment.TickCount);
    var bins=new int[20];
    for(int i=0;i<200000;i++)bins[g.Next(20)]++;
    double chi=bins.Sum(n=>(n-10000.0)*(n-10000.0)/10000);
    log.WriteLine("generator chi-square {0:F1} (99.9% limit 43.8)",chi);
    Require(chi<43.8);
    foreach(var size in new[]{new[]{960,148},new[]{1920,148},new[]{3840,148},new[]{210,650}}){
     var s=new World(size[0],size[1],2026+size[0]);
     var histogram=new int[8];int scenes=0,orphans=0,hunters=0,total=0;
     var species=new HashSet<string>();
     for(int k=0;k<300;k++){
      s.time=1+k;s.Begin(0);
      if(s.Delta)continue;
      scenes++;
      int big=s.animals.Count(a=>a.f.meat&&PredatorWeight(a.f)>=1&&a.age>=46);
      histogram[Math.Min(7,big)]++;
      hunters+=s.animals.Count(a=>a.f.meat);total+=s.animals.Count;
      orphans+=s.animals.Count(a=>!a.f.meat&&a.age>=0&&a.age<30&&a.parent==null);
      foreach(var a in s.animals)species.Add(a.f.name);
      Require(s.PredatorLoad(null)<=s.PredatorQuota+1e-6);
     }
     Require(orphans==0);
     log.WriteLine("{0}x{1}: capacity {2}, predator share {3:P1}, large adult predators at scene start {4}, distinct species {5}",
      size[0],size[1],s.capacity,hunters/(double)Math.Max(1,total),
      String.Join(" ",histogram.Select((n,i)=>i+":"+n)),species.Count);
     // One hour in a resident scene: births, arrivals and deaths must keep the balance.
     s.focus=0;s.time=1;s.Begin(0);
     while(s.Delta||!s.HasPrey||!s.pool.Any(f=>f.meat)){s.time++;s.Begin(0);}
     double peak=0,quota=s.PredatorQuota;int peakBig=0;
     for(int i=0;i<36000;i++){
      s.Step(.1);
      peak=Math.Max(peak,s.PredatorLoad(null));
      peakBig=Math.Max(peakBig,s.animals.Count(a=>a.mode!="dead"&&a.f.meat&&PredatorWeight(a.f)>=1&&a.age>=46));
     }
     log.WriteLine("  1 hour at {0}: quota {1}, peak predator load {2:F2}, peak large adult predators {3}, births {4}, deaths {5}",
      s.site.bed,quota,peak,peakBig,s.births,s.deaths);
     Require(peak<=quota+1.01);
    }
    log.WriteLine("PASS");
   }catch(Exception e){log.WriteLine("FAIL "+e);Environment.ExitCode=1;}
  }
 }

 // Shared eating patches can recover independently of the render frame rate.
 int Patch(int lane,int x){return lane/3*3*w+Math.Max(0,Math.Min(w-1,x));}
 int Mouth(Animal a){
  return (int)Math.Round(a.x+a.dir*Span(a)*.46);
 }
 bool NearRemains(Animal a,double x){
  foreach(var b in animals)
   if(b.mode=="dead"&&b.lane/3==a.lane/3&&Math.Abs(b.x-x)<Math.Max(15,Span(b)*.40)+9)return true;
  return false;
 }
 bool SeekPlants(Animal a){
  if(High(a))return SeekCrown(a);
  double best=double.MaxValue;
  int place=-1,heading=a.dir;
  double reach=Span(a)*.46;
  for(int x=6;x<w;x+=13){
   if(regrow[Patch(a.lane,x)]>time+5)continue;
   double distance=Math.Abs(x-a.x);
   int sign=x>=a.x?1:-1;
   double score=Math.Abs(distance-reach)+(sign==a.dir?0:18)+PlantCost(a,x);
   if(score>=best||distance<reach-5||distance>reach+75)continue;
   if(FireGap(a.lane/3,x)<42||NearRemains(a,x))continue;
   place=x;heading=sign;best=score;
  }
  if(place<0)return false;
  a.goal=place;a.dir=heading;
  a.Act("forage",time+6+best/4.8);return true;
 }
 double ApproachPlants(Animal a){
  if(High(a))return ToCrown(a);
  if(regrow[Patch(a.lane,(int)a.goal)]>time+5||NearRemains(a,a.goal)){a.Act("look",time+1);return 0;}
  int direction=a.goal>=a.x?1:-1;
  a.dir=direction;
  double left=Math.Abs(a.goal-a.x)-Span(a)*.46;
  if(left<2&&a.facing==direction){
   a.Act("eat",time+3.2+R()*2.7);meals++;return 0;
  }
  return Math.Min(6,Math.Max(0,left*.86));
 }
 void Alarm(Animal predator,Animal prey){
  if(prey.f.meat||prey.alarmUntil>time||prey.mode=="dead")return;
  alarms++;
  foreach(var other in animals){
   if(other.f.meat||other.lane/3!=prey.lane/3||other.mode=="dead"||other.age<0||
    Math.Abs(other.x-prey.x)>88||other==mother||other.parent!=null&&other.parent==mother)continue;
   double delay=Math.Abs(other.x-prey.x)/115;
   other.alertAt=time+delay+.18;other.alarmUntil=other.alertAt+2.6+R()*1.5;
   other.force=other.x>predator.x?1:-1;
  }
 }
 void AlertResponse(Animal a){
  if(a.alarmUntil<=time||a.mode=="run")return;
  if(a.alertAt>time)a.Act("look",a.alertAt);
  else if(a.age>48&&(a.f.kind==0||a.f.kind==1||a.f.kind==2)){
   a.pending=-(int)a.force;a.Act("warn",a.alarmUntil);
  }else{
   a.pending=(int)a.force;a.Act("run",a.alarmUntil);
  }
 }

}
