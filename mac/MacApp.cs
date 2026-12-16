using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using static SDL2.SDL;

partial class Strip {
 static Rectangle Clamp(Rectangle work,int side,int size)=>side switch {
  0=>new(work.Left,work.Top,work.Width,size),
  1=>new(work.Left,work.Bottom-size,work.Width,size),
  2=>new(work.Left,work.Top,size,work.Height),
  _=>new(work.Right-size,work.Top,size,work.Height)
 };
 void ApplyLayer()=>TopMost=world.alwaysOnTop;
 public static void Run(bool smoke){
  using var app=new Strip();
  using var timer=new Timer{Interval=800};
  if(smoke){
   timer.Tick+=(s,e)=>{timer.Stop();app.Snapshot();app.Close();};
   timer.Start();
  }
  app.ShowDialog();
 }
}
static class MacApp {
 public static string Data {get;private set;}
 static void Main(string[] args){
  bool test=Array.IndexOf(args,"--smoke")>=0;
  Data=test?Path.Combine(Path.GetTempPath(),"Dinoside-"+Guid.NewGuid()):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Dinoside");
  Directory.CreateDirectory(Data);
  SDL_SetMainReady();
  if(SDL_Init(SDL_INIT_VIDEO)!=0)throw new Exception(SDL_GetError());
  try{
   Strip.Run(test);
   if(test){
    var world=World.Recover(World.saveFile,960,148)??throw new Exception("Save round trip failed");
    if(Directory.GetFiles(Path.Combine(Data,"photos"),"*.png").Length==0)throw new Exception("Snapshot failed");
    using var journal=new Journal(world,null);
    using var options=new ViewerOptions(world);
    using(var b=journal.Render())b.Save(Path.Combine(Data,"journal.png"));
    using(var b=options.Render())b.Save(Path.Combine(Data,"options.png"));
    for(int i=0;i<8;i++){
     world.Choose(i);world.Step(1.0/30);world.Frame();
    }
    Console.WriteLine("PASS "+Data);
   }
  }finally{SDL_Quit();}
 }
}
