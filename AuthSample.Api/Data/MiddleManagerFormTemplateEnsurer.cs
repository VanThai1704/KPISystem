using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Data;

/// <summary>
/// Biểu mẫu BM đánh giá QL cấp trung (HCNS-04-02) — tách hoàn toàn template Nhân viên.
/// Quy trình: QLTT đánh giá → QLCC phê duyệt kết quả.
/// </summary>
public static class MiddleManagerFormTemplateEnsurer
{
    private const string TemplateName = FormTemplateNames.QlCapTrung;
    private const string LegacyTemplateName = "BM đánh giá QL cấp trung (HCNS-04-02)";

    public static void Ensure(ApplicationDbContext db)
    {
        var existing = db.FormTemplates
            .Include(t => t.Workflow)
            .ThenInclude(w => w!.Steps)
            .Include(t => t.Sections)
            .ThenInclude(s => s.FormFields)
            .FirstOrDefault(t =>
                t.TargetRole == RoleConstants.MiddleManager
                && (t.Name == TemplateName || t.Name == LegacyTemplateName));

        existing ??= db.FormTemplates
            .Include(t => t.Workflow)
            .ThenInclude(w => w!.Steps)
            .Include(t => t.Sections)
            .ThenInclude(s => s.FormFields)
            .FirstOrDefault(t => t.TargetRole == RoleConstants.MiddleManager);

        if (existing == null)
        {
            SeedNew(db);
            return;
        }

        SyncExisting(db, existing);
    }

    private static void SyncExisting(ApplicationDbContext db, FormTemplate template)
    {
        var changed = false;

        if (!string.Equals(template.Name, TemplateName, StringComparison.Ordinal))
        {
            template.Name = TemplateName;
            changed = true;
        }

        if (template.RequiresSeniorMgr != true)
        {
            template.RequiresSeniorMgr = true;
            changed = true;
        }

        if (template.Workflow != null)
        {
            if (template.Workflow.Description != WorkflowDescription)
            {
                template.Workflow.Description = WorkflowDescription;
                changed = true;
            }

            changed |= SyncWorkflowSteps(template.Workflow);
        }

        changed |= EnsureDeclarationItem7Subfields(db, template);
        changed |= EnsureSalaryAdjustmentItem5(db, template);
        changed |= EnsurePurposeItems67(db, template);
        changed |= ReorderPurposeTopLevelFields(template);

        foreach (var section in template.Sections)
        {
            var expectedRole = ExpectedSectionEvaluator(section);
            if (!string.Equals(section.EvaluatedBy, expectedRole, StringComparison.OrdinalIgnoreCase))
            {
                section.EvaluatedBy = expectedRole;
                changed = true;
            }

            var expectedFieldRole = ExpectedFieldRole(section);
            foreach (var field in section.FormFields)
            {
                if (!string.Equals(field.AssignedRole, expectedFieldRole, StringComparison.OrdinalIgnoreCase))
                {
                    field.AssignedRole = expectedFieldRole;
                    changed = true;
                }
            }
        }

        if (changed)
            db.SaveChanges();
    }

    private static bool SyncWorkflowSteps(WorkflowTemplate workflow)
    {
        var changed = EnsureSelfDeclareWorkflowStep(workflow);
        var steps = workflow.Steps.OrderBy(s => s.StepOrder).ToList();

        var selfStep = steps.FirstOrDefault(s =>
            string.Equals(s.AssignedRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase));
        if (selfStep != null && !string.Equals(selfStep.StepName, SelfDeclareStepName, StringComparison.Ordinal))
        {
            ApplySelfDeclareStep(selfStep);
            changed = true;
        }

        if (steps.Count >= 2
            && string.Equals(steps[1].AssignedRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase))
        {
            if (!string.Equals(steps[1].StepName, QlttStepName, StringComparison.Ordinal)
                || !steps[1].CanReject)
            {
                ApplyQlttStep(steps[1]);
                changed = true;
            }
        }
        else if (steps.Count >= 1
                 && string.Equals(steps[0].AssignedRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase))
        {
            if (!string.Equals(steps[0].StepName, QlttStepName, StringComparison.Ordinal)
                || !steps[0].CanReject)
            {
                ApplyQlttStep(steps[0]);
                changed = true;
            }
        }

        var qlccStep = steps.FirstOrDefault(s =>
            string.Equals(s.AssignedRole, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase));
        if (qlccStep != null
            && (qlccStep.Weight != 0m || !string.Equals(qlccStep.StepName, QlccStepName, StringComparison.Ordinal)))
        {
            ApplyQlccApprovalStep(qlccStep);
            changed = true;
        }

        return changed;
    }

