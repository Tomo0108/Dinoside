using System;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Linq;

partial class World {
 // The baked RGB strips use delta-coded scanlines. Each column also carries
 // its original painting coordinate so masks and waterfall FX follow the land.
 class StripArt {
  public const int W=8192,H=148;
  public readonly short[] column=new short[W];
  public readonly int[] color=new int[W*H];
  public StripArt(int id){
   using(var stream=typeof(World).Assembly.GetManifestResourceStream("wide-"+id+".bin"))
   using(var zip=new GZipStream(stream,CompressionMode.Decompress))
   using(var reader=new BinaryReader(zip)){
    Buffer.BlockCopy(reader.ReadBytes(W*2),0,column,0,W*2);
    byte[] scan=new byte[W*3];
    for(int y=0;y<H;y++){
     int used=0;
     while(used<scan.Length){
      int n=zip.Read(scan,used,scan.Length-used);
      if(n==0)throw new InvalidDataException("Panorama "+id);
      used+=n;
     }
     int r=0,g=0,b=0;
     for(int x=0;x<W;x++){
      b=(b+scan[x*3])&255;g=(g+scan[x*3+1])&255;r=(r+scan[x*3+2])&255;
      color[y*W+x]=(r<<16)|(g<<8)|b;
     }
    }
   }
  }
 }
 static StripArt[] strips=new StripArt[12];
 double[] artU;
 bool[] wing;
 int fordOffset;
 bool[] fallsColumns;
 // The panorama blends and repeats panels. A source coordinate can also
 // point to a dry cliff, so check the painted water in the final strip.
 static bool WaterfallColumn(StripArt art,int column){
  int hits=0;
  for(int y=60;y<96;y++){
   int c=art.color[y*StripArt.W+column],r=c>>16,g=c>>8&255,b=c&255;
   if(r>=125&&g>155&&b>160&&b>=g-10&&b-r<75)hits++;
  }
  return hits>=15;
 }
 void Panorama(int id,int[] dst){
  var art=strips[id]??(strips[id]=new StripArt(id));
  int[] xs=new int[w];
  fallsColumns=id==0?new bool[w]:null;
  artU=new double[w];wing=new bool[w];
  double scale=148.0/h;
  // Keep the single painted sunrise / moon in frame even in narrow windows.
  double luminary=id==6?-.296*673:id==8?.313*673:0;
  double offset=Math.Sign(luminary)*Math.Max(0,Math.Abs(luminary)+35-w*scale*.5);
  fordOffset=(int)Math.Round((luminary-offset)/scale);
  for(int x=0;x<w;x++){
   int u=(int)Math.Floor(4096+offset+(x-w/2)*scale+.5);
   // Beyond the 8192 px master, continue only the outermost landscape.
   if(u<0||u>=8192){
    int t=(u<0?-u-1:u-8192)%4096;
    t=t<2048?t:4095-t;
    u=u<0?t:8191-t;
   }
   xs[x]=u;
   wing[x]=art.column[u]<0;
   artU[x]=(Math.Abs((int)art.column[u])-1)/10000.0;
   if(id==0&&wing[x]&&artU[x]>.90&&artU[x]<.943)fallsColumns[x]=WaterfallColumn(art,u);
  }
  for(int y=0;y<h;y++){
   int row=(int)((y+.5)*scale)*8192;
   if(h==148&&xs[w-1]-xs[0]==w-1)Array.Copy(art.color,row+xs[0],dst,y*w,w);
   else for(int x=0;x<w;x++)dst[y*w+x]=art.color[row+xs[x]];
  }
 }
 void HorizontalLand(){
  if(episode==4){riverLine=(int)(h*.666);ripples=new int[h];}
  int id=episode==0?scene:episode==1?3:episode==2?5:episode==3?4:6+fordLight;
  Panorama(id,bg);
  PreparePolar();
 }
 bool Falls(int x){
  return bands==1&&episode==0&&scene==0&&tundra==null&&fallsColumns!=null&&fallsColumns[x];
 }
 bool FallingWater(int x,int y){
  if(y<0||y>=h)return false;
  if(bands>1){
   if(jungle||episode==1||episode==4||x<w*.31||x>w*.82||y<h*.17)return false;
   if(tundra!=null&&y<polarH||episode==3&&y<Floor(0)+10)return false;
   int sample=bg[y*w+x],red=sample>>16,green=sample>>8&255,blue=sample&255;
   return blue>155&&green>140&&blue>red+16&&green>red+12&&blue>=green-12;
  }
  if(!Falls(x)||y*148<54*h||y*148>=103*h)return false;
  int c=bg[y*w+x],r=c>>16,g=c>>8&255,b=c&255;
  return r>115&&g>140&&b>152&&b>=g-10;
 }
 // Horizon points on the three new landscape rows, in source pixels.
 static readonly int[][] ridges={
  new[]{0,102,68,98,107,87,152,102,220,82,254,96,310,61,365,57,398,25,449,31,457,73,499,88,565,86,616,98,662,83,751,93,850,104,933,100,1033,68,1088,89,1165,48,1240,72,1303,65,1403,106,1486,90,1578,54,1669,64,1782,92,1904,51,1950,58,2041,45,2110,50,2172,16},
  new[]{0,68,95,69,111,41,160,34,201,20,254,13,312,16,366,31,381,53,455,55,488,79,532,72,569,64,618,67,644,81,686,69,758,73,779,84,854,88,874,109,1094,105,1136,84,1199,79,1223,95,1245,76,1270,70,1290,94,1384,112,1433,76,1445,62,1466,105,1495,61,1518,53,1526,30,1541,29,1559,99,1603,90,1634,63,1682,66,1710,51,1807,26,1861,25,1900,38,1910,104,1935,81,1965,99,2035,79,2046,25,2088,17,2172,29},
  new[]{0,28,89,14,154,45,224,15,293,16,337,43,398,48,444,11,470,11,529,41,593,35,610,51,681,42,761,63,823,85,909,58,969,80,1085,52,1135,37,1174,45,1247,12,1280,25,1348,61,1400,49,1462,41,1512,62,1570,31,1615,36,1680,42,1766,8,1830,15,1900,34,1970,44,2018,18,2079,25,2172,0}
 };
 void CheckCloudDrift(StreamWriter log){
  double stamp=time;
  SkySetup();Clouds();
  int[] first=(int[])skyPixels.Clone();
  time+=4;Clouds();
  int changed=0;
  for(int i=0;i<first.Length;i++)if(first[i]!=skyPixels[i])changed++;
  Require(changed>w);
  log.WriteLine("PASS calm sky motion "+episode+" "+changed);
  time=stamp;lastSky=-1;
 }
 public static void CheckWide(){
  using(var log=new StreamWriter("wide.txt")){
   var s=new World(960,148,81);s.Instant();
   for(int id=0;id<12;id++){
    int[] slice=new int[960*148];
    s.Panorama(id,slice);
    var full=strips[id].color;
    if(id==2){
     using(var panel=new Bitmap(512,132)){
      for(int y=0;y<panel.Height;y++)for(int x=0;x<panel.Width;x++)
       panel.SetPixel(x,y,Color.FromArgb(full[y*StripArt.W+StripArt.W/2-608+x]|unchecked((int)0xff000000)));
      panel.Save("forest-canopy.png");
     }
    }
    for(int y=0;y<148;y++)for(int x=0;x<960;x++)Require(full[y*8192+4096-480+x]==slice[y*960+x]);
    log.WriteLine("PASS 8192 master "+id+" centre exact");
   }
   foreach(int width in new[]{960,2631,3453,5262,8192}){
    s.Resize(width,148);s.Frame().Save("wide-"+width+".png");
   }
   s.CheckCloudDrift(log);
   // Compare terrain exposure under the same clear sky at all three hours.
   double originalTime=s.time;
   s.time=57-CloudRandom(s.site.seed)*19;
   s.Resize(960,148);s.day=.692;s.Frame().Save("sunset.png");
   log.WriteLine("Sunset exposure "+s.reflectionPower+" rim "+s.rimLight);
   Require(s.reflectionPower>0&&s.reflectionPower<1&&s.rimLight>0&&s.rimLight<=Math.Sqrt(s.reflectionPower));
   double partialSun=s.reflectionPower;
   s.day=.49;s.Frame();Require(s.reflectionPower>partialSun);
   s.day=.739;s.Frame();Require(s.reflectionPower<partialSun&&s.rimLight<.1);
   s.day=.692;s.Frame();
   log.WriteLine("PASS reflection follows visible disc from noon to sunset");
   var animal=s.animals.First(a=>a.age>0&&a.x>80&&a.x<880);
   var blank=new int[s.w*s.h];
   s.p=blank;s.Draw(animal,s.Floor(animal.lane));
   s.rimLight=0;s.p=new int[blank.Length];s.Draw(animal,s.Floor(animal.lane));
   int lit=0;
   for(int k=0;k<blank.Length;k++)if(s.p[k]!=blank[k]){
    Require(s.p[k]!=0&&blank[k]!=0);lit++;
   }
   Require(lit>0);log.WriteLine("PASS sunset on silhouette "+lit);
   s.time=originalTime;s.day=.97;s.Frame();Require(s.rimLight==0);
   s.Resize(2631,148);s.day=.98;s.Frame().Save("wide-night.png");
   foreach(string name in new[]{"Coelophysis bauri","Tarbosaurus bataar"}){
    var f=db.First(v=>v.name==name);s.Scene(f,(f.old+f.young)*.5);s.Frame().Save("wide-scene"+s.scene+".png");
   }
   for(int i=1;i<=6;i++){
    s.Begin(Math.Min(4,i));s.elapsed=i==3?18:6;
    s.Frame().Save("wide-stage"+i+".png");
    if(i>1)s.CheckCloudDrift(log);
    if(i>=4){
     s.Resize(210,650);s.Frame().Save("shore-side"+i+".png");s.CheckCloudDrift(log);
     s.Resize(2631,148);
    }
   }
   s.NorthernLights();s.Frame().Save("wide-polar.png");s.day=.96;s.Frame().Save("wide-aurora.png");
   // A level cutoff in the sky must never cross the whole image.
   foreach(int width in new[]{2631,960,210}){
    s.Resize(width,width==210?650:148);s.day=.96;s.Frame();
    int maxJump=0;
    for(int y=1;y<s.polarH*.705;y++){
     int jump=0;
     for(int x=0;x<width;x++){
      int i=y*width+x;
      if(Math.Abs(s.skyMask[i]-s.skyMask[i-width])>20)jump++;
     }
     maxJump=Math.Max(maxJump,jump);
    }
    log.WriteLine("Polar mask "+width+" max abrupt changes per row "+maxJump);
    Require(maxJump<width*.48);
   }
   s.bitmap.Dispose();log.WriteLine("PASS panorama renders");
   WindDemo(log,1920);
  }
 }
}
