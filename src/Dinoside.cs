using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Linq;
[assembly:System.Reflection.AssemblyTitle("Dinoside")]
[assembly:System.Reflection.AssemblyProduct("Dinoside")]
static class GamePaths {
#if MAC
 public static string Directory=>MacApp.Data;
#else
 public static string Directory{get{return AppDomain.CurrentDomain.BaseDirectory;}}
#endif
}
partial class Strip:Form {
 World world;
 int edge=1;
 Rectangle area;
 Timer tick=new Timer();
 Stopwatch watch=new Stopwatch();
 double last;
 bool dragging,moved;
 Point anchor;
 string settings=Path.Combine(GamePaths.Directory,"edge.ini");
 bool testing,paused;
 double remainder,nextSave=30;
 void SaveSession(){
  if(!testing){world.Survey();if(!world.Save(World.saveFile))Debug.WriteLine("Autosave failed");}
 }
 void Notebook(Animal pick=null){
  tick.Stop();
  try{using(var window=new Journal(world,pick))if(window.ShowDialog(this)==DialogResult.OK){paused=false;Invalidate();}}
  finally{last=watch.Elapsed.TotalSeconds;tick.Start();}
 }
 void Preferences(){
  tick.Stop();
  try{world.PickClock(this);ApplyLayer();}
  finally{last=watch.Elapsed.TotalSeconds;tick.Interval=world.eco?83:33;tick.Start();Invalidate();}
 }
 void Snapshot(){
  string folder=Path.Combine(GamePaths.Directory,"photos");
  try{
   Directory.CreateDirectory(folder);
   string path=Path.Combine(folder,"Dinoside-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png");
   using(var shot=new Bitmap(Width,Height)){
    DrawToBitmap(shot,ClientRectangle);
    shot.Save(path,System.Drawing.Imaging.ImageFormat.Png);
   }
  }catch(Exception e){MessageBox.Show(this,e.Message,"Dinoside");}
 }
 Strip(bool check=false){
  testing=check;AutoScaleMode=AutoScaleMode.None;
  Icon=Dots.AppIcon;
  Text="Dinoside";FormBorderStyle=FormBorderStyle.None;TopMost=false;ShowInTaskbar=true;DoubleBuffered=true;
  StartPosition=FormStartPosition.Manual;BackColor=Color.FromArgb(18,38,53);
  area=Screen.PrimaryScreen.WorkingArea;
  if(!testing&&File.Exists(settings))try{
   var layout=File.ReadAllLines(settings);edge=int.Parse(layout[0])&3;
   LoadSizes(layout);
   if(layout.Length>2)foreach(var screen in Screen.AllScreens)if(screen.DeviceName==layout[2])area=screen.WorkingArea;
  }catch(Exception ex){Debug.WriteLine(ex);}
  DockSide(edge);
  if(!testing){
   var resumed=World.Recover(World.saveFile,world.w,world.h);
   if(resumed!=null){world.bitmap.Dispose();world=resumed;}
   world.LoadClock(resumed!=null);ApplyLayer();
   FormClosing+=(s,e)=>{tick.Stop();SaveSession();};
  }
  MouseDoubleClick+=(s,e)=>{if(e.Button==MouseButtons.Left&&!sizing&&ShortcutAt(e.Location)==World.Shortcut.None&&!Grip(e.Location)){dragging=false;Notebook(world.Inspect(e.X*world.w/Width,e.Y*world.h/Height));}};
  MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Right)Preferences();};
  BindSizing();
  KeyDown+=(s,e)=>{
   if(sizing){if(e.KeyCode==Keys.Escape)FinishSize(false);return;}
   if(e.Control&&e.KeyCode==Keys.D0){SetSize(0);return;}
   if(e.KeyCode==Keys.Escape){Close();return;}
   if(e.KeyCode==Keys.T)Preferences();
   if(e.KeyCode==Keys.J)Notebook();
   if(e.KeyCode==Keys.Space)paused=!paused;
   if(e.KeyCode==Keys.S&&!e.Control&&!e.Alt)Snapshot();
   if(e.KeyCode>=Keys.D1&&e.KeyCode<=Keys.D5){world.Choose(e.KeyCode-Keys.D1);paused=false;}
   if(e.KeyCode==Keys.D8){world.Choose(5);paused=false;}
   if(e.KeyCode==Keys.D7){world.NextEstuary();paused=false;}
   if(e.KeyCode==Keys.D6){world.NorthernLights();paused=false;}
   if(e.KeyCode==Keys.N){world.Next();world.Instant();paused=false;}
   if(e.KeyCode==Keys.Up)DockSide(0);if(e.KeyCode==Keys.Down)DockSide(1);
   if(e.KeyCode==Keys.Left)DockSide(2);if(e.KeyCode==Keys.Right)DockSide(3);
  };
  tick.Interval=world.eco?83:33;tick.Tick+=(s,e)=>{
   double now=watch.Elapsed.TotalSeconds;
   if(WindowState!=FormWindowState.Minimized){
    if(!paused){
     remainder+=Math.Min(.25,now-last)*World.speeds[world.rate];
     while(remainder>=1.0/30){world.Step(1.0/30);remainder-=1.0/30;}
     Invalidate();
    }else if((int)now!=(int)last)Invalidate();
   }
   if(now>=nextSave){SaveSession();nextSave=now+30;}
   last=now;
  };watch.Start();tick.Start();
 }
 // Thicknesses are physical pixels, independent of the old integer zoom.
 readonly int[] sizes=new int[2];
 bool sizing;
 int resizeStart,initialSize;
 Rectangle initialBounds;
 int CurrentPixels{get{return edge<2?Height:Width;}}
 public bool VerticalBand{get{return edge>=2;}}
 public int SelectedSize{get{return sizes[edge/2];}}

 public int LimitSize(int px){return MeasureBand(Screen.FromRectangle(area).Bounds,edge,px);}
 public void SetSize(int px){
  if(sizing)return;
  sizes[edge/2]=px==0?0:LimitSize(px);
  DockSide(edge);
 }
 static int MeasureBand(Rectangle full,int side,int requested){
  int cross=side<2?full.Height:full.Width;
  int along=side<2?full.Width:full.Height;
  int highest=Math.Max(1,Math.Min(cross*2/5,along/(side<2?2:3)));
  int auto=(int)Math.Round(Math.Min(full.Width,full.Height)*(side<2?.1:.14));
  return Math.Min(highest,Math.Max(side<2?80:112,requested==0?auto:requested));
 }
 static Size CanvasSize(Size window,int side){
  // Keep line art at its native thickness. Cap the virtual panorama on 4K+.
  if(side<2){
   double ratio=window.Width/(double)Math.Max(1,window.Height);
   int height=Math.Max(100,Math.Min(148,(int)Math.Floor(8192/ratio)));
   return new Size(Math.Min(16384,Math.Max(150,(int)Math.Round(height*ratio))),height);
  }
  return new Size(210,Math.Min(4608,Math.Max(480,(int)Math.Round(210.0*window.Height/window.Width))));
 }
 void LoadSizes(string[] lines){
  for(int i=0;i<2;i++){
   int px;
   if(lines.Length>3+i&&int.TryParse(lines[3+i],out px)&&px>=0)sizes[i]=px;
  }
 }
 string[] LayoutLines(){
  return new[]{edge.ToString(),"0",Screen.FromRectangle(area).DeviceName,sizes[0].ToString(),sizes[1].ToString()};
 }
 bool Grip(Point p){
  const int inset=10;
  return edge==0?p.Y>=Height-inset:edge==1?p.Y<inset:edge==2?p.X>=Width-inset:p.X<inset;
 }
 int Axis(Point p){return edge<2?p.Y:p.X;}
 void BeginSize(Point p){
  initialBounds=Bounds;initialSize=CurrentPixels;resizeStart=Axis(p);
  sizing=true;Capture=true;
 }
 void TrackSize(Point p){
  int change=(Axis(p)-resizeStart)*(edge%2==0?1:-1);
  int px=LimitSize(Math.Max(1,initialSize+change));
  // Preview with the existing frame, reserve the desktop area once on release.
  Bounds=Clamp(initialBounds,edge,px);
 }
 void FinishSize(bool commit){
  if(!sizing)return;
  sizing=false;
  if(commit&&CurrentPixels!=initialSize)sizes[edge/2]=CurrentPixels;
  Capture=false;Cursor=Cursors.Default;
  DockSide(edge);
 }
 Point CanvasPoint(Point p){
  if(!ClientRectangle.Contains(p))return new Point(-1,-1);
  return new Point((int)((p.X+.5)*world.w/ClientSize.Width),(int)((p.Y+.5)*world.h/ClientSize.Height));
 }
 World.Shortcut ShortcutAt(Point p){return world.ShortcutAt(CanvasPoint(p));}
 void HideShortcuts(){
  if(world.UpdateClockHover(new Point(-1,-1)))Invalidate();
 }
 void BindSizing(){
  MouseLeave+=(s,e)=>HideShortcuts();
  int wheel=0;
  MouseWheel+=(s,e)=>{
   if(dragging||sizing)return;
   wheel+=e.Delta;
   int steps=wheel/120;wheel%=120;
   if(steps!=0)SetSize(Math.Max(1,CurrentPixels+steps*((ModifierKeys&Keys.Control)!=0?1:8)));
  };
  MouseDown+=(s,e)=>{
   if(e.Button!=MouseButtons.Left)return;
   world.pressed=ShortcutAt(e.Location);
   if(world.pressed!=World.Shortcut.None){Invalidate();return;}
   HideShortcuts();
   if(Grip(e.Location)){BeginSize(Cursor.Position);return;}
   dragging=true;moved=false;anchor=Cursor.Position;
  };
  MouseMove+=(s,e)=>{
   if(sizing){TrackSize(Cursor.Position);return;}
   if(!dragging){
    if(world.UpdateClockHover(CanvasPoint(e.Location)))Invalidate();
    Cursor=world.hover!=World.Shortcut.None?Cursors.Hand:Grip(e.Location)?(edge<2?Cursors.SizeNS:Cursors.SizeWE):Cursors.Default;return;
   }
   Point q=Cursor.Position;
   if(q!=anchor){moved=true;Location=new Point(Left+q.X-anchor.X,Top+q.Y-anchor.Y);anchor=q;}
  };
  MouseCaptureChanged+=(s,e)=>{if(sizing&&!Capture)FinishSize(true);};
  MouseUp+=(s,e)=>{
   if(sizing){FinishSize(true);return;}
   if(e.Button==MouseButtons.Left&&world.pressed!=World.Shortcut.None){
    var item=world.pressed;world.pressed=World.Shortcut.None;
    bool activate=ShortcutAt(e.Location)==item;
    HideShortcuts();Invalidate();
    if(activate){
     if(item==World.Shortcut.Settings)Preferences();else Notebook();
    }
    return;
   }
   if(!dragging)return;dragging=false;if(!moved)return;
   Point q=Cursor.Position;area=Screen.FromPoint(q).WorkingArea;
   var full=Screen.FromPoint(q).Bounds;
   int[] dist={q.Y-full.Top,full.Bottom-q.Y,q.X-full.Left,full.Right-q.X};
   DockSide(Array.IndexOf(dist,dist.Min()));
  };
 }
 void DockSide(int n){
  edge=n;
  var screen=Screen.FromRectangle(area);
  var full=screen.Bounds;
  int thickness=MeasureBand(full,n,sizes[n/2]);
#if MAC
  Bounds=Clamp(area,n,thickness);
#else
  if(BarAllowed){
   RegisterBar();
   var band=ReserveBand(screen,n,thickness);
   area=screen.WorkingArea;
   if(Bounds!=band)Bounds=band;
  }else{
   Bounds=Clamp(area,n,thickness);
  }
#endif
  Size canvas=CanvasSize(ClientSize,n);
  int lw=canvas.Width,lh=canvas.Height;
  if(world==null)world=new World(lw,lh,Environment.TickCount);
  else if(lw!=world.w||lh!=world.h)world.Resize(lw,lh);
  if(!testing)try{File.WriteAllLines(settings,LayoutLines());}catch(IOException ex){Debug.WriteLine(ex);}catch(UnauthorizedAccessException ex){Debug.WriteLine(ex);}
 }
 protected override void OnPaint(PaintEventArgs e){
  e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;
  e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;
  var frame=world.Frame();
  if(sizing){
   double scale=Math.Max(ClientSize.Width/(double)frame.Width,ClientSize.Height/(double)frame.Height);
   int width=(int)Math.Ceiling(frame.Width*scale),height=(int)Math.Ceiling(frame.Height*scale);
   e.Graphics.DrawImage(frame,(ClientSize.Width-width)/2,edge<2?ClientSize.Height-height:(ClientSize.Height-height)/2,width,height);
  }else e.Graphics.DrawImage(frame,ClientRectangle);
 }
