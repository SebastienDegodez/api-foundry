using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>One entry of the journal of the recette address of an API: the address replaced and the new one, who decided it and when. Appended, never rewritten.</summary>
public sealed record RecetteDecision(RecetteChange Change, RecetteTrace Trace)
{
    /// <summary>Whether the team it was decided for is one of this owner.</summary>
    internal bool IsBy(ApiOwner owner) => owner.Teams.Contains(Trace.By.Team);
}
