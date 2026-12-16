using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Animal {
 public int id,generation=1,parentId;
 public void Link(Animal adult){
  parent=adult;parentId=adult.id;generation=adult.generation+1;
 }
}
class Discovery {
 public Fossil f;
 public double date;
 public int generation,hatches;
 public override string ToString(){return f.name;}
}
partial class World {
 int serial;
 readonly Dictionary<string,Discovery> records=new Dictionary<string,Discovery>();
 Discovery Observe(Animal a){
  Discovery d;
  if(!records.TryGetValue(a.f.name,out d)){
   d=new Discovery{f=a.f,date=ma};records.Add(a.f.name,d);
  }
  d.generation=Math.Max(d.generation,a.generation);
  return d;
 }
 void Hatch(Animal a){births++;Observe(a).hatches++;}
 // Only identified species belong in the journal. Colour variants share one entry.
 bool elasmosaurusSeen;
 readonly Discovery elasmosaurus=new Discovery{f=new Fossil("Elasmosaurus platyurus","Pierre Shale","US"),date=80};
 IEnumerable<Animal> MarineHere(){
  if(episode!=1)yield break;
  foreach(var r in reptiles)
   if(r.id<3&&r.x>=0&&r.x<w&&r.y>=0&&r.y<h)
    yield return new Animal{f=elasmosaurus.f,x=r.x,id=r.id};
 }
 Animal InspectSea(int x,int y){
  for(int i=reptiles.Length-1;i>=0;i--){
   var r=reptiles[i];
   int width=Math.Max(8,(int)Math.Round(seaWidths[r.id]*r.scale));
   int u=(x-(int)r.x)*r.direction+width/2;
   if(u<0||u>=width)continue;
   var art=SeaSprite(r.id,width);
   int v=y-(int)r.y+art.height/2-(int)Math.Round((u-width*.5)*r.pitch);
   for(int j=Math.Max(0,v-3);j<=Math.Min(art.height-1,v+3);j++)
    if(art.colors[j*width+u]!=0)return r.id==3?null:new Animal{f=elasmosaurus.f};
  }
  return null;
 }
 public void Survey(){
  if(episode==1){
   if(!elasmosaurusSeen)elasmosaurusSeen=MarineHere().Any();
   return;
  }
  foreach(var a in animals)if(a.x>=0&&a.x<w&&a.age>=0&&a.mode!="dead"&&!(calm&&a==visitor))Observe(a);
 }
 void WriteLog(BinaryWriter b){
  b.Write(records.Count);
  foreach(var d in records.Values.OrderBy(z=>z.f.index)){
   b.Write(d.f.index);b.Write(d.date);b.Write(d.generation);b.Write(d.hatches);
  }
 }
 void ReadLog(BinaryReader b){
  records.Clear();
  int count=Index(b,db.Count+1);
  for(int i=0;i<count;i++){
   var d=new Discovery{f=db[Index(b,db.Count)],date=Real(b),generation=Index(b,int.MaxValue),hatches=Index(b,int.MaxValue)};
   records.Add(d.f.name,d);
  }
 }
 public List<Discovery> Seen(){
  Survey();
  var entries=records.Values.ToList();
  if(elasmosaurusSeen)entries.Add(elasmosaurus);
  return entries.OrderByDescending(z=>Here(z).Count>0).ThenBy(z=>z.f.name).ToList();
 }
 public IEnumerable<Discovery> Unseen(){
  var names=new HashSet<string>(records.Keys);
  foreach(var f in db)if(names.Add(f.name))
   yield return new Discovery{f=f,date=(f.old+f.young)*.5};
  if(!elasmosaurusSeen)yield return elasmosaurus;
 }
 public List<Animal> Here(Discovery d){
  if(d.f.marine)return MarineHere().ToList();
  return animals.Where(a=>a.f.name==d.f.name&&a.age>=0&&a.mode!="dead"&&a.x>=0&&a.x<w&&!(calm&&a==visitor)).ToList();
 }
 public Animal Inspect(int x,int y){
  if(episode==1)return InspectSea(x,y);
  return animals.Where(a=>{
   if(a.age<0||a.mode=="dead")return false;
   double width=Span(a);
   if(Math.Abs(a.x-x)>width*.5)return false;
   var sprite=GetSkin(a.f);
   double baseY=(episode==4?FordFloor(a.lane):Floor(a.lane))-a.altitude*49;
   return y<=baseY+3&&y>=baseY-width*sprite.h/sprite.w;
  }).OrderByDescending(a=>a.lane).FirstOrDefault();
 }
 public Bitmap Portrait(Fossil f){
  if(f.marine){
   var art=SeaSprite(0,216);
   var portrait=new Bitmap(art.width,art.height);
   for(int i=0;i<art.colors.Length;i++)if(art.colors[i]!=0)
    portrait.SetPixel(i%art.width,i/art.width,Color.FromArgb(art.colors[i]|unchecked((int)0xff000000)));
   return portrait;
  }
  var skin=GetSkin(f);
  var bmp=new Bitmap(skin.w,skin.h);var colors=skin.painted?default(Plumage):Colors(f.seed);
  for(int i=0;i<skin.data.Length;i++)if(skin.data[i]!=0){
   int c=skin.painted?skin.data[i]:colors.Color(skin.data[i],i%skin.w*100/skin.w,i/skin.w*100/skin.h);
   bmp.SetPixel(i%skin.w,i/skin.w,Color.FromArgb(c|unchecked((int)0xff000000)));
  }
  return bmp;
 }
}
partial class World {
 // A small independent render target. No scene, save, RNG or field animal
 // is advanced when browsing the journal.
 int specimenWidth;
 double specimenNod;
 World(int width,int height){
  w=width;h=bh=height;bands=1;day=.5;p=new int[w*h];
 }
 internal sealed class SpecimenView:IDisposable {
  readonly World view;
  readonly int[] grid,baseGrid;
  const int Cell=14,Repeat=4*Cell;
  const double LoopSeconds=8;
  readonly Bitmap image;
  readonly Animal actor=new Animal{age=72,dir=1,facing=1,lane=2,motion=1,legSpeed=.46};
  int ground;
  double period;
  public SpecimenView(int width,int height){
   view=new World(width,height);
   image=new Bitmap(width,height,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
   grid=new int[width*height];
   baseGrid=new int[grid.Length];
   for(int y=0;y<height;y++)for(int x=0;x<width;x++){
    int dx=Math.Abs(x-width/2),dy=Math.Abs(y-height/2);
    double light=Clamp(1-dx*dx/(width*width*.33)-dy*dy/(height*height*.82));
    int c=Mix(0x102933,0x275254,light);
    if(dy%Cell==0)c=Mix(c,0x8bcac6,dy%Repeat==0?.17:.09);
    baseGrid[y*width+x]=c;
   }
  }
  // Scroll opposite the walk. Wrap the entire four-cell pattern, including
  // its major line. The vignette and the animal remain fixed to the camera.
  void ScrollGrid(double seconds){
   Array.Copy(baseGrid,grid,grid.Length);
   double shift=(seconds%LoopSeconds)*(Repeat/LoopSeconds);
   int whole=(int)shift;
   double fraction=shift-whole;
   for(int x=view.w/2%Cell-whole;x<=view.w;x+=Cell){
    if(x<0)continue;
    double weight=(x+whole-view.w/2)%Repeat==0?.17:.09;
    // Share coverage across adjacent pixels instead of snapping each line.
    for(int y=0;y<view.h;y++){
     int dy=y-view.h/2;
     double horizontal=dy%Cell==0?(dy%Repeat==0?.17:.09):0;
     if(horizontal>=weight)continue;
     double alpha=(weight-horizontal)/(1-horizontal);
     int i=y*view.w+x;
     if(x<view.w)grid[i]=Mix(baseGrid[i],0x8bcac6,alpha*(1-fraction));
     if(x>0)grid[i-1]=Mix(baseGrid[i-1],0x8bcac6,alpha*fraction);
    }
   }
  }
  // 0 hides the 170 cm figure, 1 shows only its dashed outline, 2 shows it solid.
  // The layout always keeps room for it, so the animal never jumps in size.
  public int person=2;
  // Hover targets in view dots, refreshed by Render.
  public Rectangle AnimalBox,PersonBox;
  double selectedAt;
  int humanHeight,humanX;
  // A full step slows into a planted stance. Integrate the easing function
  // so that the walk resumes at the same phase, including after a repaint.
  static double RampDistance(double t,double duration){
   double u=Clamp(t/duration);
   return duration*u*u*u*(1-.5*u)+Math.Max(0,t-duration);
  }
  void Pose(double seconds){
   double walk=15+actor.f.seed%14,nap=5+actor.f.seed%5;
   double cycle=walk+nap+7.4;
   double rounds=Math.Floor(seconds/cycle),t=seconds-rounds*cycle;
   double slow=t-walk,wake=t-(cycle-3.8);
   actor.motion=1-Smooth(Clamp(slow/1.35))+Smooth(Clamp((wake-2.35)/1.45));
   actor.crouch=Smooth(Clamp((slow-1.15)/2.45))*(1-Smooth(Clamp(wake/2.55)));
   // Let the neck settle after the hips, then lift the head before standing.
   view.specimenNod=Smooth(Clamp((slow-1.58)/2.36))*(1-Smooth(Clamp(wake/1.68)));
   actor.mode=actor.crouch>0?"sleep":"walk";
   double moving=rounds*(walk+1.4)+t-RampDistance(slow,1.35)+RampDistance(wake-2.35,1.45);
   actor.stride=moving*(2*Math.PI/period);
  }
  public bool inset;
  int paintedWidth;
  // Rounded, tapered pixel strokes. Back limbs pass behind the trunk.
  void Limb(int cx,int top,int h,double x,double y,double u,double z,double r,double end,int color){
   int steps=1+(int)(h*Math.Max(Math.Abs(x-u),Math.Abs(y-z))*1.6);
   for(int i=0;i<=steps;i++){
    double t=i/(double)steps;
    int radius=(int)(h*(r+(end-r)*t));
    view.Disc(cx+(int)Math.Round(h*(x+(u-x)*t)),top+(int)Math.Round(h*(y+(z-y)*t)),radius,radius,color,1);
   }
  }
  int[] figure;
  void Person(int cx,int bottom,int height){
   var v=view;
   if(figure==null)figure=new int[v.p.Length];
   Array.Clear(figure,0,figure.Length);
   var scene=v.p;
   v.p=figure;
   try{Walker(cx,bottom,height);}finally{v.p=scene;}
   int reach=Math.Max(8,(int)Math.Ceiling(height*.31)+2);
   PersonBox=Rectangle.FromLTRB(cx-reach,bottom-Math.Max(18,height+3),cx+reach+1,bottom+3);
   for(int y=Math.Max(0,PersonBox.Top);y<Math.Min(v.h,PersonBox.Bottom);y++)
    for(int x=Math.Max(0,PersonBox.Left);x<Math.Min(v.w,PersonBox.Right);x++){
     int k=y*v.w+x;
     if(figure[k]==0)continue;
     if(person==2){v.p[k]=figure[k];continue;}
     bool rim=x==0||y==0||x==v.w-1||y==v.h-1||figure[k-1]==0||figure[k+1]==0||figure[k-v.w]==0||figure[k+v.w]==0;
     if(rim&&(height<19||((x+y)>>1&1)==0))v.Dot(x,y,height<19?0x8bcac6:0xe4f1df);
    }
  }
  void Walker(int cx,int bottom,int height){
   int h=Math.Max(5,height),top=bottom-h;
   double phase=view.time*5.55,step=Math.Cos(phase),bob=.024*step*step;
   const int ivory=0xf4f5df;

   if(h<15){
    int stride=(int)Math.Round(step*h*.2);
    view.Dot(cx,top,ivory);
    for(int i=1;i<h;i++){
     int shift=(int)Math.Round(stride*Math.Max(0,2.0*i/(h-1)-1));
     view.Dot(cx-shift,top+i,0x91b8b7);view.Dot(cx+shift,top+i,ivory);
     if(i>=h*.22&&i<h*.5){view.Dot(cx-1,top+i,0x91b8b7);view.Dot(cx+1,top+i,ivory);}
    }
    return;
   }
   for(int side=-1;side<=1;side+=2){
    int color=side<0?0x92b9b9:ivory;
    double stride=step*side,swing=Math.Max(0,-Math.Sin(phase)*side);
    double knee=.103*stride+.078*swing,ankle=.202*stride-.048*swing;
    double heel=.959-.092*swing;
    if(side>0){
     Limb(cx,top,h,.034,.07+bob,.034,.09+bob,.058,.049,ivory);
     Limb(cx,top,h,.074,.075+bob,.095,.091+bob,.012,.008,ivory);
     Limb(cx,top,h,.021,.12+bob,.016,.21+bob,.032,.04,ivory);
     Limb(cx,top,h,.019,.235+bob,0,.46+bob,.083,.061,ivory);
     Limb(cx,top,h,0,.4+bob,-.004,.502+bob,.057,.078,ivory);
    }
    Limb(cx,top,h,0,.498+bob,knee,.726+bob-.045*swing,.066,.037,color);
    Limb(cx,top,h,knee,.726+bob-.045*swing,ankle,heel,.039,.021,color);
    Limb(cx,top,h,ankle,heel,ankle+.071,heel+.015-.026*Math.Max(0,stride),.026,.019,color);
    double elbow=-.019-.118*stride;
    Limb(cx,top,h,.012,.226+bob,elbow,.389+bob,.039,.028,color);
    Limb(cx,top,h,elbow,.389+bob,.042-.194*stride,.554+bob-.062*stride*stride,.027,.02,color);
   }
  }
  void Comparison(){
   var v=view;
   double scale=Math.Min(65.0/humanHeight,52.0/paintedWidth);
   for(int y=5;y<=93;y++)for(int x=244;x<336;x++)
    v.Tint(x,y,x==244||y==89?0xa2d7be:0x041c25,x==244||y==89?.6:.32);
   for(int y=21;y<89;y++)for(int x=246;x<303;x++){
    int sx=(int)Math.Round(148+(x-274)/scale),sy=(int)Math.Round(ground+(y-88)/scale);
    if(sx<0||sx>=244||sy<0||sy>=v.h)continue;
    int k=sy*v.w+sx;
    if(v.p[k]!=grid[k])v.Dot(x,y,v.p[k]);
   }
   Person(317,88,(int)Math.Round(humanHeight*scale));
  }
  // Longer species are drawn longer here as well. The curve is gentler than
  // in the field so that small plates keep their detail. The person beside
  // the animal shows the true scale.
  static int SpecimenWidth(double meters,int plateW,int plateH,int viewH){
   return Math.Min((int)Math.Round(55.5*Math.Pow(meters,.25)),(viewH-21)*plateW/plateH);
  }
  // Draw one species into a sheet, for the size check.
  internal static void Sheet(string[] names,string file){
   using(var view=new SpecimenView(340,99))
   using(var sheet=new Bitmap(680,99*((names.Length+1)/2)))
   using(var g=Graphics.FromImage(sheet)){
    for(int i=0;i<names.Length;i++)
     g.DrawImageUnscaled(view.Render(db.First(f=>f.name==names[i]),2),i%2*340,i/2*99);
    sheet.Save(file);
   }
  }
  internal static void Verify(Fossil[] all,World s){
   int last=0;
   foreach(var f in all){
    var skin=s.GetSkin(f);
    int width=SpecimenWidth(BodySize.Of(f).length,skin.w,skin.h,99);
    int free=SpecimenWidth(BodySize.Of(f).length,1000,1,99);
    if(width<36||width*skin.h/skin.w>78||free<last)throw new InvalidDataException("Journal size "+f.name);
    last=free;
   }
  }
  public Bitmap Render(Fossil f,double seconds){
   var v=view;
   ScrollGrid(seconds);
   Array.Copy(grid,v.p,grid.Length);
   v.elapsed=v.time=seconds;
   if(f.marine){
    double beat=seconds*(2.8+Rand(33)*1.1);
    v.Marine(new Swimmer{x=v.w/2,y=v.h/2+4,scale=1,direction=1,kick=Math.Sin(beat),pitch=.032*Math.Cos(seconds*.39)},0);
    actor.f=null;inset=false;
    AnimalBox=Changed();
    PersonBox=Rectangle.Empty;
    if(person>0)Person(v.w/2+130,88,(int)Math.Round(1.7*seaWidths[0]/BodySize.Of(f).length));
   }else{
    if(actor.f!=f){
     selectedAt=seconds;
     actor.motion=1;actor.crouch=v.specimenNod=0;actor.mode="walk";
     actor.f=f;actor.x=v.w/2;
     var skin=v.GetSkin(f);
     double meters=BodySize.Of(f).length;
     v.specimenWidth=SpecimenWidth(meters,skin.w,skin.h,v.h);
     int tall=(int)Math.Round(v.specimenWidth*skin.h/(double)skin.w);
     ground=(v.h+tall)/2;
     var gait=StrideFor(actor);
     period=(1.25+1.67*gait.load)*gait.reach;
     // Measure the painted pose once. Several bird plates have substantial
     // clear space above the head. Recentring every step would cancel the gait.
     v.time=actor.stride=0;
     v.DrawBody(actor,ground);
     int top=v.h,bottom=-1,left=v.w,right=-1;
     for(int i=0;i<v.p.Length;i++)if(v.p[i]!=grid[i]){
      int x=i%v.w,y=i/v.w;
      top=Math.Min(top,y);bottom=Math.Max(bottom,y);
      left=Math.Min(left,x);right=Math.Max(right,x);
     }
     int measured=ground,shift=(v.w-left-right)/2;
     ground+=(v.h-top-bottom)/2;
     actor.x+=shift;
     humanHeight=(int)Math.Round((right-left+1)*1.7/meters);
     humanX=v.w/2+(right-left)/2+20+humanHeight/8;
     paintedWidth=right-left+1;
     inset=humanHeight>80;
     if(inset){actor.x-=22;shift-=22;}
     else ground=Math.Min(v.h-7,Math.Max(ground,(v.h+humanHeight)/2));
     int lift=ground-measured;
     AnimalBox=Rectangle.FromLTRB(left+shift-3,top+lift-3,right+shift+4,bottom+lift+4);
     Array.Copy(grid,v.p,grid.Length);
     v.time=seconds;
    }
    Pose(Math.Max(0,seconds-selectedAt));
    v.DrawBody(actor,ground);
    if(actor.crouch>.58){
     int head=Math.Min(inset?220:v.w-24,(int)(actor.x+v.specimenWidth*.41));
     int above=ground-13;
     for(int y=0;y<above;y++)for(int x=head-3;x<=head+20;x++){
      int k=y*v.w+x;
      if(v.p[k]!=grid[k]){above=y-9;break;}
     }
     v.SleepTrail(actor,head,Math.Max(35,above));
    }
    PersonBox=Rectangle.Empty;
    if(person>0){if(inset)Comparison();else Person(humanX,ground,humanHeight);}
   }
   var bits=image.LockBits(new Rectangle(0,0,v.w,v.h),System.Drawing.Imaging.ImageLockMode.WriteOnly,image.PixelFormat);
   try{System.Runtime.InteropServices.Marshal.Copy(v.p,0,bits.Scan0,v.p.Length);}
   finally{image.UnlockBits(bits);}
   return image;
  }
  // Bounds of everything drawn over the grid so far this frame.
  Rectangle Changed(){
   var v=view;
   int top=v.h,bottom=-1,left=v.w,right=-1;
   for(int i=0;i<v.p.Length;i++)if(v.p[i]!=grid[i]){
    int x=i%v.w,y=i/v.w;
    top=Math.Min(top,y);bottom=Math.Max(bottom,y);
    left=Math.Min(left,x);right=Math.Max(right,x);
   }
   return right<0?Rectangle.Empty:Rectangle.FromLTRB(left-3,top-3,right+4,bottom+4);
  }
  public void Dispose(){image.Dispose();}
 }
}
partial class World {
 // Drawn sizes must follow data/sizes.tsv for every species.
 public static void CheckSizes(){
  using(var log=new StreamWriter("sizes.txt")){
   try{
    foreach(int width in new[]{960,210}){
     var s=new World(width,width==960?148:650,17);
     var all=db.GroupBy(f=>f.name).Select(g=>g.First()).OrderBy(f=>BodySize.Of(f).length).ToArray();
     var a=new Animal{age=78,dir=1,facing=1,id=8};
     var shown=new Animal{age=78,dir=1,facing=1};
     for(int lane=0;lane<3;lane++){
      double last=0,smallest=1e9,largest=0;int tallest=0;
      a.lane=shown.lane=lane;
      foreach(var f in all){
       shown.f=a.f=f;
       double span=s.Span(shown);var skin=s.GetSkin(f);
       // The id 0 actor has no individual variation.
       if(span<last-1e-9)throw new InvalidDataException("Field size "+f.name);
       int tall=(int)(s.Span(a)*skin.h/skin.w);
       if(tall>s.Floor(lane)&&s.bands==1)throw new InvalidDataException("Too tall "+f.name);
       last=span;smallest=Math.Min(smallest,span);largest=Math.Max(largest,span);tallest=Math.Max(tallest,tall);
      }
      log.WriteLine("PASS field {0} lane {1}: {2} species, {3:F0} to {4:F0} dots wide, tallest {5}",width,lane,all.Length,smallest,largest,tallest);
     }
     if(width==960){SpecimenView.Verify(all,s);log.WriteLine("PASS journal "+all.Length+" species");}
    }
    string[] lineup={"Archaeopteryx lithographica","Mei long","Velociraptor mongoliensis","Protoceratops andrewsi","Psittacosaurus mongoliensis",
     "Stegosaurus stenops","Triceratops horridus","Tyrannosaurus rex","Brachiosaurus altithorax","Argentinosaurus huinculensis"};
    var field=new World(960,148,17);field.Instant();field.day=.46;field.time=30;
    for(int part=0;part<2;part++){
     field.animals.Clear();
     double x=14;
     foreach(string name in lineup.Where((n,i)=>part==0?i<8:i==1||i==2||i>=7)){
      var d=new Animal{f=db.First(f=>f.name==name),dir=1,facing=1,age=78,lane=2,motion=1,legSpeed=.4,until=100};
      double span=field.Span(d);d.x=x+span*.5;x+=span+18;field.animals.Add(d);
      log.WriteLine("{0}: {1} m, {2:F0} dots",name,BodySize.Of(d.f).length,span);
     }
     field.Frame().Save("sizes-field"+part+".png");
    }
    SpecimenView.Sheet(lineup,"sizes-journal.png");
    log.WriteLine("PASS sizes");
   }catch(Exception e){log.WriteLine("FAIL "+e);Environment.ExitCode=1;}
  }
 }
}
// Size data is independent of encounters, age and sprite magnification.
sealed class BodySize {
 public double length,kg;
 public string lengthBasis,massBasis;
 static readonly Dictionary<string,BodySize> sizes=Load();
 static Dictionary<string,BodySize> Load(){
  var result=new Dictionary<string,BodySize>();
  using(var r=new StreamReader(typeof(World).Assembly.GetManifestResourceStream("sizes.tsv"))){
   var culture=System.Globalization.CultureInfo.InvariantCulture;
   while(!r.EndOfStream){
    var s=r.ReadLine().Split('\t');
    result.Add(s[0],new BodySize{length=double.Parse(s[1],culture),kg=double.Parse(s[3],culture),lengthBasis=s[2],massBasis=s[4]});
   }
  }
  return result;
 }
 public static BodySize Of(Fossil f){return sizes[f.name];}
 static string Value(double n){
  return n.ToString(n>=100?"#,0":n>=1?"0.#":"0.##",System.Globalization.CultureInfo.InvariantCulture);
 }
 public string Length{get{return Value(length);}}
 public string Mass{get{return Value(kg>=1000?kg/1000:kg<1?kg*1000:kg);}}
 public string MassUnit{get{return kg>=1000?"t":kg<1?"g":"kg";}}
}
class Journal:PixelForm {
 static readonly Dictionary<string,string> readings=LoadReadings();
 static Dictionary<string,string> LoadReadings(){
  var entries=new Dictionary<string,string>();
  using(var r=new StreamReader(typeof(Journal).Assembly.GetManifestResourceStream("readings.tsv"))){
   while(!r.EndOfStream){
    string[] row=r.ReadLine().Split('\t');
    if(row.Length==2)entries.Add(row[0],row[1]);
   }
  }
  return entries;
 }
 // One short field-guide note per species (data/notes.tsv: name, note, basis).
 // Facts from the Paleobiology Database; traits from the cited literature.
 static readonly Dictionary<string,string> notes=LoadNotes();
 static Dictionary<string,string> LoadNotes(){
  var entries=new Dictionary<string,string>();
  using(var r=new StreamReader(typeof(Journal).Assembly.GetManifestResourceStream("notes.tsv"))){
   while(!r.EndOfStream){
    string[] row=r.ReadLine().Split('\t');
    if(row.Length>=2&&row[1].Length>0)entries[row[0]]=row[1];
   }
  }
  return entries;
 }
 static string Note(Fossil f){
  string value;
  return notes.TryGetValue(f.name,out value)?value:"";
 }
 // Breaks a note into lines of at most width dots: whole sentences first,
 // otherwise by character, never starting a line with 、 or 。.
 static List<string> Wrap(Pix p,string text,int width){
  var lines=new List<string>();
  int cut=text.IndexOf('。');
  if(cut>0&&cut<text.Length-1&&p.Measure(text.Substring(0,cut+1),Dots.Body)<=width&&p.Measure(text.Substring(cut+1),Dots.Body)<=width){
   lines.Add(text.Substring(0,cut+1));lines.Add(text.Substring(cut+1));
   return lines;
  }
  string rest=text;
  while(rest.Length>0){
   int n=rest.Length;
   while(n>1&&p.Measure(rest.Substring(0,n),Dots.Body)>width)n--;
   if(n<rest.Length&&n>1&&"、。」）".IndexOf(rest[n])>=0)n--;
   lines.Add(rest.Substring(0,n));rest=rest.Substring(n);
  }
  return lines;
 }
 static string Reading(Fossil f){
  if(f.marine)return "エラスモサウルス・プラティウルス";
  string value;
  return readings.TryGetValue(f.name,out value)?value:f.name;
 }
 static string KanaKey(string text){
  var result=new System.Text.StringBuilder();
  foreach(char c in text.Normalize(System.Text.NormalizationForm.FormKC)){
   if(c=='・'||char.IsWhiteSpace(c))continue;
   result.Append(c>='ぁ'&&c<='ゖ'?(char)(c+96):c);
  }
  return result.ToString();
 }
 readonly World world;
 readonly int found;
 static bool showHuman=true;
 readonly List<Discovery> catalog;
 readonly Dictionary<Discovery,List<Animal>> groups=new Dictionary<Discovery,List<Animal>>();
 readonly Dictionary<string,Bitmap> pictures=new Dictionary<string,Bitmap>();
 readonly List<Discovery> shown=new List<Discovery>();
 readonly Animal selected;
 string query="";
 bool live;
 int pick=-1,listTop,peopleTop;
 bool dragThumb;
 int dragOffset;

