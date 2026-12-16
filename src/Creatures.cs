using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;
using System.IO;

partial class World {
 static readonly int[] coats={0x874128,0x264e61,0x8e8135,0xba7531,0x456749,0x60394f,0xc59760};
 static int[] atlasIndex={0,1,2,3,7,4,16,5,6,9,8,10,11,14,12,17,13,18,19,20,21,15,22,23,24};
 // Belly cut, mask edges at belly and ground, hip, shoulder (0 for
 // bipeds), width of upper leg, half-cycle travel and local skin colour.
 struct Anatomy {
  public int cut,left,right,low,high,hip,arm,girth,step,color;
  public Anatomy(int y,int l,int r,int l2,int r2,int x,int f,int g,int d,int c){
   cut=y;left=l;right=r;low=l2;high=r2;hip=x;arm=f;girth=g;step=d;color=c;
  }
 }
 static readonly Anatomy[] rigs={
  new Anatomy(79,29,79,27,80,46,68,12,10,0x8c8537),
  new Anatomy(74,28,82,25,85,43,68,13,9,0xb07931),
  new Anatomy(73,18,72,15,76,29,54,13,9,0xb35936),
  new Anatomy(73,24,77,22,79,44,63,12,10,0x847b42),
  new Anatomy(72,29,81,26,83,49,68,11,11,0x217c70),
  new Anatomy(61,32,65,27,66,55,0,13,14,0xb47a2b),
  new Anatomy(55,37,66,34,73,56,0,9,16,0x818b41),
  new Anatomy(61,33,65,30,72,51,0,13,14,0xa14632),
  new Anatomy(80,24,78,21,82,39,65,12,10,0x507e77),
  new Anatomy(72,32,70,29,73,46,61,7,9,0x576781),
  new Anatomy(74,26,80,23,83,44,65,11,10,0xb17734),
  new Anatomy(65,39,69,35,73,57,0,11,15,0x996239),
  new Anatomy(58,25,65,22,69,48,0,15,15,0x9c5130),
  new Anatomy(56,25,63,20,66,46,0,13,15,0x8b7239),
  new Anatomy(63,25,60,22,62,46,0,12,14,0x367578),
  new Anatomy(60,32,65,31,66,52,0,9,16,0x506ca0),
  new Anatomy(65,27,82,24,85,46,68,11,11,0x6e852c),
  new Anatomy(57,29,66,25,70,51,0,13,16,0xa53f32),
  new Anatomy(76,43,69,40,73,53,0,10,13,0x633d40),
  new Anatomy(60,31,70,27,78,58,0,8,20,0xb37c43),
  new Anatomy(72,50,82,47,85,68,0,8,14,0x3f6257),
  new Anatomy(82,54,77,53,84,67,0,6,12,0xa65e3d),
  new Anatomy(55,39,67,33,71,58,0,8,17,0xad7544),
  new Anatomy(60,28,63,25,69,46,0,13,16,0x5b6278),
  new Anatomy(54,37,64,31,68,56,0,9,17,0x945c35)
 };
 static double Travel(int id,double width){return Math.Max(2.5,width*rigs[id].step*.01);}
 // Adult load, stride scale, foot clearance and forefoot delay (cycles).
 struct StrideProfile {
  public double load,reach,lift,lead,stance;
  public StrideProfile(double mass,double stride,double height,double delay){
   load=mass;reach=stride;lift=height;lead=delay;stance=0;
  }
 }
 static readonly StrideProfile[] gaits={
  new StrideProfile(.77,1.03,.19,.27),new StrideProfile(.84,.94,.16,.30),new StrideProfile(.88,1.08,.17,.21),
  new StrideProfile(.33,.93,.26,.24),new StrideProfile(.60,1.04,.24,.19),new StrideProfile(.56,1.04,.25,0),
  new StrideProfile(.12,.91,.33,0),new StrideProfile(.41,.97,.27,0),
  new StrideProfile(1,1.11,.14,.18),new StrideProfile(.91,1.06,.16,.22),new StrideProfile(.94,1,.15,.26),
  new StrideProfile(.52,1.05,.26,0),new StrideProfile(.81,1.10,.21,0),new StrideProfile(.69,1.06,.25,0),
  new StrideProfile(.79,1.02,.19,0),new StrideProfile(.16,.94,.35,0),new StrideProfile(.68,1.06,.21,.20),
  new StrideProfile(.55,1.07,.29,0),new StrideProfile(.66,.96,.22,0),new StrideProfile(.21,1.09,.32,0),
  new StrideProfile(.23,.90,.30,0),new StrideProfile(.05,.87,.36,0),new StrideProfile(.11,.93,.34,0),
  new StrideProfile(.45,1,.27,0),new StrideProfile(.20,.97,.31,0)
 };
 static StrideProfile StrideFor(Animal a){
  var f=a.f;
  var g=gaits[atlasIndex[f.kind]];
  if(f.name.StartsWith("Tyrannosaurus ",StringComparison.Ordinal))g=new StrideProfile(.96,1.16,.19,0);
  else if(f.name.StartsWith("Giganotosaurus ",StringComparison.Ordinal))g=new StrideProfile(.90,1.13,.22,0);
  else if(f.name.StartsWith("Argentinosaurus ",StringComparison.Ordinal))g=new StrideProfile(1,1.13,.13,.20);
  // Stable variations within a body plan. Never derive weight from screen zoom.
  double run=Smooth(Clamp((a.legSpeed-.42)/.58));
  g.load*=.45+.55*a.size;
  g.reach+=(f.seed%97-48)*.001;
  g.lift+=((f.seed>>8)%53-26)*.0008+.055*(1-a.size)+.09*run;
  bool four=BodyPlan(f).arm>0;
  if(four)g.lead+=((f.seed>>16)%41-20)*.001;
  g.stance=(four?.59:.52)+.14*g.load+((f.seed>>5)%31-15)*.0007;
  g.stance+=((four?.58:.51)-g.stance)*run;
  return g;
 }
 static int TrunkOffset(double x,int dir,double travel,double pace,double mass,bool four,double beat){
  double transfer=-travel*pace*mass*(four?.043:.071)*Math.Sin(beat);
  return (int)Math.Round(x+dir*transfer)-(int)Math.Round(x);
 }
 double StepLength(Animal a){
  // Short steps at a stroll, full extension when running. Use the same
  // distance for phase integration and for the planted toe.
  double reach=Archaeopteryx(a.f)?Math.Max(2.5,Span(a)*birdRig.step*.01):Travel(atlasIndex[a.f.kind],Span(a));
  return reach*StrideFor(a).reach*(.58+.42*Smooth(Clamp(a.legSpeed/.84)));
 }
 void AdvanceStride(Animal a,double distance){
  a.stride+=distance*Math.PI/StepLength(a);
  if(a.stride<0)a.stride+=2*Math.PI;
 }
 struct Footfall {
  public double dx,lift;
  public Footfall(double phase,double stance){
   double cycle=phase-Math.Floor(phase);
   double t=Math.Max(0,(cycle-stance)/(1-stance));
   // Constant world-space contact. Continuous velocity at both ends.
   dx=stance-2*cycle+2*t*t*(3-2*t);
   // Fold early after toe-off, then lower the foot gradually before planting.
   double arc=t+.13*t*(1-t)*4;
   lift=16*arc*arc*(1-arc)*(1-arc);
  }
 }
 // A stable species palette shared by the journal, limbs and live sprites.
 struct Plumage {
  public int seed;
  readonly sbyte[] marks;
  public int[] ramp;
  public Plumage(int n){
   seed=n;marks=CoatMarks(n);
   ramp=new int[256];
   int baseHue=Mix(coats[n%7],coats[(n>>12)%7],(n%131)/204.0);
   int deep=Mix(0x151624,baseHue,.23);
   int pale=Mix(0xffedd0,baseHue,.11);
   for(int i=0;i<256;i++)
    ramp[i]=i<105?Mix(deep,baseHue,i/105.0):Mix(baseHue,pale,(i-105)/150.0);
  }
  public int Color(int c,int tx,int ty){
   int l=((c>>16)*3+(c>>8&255)*6+(c&255))/10;
   int dye=ramp[l];
   c=Mix(c,dye,.31+(seed%23)*.018);
   if(l<42||l>220||(uint)tx>=83||(uint)ty>=76)return c;
   int mark=marks[ty*83+tx];
   if(mark==0)return c;
   return Mix(c,mark>0?0xffdf9e:0x21172a,Math.Abs(mark)*.007);
  }
 }
 static Dictionary<int,Plumage> plumages=new Dictionary<int,Plumage>();
 static Plumage Colors(int seed){
  Plumage result;
  if(!plumages.TryGetValue(seed,out result))plumages[seed]=result=new Plumage(seed);
  return result;
 }
 int[] flank=new int[0];
 struct LimbPaint {
  public int[] flank;
  public int elevation;
  public Plumage colors;
  public int origin,dir,baseColor,outline,water;
  public Skin skin;
  public double fade;
 }
 void InkLeg(LimbPaint paint,int i,int y,int c){
  int x=paint.origin+paint.dir*i;
  if(paint.fade>=0)Tint(x,y,0x4f4742,paint.fade);
  else if(episode==4)WaterPixel(x,y,c,paint.water);
  else Dot(x,y,c);
 }
 // Round the corner between two bones without moving the planted foot.
 static double Joint(double y,double x0,double y0,double x1,double y1,double x2,double y2){
  double d=y-y1,blend=Math.Min(y1-y0,y2-y1)*.43;
  double a=(x1-x0)/(y1-y0),b=(x2-x1)/(y2-y1);
  if(d<=-blend)return x1+d*a;
  if(d>=blend)return x1+d*b;
  return x1+d*a+(b-a)*(d+blend)*(d+blend)/(4*blend);
 }
 // Scan convert a continuous silhouette. Separate shading on each plane
 // keeps the near shin readable even when the ankles coincide.
 void Leg(Animal a,Anatomy rig,int width,int height,int cut,int ground,
          bool front,bool far,LimbPaint paint,double travel,double subpixel){
  bool four=rig.arm!=0;
  var gait=StrideFor(a);
  double cycle=a.stride/(2*Math.PI)+(far?.5:0)-(front?gait.lead:0);
  var phase=new Footfall(cycle,gait.stance);
  double active=a.motion*(1-a.altitude)*(1-a.crouch);
  double hip=width*.01*(front?rig.arm:rig.hip);
  double radius=Math.Max(1,width*.005*rig.girth*(front?.84:1));
  double full=height*(1-rig.cut*.01);
  double lift=phase.lift*active;
  double rest=travel*(far?-.35:.35)*(front?-1:1);
  double ankle=hip+subpixel+active*travel*phase.dx+(1-active)*rest;
  ankle-=a.altitude*travel*.52;
  if(!four&&(a.mode=="excavate"||a.mode=="court"&&Scraper(a)&&Performer(a))){
   double q=a.mode=="excavate"?DigStroke(a,far):Rake(a,far);
   double show=a.mode=="excavate"?.82:Display(a);
   double reach=Smooth(Clamp(q/.30)),pull=Smooth(Clamp((q-.30)/.43)),reset=Smooth(Clamp((q-.73)/.27));
   ankle+=width*.113*show*(reach-2*pull+reset);
   lift+=show*(4*reach*(1-reach)+2.5*reset*(1-reset));
  }
  int sole=ground-(int)Math.Round(full*(gait.lift*lift+.27*a.altitude));
  int side=front?1:0;
  var rows=paint.skin.limb[side];
  double footWidth=radius*2*paint.skin.toes[side];
  int pad=Math.Max(2,(int)Math.Round(Math.Min(full*.31,Math.Max(radius*.56,height*.063))));
  int top=cut-(int)Math.Round(radius*.96);
  if(sole<=top)return;
  double bottom=Math.Max(top+1,sole-pad);
  double span=bottom-top;
  // Keep the foot target fixed while the shoulder advances over it.
  double drive=Math.Cos(cycle*2*Math.PI);
  hip+=active*drive*radius*(four?.18:.13)*(1-.42*gait.load);
  double back=four?(front?1:-1)*span*(.035+.075*lift):-span*(.105+.095*lift);
  double hockX=ankle+back;
  double hockY=bottom-span*(four?.19:.31);
  double dx=hockX-hip,dy=hockY-top;
  double dist=Math.Sqrt(dx*dx+dy*dy);
  double length=Math.Max(dist,(full+radius*.96-pad)*(four?.816:.743));
  // Two equal links meeting at the knee, with the opposite bend at the elbow.
  double bend=Math.Min(span*(four?.115:.23),Math.Sqrt(Math.Max(0,length*length-dist*dist))*.5);
  if(front)bend=-bend;
  double kneeX=hip+dx*.5+bend*dy/dist;
  double kneeY=top+Math.Max(.24*span,Math.Min(.57*span,dy*.5-bend*dx/dist));
  double ankleR=Math.Max(.8,radius*(four?.61:.34));
  double kneeR=Math.Max(1,radius*(four?.78:.69));
  double hockR=Math.Max(.88,radius*(four?.63:.41));
  double prev=hip;
  int cap=Math.Max(1,(int)(radius*.88));
  double hipStart=Math.Min(.30,(cut-top)*2.5/height);
  double kneeMark=four?.28:.19;
  int nailColor=Mix(0xe5c99a,paint.baseColor,.23);
  for(int y=top-(far?0:cap);y<sole;y++){
   double py=y+.5,mid,r;
   bool toe=y>=sole-pad;
   double v=py<kneeY?-hipStart+(hipStart+kneeMark)*(py-top)/(kneeY-top):
    py<hockY?kneeMark+(.71-kneeMark)*(py-kneeY)/(hockY-kneeY):.71+.29*(py-hockY)/(bottom-hockY);
   // Keep the texture at the root registered to the original plate.
   double root=Smooth(Clamp((py-cut)/Math.Max(1,full*.45)));
   if(!toe)v+=(1-root)*((py-cut)/Math.Max(1,height*(py<cut?.40:.92-rig.cut*.01))-v);
   double f=Clamp((py-sole+pad)/pad);
   int row=toe?104+(int)(f*24):Math.Max(0,Math.Min(103,(int)(32+72*v)));
   var strip=rows[row];
   if(toe){
    double spread=Math.Max(1.35,footWidth-2*ankleR);
    double arc=Smooth(Clamp(f*(four?1.65:1.31)+.09));
    // The front edge of the foot follows the toes in this species' drawing.
    // Keep the heel fixed throughout the support phase.
    double edge=Clamp((strip.breadth*radius*2-2*ankleR)/spread);
    double ext=spread*(arc*.68+edge*.32);
    double heel=ankleR+radius*(four?.17:.11)*Math.Sin(f*Math.PI);
    mid=ankle+(ext-heel+ankleR)*.5;
    r=(ankleR+heel+ext)*.5;
   }else if(y<top){
    double z=(top-py)/cap;
    mid=hip;r=radius*Math.Sqrt(1-z*z);
   }else if(py<kneeY){
    double q=(py-top)/(kneeY-top);
    mid=Joint(py,hip,top,kneeX,kneeY,hockX,hockY);
    r=radius+(kneeR-radius)*q*q;
   }else if(py<hockY){
    double q=(py-kneeY)/(hockY-kneeY);
    double calf=radius*(four?.07:.13)*Math.Sin(q*Math.PI);
    mid=q<.5?Joint(py,hip,top,kneeX,kneeY,hockX,hockY):Joint(py,kneeX,kneeY,hockX,hockY,ankle,bottom);
    mid-=calf*.65;r=kneeR+(hockR-kneeR)*q+calf;
   }else{
    double q=(py-hockY)/(bottom-hockY);
    mid=Joint(py,kneeX,kneeY,hockX,hockY,ankle,bottom);r=hockR+(ankleR-hockR)*q;
   }
   if(!toe&&row>0&&py>top){
    double breadth=(rows[row-1].breadth+strip.breadth*2+rows[row+1].breadth)*.25;
    r+=Math.Min(r*.22,Math.Max(-r*.22,radius*breadth-r))*.85;
   }
   int left=(int)Math.Round(Math.Min(mid-r,prev-.55));
   int right=(int)Math.Round(Math.Max(mid+r,prev+.55));
   prev=mid;
   for(int i=left;i<right;i++){
    double u=(i-left+.5)/(right-left);
    // Sample the same leg from the species plate throughout the stride.
    int k=strip.start+(int)(u*strip.count);
    int dye=paint.skin.data[k];
    if(dye==0)dye=paint.baseColor;
    else dye=Mix(dye,paint.skin.soft[k],width<75?.43:.21);
    if(paint.colors.ramp!=null)dye=paint.colors.Color(dye,k%paint.skin.w*100/paint.skin.w,k/paint.skin.w*100/paint.skin.h);
    double join=Smooth(Clamp((py-top+cap)/(cut-top+cap)));
    int c=Mix(dye,paint.baseColor,.07);
    if(far)c=Mix(c,paint.outline,.38);
    else if(!toe&&u>.56&&u<.76)c=Mix(c,0xffdfac,.075*join);
    if(i==left||i==right-1||y==sole-1)c=Mix(c,paint.outline,(right-left>3?.58:.24)*join);
    if(toe&&right-left>=4){
     int above=sole-1-y;
     if(four){
      // Short rounded nails on the front of the weight-bearing pad.
      int pitch=Math.Max(2,(int)Math.Round(footWidth*.23));
      int x=right-1-i;
      if(x<pitch*3&&above<=Math.Max(1,pad/2)){
       int d=x%pitch;
       if(d==0)c=Mix(c,paint.outline,.52);
       else if(above>0&&above<=Math.Min(pad/2,Math.Min(d,pitch-d)+1))
        c=Mix(c,nailColor,far?.33:d==1?.76:.51);
      }
     }else if(u>.38){
      // Two offset claw tips in side view; the raised toe rotates with them.
      double ridge=f-.48+.36*(u-.5);
      if(Math.Abs(ridge)<.11)c=Mix(c,paint.outline,.57);
      if(u>.8&&above>0||u>.57&&u<.74&&above==1)c=Mix(c,nailColor,far?.27:.63);
     }
    }
    if(!four&&toe&&y==sole-1&&i==right-1)c=Mix(c,0xdec18a,far?.28:.58);
    // Feather inside the moving torso only. Never pick up sky, water or far legs.
    int j=y-paint.elevation;
    if(!far&&!toe&&paint.flank!=null&&(uint)i<width&&(uint)j<height){
     int body=paint.flank[j*width+i];
     if(body!=0){
      double edge=Math.Abs(2*u-1);
      double blend=Smooth(Clamp((py-top+cap*.45)/(cut-top+cap*.45)-edge*edge*.48));
      c=Mix(body,c,blend);
     }
    }
    if(toe&&lift>.2&&i>ankle+ankleR){
     int tilt=Math.Min(ground-sole,(int)Math.Round((i-ankle-ankleR)*lift*.32));
     InkLeg(paint,i,y+tilt,c);continue;
    }
    InkLeg(paint,i,y,c);
   }
  }
 }
 static int[] SoftenSprite(int[] data,int w,int h){
   // Average opaque samples only, so thin limbs keep their crisp silhouette.
   int[] soft=new int[w*h];
   for(int i=0;i<data.Length;i++)if(data[i]!=0){
    int x=i%w,y=i/w,red=0,green=0,blue=0,n=0;
    for(int v=Math.Max(0,y-3);v<=Math.Min(h-1,y+3);v+=2)
     for(int u=Math.Max(0,x-3);u<=Math.Min(w-1,x+3);u+=2){
      int c=data[v*w+u];if(c==0)continue;
      red+=c>>16;green+=c>>8&255;blue+=c&255;n++;
     }
    soft[i]=n>0?((red/n)<<16)|((green/n)<<8)|(blue/n):data[i];
   }

   return soft;
 }
 partial class Skin {
  public readonly bool painted;
  public readonly string plateName;
  public int[] fineLines;
  // Sample a compact footprint on the original plate. Ignore transparent
  // texels so the texture never picks up a black fringe around the face.
  public int Detail(int k,double scale){
   int c=data[k];
   if(scale>=.85)return c;
   int x=k%w;
   if(scale<.22||x==0||x==w-1||k<w||k>=data.Length-w)return Mix(c,soft[k],.57);
   int a=data[k-1],b=data[k+1],d=data[k-w],e=data[k+w];
   if(a==0||b==0||d==0||e==0)return c;
   int avg=Mix(Mix(a,b,.5),Mix(d,e,.5),.5);
   return Mix(c,avg,Clamp((.85-scale)*1.36));
  }
  public Skin(int id,Bitmap image,bool bird,string name){
   painted=true;plateName=name+".png";
   w=image.Width;h=image.Height;data=new int[w*h];
   var bits=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
   try{Marshal.Copy(bits.Scan0,data,0,data.Length);}finally{image.UnlockBits(bits);}
   for(int i=0;i<data.Length;i++)data[i]&=0xffffff;
   Prepare(id,bird);
   // Preserve narrow quills, claws and curved tail tips between field samples.
   if(id==0||id==2||id==9||id==12||id==18||id==23){
    fineLines=new int[w*h];
    for(int y=1;y<h-1;y++)for(int x=0;x<w;x++){
     int i=y*w+x;
     if(data[i]!=0||y>h*.48&&!(id==18&&x>w*.68)&&!(id==9&&x<w*.23))continue;
     int light=0,hits=0;
     for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
      if(x+dx<0||x+dx>=w)continue;
      int k=i+dy*w+dx;
      if(!body[k]||data[k]==0)continue;
      // Only extend thin lines, never the broad outline of a neck or back.
      if(x+dx*3>=0&&x+dx*3<w&&y+dy*3>=0&&y+dy*3<h&&data[i+3*(dy*w+dx)]!=0)continue;
      hits++;light=soft[k];
     }
     if(hits>=2)fineLines[i]=Mix(light,0x1a1520,.52);
    }
   }
  }
  public int w,h,rootLine;
  public int[] data,soft;
  public bool[] body;
  // Landmarks on the visible leg in each source drawing, in percent of width.
  // Thigh at belly, shin at 82%, ankle, heel edge and longest toe.
  // Quadrupeds have a second trace for the foreleg. The last line is Archaeopteryx.
  static readonly int[][] legs={
   new[]{46,45,45,41,52, 68,69,70,66,77},
   new[]{42,40,39,35,45, 67,66,67,64,74},
   new[]{28,27,26,22,32, 54,53,54,49,60},
   new[]{43,40,41,38,49, 63,65,67,64,75},
   new[]{49,45,46,44,54, 67,66,67,64,73},
   new[]{55,52,53,50,65},new[]{56,57,59,59,70},new[]{53,51,54,51,68},
   new[]{39,39,38,33,44, 65,64,65,61,74},
   new[]{46,47,48,45,52, 61,61,61,57,63},
   new[]{44,43,42,38,49, 65,65,65,61,71},
   new[]{57,58,60,60,71},new[]{47,38,38,34,49},new[]{45,38,38,34,48},
   new[]{46,38,38,35,47},new[]{53,45,45,42,56},
   new[]{46,44,45,42,53, 67,65,65,61,71},
   new[]{51,41,40,36,50},new[]{53,51,49,45,59},new[]{58,56,58,57,70},
   new[]{68,67,70,68,81},new[]{67,67,69,67,79},new[]{58,57,59,59,70},
   new[]{46,38,37,34,47},new[]{55,55,56,56,67},new[]{65,66,68,67,76}
  };
  public struct Slice {
   public int start,count;
   public double breadth;
  }
  public Slice[][] limb;
  public double[] toes;
  void TraceLegs(Anatomy rig,int index){
   var guide=legs[index];
   limb=new Slice[guide.Length/5][];
   toes=new double[limb.Length];
   for(int side=0;side<limb.Length;side++){
    int k=side*5;
    var rows=limb[side]=new Slice[128];
    double girth=rig.girth*(side==0?1:.84);
    // The upper part overlaps the hip. Reserve the final 24 rows for the foot.
    double widest=0;
    for(int j=0;j<rows.Length;j++){
     double v=(j-32)/72.0;
     bool foot=j>=104;
     double y=v<0?rig.cut+v*40:foot?92+(j-104)*6.5/23:rig.cut+(92-rig.cut)*v;
     double axis=guide[k]+(guide[k+1]-guide[k])*Clamp((y-rig.cut)/Math.Max(1,82-rig.cut))
       +(guide[k+2]-guide[k+1])*Clamp((y-82)/9);
     double half=girth*.54*(1-(rig.arm==0?.47:.26)*Clamp(v*1.65));
     int l=X(foot?guide[k+3]:axis-half),r=X(foot?guide[k+4]:axis+half);
     int offset=Y(y)*w;
     // Search outwards from the bone. Stop at the gap between near and far legs.
     int center=Math.Max(l,Math.Min(r-1,X(axis)));
     if(data[offset+center]==0){
      for(int d=1;d<=r-l;d++){
       if(center+d<r&&data[offset+center+d]!=0){center+=d;break;}
       if(center-d>=l&&data[offset+center-d]!=0){center-=d;break;}
      }
     }
     if(data[offset+center]==0){
      if(j>0)rows[j]=rows[j-1];
      continue;
     }
     int left=center,right=center;
     while(left>l&&data[offset+left-1]!=0)left--;
     while(right+1<r&&data[offset+right+1]!=0)right++;
     int count=right-left+1;
     rows[j]=new Slice{start=offset+left,count=count,breadth=count*100.0/(w*girth)};
     if(foot)widest=Math.Max(widest,rows[j].breadth);
    }
    for(int j=rows.Length-2;j>=0&&rows[0].count==0;j--)
     if(rows[j].count==0)rows[j]=rows[j+1];
    toes[side]=Math.Max(.7,Math.Min(1.72,widest));
   }
  }
  void SeparateLegs(Anatomy rig){
   body=new bool[data.Length];
   for(int v=0;v<h;v++){
    double y=v*100.0/h;
    double t=Math.Max(0,Math.Min(1,(y-rig.cut)/(90-rig.cut)));
    for(int u=0;u<w;u++){
     int i=v*w+u;
     if(data[i]==0)continue;
     double nx=u*100.0/w;
     body[i]=true;
     if(nx<rig.left+(rig.low-rig.left)*t||nx>=rig.right+(rig.high-rig.right)*t)continue;
     double gap=Math.Abs(nx-rig.hip);
     if(rig.arm>0)gap=Math.Min(gap,Math.Abs(nx-rig.arm));
     double trim=Math.Min(5,Math.Max(0,gap-rig.girth*.36)*.64);
     // Feather into the belly without severing the underside of the tail.
     trim*=Math.Min(1,Math.Min((nx-rig.left)/8,(rig.right-nx)/4));
     if(rig.arm>0&&nx>rig.hip&&nx<rig.arm)trim*=.22;
     if(y>=rig.cut-trim)body[i]=false;
    }
   }
  }

