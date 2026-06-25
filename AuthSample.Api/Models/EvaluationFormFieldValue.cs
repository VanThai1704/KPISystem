namespace AuthSample.Api.Models;

/// <summary>
/// Giá trị nhập liệu cho từng FormField (section freetext) theo từng phiếu đánh giá.
/// </summary>
public sealed class EvaluationFormFieldValue
{
    public int Id { get; set; }
    public int EvaluationId { get; set; }
    public int FormFieldId { get; set; }
    public string? Value { get; set; }
    public int UpdatedByUserId { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Evaluation Evaluation { get; set; } = null!;
    public FormField FormField { get; set; } = null!;
}
