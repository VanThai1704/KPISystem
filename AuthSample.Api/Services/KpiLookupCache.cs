using Microsoft.Extensions.Caching.Memory;

namespace AuthSample.Api.Services;

/// <summary>Cache ngắn hạn cho dữ liệu tra cứu (kỳ, phòng ban, mẫu phiếu).</summary>
public sealed class KpiLookupCache(IMemoryCache cache)
{
    private static readonly TimeSpan LookupTtl = TimeSpan.FromMinutes(3);

    /// <summary>Key danh sách phòng ban — dùng chung để load và invalidate khi CRUD phòng ban.</summary>
    public const string DepartmentsAllKey = "departments:all";

    public async Task<T> GetOrLoadAsync<T>(string key, Func<Task<T>> loader)
    {
        if (cache.TryGetValue(key, out T? cached) && cached is not null)
            return cached;

        var value = await loader();
        cache.Set(key, value, LookupTtl);
        return value;
    }

    /// <summary>Xóa một mục cache (gọi sau khi dữ liệu nguồn thay đổi để tránh hiển thị dữ liệu cũ).</summary>
    public void Remove(string key) => cache.Remove(key);
}
