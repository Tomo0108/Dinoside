using System;
using System.Drawing;
using System.Collections.Generic;
using static SDL2.SDL;
using static SDL2.SDL.SDL_EventType;
using static SDL2.SDL.SDL_WindowEventID;

namespace System.Windows.Forms {
 enum Keys { Back=8,Tab=9,Enter=13,Escape=27,Space=32,D0=48,D1,D2,D3,D4,D5,D6,D7,D8,
  F=102,J=106,N=110,S=115,T=116,V=118, Home=1073741898,PageUp,DeleteKey,End,PageDown,Right,Left,Down,Up,Control=1<<29 }
 enum MouseButtons { Left=1,Right=3 }
 enum DialogResult { None,OK,Cancel }
 enum FormWindowState { Normal,Minimized }
 enum FormStartPosition { Manual,CenterParent }
 enum AutoScaleMode { None }
 enum FormBorderStyle { None }
 enum ControlStyles { AllPaintingInWmPaint,OptimizedDoubleBuffer,UserPaint,Selectable }
 struct Message {}
 record PaintEventArgs(Graphics Graphics,Rectangle ClipRectangle);
 record KeyEventArgs(Keys KeyCode,bool Control,bool Alt);
 class KeyPressEventArgs(char c) { public char KeyChar=c; public bool Handled; }
 record MouseEventArgs(MouseButtons Button,int Clicks,int X,int Y,int Delta){
  public Point Location=>new(X,Y);
 }
 static class Clipboard {
  public static bool ContainsText()=>SDL_HasClipboardText()==SDL_bool.SDL_TRUE;
  public static string GetText()=>SDL_GetClipboardText();
 }
 static class MessageBox {
  public static void Show(Form owner,string text,string title)=>SDL_ShowSimpleMessageBox(SDL_MessageBoxFlags.SDL_MESSAGEBOX_ERROR,title,text,owner.Handle);
 }
 class Timer:IDisposable {
  static readonly List<Timer> running=new();
  long next;
  public int Interval=100;
  public event EventHandler Tick;
  public void Start(){Stop();next=Environment.TickCount64+Interval;running.Add(this);}
  public void Stop()=>running.Remove(this);
  public void Dispose()=>Stop();
  internal static void Pump(){
   long now=Environment.TickCount64;
   foreach(var timer in running.ToArray())if(now>=timer.next){
    timer.next=now+timer.Interval;
    timer.Tick?.Invoke(timer,EventArgs.Empty);
   }
  }
 }
 class Screen {
  public Rectangle Bounds,WorkingArea;
  public string DeviceName;
  public static Screen[] AllScreens {
   get{
    var screens=new Screen[Math.Max(SDL_GetNumVideoDisplays(),1)];
    for(int i=0;i<screens.Length;i++){
     SDL_GetDisplayBounds(i,out var b);
     if(SDL_GetDisplayUsableBounds(i,out var a)!=0)a=b;
     screens[i]=new Screen{DeviceName=SDL_GetDisplayName(i)+i,Bounds=new(b.x,b.y,b.w,b.h),WorkingArea=new(a.x,a.y,a.w,a.h)};
    }
    return screens;
   }
  }
  public static Screen PrimaryScreen=>AllScreens[0];
  public static Screen FromPoint(Point p){
   var all=AllScreens;
   return Array.Find(all,s=>s.Bounds.Contains(p))??all[0];
  }
  public static Screen FromRectangle(Rectangle r)=>FromPoint(new(r.Left+r.Width/2,r.Top+r.Height/2));
 }
 class Cursor {
  public static Point Position{get{SDL_GetGlobalMouseState(out int x,out int y);return new(x,y);}}
  readonly SDL_SystemCursor shape;
  IntPtr native;
  public Cursor(SDL_SystemCursor type){shape=type;}
  public void Use(){
   if(native==IntPtr.Zero)native=SDL_CreateSystemCursor(shape);
   if(native!=IntPtr.Zero)SDL_SetCursor(native);
  }
 }
 static class Cursors {
  public static Cursor Hand=new(SDL_SystemCursor.SDL_SYSTEM_CURSOR_HAND),Default=new(SDL_SystemCursor.SDL_SYSTEM_CURSOR_ARROW),
   SizeNS=new(SDL_SystemCursor.SDL_SYSTEM_CURSOR_SIZENS),SizeWE=new(SDL_SystemCursor.SDL_SYSTEM_CURSOR_SIZEWE);
 }
 abstract class Form:IDisposable {
  public IntPtr Handle {get;private set;}
  IntPtr renderer,texture;
  Bitmap surface;
  Rectangle bounds;
  bool dirty=true,closed,top;
  static bool quit;
  DialogResult result;
  public DialogResult DialogResult {get=>result;set{result=value;if(value!=DialogResult.None)Close();}}
  public bool Visible=>Handle!=IntPtr.Zero&&!closed;
  public bool TopMost {get=>top;set{top=value;if(Visible)SDL_SetWindowAlwaysOnTop(Handle,value?SDL_bool.SDL_TRUE:SDL_bool.SDL_FALSE);}}
  public FormWindowState WindowState {get;private set;}
  public string Text="Dinoside";
  public bool DoubleBuffered,ShowInTaskbar,MaximizeBox,MinimizeBox,KeyPreview;
  public double Opacity=1;
  public object Icon;
  public Color BackColor;
  public FormBorderStyle FormBorderStyle;
  public FormStartPosition StartPosition;
  public AutoScaleMode AutoScaleMode;
  protected void SetStyle(ControlStyles styles,bool enabled){}
  protected Graphics CreateGraphics()=>Graphics.FromImage(null);
  public Rectangle Bounds {
   get=>bounds;
   set{
    var old=bounds;bounds=value;
    if(Visible){
     if(old.Size!=value.Size)SDL_SetWindowSize(Handle,Width,Height);
     SDL_SetWindowPosition(Handle,Left,Top);
     Invalidate();
    }
   }
  }
  public int Width=>bounds.Width;
  public int Height=>bounds.Height;
  public int Top=>bounds.Top;
  public int Left=>bounds.Left;
  public Point Location {get=>bounds.Location;set=>Bounds=new(value,Size);}
  public Size Size=>bounds.Size;
  public Size ClientSize {get=>Size;set=>Bounds=new(Location,value);}
  public Rectangle ClientRectangle=>new(Point.Empty,Size);
  public Cursor Cursor {set=>value.Use();}
  public bool Capture{get;set;}
  public event EventHandler Shown,FormClosing,MouseLeave,MouseCaptureChanged;
  public event EventHandler<MouseEventArgs> MouseDown,MouseUp,MouseMove,MouseClick,MouseDoubleClick,MouseWheel;
  public event EventHandler<KeyEventArgs> KeyDown;
  protected abstract void OnPaint(PaintEventArgs e);
  protected virtual void OnMouseDown(MouseEventArgs e)=>MouseDown?.Invoke(this,e);
  protected virtual void OnMouseUp(MouseEventArgs e)=>MouseUp?.Invoke(this,e);
  protected virtual void OnMouseMove(MouseEventArgs e)=>MouseMove?.Invoke(this,e);
  protected virtual void OnMouseWheel(MouseEventArgs e)=>MouseWheel?.Invoke(this,e);
  protected virtual void OnMouseLeave(EventArgs e)=>MouseLeave?.Invoke(this,e);
  protected virtual void OnKeyPress(KeyPressEventArgs e){}
  protected virtual bool ProcessCmdKey(ref Message message,Keys key)=>false;
  protected Keys ModifierKeys=0;
  public void Close()=>closed=true;
  public void Invalidate()=>dirty=true;
  public void DrawToBitmap(Bitmap bitmap,Rectangle rect){
   using var g=Graphics.FromImage(bitmap);
   OnPaint(new(g,rect));
  }
  void Paint(){
   dirty=false;
   if(surface==null||surface.Width!=Width||surface.Height!=Height){
    surface?.Dispose();
    surface=new Bitmap(Width,Height);
    if(texture!=IntPtr.Zero)SDL_DestroyTexture(texture);
    texture=SDL_CreateTexture(renderer,SDL_PIXELFORMAT_ARGB8888,(int)SDL_TextureAccess.SDL_TEXTUREACCESS_STREAMING,Width,Height);
    if(texture==IntPtr.Zero)throw new Exception(SDL_GetError());
   }
   DrawToBitmap(surface,ClientRectangle);
   SDL_UpdateTexture(texture,IntPtr.Zero,surface.image.GetPixels(),surface.image.RowBytes);
   SDL_RenderCopy(renderer,texture,IntPtr.Zero,IntPtr.Zero);
   SDL_RenderPresent(renderer);
  }
  Point? grip;
  unsafe void Dispatch(SDL_Event e){
   if(e.type==SDL_QUIT){quit=true;return;}
   if(e.window.windowID!=SDL_GetWindowID(Handle))return;
   switch(e.type){
    case SDL_WINDOWEVENT:
     switch(e.window.windowEvent){
      case SDL_WINDOWEVENT_CLOSE:Close();break;
      case SDL_WINDOWEVENT_EXPOSED:Invalidate();break;
      case SDL_WINDOWEVENT_LEAVE:OnMouseLeave(EventArgs.Empty);break;
      case SDL_WINDOWEVENT_MINIMIZED:WindowState=FormWindowState.Minimized;break;
      case SDL_WINDOWEVENT_RESTORED:WindowState=FormWindowState.Normal;Invalidate();break;
      case SDL_WINDOWEVENT_FOCUS_LOST:grip=null;Capture=false;MouseCaptureChanged?.Invoke(this,EventArgs.Empty);break;
     }
     break;
    case SDL_TEXTINPUT:
     var text=System.Runtime.InteropServices.Marshal.PtrToStringUTF8((IntPtr)e.text.text);
     foreach(char c in text)OnKeyPress(new(c));
     break;
    case SDL_KEYDOWN:
     var code=(Keys)e.key.keysym.sym;
     var mods=e.key.keysym.mod;
     bool ctrl=(mods&(SDL_Keymod.KMOD_CTRL|SDL_Keymod.KMOD_GUI))!=0;
     ModifierKeys=ctrl?Keys.Control:0;
     var message=new Message();
     if(!ProcessCmdKey(ref message,code|ModifierKeys))KeyDown?.Invoke(this,new(code,ctrl,(mods&SDL_Keymod.KMOD_ALT)!=0));
     break;
    case SDL_KEYUP:ModifierKeys=0;break;
    case SDL_MOUSEWHEEL:
     SDL_GetMouseState(out var x,out var y);
     OnMouseWheel(new(0,0,x,y,e.wheel.y*120));break;
    case SDL_MOUSEMOTION:
     if(grip is Point offset)Location=Cursor.Position-new Size(offset);
     else OnMouseMove(new(0,0,e.motion.x,e.motion.y,0));
     break;
    case SDL_MOUSEBUTTONDOWN:
    case SDL_MOUSEBUTTONUP:
     var m=new MouseEventArgs((MouseButtons)e.button.button,e.button.clicks,e.button.x,e.button.y,0);
     if(e.type==SDL_MOUSEBUTTONDOWN){
      if(this is PixelForm panel&&panel.HeaderDrag(m.Location))grip=m.Location;
      else OnMouseDown(m);
     }else if(grip!=null)grip=null;
     else{
      OnMouseUp(m);
      if(m.Clicks==2)MouseDoubleClick?.Invoke(this,m);
      else MouseClick?.Invoke(this,m);
     }
     break;
   }
  }
  public DialogResult ShowDialog(Form owner=null){
   if(StartPosition==FormStartPosition.CenterParent){
    var a=Screen.FromPoint(Cursor.Position).WorkingArea;
    Location=new(a.Left+(a.Width-Width)/2,a.Top+(a.Height-Height)/2);
   }
   Handle=SDL_CreateWindow(Text,Left,Top,Width,Height,SDL_WindowFlags.SDL_WINDOW_BORDERLESS);
   if(Handle==IntPtr.Zero)throw new Exception(SDL_GetError());
   renderer=SDL_CreateRenderer(Handle,-1,0);
   if(renderer==IntPtr.Zero)throw new Exception(SDL_GetError());
   TopMost=top||owner?.TopMost==true;
   SDL_RaiseWindow(Handle);
   SDL_StartTextInput();
   Shown?.Invoke(this,EventArgs.Empty);
   while(!closed&&!quit){
    if(dirty)Paint();
    if(SDL_WaitEventTimeout(out var e,8)==1)Dispatch(e);
    Timer.Pump();
   }
   FormClosing?.Invoke(this,EventArgs.Empty);
   if(owner!=null)owner.Invalidate();
   return result;
  }
  protected virtual void Dispose(bool disposing){
   surface?.Dispose();
   if(texture!=IntPtr.Zero)SDL_DestroyTexture(texture);
   if(renderer!=IntPtr.Zero)SDL_DestroyRenderer(renderer);
   if(Handle!=IntPtr.Zero)SDL_DestroyWindow(Handle);
   Handle=IntPtr.Zero;
  }
  public void Dispose()=>Dispose(true);
 }
}
