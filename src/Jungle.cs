using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

partial class World {
 // A closed canopy uses the terrestrial simulation, with no exposed sky.
 bool jungle;
 int[] clearings;
 void BuildJungle(){
  tundra=null;polarBase=null;cloudLight=null;
  skyH=Math.Max(1,bh/3);
  skyMask=new int[w*skyH];billows=new double[w*(skyH+12)];
  var sheet=ImageAsset("jungle");
  clearings=new int[bands];
  using(var g=Graphics.FromImage(bitmap)){
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.PixelOffsetMode=PixelOffsetMode.Half;
   g.Clear(Color.FromArgb(12,35,37));
   for(int band=0;band<bands;band++){
    int floor=Floor(band*3+1);
    int top=band==0?0:Floor((band-1)*3+2)+8;
    int height=(int)Math.Round((floor-top)/.824);
    int width=height*3;
    int offset=bands==1?(w-width)/2:(int)(w*.5-width*(.24+.15*band));
    clearings[band]=offset;
    for(int x=offset-width*((Math.Max(0,offset)+width-1)/width);x<w;x+=width){
     int ground=floor-top,cut=(int)(sheet.Height*.824);
     int bottom=band==bands-1?h:top+height;
     g.DrawImage(sheet,new Rectangle(x,top,width,ground),2,2,sheet.Width-4,cut-2,GraphicsUnit.Pixel);
     g.DrawImage(sheet,new Rectangle(x,floor,width,bottom-floor),2,cut,sheet.Width-4,sheet.Height-cut-2,GraphicsUnit.Pixel);
    }
   }
  }
  var rect=new Rectangle(0,0,w,h);
  var data=bitmap.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
  Marshal.Copy(data.Scan0,bg,0,bg.Length);bitmap.UnlockBits(data);
  for(int i=0;i<bg.Length;i++)bg[i]&=0xffffff;
 }
 void JungleLight(){
  double sun=Math.Sin((day-.24)*Math.PI*2);
  double power=Smooth(Clamp(sun*2.2))*(1-Overcast())*(1-smoke);
  if(power<=0)return;
  for(int band=0;band<bands;band++){
   int floor=Floor(band*3+1),top=band==0?0:Floor((band-1)*3+2)+8;
   int height=floor-top,width=3*(int)Math.Round(height/.824);
   int start=clearings[band];
   while(start>0)start-=width;
   for(int x=start;x<w;x+=width){
    // Shafts originate at two gaps in the canopy, drifting with the sun.
    for(int k=0;k<2;k++){
     int key=x+band*397+k*79;
     double source=x+width*(k==0?.209:.642);
     double angle=.46*Math.Cos((day-.24)*Math.PI*2)+.036*Math.Sin(time*.58+key);
     double pulse=.77+.18*Math.Sin(time*.62+key);
     LightColumn(source,top,height,angle,height*.21,power*pulse*.46,key);
     LightColumn(source+height*.19,top,height,angle,height*.085,power*pulse*.32,key+1);
    }
   }
   for(int i=0;i<w/12;i++){
    int key=i*151+band*63;
    double life=(Rand(key)+time*(.09+.05*Rand(key+5)))%1;
    int x=(int)(w*Rand(key+7)+9*Math.Sin(time*.58+key)+life*14);
    int y=floor-(int)(height*(.12+.65*life)+5*Math.Sin(time+key));
    double shine=power*Math.Sin(life*Math.PI)*(.58+.38*Math.Sin(time*2.1+key));
    Tint(x,y,0xfff8a4,shine);Tint(x-1,y,0xfaee75,shine*.3);
   }
  }
 }
 void JungleFloor(){
  for(int b=0;b<bands;b++){
   int root=Floor(b*3+2)+7;
   for(int i=0;i<w/34+1;i++){
    int seed=i*559+b*171;
    int x=34*i+(int)(Rand(seed)*31);
    int height=7+(int)(Rand(seed+17)*12);
    double burn=Char(b,x);
    PlantSprite(Plant.Fern,x,root,height+9,height,seed,Breeze(seed),burn,1-burn,i%2==0);
   }
  }
 }
}
