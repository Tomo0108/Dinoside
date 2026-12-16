using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;

class Fossil {
 public string name,cc,bed,region,plate;
#if PAINT
 public object cachedSkin;
#endif
 public double lat,lon;
 public bool mapped;
 public int kind,seed,index;
 public bool meat;
 public double old,young;
 public bool marine;
 public double fieldWidth;
 public Fossil(string species,string formation,string country){
  marine=true;name=species;index=-1;cc=country;bed=formation;
 }
 public Fossil(string line) {
  string[] s=line.Split('\t');
  name=s[0]; kind=int.Parse(s[1]); meat=s[2]=="1";
  old=double.Parse(s[3],CultureInfo.InvariantCulture);young=double.Parse(s[4],CultureInfo.InvariantCulture);
  cc=s[5]; bed=s[6]; region=s[7];plate=s[9];
  if(!double.TryParse(s[10],NumberStyles.Float,CultureInfo.InvariantCulture,out lat))lat=40;
  mapped=s[10]!=""&&s[11]!="";
  double.TryParse(s[11],NumberStyles.Float,CultureInfo.InvariantCulture,out lon);
  foreach(char c in name)seed=unchecked(seed*31+c)&0x7fffffff;
 }
}
partial class Animal {
 public Fossil f;
 public double burningUntil;
 public double motion,stride,crouch,graze;
 public double altitude,x,age,life,energy=1,hp=1,until,attack,phase;
 public int dir,lane;
 public string mode="walk";
 public Animal target,parent;
 public double size {get{return Math.Min(1,.34+age/65);}}
 public void CheckDiet(double now){
  if(!f.meat&&(mode=="hunt"||mode=="feed"||mode=="fish"||mode=="raid")){
   graze=0;Act("look",now+1.2);
  }
 }
 public void Act(string action,double end){mode=action;until=end;target=null;}
}
partial class World {
 public int w,h,bands,bh;
 public double time,ma,day,storm,fire,fx,elapsed;
 public int fireLane;
 public SimulationRandom rng;
 public List<Animal> animals=new List<Animal>();
 public List<Fossil> pool;
 public Fossil site;
 static List<string[]> flora=new List<string[]>();
 static List<Fossil> db=new List<Fossil>();
 double weatherAt,arrival;
 double[] regrow;
 public int births,deaths,fights,storms,fires;
 public World(int width,int height,int seed){
  w=width;h=height;bands=h>w?4:1;bh=h/bands;
  rng=new SimulationRandom(seed);
  if(db.Count==0)using(var r=new StreamReader(typeof(World).Assembly.GetManifestResourceStream("species.tsv"))){
   while(!r.EndOfStream)db.Add(new Fossil(r.ReadLine()){index=db.Count});
  }
  if(flora.Count==0)using(var r=new StreamReader(typeof(World).Assembly.GetManifestResourceStream("flora.tsv"))){
   while(!r.EndOfStream)flora.Add(r.ReadLine().Split('\t'));
  }
  pixels=new int[w*h];bg=new int[w*h];bitmap=new Bitmap(w,h,PixelFormat.Format32bppRgb);
  Scene(db.First(f=>f.name=="Stegosaurus stenops"&&f.bed=="Morrison"&&f.old>=150&&f.young<=150),150);
 }
 public int capacity{get{
  // Each vertical shelf has its own usable width. Ford herds use ArrangeHerd.
  int spacing=Delta?132:100;
  return bands*Math.Max(bands>1?2:3,w/spacing);
 }}
 double R(){return rng.NextDouble();}
 void Scene(Fossil record,double date,bool rainforest=false,bool touring=false){
  jungle=rainforest;
  eggTaken=false;westBoost=eastBoost=0;dayOffset=0;lastRain=-100;site=record;ma=date;day=.32;elapsed=0;storm=fire=0;weatherAt=44+R()*26;arrival=8;
  pool=db.Where(f=>f.old>=ma&&f.young<=ma&&f.cc==site.cc&&(site.plate==""||f.plate==site.plate)&&(site.bed!=""?f.bed==site.bed:f.region==site.region)).GroupBy(f=>f.name).Select(g=>g.First()).ToList();
  if(pool.Count<5&&site.mapped&&site.plate!=""){
   var local=db.Where(f=>f.mapped&&f.old>=ma&&f.young<=ma&&f.plate==site.plate&&
    Math.Pow(f.lat-site.lat,2)+Math.Pow((f.lon-site.lon)*Math.Cos(site.lat*Math.PI/180),2)<=16);
   pool=pool.Concat(local).GroupBy(f=>f.name).Select(g=>g.First()).ToList();
  }
  animals.Clear();
  for(int i=0;i<capacity;i++){
   int lane=i%bands*3+(i/bands+i%bands)%3;
   Animal a=Spawn(lane,false);
   if(time>0&&i==1)a.f=site;
   a.x=w*((i/bands+.48+R()*.18)/(capacity/bands));
   if(time==0){
    int[] lineup={8,0,8,10,7,16,8,1,9,22,0,7,8,11,8,7,0,16};
    Fossil pick=pool.FirstOrDefault(f=>f.kind==lineup[i%lineup.Length]);
    if(pick!=null)a.f=pick;
    a.age=48+R()*48; a.dir=i%5<3?1:-1;
    if(i%7==3)a.age=12;
    if(i==1&&bands==1)a.lane=2;
    if(i==2&&bands==1)a.lane=0;
    if(i==3&&bands==1){a.lane=2;a.age=88;}
    if(bands>1){
     int[] kinds={8,8,0,7,10,16,9,1,7,8,8,11};
     a.f=pool.FirstOrDefault(f=>f.kind==kinds[i%12])??a.f;
     a.lane=(i%bands)*3+(i/bands==1?2:0);
     a.age=i/bands!=1?35:75;
    }
    if(i==13&&bands==1)a.lane=0;
   }
  }
  if(touring){
   // Keep the selected species visible even when skipping ahead at time zero.
   animals[1].f=site;
   animals[1].age=65;
   var present=new Dictionary<string,int>();present[site.name]=1;
   var alternatives=pool.Where(f=>!records.ContainsKey(f.name)&&f.name!=site.name)
    .OrderBy(f=>R()).ToList();
   foreach(var a in animals){
    if(a==animals[1])continue;
    // Plant eaters may stay together as a small herd; hunters keep apart.
    int n;present.TryGetValue(a.f.name,out n);
    if(n<(a.f.meat?1:HerdSize)){present[a.f.name]=n+1;continue;}
    var other=alternatives.FirstOrDefault(f=>f.meat==a.f.meat&&!present.ContainsKey(f.name));
    if(other!=null){a.f=other;present[other.name]=1;}
   }
  }
  // A local family at the start of a wide terrestrial scene.
  if(episode==0&&!Delta&&bands==1&&animals.Count>=9&&time>0&&R()<.41){
   var native=animals.Skip(2).FirstOrDefault(z=>!z.f.meat&&Span(z)<w*.14);
   if(native!=null){
    int start=Math.Min(animals.Count-4,animals.Count/2);
    for(int j=0;j<4;j++){
     var member=animals[start+j];member.f=native.f;
     member.age=j==1?22:55+j*7;member.until=time+5;
     member.dir=-1;member.lane=(j+1)%3;
    }
   }
  }
  SettlePopulation((touring||time>0)&&animals.Count>1?animals[1]:null);
  foreach(var a in animals){
   double radius=Span(a)*.52;
   a.x=Math.Max(radius,Math.Min(w-radius,a.x));
  }
  if(Delta)StockDelta();
  plants=flora.Where(s=>s[0]==site.cc&&s[1]==site.bed&&double.Parse(s[2],CultureInfo.InvariantCulture)>=ma&&double.Parse(s[3],CultureInfo.InvariantCulture)<=ma).Select(s=>s[4]).Distinct().ToArray();
  Build();
 }
 public int Verify(){
  episode=0;int count=0;
  foreach(var f in db.GroupBy(x=>x.kind).Select(g=>g.First())){
   Scene(f,(f.old+f.young)*.5);
   if(pool.Count==0||!animals.Any(a=>a.f==f))throw new Exception(f.name);
   Frame();count++;
  }
  return count;
 }
 // Each name has one chance, irrespective of the number of fossil records.
 static Fossil[][] speciesSites;
 void RandomSite(){
  if(speciesSites==null)speciesSites=db.GroupBy(row=>row.name).Select(g=>g.ToArray()).ToArray();
  var choices=speciesSites.Where(g=>!records.ContainsKey(g[0].name)).ToArray();
  if(choices.Length==0)choices=speciesSites;
  var sites=choices[rng.Next(choices.Length)];
  var f=sites[rng.Next(sites.Length)];
  Scene(f,(f.old+f.young)*.5,touring:true);
 }
 public static void CheckTour(){
  var s=new World(600,148,117);
  int stops=0,total=db.Select(f=>f.name).Distinct().Count();
  using(var log=new StreamWriter("tour.txt")){
   while(s.records.Count<total){
    int before=s.records.Count;
    s.Begin(0);
    Require(!s.records.ContainsKey(s.site.name));
    Require(s.animals.All(a=>a.f.old>=s.ma&&a.f.young<=s.ma&&s.pool.Any(f=>f.name==a.f.name)));
    s.Survey();
    Require(s.records.ContainsKey(s.site.name)&&s.records.Count>before);
    s.time++;
    if(++stops%100==0){log.WriteLine(stops+" "+s.records.Count);log.Flush();}
   }
   s.Begin(0);s.Survey();
   Require(s.Seen().Count(d=>!d.f.marine)==total);
   log.WriteLine("OK: "+total+" species in "+stops+" land stops");
   s=new World(960,148,43);
   s.calm=true;
   var painted=new Dictionary<string,string>();
   var probe=new int[s.w*s.h];
   for(stops=0;s.records.Count<total&&stops<total*5;stops++){
    s.Next();s.Step(1);
    s.Frame();
    // Replay each live actor at its actual position on black, excluding the ground shadow.
    // This also detects transparent, clipped or missing sprites that Survey alone cannot.
    var screen=s.p;
    s.p=probe;
    foreach(var a in s.animals){
     if(a.age<0||a.mode=="dead"||painted.ContainsKey(a.f.name))continue;
     Array.Clear(probe,0,probe.Length);
     int floor=s.Floor(a.lane);
     s.DrawBody(a,floor);
     if(Array.FindIndex(probe,0,Math.Min(probe.Length,Math.Max(0,floor-4)*s.w),c=>c!=0)<0)continue;
     var skin=s.GetSkin(a.f);
     painted.Add(a.f.name,atlasIndex[a.f.kind]+"\t"+(skin.plateName??"custom"));
    }
    s.p=screen;
   }
   var missing=db.Select(f=>f.name).Distinct().Except(painted.Keys).ToArray();
   log.WriteLine("Sprites: "+painted.Count+" species. Missing: "+String.Join(", ",missing));
   log.WriteLine("Unique plates: "+painted.Values.Distinct().Count());
   File.WriteAllLines("field-species.tsv",painted.OrderBy(pair=>pair.Key).Select(pair=>pair.Key+"\t"+pair.Value));
   Require(missing.Length==0);
   Require(atlasIndex.All(id=>painted.Values.Any(k=>k.StartsWith(id+"\t"))));
   Require(painted.ContainsKey("Archaeopteryx lithographica")&&s.elasmosaurusSeen);
   Require(s.Seen().Count(d=>!d.f.marine)==total);
   foreach(var d in s.records.Values)Require(s.GetSkin(d.f).data.Any(pixel=>pixel!=0));
   log.WriteLine("OK: "+total+" species in "+stops+" mixed stops, all sprites nonempty");
  }
 }
 Animal Spawn(int lane,bool edge){
  Fossil f=PickSpecies(edge);
  var a=new Animal{id=++serial,f=f,dir=R()<.5?1:-1,lane=lane,phase=R()*8,life=125+R()*165,until=time+R()*7};
  a.age=SpawnAge(f,edge);
  a.x=edge?(a.dir==1?-12:w+12):w*R();
  animals.Add(a);return a;
 }
 public void Step(double dt){
  elapsed+=dt;time+=dt;
  if(elapsed>=Duration&&!Resident&&fire<=0)Advance();
  if((int)(time-dt)!=(int)time)Survey();
  AirStep(dt);
  if(episode==1){Swim(dt);return;}
  if(episode==4){AdvanceFord(dt);return;}
  // Advance the saved solar phase independently of behaviour and weather timers.
  if(elapsed>0)day=(day+dt/(episode==2?300:DaySeconds))%1;
  if(!calm&&episode==0&&elapsed>weatherAt&&(Resident||elapsed<Duration-2)){
   double draw=R()*100;
   double fireChance=CanBurn?odds[(int)Event.Fire]:0;
   if(draw<fireChance){westBoost=eastBoost=0;fire=FireLife;fireLane=rng.Next(bands);fx=R()*(w-1);fires++;}
   else if(draw<fireChance+odds[(int)Event.Storm]){stormLength=storm=15+R()*16;storms++;}
   weatherAt=elapsed+44+R()*40;
  }
  if(storm>0&&storm<=dt)lastRain=time;
  storm=Math.Max(0,storm-dt);fire=Math.Max(0,fire-dt);Spread(dt);Burn();
  if(elapsed>arrival){
   if(animals.Count<capacity)Arrive();
   arrival=elapsed+4+R()*8;
  }
  Encounters(dt);Gather(dt);QuietMoments(dt);
  for(int i=animals.Count-1;i>=0;i--){
   var a=animals[i];
   if(a.mode=="dead"){a.crouch=Math.Min(1,a.crouch+dt*2);a.motion=0;if(time>a.until){animals.RemoveAt(i);foreach(var survivor in animals){if(survivor.parent==a)survivor.parent=null;if(survivor.target==a)survivor.target=null;}}continue;}
   a.walkOrigin=a.x;a.walkDelta=0;
   a.age+=dt;
   if(a.age>a.life||a.hp<=0){a.Act("dead",time+(episode==0&&!calm?28:12));deaths++;continue;}
   if(a.age<0)continue;
   if(a.age<dt&&!WetField)Hatch(a);
   if(a.facing==0)a.facing=a.dir;
   a.CheckDiet(time);
   if(StageAction(a,dt))continue;
   a.energy=Math.Max(0,a.energy-dt*.012);
   if(a.mode=="glide"&&BirdTrip(a,dt))continue;
   AlertResponse(a);
   if(Escape(a,dt))continue;
   if((a.mode=="sleep"||a.mode=="roost")&&day>.25&&day<.35&&day>.25+.052*Rand(a.id))a.Act("look",time+1.6);
   if(BirdTrip(a,dt))continue;
   if(HabitatAction(a,dt))continue;
   if(Social(a,dt))continue;
   if(FamilyAction(a,dt))continue;
   if(a.mode=="eat"&&!a.f.meat){
    if(High(a)&&(!CrownTarget(a)||Math.Abs(Math.Abs(a.goal-a.x)-Reach(a))>5||a.dir*(a.goal-a.x)<=0)){
     a.Act("look",time+1);a.graze=0;Move(a,0,dt);continue;
    }
    if(!High(a)&&(NearRemains(a,a.goal)||NearRemains(a,a.x+a.dir*Span(a)*.46))){
     a.Act("look",time+1.2);a.graze=0;Move(a,0,dt);continue;
    }
    int spot=High(a)?Crown(a.lane,(int)a.goal):Patch(a.lane,(int)a.goal);
    if(a.until-time<.6){
     regrow[spot]=time+35;
     if(High(a))regrow[Crown(a.lane,(int)a.goal-a.dir*4)]=time+35;
    }
   }
   if(a.until<=time&&a.mode!="hunt"&&Ready(a)&&CanHunt(a)&&a.energy<.9)SeekPrey(a);
   if(a.until<=time){
    if(HabitatChoice(a)){HabitatAction(a,dt);continue;}
    bool turn=R()<.3;
    if(Delta&&a.f.meat&&a.f.kind==13&&a.age>12&&fire<=0&&day>.26&&day<.72&&storm<=0&&a.mode!="fish"&&R()<.63){a.Act("fish",time+7);Move(a,0,dt);continue;}
    if(Scavenge(a)){Move(a,0,dt);continue;}
    if(turn)a.dir*=-1;
    if(storm>0&&R()<.48)a.Act("rest",time+4+R()*5);
    else if(CanNest(a)){
     var baby=Spawn(a.lane,false);baby.f=a.f;baby.age=-6;baby.Link(a);baby.x=Math.Max(6,Math.Min(w-6,a.x+(a.x<w/2?1:-1)*Span(a)*.42));baby.until=time+9;
     a.Act("rest",time+7);
    }
    else if(!Delta&&storm<=0&&(day>.73||day<.20?R()<.61:day>.39&&day<.63&&a.energy<.45&&R()<.075))Bedtime(a);
    else if(a.age<35&&a.parent!=null&&a.parent.mode!="dead"&&a.parent.lane/3==a.lane/3){
     a.Act("follow",time+4);a.target=a.parent;
    }
    else if(a.age<42&&day>.26&&day<.7&&fire<=0&&storm<=0&&R()<.39)a.Act("play",time+3.6);
    else if(Delta&&!a.f.meat&&!High(a)&&R()<.35)a.Act("drink",time+3.7);
    else if(High(a)&&episode==0&&R()<.71){if(!SeekCrown(a))a.Act("walk",time+4);}
    else if(R()<.13)a.Act("look",time+3+R()*2);
    else if(!a.f.meat&&R()<.13)a.Act("rest",time+4.5);
    else if(!Delta&&!a.f.meat&&(R()<.48||a.energy<.38)){if(!SeekPlants(a))a.Act("walk",time+4);}
    else a.Act(R()<.2?"rest":"walk",time+3+R()*8);
   }
   if(a.mode=="hunt"&&(a.target==null||!CanHunt(a)))a.Act("look",time+1.25);
   double speed=0;
   if(a.mode=="forage")speed=ApproachPlants(a);
   else if(a.mode=="follow"&&a.target!=null){
    double gap=a.target.x-a.x;
    if(Math.Abs(gap)>Span(a.target)*.49){a.dir=gap>0?1:-1;speed=Math.Min(10.5,2.5+(Math.Abs(gap)-Span(a.target)*.49)*.46);}
   }
   else if(a.mode=="hunt"&&a.target!=null){
    var b=a.target;a.dir=a.x<b.x?1:-1;
    if(b.mode!="dead"&&Math.Abs(b.x-a.x)<80)Alarm(a,b);
    if(b.mode=="dead"||!animals.Contains(b)){if(!Scavenge(a))a.Act("look",time+1);}
    else if(b.altitude>.2||a.lane/3!=b.lane/3)a.Act("look",time+1);
    else if(Math.Abs(a.x-b.x)<(Span(a)+Span(b))*.36&&a.facing==a.dir){
     if(time>a.attack){
      fights++;a.attack=time+1.12;
      if(b.mode=="warn"){a.Act("run",time+2);a.pending=-a.dir;a.hp-=.13;}
      else {b.hp-=Span(a)>Span(b)*1.4?.58:.34;a.hp-=.04;b.pending=a.dir;b.Act("run",time+2);
       if(b.hp<=0){
        b.Act("dead",time+28);deaths++;a.Act("feed",time+12);a.target=b;
       }}
     }
    }else speed=Math.Abs(a.x-b.x)>105?16:25;
   }else if(a.mode=="walk")speed=WalkSpeed(a);
   else if(a.mode=="run")speed=18;
   else if(a.mode=="play")speed=11;
   else if(a.mode=="eat"||a.mode=="sleep")a.energy=Math.Min(1,a.energy+.15*dt);
   Move(a,speed,dt);
  }
  SpaceAnimals(dt);
  foreach(var a in animals){
   if(episode==2&&(a==mother||a==visitor||a.parent==mother&&mother!=null))continue;
   FinishStride(a,dt);
  }
 }
}
