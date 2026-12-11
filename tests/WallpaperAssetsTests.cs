using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Niguang;
class WallpaperAssetsTests {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Reject(byte[] bytes){try{WallpaperAssets.Normalize(bytes);}catch{ return;}throw new Exception("Invalid image accepted");}
    static int Main(){try{var data=new string('A',3*1024*1024);Check(Json.Read<Command>(Json.Write(new Command{Action="set_physical_screen",WallpaperBase64=data})).WallpaperBase64.Length==data.Length,"Large local image JSON round-trip");Reject(new byte[0]);Reject(new byte[]{1,2,3});Reject(new byte[64*1024*1024+1]);using(var bitmap=new Bitmap(4200,2100))using(var source=new MemoryStream()){
        using(var graphics=Graphics.FromImage(bitmap)){graphics.Clear(Color.FromArgb(24,39,65));graphics.FillRectangle(Brushes.SteelBlue,0,0,2100,2100);}bitmap.Save(source,ImageFormat.Jpeg);var normalized=WallpaperAssets.Normalize(source.ToArray());using(var result=Image.FromStream(new MemoryStream(normalized))){Check(result.Width==3840&&result.Height==1920,"Normalize preserves aspect and caps dimension");Check(result.RawFormat.Guid==ImageFormat.Jpeg.Guid,"Normalize emits JPEG");}File.WriteAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"wallpaper-test-fixture.png"),normalized);
    }using(var noisy=new Bitmap(3000,2200,PixelFormat.Format24bppRgb))using(var raw=new MemoryStream()){
        var pixels=noisy.LockBits(new Rectangle(0,0,noisy.Width,noisy.Height),ImageLockMode.WriteOnly,PixelFormat.Format24bppRgb);try{var noise=new byte[Math.Abs(pixels.Stride)*pixels.Height];new Random(17).NextBytes(noise);System.Runtime.InteropServices.Marshal.Copy(noise,0,pixels.Scan0,noise.Length);}finally{noisy.UnlockBits(pixels);}noisy.Save(raw,ImageFormat.Png);Check(raw.Length>16*1024*1024,"Large image fixture exceeds old limit");var small=WallpaperAssets.Normalize(raw.ToArray());Check(small.Length<raw.Length,"Large source automatically compressed");Check(Json.Read<Command>(Json.Write(new Command{WallpaperBase64=Convert.ToBase64String(small)})).WallpaperBase64!=null,"Compressed image fits local transfer");
    }Console.WriteLine("PASS: wallpaper validation, >16 MB source, canonical JPEG, size bound, aspect ratio and large JSON");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
