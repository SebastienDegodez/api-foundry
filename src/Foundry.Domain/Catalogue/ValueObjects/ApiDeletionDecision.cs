using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>One entry of the journal of the deletions (A2.9): what was done, by whom and when. Appended, never rewritten.</summary>
public sealed record ApiDeletionDecision(ApiDeletionChange Change, ApiDeletionTrace Trace)
{
    internal ApiName Api() => Change.Api.Name;

    internal bool Deletes() => Change.Step == ApiDeletionStep.Deletion;
}
