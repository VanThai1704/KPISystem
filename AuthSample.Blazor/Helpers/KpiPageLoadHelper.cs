using AuthSample.Blazor.Models;
using MudBlazor;

namespace AuthSample.Blazor.Helpers;

public static class KpiPageLoadHelper
{
    public static async Task<T?> TryLoadAsync<T>(string label, Func<Task<T>> loader, List<string> warnings)
    {
        try
        {
            return await loader();
        }
        catch (Exception ex)
        {
            warnings.Add(DescribeFetchError(label, ex));
            return default;
        }
    }

    public static string DescribeFetchError(string part, Exception ex)
    {
        if (ex.Message.Contains("403", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("401", StringComparison.OrdinalIgnoreCase))
            return $"Không tải được {part}: Không có quyền truy cập.";

        if (ex is HttpRequestException || ex.Message.Contains("Failed to fetch", StringComparison.OrdinalIgnoreCase))
            return $"Không tải được {part}: API chưa chạy hoặc mất kết nối (cần AuthSample.Api tại http://localhost:5002).";

        return $"Không tải được {part}: {ex.Message}";
    }

    public static void ShowWarnings(ISnackbar snackbar, IEnumerable<string> warnings)
    {
        var list = warnings.Where(w => !string.IsNullOrWhiteSpace(w)).Distinct().ToList();
        if (list.Count > 0)
            snackbar.Add(string.Join(" ", list), Severity.Warning);
    }

    public static async Task RunParallelLoadsAsync(params Func<Task>[] loaders)
    {
        if (loaders.Length == 0)
            return;
        await Task.WhenAll(loaders.Select(l => l()));
    }

    public static List<DepartmentDto> BuildDepartmentsFromNames(
        IEnumerable<string?> departmentNames,
        bool excludeDash = false)
    {
        var names = departmentNames.Where(n => !string.IsNullOrWhiteSpace(n));
        if (excludeDash)
            names = names.Where(n => n != "-");

        return names
            .Select(n => n!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => n)
            .Select(name => new DepartmentDto { Name = name })
            .ToList();
    }
}
