namespace AuthSample.Api.Dtos;

public sealed class SubmitScoreDto
{
    public int EvaluationId { get; set; }
    public int CriteriaId { get; set; }
    public decimal Score { get; set; }
    public string? Comment { get; set; }
}
