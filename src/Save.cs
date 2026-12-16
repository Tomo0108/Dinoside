using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

// The simulation stream can be restored independently from decorative noise.
sealed class SimulationRandom {
 public uint state;
 public SimulationRandom(int seed){state=seed==0?7919u:(uint)seed;}
 public double NextDouble(){
  uint x=state;x^=x<<13;x^=x>>17;x^=x<<5;state=x;
  return x/4294967296.0;
 }
 public int Next(int max){return (int)(NextDouble()*max);}
}
partial class World {
 const int version=507;
 public static readonly string saveFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"autosave.dino");
 public bool backupUsed,saveFailed;
 static byte[] catalogHash;
 static byte[] CatalogHash(){
  if(catalogHash==null)using(var s=typeof(World).Assembly.GetManifestResourceStream("species.tsv"))
   using(var sha=SHA256.Create())catalogHash=sha.ComputeHash(s);
  return catalogHash;
 }
 byte[] Encode(){
  using(var data=new MemoryStream())using(var b=new BinaryWriter(data)){
   b.Write(version);b.Write(CatalogHash());
   b.Write(w);b.Write(h);b.Write(rng.state);b.Write(site.index);
   foreach(int v in new[]{Current,visit,hatched,fordLight,fordVisits,fireLane,births,deaths,fights,storms,fires,meals,alarms,serial})b.Write(v);
   foreach(double v in new[]{ma,time,elapsed,day,storm,fire,fx,weatherAt,arrival,lastRain,dayOffset})b.Write(v);
   b.Write(instantStart);
   b.Write(animals.Count);b.Write(animals.IndexOf(mother));b.Write(animals.IndexOf(visitor));
   foreach(var a in animals){
    foreach(int v in new[]{a.f.index,a.dir,a.lane,a.facing,a.pending,a.id,a.generation,a.parentId,animals.IndexOf(a.parent),animals.IndexOf(a.target)})b.Write(v);
    b.Write(a.mode);
    foreach(double v in new[]{a.motion,a.stride,a.crouch,a.graze,a.altitude,a.x,a.age,a.life,a.energy,a.hp,a.until,a.attack,a.phase,
      a.alertAt,a.alarmUntil,a.force,a.velocity,a.turned,a.goal,a.wait,a.legSpeed})b.Write(v);
   }
   foreach(var v in regrow)b.Write(v);
   if(episode==1)foreach(var fish in school){
    b.Write(fish.x);b.Write(fish.y);b.Write(fish.vx);b.Write(fish.vy);b.Write(fish.group);
   }
   WriteLog(b);
   b.Write(airTravel);b.Write(airSpeed);
   foreach(var actor in animals)b.Write(actor.burningUntil);
   b.Write(westBoost);b.Write(eastBoost);b.Write(eggTaken);b.Write(stormLength);b.Write(elasmosaurusSeen?1:0);
   foreach(var actor in animals)if(actor.mode=="dead"){
    b.Write(actor.biteDepth!=null);
    if(actor.biteDepth!=null)foreach(double depth in actor.biteDepth)b.Write(depth);
   }
   b.Flush();byte[] raw=data.ToArray();
   using(var sha=SHA256.Create())b.Write(sha.ComputeHash(raw));
   return data.ToArray();
  }
 }
 static void Require(bool ok){if(!ok)throw new InvalidDataException("Invalid Dinoside save");}
 static double Real(BinaryReader b){
  double v=b.ReadDouble();Require(Math.Abs(v)<1e12);return v;
 }
 static int Index(BinaryReader b,int limit){
  int v=b.ReadInt32();Require(v>=0&&v<limit);return v;
 }
 static World Decode(byte[] bytes){
  Require(bytes.Length>=100&&bytes.Length<=8388608);
  int size=bytes.Length-32;
  using(var sha=SHA256.Create())Require(sha.ComputeHash(bytes,0,size).SequenceEqual(bytes.Skip(size)));
  using(var data=new MemoryStream(bytes,0,size))using(var b=new BinaryReader(data)){
   int format=b.ReadInt32();Require((format>=501&&format<=version)&&CatalogHash().SequenceEqual(b.ReadBytes(32)));
   int width=b.ReadInt32(),height=b.ReadInt32();
   Require(width>=150&&height>=100&&width<=16384&&height<=16384&&(long)width*height<=6000000);
   var s=new World(width,height,42);
   try{s.ReadState(b);
    if(format>=502){
     s.airTravel=Real(b);s.airSpeed=Real(b);
     foreach(var actor in s.animals)actor.burningUntil=Real(b);
    }else s.airTravel=s.time;
    if(format>=503){s.westBoost=Real(b);s.eastBoost=Real(b);}
    if(format>=504)s.eggTaken=b.ReadBoolean();
    if(format>=505)s.stormLength=Real(b);
    // v506 bits 1 and 2 were scenery. Keep only the long-necked reptile sighting.
    if(format>=506)s.elasmosaurusSeen=(Index(b,8)&1)!=0;
    if(format>=507)foreach(var actor in s.animals)if(actor.mode=="dead"&&b.ReadBoolean()){
     actor.biteDepth=new double[BiteColumns];
     for(int i=0;i<BiteColumns;i++){
      double depth=Real(b);Require(depth>=0&&depth<=1);actor.biteDepth[i]=depth;
     }
    }
    Require(data.Position==size);
    if(s.WetField)s.animals.RemoveAll(a=>a.age<0);
    s.ClearWaterFire();
    return s;}
   catch{s.bitmap.Dispose();throw;}
  }
 }
 void ReadState(BinaryReader b){
  uint stream=b.ReadUInt32();Require(stream!=0);
  var record=db[Index(b,db.Count)];
  episode=Index(b,6);bool rainforest=episode==5;
  if(rainforest)episode=0;
  visit=Index(b,int.MaxValue);int eggs=Index(b,4);
  fordLight=Index(b,3);fordVisits=Index(b,int.MaxValue);fireLane=Index(b,bands);
  births=b.ReadInt32();deaths=b.ReadInt32();fights=b.ReadInt32();storms=b.ReadInt32();fires=b.ReadInt32();
  meals=b.ReadInt32();alarms=b.ReadInt32();int last=Index(b,int.MaxValue);
  double date=Real(b);Require(date>=66&&date<=235);
  if(episode!=1){
   Require(record.old>=date&&record.young<=date);
   Scene(record,date,rainforest);
  }else{site=record;ma=date;Build();SeaLife();}
  serial=last;hatched=eggs;
  time=Real(b);elapsed=Real(b);day=Real(b);storm=Real(b);fire=Real(b);fx=Real(b);weatherAt=Real(b);arrival=Real(b);lastRain=Real(b);dayOffset=Real(b);
  instantStart=b.ReadBoolean();
  int count=Index(b,4097),mom=b.ReadInt32(),guest=b.ReadInt32();
  animals.Clear();int[] parents=new int[count],targets=new int[count];
  for(int i=0;i<count;i++){
   var a=new Animal{f=db[Index(b,db.Count)],dir=b.ReadInt32(),lane=Index(b,bands*3),facing=b.ReadInt32(),pending=b.ReadInt32(),
    id=b.ReadInt32(),generation=b.ReadInt32(),parentId=b.ReadInt32()};
   parents[i]=b.ReadInt32();targets[i]=b.ReadInt32();a.mode=b.ReadString();if(a.mode=="dust")a.mode="rest";
   a.motion=Real(b);a.stride=Real(b);a.crouch=Real(b);a.graze=Real(b);a.altitude=Real(b);a.x=Real(b);a.age=Real(b);
   a.life=Real(b);a.energy=Real(b);a.hp=Real(b);a.until=Real(b);a.attack=Real(b);a.phase=Real(b);
   a.alertAt=Real(b);a.alarmUntil=Real(b);a.force=Real(b);a.velocity=Real(b);a.turned=Real(b);a.goal=Real(b);a.wait=Real(b);a.legSpeed=Real(b);
   // Older saves could have a walking bird suspended above the ground.
   if(a.f.kind==20&&a.mode!="glide")a.altitude=0;
   Require(a.dir==1||a.dir==-1);animals.Add(a);
  }
  Func<int,Animal> byIndex=i=>i==-1?null:animals[i];
  mother=byIndex(mom);visitor=byIndex(guest);Require(episode!=2||mother!=null&&visitor!=null);
  for(int i=0;i<count;i++){animals[i].target=byIndex(targets[i]);animals[i].parent=byIndex(parents[i]);animals[i].CheckDiet(time);}
  foreach(var a in animals)if(High(a)&&(a.mode=="eat"||a.mode=="forage")&&!CrownTarget(a)){
   a.Act("look",time+1);a.graze=0;
  }
  if(WetField){
   foreach(var a in animals){
    if(a.mode=="brood"||a.mode=="court"||Delta&&!High(a)&&(a.mode=="forage"||a.mode=="eat"))a.Act("look",time+1);
    if(a.target!=null&&a.target.age<0)a.target=null;
   }
   // Keep indices aligned until the per-animal fire timers have been read.
  }
  for(int i=0;i<regrow.Length;i++)regrow[i]=Real(b);
  if(episode==1){
   for(int i=0;i<school.Length;i++)school[i]=new Minnow{x=Real(b),y=Real(b),vx=Real(b),vy=Real(b),group=Index(b,3)};
   Swim(0);
  }
  ReadLog(b);rng.state=stream;
 }
 public bool Save(string path){
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   byte[] bytes=Encode();
   using(var fs=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){fs.Write(bytes,0,bytes.Length);fs.Flush(true);}
   if(File.Exists(path))File.Replace(tmp,path,backupUsed?null:path+".bak");
   else File.Move(tmp,path);
   saveFailed=false;backupUsed=false;
   return true;
  }catch(IOException){}catch(UnauthorizedAccessException){}
  try{if(File.Exists(tmp))File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}
  saveFailed=true;return false;
 }
 public static World Recover(string path,int width,int height){
  foreach(var candidate in new[]{path,path+".bak"}){
   try{
    var file=new FileInfo(candidate);
    if(!file.Exists||file.Length>8388608)continue;
    var s=Decode(File.ReadAllBytes(candidate));
    s.backupUsed=path!=candidate;
    if(width!=s.w||height!=s.h)s.Resize(width,height);
    return s;
   }catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.Message);}
  }
  return null;
 }
}
