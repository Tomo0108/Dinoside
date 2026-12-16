using System.Collections.Generic;
using System;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing.Imaging;
partial class World {
 static void VerifyFeet(World s,Animal[] actors){
  int count=0,contacts=0;
  var paint=new LimbPaint{baseColor=0xb87742,outline=0x241713,fade=-1,origin=300};
  double maxError=0;
  for(int id=0;id<actors.Length;id++){
   var a=actors[id];var rig=BodyPlan(a.f);var skin=s.GetSkin(a.f);
   paint.skin=skin;
   foreach(int dir in new[]{1,-1})foreach(double age in new[]{6.0,72.0}){
    a.age=age;a.dir=paint.dir=dir;
    int width=(int)s.Span(a),height=(int)Math.Round(width*skin.h/(double)skin.w);
    int cut=150-height+(int)Math.Ceiling(height*rig.cut*.01-.5);
    double travel=s.StepLength(a);
    var gait=StrideFor(a);
    for(int k=0;k<(rig.arm==0?2:4);k++){
     bool far=(k&1)!=0,front=k>=2;
     int first=-1;
     a.stride=2*Math.PI*(1+(front?gait.lead:0)-(far?.5:0));
     for(int i=0;i<120;i++){
      double move=dir*i*travel/60;
      if(i>0)s.AdvanceStride(a,travel/60);
      int offset=TrunkOffset(move,dir,travel,.65+.35*a.legSpeed,gait.load,rig.arm>0,2*a.stride-.58-gait.load*.55);
      paint.origin=300+(int)Math.Round(move)+offset;
      Array.Clear(s.p,149*s.w,s.w*4);
      s.Leg(a,rig,width,height,cut,150,front,far,paint,travel,(move-Math.Round(move)-offset)*dir);
      count++;
      for(int x=50;x<600;x++)if(s.p[150*s.w+x]!=0)throw new Exception("toe below ground "+id);
      if(i>=120*gait.stance)continue;
      int left=50;
      while(left<600&&s.p[149*s.w+left]==0)left++;
      if(left==600)throw new Exception("no contact "+id);
      if(first<0)first=left;
      maxError=Math.Max(maxError,Math.Abs(left-first));contacts++;
     }
    }
   }
   a.age=70;a.dir=1;
  }
  if(maxError>1)throw new Exception("stance slip "+maxError);
  File.AppendAllText("gait-check.txt","PASS speed "+actors[0].legSpeed+", legs "+count+", planted "+contacts+", max raster drift "+maxError+" px"+Environment.NewLine);
 }

