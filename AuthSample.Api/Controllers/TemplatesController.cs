using AuthSample.Api.Dtos;
using AuthSample.Api.Models;
using AuthSample.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AuthSample.Api.Controllers;

[ApiController]
[Route("api/admin/templates")]
public sealed class TemplatesController : ControllerBase
{
    private readonly IEvaluationService _evaluationService;

    public TemplatesController(IEvaluationService evaluationService)
    {
        _evaluationService = evaluationService;
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
    public async Task<ActionResult<List<AdminFormTemplateDto>>> GetTemplates(CancellationToken cancellationToken)
    {
        var templates = await _evaluationService.GetAdminTemplatesAsync(cancellationToken);
        return Ok(templates);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
    public async Task<ActionResult<AdminFormTemplateDto>> GetTemplateDetails(int id, CancellationToken cancellationToken)
    {
        var template = await _evaluationService.GetAdminTemplateDetailsAsync(id, cancellationToken);
        if (template == null)
            return NotFound(new { message = "Không tìm thấy biểu mẫu." });

        return Ok(template);
    }

    [HttpGet("workflows")]
    [Authorize(Roles = RoleConstants.Admin)]
    public async Task<ActionResult<List<WorkflowTemplateDto>>> GetWorkflows(CancellationToken cancellationToken)
    {
        var workflows = await _evaluationService.GetWorkflowTemplatesAsync(cancellationToken);
        return Ok(workflows);
    }

    [HttpPost]
    [Authorize(Roles = RoleConstants.Admin)]
    public async Task<ActionResult<int>> CreateTemplate([FromBody] AdminFormTemplateDto dto, CancellationToken cancellationToken)
    {
        dto.Id = 0; // Ensure creation
        var result = await _evaluationService.SaveAdminTemplateAsync(dto, cancellationToken);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleConstants.Admin)]
    public async Task<IActionResult> UpdateTemplate(int id, [FromBody] AdminFormTemplateDto dto, CancellationToken cancellationToken)
    {
        dto.Id = id;
        var result = await _evaluationService.SaveAdminTemplateAsync(dto, cancellationToken);
        if (!result.IsSuccess)
        {
            if (result.ErrorType == ErrorTypes.NotFound)
                return NotFound(new { message = result.ErrorMessage });
            return BadRequest(new { message = result.ErrorMessage });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleConstants.Admin)]
    public async Task<IActionResult> DeleteTemplate(int id, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.DeleteAdminTemplateAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            if (result.ErrorType == ErrorTypes.NotFound)
                return NotFound(new { message = result.ErrorMessage });
            return BadRequest(new { message = result.ErrorMessage });
        }

        return Ok(new { message = result.ErrorMessage });
    }

    [HttpPost("{id:int}/clone")]
    [Authorize(Roles = RoleConstants.Admin)]
    public async Task<ActionResult<int>> CloneTemplate(int id, CancellationToken cancellationToken)
    {
        var result = await _evaluationService.CloneAdminTemplateAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            if (result.ErrorType == ErrorTypes.NotFound)
                return NotFound(new { message = result.ErrorMessage });
            return BadRequest(new { message = result.ErrorMessage });
        }

        return Ok(result.Data);
    }

    [HttpPost("import-excel")]
    [Authorize(Roles = RoleConstants.Admin)]
    [RequestSizeLimit(5 * 1024 * 1024)] // 5 MB
    public async Task<IActionResult> ImportFromExcel(
        IFormFile file,
        [FromServices] ExcelTemplateImportService importService,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Vui lòng chọn file Excel hoặc Zip." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext == ".zip")
        {
            try
            {
                using var archiveStream = file.OpenReadStream();
                using var archive = new System.IO.Compression.ZipArchive(archiveStream, System.IO.Compression.ZipArchiveMode.Read);
                var results = new List<object>();

                foreach (var entry in archive.Entries)
                {
                    if (entry.FullName.EndsWith("/") || entry.FullName.EndsWith("\\") || string.IsNullOrEmpty(entry.Name))
                        continue;

                    var entryExt = Path.GetExtension(entry.Name).ToLowerInvariant();
                    if (entryExt != ".xlsx")
                        continue;

                    try
                    {
                        using var entryStream = entry.Open();
                        using var ms = new MemoryStream();
                        await entryStream.CopyToAsync(ms, cancellationToken);
                        ms.Position = 0;

                        var (tId, err) = await importService.ImportAsync(ms, entry.Name, cancellationToken);
                        results.Add(new
                        {
                            fileName = entry.FullName,
                            success = tId.HasValue,
                            templateId = tId,
                            error = err
                        });
                    }
                    catch (Exception entryEx)
                    {
                        results.Add(new
                        {
                            fileName = entry.FullName,
                            success = false,
                            templateId = (int?)null,
                            error = $"Lỗi giải nén/parse: {entryEx.Message}"
                        });
                    }
                }

                if (results.Count == 0)
                    return BadRequest(new { message = "Không tìm thấy file .xlsx nào trong file zip." });

                return Ok(new
                {
                    message = "Đã xử lý xong file zip.",
                    isZip = true,
                    results = results
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = $"Lỗi đọc file zip: {ex.Message}" });
            }
        }
        else if (ext == ".xlsx")
        {
            using var stream = file.OpenReadStream();
            var (templateId, error) = await importService.ImportAsync(stream, file.FileName, cancellationToken);

            if (templateId == null)
                return BadRequest(new { message = error ?? "Import thất bại." });

            var results = new[]
            {
                new { fileName = file.FileName, success = true, templateId = templateId, error = (string?)null }
            };

            return Ok(new
            {
                templateId = templateId,
                message = $"Import thành công. Template ID = {templateId}",
                isZip = false,
                results = results
            });
        }
        else
        {
            return BadRequest(new { message = "Chỉ hỗ trợ file định dạng .xlsx hoặc .zip." });
        }
    }
}
