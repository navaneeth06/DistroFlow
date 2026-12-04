namespace DistroFlow.Application.Interfaces.Storage;

// Local disk today; an S3 or Azure Blob version can replace it without touching the services.
public interface IFileStorage
{
    // Returns the key the file was stored under.
    Task<string> SaveAsync(byte[] content, string extension, CancellationToken cancellationToken = default);

    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    string GetUrl(string key);
}
