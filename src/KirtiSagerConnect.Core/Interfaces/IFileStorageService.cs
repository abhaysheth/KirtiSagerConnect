namespace KirtiSagerConnect.Core.Interfaces;
public record StoredImage(string Key, long Size);
public interface IFileStorageService
{
    Task<StoredImage> SaveImage(Stream input, CancellationToken ct);
    Stream Open(string key);
    IEnumerable<(string Key, DateTime LastWriteUtc)> Files();
    void Delete(string key);
}