    private static bool EnsureSelfDeclareWorkflowStep(WorkflowTemplate workflow)
    {
        if (workflow.Steps.Any(s =>
                string.Equals(s.AssignedRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase)))
            return false;

        foreach (var step in workflow.Steps)
            step.StepOrder++;

        workflow.Steps.Add(new WorkflowStep
        {
            Workflow = workflow,
            StepOrder = 0,
            StepName = SelfDeclareStepName,
            StepDescription = "Nhân sự được đánh giá tự kê khai và tự chấm điểm",
            AssignedRole = RoleConstants.Employee,
            Weight = 0.00m,
            IsRequired = true,
            CanReject = false,
            DueDays = 7
        });

        return true;
    }

    private static void ApplySelfDeclareStep(WorkflowStep step)
    {
        step.StepName = SelfDeclareStepName;
        step.StepDescription = "Nhân sự được đánh giá tự kê khai và tự chấm điểm";
        step.AssignedRole = RoleConstants.Employee;
        step.Weight = 0.00m;
        step.IsRequired = true;
        step.CanReject = false;
        step.DueDays = 7;
    }

    private static void ApplyQlttStep(WorkflowStep step)
    {
        step.StepName = QlttStepName;
        step.StepDescription = "QLTT chấm điểm, nhận xét và hoàn thiện nội dung đánh giá";
        step.AssignedRole = RoleConstants.MiddleManager;
        step.Weight = 100.00m;
        step.IsRequired = true;
        step.CanReject = true;
        step.DueDays = 7;
    }

    private static void ApplyQlccApprovalStep(WorkflowStep step)
    {
        step.StepName = QlccStepName;
        step.StepDescription = "QLCC phê duyệt kết quả đánh giá";
        step.AssignedRole = RoleConstants.SeniorManager;
        step.Weight = 0.00m;
        step.IsRequired = true;
        step.CanReject = true;
        step.DueDays = 5;
    }

    private const string SalaryAdjustmentParentLabel = "5. Đánh giá để đề xuất điều chỉnh lương";
    private const string SalaryLevelChildLabel = "Mức lương đề xuất điều chỉnh:";

    private static void SeedSalaryAdjustmentItem5(ApplicationDbContext db, FormSection section, ref int order)
    {
        var parent = AddField(db, section, SalaryAdjustmentParentLabel, "checkbox",
            RoleConstants.Employee, order++, null, false);
        AddField(db, section, SalaryLevelChildLabel, "text",
            RoleConstants.Employee, 1, parent, false);
    }

    private static bool EnsureSalaryAdjustmentItem5(ApplicationDbContext db, FormTemplate template)
    {
        var purposeSection = template.Sections
            .FirstOrDefault(s => s.SectionName.Contains("MỤC ĐÍCH", StringComparison.OrdinalIgnoreCase));
        if (purposeSection == null)
            return false;

        var item5 = purposeSection.FormFields.FirstOrDefault(f =>
            f.ParentFieldId == null
            && f.Label.Contains("điều chỉnh lương", StringComparison.OrdinalIgnoreCase));
        if (item5 == null)
            return false;

        var hasSalaryChild = purposeSection.FormFields.Any(f =>
            f.ParentFieldId == item5.Id
            && f.Label.Contains("Mức lương đề xuất", StringComparison.OrdinalIgnoreCase));

        if (string.Equals(item5.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase) && hasSalaryChild)
            return false;

        var changed = false;

        if (!string.Equals(item5.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase))
        {
            item5.FieldType = "checkbox";
            item5.Label = SalaryAdjustmentParentLabel;
            changed = true;
        }

        if (!hasSalaryChild)
        {
            db.FormFields.Add(new FormField
            {
                Section = purposeSection,
                ParentField = item5,
                Label = SalaryLevelChildLabel,
                FieldType = "text",
                AssignedRole = RoleConstants.Employee,
                DisplayOrder = 1,
                IsRequired = false
            });
            changed = true;
        }

        return changed;
    }