 // Layout, in dots.
 const int CW=576,CH=362,Split=212;
 const int ListX=8,ListY=88,ListW=188,RowH=34,Rows=7;
 const int HeroX=224,HeroY=102,HeroW=340,HeroH=99;
 const int NoteY=255,BoxY=291,TableY=BoxY+16,PeopleRows=3,PeopleH=16;
 public Journal(World state,Animal pickAnimal=null):base(CW,CH){
  ImeMode=ImeMode.NoControl;
  selected=pickAnimal;world=state;catalog=world.Seen();
  found=catalog.Count;
  foreach(var d in catalog)groups[d]=world.Here(d);
  foreach(var d in world.Unseen().OrderBy(z=>z.f.name)){catalog.Add(d);groups[d]=new List<Animal>();}
  Text="Dinoside  ·  観察手帳";
  RoundCorners();
  clock=new Timer{Interval=30};
  clock.Tick+=delegate{if(Current!=null&&Visible&&WindowState!=FormWindowState.Minimized)Invalidate();};
  clock.Start();
  Filter();
  if(pickAnimal!=null){int i=shown.FindIndex(z=>z.f.name==pickAnimal.f.name);if(i>=0)Select(i);}
 }

 // ---- state ----
 void Filter(){
  var old=Current;
  shown.Clear();
  string q=query.Trim(),kana=KanaKey(q);
  foreach(var d in catalog)if((!live||groups[d].Count>0)&&(d.f.name.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||KanaKey(Reading(d.f)).Contains(kana)||d.f.marine&&(kana=="海"||"首長竜".Contains(kana)||"シュチョウリュウ".Contains(kana))))shown.Add(d);
  int keep=old==null?-1:shown.IndexOf(old);
  listTop=0;
  Select(keep>=0?keep:shown.Count>0?0:-1);
 }
 Discovery Current{get{return pick>=0&&pick<shown.Count?shown[pick]:null;}}
 void Select(int i){
  pick=shown.Count==0?-1:Math.Max(0,Math.Min(shown.Count-1,i));
  if(pick>=0){
   if(pick<listTop)listTop=pick;
   if(pick>=listTop+Rows)listTop=pick-Rows+1;
  }
  ClampList();
  peopleTop=0;
  var d=Current;
  if(d!=null&&selected!=null){int k=groups[d].IndexOf(selected);if(k>=PeopleRows)peopleTop=k-PeopleRows+1;}
  Invalidate();
 }
 void ClampList(){listTop=Math.Max(0,Math.Min(listTop,Math.Max(0,shown.Count-Rows)));}
 void SetFilter(bool present){live=present;Filter();}
 void Type(string text){query=text;Filter();}

