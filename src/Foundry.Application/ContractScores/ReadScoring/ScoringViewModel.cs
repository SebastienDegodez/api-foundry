using Foundry.Domain.ContractScores;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Where the scoring of the last contract of an API stands: the version of this contract, its state (<c>to-do</c>, <c>done</c>,
/// <c>verified</c>, <c>failed</c>), and whether the person who reads it may try again. To do or failed, the score shown is not
/// the one of this contract.
/// </summary>
public sealed record ScoringViewModel(string Version, string State, bool CanRestart)
{
    internal static ScoringViewModel Of(ScoringTask task, bool owner) => new(
        task.Text.Api.Version.Value,
        task.Progress.State switch
        {
            ScoringState.ToDo => "to-do",
            ScoringState.Done => "done",
            ScoringState.Verified => "verified",
            ScoringState.Failed => "failed",
            _ => throw new ArgumentOutOfRangeException(nameof(task), task.Progress.State, null),
        },
        owner && task.Progress.State is ScoringState.Failed);
}
