using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>A team space already has as many evolutions of this API in review as its owner team reads (<see cref="EvolutionsInReview.Most"/>).</summary>
public sealed class TooManyEvolutionsInReviewException(ApiName api) : Exception(Reason)
{
    public const string Reason = "TooManyEvolutionsInReview";

    public ApiName Api { get; } = api;
}
