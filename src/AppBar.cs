using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Registers the strip as a Windows application desktop toolbar (AppBar), like the taskbar.
// Windows then removes the strip's band from the work area, so maximized and snapped
// windows resize around it instead of sliding underneath.
partial class Strip {
 [StructLayout(LayoutKind.Sequential)] struct RECT {public int left,top,right,bottom;}
 [StructLayout(LayoutKind.Sequential)] struct APPBARDATA {public int cbSize;public IntPtr hWnd;public int uCallbackMessage;public int uEdge;public RECT rc;public IntPtr lParam;}
 [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(int message,ref APPBARDATA data);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
 const int ABM_NEW=0,ABM_REMOVE=1,ABM_QUERYPOS=2,ABM_SETPOS=3,ABM_ACTIVATE=6,ABM_WINDOWPOSCHANGED=9;
 const int ABN_POSCHANGED=1,ABN_FULLSCREENAPP=2;
 const int WM_ACTIVATE=0x6,WM_WINDOWPOSCHANGED=0x47,WM_DISPLAYCHANGE=0x7e,WM_SETTINGCHANGE=0x1a;
 // Strip edges are 0 top, 1 bottom, 2 left, 3 right; ABE_* values are left 0, top 1, right 2, bottom 3.
 static readonly int[] barEdges={1,3,0,2};
 int barMessage,barEdge=-1;
 string barScreen;
 bool barRegistered,fullscreenApp,redockPending;
 Rectangle barRect;

 // AppBar rectangles use physical pixels. Establish the same coordinate
 // space for WinForms before creating any HWND, including hidden test forms.
 [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr value);
 [DllImport("shcore.dll")]static extern int SetProcessDpiAwareness(int value);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr window,out RECT rect);
 static void ConfigureDpi(){
  try{if(SetProcessDpiAwarenessContext(new IntPtr(-4)))return;}
  catch(EntryPointNotFoundException){}
  try{if(SetProcessDpiAwareness(2)==0)return;}
  catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
  SetProcessDPIAware();
 }
 static void TestDock(){
  using(var log=new System.IO.StreamWriter("dock.txt"))
  using(var form=new Strip(true)){
   form.tick.Stop();
   form.LoadSizes(new[]{"0","1","legacy"});
   if(form.SelectedSize!=0)throw new Exception("Legacy size");
   var handle=form.Handle;
   int count=0;
   foreach(var screen in Screen.AllScreens){
    var full=screen.Bounds;
    log.WriteLine(screen.DeviceName+" "+full);
    for(int n=0;n<4;n++){
     form.area=full;
     foreach(int px in new[]{0,1,137,228,99999}){
      form.sizes[n/2]=px;form.DockSide(n);
      RECT rect;
      if(!GetWindowRect(handle,out rect))throw new Exception("GetWindowRect failed");
      var actual=Rectangle.FromLTRB(rect.left,rect.top,rect.right,rect.bottom);
      var expected=Clamp(full,n,MeasureBand(full,n,px));
      if(expected!=actual||form.ClientSize!=actual.Size)throw new Exception("Window mismatch");
      if(px==0)log.WriteLine("Auto "+n+" "+actual);
      form.world.Frame();
      count++;
     }
     form.SetSize(168);
     var point=new Point(n==2?form.Width-1:n==3?1:30,n==0?form.Height-1:n==1?1:30);
     if(!form.Grip(point)||form.Grip(new Point(40,40)))throw new Exception("Grip");
     form.BeginSize(Point.Empty);
     form.TrackSize(new Point(19,19));form.FinishSize(true);
     if(form.CurrentPixels!=168+(n%2==0?19:-19))throw new Exception("Drag");
     form.BeginSize(Point.Empty);form.TrackSize(new Point(-10,-10));form.FinishSize(false);
     if(form.CurrentPixels!=form.SelectedSize)throw new Exception("Cancel");
    }
   }
   form.SetSize(201);
   string[] lines=form.LayoutLines();
   form.sizes[0]=form.sizes[1]=0;form.LoadSizes(lines);
   if(form.sizes[0]!=149||form.sizes[1]!=201)throw new Exception("Save");
   log.WriteLine("PASS "+count+" native layouts, four grips, cancel, settings (no AppBar reservation)");
  }
 }

