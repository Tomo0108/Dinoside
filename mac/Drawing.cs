using System;
using System.IO;
using SkiaSharp;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

namespace System.Drawing.Imaging {
 public enum PixelFormat { Format32bppArgb,Format32bppRgb }
 public enum ImageLockMode { ReadOnly,WriteOnly,ReadWrite }
 public enum ImageFormat { Png }
 public record BitmapData(IntPtr Scan0,int Stride);
}
namespace System.Drawing.Drawing2D {
 public enum InterpolationMode { NearestNeighbor,HighQualityBicubic }
 public enum PixelOffsetMode { Half }
 public enum SmoothingMode { None }
 public enum CompositingMode { SourceCopy }
}
namespace System.Drawing.Text { public enum TextRenderingHint { SingleBitPerPixelGridFit } }
namespace System.Drawing {
 public enum GraphicsUnit { Pixel }
 public enum StringFormatFlags { MeasureTrailingSpaces=1,NoWrap=2 }
 public class StringFormat {
  public static StringFormat GenericTypographic=new();
  public StringFormat Clone()=>new();
  public StringFormatFlags FormatFlags;
 }
 public record SolidBrush(Color Color);
 public static class Brushes { public static SolidBrush White=new(Color.White); }
 public sealed class Bitmap:IDisposable {
  internal readonly SKBitmap image;
  public int Width=>image.Width;
  public int Height=>image.Height;
  public PixelFormat PixelFormat {get;}
  public Bitmap(int width,int height,PixelFormat format=PixelFormat.Format32bppArgb) {
   PixelFormat=format;
   image=new SKBitmap(width,height,SKColorType.Bgra8888,format==PixelFormat.Format32bppRgb?SKAlphaType.Opaque:SKAlphaType.Premul);
   image.Erase(SKColors.Transparent);
  }
  public Bitmap(Bitmap original){image=original.image.Copy();PixelFormat=original.PixelFormat;}
  public Bitmap(string file):this(File.ReadAllBytes(file)){}
  Bitmap(byte[] bytes):this(new MemoryStream(bytes)){}
  public Bitmap(Stream stream){
   using var decoded=SKBitmap.Decode(stream)??throw new InvalidDataException("PNG");
   image=decoded.Copy(SKColorType.Bgra8888);
  }
  public Bitmap Clone(Rectangle rect,PixelFormat format){
   var copy=new Bitmap(rect.Width,rect.Height,format);
   using var g=Graphics.FromImage(copy);
   g.DrawImageUnscaled(this,-rect.X,-rect.Y);
   return copy;
  }
  public BitmapData LockBits(Rectangle area,ImageLockMode mode,PixelFormat format)=>
   new(image.GetPixels()+area.Y*image.RowBytes+area.X*4,image.RowBytes);
  public unsafe void UnlockBits(BitmapData data){
   // World writes 0x00RRGGBB. Skia's image copies also read the high byte.
   if(PixelFormat==PixelFormat.Format32bppRgb){
    var pixels=(uint*)image.GetPixels();
    for(int i=0;i<Width*Height;i++)pixels[i]|=0xff000000;
   }
   image.NotifyPixelsChanged();
  }
  public Color GetPixel(int x,int y)=>Color.FromArgb((int)(uint)image.GetPixel(x,y));
  public void SetPixel(int x,int y,Color c)=>image.SetPixel(x,y,new SKColor((uint)c.ToArgb()));
  public void Save(string file,ImageFormat format=ImageFormat.Png){
   using var png=image.Encode(SKEncodedImageFormat.Png,100);
   using var output=File.Create(file);
   png.SaveTo(output);
  }
  public void Dispose()=>image.Dispose();
 }
 public sealed class Font {
  static readonly System.Collections.Generic.Dictionary<int,Font> cache=new();
  public static Font Get(int which,int size){
   if(!cache.TryGetValue(which,out var result)) cache[which]=result=new Font(size);
   return result;
  }
  internal readonly SKFont face;
  internal readonly float baseline;
  Font(int size){
   var type=OperatingSystem.IsMacOS()?SKTypeface.FromFamilyName("Hiragino Sans"):SKFontManager.Default.MatchCharacter('恐');
   if(type==null||!type.ContainsGlyph('あ'))throw new InvalidOperationException("Japanese font unavailable");
   face=new SKFont(type,size){Edging=SKFontEdging.Antialias,Subpixel=false};
   baseline=(float)Math.Round(size*.88);
  }
 }
 public sealed class Graphics:IDisposable {
  readonly SKCanvas canvas;
  readonly SKPaint paint=new();
  public float DpiX=>96;
  public InterpolationMode InterpolationMode;
  public PixelOffsetMode PixelOffsetMode;
  public SmoothingMode SmoothingMode;
  public Text.TextRenderingHint TextRenderingHint;
  public CompositingMode CompositingMode;
  Graphics(Bitmap bitmap){if(bitmap!=null)canvas=new SKCanvas(bitmap.image);}
  public static Graphics FromImage(Bitmap b)=>new(b);
  public void Clear(Color c)=>canvas.Clear(new SKColor((uint)c.ToArgb()));
  public void FillRectangle(SolidBrush brush,int x,int y,int w,int h){
   paint.Color=new SKColor((uint)brush.Color.ToArgb());
   canvas.DrawRect(x,y,w,h,paint);
  }
  public SizeF MeasureString(string s,Font f,PointF origin,StringFormat format)=>new(f.face.MeasureText(s),f.face.Size);
  public void DrawString(string s,Font f,SolidBrush b,PointF origin,StringFormat format)=>DrawString(s,f,b,origin.X,origin.Y,format);
  public void DrawString(string s,Font f,SolidBrush b,float x,float y,StringFormat format){
   paint.Color=new SKColor((uint)b.Color.ToArgb());
   canvas.DrawText(s,x,y+f.baseline,SKTextAlign.Left,f.face,paint);
  }
  public void DrawImageUnscaled(Bitmap b,int x,int y)=>DrawImage(b,x,y,b.Width,b.Height);
  public void DrawImage(Bitmap b,int x,int y,int w,int h)=>DrawImage(b,new Rectangle(x,y,w,h));
  public void DrawImage(Bitmap b,Rectangle dest)=>DrawImage(b,dest,0,0,b.Width,b.Height,GraphicsUnit.Pixel);
  public void DrawImage(Bitmap b,Rectangle d,int x,int y,int w,int h,GraphicsUnit unit){
   using var src=SKImage.FromBitmap(b.image);
   var sampling=InterpolationMode==InterpolationMode.NearestNeighbor?new SKSamplingOptions(SKFilterMode.Nearest):new SKSamplingOptions(SKCubicResampler.Mitchell);
   canvas.DrawImage(src,SKRect.Create(x,y,w,h),SKRect.Create(d.X,d.Y,d.Width,d.Height),sampling);
  }
  public void Dispose(){paint.Dispose();canvas?.Dispose();}
 }
}
