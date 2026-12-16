using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Collections.Generic;

partial class World {
 // Source rectangles in the two 1254px atlases. Roots and the bases of
 // boughs remain fixed while the outer leaf mass moves with the wind.
 enum Plant { Araucaria, Ginkgo, Pine, TreeFern, Cycad, Snag, Fern, Log, Rock,
  Needles, Fans, Twig, ForkedTwig, FernBed, Horsetails, Den, NestCup, Broken, RexBones, HornBones, LongBones, PlateBones, DuckBones, RaptorBones }
 static readonly int[,] crops={
  {4,7,412,414},{419,7,833,414},{840,3,1252,414},
  {3,425,412,828},{419,427,833,828},{571,649,969,1024},
  {2,848,413,1194},{419,911,832,1185},{841,899,1252,1185},
  {12,22,610,307},{639,20,1249,304},{12,320,610,592},{639,319,1248,592},
  {10,646,612,889},{637,610,1250,889},{9,910,619,1218},{639,953,1251,1228},{1030,650,1528,1024},
  {10,110,759,304},{780,88,1512,310},{9,444,759,637},{790,395,1488,637},
  {22,773,730,952},{809,802,1478,962}
 };
 static readonly int[][] sheets=new int[4][];
 static readonly Dictionary<int,int[]> plantTiles=new Dictionary<int,int[]>();
 static int[] Tile(Plant plant,int width,int height){
  int id=(int)plant,atlas=plant>=Plant.RexBones?3:plant==Plant.Snag||plant==Plant.Broken?2:id<9?0:1;
  int key=(id<<20)|(height<<10)|width;
  int[] tile;
  if(plantTiles.TryGetValue(key,out tile))return tile;
  Bitmap img=ImageAsset(atlas==3?"bones":atlas==2?"fauna3":atlas==0?"grove":"boughs");
  if(sheets[atlas]==null){
   var bits=img.LockBits(new Rectangle(0,0,img.Width,img.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
   int[] source=new int[img.Width*img.Height];
   try{for(int j=0;j<img.Height;j++)
    Marshal.Copy(IntPtr.Add(bits.Scan0,j*bits.Stride),source,j*img.Width,img.Width);
   }finally{img.UnlockBits(bits);}
   sheets[atlas]=source;
  }
  var src=sheets[atlas];
  double sx=img.Width/(atlas>=2?1536.0:1254),sy=img.Height/(atlas>=2?1024.0:1254);
  double x0=crops[id,0]*sx,y0=crops[id,1]*sy;
  double dx=(crops[id,2]-crops[id,0])*sx/width,dy=(crops[id,3]-crops[id,1])*sy/height;
  tile=new int[width*height];
  // Stratified opaque samples keep the bright frond tips and bark shadows.
  for(int v=0;v<height;v++)for(int u=0;u<width;u++){
   int r=0,g=0,b=0,n=0,center=0;
   for(int j=0;j<5;j++)for(int i=0;i<5;i++){
    int x=(int)(x0+dx*(u+.1+i*.2)),y=(int)(y0+dy*(v+.1+j*.2));
    int c=src[y*img.Width+x];
    if((uint)c>>24<139)continue;
    r+=c>>16&255;g+=c>>8&255;b+=c&255;n++;
    if(i==2&&j==2)center=c&0xffffff;
   }
   if(n<(atlas>=2?5:9))continue;
   int color=((r/n)<<16)|((g/n)<<8)|(b/n);
   if(center!=0)color=Mix(color,center,.45);
   tile[v*width+u]=Math.Max(1,color);
  }
  if(plantTiles.Count>=370)plantTiles.Clear();
  return plantTiles[key]=tile;
 }
 void PlantSprite(Plant plant,int cx,int ground,int width,int height,int key,
                  double sway,double scorch=0,double fade=1,bool flip=false,int start=0,int end=999){
  if(width<2||height<2||fade<=0)return;
  int[] tile=Tile(plant,width,height);
  bool timber=plant==Plant.Snag||plant==Plant.Broken;
  bool foliage=plant<Plant.RexBones&&!timber&&plant!=Plant.Rock&&plant!=Plant.Log&&plant!=Plant.NestCup&&plant!=Plant.Den;
  if(foliage)fade*=plant<=Plant.Pine?.81:plant<=Plant.Cycad?.88:.95;
  bool golden=scene==1&&tundra==null;
  double light=Math.Sin(time*.74+key)*.032+.045;
  double hue=Rand(key+451)-.5;
  for(int v=start;v<Math.Min(height,end);v++){
   int y=ground-height+1+v;
   if(y<0||y>=h)continue;
   double f=1-v/(double)height;
   int offset=(int)Math.Round(sway*f*f);
   int left=cx-width/2+offset;
   for(int u=Math.Max(0,-left);u<width&&u+left<w;u++){
    int ix=v*width+(flip?width-1-u:u);
    int c=tile[ix];if(c==0)continue;
    bool leaf=(c>>8&255)>(c>>16)*.87&&(c>>8&255)>(c&255);
    if(foliage&&leaf){
     if(scorch>0&&Rand(key+ix/3)<scorch*.94)continue;
     if(golden)c=Mix(c,0xd18839,.38);
     else if(tundra!=null)c=Mix(c,0x2e7888,.27);
     else if(f>.25)c=Mix(c,hue<0?0x176664:0xffdc58,light*f+Math.Abs(hue)*.22);
    }
    if(foliage&&leaf)c=Leaves(c,key);
    if(snowDepth>0&&foliage&&scorch<.1){
     int d=1+(int)(snowDepth*3);
     if((v<d||tile[ix-width*d]==0)&&Rand(key+ix/3)<snowDepth)
      c=Mix(c,v==0||tile[ix-width]==0?0xf7ffff:0xbdd9eb,.91);
    }
    if(timber&&(c>>16)>(c>>8&255)*1.42){
     double heat=Clamp((regrow[Ash(3*key,cx)]-time-39)/23);
     int hot=Mix(c,0xff791e,heat*(.22+.19*Math.Sin(time*6+ix/12)));
     c=Mix(Mix(c,0x352c31,.65),hot,heat);
    }
    if(foliage)c=Mix(c,0x436a61,plant<=Plant.Pine?.17:.10);
    if(scorch>0)c=Mix(c,leaf?0x674229:0x261c25,scorch*.82);
    int index=y*w+left+u;
    p[index]=fade>=1?c:Mix(p[index],c,fade);
   }
  }
 }
 double Breeze(int key){
  double flutter=.51*Math.Sin(time*1.31+key)+.29*Math.Sin(time*2.27+key*.17);
  double wind=airSpeed;
  return wind*1.36+flutter*(.34+.54*Math.Abs(wind));
 }
 void GroundPlants(){
  for(int band=0;band<bands;band++){
   int y=Floor(band*3+1);
   for(int i=0;i<w+8;i+=13){
    int seed=i*41+band*157+site.seed%317;
    int x=i+6;
    double loss=0;
    for(int u=x-6;u<=x+6;u++)loss=Math.Max(loss,regrow[Patch(band*3,u)]-time);
    double size=1-Clamp(loss/31);
    double tug=0;
    if(size>0)foreach(var eater in animals){
     if(eater.mode!="eat"||eater.lane/3!=band||High(eater)||Math.Abs(eater.goal-x)>6)continue;
     double pull=Smooth(Clamp((Chew(eater)-.09)*5))*Smooth(Clamp((.78-Chew(eater))*3));
     tug-=eater.dir*pull*eater.graze*3.5;
     size*=1-eater.graze*(.14*pull+.72*Smooth(Clamp(1-(eater.until-time-.6)/3.0)));
    }
    int ht=(int)((6+9*Rand(seed))*size);
    if(ht<3)continue;
    if(episode==0&&!WetField){
     int key=PatchKey(band,x);
     HabitatSprite(FoodKind(band,x),key,x,y+seed%3,ht/14.0,Breeze(key)*.68+tug,1,Char(band,x));
     continue;
    }
    var id=Rand(seed+6)>.68?Plant.Horsetails:Plant.FernBed;
    PlantSprite(id,x,y+seed%3,ht*2,ht,seed,Breeze(seed)*.78,0,1,seed%2==0);
   }
  }
 }
 void Cover(){
  for(int band=0;band<bands;band++)for(int k=0;k<Clearings;k++){
   int x=Shelter(band,k),y=Floor(band*3+1);
   int seed=site.seed%719+band*71+k*139;
   bool hole=DenAt(band,x);
   int style=(k+site.seed%3+band)%3;
   Disc(x,y-1,34,4,0x15261e,.45);
   double burn=Char(band,x);
   if(hole)PlantSprite(Plant.Den,x,y,67,32,seed,0,burn);
   else if(style==0&&!WetField)HabitatSprite(13,seed,x,y,.82,0,1,burn);
   else if(style==0)PlantSprite(Plant.Log,x,y,57,26,seed,0,burn,1,seed%2==0);
   else if(style==1)PlantSprite(Plant.Rock,x+8,y,35,22,seed,0,burn*.5);
   else PlantSprite(Plant.Cycad,x-12,y,36,32,seed,Breeze(seed),burn,1-burn);
   for(int side=-1;side<=1;side+=2){
    int ht=10+(int)(Rand(seed+side)*12);
    PlantSprite(Plant.Fern,x+side*(hole?29:23),y+1,ht+7,ht,seed+side,Breeze(seed+side),burn,1-burn,side>0);
   }
  }
 }
 void BrowseBranch(int x,int root,int head,int side,int key,bool fans,double loss,double wind,double pull,double opacity=1){
  int width=51,height=21;
  int[] healthy=Tile(fans?Plant.Fans:Plant.Needles,width,height);
  int[] wood=Tile(fans?Plant.ForkedTwig:Plant.Twig,width,height);
  for(int u=0;u<width;u++){
   double q=u/(double)width;
   int bend=(int)Math.Round((head-root)*Smooth(Clamp(q/.84))+(pull*3.2+wind)*q*q);
   for(int v=0;v<height;v++){
    int k=v*width+u;
    double bite=q+.15*windField[(key+v/3*527+u/4*47)&65535];
    int c=loss>0&&bite>1.15-loss*.72?wood[k]:healthy[k];
    if(c!=0)Tint(x+side*u,root+v-9+bend,c,opacity);
   }
  }
  if(pull>.05){
   for(int j=0;j<4;j++){
    double phase=(time*.81+Rand(key+17*j))%1;
    int px=x+side*(41+j*2)+(int)(Math.Sin(phase*7+j)*5);
    int py=head+4+(int)(phase*phase*29);
    double a=(1-phase)*pull;
    Tint(px,py,0xffea7c,a);Tint(px+1,py+1,0x91ae38,a);
   }
  }
 }
 void Grove(int band,int k,int floor,bool tall){
  int x=TreeX(band,k),key=k*127+band*41+site.seed%197;
  int type=tundra!=null?2:(k+band+site.seed%3)%3;
  if(tall&&bands==1&&k%4==3)type=(type+1)%3;
  int ht=Math.Min((int)(bh*.79),(tall?104:57)+(int)(Rand(key+13)*(tall?16:33)));
  int width=(int)(ht*(type==2?.74:type==1?.87:.97));
  bool flip=key%2==0;
  double burn=Char(band,x),wind=Breeze(key);
  Blaze front;
  if(NearestFire(band,x,out front)<0)burn*=Clamp(front.age/7);
  
  Disc(x,floor-1,width/3,4,0x182335,.54);
  if(burn>0){
   double ash=Clamp(burn*1.8);
   int trunkWidth=(int)(width*(type==2?.98:.94));
   int trunkHeight=(int)(ht*(type==2?.89:.76));
   PlantSprite(type==2?Plant.Snag:Plant.Broken,x,floor,trunkWidth,trunkHeight,band,wind*.04,0,ash,flip);
   // Fallen splinters at the roots, dark in the cracks and silver on top.
   for(int j=0;j<18;j++){
    int seed=key*67+j*103;
    int u=x+(int)((Rand(seed)-.5)*trunkWidth);
    int v=floor-(int)(Rand(seed+1)*4);
    int length=2+(int)(Rand(seed+4)*trunkWidth*.14);
    for(int n=0;n<length;n++){
     int py=v-(n*(j%3))/5;
     Tint(u+n,py,0x201c24,ash*.93);
     Tint(u+n,py-1,j%4==0?0xb29a84:0x51454a,ash*.85);
    }
   }
  }
  PlantSprite((Plant)type,x,floor,width,ht,key,wind*1.6,burn,Clamp((1-burn)*2),flip);
  if(tall&&burn<.9){
   for(int side=-1;side<=1;side+=2){
    int root=floor-(int)(ht*(side<0?.73:.64)),head=root;
    double pull=0,eaten=Clamp((regrow[Crown(band*3,x+side*4)]-time)/16);
    // Keep both tiers attached even between visits.
    int lower=floor-(int)(ht*(side<0?.39:.35)),lowTip=lower;
    double lowPull=0,lowLoss=0;
    foreach(var a in animals){
     if(!High(a)||a.lane/3!=band||a.dir!=-side||Math.Abs(a.goal-x)>2||
        (a.mode!="eat"&&a.mode!="forage"))continue;
     double dist=Math.Abs(Math.Abs(a.x-x)-Reach(a));
     double near=Smooth(Clamp(1-dist/36));
     int mouth=Floor(a.lane)-BrowseHeight(a);
     if(a.mode=="eat")near*=Smooth(Clamp((a.until-time)/.85));
     // Reach the foliage by flexing the tip, never slide the branch up the trunk.
     if(Math.Abs(lower-mouth)<Math.Abs(root-mouth)){
      lowTip+=(int)((mouth-lowTip)*near);
      if(a.mode=="eat"){
       lowPull=near*a.graze*Smooth(Clamp((Chew(a)-.09)*5))*Smooth(Clamp((.78-Chew(a))*3));
       lowLoss=Clamp(1-(a.until-time)/5.4);
      }
      continue;
     }
     head+=(int)((mouth-head)*near);
     if(a.mode=="eat"){
      pull=near*a.graze*Smooth(Clamp((Chew(a)-.09)*5))*Smooth(Clamp((.78-Chew(a))*3));
      eaten=Math.Max(eaten,Clamp(1-(a.until-time)/5.4));
     }
    }
    BrowseBranch(x,root,head,side,key+side,type==1,Math.Max(eaten,burn),wind,pull);
    if(pool.Any(z=>TreeBrowser(z)&&z.kind!=10)||lowTip!=lower)
     BrowseBranch(x,lower,lowTip,side,key+side+99,type==1,Math.Max(burn,Math.Max(.25*eaten,lowLoss)),wind,lowPull,.82);
   }
  }
  if(bands==1){
   int sx=x+(x<w*.5?1:-1)*(53+key%21);
   double soot=Char(band,sx);
   int sh=23+(int)(32*Rand(key+778));
   if(soot>0)PlantSprite(Plant.Broken,sx,floor,sh,sh*3/4,band,0,0,soot);
   PlantSprite(key%2==0?Plant.TreeFern:Plant.Cycad,sx,floor,sh+5,sh,key,wind,soot,1-soot,flip);
  }
  for(int side=-1;side<=1;side+=2){
   int pt=12+(int)(Rand(key+side)*11);
   PlantSprite(Plant.Fern,x+side*width/5,floor+1,pt+6,pt,key+side,wind,burn,1-burn,side<0);
  }
 }
}