    /// <summary>Bổ sung ô ghi chú cho mục 6 và mục 7 (DB cũ chỉ có checkbox).</summary>
    private static bool EnsurePurposeItems67(ApplicationDbContext db, FormTemplate template)
    {
        var purposeSection = template.Sections
            .FirstOrDefault(s => s.SectionName.Contains("MỤC ĐÍCH", StringComparison.OrdinalIgnoreCase));
        if (purposeSection == null)
            return false;

        var changed = false;
        var fields = purposeSection.FormFields.ToList();

        // --- Mục 6: thêm ô ghi chú nếu thiếu ---
        var item6 = fields.FirstOrDefault(f =>
            f.ParentFieldId == null
            && f.Label.Contains("chi trả tiền thưởng", StringComparison.OrdinalIgnoreCase));
        if (item6 != null && !fields.Any(f => f.ParentFieldId == item6.Id && IsTextLike(f)))
        {
            AddField(db, purposeSection, PurposeItem6DetailLabel, "textarea", item6.AssignedRole, 1, item6, false);
            changed = true;
        }

        // --- Mục 7: đảm bảo là group và có ô ghi chú dưới a/b ---
        var item7 = fields.FirstOrDefault(f =>
            f.ParentFieldId == null
            && f.Label.Contains("chấm dứt HĐLĐ", StringComparison.OrdinalIgnoreCase));
        if (item7 != null)
        {
            if (!string.Equals(item7.FieldType, "group", StringComparison.OrdinalIgnoreCase))
            {
                item7.FieldType = "group";
                changed = true;
            }

            var options = fields
                .Where(f => f.ParentFieldId == item7.Id
                            && string.Equals(f.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase))
                .ToList();
            foreach (var option in options)
            {
                if (!fields.Any(f => f.ParentFieldId == option.Id && IsTextLike(f)))
                {
                    AddField(db, purposeSection, PurposeItem7DetailLabel, "textarea", option.AssignedRole, 1, option, false);
                    changed = true;
                }
            }
        }

        return changed;
    }

    /// <summary>Sắp lại DisplayOrder các mục cha của Section "MỤC ĐÍCH" theo số nhãn (1→7).</summary>
    private static bool ReorderPurposeTopLevelFields(FormTemplate template)
    {
        var purposeSection = template.Sections
            .FirstOrDefault(s => s.SectionName.Contains("MỤC ĐÍCH", StringComparison.OrdinalIgnoreCase));
        if (purposeSection == null)
            return false;

        var ordered = purposeSection.FormFields
            .Where(f => f.ParentFieldId == null)
            .OrderBy(f => ExtractLeadingNumber(f.Label) ?? int.MaxValue)
            .ToList();

        var changed = false;
        for (var i = 0; i < ordered.Count; i++)
        {
            var expected = i + 1;
            if (ordered[i].DisplayOrder != expected)
            {
                ordered[i].DisplayOrder = expected;
                changed = true;
            }
        }

        return changed;
    }

    private static int? ExtractLeadingNumber(string label)
    {
        var match = System.Text.RegularExpressions.Regex.Match(label, @"^\s*(\d+)");
        return match.Success ? int.Parse(match.Groups[1].Value) : null;
    }

    private static bool IsTextLike(FormField field) =>
        string.Equals(field.FieldType, "text", StringComparison.OrdinalIgnoreCase)
        || string.Equals(field.FieldType, "textarea", StringComparison.OrdinalIgnoreCase);

