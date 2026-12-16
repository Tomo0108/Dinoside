using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Shared look for the notebook and the viewer settings: everything is drawn on a small
// "dot" canvas with the dot fonts from assets, then scaled up by a whole number so the
// UI has the same crisp pixels as the game itself.
static class Dots {
#if !MAC
 // Shared for the application lifetime. The shell also uses the native icon group.
 static readonly Lazy<Icon> footprint=new Lazy<Icon>(()=>new Icon(
  typeof(Dots).Assembly.GetManifestResourceStream("Dinoside.ico"),SystemInformation.IconSize));
 public static Icon AppIcon {get{return footprint.Value;}}
 static PrivateFontCollection fonts;
 static readonly List<IntPtr> memory=new List<IntPtr>();
 static readonly Dictionary<string,Font> cache=new Dictionary<string,Font>();
 // Resource name, file name in assets, family name.
 static readonly string[][] files={
  new[]{"font-body.ttf","x12y12pxMaruMinya.ttf","x12y12pxMaruMinya"},
  new[]{"font-latin.ttf","x14y24pxHeadUpDaisy.ttf","x14y24pxHeadUpDaisy"},
  new[]{"font-header.ttf","EnkaDotGothic24.ttf","EnkaDotGothic24"},
  new[]{"font-title.ttf","Melonano_Ver.1.0.ttf","Melonano|メロナーノ"},
  new[]{"font-caption.ttf","madoufmg.ttf","Madou Futo Maru Gothic|魔導太丸ゴシック"}
 };
#else
 public static object AppIcon=>null;
#endif
 public static readonly Color
  Ink=C(0x1c2a24),Night=C(0x173a33),Pine=C(0x22513f),Teal=C(0x2f7d62),Leaf=C(0x8cc068),Mint=C(0xcfe6b8),
  Paper=C(0xf7f0da),Page=C(0xefe5c6),Sand=C(0xe3d5aa),Line=C(0xc9b88a),Muted=C(0x766d55),Gold=C(0xf2c14e),
  Amber=C(0xd9912f),Rust=C(0xc0563c),White=C(0xfffbef),Shade=C(0xb7a477);
 public static Color C(int rgb){return Color.FromArgb(rgb|unchecked((int)0xff000000));}

#if !MAC
 // Preview tool only: use installed copies of the fonts instead of the embedded ones.
 internal static bool PreferInstalled=false;
 static void Load(){
  if(fonts!=null)return;
  fonts=new PrivateFontCollection();
  foreach(var file in files){
   byte[] data=null;
   using(var s=typeof(Dots).Assembly.GetManifestResourceStream(file[0]))
    if(s!=null){data=new byte[s.Length];s.Read(data,0,data.Length);}
   if(data==null){
    // Unbuilt runs (or a build without the fonts) use the copy in assets.
    try{
     var dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets");
     if(Directory.Exists(dir)){
      var path=Directory.GetFiles(dir,file[1],SearchOption.AllDirectories).FirstOrDefault();
      if(path!=null)data=File.ReadAllBytes(path);
     }
    }catch(IOException){}catch(UnauthorizedAccessException){}
   }
   if(data==null)continue;
   try{
    IntPtr p=Marshal.AllocCoTaskMem(data.Length);
    Marshal.Copy(data,0,p,data.Length);
    fonts.AddMemoryFont(p,data.Length);memory.Add(p);
   }catch(Exception){}
  }
 }
 static Font Get(int which,int size){
  string key=which+"/"+size;Font f;
  if(cache.TryGetValue(key,out f))return f;
  Load();
  // Family names can come back localized (Japanese Windows), so accept each listed name.
  var names=files[which][2].Split('|');
  var family=PreferInstalled?null:fonts.Families.FirstOrDefault(z=>names.Contains(z.Name));
  if(PreferInstalled)try{family=new FontFamily(names[0]);}catch(ArgumentException){}
  if(family!=null)f=new Font(family,size,FontStyle.Regular,GraphicsUnit.Pixel);
  else f=new Font(which==0?"Yu Gothic UI":"Segoe UI",size*.84f,FontStyle.Bold,GraphicsUnit.Pixel);
  return cache[key]=f;
 }
 // 12 dot Japanese and Latin text.
#else
 static Font Get(int which,int size)=>Font.Get(which,size);
#endif
 public static Font Body{get{return Get(0,12);}}
 // 24 dot (double) Japanese headings.
 public static Font Heading{get{return Get(2,24);}}
 // 16 dot bold face (Melonano) for creature names in the notebook.
 public static Font Title{get{return Get(3,16);}}
 // 16 dot rounded face (Madou Futo Maru Gothic) for window titles.
 public static Font Caption{get{return Get(4,16);}}
 // 24 dot Latin names and numbers.
 public static Font Latin{get{return Get(1,24);}}
#if !MAC
 public static bool Loaded{get{Load();return fonts.Families.Length>0;}}
#else
 public static bool Loaded=>true;
#endif

}

