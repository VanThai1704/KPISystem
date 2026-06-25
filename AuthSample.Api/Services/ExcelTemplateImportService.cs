using AuthSample.Api.Dtos;
using ClosedXML.Excel;

namespace AuthSample.Api.Services;

/// <summary>
/// Parse file Excel biểu mẫu KPI → AdminFormTemplateDto để lưu vào DB.
/// Hỗ trợ format BM_NV (Nhân viên), BM_QLCT (QL cấp trung), BM_QLCC (QL cấp cao).
/// </summary>
public sealed class ExcelTemplateImportService
{
    private readonly IEvaluationService _evaluationService;
    private readonly ILogger<ExcelTemplateImportService> _logger;

    public ExcelTemplateImportService(
        IEvaluationService evaluationService,
        ILogger<ExcelTemplateImportService> logger)
    {
        _evaluationService = evaluationService;
        _logger = logger;
    }

    public async Task<(int? TemplateId, string? ErrorMessage)> ImportAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken)
    {
        try
        {
            using var workbook = new XLWorkbook(fileStream);
            IXLWorksheet? ws = null;
            string? templateName = null;
            string? targetRole = null;

            foreach (var worksheet in workbook.Worksheets)
            {
                var rowCount = worksheet.LastRowUsed()?.RowNumber() ?? 0;
                if (rowCount < 10)
                    continue;

                var (detectedName, detectedRole) = DetectTemplateType(worksheet, rowCount);
                if (!string.IsNullOrEmpty(detectedRole))
                {
                    ws = worksheet;
                    templateName = detectedName;
                    targetRole = detectedRole;
                    break;
                }
            }

            if (ws == null || string.IsNullOrEmpty(targetRole))
                return (null, "Không nhận dạng được loại biểu mẫu từ tiêu đề. Tiêu đề cần chứa 'CẤP NHÂN VIÊN', 'CẤP TRUNG' hoặc 'CẤP CAO'.");

            // 2. Get matching workflow
            var workflows = await _evaluationService.GetWorkflowTemplatesAsync(cancellationToken);
            var workflow = workflows.FirstOrDefault(w =>
                string.Equals(w.TargetRole, targetRole, StringComparison.OrdinalIgnoreCase));
            if (workflow == null)
                return (null, $"Không tìm thấy workflow cho đối tượng '{targetRole}'. Vui lòng tạo workflow trước.");

            // 3. Parse sections
            var sections = new List<AdminFormSectionDto>();
            var sectionOrder = 1;

            // Find key row markers
            var totalRows = ws.LastRowUsed()?.RowNumber() ?? 0;
            var markers = FindSectionMarkers(ws, totalRows);

            // Section I: Mục đích đánh giá (freetext - checkboxes)
            if (markers.PurposeStart > 0 && markers.EmployeeDeclareStart > 0)
            {
                var purposeSection = ParsePurposeSection(ws, markers.PurposeStart, markers.EmployeeDeclareStart - 1, sectionOrder++);
                if (purposeSection != null)
                    sections.Add(purposeSection);
            }

            // Section II: Nhân sự kê khai (freetext - employee)
            if (markers.EmployeeDeclareStart > 0 && markers.ManagerReviewStart > 0)
            {
                var empSection = ParseFreetextSection(ws,
                    "II. Nhân sự kê khai",
                    markers.EmployeeDeclareStart, markers.ManagerReviewStart - 1,
                    "employee", sectionOrder++);
                if (empSection != null)
                    sections.Add(empSection);
            }

            // Section III-a: QLTT đánh giá (freetext - direct_manager)
            if (markers.ManagerReviewStart > 0 && markers.ScoringStart > 0)
            {
                var mgrSection = ParseFreetextSection(ws,
                    "III. Quản lý trực tiếp đánh giá",
                    markers.ManagerReviewStart, markers.ScoringStart - 1,
                    "direct_manager", sectionOrder++);
                if (mgrSection != null)
                    sections.Add(mgrSection);
            }

            // Section III-b: Đánh giá tỷ lệ hoàn thành (criteria - scoring)
            if (markers.ScoringStart > 0)
            {
                var scoringSections = ParseScoringSection(ws, markers.ScoringStart, markers.ScoringEnd, sectionOrder);
                sections.AddRange(scoringSections);
            }

            if (sections.Count == 0)
                return (null, "Không parse được section nào từ file Excel.");

            // 4. Build template DTO
            var dto = new AdminFormTemplateDto
            {
                Id = 0,
                Name = templateName ?? $"Import từ {fileName}",
                TargetRole = targetRole,
                WorkflowId = workflow.Id,
                RequiresDirectMgr = true,
                RequiresHr = string.Equals(targetRole, "employee", StringComparison.OrdinalIgnoreCase),
                RequiresSeniorMgr = true,
                IsActive = false, // Admin review before activating
                Sections = sections
            };

            // 5. Save
            var result = await _evaluationService.SaveAdminTemplateAsync(dto, cancellationToken);
            if (!result.IsSuccess)
                return (null, result.ErrorMessage);

            _logger.LogInformation(
                "Imported Excel template '{FileName}' → TemplateId={TemplateId}, Sections={SectionCount}",
                fileName, result.Data, sections.Count);

            return (result.Data, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import Excel template '{FileName}'", fileName);
            return (null, $"Lỗi đọc file Excel: {ex.Message}");
        }
    }

    #region Detect Template Type

    private static (string? Name, string? TargetRole) DetectTemplateType(IXLWorksheet ws, int totalRows)
    {
        // Scan first 5 rows for title
        for (var r = 1; r <= Math.Min(5, totalRows); r++)
        {
            for (var c = 1; c <= 11; c++)
            {
                var text = GetCellText(ws, r, c);
                if (string.IsNullOrWhiteSpace(text))
                    continue;

                var upper = text.ToUpperInvariant();

                if (upper.Contains("CẤP NHÂN VIÊN") || upper.Contains("CAP NHAN VIEN"))
                    return (ExtractTemplateName(text), "Employee");

                if (upper.Contains("CẤP TRUNG") || upper.Contains("CAP TRUNG"))
                    return (ExtractTemplateName(text), "MiddleManager");

                if (upper.Contains("CẤP CAO") || upper.Contains("CAP CAO"))
                    return (ExtractTemplateName(text), "SeniorManager");
            }
        }

        return (null, null);
    }

    private static string ExtractTemplateName(string title)
    {
        // Clean up multi-line title
        var cleaned = title
            .Replace("\r\n", " ")
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Trim();

        if (cleaned.Length > 120)
            cleaned = cleaned[..120] + "…";

        return cleaned;
    }

    #endregion

    #region Find Section Markers

    private record SectionMarkers(
        int PurposeStart,
        int EmployeeDeclareStart,
        int ManagerReviewStart,
        int ScoringStart,
        int ScoringEnd);

    private static SectionMarkers FindSectionMarkers(IXLWorksheet ws, int totalRows)
    {
        int purpose = 0, empDeclare = 0, mgrReview = 0, scoring = 0, scoringEnd = totalRows;

        for (var r = 1; r <= totalRows; r++)
        {
            var text = GetCellText(ws, r, 3); // Column C is where section titles are
            if (string.IsNullOrWhiteSpace(text))
                continue;

            var trimmed = text.Trim().ToUpperInvariant();

            if (trimmed.Contains("I.") && trimmed.Contains("MỤC ĐÍCH") && purpose == 0)
                purpose = r;
            else if ((trimmed.StartsWith("II.") || trimmed.Contains("NHÂN SỰ KÊ KHAI")) && empDeclare == 0)
                empDeclare = r;
            else if (trimmed.Contains("QUẢN LÝ TRỰC TIẾP ĐÁNH GIÁ") && mgrReview == 0)
                mgrReview = r;
            else if (trimmed.Contains("ĐÁNH GIÁ TỶ LỆ HOÀN THÀNH") && scoring == 0)
                scoring = r;
            else if (trimmed.Contains("TỔNG HỢP KẾT QUẢ") && scoring > 0)
                scoringEnd = r - 1;
        }

        return new SectionMarkers(purpose, empDeclare, mgrReview, scoring, scoringEnd);
    }

    #endregion

    #region Parse Purpose Section (Mục I)

    private static AdminFormSectionDto? ParsePurposeSection(
        IXLWorksheet ws, int startRow, int endRow, int order)
    {
        var fields = new List<AdminFormFieldDto>();
        var fieldOrder = 1;
        var tempKeyCounter = 1;

        for (var r = startRow + 1; r <= endRow; r++)
        {
            var text = GetCellText(ws, r, 3);
            if (string.IsNullOrWhiteSpace(text))
                continue;

            var label = text.Trim();

            // Detect numbered items: "1. ...", "2. ...", etc.
            if (IsNumberedItem(label))
            {
                // Check if this row has a/b choices (columns 8+ have checkbox-like text)
                var textCol8 = GetCellText(ws, r, 8);
                var hasChoices = !string.IsNullOrWhiteSpace(textCol8) &&
                    (textCol8.Contains("b)") || textCol8.Contains("Không"));

                if (hasChoices)
                {
                    // This is a group with a/b checkboxes
                    var groupKey = $"purpose_g{tempKeyCounter++}";
                    var groupField = new AdminFormFieldDto
                    {
                        TempKey = groupKey,
                        Label = label,
                        FieldType = "group",
                        AssignedRole = "employee",
                        DisplayOrder = fieldOrder++,
                        IsRequired = !IsOptionalPurposeItem(label)
                    };

                    // Parse choice a
                    var choiceAText = ExtractChoiceText(text, "a)");
                    if (!string.IsNullOrEmpty(choiceAText))
                    {
                        groupField.Children.Add(new AdminFormFieldDto
                        {
                            TempKey = $"purpose_c{tempKeyCounter++}",
                            ParentTempKey = groupKey,
                            Label = $"a) {choiceAText}",
                            FieldType = "checkbox",
                            AssignedRole = "employee",
                            DisplayOrder = 1,
                            IsRequired = false
                        });
                    }

                    // Parse choice b
                    var choiceBText = ExtractChoiceText(textCol8, "b)");
                    if (!string.IsNullOrEmpty(choiceBText))
                    {
                        groupField.Children.Add(new AdminFormFieldDto
                        {
                            TempKey = $"purpose_c{tempKeyCounter++}",
                            ParentTempKey = groupKey,
                            Label = $"b) {choiceBText}",
                            FieldType = "checkbox",
                            AssignedRole = "employee",
                            DisplayOrder = 2,
                            IsRequired = false
                        });
                    }

                    fields.Add(groupField);
                }
                else if (label.Contains("điều chỉnh lương", StringComparison.OrdinalIgnoreCase))
                {
                    // Special: Salary adjustment with sub-items
                    var salaryKey = $"purpose_s{tempKeyCounter++}";
                    var salaryField = new AdminFormFieldDto
                    {
                        TempKey = salaryKey,
                        Label = label,
                        FieldType = "checkbox",
                        AssignedRole = "employee",
                        DisplayOrder = fieldOrder++,
                        IsRequired = false
                    };

                    // Parse sub-items on following rows until next numbered item
                    var salaryChildOrder = 1;
                    for (var sr = r + 1; sr <= endRow; sr++)
                    {
                        var subText = GetCellText(ws, sr, 3)?.Trim();
                        if (string.IsNullOrWhiteSpace(subText))
                            continue;
                        if (IsNumberedItem(subText))
                            break;

                        var childKey = $"purpose_sc{tempKeyCounter++}";

                        // Detect sub-checkboxes (a), b), c), d))
                        if (subText.StartsWith("a)") || subText.StartsWith("b)") ||
                            subText.StartsWith("c)") || subText.StartsWith("d)"))
                        {
                            salaryField.Children.Add(new AdminFormFieldDto
                            {
                                TempKey = childKey,
                                ParentTempKey = salaryKey,
                                Label = subText,
                                FieldType = "checkbox",
                                AssignedRole = "employee",
                                DisplayOrder = salaryChildOrder++,
                                IsRequired = false
                            });
                        }
                        else if (subText.StartsWith("-") || subText.StartsWith("Ghi") ||
                                 subText.Contains("Mức lương", StringComparison.OrdinalIgnoreCase) ||
                                 subText.Contains("Chức vụ", StringComparison.OrdinalIgnoreCase))
                        {
                            // Text input fields
                            var fieldType = subText.Contains("Mức lương", StringComparison.OrdinalIgnoreCase)
                                ? "text" : "textarea";
                            salaryField.Children.Add(new AdminFormFieldDto
                            {
                                TempKey = childKey,
                                ParentTempKey = salaryKey,
                                Label = subText.TrimStart('-', ' '),
                                FieldType = fieldType,
                                AssignedRole = "employee",
                                DisplayOrder = salaryChildOrder++,
                                IsRequired = false
                            });
                        }
                    }

                    // Also check column 7 for salary level field on same row
                    var col7 = GetCellText(ws, r, 7);
                    if (!string.IsNullOrWhiteSpace(col7) &&
                        col7.Contains("Mức lương", StringComparison.OrdinalIgnoreCase))
                    {
                        salaryField.Children.Add(new AdminFormFieldDto
                        {
                            TempKey = $"purpose_sc{tempKeyCounter++}",
                            ParentTempKey = salaryKey,
                            Label = col7.Trim(),
                            FieldType = "text",
                            AssignedRole = "employee",
                            DisplayOrder = salaryChildOrder++,
                            IsRequired = false
                        });
                    }

                    fields.Add(salaryField);
                }
                else
                {
                    // Simple numbered item (e.g. "6. ..." or "7. ...") with a/b on same row
                    fields.Add(new AdminFormFieldDto
                    {
                        TempKey = $"purpose_f{tempKeyCounter++}",
                        Label = label,
                        FieldType = "checkbox",
                        AssignedRole = "employee",
                        DisplayOrder = fieldOrder++,
                        IsRequired = false
                    });
                }
            }
        }

        if (fields.Count == 0)
            return null;

        return new AdminFormSectionDto
        {
            SectionName = "I. Mục đích đánh giá",
            SectionType = "freetext",
            EvaluatedBy = "employee",
            Weight = 0,
            DisplayOrder = order,
            FormFields = fields
        };
    }

    #endregion

    #region Parse Free Text Section (Mục II, III-a)

    private static AdminFormSectionDto? ParseFreetextSection(
        IXLWorksheet ws, string sectionName,
        int startRow, int endRow,
        string assignedRole, int order)
    {
        var fields = new List<AdminFormFieldDto>();
        var fieldOrder = 1;
        var tempKeyCounter = 1;

        AdminFormFieldDto? currentParent = null;

        for (var r = startRow + 1; r <= endRow; r++)
        {
            var text = GetCellText(ws, r, 3);
            if (string.IsNullOrWhiteSpace(text))
                continue;

            var label = text.Trim();

            // Skip section title rows
            if (label.StartsWith("II.") || label.StartsWith("III."))
                continue;

            // Detect sub-items (e.g. "5.1", "5.2")
            if (IsSubNumberedItem(label) && currentParent != null)
            {
                var childKey = $"ft_{sectionName.GetHashCode():X}_{tempKeyCounter++}";
                currentParent.Children.Add(new AdminFormFieldDto
                {
                    TempKey = childKey,
                    ParentTempKey = currentParent.TempKey,
                    Label = label,
                    FieldType = "textarea",
                    AssignedRole = assignedRole,
                    DisplayOrder = currentParent.Children.Count + 1,
                    IsRequired = false
                });
            }
            else if (IsNumberedItem(label) || label.StartsWith("-"))
            {
                // Check if text after "9." contains non-standard section (culture eval)
                var parentKey = $"ft_{sectionName.GetHashCode():X}_{tempKeyCounter++}";
                currentParent = new AdminFormFieldDto
                {
                    TempKey = parentKey,
                    Label = label,
                    FieldType = "textarea",
                    AssignedRole = assignedRole,
                    DisplayOrder = fieldOrder++,
                    IsRequired = false
                };
                fields.Add(currentParent);
            }
            else
            {
                // Continuation text or sub-item without numbering
                if (currentParent != null &&
                    (label.StartsWith("-") || label.StartsWith("Ghi") ||
                     label.StartsWith("Tóm tắt") || label.StartsWith("Liệt kê")))
                {
                    var childKey = $"ft_{sectionName.GetHashCode():X}_{tempKeyCounter++}";
                    currentParent.Children.Add(new AdminFormFieldDto
                    {
                        TempKey = childKey,
                        ParentTempKey = currentParent.TempKey,
                        Label = label,
                        FieldType = "textarea",
                        AssignedRole = assignedRole,
                        DisplayOrder = currentParent.Children.Count + 1,
                        IsRequired = false
                    });
                }
                else
                {
                    // Standalone text field
                    currentParent = new AdminFormFieldDto
                    {
                        TempKey = $"ft_{sectionName.GetHashCode():X}_{tempKeyCounter++}",
                        Label = label,
                        FieldType = "textarea",
                        AssignedRole = assignedRole,
                        DisplayOrder = fieldOrder++,
                        IsRequired = false
                    };
                    fields.Add(currentParent);
                }
            }
        }

        if (fields.Count == 0)
            return null;

        return new AdminFormSectionDto
        {
            SectionName = sectionName,
            SectionType = "freetext",
            EvaluatedBy = assignedRole,
            Weight = 0,
            DisplayOrder = order,
            FormFields = fields
        };
    }

    #endregion

    #region Parse Scoring Section (Mục III-b)

    private static List<AdminFormSectionDto> ParseScoringSection(
        IXLWorksheet ws, int startRow, int endRow, int startOrder)
    {
        var sections = new List<AdminFormSectionDto>();

        // Find criteria groups: rows with percentage in column 9 (I) that are group headers
        var currentGroup = (Name: "", Weight: 0m, EvaluatedBy: "direct_manager", Criteria: new List<AdminCriterionDto>());
        var criterionOrder = 1;
        var sectionOrder = startOrder;

        for (var r = startRow + 1; r <= endRow; r++)
        {
            var labelText = GetCellText(ws, r, 3);
            var weightText = GetCellText(ws, r, 9);

            if (string.IsNullOrWhiteSpace(labelText))
                continue;

            var label = labelText.Trim();

            // Skip header row "TIÊU CHÍ ĐÁNH GIÁ"
            if (label.Contains("TIÊU CHÍ ĐÁNH GIÁ"))
                continue;

            // Skip total row "TỔNG"
            if (label.Equals("TỔNG", StringComparison.OrdinalIgnoreCase))
                break;

            var weight = ParseWeight(weightText);

            // Detect group headers: "1. Hiệu quả công việc", "2. Kỹ năng..."
            // Group headers have weight and also have column headers "NLĐ đánh giá", "QLTT đánh giá" in col 10/11
            var col10 = GetCellText(ws, r, 10);
            var col11 = GetCellText(ws, r, 11);
            var isGroupHeader = IsNumberedItem(label) && weight > 0 &&
                (!string.IsNullOrWhiteSpace(col10) || !string.IsNullOrWhiteSpace(col11));

            // Fallback for cases where col10/col11 headers are merged/empty on the group header row
            if (!isGroupHeader && IsNumberedItem(label) && weight > 0)
            {
                isGroupHeader = true;
            }

            if (isGroupHeader)
            {
                // Save previous group
                if (!string.IsNullOrEmpty(currentGroup.Name) && currentGroup.Criteria.Count > 0)
                {
                    sections.Add(BuildCriteriaSection(currentGroup.Name, currentGroup.Weight,
                        currentGroup.EvaluatedBy, currentGroup.Criteria, sectionOrder++));
                }

                // Detect who evaluates: check col11 for "Ban NS" → hr
                var evaluatedBy = "direct_manager";
                if (!string.IsNullOrWhiteSpace(col11))
                {
                    var col11Upper = col11.Trim().ToUpperInvariant();
                    if (col11Upper.Contains("BAN NS") || col11Upper.Contains("NHÂN SỰ"))
                        evaluatedBy = "hr";
                }

                currentGroup = (label, weight, evaluatedBy, new List<AdminCriterionDto>());
                criterionOrder = 1;
            }
            else if (weight > 0 && !string.IsNullOrEmpty(currentGroup.Name))
            {
                // Sub-criterion (handles any prefix such as - or + or none)
                currentGroup.Criteria.Add(new AdminCriterionDto
                {
                    Name = label.TrimStart('-', '+', ' '),
                    MaxScore = 100,
                    Weight = weight,
                    DisplayOrder = criterionOrder++
                });
            }
        }

        // Save last group
        if (!string.IsNullOrEmpty(currentGroup.Name) && currentGroup.Criteria.Count > 0)
        {
            sections.Add(BuildCriteriaSection(currentGroup.Name, currentGroup.Weight,
                currentGroup.EvaluatedBy, currentGroup.Criteria, sectionOrder));
        }

        return sections;
    }

    private static AdminFormSectionDto BuildCriteriaSection(
        string name, decimal weight, string evaluatedBy,
        List<AdminCriterionDto> criteria, int order)
    {
        return new AdminFormSectionDto
        {
            SectionName = name,
            SectionType = "criteria",
            EvaluatedBy = evaluatedBy,
            Weight = weight,
            DisplayOrder = order,
            Criteria = criteria
        };
    }

    #endregion

    #region Helpers

    private static string GetCellText(IXLWorksheet ws, int row, int col)
    {
        try
        {
            var cell = ws.Cell(row, col);
            if (cell == null || cell.IsEmpty())
                return string.Empty;

            // For merged cells, get the value from the merged range's first cell
            if (cell.IsMerged())
            {
                var mergedRange = cell.MergedRange();
                if (mergedRange != null)
                {
                    var firstCell = mergedRange.FirstCell();
                    return firstCell.GetFormattedString().Trim();
                }
            }

            return cell.GetFormattedString().Trim();
        }
        catch
        {
            return string.Empty;
        }
    }

    private static decimal ParseWeight(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        // Handle "60%", "30%", etc.
        var cleaned = text.Trim().Replace("%", "").Replace(",", ".").Trim();
        if (decimal.TryParse(cleaned, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var value))
            return value;

        return 0;
    }

    private static bool IsNumberedItem(string label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return false;

        var trimmed = label.TrimStart();
        // Match "1.", "2.", ..., "9.", "10.", etc.
        for (var i = 0; i < trimmed.Length; i++)
        {
            if (char.IsDigit(trimmed[i]))
                continue;

            return i > 0 && (trimmed[i] == '.' || trimmed[i] == ')');
        }

        return false;
    }

    private static bool IsSubNumberedItem(string label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return false;

        var trimmed = label.TrimStart();
        // Match "5.1", "5.2", etc.
        var dotCount = 0;
        for (var i = 0; i < trimmed.Length && i < 6; i++)
        {
            if (char.IsDigit(trimmed[i]))
                continue;

            if (trimmed[i] == '.')
            {
                dotCount++;
                continue;
            }

            break;
        }

        return dotCount >= 2 || (dotCount == 1 && trimmed.Length > 2 && char.IsDigit(trimmed[0]) && trimmed[1] == '.' && char.IsDigit(trimmed[2]));
    }

    private static bool IsOptionalPurposeItem(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return false;

        var t = label.TrimStart();
        return t.StartsWith("5.", StringComparison.Ordinal)
               || t.StartsWith("5 ", StringComparison.Ordinal)
               || t.StartsWith("6.", StringComparison.Ordinal)
               || t.StartsWith("6 ", StringComparison.Ordinal)
               || t.StartsWith("7.", StringComparison.Ordinal);
    }

    private static string ExtractChoiceText(string text, string prefix)
    {
        var idx = text.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
            return string.Empty;

        var after = text[(idx + prefix.Length)..].Trim();
        // Take until next letter-paren pattern or end
        var endIdx = after.IndexOfAny(['\r', '\n']);
        if (endIdx > 0)
            after = after[..endIdx];

        return after.Trim().TrimEnd(':').Trim();
    }

    #endregion
}
