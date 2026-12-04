using KirtiSagerConnect.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using SkiaSharp;

namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class LocalFileStorageService : IFileStorageService
{
    public const int MaxBytes=5*1024*1024;
    readonly string root;
    public LocalFileStorageService(IConfiguration configuration)
    {
        root=Path.GetFullPath(configuration["Marketplace:StorageRoot"] ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KirtisagarConnect","private-marketplace"));
        Directory.CreateDirectory(root);
    }
    string PathFor(string key)
    {
        if(key.Length!=36 || !key.EndsWith(".jpg",StringComparison.Ordinal) || !Guid.TryParseExact(key[..32],"N",out _))
            throw MarketplaceService.Invalid("Invalid image key.");
        return Path.Combine(root,key);
    }
    public async Task<StoredImage> SaveImage(Stream input,CancellationToken ct)
    {
        using var buffer=new MemoryStream();
        var chunk=new byte[81920]; int read;
        while((read=await input.ReadAsync(chunk,ct))>0) {
            if(buffer.Length+read>MaxBytes) throw MarketplaceService.Invalid("Images must be 5 MB or smaller.");
            buffer.Write(chunk,0,read);
        }
        using var data=SKData.CreateCopy(buffer.ToArray());
        using var codec=SKCodec.Create(data);
        if(codec==null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            throw MarketplaceService.Invalid("Choose a JPEG, PNG or WebP image. Convert HEIC photos to JPEG first.");
        var info=codec.Info;
        if(info.Width<1 || info.Height<1 || info.Width>10000 || info.Height>10000 || (long)info.Width*info.Height>20000000 || codec.FrameCount>1)
            throw MarketplaceService.Invalid("Choose a still image up to 20 megapixels.");
        using var bitmap=new SKBitmap(new SKImageInfo(info.Width,info.Height,SKColorType.Rgba8888,SKAlphaType.Premul));
        if(codec.GetPixels(bitmap.Info,bitmap.GetPixels())!=SKCodecResult.Success)
            throw MarketplaceService.Invalid("The image is damaged or incomplete.");
        // Draw decoded pixels into a fresh surface. No source EXIF, GPS or other metadata is copied.
        // Apply EXIF orientation before stripping metadata, including mirrored phone photographs.
        bool swap=(int)codec.EncodedOrigin>=5;
        int width=swap?info.Height:info.Width,height=swap?info.Width:info.Height;
        float scale=Math.Min(1f,2000f/Math.Max(width,height));
        using var surface=SKSurface.Create(new SKImageInfo(Math.Max(1,(int)(width*scale)),Math.Max(1,(int)(height*scale))));
        var canvas=surface.Canvas; canvas.Clear(SKColors.White); canvas.Scale(scale);
        switch((int)codec.EncodedOrigin) {
            case 2: canvas.Translate(width,0); canvas.Scale(-1,1); break;
            case 3: canvas.Translate(width,height); canvas.RotateDegrees(180); break;
            case 4: canvas.Translate(0,height); canvas.Scale(1,-1); break;
            case 5: canvas.RotateDegrees(90); canvas.Scale(1,-1); break;
            case 6: canvas.Translate(width,0); canvas.RotateDegrees(90); break;
            case 7: canvas.Translate(width,height); canvas.RotateDegrees(90); canvas.Scale(-1,1); break;
            case 8: canvas.Translate(0,height); canvas.RotateDegrees(-90); break;
        }
        canvas.DrawBitmap(bitmap,0,0,new SKSamplingOptions(SKFilterMode.Linear));
        using var image=surface.Snapshot();
        using var encoded=image.Encode(SKEncodedImageFormat.Jpeg,85);
        var key=Guid.NewGuid().ToString("N")+".jpg";
        await File.WriteAllBytesAsync(PathFor(key),encoded.ToArray(),ct);
        return new(key,encoded.Size);
    }
    public Stream Open(string key)=>File.OpenRead(PathFor(key));
    public IEnumerable<(string Key,DateTime LastWriteUtc)> Files()=>Directory.EnumerateFiles(root,"*.jpg").Select(p=>(Path.GetFileName(p),File.GetLastWriteTimeUtc(p)));
    public void Delete(string key)=>File.Delete(PathFor(key));
}
