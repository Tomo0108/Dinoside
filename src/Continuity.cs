using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
partial class World {
 public static void Continuity(){
  string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".dino");
  using(var report=new StreamWriter("continuity.txt")){
   report.AutoFlush=true;
   try{
    var s=new World(960,148,203);
    for(int id=0;id<5;id++){
     if(id!=0)s.Begin(id);
     for(int k=0;k<1400;k++)s.Step(1.0/30);
     var before=s.Encode();
     Require(s.Save(path));
     var r=Recover(path,s.w,s.h);Require(r!=null);
     var after=r.Encode();
     if(!after.SequenceEqual(before)){
      report.WriteLine("different at "+Enumerable.Range(0,Math.Min(before.Length,after.Length)).First(i=>after[i]!=before[i]));
      throw new InvalidDataException("round trip "+id);
     }
     r.Frame();r.bitmap.Save("resume"+id+".png");
     for(int j=0;j<150;j++){s.Step(1.0/30);r.Step(1.0/30);}
     Require(s.Encode().SequenceEqual(r.Encode()));
     report.WriteLine("PASS scene "+id+" + 150 identical simulation ticks");
     r.bitmap.Dispose();
     var resized=Recover(path,210,650);Require(resized!=null);resized.Frame();resized.bitmap.Dispose();
    }
    File.WriteAllBytes(path,new byte[]{0,1,2});
    var backup=Recover(path,960,148);Require(backup!=null&&backup.backupUsed&&backup.episode==3);
    Require(backup.Save(path));Require(Recover(path,960,148)!=null);
    report.WriteLine("PASS corrupt file recovery");
    s.NorthernLights();for(int k=0;k<210;k++)s.Step(.1);
    Require(s.Save(path));var polar=Recover(path,960,148);
    Require(polar!=null&&s.Encode().SequenceEqual(polar.Encode()));
    polar.Resize(210,650);polar.Frame().Save("aurora-side.png");
    report.WriteLine("PASS polar restore and portrait layout");
    var solar=new World(960,148,111);solar.focus=0;solar.weatherAt=400;
    solar.day=.917;
    var solarCopy=Decode(solar.Encode());
    for(int j=0;j<5400;j++){
     solar.Step(1.0/30);solarCopy.Step(1.0/30);
     Require(Math.Abs(solar.day-solarCopy.day)<.000001);
     if(j==2699)Require(Math.Abs(solar.day-.417)<.00001);
    }
    Require(Math.Abs(solar.day-.917)<.00001);
    report.WriteLine("PASS 180 second solar cycle from saved phase");
    solar.bitmap.Dispose();solarCopy.bitmap.Dispose();
    s.Choose(0);s.focus=0;
    s.Scene(db.First(f=>f.name=="Triceratops horridus"&&f.bed=="Hell Creek"&&f.old==72.2&&f.young==66),69.1);
    var original=s.site;
    for(int i=0;i<36000;i++){
     s.Step(.1);
     if(i%800==0){s.Frame();Require(s.site==original&&s.episode==0);}
    }
    s.Survey();
    report.WriteLine("Child catchups: "+s.reunions+", shared naps: "+s.sharedNaps);
    report.WriteLine("Species present: "+String.Join(", ",s.animals.GroupBy(z=>z.f.name).Select(g=>g.Key+" x"+g.Count())));
    report.WriteLine("PASS same site 1 hour; population "+s.animals.Count+", max generation "+s.records.Values.Max(d=>d.generation));
    Require(s.Save(path));
    var resumed=Recover(path,s.w,s.h);resumed.focus=0;
    Require(resumed.Encode().SequenceEqual(s.Encode()));
    resumed.Frame().Save("residents.png");
    using(var form=new Journal(s)){
     form.ShowInTaskbar=false;form.Opacity=0;form.TopMost=false;
     form.Shown+=(sender,args)=>{
      using(var bmp=form.Render())bmp.Save("journal.png");
      form.VerifyControls();report.WriteLine("PASS journal filters and selection");
      form.CheckHeader();report.WriteLine("PASS journal header");
     };
     form.ShowDialog();
    }
    report.WriteLine("PASS journal: "+s.records.Count+" taxa");
    s.Begin(1);
    Require(s.elasmosaurusSeen&&s.Here(s.elasmosaurus).Count>0);
    using(var form=new Journal(s,s.Here(s.elasmosaurus).First()))
    using(var bmp=form.Render())bmp.Save("elasmosaurus.png");
    s.Begin(0);
    var copy=Decode(s.Encode());
    Require(copy.Seen().Single(d=>d.f.marine).f.name=="Elasmosaurus platyurus");
    Require(copy.Here(copy.elasmosaurus).Count==0);
    copy.Choose(1);
    Require(copy.episode==1&&copy.Here(copy.elasmosaurus).Count>0);
    copy.bitmap.Dispose();
    report.WriteLine("PASS marine journal, save and ocean selection");
   }catch(Exception ex){report.WriteLine(ex);Environment.ExitCode=1;}
   finally{File.Delete(path);File.Delete(path+".bak");}
  }
 }
}
