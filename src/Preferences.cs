using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

partial class World {
 public enum Event { Fire,Storm,Volcano,Hunt,Duel,Herd,Stars,Call,Wind }
 public static readonly int[] standardOdds={3,26,18,8,14,72,70,65,76};
 public int[] odds=(int[])standardOdds.Clone();
 bool Chance(Event kind){return R()*100<odds[(int)kind];}
 bool MeteorEnabled(int seed){return Rand(seed+211)*100<odds[(int)Event.Stars];}
 // Scenes that can be chosen: land, sea, nest, volcano, ford, jungle, polar night, estuary.
 public const int SceneCount=8;
 public int focus=-1,rate=1;
 public bool calm,eco,alwaysOnTop;
 public static readonly double[] speeds={.5,1,1.5,2};
 public void ReadSettings(string path){
  if(!File.Exists(path))return;
  string[] lines;
  try{lines=File.ReadAllLines(path);}catch(IOException){return;}catch(UnauthorizedAccessException){return;}
  if(lines.Length<2)return;
  try{zone=TimeZoneInfo.FindSystemTimeZoneById(lines[0]);}
  catch(TimeZoneNotFoundException){}catch(InvalidTimeZoneException){}
  geological=lines[1]=="Ma";
  if(lines.Length<7)return;
  int n;
  if(int.TryParse(lines[2],out n)&&n>=-1&&n<SceneCount)focus=n;
  if(int.TryParse(lines[3],out n)&&n>=0&&n<speeds.Length)rate=n;
  // Files written before version 2 always had "always on top" on; it is now off unless chosen again.
  calm=lines[4]=="1";eco=lines[5]=="1";alwaysOnTop=lines.Length>=8&&lines[6]!="0";
  if(lines.Length>8){
   string[] values=lines[8].Split(',');
   for(int i=0;i<odds.Length&&i<values.Length;i++)
    if(int.TryParse(values[i],out n)&&n>=0&&n<=100)odds[i]=n;
   odds[1]=Math.Min(odds[1],100-odds[0]);
  }
  if(calm&&focus==3)focus=-1;
 }
 public void WriteSettings(string path){
  var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  File.WriteAllLines(tmp,new[]{zone.Id,geological?"Ma":"BC",focus.ToString(),rate.ToString(),calm?"1":"0",eco?"1":"0",alwaysOnTop?"1":"0","3",String.Join(",",odds)});
  if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }
 public int Current{get{return jungle?5:episode;}}
 // Saves keep Current; the polar night and the estuary are stored there as ordinary land.
 public bool Shows(int id){
  return id==6?episode==0&&!jungle&&tundra!=null&&dayOffset>0:id==7?Delta:Current==id;
 }
 public bool Resident{get{return (focus==0&&episode==0)||(focus==5&&jungle);}}
 public void LoadClock(bool restored){
  ReadSettings(clockPath);
  if(!restored&&focus>=0&&!Shows(focus))Choose(focus);
  ApplyOptions();
 }
 bool instantStart;
 public void Instant(){instantStart=true;}
 public void Choose(int id){
  if(id==3&&calm)return;
  if(id==episode&&id==4)fordVisits%=15;
  visit=id;
  Begin(id);Instant();
 }
 public void Advance(){
  instantStart=false;
  if(focus>=0)Begin(focus);
  else Next();
 }
 public void ApplyOptions(){
  if(calm){
   storm=fire=0;
   foreach(var a in animals){
    if(a.mode=="hunt"||a.mode=="run"||a.mode=="warn"||a.mode=="startled"||a.mode=="feed"||a.mode=="lock"||a.mode=="spar")a.Act("look",time+2);
    a.alertAt=a.alarmUntil=a.attack=a.burningUntil=0;
   }
   if(episode==3)Choose(0);
  }
 }
 public void PickClock(Form owner){
  var strip=owner as Strip;
  using(var dialog=new ViewerOptions(this,strip)){
   if(dialog.ShowDialog(owner)!=DialogResult.OK)return;
   dialog.Apply(this);
   if(strip!=null&&strip.SelectedSize!=dialog.Pixels)strip.SetSize(dialog.Pixels);
   try{WriteSettings(clockPath);}
   catch(IOException){SaveError(owner);}
   catch(UnauthorizedAccessException){SaveError(owner);}
  }
 }
 static void SaveError(Form owner){
  MessageBox.Show(owner,"このフォルダーには、設定を保存できませんでした。\n今回だけ、選んだ設定で表示します。","Dinoside");
 }
 // Pick every scene in the dialog, then let it repeat, save and reload.
 static void CheckChoices(){
  string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".ini");
  try{
   foreach(var size in new[]{new Size(960,148),new Size(210,650)})for(int id=0;id<SceneCount;id++){
    var s=new World(size.Width,size.Height,90+id);
    if(id==0)s.Choose(1);
    using(var form=new ViewerOptions(s)){form.ChooseFocus(id);form.Apply(s);}
    if(s.focus!=id||!s.Shows(id))throw new Exception("Scene choice "+id);
    int repeats=0;double before=0;
    for(int i=0;i<4500;i++){
     s.Step(.1);
     if(s.elapsed<before)repeats++;
     before=s.elapsed;
     if(!s.Shows(id))throw new Exception("Scene left "+id);
    }
    s.Frame();
    if(s.Resident!=(repeats==0))throw new Exception("Scene repeat "+id);
    s.WriteSettings(path);
    var copy=Decode(s.Encode());copy.ReadSettings(path);
    if(copy.focus!=id||!copy.Shows(id))throw new Exception("Scene reload "+id);
   }
  }finally{if(File.Exists(path))File.Delete(path);}
 }
 public void CheckSettings(){
  using(var form=new ViewerOptions(this)){
   form.ShowInTaskbar=false;form.Opacity=0;form.TopMost=false;
   form.Shown+=(sender,args)=>{
    using(var shot=form.Render())shot.Save("options.png");
    form.CheckEvents();
    form.CheckScenes();
    form.CheckHeader();
   };
   form.ShowDialog();
  }
  CheckChoices();
  string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".ini");
  try{
   var check=new World(210,650,81);
   check.focus=4;check.rate=2;check.zone=TimeZoneInfo.Utc;check.calm=true;check.eco=true;check.alwaysOnTop=false;
   check.odds[8]=22;check.odds[0]=7;check.WriteSettings(path);check.WriteSettings(path);
   var load=new World(960,148,80);load.ReadSettings(path);
   if(load.odds[8]!=22||load.odds[0]!=7||!load.calm||!load.eco||load.alwaysOnTop||load.rate!=2||load.focus!=4||load.zone.Id!=check.zone.Id)throw new Exception("Settings");
   check.alwaysOnTop=true;check.WriteSettings(path);load.ReadSettings(path);
   if(!load.alwaysOnTop)throw new Exception("Settings on top");
   var lines=File.ReadAllLines(path);File.WriteAllLines(path,lines.Take(7).ToArray());load.ReadSettings(path);
   if(load.alwaysOnTop)throw new Exception("Settings migration");
   load.focus=-1;
   for(int i=0;i<12000;i++){
    load.Step(.1);
    if(load.episode==3||load.fights+load.fires+load.storms>0)throw new Exception("Quiet mode");
   }
  }finally{if(File.Exists(path))File.Delete(path);}
 }
}
class ViewerOptions:PixelForm {
 // Listed in the order of the number keys. focus is the value kept in clock.ini; -1 tours every scene.
 class Scenery {public int focus;public string name,note;}
 static readonly Scenery[] scenes={
  new Scenery{focus=-1,name="おまかせで旅する",note="いろいろな時代と場所を、順番にめぐります。\n次はどんな恐竜に会えるでしょうか？"},
  new Scenery{focus=0,name="ひとつの陸地を見守る",note="同じ陸地にとどまって、\n親から子へと続くくらしを見守りましょう。"},
  new Scenery{focus=1,name="首長竜の泳ぐ海",note="魚の群れが行きかう海です。\n首長竜がゆったりと泳ぐすがたをながめましょう。"},
  new Scenery{focus=2,name="マイアサウラの巣",note="マイアサウラの親子がくらす巣です。\nそっとのぞいてみましょう。"},
  new Scenery{focus=3,name="噴火する火山",note="火山が噴火します！　恐竜たちは逃げられるでしょうか？\n選ぶと「穏やかに過ごす」はオフになります。"},
  new Scenery{focus=4,name="浅瀬を渡る群れ",note="トリケラトプスやセントロサウルスなどの群れが、\n水しぶきをあげて浅瀬を渡ります。"},
  new Scenery{focus=6,name="オーロラの極地",note="北の果ての、長い夜です。\n空にかがやくオーロラを見上げてみましょう。"},
  new Scenery{focus=7,name="スピノサウルスの河口",note="スピノサウルスやバリオニクスのなかまが、\n川に入って魚をねらいます。"},
  new Scenery{focus=5,name="緑ゆたかなジャングル",note="木々が空をおおう、深い森です。\nしげみの中のくらしを見守りましょう。"}
 };
 static readonly string[] rates={"0.5倍","1倍","1.5倍","2倍"};
 readonly List<TimeZoneInfo> zones=TimeZoneInfo.GetSystemTimeZones().ToList();
 readonly bool failed;
 int choice,speed,zone,zoneTop;
 bool calm,economy,pinned,geological,picking;
 // Layout, in dots.
 const int CW=440,CH=366,SceneY=57,SceneH=18,SideX=236,SideW=186,TalkY=280,TalkH=42;
 const int ZoneRows=14,ZoneH=14,ZoneX=12,ZoneY=74,ZoneW=416;

