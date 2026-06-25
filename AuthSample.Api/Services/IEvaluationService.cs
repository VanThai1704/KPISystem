using AuthSample.Api.Dtos;
using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

public interface IEvaluationService
{
    Task<List<EvaluationPeriodDto>> GetPeriodsAsync(string? periodType, bool includeExpired, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<List<EvaluationListDto>> GetEvaluationsAsync(string? status, string? search, int? departmentId, int? periodId, int? templateId, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<PagedResultDto<EvaluationListDto>> GetEvaluationsPageAsync(int page, int pageSize, string? status, string? search, int? departmentId, int? periodId, int? templateId, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<List<EvaluationListDto>> GetPendingEvaluationsAsync(int userId, List<string> userRoles, CancellationToken cancellationToken);
    /// <summary>Phiếu do chính user tạo (EvaluateeId = userId), chỉ người đó thấy.</summary>
    Task<List<EvaluationListDto>> GetMyCreatedEvaluationsAsync(int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<List<FormTemplateDto>> GetTemplatesAsync(int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<ServiceResult<EvaluationDto>> CreateEvaluationAsync(CreateEvaluationDto dto, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<ServiceResult<EvaluationDto>> GetEvaluationAsync(int id, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<ServiceResult<EvaluationWorkflowDto>> GetEvaluationWorkflowAsync(int id, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<VoidResult> RejectEvaluationAsync(int id, string? reason, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<VoidResult> SubmitScoresAsync(int id, List<SubmitScoreDto> scores, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<VoidResult> SaveScoresDraftAsync(int id, List<SubmitScoreDto> scores, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<VoidResult> SubmitFreeTextAsync(int id, List<SubmitFreeTextDto> fields, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<ServiceResult<decimal?>> CalculateTotalScoreAsync(int id, int userId, List<string> userRoles, CancellationToken cancellationToken);
    Task<ServiceResult<EvaluationDto>> GetMyEvaluationAsync(int periodId, int templateId, int userId, CancellationToken cancellationToken);
    Task<bool> DeleteEvaluationAsync(int id, int userId, List<string> userRoles, CancellationToken cancellationToken);

    // --- Admin Template Management ---
    Task<List<AdminFormTemplateDto>> GetAdminTemplatesAsync(CancellationToken cancellationToken);
    Task<AdminFormTemplateDto?> GetAdminTemplateDetailsAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult<int>> SaveAdminTemplateAsync(AdminFormTemplateDto dto, CancellationToken cancellationToken);
    Task<VoidResult> DeleteAdminTemplateAsync(int id, CancellationToken cancellationToken);
    Task<List<WorkflowTemplateDto>> GetWorkflowTemplatesAsync(CancellationToken cancellationToken);
    Task<ServiceResult<int>> CloneAdminTemplateAsync(int sourceId, CancellationToken cancellationToken);
}
