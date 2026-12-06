using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="ListDivergenceFollowUpsUseCase"/> (E2.6, E2.10, E2.13): the team's mode and update mode, the
/// treatment of each rule, the APIs whose mode it overrides, the follow-up of each divergence it sees, and how many raise
/// an alert. Nothing fails, nothing is opened by itself.
/// </summary>
public sealed record DivergenceFollowUpsViewModel(
    string Mode,
    string Update,
    ValueList<DivergenceFollowUpsViewModel.RuleTreatmentView> Rules,
    ValueList<DivergenceFollowUpsViewModel.ApiModeView> Apis,
    ValueList<FollowUpViewModel> FollowUps,
    int Alerts)
{
    /// <summary>The treatment of one rule of the catalogue (E2.6).</summary>
    public sealed record RuleTreatmentView(string Rule, string Treatment);

    /// <summary>One API whose mode the team overrides (E2.10).</summary>
    public sealed record ApiModeView(string ApiName, string ApiVersion, string Mode);
}
