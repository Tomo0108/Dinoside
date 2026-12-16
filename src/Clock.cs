using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Globalization;
using System.Collections.Generic;
partial class World {
 static readonly string clockPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"clock.ini");
 public TimeZoneInfo zone=Tokyo();
 public bool geological=true;
 static TimeZoneInfo Tokyo(){
  try{return TimeZoneInfo.FindSystemTimeZoneById("Tokyo Standard Time");}
  catch(TimeZoneNotFoundException){return TimeZoneInfo.CreateCustomTimeZone("Tokyo",TimeSpan.FromHours(9),"Tokyo","Tokyo");}
 }
 string AgeText(){return AgeText(ma);}
 public string AgeText(double date){
  if(geological)return date.ToString("0.##",CultureInfo.InvariantCulture)+" Ma";
  int units=(int)Math.Round((decimal)date*100,MidpointRounding.AwayFromZero);
  return "紀元前"+units.ToString(CultureInfo.InvariantCulture)+"万年";
 }
 // Both labels use the same pixel font, baseline and padding.
 sealed class ClockLabel {
  public int width;
  public Point[] dots;
  public ClockLabel(string text){
   var points=new List<Point>();
   using(var mask=new Bitmap(128,16))
   using(var g=Graphics.FromImage(mask)){
    var pix=new Pix(g);
    width=pix.Measure(text,Dots.Body);
    g.DrawString(text,Dots.Body,Brushes.White,PointF.Empty,StringFormat.GenericTypographic);
    for(int y=0;y<mask.Height;y++)for(int x=0;x<mask.Width;x++)
     if(mask.GetPixel(x,y).A>=128)points.Add(new Point(x,y));
   }
   dots=points.ToArray();
  }
 }
 ClockLabel ageLabel,timeLabel;
 double cachedMa;
 bool cachedGeological;
 long cachedMinute;
 TimeZoneInfo cachedZone;
 string LocalClock(DateTime utc){return TimeZoneInfo.ConvertTimeFromUtc(utc,zone).ToString("hh:mm tt",CultureInfo.InvariantCulture);}
 Rectangle ClockBounds(){
  if(ageLabel==null||cachedMa!=ma||cachedGeological!=geological){
   ageLabel=new ClockLabel(AgeText());
   cachedMa=ma;cachedGeological=geological;
  }
  var utc=DateTime.UtcNow;
  long minute=utc.Ticks/TimeSpan.TicksPerMinute;
  if(timeLabel==null||cachedMinute!=minute||cachedZone!=zone){
   timeLabel=new ClockLabel(LocalClock(utc));
   cachedMinute=minute;cachedZone=zone;
  }
  int left=ageLabel.width+17,width=timeLabel.width+12;
  return left+width+4>w?new Rectangle(4,25,width,19):new Rectangle(left,4,width,19);
 }
 public enum Shortcut {None,Settings,Journal}
 public Shortcut hover,pressed;
 public bool shortcutsVisible {get;private set;}

 public bool UpdateClockHover(Point p){
  var before=hover;
  bool visible=shortcutsVisible;
  var clock=ClockBounds();
  // Once open, include the gaps between the clock and both buttons.
  var region=visible?Rectangle.Union(clock,Rectangle.Union(ShortcutBounds(Shortcut.Settings),ShortcutBounds(Shortcut.Journal))):clock;
  shortcutsVisible=region.Contains(p);
  hover=ShortcutAt(p);
  return before!=hover||visible!=shortcutsVisible;
 }
 static readonly string[] cog={
  "     ###     ",
  " ##  ###  ## ",
  " ########### ",
  "  #########  ",
  "  ###   ###  ",
  "####     ####",
  "####     ####",
  "####     ####",
  "  ###   ###  ",
  "  #########  ",
  " ########### ",
  " ##  ###  ## ",
  "     ###     "
 };
 static readonly string[] book={
  "             ",
  " ####   #### ",
  "#++++# #++++#",
  "#+++++#+++++#",
  "#+---+#+---+#",
  "#+++++#+++++#",
  "#+---+#+---+#",
  "#+++++#+++++#",
  "#+++++#+++++#",
  "######+######",
  "=====###=====",
  "     ===     ",
  "             "
 };
 public Rectangle ShortcutBounds(Shortcut item){
  var clock=ClockBounds();
  bool below=clock.Right+50>w;
  int start=below?clock.Right-48:clock.Right+2;
  return new Rectangle(start+(item==Shortcut.Settings?0:25),below?clock.Bottom+2:clock.Top,23,19);
 }
 public Shortcut ShortcutAt(Point p){
  if(!shortcutsVisible)return Shortcut.None;
  if(ShortcutBounds(Shortcut.Settings).Contains(p))return Shortcut.Settings;
  if(ShortcutBounds(Shortcut.Journal).Contains(p))return Shortcut.Journal;
  return Shortcut.None;
 }
 void DrawShortcut(Shortcut item,string[] icon){
  Rectangle r=ShortcutBounds(item);
  bool hot=hover==item,down=hot&&pressed==item;
  for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){
   if((x==0||x==r.Width-1)&&(y==0||y==r.Height-1))continue;
   Tint(r.X+x,r.Y+y,down?0x153c40:hot?0x227563:0x081e31,hot?.97:.85);
  }
  for(int j=0;j<icon.Length;j++)for(int i=0;i<icon[j].Length;i++){
   char c=icon[j][i];if(c==' ')continue;
   int color=c=='='?0xca7736:c=='-'?0x926837:c=='+'?0xffdf92:
    item==Shortcut.Journal?0xfff9db:j>8?0x99d4da:0xe5ffff;
   Dot(r.X+(r.Width-13)/2+i,r.Y+3+j+(down?1:0),color);
  }
 }
 void ClockPanel(Rectangle r){
  for(int y=r.Top;y<r.Bottom;y++)for(int x=r.Left;x<r.Right;x++){
   if((x==r.Left||x==r.Right-1)&&(y==r.Top||y==r.Bottom-1))continue;
   Tint(x,y,0x081e31,.8);
  }
 }
 void Clock(){
  var clock=ClockBounds();
  if(clock.Top==4){
   ClockPanel(Rectangle.FromLTRB(4,4,clock.Right,clock.Bottom));
   for(int j=9;j<=17;j++)Tint(clock.Left-1,j,0xafd0ce,.52);
  }else{
   ClockPanel(new Rectangle(4,4,ageLabel.width+12,19));
   ClockPanel(clock);
  }
  if(shortcutsVisible){
   DrawShortcut(Shortcut.Settings,cog);DrawShortcut(Shortcut.Journal,book);
  }
  foreach(var pt in ageLabel.dots)Dot(10+pt.X,7+pt.Y,0xfffae7);
  foreach(var pt in timeLabel.dots)Dot(clock.Left+6+pt.X,clock.Top+3+pt.Y,0xffdc91);
 }
}
