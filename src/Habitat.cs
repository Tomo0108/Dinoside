using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Collections.Generic;

partial class World {
 // Native-resolution tiles. All randomness here is local to the plate, never the simulation.
 sealed class HabitatTile {
  public readonly int width,height;
  public readonly int[] pixels;
  readonly Random dice;
  readonly int kind;
  readonly int[] leaf;
  static readonly int[][] greens={
   new[]{0x102e32,0x185043,0x31704b,0x639841,0xa4c953,0xe6ea87},
   new[]{0x182c34,0x224c48,0x317463,0x5a9f6b,0x99cb78,0xdfee9a},
   new[]{0x282833,0x424831,0x677136,0x8e9e3a,0xc6c44c,0xffe485},
   new[]{0x152534,0x233e46,0x30624f,0x54895a,0x88bc62,0xcae781}};
  static readonly int[] wood={0x241d29,0x432f30,0x664338,0x906048,0xbd895b,0xecc080};
  static readonly int[] stone={0x292535,0x423747,0x60505a,0x89706a,0xb39880,0xe2c49d};
  int R(int n){return dice.Next(n);}
  void P(int x,int y,int c){if((uint)x<width&&(uint)y<height)pixels[(height-1-y)*width+x]=c;}
  void L(int x,int y,int u,int v,int c){
   int n=Math.Max(1,Math.Max(Math.Abs(u-x),Math.Abs(v-y)));
   for(int i=0;i<=n;i++)P(x+(int)Math.Round((u-x)*i/(double)n),y+(int)Math.Round((v-y)*i/(double)n),c);
  }
  void Tuft(int x,int y,int r,int depth){
   int h=Math.Max(2,r*2/3);
   for(int i=-r;i<=r;i++){
    int top=(int)(Math.Sqrt(1-i*i/(double)(r*r))*h);
    int v=top+R(3)-1;
    for(int j=-top/2-R(2);j<=v;j++){
     int tone=depth+(j>0?1:0)+(j>=v-1?1:0)+(i<0&&j==v?1:0)+R(2)-1;
     P(x+i,y+j,leaf[Math.Min(5,Math.Max(0,tone))]);
    }
   }
  }
  // A bowed rachis carrying opposed leaflets, back fronds first.
  void Fronds(int x,int y,int r,int count,bool broad){
   for(int i=0;i<count;i++){
    double pos=(i%2==0?-1:1)*(.18+.78*i/count+.11*dice.NextDouble());
    int dx=(int)(pos*r),up=(int)(r*(.82-Math.Abs(pos)*.74)+R(3));
    int last=x,prev=y,tone=1+i*2/count;
    for(int j=1;j<=r;j++){
     double u=j/(double)r;
     int xx=x+(int)Math.Round(dx*u),yy=y+(int)Math.Round(up*u+r*.31*Math.Sin(u*3.14));
     int s=Math.Max(1,(int)(r*.23*Math.Sin(Math.PI*u)));
     if(j>r/5&&(broad||j%2==0)){
      int d=Math.Sign(dx);
      L(xx,yy,xx+d*s,yy+s/2,leaf[tone+1]);
      L(xx,yy-1,xx-d*s/2,yy-s,leaf[tone-1]);
      if(broad)L(xx,yy,xx+d*s,yy+s/2+1,leaf[tone+2]);
     }
     L(last,prev,xx,yy,leaf[tone+(j>r*.66?2:1)]);last=xx;prev=yy;
    }
   }
  }
  void Bed(int x,int h){
   if(kind==0||kind==2){Fronds(x,1,h,7+R(4),kind==2);return;}
   for(int i=0;i<8;i++){
    int dx=R(h*2-3)-h+2,top=Math.Max(3,h-R(h/2+1)-Math.Abs(dx)/3);
    int tip=x+dx,d=dx<0?-1:1;
    if(kind==1||kind==5){
     tip=x+dx*2/3;int baseX=x+dx/2;
     L(baseX,0,tip,top,leaf[1]);L(baseX+1,1,tip+1,top,leaf[3]);
     if(kind==1){
      for(int j=2;j<top;j+=3){
       int xx=baseX+(tip-baseX)*j/top;
       L(xx-1,j,xx+1,j,leaf[0]);P(xx,j+1,leaf[4]);
       if(j<top-2){L(xx-2,j+2,xx,j,leaf[2]);L(xx+2,j+2,xx,j,leaf[3]);}
      }
      P(tip,top+1,wood[4]);P(tip,top,wood[3]);
     }else{
      L(tip,top,tip+d*2,top+1,leaf[5]);L(tip+d*2,top+1,tip+d*3,top-1,leaf[4]);
      P(tip+d*2,top-1,leaf[1]);P(tip+d,top-2,leaf[3]);
      for(int j=1;j<top-2;j+=2)P(baseX+(tip-baseX)*j/top-d,j,leaf[3]);
     }
    }else{
     if(kind==4||kind==7)top=top/2+1;
     L(x,0,tip,top,kind==6?wood[2]:leaf[1]);
     if(kind==3){
      for(int j=-3;j<=3;j++)L(tip,top-2,tip+j,top+1-Math.Abs(j)/2,leaf[2+R(3)]);
     }else{
      Tuft(tip,top-1,2+R(3),1+R(2));
      if(kind==4)for(int j=1;j<top;j++)P(x+dx*j/top-d,j,leaf[3+R(2)]);
      if(kind==7)P(tip,top+2,wood[5]);
     }
    }
   }
  }
  void Tree(int x,int y,int h,int style){
   int lean=R(h/6+1)-h/12,tx=x+lean,top=y+h;
   int thick=Math.Max(1,h/15);
   for(int j=0;j<h;j++){
    int xx=x+lean*j/h,r=1+(h-j)*thick/h+(j<4?4-j:0);
    for(int i=-r;i<=r;i++){
     int light=i==-r?1:i>0?1:3;
     P(xx+i,y+j,wood[light+R(2)-(j%5==0?1:0)]);
    }
   }
   if(style==8){Fronds(tx,top,Math.Min(width/2-2,h*2/3),14,false);return;}
   if(style==14){
    for(int i=0;i<7;i++){
     int j=h*(4+R(6))/10,d=i%2==0?1:-1,u=x+lean*j/h;
     int end=u+d*(3+R(h/4));
     L(u,j,end,j+4,wood[1]);L(u,j+1,end,j+5,wood[3]);L(end,j+5,end+d,j+9,wood[2]);
    }
    for(int i=-3;i<4;i++)Tuft(x+i*3,2,3,1);return;
   }
   int n=style==9||style==12?13:18;
   for(int i=0;i<n;i++){
    double u=i/(double)n;
    int j=(int)(h*(.27+.69*u)),d=i%2==0?1:-1;
    int spread=(int)(h*(style==9?.26*(1-u*.72):style==12?.37*(1-u):.27+.08*Rand(i)));
    int branch=x+lean*j/h,b=y+j;
    int end=branch+d*(int)(spread*(.6+.4*dice.NextDouble()));
    int v=style==10?top-R(h/6):style==11?b+h/7:b+R(5);
    int elbow=(branch+end)/2;
    L(branch,b,elbow,v-3,wood[1]);L(branch,b+1,elbow,v-2,wood[3]);L(elbow,v-3,end,v,wood[2]);
    if(style==9||style==12){
     for(int m=0;m<=Math.Abs(end-branch);m+=2){
      int yy=v-(int)(3*Math.Sin(m*Math.PI/Math.Max(1,Math.Abs(end-branch))));
      Tuft(branch+d*m,yy,2+R(3),1+R(2));
      if(style==12)L(branch+d*m,yy,branch+d*(m+2),yy-4,leaf[1]);
     }
    }else for(int k=0;k<6;k++)Tuft(end+R(13)-6,v+R(7)-4,3+R(5),1+(k>2?1:0));
   }
   Tuft(tx,top,4,2);
  }
  void Fallen(int x){
   int left=5+R(11),slope=7+R(14),r=3+R(3);
   for(int i=left-width/2;i<width/2-5;i++){
    int y=r+(i+width/2-left)/slope;
    if(R(9)==0)L(x+i,y,x+i+R(9)-4,y+5+R(8),wood[2]);
    for(int j=1-r;j<=r;j++)P(x+i,y+j,wood[j==1-r?0:j==r?4:j<0?1+R(2):2+R(2)]);
    if(R(4)==0)Tuft(x+i,y+r+1,2+R(3),1);
   }
   for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++){
    double d=(i*i+j*j)/(double)(r*r);if(d<=1.1)P(left+i,r+j,wood[d>=.8?1:d>=.49?4:d>=.18?3:2]);
   }
  }
  void Rocks(int x){
   for(int k=0;k<7;k++){
    int cx=x+(k==0?0:R(43)-21),r=k==0?12+R(7):3+R(7);
    int h=r/2+R(r);
    for(int i=-r;i<=r;i++){
     int v=(int)(h*(1-.8*Math.Pow(Math.Abs(i)/(double)r,2)))+R(2);
     for(int j=0;j<v;j++){
      int tone=j>v-3?4:i+j/3>2?1:2;
      P(cx+i,j,stone[Math.Min(5,tone+R(2))]);
     }
     if(kind==16&&R(6)==0)Tuft(cx+i,v,2+R(3),1);
    }
   }
  }
  public HabitatTile(int type,int variant){
   kind=type;dice=new Random(997*type+variant*47+17);
   leaf=greens[(type+variant)%4];
   width=type<8?37:type==17?105:85;height=type<8?21:86;
   pixels=new int[width*height];int x=width/2;
   if(type<8)Bed(x,11+R(6));
   else if(type==13)Fallen(x);
   else if(type==15||type==16)Rocks(x);
   else if(type==17)for(int i=0;i<7;i++)Tree(x-30+i*10,0,22+R(25),i%2==0?9:12);
   else Tree(x,0,type==8?30+R(14):type==14?26+R(16):45+R(19),type);
  }
 }
 static readonly HabitatTile[] habitatTiles=new HabitatTile[18*8];
 static HabitatTile Habitat(int kind,int variant){
  int i=kind*8+(variant&7);
  return habitatTiles[i]??(habitatTiles[i]=new HabitatTile(kind,variant&7));
 }
 void HabitatSprite(int kind,int key,int x,int y,double scale,double wind,double opacity,double burn){
  if(scale<=.08||opacity<=.02)return;
  var tile=Habitat(kind,key);
  int ww=(int)Math.Round(tile.width*scale),hh=(int)Math.Round(tile.height*scale);
  bool rock=kind==15||kind==16;
  for(int j=0;j<hh;j++){
   int row=y-j;if((uint)row>=h)continue;
   double up=j/(double)hh;
   int left=x-ww/2+(int)Math.Round(wind*up*up);
   int src=(tile.height-1-(int)(up*tile.height))*tile.width;
   for(int i=Math.Max(0,-left);i<ww&&left+i<w;i++){
    int u=i*tile.width/ww;
    int c=tile.pixels[src+((key&8)==0?u:tile.width-1-u)];
    if(c==0)continue;
    bool leaf=(c>>8&255)>c>>16;
    if(leaf){
     if(burn>0&&Rand(key+src+u)<burn*.96)continue;
     c=Leaves(c,key);
     if(scene==1&&tundra==null)c=Mix(c,0xb98c3c,.29);
    }
    if(snowDepth>0&&(src==0||tile.pixels[src-tile.width+((key&8)==0?u:tile.width-1-u)]==0))
     c=Mix(c,0xdde9ee,snowDepth*.92);
    if(burn>0)c=Mix(c,0x2f2228,burn*(rock?.44:.89));
    if(kind==17)c=Mix(c,0x789892,.34);
    Tint(left+i,row,c,opacity);
   }
  }
 }
 int PatchKey(int band,int x){return site.seed%65521+band*1021+(x/13)*197;}
 int FoodKind(int band,int x){
  int key=PatchKey(band,x);
  // The regrowth time is also a stable record of which patches burned.
  if(regrow[Ash(band*3,x)]>0&&scene!=1&&Rand(key+112)<.64)return 5;
  double v=Rand(key+61);
  if(v<.21||v<.38&&plants.Contains("fern"))return 0;
  if(v<.4&&(scene!=1||plants.Contains("rush")))return 1;
  if(v<.55&&tundra==null&&(plants.Contains("cycad")||plants.Length==0))return 2;
  if(v<.69)return scene==1?4:5;
  if(v<.77)return 3;
  if(v<.91)return 6;
  return 7;
 }
 double DigStroke(Animal a,bool far){
  double phase=(3.8-(a.until-time)-.24)/.83;
  if(phase<0||phase>=4||((int)phase%2==0)!=far)return 0;
  return phase-Math.Floor(phase);
 }
 void BackgroundGrove(){
  if(episode!=0||WetField)return;
  for(int b=0;b<bands;b++){
   int y=Floor(b*3);
   int n=Math.Max(1,w/(jungle?110:165));
   for(int i=0;i<n;i++){
    int key=site.seed%65521+i*181+b*1039;
    int x=(int)((i+.15+.70*Rand(key))*w/n);
    double burn=Char(b,x);
    if(Rand(key+12)<.28&&scene!=1)
     HabitatSprite(17,key+3,x+12,y-4,.82,Breeze(key)*.5,.72,burn);
    int species=scene==1?(Rand(key+17)<.52?14:9):tundra!=null?12:
     jungle?(i%2==0?8:10):8+(int)(5*Rand(key+22));
    // Leave clear windows on the lake and around existing feeding trees.
    bool nearTree=false;
    for(int k=0;k<Trees;k++)if(Math.Abs(TreeX(b,k)-x)<48){nearTree=true;break;}
    if(!jungle&&Rand(key+1)<.31||nearTree)
     species=Rand(key+8)<.5?15:16;
    double size=(bands>1?.62:.78)+.23*Rand(key+78);
    Disc(x,y,18,3,0x1e302c,.35);
    HabitatSprite(species,key,x,y-1,size,species>=14?0:Breeze(key)*1.7,.91,burn);
   }
  }
 }
 // New growth and individual bites use the same patch as the animal's target.
 double PlantCost(Animal a,int x){
  if(episode!=0||WetField)return 0;
  int kind=FoodKind(a.lane/3,x);
  bool fern=kind==0||kind==5;
  if(a.f.name=="Borealopelta markmitchelli")return fern?0:31;
  return 6*Rand(a.f.seed+kind*139)+(a.age<26&&kind==2?5:0);
 }
 bool Duckbill(Animal a){return !a.f.meat&&(a.f.kind==5||a.f.kind==6);}
 // Expiries, targets and destinations are part of the existing save record.
 bool HabitatChoice(Animal a){
  if(episode!=0||WetField||fire>0||storm>0||a.age<8||a.altitude>0||a.alarmUntil>time||
     day<.24||day>.73||a.x<0||a.x>=w||a.mode=="run")return false;
  double pick=Rand(a.id*237+site.seed+(int)(time*2)*17);
  if(a.mode=="eat"&&Duckbill(a)&&pick<.65){
   a.Act("chew",time+2.9);return true;
  }
  if(a.mode=="walk"&&a.f.meat&&a.f.kind!=20&&a.age>23&&a.energy>.45&&pick<.17){
   a.Act("settle",time+5.4);return true;
  }
  if(a.mode=="walk"&&Digger(a)&&pick<.44){
   int hole=Enumerable.Range(0,Clearings).Select(k=>Shelter(a.lane/3,k)).OrderBy(x=>Math.Abs(x-a.x)).First();
   if(Math.Abs(a.x-hole)<65){
    a.goal=hole;
    if(Math.Abs(a.x-hole)<12)a.Act("excavate",time+3.8);
    else a.Act("denward",time+13);
    return true;
   }
  }
  if(a.f.name=="Mussaurus patagonicus"&&Ready(a)&&pick<.67){
   var peer=animals.Where(z=>z!=a&&z.f.name==a.f.name&&z.lane/3==a.lane/3&&z.age>0&&
    z.mode!="dead"&&z.mode!="cohort"&&(z.age<35)==(a.age<35)&&Math.Abs(z.x-a.x)<170)
    .OrderBy(z=>Math.Abs(z.x-a.x)).FirstOrDefault();
   if(peer!=null&&Chance(Event.Herd)){a.Act("cohort",time+8);a.target=peer;return true;}
  }
  if(a.mode=="walk"&&Duckbill(a)&&ma<=100&&pick<.29){
   for(int k=0;k<Clearings;k++){
    int x=Shelter(a.lane/3,k);
    if((k+site.seed%3+a.lane/3)%3!=0||Char(a.lane/3,x)>0||Math.Abs(x-a.x)<Span(a)*.34||Math.Abs(x-a.x)>Span(a)*.46+42||
      DenAt(a.lane/3,x))continue;
    a.goal=x;a.Act("inspect",time+9);return true;
   }
  }
  return false;
 }
 bool DenAt(int band,int x){
  return animals.Any(a=>a.lane/3==band&&Digger(a)&&a.mode!="dead"&&
    Math.Abs((a.mode=="roost"?a.goal:a.x)-x)<w/(2.0*Clearings));
 }
 bool HabitatAction(Animal a,double dt){
  string m=a.mode;
  if(m!="settle"&&m!="chew"&&m!="excavate"&&m!="cohort"&&m!="inspect"&&m!="denward")return false;
  if(a.until<=time||storm>0||fire>0||a.alarmUntil>time||WetField||episode!=0){
   a.Act("look",time+.8);return false;
  }
  if(m=="denward"){
   double gap=a.goal-a.x;
   if(Math.Abs(gap)<6){a.Act("excavate",time+3.8);Move(a,0,dt);}
   else{a.dir=gap<0?-1:1;Move(a,Math.Min(6,Math.Abs(gap)*.46),dt);}
  }else if(m=="cohort"){
   var b=a.target;
   if(b==null||b.mode=="dead"||b.lane/3!=a.lane/3){a.Act("look",time+.8);return false;}
   double gap=b.x-a.x;
   if(Math.Abs(gap)>5)a.dir=gap>0?1:-1;
   double space=Math.Abs(gap)-(Span(a)+Span(b))*.52;
   if(space<4&&Math.Abs(b.velocity)<.5){a.Act("rest",time+2.5+Rand(a.id)*2);Move(a,0,dt);}
   else Move(a,Math.Min(9,Math.Max(0,space*.65)),dt);
  }else if(m=="inspect"){
   double gap=a.goal-a.x;
   if(DenAt(a.lane/3,(int)a.goal)||Math.Abs(gap)<Span(a)*.30){a.Act("look",time+1);return false;}
   a.dir=gap>0?1:-1;
   if(Math.Abs(gap)<=Span(a)*.46+2&&a.facing==a.dir){
    a.until=Math.Min(a.until,time+3.1);Move(a,0,dt);
   }else Move(a,Math.Min(6,Math.Max(0,(Math.Abs(gap)-Span(a)*.46)*.9)),dt);
  }else{
   if(m=="settle"&&a.until-time<=dt+1&&a.until-time>1&&time-lastRain<21){
    tracks[nextTrack++%tracks.Length]=new Print{x=(int)a.x,y=Floor(a.lane),dir=a.dir,
     born=time,round=true,size=Math.Max(4,(int)(Span(a)*.08)),life=16};
   }
   Move(a,0,dt);
  }
  return true;
 }
 // Short-lived impressions are decorative. They never affect the saved simulation.
 struct Print {public int x,y,dir,size;public bool round;public double born,life;}
 readonly Print[] tracks=new Print[160];
 int nextTrack;
 void MarkStep(Animal a,double prior){
  if(episode!=0||WetField||a.motion<.55||a.altitude>0||a.stride<=prior||a.age<0||
    fire>0||time-lastRain>21&&storm<=0)return;
  var gait=StrideFor(a);var rig=BodyPlan(a.f);
  for(int l=0;l<(rig.arm>0?2:1);l++){
   double shift=l*2*gait.lead;
   int step=(int)Math.Floor(a.stride/Math.PI-shift);
   if(step==Math.Floor(prior/Math.PI-shift))continue;
   int x=(int)Math.Round(a.x+a.dir*(Span(a)*((l==0?rig.hip:rig.arm)*.01-.5)+StepLength(a)*gait.stance));
   tracks[nextTrack++%tracks.Length]=new Print{x=x,y=Floor(a.lane)+(step&1),dir=a.dir,
    born=time,life=storm>0?3:12,round=rig.arm>0,size=Span(a)>100?3:2};
  }
 }
 void Impressions(){
  if(episode!=0||WetField||fire>0)return;
  foreach(var t in tracks){
   if(t.size==0)continue;
   double alpha=Clamp(1-(time-t.born)/t.life)*.68;
   if(alpha<=0)continue;
   Disc(t.x,t.y,t.size,1,0x392829,alpha);
   if(!t.round)for(int i=-1;i<=1;i++)Tint(t.x+t.dir*(t.size+1-Math.Abs(i)),t.y+i,0x332329,alpha);
   Tint(t.x,t.y+1,0xe3b774,alpha*.68);
  }
 }
 // A fixed-camera reel of actual simulation steps. Only starting positions and
 // the initial action are staged. The rest runs through the normal world loop.
 static void HabitatReel(StreamWriter log){
  var names=new[]{"Borealopelta markmitchelli","Oryctodromeus cubicularis","Mussaurus patagonicus",
    "Edmontosaurus regalis","Gorgosaurus libratus","Edmontosaurus regalis"};
  var states=new[]{"eat","excavate","cohort","chew","settle","inspect"};
  var scenes=new World[names.Length];
  for(int i=0;i<names.Length;i++){
   var s=scenes[i]=new World(520,148,418+i);
   var f=db.First(z=>z.name==names[i]);
   s.Scene(f,(f.old+f.young)/2);s.Instant();s.day=.46;s.time=42;s.elapsed=9;s.weatherAt=s.arrival=999;
   s.odds[(int)Event.Hunt]=s.odds[(int)Event.Duel]=0;
   s.animals.Clear();
   var a=s.Spawn(1,false);a.f=f;a.age=71;a.dir=a.facing=1;a.x=250;
   a.Act(states[i],s.time+new[]{4.9,3.8,8,2.9,5.4,9}[i]);
   if(i==0){
    a.goal=Enumerable.Range(0,39).Select(k=>6+13*k).Where(x=>s.FoodKind(0,x)==0||s.FoodKind(0,x)==5).OrderBy(x=>Math.Abs(x-290)).First();
    a.x=a.goal-s.Span(a)*.46;
   }
   if(i==1){a.x=s.Shelter(0,0);a.lane=2;}
   if(i==2){
    a.x=189;s.lastRain=41;var b=s.Spawn(2,false);b.f=f;b.age=75;b.x=318;b.dir=b.facing=1;b.Act("walk",s.time+9);a.target=b;
   }
   if(i==3)a.graze=1;
   if(i==4)s.lastRain=41;
   if(i==5){
    int k=(3-s.site.seed%3)%3;
    if(k>=s.Clearings)s.Resize(690,148);
    a.goal=s.Shelter(0,k);a.dir=a.facing=a.goal<150?-1:1;
    a.x=a.goal-a.dir*(s.Span(a)*.46+11);
    s.animals.RemoveAll(z=>z!=a);
   }
  }
  const int width=288,height=100;
  var rgb=new byte[width*height*6*3];
  using(var stream=File.Create("habitat.rgb")){
   for(int frame=0;frame<112;frame++){
    for(int i=0;i<6;i++){
     var s=scenes[i];var a=s.animals[0];
     s.Step(.025);s.Step(.025);s.Frame();
     if(frame==30){log.WriteLine("Reel "+i+" "+a.mode);Require(a.mode==states[i]);}
     int center=i==2?271:i==5?(int)(a.goal-a.dir*22):i==1?s.Shelter(0,0):i==0?(int)a.goal-21:250;
     int start=Math.Min(s.w-width,Math.Max(0,center-width/2));
     for(int row=0;row<height;row++)for(int x=0;x<width;x++){
      int c=s.p[(s.h-height+row)*s.w+start+x];
      int j=3*((i/2*height+row)*width*2+i%2*width+x);
      rgb[j]=(byte)(c>>16);rgb[j+1]=(byte)(c>>8);rgb[j+2]=(byte)c;
     }
    }
    stream.Write(rgb,0,rgb.Length);
   }
  }
  foreach(var s in scenes)s.bitmap.Dispose();
 }
 public static void HabitatTest(){
  using(var log=new StreamWriter("habitat.txt"))try{
   var shapes=new HashSet<ulong>();
   using(var img=new Bitmap(8*88,18*90)){
    for(int i=0;i<144;i++){
     var t=Habitat(i/8,i%8);ulong mask=14695981039346656037UL;
     for(int y=0;y<t.height;y++)for(int x=0;x<t.width;x++){
      int c=t.pixels[y*t.width+x];
      mask=unchecked((mask^(c==0?0UL:1UL))*1099511628211UL);
      if(c!=0)img.SetPixel(i%8*88+44-t.width/2+x,i/8*90+87-t.height+y,Color.FromArgb(c>>16,c>>8&255,c&255));
     }
     shapes.Add(mask);
    }
    img.Save("flora-atlas.png");
   }
   log.WriteLine("Unique silhouettes "+shapes.Count);Require(shapes.Count==144);
   var s=new World(960,148,401);s.Instant();
   foreach(string name in new[]{"Mussaurus patagonicus","Borealopelta markmitchelli","Oryctodromeus cubicularis","Gorgosaurus libratus","Edmontosaurus regalis","Mei long"}){
    var f=db.First(z=>z.name==name);s.Scene(f,(f.old+f.young)/2);
    s.elapsed=10;s.day=.45;s.time=30;s.weatherAt=999;s.lastRain=28;
    s.Frame().Save(name.Split(' ')[0]+".png");
    for(int i=0;i<180;i++)s.Step(1.0/30);
    Require(s.tracks.Any(t=>t.size>0));
    var a=s.animals[0];a.f=f;a.age=55;a.energy=.95;a.x=s.Shelter(0,0)+s.Span(a)*.4;a.lane=0;
    a.alarmUntil=0;a.altitude=0;
    if(s.Digger(a))a.x=s.Shelter(0,0);
    if(name.StartsWith("Mussaurus")){var b=s.animals[1];b.f=f;b.age=56;b.lane=1;b.x=a.x+70;b.Act("look",s.time+9);s.odds[(int)Event.Herd]=100;}
    if(name.StartsWith("Borealopelta")){
     a.dir=1;a.x=180;Require(s.SeekPlants(a));log.WriteLine(name+" target "+s.FoodKind(0,(int)a.goal));continue;
    }
    string mode=s.Duckbill(a)?"chew":s.Digger(a)?"excavate":a.f.meat?"settle":"cohort";
    for(int i=0;i<80;i++){a.Act(mode=="chew"?"eat":"walk",s.time);s.time+=.5;if(s.HabitatChoice(a))break;}
    log.WriteLine(name+" "+a.mode);Require(a.mode==mode);
    var copy=Decode(s.Encode());Require(copy.animals[0].mode==mode);
    for(int i=0;i<95;i++){copy.Step(.033);if(i%5==0)copy.Frame();}
    copy.bitmap.Dispose();
   }
   s.Begin(5);s.Instant();s.elapsed=12;s.day=.46;s.Frame().Save("habitat-jungle.png");
   s.bitmap.Dispose();HabitatReel(log);log.WriteLine("PASS");
  }catch(Exception ex){log.WriteLine(ex);Environment.ExitCode=1;}
 }
}
