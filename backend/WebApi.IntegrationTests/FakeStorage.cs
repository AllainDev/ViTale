using System.Collections.Concurrent;
using Application.Interfaces.Services;

namespace WebApi.IntegrationTests;

/// <summary>V08: kho R2 giả trong bộ nhớ — <see cref="Put"/> giả lập trình duyệt PUT lên URL ký sẵn.</summary>
public sealed class FakeStorage : IStorageService
{
    private readonly ConcurrentDictionary<string, byte[]> _objects = new();

    public bool IsConfigured => true;

    public void Put(string key, byte[] data) => _objects[key] = data;

    public bool Contains(string key) => _objects.ContainsKey(key);

    public Task<string?> UploadAsync(byte[] data, string key, string contentType, CancellationToken ct = default)
    {
        _objects[key] = data;
        return Task.FromResult<string?>(GetPublicUrl(key));
    }

    public Task<bool> DeleteAsync(string key, CancellationToken ct = default) =>
        Task.FromResult(_objects.TryRemove(key, out _));

    public string GetPublicUrl(string key) => $"https://cdn.test/{key}";

    public string GeneratePreSignedUrl(string key, string contentType, TimeSpan expiresIn) => $"https://fake-r2/{key}?sig=1";

    public Task<StorageObjectInfo?> GetObjectInfoAsync(string key, CancellationToken ct = default) =>
        Task.FromResult(_objects.TryGetValue(key, out var data) ? new StorageObjectInfo(data.LongLength, "model/gltf-binary") : null);

    public Task<byte[]> ReadHeadAsync(string key, int length, CancellationToken ct = default) =>
        Task.FromResult(_objects.TryGetValue(key, out var data) ? data.Take(length).ToArray() : Array.Empty<byte>());

    public Task<(long Bytes, long Objects)> GetUsageAsync(CancellationToken ct = default) =>
        Task.FromResult(((long)_objects.Values.Sum(v => v.Length), (long)_objects.Count));
}
