using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
partial class World {
 public static void Endurance(){
  using(var log=new StreamWriter("endurance.txt")){
   log.AutoFlush=true;
   try{
    var s=new World(960,148,66);int frames=0,switches=0,resizes=0,peak=0;
    int[] seen=new int[5],widths={210,960,1720,210,3840,210,640,210},heights={650,148,148,360,148,1330,148,526};
    for(int i=0;i<432000;i++){
     if(i%973==0){
      int k=(resizes++)%widths.Length;
      s.Resize(widths[k],heights[k]);
     }
     int old=s.visit;s.Step(.1);
     if(s.visit!=old){switches++;seen[s.episode]++;}
     if(i%501==0||i%973==0){s.Frame();frames++;}
     if(s.animals.Count>peak)peak=s.animals.Count;
     foreach(var a in s.animals){
      if(double.IsNaN(a.x)||double.IsInfinity(a.x)||a.lane<0||a.lane>=s.bands*3)throw new InvalidDataException("Invalid animal");
     }
     if(i%36000==35999){
      log.WriteLine("hour {0}: scene transitions {1}, resizes {2}, frames sampled {3}, managed heap {4} MiB",(i+1)/36000,switches,resizes,frames,GC.GetTotalMemory(true)/1048576);
     }
    }
    log.WriteLine("PASS 12 simulated hours; visits by scene "+String.Join(",",seen)+"; peak population "+peak);
   }catch(Exception e){log.WriteLine("FAIL "+e);Environment.ExitCode=1;}
  }
 }
 public static void Bench(){
  using(var report=new StreamWriter("bench.txt")){
   foreach(int width in new[]{960,210}){
    var s=new World(width,width==210?650:148,405);
    var flips=new Dictionary<Animal,double>();int turns=0,chatter=0,samples=0,overlap=0,outside=0;
    var frames=new List<double>();var timer=new Stopwatch();
    var actions=new HashSet<string>();
    for(int i=0;i<36000;i++){
     if(i%100==0){
      timer.Restart();s.Frame();timer.Stop();frames.Add(timer.Elapsed.TotalMilliseconds);
     }
     var old=s.animals.ToDictionary(a=>a,a=>a.dir);
     int transition=s.visit;
     s.Step(.1);
     if(transition!=s.visit){flips.Clear();continue;}
     if(s.episode!=0&&s.episode!=3)continue;
     for(int n=0;n<s.animals.Count;n++){
      var a=s.animals[n]; if(a.age<0||a.mode=="dead")continue;
      actions.Add(a.mode);
      if(old.ContainsKey(a)&&a.dir!=old[a]){
       double t;if(flips.TryGetValue(a,out t)&&s.time-t<.5)chatter++;
       turns++;flips[a]=s.time;
      }
      if(i%10!=0)continue;
      samples++;if(a.x<0||a.x>s.w)outside++;
      if(s.animals.Any(b=>a!=b&&b.age>0&&a.lane==b.lane&&Math.Abs(a.x-b.x)<(s.Span(a)+s.Span(b))*.21))overlap++;
     }
    }
    double first=frames[0];frames.Sort();
    report.WriteLine("first={0:F1} ms max={1:F1} ms",first,frames.Last());
    report.WriteLine("width={0} scenes={1} samples={2} overlap={3:P2} offscreen={4:P2} turns={5} rapid={6} births={7} deaths={8} attacks={9} frame_p50={10:F2}ms p95={11:F2}ms",width,s.visit+1,samples,(double)overlap/samples,(double)outside/samples,turns,chatter,s.births,s.deaths,s.fights,frames[180],frames[342]);
    report.WriteLine(String.Join(" ",actions)+" meals="+s.meals+" alarms="+s.alarms);
   }
  }
 }
}




