using System.Collections.Generic;

namespace AuthSample.Blazor.Models;

public sealed class AdminFormTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TargetRole { get; set; } = string.Empty;
    public int WorkflowId { get; set; }
    public string? WorkflowName { get; set; }
    public bool RequiresDirectMgr { get; set; }
    public bool RequiresHr { get; set; }
    public bool RequiresSeniorMgr { get; set; }
    public bool IsActive { get; set; } = true;
    public List<AdminFormSectionDto> Sections { get; set; } = new();
}

public sealed class AdminFormSectionDto
{
    public int Id { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public string SectionType { get; set; } = "criteria";
    public string EvaluatedBy { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public int DisplayOrder { get; set; }
    public List<AdminCriterionDto> Criteria { get; set; } = new();
    public List<AdminFormFieldDto> FormFields { get; set; } = new();
}

public sealed class AdminCriterionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal MaxScore { get; set; } = 10;
    public decimal Weight { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class WorkflowTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TargetRole { get; set; } = string.Empty;
}

public sealed class AdminFormFieldDto
{
    public int Id { get; set; }
    public int? ParentFieldId { get; set; }

    /// <summary>Temporary client-side key to link children before IDs are assigned.</summary>
    public string? TempKey { get; set; }

    /// <summary>TempKey of the parent field.</summary>
    public string? ParentTempKey { get; set; }

    public string Label { get; set; } = string.Empty;
    public string FieldType { get; set; } = "textarea";
    public string AssignedRole { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsRequired { get; set; }
    public List<AdminFormFieldDto> Children { get; set; } = new();
}

public sealed class ExcelImportResultDto
{
    public string FileName { get; set; } = string.Empty;
    public bool Success { get; set; }
    public int? TemplateId { get; set; }
    public string? Error { get; set; }
}

public sealed class ExcelImportResponseDto
{
    public string Message { get; set; } = string.Empty;
    public bool IsZip { get; set; }
    public int? TemplateId { get; set; }
    public List<ExcelImportResultDto> Results { get; set; } = new();
}
