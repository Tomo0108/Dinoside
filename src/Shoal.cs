using System;
using System.Collections.Generic;
partial class World {
 struct Swimmer {
  public double x,y,scale,kick,pitch;
  public int direction,id;
 }
 struct Minnow {
  public double x,y,vx,vy;
  public int group;
 }
 Swimmer[] reptiles;
 Minnow[] school,buffer;
 void SeaLife(){
  int count=bands==1?Math.Max(7,w/140):10;
  reptiles=new Swimmer[count];
  // Save files contain exactly this many fish, without a separate count.
  school=new Minnow[Math.Max(24,Math.Min(66,w*h/3800))];
  buffer=new Minnow[school.Length];
  for(int i=0;i<school.Length;i++){
   int g=i%3;
   double phase=i/3*2.4, radius=Math.Sqrt((i/3+.5)*3/school.Length);
   school[i]=new Minnow{group=g,x=w*(.17+g*.31)+Math.Cos(phase)*radius*Math.Min(61,w*.22),
    y=h*(.23+g*.21)+Math.Sin(phase)*radius*17,vx=g==1?-32:26};
  }
  Swim(0);
 }
 void Swim(double dt){
  for(int i=0;i<reptiles.Length;i++){
   int dir=i<reptiles.Length/3?-1:1;
   double scale=(dir<0?.47:.84+.12*Math.Sin(i*2.3))*(bands==1?Math.Min(1,w/760.0):.78);
   double period=w+222*scale+12;
   double beat=elapsed*(2.8+Rand(33+i)*1.1)+i*2.1;
   double speed=dir<0?11:16+(i%3)*1.15;
   double heading=(elapsed*speed+4*Math.Sin(beat*.5)+period*((i*.38197+.31)%1)+period)%period;
   double x=(dir==1?heading:period-heading)-period*.5+w*.5;
   double phase=elapsed*.39+i*5.4;
   double y=bands==1?h*(dir<0?.23+i%2*.16:.39+i%3*.15):h*(i+1)/(reptiles.Length+1.0);
   double amplitude=bands==1?13:24;
   y+=amplitude*Math.Sin(phase)+1.2*Math.Cos(beat);
   reptiles[i]=new Swimmer{x=x,y=y,scale=scale,direction=dir,id=(i+(int)(site.seed%4))%4,kick=Math.Sin(beat),pitch=.092*Math.Cos(phase)};
  }
  if(dt<=0)return;
  // Use the previous tick for every neighbour, even across the screen seam.
  double span=w+34;
  for(int i=0;i<school.Length;i++){
   Minnow a=school[i];
   int g=a.group,dir=g==1?-1:1;
   double ax=0,ay=0,cx=0,cy=0,dx=0,dy=0;
   int neighbors=0;
   foreach(var b in school){
    if(b.group!=g)continue;
    double x=b.x-a.x,y=b.y-a.y;
    x-=span*Math.Round(x/span);
    double r=x*x+y*y;
    if(r<=0)continue;
    cx+=x;cy+=y;dx+=b.vx;dy+=b.vy;neighbors++;
    // Leave room for the tail while allowing staggered rows.
    double gap=x*x*.33+y*y;
    if(gap<153){
     double force=7*(1-gap/153);
     ax-=force*x;ay-=force*y*1.4;
    }
   }
   if(neighbors>0){
    ax+=cx*.21/neighbors+(dx/neighbors-a.vx)*1.3;
    ay+=cy*.88/neighbors+(dy/neighbors-a.vy)*1.1;
   }
   double phase=elapsed*.89+g*2.1;
   double burst=Math.Pow(Math.Max(0,Math.Sin(phase*1.37)),6);
   double target=h*(.24+.195*g)+Math.Min(h*.115,48)*Math.Sin(phase);
   ax+=(dir*(24+g*4+burst*21+3*Math.Sin(i*4+phase))-a.vx)*1.45;
   ay+=(target-a.y)*1.35+Math.Cos(phase)*Math.Min(19,h*.09)+Math.Sin(phase*2+i)*8-a.vy*1.45;
   foreach(var animal in reptiles){
    double x=a.x-animal.x-animal.direction*seaWidths[animal.id]*.32*animal.scale;
    double y=a.y-animal.y;
    double r=Math.Sqrt(x*x*.52+y*y);
    double force=Math.Max(0,41*animal.scale-r)*5/(2+r);
    ax+=x*force*.48;ay+=y*force*1.48;
   }
   if(a.y<h*.14)ay+=92;if(a.y>h*.81)ay-=92;
   a.vx=Approach(0,a.vx+dt*ax,74);a.vy=Approach(0,a.vy+dt*ay,54);
   a.x+=dt*a.vx;a.y=Math.Max(5,Math.Min(h-5,a.y+a.vy*dt));
   if(a.x< -17)a.x+=span;if(a.x>w+17)a.x-=span;
   buffer[i]=a;
  }
  var tmp=school;school=buffer;buffer=tmp;
 }
 // Profiles run from tail stock to snout. The tail, pectoral and glint
 // use different phases so a shoal turns silver in a travelling wave.
 static readonly string[][] shoalMarks={
  new[]{"  ##### ","#++**#++","  ===== "},
  new[]{"   ###    "," ######## ","#++****#++","  ======= ","    ##    "},
  new[]{"    ##      ","  #######   "," ##++++++## ","#+++****+#++","  ========= ","    ===#    "}
 };
 void Fish(bool front){
  for(int i=0;i<school.Length;i++){
   var f=school[i];int g=f.group;
   if((g==2)!=front)continue;
   int x=(int)Math.Round(f.x),y=(int)Math.Round(f.y),dir=f.vx<0?-1:1;
   double phase=elapsed*(10.4+Rand(i+36)*3.7)+i*2.4;
   double stroke=Math.Sin(phase),slope=f.vy/(20+Math.Abs(f.vx));
   double flash=Math.Pow(Math.Max(0,Math.Sin(elapsed*3.6-dir*x*.052+g*2+.35*Math.Sin(i))),8);
   double visible=g==0?.69:g==1?.88:.97;
   int ink=g==2?0x472543:0x0c3154;
   int side=Mix(g==2?0xf6a12c:g==1?0x4aace2:0x65c5c4,0xffffdd,flash*.9);
   int stripe=Mix(g==2?0xffdb62:0xbaf4ff,0xffffff,flash);
   int belly=g==2?0xffefbe:0x88d7de;
   var mark=shoalMarks[g];int half=mark[0].Length/2;
   for(int u=-half;u<half;u++){
    int v=y+(int)Math.Round(u*slope+stroke*Math.Max(0,-u-2)*.23);
    for(int j=0;j<mark.Length;j++){
     char dot=mark[j][u+half];if(dot==' ')continue;
     int c=dot=='#'?ink:dot=='+'?side:dot=='*'?stripe:belly;
     Tint(x+dir*u,v+j-mark.Length/2,c,visible);
    }
    if(u==-half){
     int dy=(int)Math.Round(stroke),reach=2+g/2;
     for(int k=1;k<=reach;k++){
      int px=x+dir*(u-k),py=v+(int)Math.Round(k*(dy*.58-slope));
      Tint(px,py-k/2,side,visible);Tint(px,py+k/2,ink,visible);
     }
    }
   }
   if(g>0)Tint(x-dir,y+1+(stroke>0?1:0),ink,.72);
  }
 }

