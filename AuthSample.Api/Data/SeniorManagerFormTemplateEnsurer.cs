using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Data;

/// <summary>
/// Biểu mẫu BM đánh giá QL cấp cao (HĐQT, BĐH) — tách hoàn toàn template Nhân viên và QLCT.
/// Quy trình: QLTT (nếu có) đánh giá → QLCC phê duyệt kết quả.
/// </summary>
public static class SeniorManagerFormTemplateEnsurer
{
    private const string TemplateName = FormTemplateNames.QlCapCao;

    public static void Ensure(ApplicationDbContext db)
    {
        var existing = db.FormTemplates
            .Include(t => t.Workflow)
            .ThenInclude(w => w!.Steps)
            .Include(t => t.Sections)
            .ThenInclude(s => s.FormFields)
            .FirstOrDefault(t =>
                t.TargetRole == RoleConstants.SeniorManager
                && t.Name == TemplateName);

        existing ??= db.FormTemplates
            .Include(t => t.Workflow)
            .ThenInclude(w => w!.Steps)
            .Include(t => t.Sections)
            .ThenInclude(s => s.FormFields)
            .FirstOrDefault(t => t.TargetRole == RoleConstants.SeniorManager);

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

        if (template.RequiresDirectMgr != false)
        {
            template.RequiresDirectMgr = false;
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

        var qlttStep = steps.FirstOrDefault(s =>
            string.Equals(s.AssignedRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase));
        if (qlttStep != null)
        {
            if (!string.Equals(qlttStep.StepName, QlttStepName, StringComparison.Ordinal)
                || !qlttStep.CanReject)
            {
                ApplyQlttStep(qlttStep);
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
            StepDescription = "Quản lý cấp cao tự kê khai và tự chấm điểm",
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
        step.StepDescription = "Quản lý cấp cao tự kê khai và tự chấm điểm";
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

    private static bool IsEvaluateeSelfDeclareSection(FormSection section) =>
        section.SectionName.Contains("KÊ KHAI", StringComparison.OrdinalIgnoreCase)
        || section.SectionName.Contains("NHẬN XÉT", StringComparison.OrdinalIgnoreCase);

    private const string WorkflowDescription = "Nhân sự tự nhận xét → QLTT đánh giá (nếu có) → QLCC phê duyệt";
    private const string SelfDeclareStepName = "Nhân sự tự đánh giá";
    private const string QlttStepName = "QLTT đánh giá";
    private const string QlccStepName = "QLCC phê duyệt";

    private static void SeedNew(ApplicationDbContext db)
    {
        var workflow = new WorkflowTemplate
        {
            Name = "Quy trình đánh giá QL cấp cao",
            Description = WorkflowDescription,
            TargetRole = RoleConstants.SeniorManager,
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
                StepDescription = "Quản lý cấp cao tự kê khai và tự nhận xét",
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
            TargetRole = RoleConstants.SeniorManager,
            Workflow = workflow,
            RequiresDirectMgr = false, // QLTT không bắt buộc
            RequiresHr = false,
            RequiresSeniorMgr = true,
            IsActive = true,
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        db.FormTemplates.Add(template);

        var declareSection = new FormSection
        {
            Template = template,
            SectionName = "I. CÁ NHÂN TỰ NHẬN XÉT (TỰ PHÊ)",
            SectionType = "freetext",
            EvaluatedBy = RoleConstants.Employee,
            Weight = 0,
            DisplayOrder = 0
        };
        var mgrTextSection = new FormSection
        {
            Template = template,
            SectionName = "II. QUẢN LÝ TRỰC TIẾP ĐÁNH GIÁ",
            SectionType = "freetext",
            EvaluatedBy = RoleConstants.MiddleManager,
            Weight = 0,
            DisplayOrder = 1
        };
        var secWork = new FormSection
        {
            Template = template,
            SectionName = "1. Quản lý công việc",
            SectionType = "criteria",
            EvaluatedBy = RoleConstants.MiddleManager,
            Weight = 50.00m,
            DisplayOrder = 2
        };
        var secPeople = new FormSection
        {
            Template = template,
            SectionName = "2. Quản lý nhân viên",
            SectionType = "criteria",
            EvaluatedBy = RoleConstants.MiddleManager,
            Weight = 20.00m,
            DisplayOrder = 3
        };
        var secCompliance = new FormSection
        {
            Template = template,
            SectionName = "3. Tính tuân thủ và tương tác",
            SectionType = "criteria",
            EvaluatedBy = RoleConstants.MiddleManager,
            Weight = 20.00m,
            DisplayOrder = 4
        };
        var secCulture = new FormSection
        {
            Template = template,
            SectionName = "4. Đánh giá kỹ năng, hiểu biết văn hóa, tham gia phong trào tập thể",
            SectionType = "criteria",
            EvaluatedBy = RoleConstants.MiddleManager,
            Weight = 10.00m,
            DisplayOrder = 5
        };

        db.FormSections.AddRange(
            declareSection, mgrTextSection, secWork, secPeople, secCompliance, secCulture);

        SeedDeclarationFields(db, declareSection);
        SeedManagerTextFields(db, mgrTextSection);
        SeedCriteria(db, secWork, secPeople, secCompliance, secCulture);

        db.SaveChanges();
    }

    private static void SeedDeclarationFields(ApplicationDbContext db, FormSection section)
    {
        var labels = new[]
        {
            "1. Lĩnh vực công việc được giao (phạm vi phụ trách, mục tiêu năm)",
            "2. Kết quả công việc đã hoàn thành với từng vai trò",
            "3. Những công việc chưa hoàn thành, nguyên nhân và phương án giải quyết",
            "4. Kế hoạch triển khai công việc trong thời gian tới",
            "5. Nhận định chung về những vấn đề tồn tại/bất cập, đề xuất phương án",
            "6. Các sáng kiến/thành tích vượt trội (nếu có)",
            "7. Nhận định lãnh đạo đồng cấp và nhân sự do mình quản lý:",
            "10. Đề xuất, kiến nghị (nếu có)"
        };

        for (var i = 0; i < labels.Length; i++)
        {
            // Trọng số các mục từ 1 đến 5 là bắt buộc
            var isRequired = i < 5;
            var fieldType = (i == 6) ? "group" : "textarea";
            AddField(db, section, labels[i], fieldType, RoleConstants.Employee, i + 1, null, isRequired);
        }

        var fields = db.FormFields.Local.ToList();
        var item7 = fields.FirstOrDefault(f => f.Section == section && f.Label.StartsWith("7."));

        if (item7 != null)
        {
            var order = 1;
            foreach (var label in new[]
                     {
                         "+ Lãnh đạo đồng cấp:",
                         "+ Nhân viên quan tâm đề cử:",
                         "+ Nhân viên đề nghị kỷ luật:"
                     })
            {
                AddField(db, section, label, "textarea", RoleConstants.Employee, order++, item7, false);
            }
        }

        var groupField = AddField(db, section, "8. Các sai phạm/vi phạm trong quá trình thực hiện công việc", "group",
            RoleConstants.Employee, 9, null, false);

        var subLabels = new[]
        {
            "8.1 Các sai phạm/vi phạm",
            "8.2 Nguyên nhân",
            "8.3 Hậu quả/Thiệt hại (nếu có)",
            "8.4 Giải pháp khắc phục",
            "8.5 Đề xuất hình thức kỷ luật "
        };
        for (var i = 0; i < subLabels.Length; i++)
            AddField(db, section, subLabels[i], "textarea", RoleConstants.Employee, i + 1, groupField, false);

        var cultureGroup = AddField(db, section, "9. Đánh giá kỹ năng/hiểu biết văn hóa", "group",
            RoleConstants.Employee, 10, null, false);

        foreach (var (label, idx) in new[]
                 {
                     ("- Văn hóa doanh nghiệp:", 1),
                     ("- Kỹ năng mềm: Lãnh đạo, thuyết trình , lập kế hoạch…", 2),
                     ("- Đọc, hiểu Báo cáo tài chính doanh nghiệp: ", 3)
                 })
        {
            AddField(db, section, label, "textarea", RoleConstants.Employee, idx, cultureGroup, false);
        }
    }

    private static void SeedManagerTextFields(ApplicationDbContext db, FormSection section)
    {
        var labels = new[]
        {
            "1. Khả năng đảm nhận vị trí công việc ",
            "2. Thái độ và trách nhiệm cá nhân đối với tổ chức",
            "3. Những mặt hạn chế cần khắc phục/điều chỉnh",
            "4. Bổ sung ý kiến thành viên HĐQT/HĐCV (nếu có)"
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
            (secWork, "Kết quả sản xuất kinh doanh toàn hệ thống (so với kế hoạch bán niên/ kế hoạch năm)", 30, 1),
            (secWork, "Các công việc được giao theo lĩnh vực phụ trách", 30, 2),
            (secWork, "Chất lượng, hiệu quả công việc đạt được", 30, 3),
            (secWork, "Sáng tạo, đổi mới trong công việc", 10, 4),
            
            (secPeople, "Năng lực lãnh đạo; tạo động lực; gắn kết; phân quyền – kiểm soát ", 25, 1),
            (secPeople, "Đào tạo, phát triển, kế thừa; chuẩn hóa đội ngũ", 25, 2),
            (secPeople, "Lập kế hoạch, tổ chức, điều phối nguồn lực; quản trị theo mục tiêu", 25, 3),
            (secPeople, "Tạo động lực cho nhân viên", 25, 4),
            
            (secCompliance, "Tuân thủ, chấp hành sự phân công của cấp trên, quy trình, quy định của Công ty", 20, 1),
            (secCompliance, "Tương tác nội bộ, với cấp trên: rõ ràng, minh bạch", 20, 2),
            (secCompliance, "Tương tác nội bộ, với ngang cấp: chia sẻ, hợp tác", 20, 3),
            (secCompliance, "Tương tác nội bộ, với cấp dưới: hỗ trợ, công bằng ", 20, 4),
            (secCompliance, "Tương tác với bên ngoài (cơ quan nhà nước/đối tác…): uy tín, thiện cảm", 20, 5),
            
            (secCulture, "Am hiểu, truyền đạt văn hóa Đèo Cả", 25, 1),
            (secCulture, "Kỹ năng mềm: lãnh đạo, thuyết trình, lập kế hoạch…", 25, 2),
            (secCulture, "Đọc, hiểu báo cáo Tài chính doanh nghiệp, dòng tiền, hiệu quả vốn", 25, 3),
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