 // ---- pictures ----
 Bitmap Sprite(Fossil f,int width,int height){
  var b=world.Portrait(f);
  try{
   double r=Math.Min((double)width/b.Width,(double)height/b.Height);
   int w=Math.Max(1,(int)Math.Round(b.Width*r)),h=Math.Max(1,(int)Math.Round(b.Height*r));
   var small=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
   using(var g=Graphics.FromImage(small)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
    g.DrawImage(b,new Rectangle(0,0,w,h),0,0,b.Width,b.Height,GraphicsUnit.Pixel);
   }
   // Hard edges, as in the game: every dot is either solid or empty.
   var map=new Color[w*h];
   for(int y=0;y<h;y++)for(int x=0;x<w;x++)map[y*w+x]=small.GetPixel(x,y);
   for(int y=0;y<h;y++)for(int x=0;x<w;x++){
    var c=map[y*w+x];
    small.SetPixel(x,y,c.A<110?Color.Transparent:Color.FromArgb(255,c.R,c.G,c.B));
   }
   return small;
  }finally{b.Dispose();}
 }
 Bitmap Picture(Fossil f,int width,int height){
  string key=f.name+"/"+width+"x"+height;Bitmap b;
  if(!pictures.TryGetValue(key,out b))pictures[key]=b=Sprite(f,width,height);
  return b;
 }
 // A fixed camera and elapsed time keep repaints independent of gait speed.
 readonly Timer clock;
 readonly World.SpecimenView preview=new World.SpecimenView(HeroW,HeroH);
 readonly System.Diagnostics.Stopwatch animation=System.Diagnostics.Stopwatch.StartNew();
 void Specimen(Pix p,Discovery d){
  // The 170 cm figure: hovering it shows a dashed outline and a click hides it.
  // While hidden, hovering the animal previews the outline and a click brings it back.
  preview.person=showHuman?(Hovered("human")?1:2):(Hovered("specimen")?1:0);
  p.Image(preview.Render(d.f,animation.Elapsed.TotalSeconds),HeroX,HeroY);
  if(preview.inset&&preview.person>0)p.Text("比較 170cm",HeroX+258,HeroY+7,Dots.Body,Dots.Mint);
  var hero=new Rectangle(HeroX,HeroY,HeroW,HeroH);
  if(showHuman)HeroHit(hero,"human",preview.PersonBox,()=>{showHuman=false;Invalidate();});
  else HeroHit(hero,"specimen",preview.AnimalBox,()=>{showHuman=true;Invalidate();});
 }
 void HeroHit(Rectangle hero,string id,Rectangle box,Action click){
  if(box.IsEmpty)return;
  box.Offset(HeroX,HeroY);
  box.Intersect(hero);
  if(!box.IsEmpty)Hit(id,box.X,box.Y,box.Width,box.Height,click);
 }
 // ---- drawing ----
 static readonly string[] actions={"walk","eat","forage","run","play","sleep","rest","look","hunt","guard","warn","drink","follow","catchup","brood","roost","lead","herd","spar","lock","feed","startled","watch","call","answer","court","fish","raid","glide","chew","settle","cohort","denward","excavate","inspect"};
 static readonly string[] labels={"歩行","採食","餌探し","走行","遊び","睡眠","休息","見回し","狩り","巣の警戒","威嚇","水飲み","追従","親を追う","卵の見守り","寝床探し","群れを先導","群れで移動","対峙","押し合い","肉を食べる","火に気づく","夜空を見上げる","仲間を呼ぶ","呼び声に応える","求愛","魚を捕る","卵を狙う","飛行","咀嚼","腰を下ろす","仲間に合流","巣穴へ移動","穴掘り","倒木を調べる"};
 protected override string CaptionText{get{return "観察手帳";}}
 protected override string HeaderInfo{get{
  return "発見 "+found+"種　 孵化 "+world.births+"頭　 観察 "+(int)(world.time/60)+"分";
 }}
 protected override void Compose(Pix p){
  Sidebar(p);
  Details(p);
 }
 void Sidebar(Pix p){
  p.Fill(0,Head,Split,CH-Head,Dots.Page);
  p.VLine(Split,Head,CH-Head,Dots.Ink);p.VLine(Split-1,Head,CH-Head,Dots.Sand);
  // Search box.
  p.Sunken(8,38,196,19,Dots.White,Dots.Ink);
  p.Pattern(new[]{" ### ","#   #","#   #","#   #"," ### ","    ##","     ##"},13,42,Dots.Muted,Dots.Muted);
  if(query.Length==0)p.Text("名前・かなで検索",26,41,Dots.Body,Dots.Muted);
  else{
   string q=p.Fit(query,154,Dots.Body);
   int tw=p.Text(q,26,41,Dots.Body,Dots.Ink);
   p.VLine(27+tw,41,12,Dots.Teal);
   bool over=Hovered("clear");
   p.Text("×",188,41,Dots.Body,over?Dots.Rust:Dots.Muted);
   Hit("clear",185,39,16,16,()=>Type(""));
  }
  
  Segments(p,"filter",8,62,196,18,new[]{"すべて "+catalog.Count,"出現中！ "+groups.Count(z=>z.Value.Count>0)},live?1:0,i=>SetFilter(i==1));
  // List.
  Hit("list",ListX,ListY,ListW+8,RowH*Rows,null,step=>{listTop+=step*2;ClampList();},false);
  for(int r=0;r<Rows;r++){
   int i=listTop+r;if(i>=shown.Count)break;
   var d=shown[i];int y=ListY+r*RowH;string id="row"+i;
   bool on=i==pick,over=Hovered(id);
   if(on){
    p.Raised(ListX,y,ListW,RowH,Dots.Pine,Dots.Night,Dots.Teal,Dots.Night);
    p.Fill(ListX+1,y+1,3,RowH-2,Dots.Gold);
   }else{
    if(over)p.Fill(ListX,y,ListW,RowH,Dots.White);
    p.HLine(ListX+4,y+RowH-1,ListW-8,Dots.Sand);
   }
   var pic=Picture(d.f,38,23);
   p.Box(ListX+6,y+4,42,26,on?Dots.Paper:Dots.Sand,on?Dots.Night:Dots.Line);
   p.Fill(ListX+7,y+5,40,24,Dots.C(0x20424a));
   for(int u=3;u<40;u+=7)p.VLine(ListX+7+u,y+5,24,Dots.C(0x2c5056));
   for(int v=4;v<24;v+=7)p.HLine(ListX+7,y+5+v,40,Dots.C(0x2c5056));
   p.Image(pic,ListX+8+(38-pic.Width)/2,y+5+(24-pic.Height)/2);
   int left=ListX+53,number=groups[d].Count;
   p.Text(p.Fit(Reading(d.f).Split('・')[0],ListW-56,Dots.Body),left,y+4,Dots.Body,on?Dots.White:Dots.Ink);
   string amount=number+"頭";
   int room=ListW-56-(number>0?p.Measure(amount,Dots.Body)+6:0);
   var words=d.f.name.Split(new[]{' '},2);
   string name=d.f.name;
   if(words.Length==2&&p.Measure(name,Dots.Body)>room)name=name[0]+". "+words[1];
   p.Text(p.Fit(name,room,Dots.Body),left,y+19,Dots.Body,on?Dots.Mint:Dots.Muted);
   if(number>0)p.Right(amount,ListX+ListW-4,y+19,Dots.Body,on?Dots.Gold:Dots.Teal);
   int k=i;Hit(id,ListX,y,ListW,RowH,()=>Select(k),step=>{listTop+=step*2;ClampList();});
  }

  // Scroll bar.
  if(shown.Count>Rows){
   int tx=ListX+ListW+2,th=RowH*Rows;
   p.Box(tx,ListY,6,th,Dots.Sand,Dots.Line);
   Rectangle thumb=Thumb();
   p.Raised(thumb.X,thumb.Y,thumb.Width,thumb.Height,Hovered("thumb")||dragThumb?Dots.Teal:Dots.Shade,Dots.Ink,Dots.White,Dots.Muted);
   Hit("track",tx,ListY,6,th,()=>{},step=>{listTop+=step*2;ClampList();},false);
   Hit("thumb",thumb.X,thumb.Y,thumb.Width,thumb.Height,()=>{},step=>{listTop+=step*2;ClampList();});
  }
  // Footer.
  p.HLine(8,334,196,Dots.Line);
  int kx=8;
  kx+=Key(p,"↑↓",kx,341)+3;
  kx+=p.Text("選択",kx,342,Dots.Body,Dots.Muted)+8;
  kx+=Key(p,"Tab",kx,341)+3;
  p.Text("切替",kx,342,Dots.Body,Dots.Muted);
  p.Right(shown.Count+"種",204,342,Dots.Body,Dots.Pine);
 }
 Rectangle Thumb(){
  int th=RowH*Rows,len=Math.Max(14,th*Rows/Math.Max(1,shown.Count));
  int span=Math.Max(1,shown.Count-Rows);
  int y=ListY+(th-len)*listTop/span;
  return new Rectangle(ListX+ListW+2,y,6,len);
 }
 protected override void OnPress(Point dot){
  if(shown.Count>Rows){
   var t=Thumb();
   if(t.Contains(dot)){dragThumb=true;dragOffset=dot.Y-t.Y;}
   else if(new Rectangle(t.X,ListY,6,RowH*Rows).Contains(dot)){listTop+=dot.Y<t.Y?-Rows:Rows;ClampList();}
  }
 }
 protected override void OnDrag(Point dot){
  if(!dragThumb)return;
  int th=RowH*Rows,len=Thumb().Height;
  int span=Math.Max(1,shown.Count-Rows);
  listTop=(int)Math.Round((double)(dot.Y-dragOffset-ListY)*span/Math.Max(1,th-len));
  ClampList();Invalidate();
 }
 protected override void OnRelease(){dragThumb=false;}

