using System.Globalization;
using System.IO;
using System.Text;
using AuthSample.Api.Data;
using AuthSample.Api.Dtos;
using AuthSample.Api.Models;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Services;

public sealed class HrDashboardService : IHrDashboardService
{
    private const int TopPerformerLimit = 10;
    private readonly ApplicationDbContext _db;

    public HrDashboardService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<HrDashboardDto> GetDashboardAsync(
        int userId,
        IReadOnlyList<string> userRoles,
        int? periodId,
        int? departmentId,
        string? targetRole = null,
        CancellationToken cancellationToken = default)
    {
        var query = ApplyFilters(BuildScopedQuery(userId, userRoles, targetRole), periodId, departmentId);

        // Optimize: Execute exactly ONE database query with projection to fetch lightweight data
        var evaluations = await query
            .Select(e => new
            {
                e.Id,
                e.EvaluateeId,
                EvaluateeName = e.Evaluatee.FullName,
                EvaluateeCode = e.Evaluatee.EmployeeCode,
                e.Evaluatee.DepartmentId,
                DepartmentName = e.Evaluatee.Department != null ? e.Evaluatee.Department.Name : null,
                e.TemplateId,
                TemplateName = e.Template.Name,
                TemplateTargetRole = e.Template.TargetRole,
                PeriodName = e.Period.Name,
                e.Status,
                e.TotalScore
            })
            .ToListAsync(cancellationToken);

        var completed = evaluations.Where(e => e.Status == EvaluationStatusConstants.Completed).ToList();

        var summary = new HrDashboardSummaryDto
        {
            TotalEvaluations = evaluations.Count,
            CompletedCount = completed.Count,
            InProgressCount = evaluations.Count(e => e.Status == EvaluationStatusConstants.InProgress
                                                   || e.Status == EvaluationStatusConstants.Draft
                                                   || e.Status == EvaluationStatusConstants.Pending),
            AverageScore = completed.Any(e => e.TotalScore != null)
                ? completed.Where(e => e.TotalScore != null).Average(e => e.TotalScore)
                : null
        };

        var byDepartment = evaluations
            .GroupBy(e => new
            {
                e.DepartmentId,
                DepartmentName = e.DepartmentName ?? "Chưa phân phòng"
            })
            .Select(g => new HrDashboardDepartmentDto
            {
                DepartmentId = g.Key.DepartmentId,
                DepartmentName = g.Key.DepartmentName,
                EvaluationCount = g.Count(),
                CompletedCount = g.Count(e => e.Status == EvaluationStatusConstants.Completed),
                AverageScore = g.Any(e => e.Status == EvaluationStatusConstants.Completed && e.TotalScore != null)
                    ? g.Where(e => e.Status == EvaluationStatusConstants.Completed && e.TotalScore != null)
                       .Average(e => e.TotalScore)
                    : null
            })
            .OrderByDescending(d => d.AverageScore ?? 0)
            .ThenBy(d => d.DepartmentName)
            .ToList();

        var topPerformers = evaluations
            .Where(e => e.Status == EvaluationStatusConstants.Completed && e.TotalScore != null)
            .OrderByDescending(e => e.TotalScore)
            .ThenBy(e => e.EvaluateeName)
            .Take(TopPerformerLimit)
            .Select(e => new HrDashboardTopPerformerDto
            {
                EvaluationId = e.Id,
                EvaluateeId = e.EvaluateeId,
                EvaluateeName = e.EvaluateeName,
                EvaluateeCode = e.EvaluateeCode,
                DepartmentName = e.DepartmentName,
                TemplateName = e.TemplateName,
                PeriodName = e.PeriodName,
                TotalScore = e.TotalScore!.Value
            })
            .ToList();

        var statusBreakdown = evaluations
            .GroupBy(e => e.Status)
            .Select(g => new HrDashboardStatusDto
            {
                Status = g.Key,
                Count = g.Count()
            })
            .OrderByDescending(s => s.Count)
            .ToList();

        var byTemplate = evaluations
            .GroupBy(e => new
            {
                e.TemplateId,
                TemplateName = e.TemplateName,
                TargetRole = e.TemplateTargetRole
            })
            .Select(g => new HrDashboardTemplateDto
            {
                TemplateId = g.Key.TemplateId,
                TemplateName = g.Key.TemplateName,
                TargetRole = g.Key.TargetRole,
                EvaluationCount = g.Count(),
                CompletedCount = g.Count(e => e.Status == EvaluationStatusConstants.Completed),
                InProgressCount = g.Count(e => e.Status != EvaluationStatusConstants.Completed),
                AverageScore = g.Any(e => e.Status == EvaluationStatusConstants.Completed && e.TotalScore != null)
                    ? g.Where(e => e.Status == EvaluationStatusConstants.Completed && e.TotalScore != null)
                       .Average(e => e.TotalScore)
                    : null
            })
            .OrderBy(t => t.TemplateName)
            .ToList();

        return new HrDashboardDto
        {
            Summary = summary,
            ByDepartment = byDepartment,
            TopPerformers = topPerformers,
            StatusBreakdown = statusBreakdown,
            ByTemplate = byTemplate
        };
    }