class Pix {
 public readonly Graphics g;
 static readonly StringFormat format=MakeFormat();
 static StringFormat MakeFormat(){
  var f=(StringFormat)StringFormat.GenericTypographic.Clone();
  f.FormatFlags|=StringFormatFlags.MeasureTrailingSpaces|StringFormatFlags.NoWrap;
  return f;
 }
 readonly Dictionary<Color,SolidBrush> brushes=new Dictionary<Color,SolidBrush>();
 public Pix(Graphics graphics){
  g=graphics;
  g.SmoothingMode=SmoothingMode.None;g.InterpolationMode=InterpolationMode.NearestNeighbor;
  g.PixelOffsetMode=PixelOffsetMode.Half;g.TextRenderingHint=TextRenderingHint.SingleBitPerPixelGridFit;
 }
 public SolidBrush B(Color c){SolidBrush b;if(!brushes.TryGetValue(c,out b))brushes[c]=b=new SolidBrush(c);return b;}
 public void Fill(int x,int y,int w,int h,Color c){if(w>0&&h>0)g.FillRectangle(B(c),x,y,w,h);}
 public void Dot(int x,int y,Color c){g.FillRectangle(B(c),x,y,1,1);}
 public void HLine(int x,int y,int w,Color c){Fill(x,y,w,1,c);}
 public void VLine(int x,int y,int h,Color c){Fill(x,y,1,h,c);}
 // Box with a one dot outline and clipped corners, the basic pixel-art panel.
 public void Box(int x,int y,int w,int h,Color fill,Color edge){
  Fill(x+1,y+1,w-2,h-2,fill);
  HLine(x+1,y,w-2,edge);HLine(x+1,y+h-1,w-2,edge);VLine(x,y+1,h-2,edge);VLine(x+w-1,y+1,h-2,edge);
 }
 // Raised box: outline, light top edge and a darker lip at the bottom.
 public void Raised(int x,int y,int w,int h,Color fill,Color edge,Color light,Color dark){
  Box(x,y,w,h,fill,edge);
  HLine(x+1,y+1,w-2,light);HLine(x+1,y+h-2,w-2,dark);
 }
 public void Sunken(int x,int y,int w,int h,Color fill,Color edge){
  Box(x,y,w,h,fill,edge);
  HLine(x+1,y+1,w-2,Dots.Shade);
 }
 public int Measure(string s,Font f){
  if(string.IsNullOrEmpty(s))return 0;
  return (int)Math.Ceiling(g.MeasureString(s,f,PointF.Empty,format).Width-.01);
 }
 public int Text(string s,int x,int y,Font f,Color c){
  if(string.IsNullOrEmpty(s))return 0;
  g.DrawString(s,f,B(c),x,y,format);
  return Measure(s,f);
 }
 public void Right(string s,int right,int y,Font f,Color c){Text(s,right-Measure(s,f),y,f,c);}
 public void Center(string s,int x,int w,int y,Font f,Color c){Text(s,x+(w-Measure(s,f))/2,y,f,c);}
 public string Fit(string s,int width,Font f){
  if(Measure(s,f)<=width)return s;
  for(int n=s.Length-1;n>0;n--){var t=s.Substring(0,n).TrimEnd()+"…";if(Measure(t,f)<=width)return t;}
  return "";
 }
 // Draws a small pattern given as rows of characters; '#' uses the first colour, '+' the second.
 public void Pattern(string[] rows,int x,int y,Color a,Color b){
  for(int j=0;j<rows.Length;j++)for(int i=0;i<rows[j].Length;i++){
   char ch=rows[j][i];
   if(ch=='#')Dot(x+i,y+j,a);else if(ch=='+')Dot(x+i,y+j,b);
  }
 }
 public void Image(Bitmap b,int x,int y){g.DrawImageUnscaled(b,x,y);}
 public void Image(Bitmap b,int x,int y,int w,int h){g.DrawImage(b,new Rectangle(x,y,w,h),0,0,b.Width,b.Height,GraphicsUnit.Pixel);}
}

// A dialog whose whole client area is a dot canvas scaled by a whole number.
abstract class PixelForm:Form {
 protected readonly int W,H;
 protected int Z=2;
 Bitmap canvas;
 class Hot {public string id;public Rectangle r;public Action click;public Action<int> wheel;public bool hand;}
 readonly List<Hot> hots=new List<Hot>();
 string hover,press;
 Point mouse=new Point(-1,-1);

