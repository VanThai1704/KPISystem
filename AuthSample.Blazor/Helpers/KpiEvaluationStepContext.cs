using AuthSample.Blazor.Auth;
using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Helpers;

/// <summary>Facade quyền sửa phiếu trên UI — logic trong <see cref="EvaluationEditState"/>.</summary>
public sealed class KpiEvaluationStepContext
{
    private readonly KpiUserRoles _roles;
    private EvaluationEditState _state = null!;

    public KpiEvaluationStepContext(KpiUserRoles roles) => _roles = roles;

    public string ActiveStepRole => _state.ActiveStepRole;
    public bool IsStepCompleted => _state.IsStepCompleted;
    public bool HasCompletedMyStep => _state.HasCompletedMyStep;
    public bool IsNotMyTurnYet => _state.IsNotMyTurnYet;
    public bool IsAdminViewOnly => _state.IsAdminViewOnly;
    public bool IsParallelHrQlttWindow => _state.IsParallelHrQlttWindow;
    public bool IsParallelHrSmWindow => _state.IsParallelHrSmWindow;
    public bool IsDualHrQlttScoreWindow => _state.IsDualHrQlttScoreWindow;
    public bool IsDualHrSmScoreWindow => _state.IsDualHrSmScoreWindow;
    public bool IsMiddleManagerPipeline => _state.IsMiddleManagerPipeline;
    public bool IsEvaluateeSelfDeclarePhase => _state.IsEvaluateeSelfDeclarePhase;
    public bool IsSeniorManagerStep => _state.IsSeniorManagerStep;
    public bool UsesSeniorManagerActionBar => _state.UsesSeniorManagerActionBar;
    public bool ActiveStepCanReject => _state.ActiveStepCanReject;

    public void Refresh(EvaluationDto evaluation) => _state = EvaluationEditState.Create(evaluation, _roles);

    public IReadOnlyList<string> GetValidationRoles() => _state.GetValidationRoles();

    public bool CanEditColumn2(string evaluatedBy) => _state.CanEditColumn2(evaluatedBy);

    public bool CanEditSelfScore() => _state.CanEditSelfScore();

    public bool CanEditFreeTextField(string assignedRole) => _state.CanEditFreeTextField(assignedRole);

    public bool CanEditFreeTextFieldForUi(string assignedRole) =>
        CanEditFreeTextField(assignedRole) && !IsStepCompleted;

    public bool CanSubmitCurrentStep(EvaluationDto evaluation) => _state.CanSubmit(evaluation);
}