  public int pivotX,pivotY;
  // Paint in the original atlas coordinates before preparing the body mask.
  // Both the field guide and the live animator sample the same silhouette.
  void Profile(int style){
   if(style==0)return;
   if(style<=2){
    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
     double u=x*100.0/w,v=y*100.0/h;
     int i=y*w+x;
     if(v<14&&u<84)data[i]=0;
     double dx=(u-86)/7.2,dy=(v-10)/10;
     double radius=dx*dx+dy*dy;
     if(style==2){
      dx=(u-87+v*.09)/4.5;dy=(v-8)/8;
      radius=Math.Min(Math.Pow(dx,4)+Math.Pow(dy,4),
       Math.Pow((u-81)/7,2)+Math.Pow((v-9+.46*(u-81))/2.4,2));
     }
     if(radius>1||v>15||v>12&&u>=87)continue;
     double shade=.18-.47*radius-.21*dy-.12*dx+.12*Math.Cos(u*2.5+v*.5);
     int ridge=radius>.57?0xe69042:style==1?0xb74b28:0x327d72;
     Detail(x,y,ridge,radius>.79?-.88:shade,1);
    }
   }else{
    for(int j=0;j<13;j++){
     int x=w*(52+j*3)/100,y=0;
     while(y<h&&data[y*w+x]==0)y++;
     if(y==h)continue;
     int len=Math.Min(y-1,(int)(h*(.17+.13*Math.Sin(j*.27))));
     for(int z=0;z<len;z++){
      int u=x+(style==3?-1:1)*z/2;
      int thick=Math.Max(1,(int)(w*.013*(1-z/(double)len)));
      for(int v=-thick;v<=thick;v++)
       data[(y-z)*w+u+v]=Math.Abs(v)==thick?0x302032:v<0?0x8b513b:0xe4ae60;
     }
    }
   }
  }
  public Skin(int id,Bitmap img,bool custom,int style=0){
   int slot=id%9,col=slot%3,row=slot/3;
   int l=custom?0:col*img.Width/3,r=custom?img.Width:(col+1)*img.Width/3;
   int[] rows=id<9?new[]{0,328,665,1024}:id<18?new[]{0,335,680,1024}:new[]{0,344,648,1024};
   int t=custom?0:rows[row]*img.Height/1024,b=custom?img.Height:rows[row+1]*img.Height/1024;
   int width=r-l,height=b-t;
   var cells=new int[width*height];
   var bits=img.LockBits(new Rectangle(l,t,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
   try{
    for(int j=0;j<height;j++)Marshal.Copy(IntPtr.Add(bits.Scan0,j*bits.Stride),cells,j*width,width);
   }finally{img.UnlockBits(bits);}
   for(int i=0;i<cells.Length;i++){
    int c=cells[i],alpha=(int)((uint)c>>24);
    // First sheet has a pale translucent matte, including the cell gutters.
    bool solid=id<9&&!custom ? alpha>=239 || (alpha>=224 && ((c&255)<161||(c>>8&255)<149||(c>>16&255)<151)) : alpha>128;
    cells[i]=solid?Math.Max(1,c&0xffffff):0;
   }
   var best=MainIsland(cells,width);
   l=best.Min(k=>k%width);t=best.Min(k=>k/width);
   w=best.Max(k=>k%width)-l+1;h=best.Max(k=>k/width)-t+1;
   data=new int[w*h];
   foreach(int pos in best)data[(pos/width-t)*w+pos%width-l]=cells[pos];
   ApplyStyle(style);
   Prepare(id,custom);
  }
  static List<int> MainIsland(int[] cells,int width){
   List<int> best=new List<int>();
   bool[] seen=new bool[cells.Length];
   for(int a=0;a<cells.Length;a++)if(!seen[a]&&cells[a]!=0){
    var part=new List<int>{a};seen[a]=true;
    for(int n=0;n<part.Count;n++){
     int pos=part[n];
     for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
      int k=pos+dx+dy*width;
      if(k>=0&&k<cells.Length&&!seen[k]&&cells[k]!=0&&Math.Abs(k%width-pos%width)<2){part.Add(k);seen[k]=true;}
     }
    }
    if(part.Count>best.Count)best=part;
   }
   if(best.Count==0)throw new InvalidDataException("Empty dinosaur sprite");
   return best;
  }
  void ApplyStyle(int style){
   if(style==5||style==6){
    // Short dorsal ridge in Suchomimus and a rounded back in Baryonyx.
    for(int x=0;x<w;x++){
     double u=x/(double)w;
     double roof=.39-(style==5?.17:.09)*Math.Exp(-Math.Pow((u-.48)/.18,2));
     if(style==5)roof+=.013*Math.Cos(x*.34);
     for(int y=0;y<h;y++){
      int k=y*w+x,c=data[k];if(c==0)continue;
      if(u>.21&&u<.695&&y<h*roof){data[k]=0;continue;}
      if(u>.21&&u<.695&&y<h*roof+5)c=0x24232a;
      int value=((c>>16)*3+(c>>8&255)*6+(c&255))/10;
      int pigment=Mix(0x172431,style==5?0xb5cc81:0xe0ad75,Clamp(value/172.0));
      data[k]=Mix(c,pigment,.62);
     }
    }
   }else Profile(style);
  }
  public Skin(int id,Skin basis,int form){
   w=basis.w;h=basis.h;
   data=(int[])basis.data.Clone();
   FieldProfile(id,form);
   // Removing a crest or horn can leave tiny pieces of the old outline.
   var part=MainIsland(data,w);
   if(part.Count!=data.Count(c=>c!=0)){
    var clean=new int[data.Length];
    foreach(int k in part)clean[k]=data[k];
    data=clean;
   }
   Prepare(id,false);
  }
  void Prepare(int id,bool custom){
   soft=SoftenSprite(data,w,h);
   var plan=custom&&id==21?birdRig:rigs[id];
   rootLine=h*plan.cut/100;SeparateLegs(plan);TraceLegs(plan,custom&&id==21?25:id);
   pivotX=(int)(w*(id==8?.66:id==9?.62:id==10?.66:id==0?.75:id==2?.55:id==18?.71:.70));
   pivotY=(int)(h*(id==8?.54:id==9?.45:id==10?.53:id==0?.63:id==2?.51:.42));
  }
 }
