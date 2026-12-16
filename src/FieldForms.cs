using System;
using System.Collections.Generic;

partial class World {
 // Slot numbers here refer to the art sheets, not the fossil table's kind ids.
 // The slot guard prevents a silhouette from being applied to a different rig.
 static readonly Dictionary<string,int> fieldForms=BuildForms();
 static Dictionary<string,int> BuildForms(){
  var map=new Dictionary<string,int>();
  Action<int,int,string> add=(slot,form,names)=>{
   foreach(string name in names.Split(' '))map.Add(slot+"/"+name,form);
  };
  add(0,1,"Kentrosaurus"); add(0,2,"Dacentrurus Lexovisaurus"); add(0,3,"Gigantspinosaurus");
  add(0,4,"Huayangosaurus Chungkingosaurus"); add(0,5,"Tuojiangosaurus"); add(0,6,"Miragaia");
  add(1,1,"Sauropelta"); add(1,2,"Edmontonia Panoplosaurus"); add(1,3,"Borealopelta");
  add(1,4,"Polacanthus Gastonia"); add(1,5,"Nodosaurus Struthiosaurus Europelta Hungarosaurus Niobrarasaurus");
  add(1,6,"Stegouros"); add(1,7,"Euoplocephalus Anodontosaurus"); add(1,8,"Zuul");
  add(2,1,"Styracosaurus Rubeosaurus"); add(2,2,"Centrosaurus Monoclonius"); add(2,3,"Einiosaurus");
  add(2,4,"Pachyrhinosaurus"); add(2,5,"Achelousaurus"); add(2,6,"Diabloceratops");
  add(2,7,"Chasmosaurus"); add(2,8,"Pentaceratops"); add(2,9,"Nasutoceratops");
  add(2,10,"Kosmoceratops"); add(2,11,"Sinoceratops"); add(2,12,"Regaliceratops");
  add(2,13,"Torosaurus"); add(2,14,"Albertaceratops"); add(2,15,"Triceratops_horridus");
  add(3,1,"Psittacosaurus"); add(3,2,"Leptoceratops Bagaceratops"); add(3,3,"Aquilops Liaoceratops");
  add(4,1,"Olorotitan"); add(4,2,"Tsintaosaurus"); add(4,3,"Parasaurolophus_cyrtocristatus");
  add(4,4,"Velafrons Arenysaurus Amurosaurus"); add(4,5,"Charonosaurus");
  add(5,1,"Ouranosaurus"); add(5,2,"Dryosaurus Dysalotosaurus"); add(5,3,"Iguanodon");
  add(5,4,"Camptosaurus Tenontosaurus"); add(5,5,"Altirhinus");
  add(6,1,"Heterodontosaurus"); add(6,2,"Tianyulong"); add(6,3,"Pegomastax");
  add(6,4,"Scutellosaurus Scelidosaurus Emausaurus"); add(6,5,"Hypsilophodon Agilisaurus");
  add(7,1,"Homalocephale Goyocephale Wannanosaurus"); add(7,2,"Pachycephalosaurus");
  add(7,3,"Stegoceras Prenocephale"); add(7,4,"Tylocephale");
  add(8,1,"Brachiosaurus"); add(8,2,"Giraffatitan");
  add(9,1,"Apatosaurus"); add(9,2,"Brontosaurus"); add(9,3,"Diplodocus"); add(9,4,"Dicraeosaurus");
  add(9,5,"Nigersaurus"); add(9,6,"Barosaurus Supersaurus");
  add(10,1,"Shunosaurus"); add(10,2,"Saltasaurus Neuquensaurus"); add(10,3,"Ampelosaurus");
  add(10,4,"Mamenchisaurus Omeisaurus"); add(10,5,"Argentinosaurus Patagotitan Dreadnoughtus Alamosaurus");
  add(10,6,"Camarasaurus"); add(9,7,"Brachytrachelopan");
  add(11,1,"Plateosaurus"); add(11,2,"Eoraptor Buriolestes"); add(11,3,"Massospondylus");
  add(12,1,"Tyrannosaurus_rex"); add(12,2,"Tarbosaurus"); add(12,3,"Alioramus");
  add(12,4,"Albertosaurus Gorgosaurus"); add(12,5,"Daspletosaurus"); add(12,6,"Nanuqsaurus");
  add(13,1,"Acrocanthosaurus"); add(13,2,"Concavenator"); add(13,3,"Giganotosaurus");
  add(13,4,"Carcharodontosaurus Mapusaurus Meraxes"); add(13,5,"Monolophosaurus");
  add(13,6,"Allosaurus_jimmadseni"); add(13,7,"Metriacanthosaurus");
  add(14,1,"Ichthyovenator"); add(14,2,"Irritator Angaturama"); add(14,3,"Spinosaurus_aegyptiacus");
  add(14,4,"Ceratosuchops Riparovenator");
  add(15,1,"Microraptor"); add(15,2,"Changyuraptor"); add(15,3,"Deinonychus");
  add(15,4,"Utahraptor Achillobator Dakotaraptor"); add(15,5,"Velociraptor"); add(15,6,"Sinornithosaurus");
  add(16,1,"Saurolophus Augustynolophus"); add(16,2,"Brachylophosaurus"); add(16,3,"Maiasaura");
  add(16,4,"Gryposaurus Kritosaurus"); add(16,5,"Prosaurolophus"); add(16,6,"Edmontosaurus_regalis");
  add(16,7,"Shantungosaurus");
  add(17,1,"Majungasaurus"); add(17,2,"Rajasaurus"); add(17,3,"Rugops Aucasaurus Abelisaurus Skorpiovenator Koleken");
  add(17,4,"Carnotaurus");
  add(18,1,"Therizinosaurus"); add(18,2,"Beipiaosaurus"); add(18,3,"Falcarius Jianchangosaurus");
  add(19,1,"Deinocheirus"); add(19,2,"Ornithomimus"); add(19,3,"Pelecanimimus"); add(19,4,"Struthiomimus");
  add(20,1,"Caudipteryx"); add(20,2,"Khaan Conchoraptor"); add(20,3,"Citipati");
  add(20,4,"Corythoraptor"); add(20,5,"Gigantoraptor Anzu"); add(20,6,"Rinchenia");
  add(21,1,"Longipteryx Longirostravis"); add(21,2,"Eopengornis Parapengornis Shanweiniao");
  add(22,1,"Anchiornis"); add(22,2,"Epidexipteryx"); add(22,3,"Caihong"); add(22,4,"Yi Ambopteryx");
  add(23,1,"Dilophosaurus"); add(23,2,"Ceratosaurus"); add(23,3,"Guanlong"); add(23,4,"Cryolophosaurus");
  add(23,5,"Yutyrannus"); add(23,6,"Sinosauropteryx"); add(23,7,"Coelophysis Megapnosaurus");
  add(23,8,"Proceratosaurus"); add(23,9,"Megalosaurus Torvosaurus"); add(23,10,"Compsognathus");
  add(24,1,"Herrerasaurus"); add(24,2,"Tawa Staurikosaurus");
  return map;
 }
 static int Form(int slot,string name){
  int form;
  string prefix=slot+"/";
  if(fieldForms.TryGetValue(prefix+name,out form))return form;
  int i=name.IndexOf('_');
  return i>0&&fieldForms.TryGetValue(prefix+name.Substring(0,i),out form)?form:0;
 }