 readonly Strip strip;
 public int Pixels;
 int ShownPixels{get{return strip==null?(Pixels==0?148:Pixels):strip.LimitSize(Pixels);}}
 void SizeBy(int delta){
  int px=Math.Max(1,ShownPixels+delta);
  Pixels=strip==null?Math.Max(80,Math.Min(600,px)):strip.LimitSize(px);
 }
 bool editing;
 int[] chances;
 static readonly string[] events={"山火事","嵐","火山の噴火","狩り","争い","群れの移動","流れ星","仲間の呼び合い","風"};
 static readonly string[] eventNotes={
  "草木の多い陸地で、天気が変わるときに起こります。\n嵐とあわせて100%まで増やせます。",
  "陸地で、天気が変わるときにやってきます。\n山火事とあわせて100%まで増やせます。",
  "「おまかせで旅する」のとちゅうで、\n火山の噴火に出会う確率です。",
  "肉食の恐竜が、狩りに出る確率です。\nおなかがすいているほど、出かけやすくなります。",
  "植物食の恐竜どうしが、力をくらべます。\n31秒ごとに、起こるかどうかが決まります。",
  "仲間と連れだって歩きます。\n26秒ごとに、起こるかどうかが決まります。",
  "夜空に星が流れます。\n17秒ごとに、起こるかどうかが決まります。",
  "近くの仲間と、鳴き声をかわします。\n33秒ごとに、起こるかどうかが決まります。",
  "風がふいて、草木がゆれます。\n9秒ごとに決まり、嵐のときはいつでもふきます。"
 };
 void ChangeChance(int i,int delta){
  int max=i<2?100-chances[1-i]:100;
  chances[i]=Math.Max(0,Math.Min(max,chances[i]+delta));
 }
 public void CheckEvents(){
  editing=true;
  using(var shot=Render())shot.Save("odds.png");
  ChangeChance(0,100);if(chances[0]+chances[1]!=100)throw new Exception("weather sum");
  ChangeChance(0,-200);if(chances[0]!=0)throw new Exception("fire off");
  editing=false;
 }
 // Every scene can be picked, and no line runs out of the message window.
 public void CheckScenes(){
  if(!scenes.Select(s=>s.focus).OrderBy(n=>n).SequenceEqual(Enumerable.Range(-1,World.SceneCount+1)))throw new Exception("Scene list");
  using(var bitmap=new Bitmap(1,1))using(var graphics=Graphics.FromImage(bitmap)){
   var p=new Pix(graphics);
   foreach(var note in scenes.Select(s=>s.note).Concat(eventNotes).Concat(tips.Values)){
    var lines=note.Split('\n');
    if(lines.Length>2||lines.Any(z=>p.Measure(z,Dots.Body)>CW-40))throw new Exception("Message too long "+note);
   }
  }
 }
 // ---- message window ----
 static readonly Dictionary<string,string> tips=new Dictionary<string,string>{
  {"speed","時間の進む速さを選びましょう。\nゆっくりながめることも、先を急ぐこともできます。"},
  {"calm","嵐や山火事、噴火、狩り、争いが起こらなくなります。\nのんびりながめたいときにおすすめです。"},
  {"eco","動きを1秒に12コマまでおさえて、\nパソコンの電力を節約します。"},
  {"pin","ほかのウィンドウよりも手前に表示します。\n恐竜たちが、いつでも見えるようになります。"},
  {"age","オンにすると「150 Ma」、\nオフにすると「紀元前15000万年」のように表示します。"},
  {"size","ウィンドウの大きさを変えます。\n画面の中央に近い側の端をドラッグしても変更できます。"},
  {"autoSize","画面にあわせて、\nちょうどいい大きさにします。"},
  {"zone","時計に表示する地域を選びましょう。"},
  {"events","嵐や狩り、流れ星などの起こりやすさを、\nひとつずつ変えられます。"},
  {"resetOdds","出来事の起こりやすさを、\nすべて最初の数字にもどします。"},
  {"back","鑑賞設定にもどります。\n変えた数字は、「決定」を選ぶと保存されます。"},
  {"cancel","何も変えずに、\n恐竜たちの世界へもどります。"},
  {"save","この設定を保存して、\n恐竜たちの世界へもどります。"},
  {"odds","見たい出来事の起こりやすさを変えましょう。\nバーの上でクリックしたり、ホイールを回したりもできます。"},
  {"oddsCalm","「穏やかに過ごす」がオンのあいだは、\n山火事、嵐、噴火、狩り、争いは起こりません。"}
 };
 static int Suffix(string id,string prefix){
  int n;
  return id!=null&&id.StartsWith(prefix)&&int.TryParse(id.Substring(prefix.Length),out n)?n:-1;
 }
 // Explains whatever is under the pointer, otherwise the chosen scene.
 string Message(){
  string id=Hover,tip;
  if(editing){
   foreach(var prefix in new[]{"minus","plus","rate"}){int i=Suffix(id,prefix);if(i>=0)return eventNotes[i];}
   if(id!=null&&tips.TryGetValue(id,out tip))return tip;
   return tips[calm?"oddsCalm":"odds"];
  }
  int scene=Suffix(id,"scene");
  if(scene>=0)return scenes[scene].note;
  if(Suffix(id,"speed")>=0)return tips["speed"];
  if(id=="less"||id=="more")return tips["size"];
  if(id!=null&&tips.TryGetValue(id,out tip))return tip;
  return scenes[choice].note;
 }
 void Talk(Pix p){
  MeasurePanel(p,8,TalkY,CW-16,TalkH,Dots.Night);
  MeasurePanel(p,9,TalkY+1,CW-18,TalkH-2,Dots.Leaf);
  MeasurePanel(p,11,TalkY+3,CW-22,TalkH-6,Dots.White);
  var lines=Message().Split('\n');
  for(int i=0;i<lines.Length;i++)p.Text(lines[i],20,TalkY+7+i*15,Dots.Body,Dots.Ink);
 }
 static void Panel(Pix p,int x,int y,int w,int h){
  MeasurePanel(p,x,y,w,h,Dots.Line);
  MeasurePanel(p,x+1,y+1,w-2,h-2,Dots.White);
 }
 void Footer(Pix p){
  p.HLine(0,330,CW,Dots.Line);p.Fill(0,331,CW,CH-331,Dots.Sand);
  Button(p,"save",CW-88,338,76,22,"決定",true,Save);
 }
 void EventEditor(Pix p){
  Panel(p,8,36,CW-16,238);
  Caption(p,"出来事の起こりやすさ",18,42);
  for(int i=0;i<events.Length;i++){
   int k=i,y=58+23*i;
   bool over=Hovered("rate"+i)||Hovered("minus"+i)||Hovered("plus"+i);
   if(over)p.Fill(14,y,CW-28,23,Dots.Page);
   if(i>0)p.HLine(18,y,CW-36,Dots.Page);
   if(over)p.Pattern(cursor,18,y+8,Dots.Teal,Dots.Teal);
   p.Text(events[i],28,y+6,Dots.Body,i<5?Dots.Rust:Dots.Pine);
   Button(p,"minus"+i,130,y+2,22,20,"−",false,()=>ChangeChance(k,-1),chances[k]>0);
   p.Box(160,y+8,202,8,Dots.Sand,Dots.Ink);
   p.Fill(161,y+9,chances[i]*2,6,i<5?Dots.Rust:Dots.Teal);
   Hit("rate"+i,158,y,206,23,()=>ChangeChance(k,(int)Math.Round((Mouse.X-161)/2.0)-chances[k]),
    step=>ChangeChance(k,-step*5));
   Button(p,"plus"+i,368,y+2,22,20,"+",false,()=>ChangeChance(k,1),chances[k]<(i<2?100-chances[1-i]:100));
   p.Right(chances[i]+"%",421,y+6,Dots.Body,Dots.Ink);
  }
  Talk(p);
  Footer(p);
  Button(p,"resetOdds",12,338,106,22,"最初にもどす",false,()=>chances=(int[])World.standardOdds.Clone());
  Button(p,"back",CW-172,338,76,22,"もどる",false,()=>editing=false);
 }
 static readonly string[] cursor={"##   ","#### ","#####","#### ","##   "};
 public ViewerOptions(World world,Strip owner=null):base(CW,CH){
  strip=owner;Pixels=owner==null?0:strip.SelectedSize;
  Text="Dinoside  ·  鑑賞設定";
  RoundCorners();
  failed=world.saveFailed;chances=(int[])world.odds.Clone();
  choice=Math.Max(0,Array.FindIndex(scenes,s=>s.focus==world.focus));speed=world.rate;
  calm=world.calm;economy=world.eco;pinned=world.alwaysOnTop;geological=world.geological;
  zone=Math.Max(0,zones.FindIndex(z=>z.Id==world.zone.Id));
 }
 // The volcano and the quiet mode exclude each other.
 void Choose(int i){choice=i;if(scenes[i].focus==3)calm=false;}
 public void ChooseFocus(int focus){Choose(Array.FindIndex(scenes,s=>s.focus==focus));}
 void Calm(){calm=!calm;if(calm&&scenes[choice].focus==3)choice=0;}
 void Save(){DialogResult=DialogResult.OK;}
 void OpenZones(){picking=true;zoneTop=Math.Max(0,Math.Min(zone-ZoneRows/2,zones.Count-ZoneRows));}
 void PickZone(int i){zone=Math.Max(0,Math.Min(zones.Count-1,i));if(zone<zoneTop)zoneTop=zone;if(zone>=zoneTop+ZoneRows)zoneTop=zone-ZoneRows+1;}

