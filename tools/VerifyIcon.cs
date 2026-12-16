using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Collections.Generic;
class VerifyIcon {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadLibraryEx(string path,IntPtr h,uint flags);
 delegate bool Callback(IntPtr m,IntPtr t,IntPtr name,IntPtr p);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool EnumResourceNames(IntPtr m,IntPtr t,Callback cb,IntPtr p);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindResource(IntPtr m,IntPtr n,IntPtr t);
 [DllImport("kernel32.dll")]static extern IntPtr LoadResource(IntPtr m,IntPtr h);
 [DllImport("kernel32.dll")]static extern IntPtr LockResource(IntPtr h);
 [DllImport("kernel32.dll")]static extern int SizeofResource(IntPtr m,IntPtr h);
 [DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr m);
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Info{public IntPtr icon;public int index,attributes;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string name;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string type;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SHGetFileInfo(string path,int attrs,out Info info,int size,uint flags);
 [DllImport("comctl32.dll")]static extern IntPtr ImageList_GetIcon(IntPtr list,int i,int flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int PrivateExtractIcons(string file,int index,int w,int h,out IntPtr icon,out uint id,uint n,uint flags);
 static byte[] Resource(IntPtr m,IntPtr name,int type){
  var r=FindResource(m,name,(IntPtr)type);
  var b=new byte[SizeofResource(m,r)];Marshal.Copy(LockResource(LoadResource(m,r)),b,0,b.Length);return b;
 }
 [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IImageFactory { [PreserveSig]int GetImage(Size size,uint flags,out IntPtr bmp); }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IImageFactory obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr handle);
 static void Explorer(string path){
  Guid iid=typeof(IImageFactory).GUID;IImageFactory factory;
  Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(path,IntPtr.Zero,ref iid,out factory));
  foreach(int n in new[]{48,256}){
   IntPtr bmp;
   Marshal.ThrowExceptionForHR(factory.GetImage(new Size(n,n),4,out bmp));
   using(var result=Bitmap.FromHbitmap(bmp)){
    result.Save(dest+"explorer-"+n+".png");
    IntPtr orig;uint id;PrivateExtractIcons(ico,0,n,n,out orig,out id,1,0);
    using(var expected=Icon.FromHandle(orig).ToBitmap()){
     int diff=0;
     if(result.Size==expected.Size){
      for(int x=0;x<n;x++)for(int y=0;y<n;y++){
       var c=expected.GetPixel(x,y);
       if(c.A==255&&result.GetPixel(x,y).ToArgb()!=c.ToArgb())diff++;
      }
     }
     Check("Explorer "+result.Width+"px, opaque RGB pixels different "+diff,result.Size==expected.Size&&diff==0);
    }
    DestroyIcon(orig);
   }
   DeleteObject(bmp);
  }
  Marshal.ReleaseComObject(factory);
 }
 static string dest="tests/output/";
 static int failures;
 static void Check(string label,bool ok){Console.WriteLine((ok?"PASS ":"FAIL ")+label);if(!ok)failures++;}
 static string Hash(byte[] bytes){return BitConverter.ToString(SHA256.Create().ComputeHash(bytes)).Replace("-","");}
 static string ico=Path.GetFullPath("art/Dinoside.ico");
 static void Compare(string label,IntPtr h,bool release){
  if(h==IntPtr.Zero){Check(label+" (no handle)",false);return;}
  using(var got=Icon.FromHandle(h).ToBitmap()){
   int n=got.Width;
   got.Save(dest+label+".png");
   IntPtr orig;uint id;PrivateExtractIcons(ico,0,n,n,out orig,out id,1,0);
   using(var expected=Icon.FromHandle(orig).ToBitmap()){
    int diff=0;
    for(int x=0;x<n;x++)for(int y=0;y<n;y++)if(got.GetPixel(x,y)!=expected.GetPixel(x,y))diff++;
    Check(label+" "+n+"px, pixels different "+diff,diff==0);
   }
   DestroyIcon(orig);
  }
  if(release)DestroyIcon(h);
 }
 [STAThread]static int Main(){
  try{
   Directory.CreateDirectory(dest);
   string exe=Path.GetFullPath("Dinoside.exe");
   var data=File.ReadAllBytes(ico);
   Console.WriteLine(exe+" SHA256 "+Hash(File.ReadAllBytes(exe)));
   Console.WriteLine(ico+" SHA256 "+Hash(data));
   var lib=LoadLibraryEx(exe,IntPtr.Zero,2);
   int groups=0;
   EnumResourceNames(lib,(IntPtr)14,delegate(IntPtr m,IntPtr t,IntPtr name,IntPtr p){
    groups++;
    var g=Resource(lib,name,14);int cnt=BitConverter.ToUInt16(g,4);
    Check("native group "+name+" entries "+cnt,cnt==BitConverter.ToUInt16(data,4));
    for(int i=0;i<cnt;i++){
     int j=6+i*16,k=6+i*14,id=BitConverter.ToUInt16(g,k+12);
     var raw=Resource(lib,(IntPtr)id,3);
     int offset=BitConverter.ToInt32(data,j+12),size=BitConverter.ToInt32(data,j+8);
     Check("native "+(data[j]==0?256:data[j])+"px "+raw.Length+" bytes",
       data.Skip(j).Take(12).SequenceEqual(g.Skip(k).Take(12))&&raw.SequenceEqual(data.Skip(offset).Take(size)));
    }
    return true;
   },IntPtr.Zero);FreeLibrary(lib);Check("one native group",groups==1);
   var asm=Assembly.LoadFrom(exe);
   using(var stream=asm.GetManifestResourceStream("Dinoside.ico"))using(var ms=new MemoryStream()){
    stream.CopyTo(ms);Check("WinForms embedded ICO "+Hash(ms.ToArray()),ms.ToArray().SequenceEqual(data));
   }
   foreach(int small in new[]{0,1}){
    Info f;
    var list=SHGetFileInfo(exe,0,out f,Marshal.SizeOf(typeof(Info)),(uint)(0x4000|0x100|small));
    Compare("shell-"+small,f.icon,true);
    Compare("cache-"+small,ImageList_GetIcon(list,f.index,1),true);
   }
   Explorer(exe);
   IntPtr big;uint idx;PrivateExtractIcons(exe,0,256,256,out big,out idx,1,0);Compare("exe-icon",big,true);
   var type=asm.GetType("Strip");
   type.GetMethod("ConfigureDpi",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
   using(var form=(Form)Activator.CreateInstance(type,BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{true},null)){
    foreach(int v in new[]{0,1})Compare("window-"+v,SendMessage(form.Handle,0x7f,(IntPtr)v,IntPtr.Zero),false);
   }
   return failures;
  }catch(Exception ex){Console.WriteLine(ex);return 99;}
 }
}
