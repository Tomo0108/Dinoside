using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.IO.Compression;

// Offline world-space scenery. All sizes in logical pixels. No window size
// enters this program. The runtime selects a centred viewport from these strips.
class Wide {
 const int H=148,W=8192;
 static int[] map=new int[W*H];
 static short[] coords=new short[W];
 static int id;
 class Panel{
  public int w;
  public int[] p;
  public bool wing;
  public Panel(string name,int y,int height,bool extra){
   wing=extra;
   bool cone=id==4&&!extra;
   using(var img=new Bitmap("art/"+name+".png")){
    int ht=height-4;
    int ground=cone?91:H;
    int start=cone?37:0;
    w=(int)Math.Round((img.Width-4)*ground/(double)(ht-start));
    using(var bmp=new Bitmap(w,H,PixelFormat.Format32bppRgb)){
     using(var g=Graphics.FromImage(bmp)){
      g.InterpolationMode=InterpolationMode.HighQualityBicubic;
      g.PixelOffsetMode=PixelOffsetMode.Half;
      if(cone)g.DrawImage(img,new Rectangle(0,0,w,H-ground),2,y+2,img.Width-4,start,GraphicsUnit.Pixel);
      g.DrawImage(img,new Rectangle(0,H-ground,w,ground),2,y+2+start,img.Width-4,ht-start,GraphicsUnit.Pixel);
     }
     p=new int[w*H];
     var bits=bmp.LockBits(new Rectangle(0,0,w,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
     Marshal.Copy(bits.Scan0,p,0,p.Length);bmp.UnlockBits(bits);
    }
   }
  }
 }
 static int Mix(int a,int b,double t){
  int q=(int)(256*Math.Min(1,Math.Max(0,t)));
  return (int)(((((uint)a&0xff00ff)*(256-(uint)q)+((uint)b&0xff00ff)*(uint)q)>>8)&0xff00ff)|((((a&65280)*(256-q)+(b&65280)*q)>>8)&65280);
 }
 // Vary overlap along the terrain to break up vertical seams.
 static int Lay(Panel panel,int start,int side,int from,int to,int blend){
  int count=Math.Abs(to-from);
  for(int i=0;i<count;i++){
   int x=start+i*side;
   if(x<0||x>=W)break;
   int u=from+Math.Sign(to-from)*i;
   if(i>=blend/2)coords[x]=(short)((panel.wing?-1:1)*(1+u*10000/panel.w));
   for(int y=0;y<H;y++){
    int c=panel.p[y*panel.w+u]&0xffffff,k=y*W+x;
    if(i<blend){
     double phase=y*.11+x*.008;
     double t=(double)i/blend+.10*Math.Sin(phase)+.055*Math.Sin(phase*3.7);
     t=Math.Max(0,Math.Min(1,(t-.16)/.68));
     c=Mix(map[k],c,t*t*(3-2*t));
    }
    map[k]=c;
   }
  }
  return start+side*count;
 }
 static void Bake(){
  int row=id%3;
  string name=new[]{"valleys","episodes","ford","polar"}[id/3];
  var core=new Panel(name,341*row,341,false);
  int[] cuts=id<3?new[]{0,259,488,724}:id<6?new[]{0,242,482,724}:new[]{0,243,481,724};
  var wing=id>=9?core:new Panel(new[]{"ranges","coasts","shallows"}[id/3],cuts[row],cuts[row+1]-cuts[row],true);
  bool centralWing=id<=3||id==5;
  Panel centre=centralWing?wing:core;
  int pad=id==0?72:centralWing?24:0;
  int half=centre.w/2-pad;
  Lay(centre,W/2-half,1,pad,pad+2*half,0);
  for(int side=-1;side<=1;side+=2){
   int edge=W/2+(side<0?-half-1:half);
   for(int j=0;edge>=0&&edge<W;j++){
    bool alternate=centralWing&&j%2==0;
    var panel=alternate?core:wing;
    int blend=id>=9?70:Math.Min(95,panel.w/7);
    int a=(int)(panel.w*(.025+.035*((j+(side>0?2:1))%3)));
    int b=panel.w-1-(int)(panel.w*(.026+.047*((j+2)%3)));
    if(id==0&&alternate){a=(int)(panel.w*.165);b=(int)(panel.w*.786);} // keep cropped side branches outside the sky
    if(id==1&&alternate)a=(int)(panel.w*.21); // no duplicate painted sun
    if(id==2&&!alternate)a=(int)(panel.w*.20);
    if(id>=9){a=(int)(panel.w*(.08+.04*(j%3)));b=panel.w-1-(int)(panel.w*(.09+.05*(j%4)));}
    bool reverse=(j%3==1)^(side<0);
    if(id==4&&j==0)reverse=side>0;
    edge=Lay(panel,edge-side*blend,side,reverse?b:a,reverse?a:b,blend);
   }
  }
  if(Array.Exists(coords,x=>x==0))throw new Exception("gap");
  string file="art/wide-"+id;
  using(var output=File.Create(file+".bin"))
  using(var z=new GZipStream(output,CompressionMode.Compress))
  using(var data=new BinaryWriter(z)){
   foreach(short x in coords)data.Write(x);
   var scan=new byte[W*3];
   for(int y=0;y<H;y++){
    int prev=0;
    for(int x=0;x<W;x++){
     int c=map[y*W+x];
     for(int j=0;j<3;j++)scan[x*3+j]=(byte)((c>>(j*8))-(prev>>(j*8)));
     prev=c;
    }
    data.Write(scan);
   }
  }
  Console.WriteLine("{0}: {1} + {2} px; {3} bytes",id,core.w,wing.w,new FileInfo(file+".bin").Length);
 }
 static void Main(){for(id=0;id<12;id++){Array.Clear(coords,0,W);Bake();}}
}