 // Age of the first observed scene, rounded to ten thousand years.
 // Boundaries in Ma from the ICS International Chronostratigraphic Chart 2024/12.
 string HabitatAge(double ma){
  string period=ma<=100.5?"白亜紀後期":ma<=143.1?"白亜紀前期":
   ma<=161.5?"ジュラ紀後期":ma<=174.7?"ジュラ紀中期":ma<=201.4?"ジュラ紀前期":"三畳紀後期";
  return period+"  "+world.AgeText(ma);
 }
 void DrawName(Pix p,int x,Discovery d){
  string full=Reading(d.f);
  var parts=full.Split('・');
  var title=Dots.Title;
  int genus=p.Measure(parts[0],title);
  string species=full.Substring(parts[0].Length);
  if(genus+p.Measure(species,Dots.Body)<=HeroW){
   // Genus in the 16 dot title face, the rest of the reading on the same baseline.
   p.Text(parts[0],x,38,title,Dots.Night);
   p.Text(species,x+genus,40,Dots.Body,Dots.Pine);
   p.Text(d.f.name,x,59,Dots.Body,Dots.Teal);
  }else{
   if(genus<=HeroW&&p.Measure(species,Dots.Body)+12+p.Measure(d.f.name,Dots.Body)<=HeroW){
    p.Text(parts[0],x,38,title,Dots.Night);
    p.Text(species,x,59,Dots.Body,Dots.Pine);
    p.Right(d.f.name,x+HeroW,59,Dots.Body,Dots.Teal);
    return;
   }
   if(p.Measure(full,Dots.Body)<=HeroW)p.Text(full,x,42,Dots.Body,Dots.Night);
   else{
    p.Text(parts[0],x,35,Dots.Body,Dots.Night);
    p.Text(species,x,47,Dots.Body,Dots.Night);
   }
   p.Text(d.f.name,x,61,Dots.Body,Dots.Teal);
  }
 }
 const int MeasureGap=8,MeasureWidth=(HeroW+4-MeasureGap)/2,MeasureHeight=22;
 // A stepped contour keeps the corners crisp at every integer zoom.
 static readonly int[] cornerInset={4,2,1,1};
 static void MeasurePanel(Pix p,int x,int y,int width,int height,Color fill){
  int rows=cornerInset.Length;
  p.Fill(x,y+rows,width,height-2*rows,fill);
  for(int j=0;j<rows;j++){
   int inset=cornerInset[j];
   p.HLine(x+inset,y+j,width-2*inset,fill);
   p.HLine(x+inset,y+height-1-j,width-2*inset,fill);
  }
 }
 void Measurement(Pix p,int left,string label,string number,string unit){
  int top=HeroY-5-MeasureHeight,y=top+5;
  MeasurePanel(p,left,top,MeasureWidth,MeasureHeight,Dots.Line);
  MeasurePanel(p,left+1,top+1,MeasureWidth-2,MeasureHeight-2,Dots.White);
  p.Text(label,left+10,y,Dots.Body,Dots.Pine);
  int right=left+MeasureWidth-10;
  p.Right(unit,right,y,Dots.Body,Dots.Pine);
  p.Right(number,right-p.Measure(unit,Dots.Body)-4,y-6,Dots.Latin,Dots.Teal);
 }
 void Details(Pix p){
  int x=HeroX;
  var d=Current;
  if(d==null){
   p.Center("条件に合う生き物がいません",x,HeroW,148,Dots.Body,Dots.Ink);
   Button(p,"reset",x+HeroW/2-65,171,130,24,"すべての種を表示",true,()=>{query="";SetFilter(false);});
   return;
  }
  DrawName(p,x,d);
  var size=BodySize.Of(d.f);
  Measurement(p,x-2,"Length",size.Length,"m");
  Measurement(p,x-2+MeasureWidth+MeasureGap,"Weight",size.Mass,size.MassUnit);
  int count=groups[d].Count;
  p.Box(x-2,HeroY-2,HeroW+4,HeroH+23,Dots.Night,Dots.Ink);
  Specimen(p,d);
  int strip=HeroY+HeroH;
  p.HLine(x,strip,HeroW,Dots.C(0x87b8ac));
  int end=x+6+p.Text(HabitatAge(d.date),x+6,strip+4,Dots.Body,Dots.Gold);
  string site=String.IsNullOrEmpty(d.f.bed)?d.f.region:d.f.bed;
  string place=(d.f.cc+"  "+site).Trim();
  if(place.Length>0){
   place=p.Fit(place,x+HeroW-end-26,Dots.Body);
   p.Pattern(new[]{"  ### "," #####"," ## ##"," #####","  ### ","   #  "},x+HeroW-17-p.Measure(place,Dots.Body),strip+7,Dots.Mint,Dots.Mint);
   p.Right(place,x+HeroW-6,strip+4,Dots.Body,Dots.White);
  }
  Stat(p,x,0,"現在",count,"頭",new[]{" #  #  # "," ## ## ##"," ## ## ##","    +    ","  +++++  "," +++++++ "," +++++++ ","  +++++  "});
  Stat(p,x,1,"孵化",d.hatches,"頭",new[]{"   ###   ","  #+++#  "," #++#++# "," #+++++# ","#+++#+++#","#+#+++++#","#+++++++#"," #+++++# ","  #####  "});
  Stat(p,x,2,"最長",d.generation,"世代",new[]{"   ###   ","   #+#   ","   ###   ","    #    "," ####### "," #     # ","###   ###","#+#   #+#","###   ###"});
  var lines=Wrap(p,d.f.marine?"胴よりも長い首と小さな頭を持つ首長竜。四枚のひれで水をかき、ゆったりと泳ぐ。":Note(d.f),HeroW-14);
  if(lines.Count>0&&lines[0].Length>0){
   p.Box(x-2,NoteY-7,HeroW+4,40,Dots.White,Dots.Line);
   for(int i=0;i<lines.Count&&i<2;i++)p.Text(lines[i],x+7,NoteY+i*15,Dots.Body,Dots.Ink);
  }
  {
   p.Box(x-2,BoxY,HeroW+4,PeopleRows*PeopleH+18,Dots.White,Dots.Line);
   p.Fill(x-1,BoxY+1,HeroW+2,15,Dots.Pine);
   string[] heads={"個体番号","成長段階","世代","行動","親の番号"};
   int[] cols={6,76,138,198,284};
   for(int i=0;i<heads.Length;i++)p.Text(heads[i],x+cols[i],BoxY+2,Dots.Body,Dots.White);
   for(int r=1;r<PeopleRows;r++)p.HLine(x,TableY+r*PeopleH-1,HeroW,Dots.Page);
   var people=groups[d];
   peopleTop=Math.Max(0,Math.Min(peopleTop,people.Count-PeopleRows));
   Hit("people",x-2,BoxY,HeroW+4,PeopleRows*PeopleH+18,null,step=>{peopleTop+=step;},false);
   for(int r=0;r<PeopleRows;r++){
    int i=peopleTop+r;if(i>=people.Count)break;
    var a=people[i];int y=TableY+r*PeopleH;
    if(a==selected)p.Fill(x-1,y,HeroW+2,PeopleH,Dots.Mint);
    else if(r%2==1)p.Fill(x-1,y,HeroW+2,PeopleH,Dots.Page);
    int action=Array.IndexOf(actions,a.mode);
    p.Text("#"+a.id,x+cols[0],y+1,Dots.Body,Dots.Teal);
    if(d.f.marine){
     p.Text("—",x+cols[1],y+1,Dots.Body,Dots.Muted);
     p.Text("—",x+cols[2],y+1,Dots.Body,Dots.Muted);
     p.Text("遊泳",x+cols[3],y+1,Dots.Body,Dots.Ink);
     p.Text("—",x+cols[4],y+1,Dots.Body,Dots.Muted);
     continue;
    }
    string stage=a.age<40?"幼体":a.age>a.life*.8?"老齢":"成体";
    p.Text(stage,x+cols[1],y+1,Dots.Body,Dots.Ink);
    p.Text("第"+a.generation+"世代",x+cols[2],y+1,Dots.Body,Dots.Ink);
    string label=action>=0?labels[action]:"—";
    if(World.High(a)){
     if(a.mode=="eat")label="木の葉を食べる";
     else if(a.mode=="forage")label="枝葉を探す";
    }
    p.Text(label,x+cols[3],y+1,Dots.Body,Dots.Ink);
    p.Text(a.parentId>0?"#"+a.parentId:"—",x+cols[4],y+1,Dots.Body,Dots.Muted);
   }
   if(people.Count>PeopleRows){
    int th=PeopleRows*PeopleH,len=Math.Max(8,th*PeopleRows/people.Count);
    int ty=TableY+(th-len)*peopleTop/Math.Max(1,people.Count-PeopleRows);
    p.Fill(x+HeroW-3,TableY,3,th,Dots.Sand);p.Fill(x+HeroW-3,ty,3,len,Dots.Shade);
   }
  }
 }
 void Stat(Pix p,int x,int index,string label,int value,string unit,string[] icon){
  int left=x+index*114,y=NoteY-24;
  if(index>0)p.VLine(left-2,y-4,20,Dots.Line);
  p.Pattern(icon,left+4,y+1,Dots.Pine,Dots.Amber);
  p.Text(label,left+18,y,Dots.Body,Dots.Muted);
  int right=left+106-p.Measure(unit,Dots.Body);
  p.Text(unit,right,y,Dots.Body,Dots.Pine);
  string number=value.ToString();
  bool large=p.Measure(number,Dots.Latin)<=right-left-46;
  p.Right(number,right-2,large?y-7:y,large?Dots.Latin:Dots.Body,Dots.Teal);
 }

