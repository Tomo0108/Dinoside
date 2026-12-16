using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Linq;

partial class World {
 int[][] tundra;
 int[] polarBase;
 int polarH;
 double dayOffset;
 public void NorthernLights(){visit=0;PolarNight();Instant();}
 void PolarNight(){
  episode=hatched=0;mother=visitor=null;
  var places=db.Where(f=>f.mapped&&f.kind==6&&f.lat>61).ToArray();
  var f0=places[rng.Next(places.Length)];
  Scene(f0,(f0.old+f0.young)/2);
  dayOffset=.43;day=.75;
  Survey();
 }
 void PreparePolar(){
  tundra=null;polarBase=null;
  if(episode!=0||!site.mapped||Math.Abs(site.lat)<56)return;
  var img=ImageAsset("polar");
  polarH=bands==1?h:mountainH;
  int section=img.Height/3;
  tundra=new int[3][];
  polarBase=new int[w*polarH];
  for(int m=0;m<3;m++){
   if(bands==1){tundra[m]=new int[w*polarH];Panorama(9+m,tundra[m]);continue;}
   using(var g=Graphics.FromImage(bitmap)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    int margin=bands==1?1:img.Width/3;
    g.DrawImage(img,new Rectangle(0,0,w,polarH),margin,section*m+3,img.Width-2*margin,section-6,GraphicsUnit.Pixel);
   }
   var bits=bitmap.LockBits(new Rectangle(0,0,w,polarH),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
   tundra[m]=new int[w*polarH];
   Marshal.Copy(bits.Scan0,tundra[m],0,w*polarH);bitmap.UnlockBits(bits);
   for(int j=0;j<w*polarH;j++)tundra[m][j]&=0xffffff;
  }
  Array.Copy(tundra[0],bg,w*polarH);
 }
 void PolarSky(){
  double sun=Math.Sin((day-.24)*Math.PI*2);
  double dusk=Smooth(Clamp((.59-sun)/.56)),night=Smooth(Clamp((.03-sun)/.48));
  double cloudShade=.54*Overcast();
  for(int y=0;y<polarH;y++){
   double altitude=Clamp(y/(double)skyH);
   int evening=Mix(0x895899,0xff9964,altitude),blue=Mix(0x030f38,0x195592,altitude);
   int shift=y>polarH*.83&&y<polarH*.89?(int)(3*Math.Sin(time*2.4+y*6.8)):0;
   for(int x=0;x<w;x++){
    int k=w*y+x,i=x+shift<0||x+shift>=w?k:k+shift;
    int c=Mix(tundra[0][i],tundra[1][i],dusk);
    c=Mix(c,tundra[2][i],night);
    if(k<skyMask.Length&&skyMask[k]>0){
     double thickness=cloudLight[k]/255.0;
     int air=Mix(skyPixels[k],Mix(evening,0xffcd95,thickness*.82),dusk);
     air=Mix(air,Mix(blue,0x586eb1,thickness*.44),night);
     c=Mix(c,air,skyMask[k]/255.0);
    }
    if(cloudShade>0)c=Mix(c,0x243446,cloudShade);
    p[k]=c;
   }
  }
  Array.Copy(p,polarBase,polarBase.Length);
 }
}
