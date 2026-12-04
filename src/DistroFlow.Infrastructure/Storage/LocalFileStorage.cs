using DistroFlow.Application.Interfaces.Storage;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DistroFlow.Infrastructure.Storage;

public sealed class LocalFileStorage : IFileStorage
{
    public const string UrlPath = "/media";

    public LocalFileStorage(IOptions<FileStorageOptions> options, IHostEnvironment environment)
    {
        RootPath = Path.Combine(environment.ContentRootPath, options.Value.RootPath);
        Directory.CreateDirectory(RootPath);
    }

    public string RootPath { get; }

    public async Task<string> SaveAsync(byte[] content, string extension, CancellationToken cancellationToken = default)
    {
        // Random v4, not v7: a v7 GUID starts with a timestamp, so names would be partly guessable.
        var key = $"{Guid.NewGuid():N}{extension}";
        await File.WriteAllBytesAsync(Path.Combine(RootPath, key), content, cancellationToken);
        return key;
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        File.Delete(Path.Combine(RootPath, Path.GetFileName(key)));
        return Task.CompletedTask;
    }

    public string GetUrl(string key) => $"{UrlPath}/{key}";
}