 // ---- keyboard ----
 protected override bool ProcessCmdKey(ref Message msg,Keys key){
  switch(key){
   case Keys.Up:Select(pick-1);return true;
   case Keys.Down:Select(pick+1);return true;
   case Keys.PageUp:Select(pick-Rows);return true;
   case Keys.PageDown:Select(pick+Rows);return true;
   case Keys.Control|Keys.Home:Select(0);return true;
   case Keys.Control|Keys.End:Select(shown.Count-1);return true;
   case Keys.Tab:SetFilter(!live);return true;
   case Keys.Escape:if(query.Length>0)Type("");else Close();return true;
   case Keys.Back:if(query.Length>0)Type(query.Substring(0,query.Length-1));return true;
   case Keys.Control|Keys.Back:Type("");return true;
   case Keys.Control|Keys.F:Type("");return true;
   case Keys.Control|Keys.V:
    try{if(Clipboard.ContainsText())Type((query+Clipboard.GetText()).Replace("\r"," ").Replace("\n"," "));}catch(Exception){}
    return true;
  }
  return base.ProcessCmdKey(ref msg,key);
 }
 protected override void OnKeyPress(KeyPressEventArgs e){
  base.OnKeyPress(e);
  char c=e.KeyChar;
  if(c>=' '&&c!=127&&query.Length<40){Type(query+c);e.Handled=true;}
 }

