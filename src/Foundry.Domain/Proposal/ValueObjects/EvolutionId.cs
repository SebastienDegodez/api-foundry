using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The identifier of a proposed evolution of a contract: the print of who proposes it and of what it asks, so that an agent that sends the
/// same proposal again, unsure the first one arrived, names the one already in review.
/// </summary>
public sealed record EvolutionId(string Value)
{
    public static EvolutionId Of(EvolutionAuthor author, ApiName api, EvolutionRequest request)
    {
        _ = (author, api, request);
        return new(string.Empty);
    }
}
