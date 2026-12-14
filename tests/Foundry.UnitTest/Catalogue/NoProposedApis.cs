using Foundry.Application.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>No contract proposed from traffic in any team space: the catalogue of these scenarios lists the APIs of Microcks only.</summary>
internal sealed class NoProposedApis : IProposedApisGateway
{
    public static readonly NoProposedApis Instance = new();

    public IReadOnlyList<ProposedApiRecord> Proposed() => [];

    public ValueTask<IReadOnlyList<ProposedApiRecord>> ProposedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(Proposed());
}