    public async Task<byte[]> ExportExcelAsync(
        int userId,
        IReadOnlyList<string> userRoles,
        int? periodId,
        int? departmentId,
        string? targetRole = null,
        CancellationToken cancellationToken = default)
    {
        var query = ApplyFilters(BuildScopedQuery(userId, userRoles, targetRole), periodId, departmentId);

        var rows = await query
            .OrderBy(e => e.Evaluatee.Department != null ? e.Evaluatee.Department.Name : "zzz")
            .ThenBy(e => e.Evaluatee.FullName)
            .ThenByDescending(e => e.CreatedAt)
            .Select(e => new HrDashboardExportRowDto
            {
                EvaluateeCode = e.Evaluatee.EmployeeCode,
                EvaluateeName = e.Evaluatee.FullName,
                DepartmentName = e.Evaluatee.Department != null ? e.Evaluatee.Department.Name : null,
                TemplateName = e.Template.Name,
                PeriodName = e.Period.Name,
                Status = e.Status,
                TotalScore = e.TotalScore
            })
            .ToListAsync(cancellationToken);

        // Lấy tên bộ lọc phục vụ hiển thị metadata
        string periodFilterName = "Tất cả";
        if (periodId.HasValue)
        {
            var p = await _db.EvaluationPeriods.FirstOrDefaultAsync(p => p.Id == periodId.Value, cancellationToken);
            if (p != null) periodFilterName = p.Name;
        }

        string deptFilterName = "Tất cả";
        if (departmentId.HasValue)
        {
            var d = await _db.Departments.FirstOrDefaultAsync(d => d.Id == departmentId.Value, cancellationToken);
            if (d != null) deptFilterName = d.Name;
        }

        string targetRoleFilterName = "Tất cả";
        if (targetRole == RoleConstants.Employee) targetRoleFilterName = "Nhân viên (NV)";
        else if (targetRole == RoleConstants.MiddleManager) targetRoleFilterName = "Quản lý cấp trung (QLCT)";
        else if (targetRole == RoleConstants.SeniorManager) targetRoleFilterName = "Quản lý cấp cao (QLCC)";

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Báo cáo KPI");

        worksheet.ShowGridLines = true;
        
        // Thiết lập font chữ mặc định cho toàn sheet
        worksheet.Style.Font.FontName = "Segoe UI";
        worksheet.Style.Font.FontSize = 11;

        // Dòng 2: Tên công ty
        worksheet.Cell("A2").Value = "CÔNG TY CỔ PHẦN KPI SYSTEM";
        worksheet.Cell("A2").Style.Font.Bold = true;
        worksheet.Cell("A2").Style.Font.FontSize = 11;
        worksheet.Cell("A2").Style.Font.FontColor = XLColor.FromHtml("#595959");

        // Dòng 3: Tiêu đề báo cáo
        worksheet.Cell("A3").Value = "BÁO CÁO TỔNG HỢP KẾT QUẢ ĐÁNH GIÁ KPI";
        var titleRange = worksheet.Range("A3:G3");
        titleRange.Merge();
        titleRange.Style.Font.Bold = true;
        titleRange.Style.Font.FontSize = 16;
        titleRange.Style.Font.FontColor = XLColor.FromHtml("#1F4E78");
        titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        worksheet.Row(3).Height = 30;

        // Dòng 4: Bộ lọc
        worksheet.Cell("A4").Value = $"Bộ lọc: Kỳ đánh giá: {periodFilterName}  |  Phòng ban: {deptFilterName}  |  Đối tượng: {targetRoleFilterName}";
        var subtitleRange = worksheet.Range("A4:G4");
        subtitleRange.Merge();
        subtitleRange.Style.Font.Italic = true;
        subtitleRange.Style.Font.FontSize = 10;
        subtitleRange.Style.Font.FontColor = XLColor.FromHtml("#7F7F7F");
        subtitleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        subtitleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        worksheet.Row(4).Height = 20;

        // Dòng 6: Ngày xuất & người xuất
        var localTime = DateTime.UtcNow.AddHours(7);
        worksheet.Cell("A6").Value = $"Ngày xuất: {localTime:dd/MM/yyyy HH:mm}";
        worksheet.Cell("A6").Style.Font.Italic = true;
        worksheet.Cell("A6").Style.Font.FontSize = 10;
        worksheet.Cell("A6").Style.Font.FontColor = XLColor.FromHtml("#595959");

        worksheet.Cell("G6").Value = "Người xuất: Phòng Nhân sự";
        worksheet.Cell("G6").Style.Font.Italic = true;
        worksheet.Cell("G6").Style.Font.FontSize = 10;
        worksheet.Cell("G6").Style.Font.FontColor = XLColor.FromHtml("#595959");
        worksheet.Cell("G6").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

        // Dòng 7: Tiêu đề cột
        worksheet.Cell("A7").Value = "Mã NV";
        worksheet.Cell("B7").Value = "Họ tên";
        worksheet.Cell("C7").Value = "Phòng ban";
        worksheet.Cell("D7").Value = "Mẫu đánh giá";
        worksheet.Cell("E7").Value = "Kỳ đánh giá";
        worksheet.Cell("F7").Value = "Trạng thái";
        worksheet.Cell("G7").Value = "Điểm tổng";

        var headerRange = worksheet.Range("A7:G7");
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        worksheet.Row(7).Height = 28;

        // Điền dữ liệu bắt đầu từ dòng 8
        int startDataRow = 8;
        int rowNum = startDataRow;
        foreach (var row in rows)
        {
            worksheet.Cell(rowNum, 1).Value = row.EvaluateeCode ?? "—";
            worksheet.Cell(rowNum, 2).Value = row.EvaluateeName ?? "—";
            worksheet.Cell(rowNum, 3).Value = row.DepartmentName ?? "—";
            worksheet.Cell(rowNum, 4).Value = row.TemplateName ?? "—";
            worksheet.Cell(rowNum, 5).Value = row.PeriodName ?? "—";
            worksheet.Cell(rowNum, 6).Value = FormatStatus(row.Status);

            if (row.TotalScore.HasValue)
            {
                worksheet.Cell(rowNum, 7).Value = (double)row.TotalScore.Value;
                worksheet.Cell(rowNum, 7).Style.NumberFormat.Format = "0.00";
            }
            else
            {
                worksheet.Cell(rowNum, 7).Value = "—";
            }

            // Định dạng căn lề từng dòng
            worksheet.Cell(rowNum, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell(rowNum, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            worksheet.Cell(rowNum, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            worksheet.Cell(rowNum, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            worksheet.Cell(rowNum, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell(rowNum, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell(rowNum, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

            worksheet.Row(rowNum).Height = 22;

            if (rowNum % 2 == 1)
            {
                worksheet.Range(rowNum, 1, rowNum, 7).Style.Fill.BackgroundColor = XLColor.FromHtml("#F9FAFB");
            }

            rowNum++;
        }

        int lastDataRow = rowNum - 1;

        // Dòng tổng kết
        worksheet.Cell(rowNum, 1).Value = $"Tổng cộng ({rows.Count} phiếu đánh giá)";
        var summaryRange = worksheet.Range(rowNum, 1, rowNum, 6);
        summaryRange.Merge();
        summaryRange.Style.Font.Bold = true;
        summaryRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        summaryRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        if (rows.Count > 0)
        {
            worksheet.Cell(rowNum, 7).FormulaA1 = $"AVERAGE(G{startDataRow}:G{lastDataRow})";
            worksheet.Cell(rowNum, 7).Style.NumberFormat.Format = "0.00";
        }
        else
        {
            worksheet.Cell(rowNum, 7).Value = "—";
        }
        worksheet.Cell(rowNum, 7).Style.Font.Bold = true;
        worksheet.Cell(rowNum, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        worksheet.Cell(rowNum, 7).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        worksheet.Row(rowNum).Height = 24;

        var totalRowRange = worksheet.Range(rowNum, 1, rowNum, 7);
        totalRowRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#EAEAEA");

        var tableRange = worksheet.Range(7, 1, rowNum, 7);
        tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        tableRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#BFBFBF");
        tableRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#E0E0E0");

        totalRowRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
        totalRowRange.Style.Border.BottomBorder = XLBorderStyleValues.Double;
        totalRowRange.Style.Border.TopBorderColor = XLColor.Black;
        totalRowRange.Style.Border.BottomBorderColor = XLColor.Black;

        // Thêm phần chữ ký ở dưới
        int signatureRow = rowNum + 3;
        
        worksheet.Cell(signatureRow, 2).Value = "Người lập biểu";
        worksheet.Cell(signatureRow, 2).Style.Font.Bold = true;
        worksheet.Cell(signatureRow, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        worksheet.Cell(signatureRow, 6).Value = "Trưởng phòng Nhân sự";
        worksheet.Cell(signatureRow, 6).Style.Font.Bold = true;
        worksheet.Cell(signatureRow, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        worksheet.Cell(signatureRow + 1, 2).Value = "(Ký, ghi rõ họ tên)";
        worksheet.Cell(signatureRow + 1, 2).Style.Font.Italic = true;
        worksheet.Cell(signatureRow + 1, 2).Style.Font.FontSize = 9;
        worksheet.Cell(signatureRow + 1, 2).Style.Font.FontColor = XLColor.FromHtml("#7F7F7F");
        worksheet.Cell(signatureRow + 1, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        worksheet.Cell(signatureRow + 1, 6).Value = "(Ký, đóng dấu)";
        worksheet.Cell(signatureRow + 1, 6).Style.Font.Italic = true;
        worksheet.Cell(signatureRow + 1, 6).Style.Font.FontSize = 9;
        worksheet.Cell(signatureRow + 1, 6).Style.Font.FontColor = XLColor.FromHtml("#7F7F7F");
        worksheet.Cell(signatureRow + 1, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        worksheet.Columns().AdjustToContents();
        
        foreach (var col in worksheet.Columns())
        {
            col.Width = col.Width + 3;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>HR báo cáo phiếu nhân viên & QL cấp trung.</summary>
    private IQueryable<Evaluation> BuildScopedQuery(int userId, IReadOnlyList<string> userRoles, string? targetRole)
    {
        var query = _db.Evaluations.AsNoTracking();

        if (!string.IsNullOrEmpty(targetRole))
        {
            query = query.Where(e => e.Template.TargetRole == targetRole);
        }
        else
        {
            query = query.Where(e => e.Template.TargetRole == RoleConstants.Employee 
                                  || e.Template.TargetRole == RoleConstants.MiddleManager);
        }

        // Admin và HR đều xem được toàn bộ phiếu nhân viên và QL cấp trung (không giới hạn theo phân công).
        if (userRoles.Contains(RoleConstants.Admin) || userRoles.Contains(RoleConstants.HR))
            return query;

        return query.Where(_ => false);
    }

    private static IQueryable<Evaluation> ApplyFilters(
        IQueryable<Evaluation> query,
        int? periodId,
        int? departmentId)
    {
        if (periodId.HasValue)
            query = query.Where(e => e.PeriodId == periodId.Value);

        if (departmentId.HasValue)
            query = query.Where(e => e.Evaluatee.DepartmentId == departmentId.Value);

        return query;
    }

    private static string FormatStatus(string status) => status switch
    {
        EvaluationStatusConstants.Draft => "Nháp",
        EvaluationStatusConstants.InProgress => "Đang thực hiện",
        EvaluationStatusConstants.Completed => "Hoàn thành",
        EvaluationStatusConstants.Pending => "Chờ xử lý",
        EvaluationStatusConstants.Rejected => "Bị trả lại",
        EvaluationStatusConstants.Skipped => "Bỏ qua",
        _ => status
    };
}
