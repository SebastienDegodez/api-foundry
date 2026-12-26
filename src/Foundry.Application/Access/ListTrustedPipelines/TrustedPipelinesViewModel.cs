using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// The pipelines trusted with the contract of one API, or of every API, by API then by repository, and the decisions about them, the most recent first
/// (EP-007). <paramref name="Readable"/> is false for whoever is not to read those of this API: nothing else is then told.
/// <paramref name="Manageable"/> tells whether the caller may authorise and revoke here.
/// </summary>
public sealed record TrustedPipelinesViewModel(bool Readable, bool Manageable, IReadOnlyList<TrustedPipelineViewModel> Pipelines, IReadOnlyList<PipelineDecisionViewModel> Decisions)
{
    /// <summary>What whoever is not to read them gets, whether the API exists or not.</summary>
    internal static readonly TrustedPipelinesViewModel NotTheirs = new(false, false, [], []);

    internal static async Task<TrustedPipelinesViewModel> OfAsync(TrustedPipelines held, IPipelineSources sources, bool manageable, CancellationToken cancellationToken)
    {
        var trusted = held.InForce();
        var holdings = await PipelineHoldings.OfAsync(sources, trusted, cancellationToken);
        return new(true, manageable, [.. trusted.Select(pipeline => TrustedPipelineViewModel.Of(pipeline, held.HoldsTheSdk(pipeline.Access), holdings))], [.. held.Journal().Select(PipelineDecisionViewModel.Of)]);
    }
}

/// <summary>
/// A pipeline trusted with the contract of an API: its forge, its repository, who added it and when, none when Foundry did not keep it, and whether the
/// repository holds the SDK of the API. <paramref name="Suspended"/> tells that it reads nothing for now: the team that authorised it no longer has
/// both the API and the repository.
/// </summary>
public sealed record TrustedPipelineViewModel(string Api, string Forge, string Repository, string? Person, DateTimeOffset? At, bool Sdk, bool Suspended)
{
    internal static TrustedPipelineViewModel Of(TrustedPipeline pipeline, bool sdk, PipelineHoldings holdings)
    {
        var ((api, repository), (trace, grant)) = pipeline;
        return new(api.Value, repository.Forge.DisplayName, repository.Value, trace?.Person, trace?.At, sdk, !sdk && grant is not null && !holdings.Uphold(pipeline.Access, grant));
    }
}

/// <summary>One decision: who, when, which repository for which API, and whether it authorised it or revoked it.</summary>
public sealed record PipelineDecisionViewModel(string Person, DateTimeOffset At, string Api, string Repository, bool Authorised)
{
    internal static PipelineDecisionViewModel Of(PipelineDecision decision)
    {
        var (((api, repository), grant), (person, at)) = decision;
        return new(person, at, api.Value, repository.Value, grant is not null);
    }
}