 protected override string CaptionText{get{return "鑑賞設定";}}
 protected override string HeaderInfo{get{return failed?"自動保存ができませんでした":"";}}
 protected override void Compose(Pix p){
  p.Fill(0,Head,CW,CH-Head,Dots.Page);
  if(editing){EventEditor(p);return;}
  // Scene. The key caps also work in the game window.
  Panel(p,8,36,212,188);
  Caption(p,"どの場面をながめる？",18,42);
  for(int i=0;i<scenes.Length;i++){
   int y=SceneY+i*SceneH,k=i;string id="scene"+i;
   bool on=i==choice,off=scenes[i].focus==3&&calm;
   if(on){
    p.Raised(14,y,200,SceneH,Dots.Pine,Dots.Night,Dots.Teal,Dots.Night);
    p.Pattern(cursor,20,y+6,Dots.Gold,Dots.Gold);
   }else if(Hovered(id))p.Fill(14,y,200,SceneH,Dots.Page);
   p.Text(scenes[i].name,31,y+3,Dots.Body,on?Dots.White:off?Dots.Shade:Dots.Ink);
   if(i>0)Key(p,i.ToString(),195,y+2);
   Hit(id,14,y,200,SceneH,()=>Choose(k));
  }
  // Display.
  Panel(p,226,36,206,188);
  Caption(p,"時間の速さ",SideX,42);
  Segments(p,"speed",SideX,57,SideW,18,rates,speed,i=>speed=i);
  Caption(p,"見えかた",SideX,82);
  Switch(p,"calm",SideX+2,99,SideW-4,"穏やかに過ごす",null,calm,Calm);
  Switch(p,"eco",SideX+2,117,SideW-4,"電力を節約する",null,economy,()=>economy=!economy);
  Switch(p,"pin",SideX+2,135,SideW-4,"いつも手前に表示する",null,pinned,()=>pinned=!pinned);
  Switch(p,"age",SideX+2,153,SideW-4,"地質年代で表示する",null,geological,()=>geological=!geological);
  Caption(p,strip!=null&&strip.VerticalBand?"ウィンドウの幅":"ウィンドウの高さ",SideX,177);
  Button(p,"less",SideX,193,25,21,"−",false,()=>SizeBy(-8));
  p.Center(ShownPixels+" px",SideX+26,62,198,Dots.Body,Dots.Ink);
  Button(p,"more",SideX+89,193,25,21,"+",false,()=>SizeBy(8));
  Button(p,"autoSize",SideX+SideW-64,193,64,21,"おまかせ",Pixels==0,()=>Pixels=0);
  // Time zone.
  bool zo=Hovered("zone");
  Panel(p,8,230,CW-16,24);
  Caption(p,"時計の地域",18,236);
  p.Sunken(92,233,CW-106,18,zo?Dots.Paper:Dots.White,Dots.Ink);
  p.Text(p.Fit(zones.Count>0?zones[zone].DisplayName:"",CW-134,Dots.Body),98,236,Dots.Body,Dots.Ink);
  p.Pattern(new[]{"#######"," ##### ","  ###  ","   #   "},CW-28,240,Dots.Teal,Dots.Teal);
  Hit("zone",8,230,CW-16,24,OpenZones);
  // Keys.
  int x=12;
  foreach(var k in new[]{"Space|止める","N|次へ行く","S|写真","J|手帳","矢印|置く場所","Esc|終わる"}){
   var part=k.Split('|');x+=Key(p,part[0],x,260)+3;x+=p.Text(part[1],x,261,Dots.Body,Dots.Muted)+8;
  }
  Talk(p);
  Footer(p);
  Button(p,"events",12,338,130,22,"出来事の起こりやすさ",false,()=>editing=true);
  Button(p,"cancel",CW-172,338,76,22,"やめる",false,()=>{DialogResult=DialogResult.Cancel;});
  if(picking)ZonePicker(p);
 }
 void ZonePicker(Pix p){
  // Dim the dialog and float the list above it.
  p.Fill(0,0,CW,CH,Color.FromArgb(120,16,30,26));
  Hit("close",0,0,CW,CH,()=>{picking=false;},null,false);
  int h=ZoneRows*ZoneH+24;
  p.Fill(ZoneX+2,ZoneY-18+2,ZoneW,h,Dots.Ink);
  p.Box(ZoneX,ZoneY-18,ZoneW,h,Dots.Paper,Dots.Ink);
  p.Fill(ZoneX+1,ZoneY-17,ZoneW-2,15,Dots.Pine);
  p.Text("どの地域の時刻にする？",ZoneX+6,ZoneY-16,Dots.Body,Dots.White);
  p.Right("Esc でもどる",ZoneX+ZoneW-6,ZoneY-16,Dots.Body,Dots.Mint);
  Hit("panel",ZoneX,ZoneY-18,ZoneW,h,null,step=>{zoneTop=Math.Max(0,Math.Min(zones.Count-ZoneRows,zoneTop+step*3));},false);
  for(int r=0;r<ZoneRows;r++){
   int i=zoneTop+r;if(i>=zones.Count)break;
   int y=ZoneY+r*ZoneH;string id="tz"+i;int k=i;
   if(i==zone)p.Fill(ZoneX+1,y,ZoneW-8,ZoneH,Dots.Mint);
   else if(Hovered(id))p.Fill(ZoneX+1,y,ZoneW-8,ZoneH,Dots.Page);
   p.Text(p.Fit(zones[i].DisplayName,ZoneW-18,Dots.Body),ZoneX+6,y+1,Dots.Body,i==zone?Dots.Pine:Dots.Ink);
   Hit(id,ZoneX+1,y,ZoneW-8,ZoneH,()=>{zone=k;picking=false;},step=>{zoneTop=Math.Max(0,Math.Min(zones.Count-ZoneRows,zoneTop+step*3));});
  }
  int th=ZoneRows*ZoneH,len=Math.Max(10,th*ZoneRows/Math.Max(1,zones.Count));
  int ty=ZoneY+(th-len)*zoneTop/Math.Max(1,zones.Count-ZoneRows);
  p.Fill(ZoneX+ZoneW-6,ZoneY,4,th,Dots.Sand);p.Fill(ZoneX+ZoneW-6,ty,4,len,Dots.Teal);
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys key){
  if(editing){
   if(key==Keys.Escape){editing=false;Invalidate();return true;}
   if(key==Keys.Enter){Save();return true;}
   return base.ProcessCmdKey(ref msg,key);
  }
  if(picking){
   switch(key){
    case Keys.Escape:picking=false;Invalidate();return true;
    case Keys.Enter:picking=false;Invalidate();return true;
    case Keys.Up:PickZone(zone-1);Invalidate();return true;
    case Keys.Down:PickZone(zone+1);Invalidate();return true;
    case Keys.PageUp:PickZone(zone-ZoneRows);Invalidate();return true;
    case Keys.PageDown:PickZone(zone+ZoneRows);Invalidate();return true;
   }
  }else{
   if(key>=Keys.D1&&key<Keys.D1+World.SceneCount){Choose(key-Keys.D1+1);Invalidate();return true;}
   switch(key){
    case Keys.Escape:DialogResult=DialogResult.Cancel;return true;
    case Keys.Enter:Save();return true;
    case Keys.Up:Choose((choice+scenes.Length-1)%scenes.Length);Invalidate();return true;
    case Keys.Down:Choose((choice+1)%scenes.Length);Invalidate();return true;
    case Keys.Left:speed=Math.Max(0,speed-1);Invalidate();return true;
    case Keys.Right:speed=Math.Min(rates.Length-1,speed+1);Invalidate();return true;
   }
  }
  return base.ProcessCmdKey(ref msg,key);
 }
 public void Apply(World w){
  if(zones.Count>0)w.zone=zones[zone];
  w.odds=(int[])chances.Clone();
  w.geological=geological;w.rate=speed;
  w.calm=calm;w.eco=economy;w.alwaysOnTop=pinned;
  int next=scenes[choice].focus;
  if(next>=0&&!w.Shows(next)&&(next!=w.focus||next==5))w.Choose(next);
  w.focus=next;
  w.ApplyOptions();
 }
}
