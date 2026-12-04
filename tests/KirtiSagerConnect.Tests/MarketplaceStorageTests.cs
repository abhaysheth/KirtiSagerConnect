using System.Text;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using SkiaSharp;

namespace KirtiSagerConnect.Tests;
public class MarketplaceStorageTests
{
    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public async Task AcceptedFormatsAreReencodedWithoutSourceMetadata(SKEncodedImageFormat format)
    {
        var root=Path.Combine(Path.GetTempPath(),"ksc-marketplace-tests",Guid.NewGuid().ToString("N"));
        var storage=new LocalFileStorageService(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Marketplace:StorageRoot",root}}).Build());
        using var bitmap=new SKBitmap(12,12);bitmap.Erase(SKColors.Green);
        using var image=SKImage.FromBitmap(bitmap);using var encoded=image.Encode(format,90);
        // Trailing source metadata is not retained in the newly encoded pixel-only output.
        var bytes=encoded.ToArray().Concat(Encoding.ASCII.GetBytes("GPS-private-source-marker")).ToArray();
        using var input=new MemoryStream(bytes);var saved=await storage.SaveImage(input,default);
        using(var output=storage.Open(saved.Key)){using var copy=new MemoryStream();await output.CopyToAsync(copy);Assert.DoesNotContain("GPS-private-source-marker",Encoding.ASCII.GetString(copy.ToArray()));}
        Assert.Throws<AppException>(()=>storage.Open("../outside.jpg"));
        storage.Delete(saved.Key);Assert.Empty(storage.Files());Directory.Delete(root);
    }
}