#if PAINT
 static Dictionary<string,Skin> skins=new Dictionary<string,Skin>();
 Skin GetSkin(Fossil f){return TemplateSkin(f);}
 Skin TemplateSkin(Fossil f){
  int id=atlasIndex[f.kind];
  if(f.cachedSkin!=null)return (Skin)f.cachedSkin;
  string name=f.name.Replace(' ','_');
  if(skins.ContainsKey(name)){f.cachedSkin=skins[name];return skins[name];}
  if(Archaeopteryx(f)){
   const string original="arch-rich";
   if(!skins.ContainsKey(original)){
    using(var art=Original(original,new Rectangle(0,0,887,449),405))
     skins[original]=new Skin(id,art,true);
   }
   f.cachedSkin=skins[original];return skins[name]=skins[original];
  }
  int style=id==4?(name.StartsWith("Corythosaurus_")||name.StartsWith("Hypacrosaurus_")?1:
    name.StartsWith("Lambeosaurus_")?2:0):id==9?(name.StartsWith("Amargasaurus_")?3:name.StartsWith("Bajadasaurus_")?4:0):0;
  if(id==14)style=name.StartsWith("Suchomimus_")?5:name.StartsWith("Baryonyx_")?6:0;
  int form=Form(id,name);
  string basis=id+"-"+style,key=basis+(form==0?"":"."+form);
  if(!skins.ContainsKey(basis))skins[basis]=new Skin(id,ImageAsset("fauna"+(1+id/9)),false,style);
  if(!skins.ContainsKey(key))skins[key]=new Skin(id,skins[basis],form);
  f.cachedSkin=skins[key];return skins[name]=skins[key];
 }