 // Anchored ribbons: the water displacement reaches the flexible tips
 // after the base. Each blade twists to expose its light and dark faces.
 void Seaweed(bool front){
  int count=Math.Max(3,w/154),depth=Math.Min(108,(int)(h*.37));
  for(int n=0;n<count;n++){
   int seed=n*1531+(front?141:507);
   double size=.58+.65*Rand(seed+773);
   int baseX=(int)((n+.08+Rand(seed+512)*.84)*w/count);
   int baseY=front?h-1:h-(int)(h*(.065+.036*Rand(seed+262)));
   double current=elapsed*1.48+baseX*.013;
   int blades=4+(int)(size*4);
   for(int b=0;b<blades;b++){
    double lean=(b-blades*.5)*.13,phase=current+b*.43+seed*.017;
    int length=(int)(depth*size*(.47+Rand(seed+b*97+9)*.74)*(front?1:.69)*(1-Math.Abs(lean)));
    int root=baseX+4*(b-blades/2),last=root;
    int dark=front?0x0d4444:0x146379;
    int leaf=front?(b%2==0?0x568824:0x22805c):0x23968d;
    int edge=front?(b%2==0?0xe5d45c:0x8bce68):0x72d5ab;
    double flow=.22*Math.Sin(current)+.085*Math.Sin(phase*1.7);
    for(int j=0;j<length;j++){
     double t=j/(double)length;
     double wave=Math.Sin(phase-t*5.3);
     int center=root+(int)Math.Round(j*(lean+flow*t+.15*wave));
     double face=Math.Sin(t*8.7+phase*.63);
     int radius=(int)((front?4.7:3.2)*Math.Sqrt(1-t)*(.39+.61*Math.Abs(face)));
     int left=Math.Min(last,center-radius),right=Math.Max(last,center+radius);
     for(int xx=left;xx<=right;xx++){
      int c=xx==left?dark:xx==right?edge:xx==center?Mix(leaf,edge,.48):leaf;
      if(face<0)c=Mix(c,dark,.32);
      if(radius==0)c=Mix(leaf,edge,t*.83);
      if(j<length*.24)c=Mix(c,dark,.58*(1-j/(length*.24)));
      Tint(xx,baseY-j,c,front?.98:.68);
     }
     last=center;
    }
   }
  }
 }
}