    private static bool EnsureDeclarationItem7Subfields(ApplicationDbContext db, FormTemplate template)
    {
        var declareSection = template.Sections
            .FirstOrDefault(s => s.SectionName.Contains("KÊ KHAI", StringComparison.OrdinalIgnoreCase));
        if (declareSection == null)
            return false;

        if (declareSection.FormFields.Any(f =>
                f.Label.Contains("Lãnh đạo đồng cấp", StringComparison.OrdinalIgnoreCase)
                || f.Label.StartsWith("+ Lãnh đạo", StringComparison.OrdinalIgnoreCase)))
            return false;

        var item7 = declareSection.FormFields
            .FirstOrDefault(f => f.Label.StartsWith("7.", StringComparison.Ordinal) && f.ParentFieldId == null);
        if (item7 == null)
            return false;

        if (string.Equals(item7.FieldType, "textarea", StringComparison.OrdinalIgnoreCase))
            item7.FieldType = "group";

        var order = 1;
        foreach (var label in new[]
                 {
                     "+ Lãnh đạo:",
                     "+ Nhân viên quan tâm đề cử:",
                     "+ Nhân viên đề nghị kỷ luật:"
                 })
        {
            db.FormFields.Add(new FormField
            {
                Section = declareSection,
                ParentField = item7,
                Label = label,
                FieldType = "textarea",
                AssignedRole = RoleConstants.Employee,
                DisplayOrder = order++,
                IsRequired = false
            });
        }

        return true;
    }

    private static string ExpectedSectionEvaluator(FormSection section)
    {
        if (IsEvaluateeSelfDeclareSection(section))
            return RoleConstants.Employee;

        if (section.SectionName.Contains("QUẢN LÝ TRỰC TIẾP", StringComparison.OrdinalIgnoreCase)
            || string.Equals(section.SectionType, "criteria", StringComparison.OrdinalIgnoreCase))
            return RoleConstants.MiddleManager;

        return section.EvaluatedBy;
    }

    private static string ExpectedFieldRole(FormSection section)
    {
        if (IsEvaluateeSelfDeclareSection(section))
            return RoleConstants.Employee;

        if (section.SectionName.Contains("QUẢN LÝ TRỰC TIẾP", StringComparison.OrdinalIgnoreCase))
            return RoleConstants.MiddleManager;

        return section.EvaluatedBy;
    }

    /// <summary>Giống phiếu NV: NS được đánh giá điền mục I và kê khai (bước Employee).</summary>
    private static bool IsEvaluateeSelfDeclareSection(FormSection section) =>
        section.SectionName.Contains("MỤC ĐÍCH", StringComparison.OrdinalIgnoreCase)
        || section.SectionName.Contains("KÊ KHAI", StringComparison.OrdinalIgnoreCase);

    private const string WorkflowDescription = "Nhân sự tự đánh giá → QLTT đánh giá → QLCC phê duyệt";
    private const string SelfDeclareStepName = "Nhân sự tự đánh giá";
    private const string QlttStepName = "QLTT đánh giá";
    private const string QlccStepName = "QLCC phê duyệt";