#else
 // Read the named plates lazily. Keep only a bounded working set of decoded
 // sprites even when the user visits every species in the notebook.
 static readonly Lazy<System.IO.Compression.ZipArchive> plates=new Lazy<System.IO.Compression.ZipArchive>(
  ()=>new System.IO.Compression.ZipArchive(typeof(World).Assembly.GetManifestResourceStream("species.zip")));
 static readonly Dictionary<string,Skin> recent=new Dictionary<string,Skin>();
 static readonly Queue<string> loaded=new Queue<string>();
 Skin GetSkin(Fossil f){
  Skin s;
  if(recent.TryGetValue(f.name,out s))return s;
  int id=atlasIndex[f.kind];
  string name=f.name.Replace(' ','_');
  string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"art",name+".png");
  if(name.All(ch=>char.IsLetterOrDigit(ch)||ch=='_')&&File.Exists(file)){
   try{using(var picture=new Bitmap(file))s=new Skin(id,picture,true);}
   catch(ArgumentException){}catch(InvalidDataException){}
  }
  if(s==null){
   var entry=plates.Value.GetEntry(name+".png");
   if(entry==null)throw new InvalidDataException("Missing portrait: "+name);
   using(var input=entry.Open())using(var bytes=new MemoryStream()){
    input.CopyTo(bytes);bytes.Position=0;
    using(var image=new Bitmap(bytes))s=new Skin(id,image,Archaeopteryx(f),name);
   }
  }
  if(loaded.Count>=80)recent.Remove(loaded.Dequeue());
  loaded.Enqueue(f.name);recent.Add(f.name,s);
  return s;
 }
