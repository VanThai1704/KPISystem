using AuthSample.Blazor.Models;
using System.Net.Http.Json;

namespace AuthSample.Blazor.Services;

public interface IEvaluationApiService
{
    Task<List<EvaluationPeriodDto>> GetPeriodsAsync(string? periodType = null, bool includeExpired = false);
    Task<List<FormTemplateDto>> GetTemplatesAsync();
    Task<(EvaluationDto? Data, string? ErrorMessage)> CreateEvaluationAsync(CreateEvaluationDto dto);
    Task<EvaluationDto?> GetMyEvaluationAsync(int periodId, int templateId);
    Task<EvaluationDto?> GetEvaluationAsync(int id);
    Task<(EvaluationWorkflowDto? Data, string? ErrorMessage)> GetEvaluationWorkflowAsync(int id);
    Task<PagedResultDto<EvaluationListDto>> GetEvaluationsPageAsync(int page, int pageSize, string? status = null, string? search = null, int? departmentId = null, int? periodId = null, int? templateId = null);
    Task<(bool Success, string? ErrorMessage)> RejectEvaluationAsync(int id, string? reason = null);
    Task<List<EvaluationListDto>> GetPendingEvaluationsAsync();
    Task<List<EvaluationListDto>> GetMyCreatedEvaluationsAsync();
    Task<List<DepartmentDto>> GetDepartmentsAsync();
    Task<(bool Success, string? ErrorMessage)> SubmitScoresAsync(int id, List<SubmitScoreDto> scores);
    Task<(bool Success, string? ErrorMessage)> SaveScoresDraftAsync(int id, List<SubmitScoreDto> scores);
    Task<(bool Success, string? ErrorMessage)> SubmitFreeTextAsync(int id, List<SubmitFreeTextDto> fields);
    Task<(decimal? TotalScore, string? ErrorMessage)> CalculateTotalScoreAsync(int id);
    Task<bool> DeleteEvaluationAsync(int id);

    // --- Admin Template Management ---
    Task<List<AdminFormTemplateDto>> GetAdminTemplatesAsync();
    Task<AdminFormTemplateDto?> GetAdminTemplateDetailsAsync(int id);
    Task<List<WorkflowTemplateDto>> GetWorkflowTemplatesAsync();
    Task<(bool Success, string? ErrorMessage)> SaveAdminTemplateAsync(AdminFormTemplateDto dto);
    Task<(bool Success, string? ErrorMessage)> DeleteAdminTemplateAsync(int id);
    Task<(bool Success, int? ClonedId, string? ErrorMessage)> CloneAdminTemplateAsync(int sourceId);
    Task<(bool Success, ExcelImportResponseDto? Response, string? ErrorMessage)> ImportTemplateFromExcelAsync(Stream fileStream, string fileName);
}

public class EvaluationApiService : IEvaluationApiService
{
    private readonly HttpClient _httpClient;

    public EvaluationApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<EvaluationPeriodDto>> GetPeriodsAsync(string? periodType = null, bool includeExpired = false)
    {
        var qs = new List<string>();
        if (!string.IsNullOrEmpty(periodType))
            qs.Add($"periodType={Uri.EscapeDataString(periodType)}");
        if (includeExpired)
            qs.Add("includeExpired=true");

        var url = qs.Count > 0
            ? $"api/evaluations/periods?{string.Join("&", qs)}"
            : "api/evaluations/periods";

        return await _httpClient.GetFromJsonAsync<List<EvaluationPeriodDto>>(url) ?? new();
    }