 protected PixelForm(int width,int height){
  Icon=Dots.AppIcon;
  W=width;H=height;
  AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
  SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.Selectable,true);
  FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;MinimizeBox=false;
  StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;KeyPreview=true;
  BackColor=Dots.Ink;
  var area=Screen.FromPoint(Cursor.Position).WorkingArea;
  float dpi;
  using(var g=CreateGraphics())dpi=g.DpiX/96f;
  // Two device pixels per dot at 100 %, more on high-DPI screens, fewer when the screen is too small.
  int z=Math.Max(1,(int)Math.Round(2*dpi));
  // On large monitors grow further, up to about three quarters of the screen, so the
  // dot text stays easy to read.
  while(W*(z+1)<=area.Width*.78&&H*(z+1)<=area.Height*.86)z++;
  while(z>1&&(W*z>area.Width-24||H*z>area.Height-48))z--;
  Z=z;ClientSize=new Size(W*Z,H*Z);
  canvas=new Bitmap(W,H,PixelFormat.Format32bppArgb);
 }
#if MAC
 internal bool HeaderDrag(Point point)=>point.Y<Head*Z&&point.X<(W-CloseWidth)*Z;
#endif
 protected const int Head=30;
 const int CloseWidth=32;
 protected abstract string CaptionText{get;}
 protected virtual string HeaderInfo{get{return "";}}
 // EnkaDotGothic24 lacks 鑑. Draw the missing cell at the native 24-dot size.
 static readonly string[] kan={
  "   ##           ##     ",
  "  ####   ###### ##     ",
  "  ####   ## ##  ##     ",
  " ##  ##  ## ##  #######",
  "##    ## ###### ##     ",
  "##    ## ##  ## ##     ",
  " ######  ##  ####      ",
  " ######  ######        ",
  "   ##    ## ##   ######",
  "   ##    ## ##         ",
  "######## ######        ",
  "########               ",
  "   ##    ############# ",
  "   ##    ############# ",
  "## ## ## ##  ##  ## ## ",
  "## ## ## ##  ##  ## ## ",
  "## ####  ##  ##  ## ## ",
  " # ####  ##  ##  ## ## ",
  "   ##    ##  ##  ## ## ",
  "   ##### ##  ##  ## ## ",
  "######## ##  ##  ## ## ",
  "#####   ###############",
  "##      ###############"
 };
 void DrawHeader(Pix p){
  int right=W-CloseWidth;
  p.Fill(0,0,W,Head,Dots.Night);
  p.HLine(0,Head-1,W,Dots.Ink);
  // Window title in the 16 dot rounded face, followed by the logo.
  int tw=p.Text(CaptionText,10,7,Dots.Caption,Dots.White);
  p.VLine(10+tw+8,7,16,Dots.Teal);
  p.Text("DINOSIDE",10+tw+17,9,Dots.Body,Dots.Gold);
  p.Right(HeaderInfo,right-8,9,Dots.Body,Dots.Mint);
  if(Hovered("windowClose"))p.Fill(right,0,CloseWidth,Head-1,Pressed("windowClose")?Dots.C(0x953d30):Dots.Rust);
  else p.VLine(right,6,18,Dots.Teal);
  for(int i=0;i<9;i++){
   p.Fill(right+11+i,10+i,2,2,Dots.White);
   p.Fill(right+19-i,10+i,2,2,Dots.White);
  }
  Hit("windowClose",W-CloseWidth,0,CloseWidth,Head,()=>DialogResult=DialogResult.Cancel);
 }
#if !MAC
 protected override void WndProc(ref Message m){
  base.WndProc(ref m);
  if(m.Msg!=0x84||m.Result!=(IntPtr)1)return; // WM_NCHITTEST, HTCLIENT
  var pt=PointToClient(new Point(unchecked((int)m.LParam.ToInt64())));
  if(pt.Y>=0&&pt.Y<Head*Z&&pt.X>=0&&pt.X<(W-CloseWidth)*Z)m.Result=(IntPtr)2;
 }