    private static void SeedNew(ApplicationDbContext db)
    {
        var workflow = new WorkflowTemplate
        {
            Name = "Quy trình đánh giá QL cấp trung",
            Description = WorkflowDescription,
            TargetRole = RoleConstants.MiddleManager,
            TotalWeight = 100.00m,
            IsActive = true,
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        db.WorkflowTemplates.Add(workflow);

        db.WorkflowSteps.AddRange(
            new WorkflowStep
            {
                Workflow = workflow,
                StepOrder = 0,
                StepName = SelfDeclareStepName,
                StepDescription = "Nhân sự được đánh giá tự kê khai và tự chấm điểm",
                AssignedRole = RoleConstants.Employee,
                Weight = 0.00m,
                IsRequired = true,
                CanReject = false,
                DueDays = 7
            },
            new WorkflowStep
            {
                Workflow = workflow,
                StepOrder = 1,
                StepName = QlttStepName,
                StepDescription = "QLTT chấm điểm, nhận xét và hoàn thiện nội dung đánh giá",
                AssignedRole = RoleConstants.MiddleManager,
                Weight = 100.00m,
                IsRequired = true,
                CanReject = true,
                DueDays = 7
            },
            new WorkflowStep
            {
                Workflow = workflow,
                StepOrder = 2,
                StepName = QlccStepName,
                StepDescription = "QLCC phê duyệt kết quả đánh giá",
                AssignedRole = RoleConstants.SeniorManager,
                Weight = 0.00m,
                IsRequired = true,
                CanReject = true,
                DueDays = 5
            });

        var template = new FormTemplate
        {
            Name = TemplateName,
            TargetRole = RoleConstants.MiddleManager,
            Workflow = workflow,
            RequiresDirectMgr = true,
            RequiresHr = false,
            RequiresSeniorMgr = true,
            IsActive = true,
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        db.FormTemplates.Add(template);

        var purposeSection = new FormSection
        {
            Template = template,
            SectionName = "I. MỤC ĐÍCH ĐÁNH GIÁ",
            SectionType = "freetext",
            EvaluatedBy = RoleConstants.Employee,
            Weight = 0,
            DisplayOrder = 0
        };
        var declareSection = new FormSection
        {
            Template = template,
            SectionName = "II. NHÂN SỰ KÊ KHAI",
            SectionType = "freetext",
            EvaluatedBy = RoleConstants.Employee,
            Weight = 0,
            DisplayOrder = 1
        };
        var mgrTextSection = new FormSection
        {
            Template = template,
            SectionName = "III. QUẢN LÝ TRỰC TIẾP ĐÁNH GIÁ",
            SectionType = "freetext",
            EvaluatedBy = RoleConstants.MiddleManager,
            Weight = 0,
            DisplayOrder = 2
        };
        var secWork = new FormSection
        {
            Template = template,
            SectionName = "1. Quản lý công việc",
            SectionType = "criteria",
            EvaluatedBy = RoleConstants.MiddleManager,
            Weight = 50.00m,
            DisplayOrder = 3
        };
        var secPeople = new FormSection
        {
            Template = template,
            SectionName = "2. Quản lý nhân viên",
            SectionType = "criteria",
            EvaluatedBy = RoleConstants.MiddleManager,
            Weight = 20.00m,
            DisplayOrder = 4
        };
        var secCompliance = new FormSection
        {
            Template = template,
            SectionName = "3. Tính tuân thủ và tương tác",
            SectionType = "criteria",
            EvaluatedBy = RoleConstants.MiddleManager,
            Weight = 20.00m,
            DisplayOrder = 5
        };
        var secCulture = new FormSection
        {
            Template = template,
            SectionName = "4. Đánh giá kỹ năng, hiểu biết văn hóa, tham gia phong trào tập thể",
            SectionType = "criteria",
            EvaluatedBy = RoleConstants.MiddleManager,
            Weight = 10.00m,
            DisplayOrder = 6
        };

        db.FormSections.AddRange(
            purposeSection, declareSection, mgrTextSection, secWork, secPeople, secCompliance, secCulture);

        SeedPurposeFields(db, purposeSection);
        SeedDeclarationFields(db, declareSection);
        SeedManagerTextFields(db, mgrTextSection);
        SeedCriteria(db, secWork, secPeople, secCompliance, secCulture);

        db.SaveChanges();
    }

    // Mục 6/7 phiếu QL cấp trung — cùng cấu trúc text/ghi chú như phiếu NV.
    private const string PurposeItem6Label =
        "6. Đánh giá mức độ hoàn thành công việc để chi trả tiền thưởng định kỳ (6 tháng/lần)";
    private const string PurposeItem6DetailLabel = "Nội dung đánh giá / ghi chú (nếu có):";
    private const string PurposeItem7Label = "7. Đánh giá đề xuất chấm dứt HĐLĐ";
    private const string PurposeItem7OptionA = "a) Đồng ý:";
    private const string PurposeItem7OptionB = "b) Không đồng ý:";
    private const string PurposeItem7DetailLabel = "Ghi chú:";

    private static void SeedPurposeFields(ApplicationDbContext db, FormSection section)
    {
        var order = 1;
        foreach (var (group, a, b) in new[]
                 {
                     ("1. Đánh giá sau thử việc", "a) Ký HĐLĐ", "b) Không Ký HĐLĐ"),
                     ("2. Đánh giá tái ký hợp đồng lao động", "a) Ký HĐLĐ", "b) Không Ký HĐLĐ"),
                     ("3. Đánh giá để Bổ nhiệm", "a) Đồng ý", "b) Không đồng ý"),
                     ("4. Đánh giá để Miễn nhiệm", "a) Đồng ý", "b) Không đồng ý")
                 })
        {
            var groupField = AddField(db, section, group, "group", RoleConstants.Employee, order++, null, false);
            AddField(db, section, a, "checkbox", RoleConstants.Employee, 1, groupField, false);
            AddField(db, section, b, "checkbox", RoleConstants.Employee, 2, groupField, false);
        }

        // Thứ tự đúng theo BM: 5 (điều chỉnh lương) → 6 (thưởng định kỳ) → 7 (chấm dứt HĐLĐ).
        SeedSalaryAdjustmentItem5(db, section, ref order);
        SeedPurposeItem6(db, section, ref order);
        SeedPurposeItem7(db, section, ref order);
    }

    private static void SeedPurposeItem6(ApplicationDbContext db, FormSection section, ref int order)
    {
        var item6 = AddField(db, section, PurposeItem6Label, "checkbox", RoleConstants.Employee, order++, null, false);
        AddField(db, section, PurposeItem6DetailLabel, "textarea", RoleConstants.Employee, 1, item6, false);
    }

    private static void SeedPurposeItem7(ApplicationDbContext db, FormSection section, ref int order)
    {
        var item7 = AddField(db, section, PurposeItem7Label, "group", RoleConstants.Employee, order++, null, false);
        var optionA = AddField(db, section, PurposeItem7OptionA, "checkbox", RoleConstants.Employee, 1, item7, false);
        AddField(db, section, PurposeItem7DetailLabel, "textarea", RoleConstants.Employee, 1, optionA, false);
        var optionB = AddField(db, section, PurposeItem7OptionB, "checkbox", RoleConstants.Employee, 2, item7, false);
        AddField(db, section, PurposeItem7DetailLabel, "textarea", RoleConstants.Employee, 1, optionB, false);
    }

    private static void SeedDeclarationFields(ApplicationDbContext db, FormSection section)
    {
        var labels = new[]
        {
            "1. Lĩnh vực công việc được giao",
            "2. Kết quả công việc đã hoàn thành",
            "3. Những công việc chưa hoàn thành, nguyên nhân và phương án giải quyết",
            "4. Kế hoạch triển khai công việc trong thời gian tới",
            "5. Nhận định chung về những vấn đề tồn tại/bất cập, đề xuất phương án",
            "6. Các sáng kiến/thành tích vượt trội (nếu có)",
            "7. Nhận định từ lãnh đạo đồng cấp và cấp dưới",
            "10. Đề xuất, kiến nghị (nếu có)"
        };

        for (var i = 0; i < labels.Length; i++)
            AddField(db, section, labels[i], "textarea", RoleConstants.Employee, i + 1, null, i < 5);

        var groupField = AddField(db, section, "8. Các sai phạm/vi phạm trong quá trình thực hiện công việc", "group",
            RoleConstants.Employee, 9, null, false);

        var subLabels = new[]
        {
            "8.1 Các sai phạm/vi phạm",
            "8.2 Nguyên nhân",
            "8.3 Hậu quả/Thiệt hại (nếu có)",
            "8.4 Giải pháp khắc phục",
            "8.5 Đề xuất hình thức kỷ luật"
        };
        for (var i = 0; i < subLabels.Length; i++)
            AddField(db, section, subLabels[i], "textarea", RoleConstants.Employee, i + 1, groupField, false);

        var cultureGroup = AddField(db, section, "9. Đánh giá kỹ năng/hiểu biết văn hóa", "group",
            RoleConstants.Employee, 10, null, false);

        foreach (var (label, idx) in new[]
                 {
                     ("Văn hóa doanh nghiệp:", 1),
                     ("Kỹ năng mềm: Lãnh đạo, thuyết trình, lập kế hoạch…", 2),
                     ("Khác (nếu có):", 3)
                 })
        {
            AddField(db, section, label, "textarea", RoleConstants.Employee, idx, cultureGroup, false);
        }
    }

    private static void SeedManagerTextFields(ApplicationDbContext db, FormSection section)
    {
        var labels = new[]
        {
            "1. Khả năng đảm nhận vị trí công việc",
            "2. Thái độ và trách nhiệm cá nhân đối với tổ chức",
            "3. Những mặt hạn chế cần khắc phục/điều chỉnh",
            "4. Ý kiến khác (nếu có) và Đề xuất"
        };

        for (var i = 0; i < labels.Length; i++)
            AddField(db, section, labels[i], "textarea", RoleConstants.MiddleManager, i + 1, null, i < 3);
    }

    private static void SeedCriteria(
        ApplicationDbContext db,
        FormSection secWork,
        FormSection secPeople,
        FormSection secCompliance,
        FormSection secCulture)
    {
        (FormSection section, string name, decimal weight, int order)[] rows =
        {
            (secWork, "Kết quả sản xuất kinh doanh (so với kế hoạch bán niên/kế hoạch năm)", 30, 1),
            (secWork, "Các công việc được giao theo lĩnh vực phụ trách", 30, 2),
            (secWork, "Chất lượng, hiệu quả công việc đạt được", 30, 3),
            (secWork, "Sáng tạo, đổi mới trong công việc", 10, 4),
            (secPeople, "Năng lực lãnh đạo, quản lý", 25, 1),
            (secPeople, "Đào tạo, phát triển và hướng dẫn nhân viên", 25, 2),
            (secPeople, "Lập kế hoạch và tổ chức công việc", 25, 3),
            (secPeople, "Tạo động lực cho nhân viên", 25, 4),
            (secCompliance, "Tuân thủ, chấp hành sự phân công của cấp trên, quy trình, quy định của Công ty", 20, 1),
            (secCompliance, "Tương tác với cấp trên: rõ ràng, minh bạch", 20, 2),
            (secCompliance, "Tương tác với ngang cấp: chia sẻ, hợp tác", 20, 3),
            (secCompliance, "Tương tác với cấp dưới: hỗ trợ, công bằng", 20, 4),
            (secCompliance, "Tương tác với bên ngoài: tạo được thiện cảm, đáng tin cậy", 20, 5),
            (secCulture, "Am hiểu, truyền đạt văn hóa Đèo Cả", 25, 1),
            (secCulture, "Kỹ năng mềm: lãnh đạo, thuyết trình, lập kế hoạch…", 25, 2),
            (secCulture, "Đọc, hiểu báo cáo Tài chính doanh nghiệp", 25, 3),
            (secCulture, "Mức độ tham gia các phong trào/tập thể", 25, 4)
        };

        foreach (var (section, name, weight, order) in rows)
        {
            db.Criteria.Add(new Criterion
            {
                Section = section,
                Name = name,
                MaxScore = 100,
                Weight = weight,
                DisplayOrder = order
            });
        }
    }

    private static FormField AddField(
        ApplicationDbContext db,
        FormSection section,
        string label,
        string fieldType,
        string assignedRole,
        int displayOrder,
        FormField? parent,
        bool isRequired)
    {
        var field = new FormField
        {
            Section = section,
            ParentField = parent,
            Label = label,
            FieldType = fieldType,
            AssignedRole = assignedRole,
            DisplayOrder = displayOrder,
            IsRequired = isRequired
        };
        db.FormFields.Add(field);
        return field;
    }
}