 // Fixed camera and ground marks for inspecting support and leg overlap.
 static void WalkPreview(Animal[] actors){
  var s=new World(480,324,72);
  s.p=s.pixels;
  s.animals.Clear();
  int[] species={12,19,8,0,17,10};
  using(var stream=File.Create("walk.rgb")){
   byte[] rgb=new byte[s.p.Length*3];
   for(int n=0;n<240;n++){
    s.time=n/20.0;
    for(int y=0;y<s.h;y++)for(int x=0;x<s.w;x++){
     int z=y<84?y-74:y<220?y-210:y-314;
     s.p[y*s.w+x]=z<0?0xf1eedb:z==0?0x728757:z==1?0x99ad6c:
      (x%16<2&&z<6||x%80<2)?0x938765:0xc2b492;
    }
    for(int k=0;k<species.Length;k++){
     var a=actors[species[k]];a.dir=k/2==1?-1:1;
     if(n>0&&a.mode=="walk"&&s.time>=a.until)a.Act("rest",9);
     if(n==0){a.x=(k%2)*240+(a.dir>0?72:180);a.stride=k*.33;
      a.phase=1.3*k;a.id=k+1;a.facing=a.dir;a.motion=a.velocity=a.legSpeed=0;a.Act("walk",6.2+.24*k);
     }
     else{
      if(n==180)a.Act("walk",15);
      double request=a.mode=="walk"?WalkSpeed(a):0;
      s.Move(a,request,.05);s.FinishStride(a,.05);
     }
     s.Draw(a,k<2?74:k<4?210:314);
    }
    for(int j=0;j<rgb.Length;j++)rgb[j]=(byte)(s.p[j/3]>>(16-8*(j%3)));
    stream.Write(rgb,0,rgb.Length);
   }
  }
  s.bitmap.Dispose();
 }
 static void VerifyStillFeet(World s,Animal[] actors){
  const double dt=1.0/30;
  foreach(var f in actors){
   var a=new Animal{f=f.f,x=360,dir=1,facing=1,age=70,stride=2.3,motion=1};
   for(int i=0;i<120;i++){
    a.walkOrigin=a.x;a.walkDelta=.12;a.x+=.12;
    s.Shift(a,-.12,dt);s.FinishStride(a,dt);
    if(Math.Abs(a.stride-2.3)>1e-9||i>9&&a.motion!=0)throw new Exception("Blocked gait "+f.f.name);
   }
   for(int i=0;i<120;i++){
    s.Shift(a,i%2==0?.15:-.15,dt);s.FinishStride(a,dt);
    if(a.motion!=0||a.stride!=2.3)throw new Exception("Passive stride");
   }
   double start=a.stride;
   for(int i=0;i<30;i++){s.Shift(a,.3,dt);s.FinishStride(a,dt);}
   if(a.stride<=start||a.motion<.8)throw new Exception("Sliding in crowd");
   start=a.stride;
   for(int i=0;i<30;i++){a.walkOrigin=a.x;a.walkDelta=.016;a.x+=.016;s.FinishStride(a,dt);}
   if(a.stride<=start||a.motion<.8)throw new Exception("Sliding at low speed");
   s.Move(a,8,dt);s.FinishStride(a,dt);
   if(a.stride<=2.3||a.motion<=0)throw new Exception("Walk did not restart");
  }
  var probe=new Animal{f=actors[0].f,x=300,age=80,dir=1,facing=1,phase=4,until=10};
  var lane=s.animals;s.animals=new List<Animal>();
  double min=99,max=0;
  for(int i=0;i<300;i++){
   s.time=i*dt;s.Move(probe,5.53,dt);s.FinishStride(probe,dt);
   if(i>40&&i<250){min=Math.Min(min,probe.velocity);max=Math.Max(max,probe.velocity);}
  }
  double mean=(probe.x-300)/10,finish=probe.velocity;
  probe.Act("run",13);
  for(int i=0;i<20;i++){s.Move(probe,18,dt);s.FinishStride(probe,dt);}
  Require(mean>3&&mean<5.8&&max-min>1&&finish<1.5&&probe.velocity>25);
  File.WriteAllText("pace.txt",String.Format("PASS mean {0:F2}, cruising {1:F2}..{2:F2}, last step {3:F2}, escape {4:F2} px/s",mean,min,max,finish,probe.velocity));
  var rex=new Animal{f=db.First(f=>f.name=="Tyrannosaurus rex"),age=78,phase=4,until=10};
  double cruise=0;
  for(int i=0;i<240;i++){s.time=i*dt;cruise+=s.Pace(rex,1.55*WalkSpeed(rex))/240;}
  Require(Math.Abs(cruise-1.55*(3.4+4*.53))<.45);
  File.AppendAllText("pace.txt",Environment.NewLine+"PASS Tyrannosaurus cruise "+cruise);
  s.animals=lane;
  File.WriteAllText("still.txt","PASS all 25 rigs: blocked, passive shifts, restart");
 }
 static void VerifySpecies(World s){
  var pixels=new HashSet<ulong>();
  var masks=new Dictionary<ulong,string>();
  var platesUsed=new HashSet<string>();
  var tiny=new Dictionary<ulong,string>();
  var fieldMasks=new HashSet<ulong>();
  var shared=new List<string>();
  var names=new HashSet<string>();
  var profiles=new HashSet<StrideProfile>();
  var kinds=new HashSet<int>();
  var actor=new Animal{age=78,dir=1,lane=2,x=145,motion=.85,legSpeed=.5};
  var samples=new List<string>();
  foreach(var f in db){
   if(!names.Add(f.name))continue;
   actor.f=f;kinds.Add(f.kind);
   var gait=StrideFor(actor);
   if(gait.stance<=.5||gait.stance>=.8||gait.lift<=0||gait.reach<=0)
    throw new Exception("Invalid walking cycle "+f.name);
   profiles.Add(gait);
   var sprite=s.GetSkin(f);
   if(sprite.limb.Length!=(BodyPlan(f).arm==0?1:2))throw new Exception("Leg count "+f.name);
   foreach(var leg in sprite.limb){
    if(leg.Any(row=>row.count<1||sprite.data[row.start]==0))throw new Exception("Missing leg texture "+f.name);
    if(leg[120].start/sprite.w<sprite.h*.9)throw new Exception("Missing foot "+f.name);
   }
   if(!platesUsed.Add(sprite.plateName??f.name))throw new Exception("Repeated plate "+f.name);
   {
    ulong shape=14695981039346656037UL;
    foreach(int dot in sprite.data)shape=unchecked((shape^(dot==0?0UL:1UL))*1099511628211UL);
    if(masks.ContainsKey(shape))shared.Add(f.name+" / "+masks[shape]);
    else masks.Add(shape,f.name);
    // Ignore paint and compare the actual coverage at the smallest normal adult scale.
    ulong miniature=14695981039346656037UL;
    int rows=(int)Math.Round(54.0*sprite.h/sprite.w);
    for(int j=0;j<rows;j++)for(int i=0;i<54;i++){
     int k=(int)((j+.5)*sprite.h/rows)*sprite.w+(int)((i+.5)*sprite.w/54);
     miniature=unchecked((miniature^(sprite.data[k]==0?0UL:1UL))*1099511628211UL);
    }
    if(tiny.ContainsKey(miniature))shared.Add("54px: "+f.name+" / "+tiny[miniature]);
    else tiny.Add(miniature,f.name);
   }
   if(sprite.w<12||sprite.h<10)throw new Exception("Missing sprite "+f.name);
   Array.Clear(s.p,0,s.w*212);
   s.Draw(actor,205);
   ulong hash=14695981039346656037UL;
   ulong field=hash;
   int count=0;
   for(int y=0;y<205;y++)for(int x=0;x<290;x++){
    int c=s.p[y*s.w+x];
    if(c!=0&&y<200)count++;
    hash=unchecked((hash^(uint)c)*1099511628211UL);
    if(y<201)field=unchecked((field^(c==0?0UL:1UL))*1099511628211UL);
   }
   if(count<32)throw new Exception("Empty sprite "+f.name);
   if(!pixels.Add(hash))samples.Add(f.name);
   fieldMasks.Add(field);
  }
  File.WriteAllText("species-check.txt","Records "+db.Count+", names "+names.Count+", rigs "+kinds.Count+", distinct rendered frames "+pixels.Count+"\r\n"+string.Join(", ",samples));
  File.AppendAllText("species-check.txt","\r\nIndividual plates "+platesUsed.Count+", silhouettes "+masks.Count+", at 54px "+tiny.Count+", posed field masks "+fieldMasks.Count+"\r\n"+String.Join("\r\n",shared));
  File.AppendAllText("species-check.txt","\r\nDistinct walking profiles "+profiles.Count);
  if(kinds.Count!=25||pixels.Count!=names.Count||masks.Count!=names.Count||tiny.Count!=names.Count||fieldMasks.Count!=names.Count)throw new Exception("Check species-check.txt");
 }
 static void VerifyDepth(){
  foreach(int width in new[]{960,210}){
   var s=new World(width,width==960?148:650,17);
   var a=new Animal{age=78,dir=1,facing=1,id=8,motion=1,legSpeed=.4};
   int count=0;
   foreach(var f in db.GroupBy(f=>f.name).Select(group=>group.First())){
    a.f=f;
    a.lane=0;int far=(int)s.Span(a);
    a.lane=1;int middle=(int)s.Span(a);
    a.lane=2;int near=(int)s.Span(a);
    if(far>=middle||middle>=near)throw new Exception("Depth "+width+" "+f.name);
    count++;
   }
   File.AppendAllText("gait-check.txt","PASS depth "+width+" species "+count+Environment.NewLine);
   if(width==960){
    s.Instant();s.day=.46;s.animals.Clear();s.time=30;
    var actors=new List<Animal>();
    foreach(string name in new[]{"Mei long","Tyrannosaurus rex"}){
     for(int lane=0;lane<3;lane++){
      var d=new Animal{f=db.First(f=>f.name==name),dir=1,facing=1,age=78,id=8,lane=lane,
       x=56+lane*110+(actors.Count>=3?365+lane*84:0),motion=1,legSpeed=.4,until=100};
      actors.Add(d);s.animals.Add(d);
     }
    }
    using(var file=File.Create("depth.rgb")){
     byte[] rgb=new byte[s.w*s.h*3];
     for(int i=0;i<100;i++){
      s.time+=.05;
      foreach(var d in actors){
       d.walkOrigin=d.x;d.walkDelta=.42;d.x+=d.walkDelta;s.FinishStride(d,.05);
      }
      s.Frame();
      if(i==30)s.bitmap.Save("depth.png");
      for(int j=0;j<rgb.Length;j++)rgb[j]=(byte)(s.p[j/3]>>(16-8*(j%3)));
      file.Write(rgb,0,rgb.Length);
     }
    }
   }
   s.bitmap.Dispose();
  }
 }
 public static void Gait(){
  File.WriteAllText("gait-check.txt","");
  var s=new World(960,660,72);
  s.p=s.pixels;
  var actors=Enumerable.Range(0,25).Select(i=>new Animal{f=db.First(f=>atlasIndex[f.kind]==i),age=70,dir=1,motion=1,legSpeed=.65,lane=2}).ToArray();
  try{VerifyDepth();VerifyStillFeet(s,actors);VerifySpecies(s);foreach(double rate in new[]{.14,.65,1.0}){foreach(var a in actors)a.legSpeed=rate;VerifyFeet(s,actors);}}catch(Exception ex){File.WriteAllText("gait-check.txt",ex.ToString());Environment.ExitCode=1;}
  using(var sheet=new Bitmap(1200,864))
  using(var g=Graphics.FromImage(sheet)){
   g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
   g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
  using(var stream=File.Create("gait.rgb")){
   byte[] rgb=new byte[s.p.Length*3];
   for(int frame=0;frame<25;frame++){
    for(int i=0;i<s.p.Length;i++)s.p[i]=i/s.w%132>=124?0x94ae89:0xefeeda;
    for(int i=0;i<25;i++){
     var a=actors[i];
     a.stride=frame*Math.PI/12;
     if(frame==24){a.mode=a.f.meat?"feed":"eat";a.graze=1;a.motion=0;}
     a.x=96+i%5*192;
     s.Draw(a,124+i/5*132);
    }
    if(frame%4==1||frame==0||frame==24){
     var bits=s.bitmap.LockBits(new Rectangle(0,0,s.w,s.h),ImageLockMode.WriteOnly,PixelFormat.Format32bppRgb);
     Marshal.Copy(s.p,0,bits.Scan0,s.p.Length);s.bitmap.UnlockBits(bits);if(frame==24){s.bitmap.Save("poses.png");break;}if(frame==0||frame==17)s.bitmap.Save("step"+frame+".png");
     if(frame%4==1){
      int row=0;
      foreach(int i in new[]{8,10,12,17,19,0,16,5}){
       g.DrawImage(s.bitmap,new Rectangle(frame/4*200,row++*108,200,108),96+i%5*192-50,124+i/5*132-48,100,54,GraphicsUnit.Pixel);
      }
     }
    }
    for(int j=0;j<rgb.Length;j++)rgb[j]=(byte)(s.p[j/3]>>(16-8*(j%3)));
    stream.Write(rgb,0,rgb.Length);
   }
  }
  sheet.Save("phases.png");}
  foreach(var a in actors){a.graze=0;a.mode="walk";a.motion=1;}
  WalkPreview(actors);
 }
}
