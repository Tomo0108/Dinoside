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
  if(int.TryParse(lines[2],out n)&&n>=-1&&n<=5)focus=n;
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
 public bool Resident{get{return (focus==0&&episode==0)||(focus==5&&jungle);}}
 public void LoadClock(bool restored){
  ReadSettings(clockPath);
  if(!restored&&focus>=0&&Current!=focus)Choose(focus);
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
  MessageBox.Show(owner,"このフォルダには設定を保存できません。今回は選択した設定で表示します。","Dinoside");
 }
 public void CheckSettings(){
  using(var form=new ViewerOptions(this)){
   form.ShowInTaskbar=false;form.Opacity=0;form.TopMost=false;
   form.Shown+=(sender,args)=>{
    using(var shot=form.Render())shot.Save("options.png");
    form.CheckEvents();
    form.CheckHeader();
   };
   form.ShowDialog();
  }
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
 static readonly string[] scenes={"おまかせで巡る","同じ陸地で暮らしを追う","首長竜の海","マイアサウラの巣","火山の噴火","浅瀬を渡る群れ","ジャングル"};
 static readonly string[] rates={"0.5×","1×","1.5×","2×"};
 readonly List<TimeZoneInfo> zones=TimeZoneInfo.GetSystemTimeZones().ToList();
 readonly bool failed;
 int choice,speed,zone,zoneTop;
 bool calm,economy,pinned,geological,picking;
 const int CW=400,CH=366,ZoneRows=14,ZoneH=14,ZoneX=12,ZoneY=74,ZoneW=376;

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
 static readonly string[] triggers={"陸上の天候抽選","陸上の天候抽選","おまかせの火山候補時","肉食の行動選択時","31秒ごとの候補時","26秒ごとの候補時","夜の17秒ごとの候補時","33秒ごとの候補時","9秒ごと（嵐を除く）"};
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
 void EventEditor(Pix p){
  Caption(p,"出来事の発生率",12,39);
  p.Right("条件を満たしたときの抽選確率",388,39,Dots.Body,Dots.Muted);
  for(int i=0;i<events.Length;i++){
   int k=i,y=56+26*i;
   p.Fill(12,y,376,25,i%2==0?Dots.Page:Dots.Paper);
   p.Text(events[i],17,y+7,Dots.Body,i<5?Dots.Rust:Dots.Pine);
   p.Text(triggers[i],119,y+7,Dots.Body,Dots.Muted);
   Button(p,"minus"+i,291,y+3,22,20,"−",false,()=>ChangeChance(k,-1),chances[k]>0);
   Button(p,"plus"+i,365,y+3,22,20,"+",false,()=>ChangeChance(k,1),chances[k]<(i<2?100-chances[1-i]:100));
   p.Center(chances[i]+"%",313,52,y+6,Dots.Body,Dots.Ink);
   p.Fill(317,y+20,44,3,Dots.Sand);
   p.Fill(317,y+20,chances[i]*44/100,3,i<5?Dots.Rust:Dots.Teal);
   Hit("rate"+i,313,y,52,25,()=>ChangeChance(k,(int)Math.Round((Mouse.X-317)*100/43.0)-chances[k]),
    step=>ChangeChance(k,-step*5));
  }
  p.Text("数字の上でホイール操作もできます",12,293,Dots.Body,Dots.Muted);
  p.Text(calm?"穏やか中は災害・狩り・争いを休止":"山火事と嵐は合計100%まで。残りは晴天",12,310,Dots.Body,Dots.Pine);
  Button(p,"resetOdds",12,338,88,22,"初期値に戻す",false,()=>chances=(int[])World.standardOdds.Clone());
  Button(p,"back",228,338,76,22,"戻る",false,()=>editing=false);
  Button(p,"commit",312,338,76,22,"保存",true,Save);
 }
 public ViewerOptions(World world,Strip owner=null):base(CW,CH){
  strip=owner;Pixels=owner==null?0:strip.SelectedSize;
  Text="Dinoside  ·  鑑賞設定";
  failed=world.saveFailed;chances=(int[])world.odds.Clone();
  choice=world.focus+1;speed=world.rate;
  calm=world.calm;economy=world.eco;pinned=world.alwaysOnTop;geological=world.geological;
  zone=Math.Max(0,zones.FindIndex(z=>z.Id==world.zone.Id));
 }
 void Choose(int i){choice=i;if(choice==4)calm=false;}
 void Calm(){calm=!calm;if(calm&&choice==4)choice=0;}
 void Save(){DialogResult=DialogResult.OK;}
 void OpenZones(){picking=true;zoneTop=Math.Max(0,Math.Min(zone-ZoneRows/2,zones.Count-ZoneRows));}
 void PickZone(int i){zone=Math.Max(0,Math.Min(zones.Count-1,i));if(zone<zoneTop)zoneTop=zone;if(zone>=zoneTop+ZoneRows)zoneTop=zone-ZoneRows+1;}

 protected override string CaptionText{get{return "鑑賞設定";}}
 protected override string HeaderInfo{get{return failed?"自動保存に失敗しました":"";}}
 protected override void Compose(Pix p){
  if(editing){EventEditor(p);return;}
  // Scene.
  Caption(p,"繰り返す場面",12,38);
  for(int i=0;i<scenes.Length;i++){
   int y=51+i*17;string id="scene"+i;int k=i;
   bool on=i==choice,over=Hovered(id),off=i==4&&calm;
   if(on)p.Box(12,y,184,17,Dots.Mint,Dots.Ink);else if(over)p.Fill(12,y,184,17,Dots.Page);
   p.Box(17,y+4,9,9,Dots.White,Dots.Ink);
   if(on)p.Fill(19,y+6,5,5,Dots.Teal);
   p.Text(scenes[i],31,y+3,Dots.Body,off?Dots.Shade:Dots.Ink);
   if(off)p.Right("穏やか中",192,y+3,Dots.Body,Dots.Shade);
   Hit(id,12,y,184,17,()=>Choose(k));
  }
  Caption(p,"再生速度",12,173);
  Segments(p,"speed",12,188,184,17,rates,speed,i=>speed=i);
  // Display.
  p.VLine(204,40,160,Dots.Sand);
  Caption(p,"表示",214,38);
  Switch(p,"calm",216,56,170,"穏やかに過ごす","狩り・嵐・噴火を休止",calm,Calm);
  Switch(p,"eco",216,88,170,"省電力表示","毎秒12枚で描画",economy,()=>economy=!economy);
  Switch(p,"pin",216,120,170,"常に手前に表示","他のウィンドウより上",pinned,()=>pinned=!pinned);
  Switch(p,"age",216,152,170,"地質年代で表示",geological?"150 Ma":"紀元前15000万年",geological,()=>geological=!geological);
  // Time zone.
  p.HLine(12,208,376,Dots.Sand);
  Caption(p,"時計のタイムゾーン",12,214);
  bool zo=Hovered("zone");
  p.Sunken(12,230,376,18,zo?Dots.Paper:Dots.White,Dots.Ink);
  p.Text(p.Fit(zones.Count>0?zones[zone].DisplayName:"",350,Dots.Body),17,233,Dots.Body,Dots.Ink);
  p.Pattern(new[]{"#######"," ##### ","  ###  ","   #   "},375,237,Dots.Teal,Dots.Teal);
  Hit("zone",12,230,376,18,OpenZones);
  // Keys.
  int x=12;
  foreach(var k in new[]{"Space|停止","N|次へ","S|撮影","J|手帳","矢印|辺を移動","Esc|終了"}){
   var part=k.Split('|');x+=Key(p,part[0],x,256)+3;x+=p.Text(part[1],x,257,Dots.Body,Dots.Muted)+9;
  }
  x=12;
  foreach(var k in new[]{"1|陸地","2|海","3|巣","4|火山","5|浅瀬","6|極地","7|河口","8|密林"}){
   var part=k.Split('|');x+=Key(p,part[0],x,273)+2;x+=p.Text(part[1],x,274,Dots.Body,Dots.Muted)+6;
  }
  p.HLine(12,294,376,Dots.Sand);
  p.Text(strip!=null&&strip.VerticalBand?"窓の幅":"窓の高さ",12,306,Dots.Body,Dots.Ink);
  Button(p,"less",80,301,25,21,"−",false,()=>SizeBy(-8));
  p.Center(ShownPixels+" px",106,58,306,Dots.Body,Dots.Ink);
  Button(p,"more",165,301,25,21,"+",false,()=>SizeBy(8));
  Button(p,"autoSize",198,301,48,21,"自動",Pixels==0,()=>Pixels=0);
  p.Text("内側の端でドラッグも可",255,306,Dots.Body,Dots.Muted);
  p.HLine(0,330,CW,Dots.Sand);p.Fill(0,331,CW,CH-331,Dots.Page);
  Button(p,"events",12,338,106,22,"出来事の発生率",false,()=>editing=true);
  Button(p,"cancel",228,338,76,22,"キャンセル",false,()=>{DialogResult=DialogResult.Cancel;});
  Button(p,"save",312,338,76,22,"保存",true,Save);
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
  p.Text("タイムゾーンを選ぶ",ZoneX+6,ZoneY-16,Dots.Body,Dots.White);
  p.Right("Esc で閉じる",ZoneX+ZoneW-6,ZoneY-16,Dots.Body,Dots.Mint);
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
  int next=choice-1;
  if(next>=0&&w.Current!=next&&(next!=w.focus||next==5))w.Choose(next);
  w.focus=next;
  w.ApplyOptions();
 }
}