 APPBARDATA BarData(){
  var d=new APPBARDATA();d.cbSize=Marshal.SizeOf(typeof(APPBARDATA));d.hWnd=Handle;return d;
 }
 bool BarAllowed{get{return !testing&&IsHandleCreated&&!IsDisposed&&WindowState!=FormWindowState.Minimized;}}
 void RegisterBar(){
  if(barRegistered||!BarAllowed)return;
  if(barMessage==0)barMessage=RegisterWindowMessage("DinosideAppBarMessage");
  var d=BarData();d.uCallbackMessage=barMessage;
  try{barRegistered=SHAppBarMessage(ABM_NEW,ref d)!=IntPtr.Zero;}catch(Exception){barRegistered=false;}
  barEdge=-1;barRect=Rectangle.Empty;
 }
 void RemoveBar(){
  if(!barRegistered)return;
  var d=BarData();
  try{SHAppBarMessage(ABM_REMOVE,ref d);}catch(Exception){}
  barRegistered=false;barEdge=-1;barRect=Rectangle.Empty;
 }
 // Asks Windows for a band of the given thickness on edge n of the screen and reserves it.
 // Returns the rectangle Windows granted, already clear of the taskbar and other toolbars.
 Rectangle ReserveBand(Screen screen,int n,int thickness){
  if(barRegistered&&barEdge>=0&&((barEdge<2)!=(n<2)||barScreen!=screen.DeviceName)){
   // Changing orientation or monitor: release the old band first so the work area is measured without it.
   RemoveBar();RegisterBar();
  }
  Rectangle work=screen.WorkingArea,full=screen.Bounds;
  Rectangle wanted=n<2
   ?Rectangle.FromLTRB(work.Left,n==0?full.Top:full.Bottom-thickness,work.Right,n==0?full.Top+thickness:full.Bottom)
   :Rectangle.FromLTRB(n==2?full.Left:full.Right-thickness,work.Top,n==2?full.Left+thickness:full.Right,work.Bottom);
  if(!barRegistered)return Rectangle.Intersect(wanted,work)==wanted?wanted:Clamp(work,n,thickness);
  var d=BarData();d.uEdge=barEdges[n];
  d.rc.left=wanted.Left;d.rc.top=wanted.Top;d.rc.right=wanted.Right;d.rc.bottom=wanted.Bottom;
  SHAppBarMessage(ABM_QUERYPOS,ref d);
  if(n==0)d.rc.bottom=d.rc.top+thickness;
  else if(n==1)d.rc.top=d.rc.bottom-thickness;
  else if(n==2)d.rc.right=d.rc.left+thickness;
  else d.rc.left=d.rc.right-thickness;
  var granted=Rectangle.FromLTRB(d.rc.left,d.rc.top,d.rc.right,d.rc.bottom);
  if(granted!=barRect||barEdge!=n){
   SHAppBarMessage(ABM_SETPOS,ref d);
   granted=Rectangle.FromLTRB(d.rc.left,d.rc.top,d.rc.right,d.rc.bottom);
  }
  barRect=granted;barEdge=n;barScreen=screen.DeviceName;
  return granted;
 }
 static Rectangle Clamp(Rectangle work,int n,int thickness){
  if(n==0)return new Rectangle(work.Left,work.Top,work.Width,thickness);
  if(n==1)return new Rectangle(work.Left,work.Bottom-thickness,work.Width,thickness);
  if(n==2)return new Rectangle(work.Left,work.Top,thickness,work.Height);
  return new Rectangle(work.Right-thickness,work.Top,thickness,work.Height);
 }
 void ApplyLayer(){
  bool top=world!=null&&world.alwaysOnTop&&!fullscreenApp;
  if(TopMost!=top)TopMost=top;
 }
 void Redock(){
  if(redockPending||testing||!IsHandleCreated||Disposing||IsDisposed)return;
  redockPending=true;
  BeginInvoke(new Action(()=>{redockPending=false;if(!IsDisposed&&WindowState!=FormWindowState.Minimized&&!dragging&&!sizing)DockSide(edge);}));
 }
 protected override CreateParams CreateParams{
  get{
   var p=base.CreateParams;
   // Minimize box and system menu give the borderless strip the normal taskbar behaviour
   // (click to minimize or restore, Win+D, taskbar menu) without drawing a title bar.
   p.Style|=0x20000|0x80000;
   return p;
  }
 }
 protected override void OnShown(EventArgs e){
  base.OnShown(e);
  if(testing)return;
  RegisterBar();DockSide(edge);ApplyLayer();
 }
 protected override void OnResize(EventArgs e){
  base.OnResize(e);
  if(testing||!IsHandleCreated)return;
  if(WindowState==FormWindowState.Minimized)RemoveBar();
  else if(!barRegistered){RegisterBar();Redock();}
 }
 protected override void OnHandleDestroyed(EventArgs e){
  RemoveBar();
  base.OnHandleDestroyed(e);
 }
 protected override void WndProc(ref Message m){
  if(barMessage!=0&&m.Msg==barMessage){
   int code=m.WParam.ToInt32();
   if(code==ABN_POSCHANGED)Redock();
   else if(code==ABN_FULLSCREENAPP){fullscreenApp=m.LParam!=IntPtr.Zero;ApplyLayer();}
   return;
  }
  if(barRegistered&&(m.Msg==WM_ACTIVATE||m.Msg==WM_WINDOWPOSCHANGED)){
   var d=BarData();
   try{SHAppBarMessage(m.Msg==WM_ACTIVATE?ABM_ACTIVATE:ABM_WINDOWPOSCHANGED,ref d);}catch(Exception){}
  }
  if(m.Msg==0x02E0){ // WM_DPICHANGED
   base.WndProc(ref m);
   Redock();
   return;
  }
  if(m.Msg==WM_DISPLAYCHANGE||m.Msg==WM_SETTINGCHANGE&&m.WParam.ToInt32()==0x2f)Redock();
  base.WndProc(ref m);
 }
}
