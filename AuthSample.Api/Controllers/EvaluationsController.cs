using AuthSample.Api.Dtos;
using AuthSample.Api.Extensions;
using AuthSample.Api.Models;
using AuthSample.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthSample.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class EvaluationsController : ControllerBase
{
    private readonly IEvaluationService _evaluationService;

    public EvaluationsController(IEvaluationService evaluationService)
    {
        _evaluationService = evaluationService;
    }

    // GET /api/evaluations/periods?periodType=quarterly&includeExpired=true
    [HttpGet("periods")]
    public async Task<ActionResult<List<EvaluationPeriodDto>>> GetPeriods(string? periodType = null, bool includeExpired = false, CancellationToken cancellationToken = default)
    {
        var periods = await _evaluationService.GetPeriodsAsync(periodType, includeExpired, User.GetUserId(), User.GetRoles(), cancellationToken);
        return Ok(periods);
    }

    // GET /api/evaluations/pending — phiếu đang tới lượt user này xử lý
    [HttpGet("pending")]
    public async Task<ActionResult<List<EvaluationListDto>>> GetPendingEvaluations(CancellationToken cancellationToken)
    {
        var evaluations = await _evaluationService.GetPendingEvaluationsAsync(User.GetUserId(), User.GetRoles(), cancellationToken);
        return Ok(evaluations);
    }

    // GET /api/evaluations/my_created (và bản my-created) — phiếu do chính user đăng nhập tạo (EvaluateeId)
    [HttpGet("my_created")]
    [HttpGet("my-created")]
    public async Task<ActionResult<List<EvaluationListDto>>> GetMyCreatedEvaluations(CancellationToken cancellationToken)
    {
        var evaluations = await _evaluationService.GetMyCreatedEvaluationsAsync(User.GetUserId(), User.GetRoles(), cancellationToken);
        return Ok(evaluations);
    }

    // GET /api/evaluations?status=...&search=...&departmentId=...
    [HttpGet()]
    public async Task<ActionResult<List<EvaluationListDto>>> GetEvaluations(
        string? status = null,
        string? search = null,
        int? departmentId = null,
        int? periodId = null,
        int? templateId = null,
        CancellationToken cancellationToken = default)
    {
        var evaluations = await _evaluationService.GetEvaluationsAsync(status, search, departmentId, periodId, templateId, User.GetUserId(), User.GetRoles(), cancellationToken);
        return Ok(evaluations);
    }

    // GET /api/evaluations/page?page=1&pageSize=20&status=...&search=...
    [HttpGet("page")]
    public async Task<ActionResult<PagedResultDto<EvaluationListDto>>> GetEvaluationsPage(
        int page = 1,
        int pageSize = 20,
        string? status = null,
        string? search = null,
        int? departmentId = null,
        int? periodId = null,
        int? templateId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _evaluationService.GetEvaluationsPageAsync(
            page, pageSize, status, search, departmentId, periodId, templateId, User.GetUserId(), User.GetRoles(), cancellationToken);
        return Ok(result);
    }

    // GET /api/evaluations/templates
    [HttpGet("templates")]
    public async Task<ActionResult<List<FormTemplateDto>>> GetTemplates(CancellationToken cancellationToken)
    {
        var templates = await _evaluationService.GetTemplatesAsync(User.GetUserId(), User.GetRoles(), cancellationToken);
        return Ok(templates);
    }

    // POST /api/evaluations — NV hoặc QL cấp trung tự tạo phiếu của mình (theo TargetRole mẫu)
    [HttpPost]
    [Authorize(Roles = $"{RoleConstants.Employee},{RoleConstants.MiddleManager}")]
    public async Task<ActionResult<EvaluationDto>> CreateEvaluation([FromBody] CreateEvaluationDto dto, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.CreateEvaluationAsync(dto, User.GetUserId(), User.GetRoles(), cancellationToken);
        return result.IsSuccess ? Ok(result.Data) : ToError(result);
    }

    // GET /api/evaluations/workflow/{id} — lịch sử bước & người đang xử lý
    [HttpGet("workflow/{id:int}")]
    public async Task<ActionResult<EvaluationWorkflowDto>> GetEvaluationWorkflow(int id, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.GetEvaluationWorkflowAsync(
            id, User.GetUserId(), User.GetRoles(), cancellationToken);
        return result.IsSuccess ? Ok(result.Data) : ToError(result);
    }

    // POST /api/evaluations/{id}/reject — trả phiếu về bước trước (khi CanReject)
    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> RejectEvaluation(int id, [FromBody] RejectEvaluationDto? dto, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.RejectEvaluationAsync(
            id, dto?.Reason, User.GetUserId(), User.GetRoles(), cancellationToken);
        return result.IsSuccess ? NoContent() : ToVoidError(result);
    }

    // GET /api/evaluations/{id} — :int để không trùng segment "pending" (tránh 400 Bad Request)
    [HttpGet("{id:int}")]
    public async Task<ActionResult<EvaluationDto>> GetEvaluation(int id, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.GetEvaluationAsync(id, User.GetUserId(), User.GetRoles(), cancellationToken);
        return result.IsSuccess ? Ok(result.Data) : ToError(result);
    }

    // PUT /api/evaluations/{id}/scores
    [HttpPut("{id}/scores")]
    public async Task<IActionResult> SubmitScores(int id, [FromBody] List<SubmitScoreDto> scores, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.SubmitScoresAsync(id, scores, User.GetUserId(), User.GetRoles(), cancellationToken);
        return result.IsSuccess ? NoContent() : ToVoidError(result);
    }

    // PUT /api/evaluations/{id}/scores-draft
    [HttpPut("{id}/scores-draft")]
    public async Task<IActionResult> SaveScoresDraft(int id, [FromBody] List<SubmitScoreDto> scores, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.SaveScoresDraftAsync(id, scores, User.GetUserId(), User.GetRoles(), cancellationToken);
        return result.IsSuccess ? NoContent() : ToVoidError(result);
    }

    // PUT /api/evaluations/{id}/freetext
    [HttpPut("{id}/freetext")]
    public async Task<IActionResult> SubmitFreeText(int id, [FromBody] List<SubmitFreeTextDto> fields, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.SubmitFreeTextAsync(id, fields, User.GetUserId(), User.GetRoles(), cancellationToken);
        return result.IsSuccess ? NoContent() : ToVoidError(result);
    }

    // POST /api/evaluations/{id}/calculate-total
    [HttpPost("{id}/calculate-total")]
    public async Task<ActionResult<decimal>> CalculateTotalScore(int id, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.CalculateTotalScoreAsync(id, User.GetUserId(), User.GetRoles(), cancellationToken);
        return result.IsSuccess ? Ok(result.Data) : ToError(result);
    }

    // GET /api/evaluations/my-evaluation
    [HttpGet("my-evaluation")]
    public async Task<ActionResult<EvaluationDto>> GetMyEvaluation([FromQuery] int periodId, [FromQuery] int templateId, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.GetMyEvaluationAsync(periodId, templateId, User.GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result.Data) : ToError(result);
    }

    // DELETE /api/evaluations/{id}
    [HttpDelete("{id}")]
    [Authorize(Roles = RoleConstants.Admin)]
    public async Task<IActionResult> DeleteEvaluation(int id, CancellationToken cancellationToken)
    {
        var success = await _evaluationService.DeleteEvaluationAsync(id, User.GetUserId(), User.GetRoles(), cancellationToken);
        return success
            ? NoContent()
            : BadRequest("Không thể xóa phiếu (có thể không tìm thấy hoặc bạn không có quyền).");
    }

    /// <summary>Map ServiceResult.ErrorType sang HTTP status code — tự động và nhất quán.</summary>
    private ObjectResult ToError<T>(ServiceResult<T> result) => result.ErrorType switch
    {
        ErrorTypes.NotFound => NotFound(result.ErrorMessage),
        ErrorTypes.Forbidden => new ObjectResult(result.ErrorMessage) { StatusCode = 403 },
        _ => BadRequest(result.ErrorMessage)
    };

    /// <summary>Map VoidResult.ErrorType sang HTTP status code.</summary>
    private ObjectResult ToVoidError(VoidResult result) => result.ErrorType switch
    {
        ErrorTypes.NotFound => NotFound(result.ErrorMessage),
        ErrorTypes.Forbidden => new ObjectResult(result.ErrorMessage) { StatusCode = 403 },
        _ => BadRequest(result.ErrorMessage)
    };
}