#if !MAC
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [STAThread]static void Main(string[] args){
  ConfigureDpi();
  if(args.Length>0&&new[]{"habitat","arttest","weather","seasons","delta","wide","nature","dock","skydemo","preview","endurance","life","gait","continuity","bench","fields","tour","ecology","sizes","test"}.Contains(args[0])){
   var output=Path.Combine(GamePaths.Directory,"tests","output");
   Directory.CreateDirectory(output);
   Directory.SetCurrentDirectory(output);
  }
  if(args.Length>0&&args[0]=="habitat"){World.HabitatTest();return;}
  if(args.Length>0&&args[0]=="fields"){World.CheckFields();return;}
  if(args.Length>0&&args[0]=="tour"){World.CheckTour();return;}
  if(args.Length>0&&args[0]=="ecology"){World.CheckEcology();return;}
  if(args.Length>0&&args[0]=="sizes"){World.CheckSizes();return;}
  if(args.Length>0&&args[0]=="arttest"){World.TestArt();return;}
  if(args.Length>0&&args[0]=="weather"){World.WeatherTest();return;}
  if(args.Length>0&&args[0]=="seasons"){World.TestSeasons();return;}
  if(args.Length>0&&args[0]=="delta"){World.DeltaTest();return;}
  if(args.Length>0&&args[0]=="wide"){World.CheckWide();return;}
  if(args.Length>0&&args[0]=="nature"){World.TestNature();return;}
  if(args.Length>0&&args[0]=="dock"){TestDock();return;}
  if(args.Length>0&&args[0]=="skydemo"){World.SkyDemo();World.FamilyDemo();return;}
  if(args.Length>0&&args[0]=="preview"){World.Preview();return;}
  if(args.Length>0&&args[0]=="endurance"){World.Endurance();return;}
  if(args.Length>0&&args[0]=="life"){World.LifeTest();return;}
  if(args.Length>0&&args[0]=="gait"){World.Gait();return;}
  if(args.Length>0&&args[0]=="continuity"){World.Continuity();return;}
  if(args.Length>0&&args[0]=="bench"){World.Bench();return;}
  if(args.Length>0&&args[0]=="test"){

   using(var form=new Strip(true)){
    for(int edge=0;edge<4;edge++){
     form.DockSide(edge);
     using(var bmp=new Bitmap(form.Width,form.Height)){
      form.DrawToBitmap(bmp,form.ClientRectangle);
      if(edge==1)bmp.Save("preview.png");
     }
    }
    form.tick.Stop();
   }
   World a=new World(960,148,81);
   a.Frame().Save("day.png");
   new World(210,650,81).Frame().Save("vertical.png");
   a.CheckPoses();a.CheckEpisodes();a.CheckSettings();
   for(int i=0;i<12000;i++){
    a.Step(.1);
    if(i==330)a.Frame().Save("dusk.png");
    if(i==220)a.Frame().Save("moving.png");
    if(i==590)a.Frame().Save("night.png");
    if(i==1900)a.Resize(210,650);
    if(i==2470)a.Frame().Save("side.png");
    if(i%100==0)a.Frame();
   }
   File.WriteAllText("test.txt",String.Join(",",a.births,a.deaths,a.fights,a.storms,a.fires,a.Verify()));return;
  }
  Application.Run(new Strip());
 }