 // ---- checks used by "Dinoside.exe continuity" ----
 internal void VerifyControls(){
  using(var bitmap=new Bitmap(1,1))
  using(var graphics=Graphics.FromImage(bitmap)){
   var p=new Pix(graphics);
   foreach(var entry in readings){
    if(p.Measure(entry.Key,Dots.Body)>HeroW||entry.Value.Split('・').Any(z=>p.Measure(z,Dots.Body)>HeroW-12))
     throw new InvalidDataException("Name too wide "+entry.Key);
    if(!notes.ContainsKey(entry.Key))throw new InvalidDataException("No note "+entry.Key);
   }
   foreach(var entry in notes)
    if(Wrap(p,entry.Value,HeroW-14).Count>2)throw new InvalidDataException("Note too long "+entry.Key);
   foreach(var d in catalog){
    var size=BodySize.Of(d.f);
    int room=MeasureWidth-10-Math.Max(p.Measure("Length",Dots.Body),p.Measure("Weight",Dots.Body))-8-4-10;
    if(size.length<=0||size.kg<=0||p.Measure(size.Length,Dots.Latin)+p.Measure("m",Dots.Body)>room||
       p.Measure(size.Mass,Dots.Latin)+p.Measure(size.MassUnit,Dots.Body)>room)throw new InvalidDataException("Size label "+d.f.name);
   }
  }
  Type("!!missing!!");
  using(Render()){}
  if(shown.Count!=0||Current!=null)throw new InvalidDataException("empty search");
  Type("");
  SetFilter(true);
  if(shown.Count!=groups.Count(z=>z.Value.Count>0))throw new InvalidDataException("present filter");
  SetFilter(false);
  if(shown.Count!=catalog.Count)throw new InvalidDataException("all filter");
  if(catalog.Count!=catalog.Select(z=>z.f.name).Distinct().Count())throw new InvalidDataException("Duplicate taxon");
  if(found<catalog.Count){
   Select(found);
   using(var bmp=Render())bmp.Save("journal-unseen.png");
   if(groups[Current].Count!=0||world.Seen().Count!=found)throw new InvalidDataException("Preview counted as a discovery");
  }
  if(shown.Count>0){
   Select(shown.IndexOf(shown.OrderByDescending(z=>Reading(z.f).Length).First()));
   using(Render()){}
   Select(shown.Count-1);
   using(Render()){}
   var d=Current;
   Type(Reading(d.f));
   if(Current!=d)throw new InvalidDataException("kana search");
   if(KanaKey("てぃらのさうるす れっくす")!=KanaKey(readings["Tyrannosaurus rex"]))throw new InvalidDataException("hiragana");
   Type(d.f.name.ToUpperInvariant());
   if(Current!=d)throw new InvalidDataException("search");
   Type("");
   if(Current!=d||pick<listTop||pick>=listTop+Rows)throw new InvalidDataException("selection kept");
  }
  using(Render()){}
 }
 protected override void Dispose(bool disposing){
  if(disposing){
   clock.Dispose();
   preview.Dispose();
   foreach(var b in pictures.Values)b.Dispose();
  }
  base.Dispose(disposing);
 }
}