#endif
 // Drawn width of a grown animal in field dots, before depth, age and build.
 // Real lengths run from about 0.4 to 37 m, so compress them with one power
 // curve: a longer species is always drawn longer, birds stay readable and
 // the tallest sauropod still fits the strip.
 static double FieldWidth(Fossil f){
  if(f.fieldWidth<=0)f.fieldWidth=41*Math.Pow(BodySize.Of(f).length,.4);
  return f.fieldWidth;
 }
 double Span(Animal a){
  if(specimenWidth>0)return specimenWidth;
  if(episode==2&&mother!=null&&a.parent==mother)return (bands==1?26:19)+Math.Min(11,a.age*.29);
  double individual=a.id==0?1:.94+.12*Rand(a.id*41+a.f.seed);
  // The minimum only concerns hatchlings. Apply depth to it too.
  int lane=a.lane%3;
  double floor=lane==0?12:lane==1?14.2:16.6;
  double natural=FieldWidth(a.f)*a.size*individual*(lane==0?.75:lane==1?.91:1.1)*
   (bands>1?Math.Min(.9,w/246.0):Math.Min(1.12,bh/150.0));
  return Math.Min(Math.Max(floor,natural),w*(lane==0?.72:lane==1?.79:.86));
 }
 // Grazing pitch and body lowering are measured against each sprite's muzzle.
 static readonly double[] browsePitch={
  .61,.67,.42,.68,1.04,1.16,.91,.99,.06,.69,1.28,1.23,.84,.85,.89,.88,1.00,.90,1.34,1.26,1.30,.92,.98,.92,1.12
 };
 static readonly double[] sink={
  .08,.06,.04,.07,.09,.15,.16,.17,0,.05,.08,.16,.17,.17,.14,.15,.09,.14,.15,.16,.16,.11,.15,.15,.17
 };
 // Blend one finished silhouette so overlapping limbs never show through the torso.
 int[] backdrop;
 void Draw(Animal a,int floor){
  double haze=a.lane%3==0?.155:a.lane%3==1?.065:0;
  int air=episode==4?(fordLight==2?0x415979:fordLight==0?0xefbb95:0xaed8e1):
   Mix(Mix(0xadcbdc,0xe4ba94,rimLight),0x798d9e,Overcast());
  double light=a.burningUntil>time?0:rimLight*(bands==1||a.lane<3?1:0);
  if((episode!=4&&haze==0&&light==0)||a.mode=="dead"||a.age<0){DrawBody(a,floor);return;}
  int reach=(int)(Span(a)*1.1)+9;
  int x0=Math.Max(0,(int)a.x-reach),x1=Math.Min(w,(int)a.x+reach);
  int y0=Math.Max(0,floor-reach-56),y1=Math.Min(h,episode==4?floor-1:floor+6);
  int width=x1-x0;
  if(width<=0||y1<=y0)return;
  int size=width*(y1-y0);
  if(backdrop==null||backdrop.Length<size)backdrop=new int[size];
  for(int y=y0;y<y1;y++)Array.Copy(p,y*w+x0,backdrop,(y-y0)*width,width);
  DrawBody(a,floor);
  // Compare with the saved background before changing the rows above.
  int dir=a.x<rimX?1:-1;
  double near=1/(1+Math.Abs(a.x-rimX)/Math.Max(190,skyH*5));
  for(int y=y1-1;y>=y0;y--)for(int i=0;i<width;i++){
   int at=y*w+x0+i,k=(y-y0)*width+i,old=backdrop[k];
   if(p[at]==old)continue;
   int c=p[at];
   if(light>0&&y<floor-3&&y>=y0+3&&i>=3&&i<width-3){
    double rim=0;
    if(p[at-w+dir]==backdrop[k-width+dir])rim=.75;
    else if(p[at-2*w+2*dir]==backdrop[k-2*width+2*dir])rim=.32;
    else if(p[at-3*w+3*dir]==backdrop[k-3*width+3*dir])rim=.14;
    if(p[at-w]==backdrop[k-width])rim+=.19;
    double energy=light*(.49+.51*near);
    c=Mix(c,0xff8435,energy*(.1+.35*rim));
    c=Mix(c,0xffdf86,energy*rim);
   }
   p[at]=Mix(c,air,haze);
  }
  if(episode==4)ReflectAnimal(x0,y0,width,floor-2);
 }
 void DrawBody(Animal a,int floor){
  int cx=(int)Math.Round(a.x);
  if(a.age<0){if(!WetField)Egg(a,floor);return;}
  if(!WetField&&a.parent!=null&&a.age<4)Shell(a,floor);
  if(a.mode=="glide"&&a.altitude>.035){
   if(Archaeopteryx(a.f)){FeatherFlight(a,floor);return;}
   if(a.f.kind==20){DrawGlider(a,floor);return;}
  }
  Skin s=GetSkin(a.f);
  int width=Math.Max(12,(int)Span(a)),height=(int)Math.Round((double)s.h/s.w*width);
  double scale=width/(double)s.w;
  int id=atlasIndex[a.f.kind];
  bool dead=a.mode=="dead";
  if(dead){Remains(a,floor);return;}
  double rest=a.crouch;
  bool tuck=specimenWidth==0&&rest>.68&&a.mode=="sleep"&&a.f.name=="Mei long";

  if(a.mode=="hunt"&&a.attack>time)cx+=a.dir*(int)(width*.065*Math.Sin((a.attack-time)*Math.PI/1.35));
  double breathing=Math.Sin(time*(a.mode=="sleep"?1.14:1.65+.68*Rand(a.id))+a.phase);
  if(specimenWidth>0)breathing=Math.Sin(time*1.8)*(1-rest)+Math.Sin(time*1.14)*rest;
  int center=cx+(int)(a.dir*width*.04);
  if(episode!=4)for(int j=-3;j<=2;j++)for(int i=-width/2;i<=width/2;i++){
   double r=i*i*5.5/(width*width)+j*j*.11;
   if(r<1)Tint(center+i,floor+j,0x112321,(1-r)*.79);
  }
  int foot=floor-(int)Math.Round(a.altitude*49);
  double walk=a.motion*(1-a.altitude)*(1-rest),step=Math.Sin(a.stride),nod=Math.Sin(time*3.2+a.phase);
  bool four=rigs[id].arm!=0;
  double speed=Clamp(a.legSpeed);
  var gait=StrideFor(a);
  double mass=gait.load;
  double pace=walk*(.65+.35*speed);
  // Brake over the planted foot, then push off. Shift the trunk, never the toe.
  double travel=StepLength(a);
  double beat=2*a.stride-.58-mass*.55;
  int offset=TrunkOffset(a.x,a.dir,travel,pace,mass,four,beat);
  cx+=offset;
  // Compress quickly on contact and ease up slowly under a heavy load.
  double support=Math.Cos(beat);
  double foreLoad=four?Math.Cos(beat-4*Math.PI*gait.lead):support;
  double roll=.78*support+.22*(2*support*support-1)+.13*mass*Math.Sin(beat)*(1-support);
  if(four)roll=.76*roll+.24*foreLoad;
  double inhale=breathing*(1-.48*walk);
  double chest=height*((.021+.012*rest)*inhale+(.015+.015*mass)*pace*(support-foreLoad));
  double shoulderShift=pace*width*(four?.012*step+.012*mass*(support-foreLoad):.018*step);
  double tailBeat=Math.Sin(a.stride-.65-mass*.62);
  double tailTip=Math.Sin(a.stride-1.28-mass*.85);
  double idle=Math.Sin(time*(1.78-mass*.78)+a.phase);
  double tailGain=width*(id==1?.52:id==9?1.22:1)*(1-rest*.85);
  double sway=tailGain*(.016*idle+pace*.034*tailBeat);
  double delay=tailGain*(.012*Math.Sin(time*(1.78-mass*.78)+a.phase-1.2)+pace*.024*tailTip);
  double bounce=four?.024+.009*mass:.047-.012*mass;
  int bob=(int)Math.Round(height*(.006*inhale+bounce*pace*roll));
  double lower=(a.mode=="eat"&&!High(a)||a.mode=="feed"||a.mode=="drink"||a.mode=="inspect"||a.mode=="excavate"||a.mode=="chew")?a.graze:0;
  int drop=(int)Math.Round(height*(rest*.27+lower*sink[id]));
  double bend=a.graze*(High(a)?.02:browsePitch[id])*(.965+nod*.035)+rest*.26;
  double gesture=0;
  if(a.mode=="watch"||a.mode=="call"||a.mode=="answer"){
   double left=a.until-time,progress=3.6-left;
   gesture=Smooth(Clamp(progress/1.08))*Smooth(Clamp(left/1.09))*(1-walk);
   double pitch=a.mode=="watch"?.32:a.mode=="call"?.26:.20;
   bend-=gesture*(id==8?.12:pitch)*(.93+.07*Math.Cos(progress*5+a.phase));
   sway+=gesture*width*.014*Math.Sin(progress*2);
  }
  if(a.mode=="look"||a.mode=="guard"||a.mode=="startled"){
   double alert=a.mode=="startled"?1:Smooth(Clamp(a.until-time));
   bend-=(High(a)?.045:.105)*alert*(.84+.37*Math.Sin(time*1.51+a.phase));
  }
  if(a.mode=="eat"&&High(a))bend+=.036*a.graze*(1+Math.Sin(time*3.4+a.phase));
  if(a.mode=="rest")bend+=.055*(1+Math.Sin(time*.91+a.phase));
  if(a.mode=="settle")bend+=rest*(.18+.047*Math.Sin(time*1.72+a.phase));
  if(a.mode=="chew")bend+=.047*Math.Sin((a.until-time)*10)*Clamp(a.until-time);
  if(a.mode=="inspect")bend+=a.graze*.083*Math.Sin(time*4.2+a.phase);
  if(a.mode=="run")bend+=.11*walk;
  if(a.mode=="warn")bend+=.22+.21*Math.Sin(time*7);
  if(a.mode=="hunt"&&a.attack>time)bend+=.22*Math.Sin((a.attack-time)*Math.PI);
  if(specimenWidth>0){
   drop=(int)Math.Round(height*rest*(four?.207:.27));
   double angle=id==8?1.06:id==10?.84:id==9?.47:four?.21:.53;
   bend=specimenNod*(angle+.018*breathing);
  }else if(a.mode=="sleep")bend+=rest*(id==8?.95:id==10?.74:.21);
  bool feeding=a.mode=="feed";
  double meal=feeding?MealPhase(a):0;
  if(feeding){
   double tug=Smooth(Clamp((meal-.54)/.54))*(1-Smooth(Clamp((meal-1.73)/.75)));
   bend=a.graze*(browsePitch[id]*(1-.76*tug)-tug*.066*Math.Sin(14*meal));
  }
  if(a.mode=="drink")bend=a.graze*(Delta?browsePitch[id]*.91:id==4?1.12:.84)*(.98+.02*nod);
  if(a.mode=="lock")bend=.27+.14*Math.Cos((a.until-time)*5.236);
  if(!dead&&!tuck){
   // Counter the vertical trunk motion and let the neck follow with a lag.
   double headBeat=pace*((four?.021:.036)*Math.Sin(beat-.82-mass*.48)
                    -(four?.026:.047)*roll);
   if(a.mode=="look"||a.mode=="guard"){
    double scan=Math.Sin(time*(1.3-.42*mass)+a.phase);
    headBeat+=.068*scan*scan*scan*Smooth(Clamp(a.until-time));
   }
   bend+=(1-rest)*(1-a.graze)*(.026+.021*idle+headBeat);
  }
  if(a.mode=="court"){
   double show=Display(a);
   if(Performer(a)&&Scraper(a)){
    double q=Rake(a,true)+Rake(a,false);
    double lean=Smooth(Clamp(q/.31))*Smooth(Clamp((1-q)/.4));
    bend+=show*(.21*lean-.105);
    bob+=(int)Math.Round(show*height*.048*lean);
   }else{
    double watch=10+time-a.until-(Performer(a)?0:1.2);
    bend+=show*(.064*Math.Cos(watch*1.63)-.078);
   }
  }
  bool grazing=a.mode=="eat"&&!a.f.meat;
  if(grazing){
   double pluck=Smooth(Clamp((Chew(a)-.09)*5))*Smooth(Clamp((.78-Chew(a))*3));
   bend-=a.graze*pluck*(High(a)?.052:.105);
  }
  bool fishing=a.mode=="fish"&&Delta;
  int muzzle=-1,mouthY=0;
  if(a.mode=="raid"){bend+=a.graze*.86;drop+=(int)(height*.15*a.graze);}
  if(fishing){
   double dive=Dive(a,time);
   bend+=dive*.85-.19*Smooth(Clamp(4-(a.until-time)))*Smooth(Clamp(a.until-time));
   double catchTime=7-a.until+time;
   bend-=.18*Math.Sin(Math.PI*Clamp((catchTime-3.69)/.88));
   bend+=.08*Math.Sin(Math.PI*Clamp((catchTime-4.76)/.63));
   drop+=(int)(height*.16*dive);
  }
  if(tuck)bend=0;
  double cs=Math.Cos(bend),sn=Math.Sin(bend);
  int elevation=foot-height+bob+drop;
  int px=(int)(s.pivotX*scale),py=(int)(s.pivotY*scale);
  int variant=a.f.seed%7;
  int tint=coats[variant];
  var colors=s.painted?default(Plumage):Colors(a.f.seed);
  bool original=Archaeopteryx(a.f);
  double pigmentMix=original?.024:.035+Rand(a.id*43)*.075;
  // Close the lower jaw about its hinge during the bite. The mask follows
  // the head in local space even while its neck pitches towards the food.
  bool jawed=id==12||id==13||id==14||id==23||id==24;
  double bite=jawed?.08+.11*(1+idle)+.56*a.graze*(.5+.5*Math.Sin(time*5+a.phase)):0;
  if(jawed&&feeding)bite=a.graze*(.86*Smooth(Clamp((meal-.24)/.23))*(1-Smooth(Clamp((meal-.69)/.31)))+
    .33*(1+Math.Cos((meal-1.28)*14))*Smooth(Clamp((meal-1)/.2))*Smooth(Clamp((2.05-meal)/.22)));
  if(jawed&&fishing){
   double t=7-a.until+time;
   bite=.94*Smooth(Clamp((t-2.09)/.21))*Smooth(Clamp((4.01-t)/.25))+.75*Smooth(Clamp((t-4.18)/.2))*Smooth(Clamp((5.24-t)/.28));
  }
  if(specimenWidth>0)bite*=1-rest;
  if(a.mode=="chew"){
   jawed=true;
   bite=.28*(1+Math.Cos(10*(a.until-time)))*Smooth(Clamp(a.until-time));
  }
  if(jawed&&a.mode=="warn")bite=0;
  if(a.mode=="call"||a.mode=="answer")bite*=1-gesture;
  double hinge=id==14?.805:id==24?.86:.82;
  double jawLine=a.mode=="chew"?.34:id==12?.195:id==13?.196:id==14?.285:id==23?.135:.087;

  double rimLight=fire>0?Clamp(1-FireGap(a.lane/3,a.x)/76)*Clamp(fire/4):0;
  double depth=a.lane%3==0?.025:a.lane%3==1?.01:0;
  // A thin cool rim at night separates the back and skull from dark foliage.
  double moonRim=episode==0?.58*Clamp((-Math.Sin((day-.24)*Math.PI*2)+.1)*2)*(1-smoke):0;
  int rimStep=Math.Max(1,(int)Math.Round(1.0/scale));
  Anatomy rig=BodyPlan(a.f);
  if(a.mode=="court")ScrapeEarth(a,floor,width,rig);
  int cut=elevation+(int)Math.Ceiling(height*rig.cut*.01-.5);
  if(flank.Length<width*height)flank=new int[width*height*2];
  else Array.Clear(flank,0,width*height);
  var paint=new LimbPaint{flank=flank,elevation=elevation,skin=s,colors=colors,origin=cx-width/2*a.dir,dir=a.dir,water=floor-2,
   fade=dead?Math.Min(.85,(a.until-time)*.35):-1};
  double fraction=(a.x-Math.Round(a.x)-offset)*a.dir;
  for(int plane=0;plane<3;plane++){
   if(plane!=1){
    bool far=plane==0;
    int pigment=Mix(rig.color,tint,pigmentMix);
    if(a.attack>time+.78)pigment=Mix(pigment,0xffc771,.42);
    paint.outline=Mix(0x201920,0xb2d9d4,depth);
    paint.baseColor=Mix(Mix(pigment,far?0x21151c:0xffdaa0,far?.44:.13),0xb2d9d4,depth);
    Leg(a,rig,width,height,cut,foot,false,far,paint,travel,fraction);
    if(rig.arm>0)Leg(a,rig,width,height,cut,foot,true,far,paint,travel,fraction);
    continue;
   }
   int extra=(int)Math.Ceiling(Math.Max(0,-bend)*width*.48);
   for(int j=-3-extra;j<foot-elevation;j++){
    for(int i=-3;i<width+(int)(height*Math.Max(0,bend)*.65)+4;i++){
   double x=i,y=j;
   if(i<width*.33&&j<height*.84){
    double q=1-i/(width*.33);
    y-=(sway+delay*q)*q*q*Clamp((height*.84-j)/(height*.19));
   }
   // Expand the rib cage above the planted legs, fading at the neck and hip.
   double rib=1-Math.Abs(i-width*.57)/(width*.24);
   if(rib>0&&j<height*.73)y+=chest*rib*rib*Clamp((height*.73-j)/(height*.32));
   if(i>px&&j<py)y+=shoulderShift*(i-px)/Math.Max(1,width-px);
   if(!four&&id!=21&&i>width*.59&&i<width*.87&&j>height*.42){
    double arms=Clamp((j-height*.42)/(height*.3))*Clamp((width*.87-i)/(width*.09));
    x+=arms*pace*width*.022*Math.Sin(a.stride+.6);
   }
   // Articulated head and neck pivot at the shoulder. Preserve the torso at the joint.
   if(Math.Abs(bend)>.0001&&i>=px-width*.12){
    double dx=i-px,dy=y-py;
    double weight=Math.Min(1,Math.Max(0,(dx+width*.11)/(width*.26)));
    if(dy>0)weight*=Math.Min(1,Math.Max(0,(width*.24-dy)/(width*.14)+Math.Max(0,dx/width-.12)*6));
    if(weight>0){
     double ca=weight==1?cs:Math.Cos(bend*weight),sa=weight==1?sn:Math.Sin(bend*weight);
     x=px+dx*ca+dy*sa;y=py-dx*sa+dy*ca;
    }
   }
   if(jawed&&x>width*hinge){
    double lever=x-width*hinge;
    double seam=height*jawLine+lever*(id==24?.11:.18);
    if(y>seam&&y<seam+width*.115)y+=lever*bite*.27*Clamp((y-seam)/(width*.017));
   }
   int u=(int)Math.Floor((x+.5)/scale),v=(int)Math.Floor((y+.5)*s.h/height);
   if(u<0||v<0||u>=s.w||v>=s.h)continue;
   if(tuck&&u>s.w*.74&&v<s.h*.46)continue;
   int k=v*s.w+u;
   int c=s.body[k]?s.data[k]:0;
   if(c==0){
    if(s.fineLines==null||scale>=.96||s.fineLines[k]==0)continue;
    c=s.fineLines[k];
   }else c=s.painted?s.Detail(k,scale):Mix(c,s.soft[k],scale<.15?.82:.59);
   if(u>2&&u<s.w-2&&v>2&&v<s.h-2&&(s.data[v*s.w+u-2]==0||s.data[v*s.w+u+2]==0||s.data[(v+2)*s.w+u]==0||s.data[(v-2)*s.w+u]==0))c=Mix(c,0x1a1520,.66);
   if(a.attack>time+.78)c=Mix(c,0xffc771,.42);
   c=Mix(original||s.painted?c:colors.Color(c,u*100/s.w,v*100/s.h),tint,pigmentMix);
   c=Mix(c,0xb2d9d4,depth);
   if(moonRim>0&&(v<rimStep||!s.body[(v-rimStep)*s.w+u]))c=Mix(c,0xb0dafa,moonRim);
   if(rimLight>0)c=Mix(c,0xff8526,rimLight*.42*Clamp(.5+(x/width-.5)*a.dir*Math.Sign(fx-a.x)*2));
   if((feeding||fishing||a.mode=="raid"||grazing)&&i>muzzle){muzzle=i;mouthY=elevation+j;}
   int drawX=cx+(i-width/2)*a.dir;
   if((uint)i<width&&(uint)j<height)flank[j*width+i]=c;
   if(dead)Tint(drawX,elevation+j,0x4f4742,Math.Min(.85,(a.until-time)*.35));
   else if(episode==4)WaterPixel(drawX,elevation+j,c,floor-2);
   else Dot(drawX,elevation+j,c);
  }
   }
  }
  if(tuck){
   for(int j=0;j<height*.44;j++)for(int i=(int)(width*.73);i<width;i++){
    int u=Math.Min(s.w-1,(int)(i/scale)),v=Math.Min(s.h-1,(int)(j/scale));
    int c=s.soft[v*s.w+u];
    if(c!=0)Dot(cx+a.dir*((int)(width*.97)-i),elevation+(int)(height*.18)+j,c);
   }
  }
  if(a.mode=="raid"&&eggTaken&&elapsed<17.8&&muzzle>=0){
   int eggX=cx+(muzzle-width/2-3)*a.dir;
   int size=(int)Math.Ceiling(4*Clamp((17.8-elapsed)/.75));
   Disc(eggX,mouthY+3,size,size,0xffde9e,1);
   Dot(eggX,mouthY+2,0xac744e);
  }
  if(feeding&&muzzle>=0)Mouthful(a,cx+(muzzle-width/2)*a.dir,mouthY+2);
  if(fishing&&muzzle>=0)CatchFish(a,cx+(muzzle-width/2)*a.dir,mouthY,floor);
  if(a.mode=="sleep"&&episode==0&&specimenWidth==0)SleepCover(a,floor);
  if(a.mode=="feed"||a.mode=="lock")Contact(a,floor);
  if(a.mode=="excavate")for(int dust=0;dust<24;dust++){
   double u=(Math.Max(DigStroke(a,true),DigStroke(a,false))-.41-.16*Rand(dust+a.id))/.43;
   if(u<0||u>=1)continue;
   int xx=(int)(a.x+a.dir*width*(.04-(.28+.25*Rand(dust+8))*u));
   int yy=floor-(int)(u*(1-u)*(18+28*Rand(dust+8)));
   Tint(xx,yy,dust%2==0?0x926244:0xe4b578,1-u);
   Tint(xx+1,yy+1,0x553428,(1-u)*.7);
  }
  if(grazing&&muzzle>=0)BiteLeaves(a,cx+(muzzle-width/2)*a.dir,mouthY,floor);
 }
}