    public async Task<List<FormTemplateDto>> GetTemplatesAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<FormTemplateDto>>("api/evaluations/templates") ?? new();
    }

    public async Task<(EvaluationDto? Data, string? ErrorMessage)> CreateEvaluationAsync(CreateEvaluationDto dto)
    {
        var response = await _httpClient.PostAsJsonAsync("api/evaluations", dto);
        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<EvaluationDto>();
            return (data, null);
        }

        return (null, await ReadApiErrorMessageAsync(response));
    }

    public async Task<EvaluationDto?> GetMyEvaluationAsync(int periodId, int templateId)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<EvaluationDto>($"api/evaluations/my-evaluation?periodId={periodId}&templateId={templateId}");
        }
        catch
        {
            return null;
        }
    }

    public async Task<EvaluationDto?> GetEvaluationAsync(int id)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<EvaluationDto>($"api/evaluations/{id}");
        }
        catch
        {
            return null;
        }
    }

    public async Task<(EvaluationWorkflowDto? Data, string? ErrorMessage)> GetEvaluationWorkflowAsync(int id)
    {
        try
        {
            var response = await _httpClient.GetAsync($"api/evaluations/workflow/{id}");
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<EvaluationWorkflowDto>();
                return (data, null);
            }

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return (null, "API chưa có endpoint quy trình hoặc không tìm thấy phiếu. Hãy restart AuthSample.Api.");

            if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return (null, "Bạn không có quyền xem quy trình phiếu này.");

            var body = await response.Content.ReadAsStringAsync();
            return (null, string.IsNullOrWhiteSpace(body) ? $"Lỗi {(int)response.StatusCode}" : body);
        }
        catch (HttpRequestException)
        {
            return (null, "Không kết nối được API (cần AuthSample.Api tại http://localhost:5002).");
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    public async Task<PagedResultDto<EvaluationListDto>> GetEvaluationsPageAsync(
        int page,
        int pageSize,
        string? status = null,
        string? search = null,
        int? departmentId = null,
        int? periodId = null,
        int? templateId = null)
    {
        var parameters = new List<string>
        {
            $"page={page}",
            $"pageSize={pageSize}"
        };
        if (!string.IsNullOrEmpty(status)) parameters.Add($"status={status}");
        if (!string.IsNullOrEmpty(search)) parameters.Add($"search={Uri.EscapeDataString(search)}");
        if (departmentId.HasValue) parameters.Add($"departmentId={departmentId.Value}");
        if (periodId.HasValue) parameters.Add($"periodId={periodId.Value}");
        if (templateId.HasValue) parameters.Add($"templateId={templateId.Value}");

        var url = "api/evaluations/page?" + string.Join("&", parameters);
        return await _httpClient.GetFromJsonAsync<PagedResultDto<EvaluationListDto>>(url)
               ?? new PagedResultDto<EvaluationListDto>();
    }

    public async Task<List<EvaluationListDto>> GetPendingEvaluationsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<EvaluationListDto>>("api/evaluations/pending") ?? new();
    }

    public async Task<List<EvaluationListDto>> GetMyCreatedEvaluationsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<EvaluationListDto>>("api/evaluations/my_created") ?? new();
    }

    public async Task<(bool Success, string? ErrorMessage)> SubmitScoresAsync(int id, List<SubmitScoreDto> scores)
    {
        return await PutJsonAsync($"api/evaluations/{id}/scores", scores);
    }

    public async Task<(bool Success, string? ErrorMessage)> SaveScoresDraftAsync(int id, List<SubmitScoreDto> scores)
    {
        return await PutJsonAsync($"api/evaluations/{id}/scores-draft", scores);
    }

    public async Task<(bool Success, string? ErrorMessage)> SubmitFreeTextAsync(int id, List<SubmitFreeTextDto> fields)
    {
        return await PutJsonAsync($"api/evaluations/{id}/freetext", fields);
    }

    private async Task<(bool Success, string? ErrorMessage)> PutJsonAsync<T>(string url, T body)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync(url, body);
            if (response.IsSuccessStatusCode)
                return (true, null);

            var error = await ReadApiErrorMessageAsync(response);
            return (false, error);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    private static async Task<string?> ReadApiErrorMessageAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            return "Bạn không có quyền thực hiện thao tác này (403). Đăng nhập lại hoặc liên hệ Admin nếu bạn là QL cấp trung cần tạo phiếu.";

        var body = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(body))
            return "Yêu cầu không thành công.";

        body = body.Trim();
        if (body.StartsWith("{"))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("message", out var msgProp))
                {
                    return msgProp.GetString();
                }
            }
            catch
            {
                // Fallback
            }
        }

        if (body.StartsWith('"') && body.EndsWith('"') && body.Length >= 2)
            return body[1..^1].Replace("\\\"", "\"");

        return body;
    }

    public async Task<List<DepartmentDto>> GetDepartmentsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<DepartmentDto>>("api/users/departments") ?? new();
    }

    public async Task<(decimal? TotalScore, string? ErrorMessage)> CalculateTotalScoreAsync(int id)
    {
        var response = await _httpClient.PostAsync($"api/evaluations/{id}/calculate-total", null);
        if (response.IsSuccessStatusCode)
        {
            var resultStr = await response.Content.ReadAsStringAsync();
            if (decimal.TryParse(resultStr, out var score))
                return (score, null);
            return (null, "Không đọc được điểm tổng từ máy chủ.");
        }

        return (null, await ReadApiErrorMessageAsync(response));
    }

    public async Task<(bool Success, string? ErrorMessage)> RejectEvaluationAsync(int id, string? reason = null)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync($"api/evaluations/{id}/reject",
                new { Reason = reason });
            if (response.IsSuccessStatusCode)
                return (true, null);

            return (false, await ReadApiErrorMessageAsync(response));
        }
        catch (HttpRequestException)
        {
            return (false, "Không kết nối được API (cần AuthSample.Api tại http://localhost:5002).");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<bool> DeleteEvaluationAsync(int id)
    {
        var response = await _httpClient.DeleteAsync($"api/evaluations/{id}");
        return response.IsSuccessStatusCode;
    }

    // --- Admin Template Management ---
    public async Task<List<AdminFormTemplateDto>> GetAdminTemplatesAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<AdminFormTemplateDto>>("api/admin/templates") ?? new();
    }

    public async Task<AdminFormTemplateDto?> GetAdminTemplateDetailsAsync(int id)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<AdminFormTemplateDto>($"api/admin/templates/{id}");
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<WorkflowTemplateDto>> GetWorkflowTemplatesAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<WorkflowTemplateDto>>("api/admin/templates/workflows") ?? new();
    }

    public async Task<(bool Success, string? ErrorMessage)> SaveAdminTemplateAsync(AdminFormTemplateDto dto)
    {
        try
        {
            HttpResponseMessage response;
            if (dto.Id == 0)
            {
                response = await _httpClient.PostAsJsonAsync("api/admin/templates", dto);
            }
            else
            {
                response = await _httpClient.PutAsJsonAsync($"api/admin/templates/{dto.Id}", dto);
            }

            if (response.IsSuccessStatusCode)
                return (true, null);

            var error = await ReadApiErrorMessageAsync(response);
            return (false, error);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAdminTemplateAsync(int id)
    {
        try
        {
            var response = await _httpClient.DeleteAsync($"api/admin/templates/{id}");
            if (response.IsSuccessStatusCode)
                return (true, null);

            var error = await ReadApiErrorMessageAsync(response);
            return (false, error);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool Success, int? ClonedId, string? ErrorMessage)> CloneAdminTemplateAsync(int sourceId)
    {
        try
        {
            var response = await _httpClient.PostAsync($"api/admin/templates/{sourceId}/clone", null);
            if (response.IsSuccessStatusCode)
            {
                var resultStr = await response.Content.ReadAsStringAsync();
                if (int.TryParse(resultStr, out var clonedId))
                    return (true, clonedId, null);
                return (true, null, null);
            }

            var error = await ReadApiErrorMessageAsync(response);
            return (false, null, error);
        }
        catch (Exception ex)
        {
            return (false, null, ex.Message);
        }
    }

    public async Task<(bool Success, ExcelImportResponseDto? Response, string? ErrorMessage)> ImportTemplateFromExcelAsync(
        Stream fileStream, string fileName)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            var streamContent = new StreamContent(fileStream);
            var isZip = fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            
            streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
                isZip ? "application/zip" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            
            content.Add(streamContent, "file", fileName);

            var response = await _httpClient.PostAsync("api/admin/templates/import-excel", content);
            if (response.IsSuccessStatusCode)
            {
                var responseData = await response.Content.ReadFromJsonAsync<ExcelImportResponseDto>();
                return (true, responseData, null);
            }

            var error = await ReadApiErrorMessageAsync(response);
            return (false, null, error);
        }
        catch (Exception ex)
        {
            return (false, null, ex.Message);
        }
    }
}
