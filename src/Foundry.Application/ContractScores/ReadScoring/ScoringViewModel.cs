using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Where the scoring of the last contract of an API stands: the version of this contract, its state (<c>to-do</c>, <c>done</c>,
/// <c>verified</c>, <c>failed</c>), and whether the person who reads it may try again. To do or failed, the score shown is not
/// the one of this contract.
/// </summary>
public sealed record ScoringViewModel(string Version, string State, bool CanRestart)
{
    /// <summary>The state of the version the catalogue shows, to do until a scoring knows it.</summary>
    internal static ScoringViewModel Of(ApiIdentity shown, ScoringTask? task, bool mayChange)
    {
        var state = task?.Text.Api == shown ? task.Progress.State : ScoringState.ToDo;
        return new(shown.Version.Value, CodeOf(state), mayChange && state is ScoringState.Failed);
    }

    private static string CodeOf(ScoringState state) => state switch
    {
        ScoringState.ToDo => "to-do",
        ScoringState.Done => "done",
        ScoringState.Verified => "verified",
        ScoringState.Failed => "failed",
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };
}