#endif
}
partial class World {
 public void Resize(int width,int height){
  var previous=regrow;int oldBands=bands;
  int old=w;w=width;h=height;bands=h>w?4:1;bh=h/bands;
  int i=0;foreach(var a in animals){a.x=a.x*w/old;if(a.mode!="herd"&&a.mode!="lead")a.goal=a.goal*w/old;if(oldBands!=bands)a.lane=i++%(bands*3);}
  foreach(var a in animals)if(a.parent!=null&&animals.Contains(a.parent))a.lane=a.parent.lane;
  if(episode!=1&&episode!=4&&animals.Count>capacity*1.4){
   animals=animals.OrderBy(a=>a==mother||a==visitor||mother!=null&&a.parent==mother?0:a.mode=="dead"?3:a.parent!=null||animals.Any(b=>b.parent==a)?1:2).Take(Math.Max(episode==2?5:3,capacity)).ToList();
   foreach(var a in animals){
    if(a.target!=null&&!animals.Contains(a.target))a.target=null;
    if(a.parent!=null&&!animals.Contains(a.parent))a.parent=null;
   }
  }
  while(episode!=1&&episode!=4&&animals.Count<capacity*.82){
   int lane=Enumerable.Range(0,bands*3).OrderBy(n=>animals.Count(a=>a.lane/3==n/3)).ThenBy(n=>animals.Count(a=>a.lane==n)).First();
   Spawn(lane,true);
  }
  if(episode==0)foreach(var a in animals){
   if(a.mode=="roost")Bedtime(a);
   if(High(a)&&(a.mode=="forage"||a.mode=="eat"))a.Act("look",time+.75);
   if(a.mode=="court"||a.mode=="feed"||a.mode=="herd"||a.mode=="lock"||a.mode=="spar"||a.mode=="hunt"){
    if(a.target==null||a.lane/3!=a.target.lane/3)a.Act("look",time+1);
   }
  }
  fx=fx*w/old;fireLane%=bands;
  pixels=new int[w*h];bg=new int[w*h];bitmap.Dispose();bitmap=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppRgb);Build();
  if(episode==0)for(int band=0;band<Math.Min(oldBands,bands);band++)
   for(int l=0;l<3;l++)for(int x=0;x<w;x++)
    regrow[(band*3+l)*w+x]=previous[(band*3+l)*old+(int)((long)x*old/w)];
  ClearWaterFire();
  if(episode==1)SeaLife();else if(episode==4)ArrangeHerd();else ResetStage();
 }
}