 // Cache each species' marking stencil in local body coordinates.
 static sbyte[] CoatMarks(int n){
  var result=new sbyte[83*76];
  int pattern=(n>>5)%10,spacing=8+(n>>9)%7;
  for(int x=1;x<83;x++){
   double curve=40+Math.Sin(x*.084+(n%13)*.24)*4+Math.Max(0,47-x)*.28;
   double tilt=2.5*Math.Sin(x*.27+(n>>6)%13);
   for(int y=12;y<76;y++){
    double v=y-curve;
    double u=x+(n%37)+v*((n>>16)%9-4)*.071+Math.Sin(y*.22);
    double phase=(u+100*spacing)%spacing;
    double a=Math.Abs(phase-spacing*.5);
    double b=Math.Abs((v+tilt+99)%11-5.5);
    double d=a*a+b*b*.54;
    int value=0;
    switch(pattern){
     case 0:if(a<1.9-v*.065&&v<tilt+10)value=-48;break;
     case 1:if(Math.Abs(v+tilt*.45)<4)value=v+tilt*.45<-1?54:-48;break;
     case 2:if(d<8)value=d<2?43:-46;break;
     case 3:if(a+b*.57<3&&v<7)value=51;break;
     case 4:if(Math.Abs(v+tilt)<2||Math.Abs(v+tilt+9)<1.7)value=43;break;
     case 5:if(a<2.8&&v<8-a*3+tilt)value=-53;else if(a<1.6&&v<12&&v>7)value=50;break;
     case 6:if(d<3.6&&v<6)value=-57;else if(v>5&&v<8)value=41;break;
     case 7:if(v<2+tilt)value=a<2?-52:-23;else if(v<6+tilt)value=48;break;
     case 8:if(Math.Abs(v+a*1.7)<2.6)value=-54;else if(Math.Abs(v+a*1.7+5)<1.8)value=42;break;
     case 9:if(a<2.1&&x<42)value=-56;else if(d<4&&v<8)value=50;break;
    }
    double fade=Clamp((83-x)/10.0)*Clamp((22-v)/11)*Clamp((y-12)/9.0);
    result[y*83+x]=(sbyte)(value*fade);
   }
  }
  return result;
 }
 partial class Skin {
  // Draw structural features into the same local coordinates used for strides,
  // turns and neck movement. The ground line and leg joints never move.
  const int ink=0x261d28,bone=0xe7c480,rust=0xb74a27,amber=0xe18b39,slate=0x466271;
  int X(double x){return Math.Max(0,Math.Min(w-1,(int)Math.Round(x*(w-1)*.01)));}
  int Y(double y){return Math.Max(0,Math.Min(h-1,(int)Math.Round(y*(h-1)*.01)));}
  double Top(double x){
   int i=X(x),j=0;
   while(j<h&&data[j*w+i]==0)j++;
   return j*100.0/h;
  }
  // Use the same density of broken highlights as the scales on the source art.
  static double Grain(int x,int y){
   int a=unchecked((x*374761393+y*668265263));
   a=unchecked((a^(a>>13))*1274126177);
   return ((a^(a>>16))&255)/255.0;
  }
  void Detail(int i,int j,int c,double shade,double blend){
   int k=j*w+i;
   double noise=Grain(i/3,j/3)-.5;
   shade+=noise*.39+(Grain(i/6,j/6)-.5)*.24;
   c=shade>0?Mix(c,0xffedb1,Clamp(shade)):Mix(c,0x190f22,Clamp(-shade));
   data[k]=data[k]==0?c:Mix(data[k],c,Clamp(blend));
  }
  // Tapered horn, feather or quill with a stepped light edge and shaded root.
  void Blade(double x,double y,double ex,double ey,double radius,int pigment,double end=.06){
   double dx=ex-x,dy=ey-y,scale=h/(double)w;
   double sq=dx*dx+dy*dy*scale*scale;
   if(sq<.01)return;
   int xmin=X(Math.Min(x,ex)-radius),xmax=X(Math.Max(x,ex)+radius);
   int ymin=Y(Math.Min(y,ey)-radius/scale),ymax=Y(Math.Max(y,ey)+radius/scale);
   for(int j=ymin;j<=ymax;j++)for(int i=xmin;i<=xmax;i++){
    double u=i*100.0/(w-1)-x,v=j*100.0/(h-1)-y;
    double t=(u*dx+v*dy*scale*scale)/sq;
    if(t<0||t>1)continue;
    double side=(u*dy-v*dx)*scale/Math.Sqrt(sq);
    double curve=Math.Sin(t*Math.PI)*radius*(pigment==bone?.25:.43);
    double r=Math.Max(.34,radius*(1-t+t*end));
    side+=curve;
    double edge=r-Math.Abs(side);
    if(edge<0)continue;
    double z=side/r,groove=Math.Sin(12*z+2*t);
    double shade=.24*t-.23*z-.36*z*z+.105*groove-.32*(1-t)*(1-t);
    if(edge<.36||t>.984)shade=-.86;
    if(radius<1.15)shade+=.32;
    Detail(i,j,pigment,shade,.23+t*3.6);
   }
  }
  void ScaleSpot(double x,double y,double rx,double ry,int color){
   for(int j=Y(y-ry);j<=Y(y+ry);j++)for(int i=X(x-rx);i<=X(x+rx);i++){
    double dx=(i*100.0/(w-1)-x)/rx,dy=(j*100.0/(h-1)-y)/ry;
    double r=dx*dx+dy*dy;
    if(r>1)continue;
    double shade=-dy*.26-dx*.17-r*.48+.16+.09*Math.Cos(14*dx+6*dy);
    if(r>.79)shade=-.85;
    Detail(i,j,color,shade,.85-dy*.86);
   }
  }
  // Resample the upper contour between two landmarks, preserving scale detail.
  void Contour(double left,double right,double baseY,Func<double,double> lift){
   int bottom=Y(baseY);
   for(int x=X(left);x<=X(right);x++){
    int top=0;
    while(top<bottom&&data[top*w+x]==0)top++;
    if(top>=bottom-2)continue;
    int dest=Math.Max(0,Math.Min(bottom-2,top-(int)Math.Round(lift(x*100.0/w)*h*.01)));
    if(top==dest)continue;
    int step=dest<top?1:-1;
    for(int j=step==1?dest:top;j<bottom;j++){
     int y=step==1?j:bottom-1-(j-top);
     int sy=top+(int)Math.Round((y-dest)*(bottom-top)/(double)(bottom-dest));
     data[y*w+x]=y<dest?0:data[Math.Min(bottom-1,sy)*w+x];
    }
   }
  }
  void Arch(double center,double half,double amount,double baseY){
   Contour(center-half,center+half,baseY,x=>amount*(.5+.5*Math.Cos(Math.PI*(x-center)/half)));
  }
  void Row(double from,double to,int count,double height,double rake,int color,double radius){
   var tops=new double[count];
   double step=(to-from)/(count-1);
   for(int k=0;k<count;k++)tops[k]=Top(from+step*k);
   for(int k=0;k<count;k++){
    double x=from+k*step,y=tops[k];
    if(y>80)continue;
    double f=(.48+.52*Math.Sin(Math.PI*k/(count-1)))*(.81+.32*Grain(k,count));
    if(count>=18){
     double len=height*f;
     for(int b=0;b<4;b++){
      double u=x+b*step*.25;
      double drop=len*(.43+.59*Grain(k,b+12));
      Blade(u,y+4,u+rake*(.35+Grain(k,b+71)),Math.Max(.3,y-drop),1.14,color);
     }
     continue;
    }
    Blade(x,y+2,x+rake*f,Math.Max(0,y-height*f),radius*f,color);
   }
  }
  void Bands(double from,double to,int count,int color,double opacity){
   for(int i=X(from);i<=X(to);i++)for(int j=0;j<h;j++){
    int p=j*w+i,c=data[p];if(c==0)continue;
    double u=(i*100.0/w-from)/(to-from);
    double v=(j*100.0/h);
    double q=u*count+.015*v+.14*Math.Sin(v*.16);
    if(q-Math.Floor(q)<.44)data[p]=Mix(c,color,opacity);
   }
  }
  void TailFan(double x,double y,double spread,int color){
   for(int k=-5;k<=5;k++)Blade(x,y+k*.6,1+Math.Abs(k)*1.26,y+k*spread/5,1.45,k%2==0?color:Mix(color,ink,.45),.45);
  }
  // Curved, fluted crest with a dark outer lip. Keep the orbit clear.
  void Crest(double x,double y,double ex,double ey,double wide,double bow,int pigment){
   for(int i=X(ex-wide);i<=X(x+wide);i++)for(int j=0;j<=Y(Math.Max(y,ey)+wide*2+Math.Abs(bow));j++){
    double u=i*100.0/w,v=j*100.0/h;
    double t=(x-u)/(x-ex),q=Clamp(t);
    double axis=y+(ey-y)*q+4*q*(1-q)*bow;
    double thick=wide*(.82+.31*Math.Sin(q*3)-.30*q);
    double d=(v-axis)/thick;
    double cap=(t-q)*(x-ex)*1.8/thick;
    double r=d*d+cap*cap;
    if(r>1)continue;
    double light=.16-.71*r-.23*d+.17*Math.Sin(12*d+q*4)+.12*Math.Sin(q*42);
    Detail(i,j,pigment,r>.68?-.94:light,.47+q*2-.28*d);
   }
  }
  void Ceratopsian(int n){
   // Replace the paired brow horns without erasing the eye or the frill.
   if(n<=6||n==9||n==11||n==12||n==14||n==8||n==15){
    for(int x=X(78);x<w;x++)for(int y=0;y<Y(41);y++)
     if(y<Y(34+(x*100.0/w-78)*.72))data[y*w+x]=0;
    if(n<=5||n==11||n==12){
     Arch(92,5,-5,53);
     ScaleSpot(81,36,3.1,3.8,0x99643f);
    }
   }
   if(n==1||n==2||n==11||n==12)Blade(91,49,92,n==1?18:26,3.6,bone);
   if(n==3){
    Crest(95,41,90,49,5.5,-11,bone);
   }
   if(n==4||n==5){
    ScaleSpot(89,45,n==4?6:4,7,0xbb7d45);ScaleSpot(88,42,3,2.5,bone);
    Blade(61,13,54,0,2.7,bone);Blade(68,9,74,0,2.4,bone);
   }
   if(n==1||n==6||n==11||n==14){
    int count=n==1?6:n==11?7:2;
    for(int i=0;i<count;i++){
     double q=i/(count-1.0);
     Blade(56+10*q*q,32-25*q,n==11?44+15*q:33+16*q,Math.Max(.5,24-39*q),n==11?2:3.2,bone);
    }
   }
   if(n==6||n==14){
    Blade(82,37,95,n==6?21:9,3.4,bone);Blade(78,33,89,10,2.9,bone);
   }
   if(n==7||n==13){
    Arch(64,n==7?13:17,n==7?5:2,39);
    ScaleSpot(65,23,n==7?7:9,14,0x923c2e);ScaleSpot(65,23,4,9,0xe8a75c);
   }
   if(n==8||n==15){
    Blade(79,36,93,8,2.9,bone);Blade(83,40,99,n==8?9:15,3.8,bone);
    if(n==8)Blade(68,42,56,66,2.8,bone);
   }
   if(n==9){
    Crest(96,23,82,38,4.1,4,bone);
    Blade(78,34,90,18,2.6,bone);
   }
   if(n==10||n==12)for(int k=0;k<6;k++){
    double x=55+3.7*k,y=5+.085*(x-66)*(x-66);
    Blade(x,y,x+(n==10?5:-5),n==10?y+11:0,1.95,bone);
   }
   if(n==2||n==3)Blade(61,12,n==3?42:51,0,3.3,bone);
  }
  void FieldProfile(int id,int n){
   if(n==0)return;
   switch(id){
   case 0:
    if(n!=6)Arch(48,38,n==4?-18:n==5?-9:-24,54);
    if(n==1||n==2||n==5)Row(16,n==5?70:46,n==1?6:n==2?5:10,n==1?29:20,-12,bone,n==5?3.4:2.3);
    if(n==3||n==4||n==1)Blade(69,52,n==3?38:52,n==3?26:33,n==3?5:3,bone);
    if(n==4)Row(27,73,9,10,-2,amber,2.7);
    if(n==6)Arch(79,20,11,61);
    break;
   case 1:
    if(n<=6){
     for(int i=0;i<X(14);i++)for(int j=0;j<h;j++)data[j*w+i]=0;
     Blade(18,51,0,55,3.3,0x8e6543);
    }
    if(n<=4||n==8){
     int count=n==1?4:n==3?2:3;
     for(int k=0;k<count;k++)Blade(78-k*7,39+k*2,59-k*6,n==1?5+7*k:n==2?24+9*k:13+12*k,3.2,bone);
     if(n==1)Row(31,47,4,17,-12,bone,2.7);
     if(n==2)Blade(79,38,93,20,3.6,bone);
     if(n==3)Arch(51,30,-6,43);
    }
    if(n==4||n==8)Row(15,49,6,16,-9,bone,2.7);
    if(n==5)Arch(54,38,-8,55);
    if(n==6)for(int k=0;k<5;k++)Blade(5+k*3,53,1+k*3,40+k,2.6,amber);
    if(n==7)ScaleSpot(8,51,7.7,12,0x8c6940);
    break;
   case 2:Ceratopsian(n);break;
   case 3:
    Arch(74,12,n==2?-12:-18,38);
    if(n==1){Row(9,42,19,15,-8,0x61312a,.82);Blade(86,44,76,55,2.6,bone);}
    if(n==3)Blade(94,38,98,24,2.4,amber);
    break;
   case 4:
    for(int x=X(60);x<X(96);x++)for(int y=0;y<Y(17);y++)data[y*w+x]=0;
    if(n==1)Crest(88,17,66,8,8,0,rust);
    if(n==2)Crest(88,16,82,5,7,-1,0xc07436);
    if(n==3)Crest(89,17,74,15,5.2,-9,rust);
    if(n==4)Crest(88,16,80,11,8,-1,amber);
    if(n==5)Crest(89,17,53,14,4.6,-10,rust);
    break;
   case 5:
    if(n==1){Arch(52,32,18,49);Row(32,69,13,4,-1,amber,1.1);}
    if(n==2)Arch(56,29,-10,53);
    if(n==3){Arch(58,25,5,48);Blade(82,55,93,37,2.1,bone);}
    if(n==4)Arch(39,27,8,55);
    if(n==5)ScaleSpot(93,9,5,6,amber);
    break;
   case 6:
    if(n==1||n==3)Blade(94,14,95,25,1.6,bone);
    if(n==2||n==3)Row(n==2?9:40,78,32,n==2?19:13,-8,0x9c5126,1);
    if(n==4)Row(14,74,12,8,-4,0x94755a,2.6);
    if(n==5)Arch(56,26,5,44);
    break;
   case 7:
    Arch(83,14,n==1?-9:n==3?-6:-3,23);
    if(n==2)for(int k=0;k<4;k++)Blade(76,10+k*4,63+k,5+k*6,2,bone);
    if(n==4)ScaleSpot(79,9,7.3,9,0xe1be8c);
    break;
   case 8:Arch(n==1?63:72,22,n==1?9:5,61);if(n==2)Bands(64,91,6,0x4c3138,.36);break;
   case 9:
    if(n<=2)Arch(68,26,n==1?13:8,55);
    if(n==3||n==4)Row(22,74,n==3?19:11,n==3?6:15,-2,0x9a7950,n==3?1.1:2);
    if(n==5)Arch(95,5,3,11);
    if(n==6)Arch(59,22,-6,58);
    if(n==7)Arch(72,17,10,51);
    break;
   case 10:
    if(n==1){ScaleSpot(6,77,5.7,7.4,0x9b652b);Blade(8,77,2,63,2.3,bone);}
    if(n==2||n==3){
     Row(24,69,n==2?12:8,n==2?7:13,-4,0xb88b5c,2.9);
     for(int k=0;k<9;k++){double x=24+5*k;ScaleSpot(x,Top(x)+11,2.2,3.6,0xaa713d);}
    }
    if(n>=4)Arch(n==4?66:n==6?72:51,n==4?18:25,n==4?-6:n==5?11:n==6?8:4,59);
    break;
   case 11:Arch(n==3?68:49,26,n==1?6:n==2?-7:4,52);break;
   case 12:
    if(n==1||n==2||n==5)Arch(n==1?54:n==2?46:68,26,n==1?8:5,45);
    if(n==3){Arch(89,12,-5,18);Row(86,97,5,6,-1,amber,1.3);}
    if(n==4)Arch(58,28,-5,40);
    if(n==6)Row(25,78,31,9,-6,0x79563c,1.6);
    break;
   case 13:
    if(n!=6)Arch(91,8,-5,14);
    if(n==1)Arch(52,35,12,40);
    if(n==2)Arch(43,12,17,37);
    if(n==3)Arch(62,21,6,43);
    if(n==4)Arch(51,23,5,41);
    if(n==5)Crest(96,7,84,6,4.8,-2,rust);
    if(n==6)Blade(87,10,82,0,2.9,amber);
    if(n==7)Arch(56,19,10,40);
    break;
   case 14:
    if(n==1)Arch(46,9,-19,36);
    if(n==2||n==4){Arch(45,24,-22,35);Blade(80,23,76,n==2?10:16,3,amber);}
    if(n==3){Arch(22,15,12,49);Arch(44,10,-8,35);Arch(62,9,6,35);}
    break;
   case 15:
    if(n==1||n==2){TailFan(29,34,n==1?8:13,0x243d52);Bands(4,43,4,0x202036,.55);}
    if(n==3)Arch(57,24,7,46);
    if(n==4){Arch(58,31,11,48);Arch(87,9,3,20);}
    if(n==5)Arch(78,9,-7,28);
    if(n==6)Row(24,81,24,11,-8,0x814628,1.5);
    break;
   case 16:
    if(n==1)Crest(85,9,64,2,3.1,-1,rust);
    if(n==2)Blade(86,7,69,6,2.8,amber,.88);
    if(n==3)ScaleSpot(84,6,5,5.5,rust);
    if(n==4)Arch(94,6,6,19);
    if(n==5)Blade(90,10,86,0,3.4,rust);
    if(n==6)ScaleSpot(87,4,6,4.5,rust);
    if(n==7)Arch(58,23,5,39);
    break;
   case 17:
    if(n==4){Blade(90,14,81,0,2.7,bone);Blade(94,14,99,0,2.6,bone);}
    else{
     for(int i=X(83);i<w;i++)for(int j=0;j<Y(10);j++)data[j*w+i]=0;
     if(n==1)ScaleSpot(91,10,3.5,5.1,0xa16043);
     if(n==2)Blade(90,12,89,1,3.6,bone,.4);
     if(n==3)Arch(91,9,3,19);
    }
    break;
   case 18:
    if(n==1)Arch(62,23,7,53);
    if(n==2)Row(12,74,26,17,-7,0x8a5539,1.7);
    if(n==3)Arch(55,24,-11,49);
    break;
   case 19:
    if(n==1){
     Arch(57,29,28,48);Row(36,75,22,4,-3,0x7e4736,1.7);
     TailFan(20,46,10,0x74503c);Crest(97,7,90,8,2,0,0x95603c);
    }
    if(n==2||n==4)for(int k=0;k<7;k++)Blade(72-k*.7,42+k,44+k,k*2+49,2.4,n==2?slate:amber,.4);
    if(n==2)Row(26,52,15,4,-5,0x93562f,1.5);
    if(n==3)ScaleSpot(88,13,3.5,6.3,0xb8693c);
    if(n==4)Row(25,65,25,7,-4,0x87553b,1.1);
    break;
   case 20:
    if(n<=2||n==5)for(int x=X(85);x<w;x++)for(int y=0;y<Y(12);y++)data[y*w+x]=0;
    if(n==1){Crest(98,13,90,13,3,-1,0x815636);TailFan(27,62,14,0xc66231);Bands(1,29,4,ink,.64);}
    if(n==2)Crest(96,13,90,13,3.5,-1,0x815636);
    if(n==3)Crest(96,11,90,10,7,-1,rust);
    if(n==4)Crest(94,10,82,4,7,0,0x427379);
    if(n==5){Arch(56,26,9,61);ScaleSpot(94,12,5,4,rust);}
    if(n==6)ScaleSpot(89,8,6,8,amber);
    break;
   case 21:
    if(n==1)Blade(92,35,100,35,2.3,amber);
    if(n==2)TailFan(29,71,13,slate);
    break;
   case 22:
    if(n==1){Row(81,89,18,6,-8,rust,.9);Bands(3,70,8,ink,.51);}
    if(n==2)for(int k=0;k<4;k++)Blade(38,42+k,0,34+k*10,1.3,k%2==0?amber:slate,.6);
    if(n==3){Row(68,87,10,7,-6,0x367a77,1.8);TailFan(26,48,8,slate);}
    if(n==4)for(int k=0;k<11;k++)Blade(71,38+k,42+k,50+k*1.4,1.7,0x805448,.85);
    break;
   case 23:
    if(n<=4||n==8)Arch(87,12,-10,22);
    if(n==1){Crest(94,8,82,6,4,-3,amber);Crest(93,9,80,7,4,-3,rust);}
    if(n==2){Blade(94,14,93,1,2.5,bone);Row(27,69,14,5,-1,0x92553c,1.2);}
    if(n==3)Crest(92,10,73,5,5,-2,rust);
    if(n==4)Crest(84,9,78,5,6,-1,amber);
    if(n==5)Row(21,83,33,12,-8,0x856552,1.7);
    if(n==6){Row(10,78,32,8,-6,0xc85e27,1.7);Bands(1,44,7,0xffde94,.71);}
    if(n==7||n==10)Arch(54,23,n==7?-8:-4,44);
    if(n==8)Blade(91,12,87,1,3.4,rust);
    if(n==9)Arch(57,25,9,44);
    break;
   case 24:Arch(57,26,n==1?8:-5,44);break;
   }
  }
 }
}