#endif
 public void CheckHeader(){
  if(Size!=ClientSize||FormBorderStyle!=FormBorderStyle.None)throw new Exception("Duplicate frame");
#if !MAC
  foreach(int x in new[]{20,W-16}){
   var pt=PointToScreen(new Point(x*Z,15*Z));
   var msg=Message.Create(Handle,0x84,IntPtr.Zero,(IntPtr)((pt.Y<<16)|(pt.X&65535)));
   WndProc(ref msg);
   if(msg.Result.ToInt32()!=(x==20?2:1))throw new Exception("Header hit test");
  }
#endif
  var close=At(new Point(W-16,15));
  if(close==null||close.id!="windowClose")throw new Exception("No close button");
  close.click();
  if(DialogResult!=DialogResult.Cancel)throw new Exception("Close must cancel");
 }
 protected abstract void Compose(Pix p);
 // Cuts the window corners into dot steps, like the clipped corners of the panels.
 protected void RoundCorners(){
#if !MAC
  int[] inset={2,1};
  var shape=new Region(new Rectangle(0,0,W*Z,H*Z));
  for(int j=0;j<inset.Length;j++){
   int a=inset[j]*Z,y0=j*Z,y1=(H-1-j)*Z;
   shape.Exclude(new Rectangle(0,y0,a,Z));shape.Exclude(new Rectangle(W*Z-a,y0,a,Z));
   shape.Exclude(new Rectangle(0,y1,a,Z));shape.Exclude(new Rectangle(W*Z-a,y1,a,Z));
  }
  var old=Region;Region=shape;if(old!=null)old.Dispose();
#endif

 }

 // A stepped contour keeps the corners crisp at every integer zoom.
 static readonly int[] cornerInset={4,2,1,1};
 protected static void MeasurePanel(Pix p,int x,int y,int width,int height,Color fill){
  int rows=cornerInset.Length;
  p.Fill(x,y+rows,width,height-2*rows,fill);
  for(int j=0;j<rows;j++){
   int inset=cornerInset[j];
   p.HLine(x+inset,y+j,width-2*inset,fill);
   p.HLine(x+inset,y+height-1-j,width-2*inset,fill);
  }
 }
 // Registers a clickable region for the frame being drawn.
 protected void Hit(string id,int x,int y,int w,int h,Action click,Action<int> wheel=null,bool hand=true){
  hots.Add(new Hot{id=id,r=new Rectangle(x,y,w,h),click=click,wheel=wheel,hand=hand&&click!=null});
 }
 protected string Hover{get{return hover;}}
 protected bool Hovered(string id){return hover==id;}
 protected bool Pressed(string id){return press==id&&hover==id;}
 protected Point Mouse{get{return mouse;}}

 // Pixel button: raised, sinks by one dot while pressed.
 protected void Button(Pix p,string id,int x,int y,int w,int h,string text,bool primary,Action click,bool enabled=true){
  bool down=enabled&&Pressed(id),over=enabled&&Hovered(id);
  Color fill=!enabled?Dots.Sand:primary?(over?Dots.C(0x379170):Dots.Teal):(over?Dots.White:Dots.Paper);
  Color ink=!enabled?Dots.Muted:primary?Dots.White:Dots.Ink;
  Color dark=primary?Dots.Pine:Dots.Shade,light=primary?Dots.C(0x4fa983):Dots.White;
  if(down){p.Box(x,y+1,w,h-1,fill,Dots.Ink);}
  else{p.Fill(x+1,y+h-1,w-2,1,Dots.Ink);p.Raised(x,y,w,h-1,fill,Dots.Ink,light,dark);}
  int ty=y+(h-1-12)/2+(down?1:0);
  p.Center(text,x,w,ty,Dots.Body,ink);
  if(enabled)Hit(id,x,y,w,h,click);
 }
 // Segmented choice; returns nothing, calls pick with the chosen index.
 protected void Segments(Pix p,string id,int x,int y,int w,int h,string[] items,int selected,Action<int> pick){
  p.Box(x,y,w,h,Dots.Sand,Dots.Ink);
  int n=items.Length;
  for(int i=0;i<n;i++){
   int x0=x+1+(w-2)*i/n,x1=x+1+(w-2)*(i+1)/n;
   string key=id+i;int k=i;
   if(i==selected){p.Fill(x0,y+1,x1-x0,h-2,Dots.Teal);p.HLine(x0,y+1,x1-x0,Dots.C(0x4fa983));}
   else if(Hovered(key))p.Fill(x0,y+1,x1-x0,h-2,Dots.Page);
   if(i>0)p.VLine(x0,y+1,h-2,Dots.Ink);
   p.Center(items[i],x0,x1-x0,y+(h-12)/2,Dots.Body,i==selected?Dots.White:Dots.Ink);
   Hit(key,x0,y,x1-x0,h,()=>pick(k));
  }
 }
 // Pixel switch with a label.
 protected void Switch(Pix p,string id,int x,int y,int w,string text,string note,bool on,Action toggle){
  bool over=Hovered(id);
  if(over)p.Fill(x-3,y-2,w+6,note==null?16:28,Dots.Page);
  int sx=x,sy=y;
  p.Box(sx,sy,22,12,on?Dots.Teal:Dots.Shade,Dots.Ink);
  if(on){p.HLine(sx+1,sy+1,20,Dots.C(0x4fa983));p.Pattern(new[]{"    #","   # ","# #  "," #   "},sx+4,sy+4,Dots.White,Dots.White);}
  int kx=on?sx+11:sx+1;
  p.Raised(kx,sy+1,10,10,Dots.White,Dots.Ink,Dots.White,Dots.Sand);
  p.Text(text,x+28,y,Dots.Body,Dots.Ink);
  if(note!=null)p.Text(note,x+28,y+13,Dots.Body,Dots.Muted);
  Hit(id,x-3,y-2,w+6,note==null?16:28,toggle);
 }
 // Section caption with a small leaf mark.
 protected void Caption(Pix p,string text,int x,int y){
  p.Pattern(new[]{" ## ","####","#+##"," ## "," +  "},x,y+3,Dots.Teal,Dots.Pine);
  p.Text(text,x+7,y,Dots.Body,Dots.Pine);
 }
 // Key cap like [J].
 protected int Key(Pix p,string key,int x,int y){
  int w=Math.Max(13,p.Measure(key,Dots.Body)+6);
  p.Fill(x+1,y+13,w-2,1,Dots.Shade);
  p.Box(x,y,w,13,Dots.White,Dots.Line);
  p.Center(key,x,w,y+1,Dots.Body,Dots.Ink);
  return w;
 }

 protected override void OnPaint(PaintEventArgs e){
  hots.Clear();
  using(var g=Graphics.FromImage(canvas)){
   var p=new Pix(g);
   g.Clear(Dots.Paper);
   Compose(p);
   DrawHeader(p);
  }
  var t=e.Graphics;
  t.InterpolationMode=InterpolationMode.NearestNeighbor;t.PixelOffsetMode=PixelOffsetMode.Half;t.CompositingMode=CompositingMode.SourceCopy;
  t.DrawImage(canvas,new Rectangle(0,0,W*Z,H*Z),0,0,W,H,GraphicsUnit.Pixel);

  UpdateHover();
 }
 // Draws the dialog into a bitmap at its real size (used by the tests and screenshots).
 public Bitmap Render(){
  var shot=new Bitmap(W*Z,H*Z);
  using(var g=Graphics.FromImage(shot))OnPaint(new PaintEventArgs(g,new Rectangle(0,0,W*Z,H*Z)));
  return shot;
 }
 Hot At(Point dot){
  for(int i=hots.Count-1;i>=0;i--)if(hots[i].r.Contains(dot))return hots[i];
  return null;
 }
 void UpdateHover(){
  var h=mouse.X<0?null:At(mouse);
  string id=h==null?null:h.id;
  Cursor=h!=null&&h.hand?Cursors.Hand:Cursors.Default;
  if(id!=hover){hover=id;Invalidate();}
 }
 protected override void OnMouseMove(MouseEventArgs e){
  base.OnMouseMove(e);
  mouse=new Point(e.X/Z,e.Y/Z);UpdateHover();
  OnDrag(mouse);
 }
 protected virtual void OnDrag(Point dot){}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);mouse=new Point(-1,-1);if(hover!=null){hover=null;Invalidate();}}
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);
  if(e.Button!=MouseButtons.Left)return;
  mouse=new Point(e.X/Z,e.Y/Z);
  var h=At(mouse);press=h==null?null:h.id;
  OnPress(mouse);
  Invalidate();
 }
 protected virtual void OnPress(Point dot){}
 protected override void OnMouseUp(MouseEventArgs e){
  base.OnMouseUp(e);
  if(e.Button!=MouseButtons.Left)return;
  mouse=new Point(e.X/Z,e.Y/Z);
  var h=At(mouse);string was=press;press=null;
  OnRelease();
  if(h!=null&&h.id==was&&h.click!=null)h.click();
  Invalidate();
 }
 protected virtual void OnRelease(){}
 protected override void OnMouseWheel(MouseEventArgs e){
  base.OnMouseWheel(e);
  var dot=new Point(e.X/Z,e.Y/Z);
  for(int i=hots.Count-1;i>=0;i--)if(hots[i].wheel!=null&&hots[i].r.Contains(dot)){hots[i].wheel(-Math.Sign(e.Delta));Invalidate();return;}
 }
 protected override void Dispose(bool disposing){
  if(disposing&&canvas!=null){canvas.Dispose();canvas=null;}
  base.Dispose(disposing);
 }
}
