using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.MigrationGuides;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>What the pass of the partner views reads in a test: these operations through the real adapter, and no guide, no end of service, no consumer, team nor name of a space but those given.</summary>
internal static class PartnerContentOf
{
    internal static IPartnerContentSources Nothing => Of(new NoKeptOperations());

    internal static IPartnerContentSources Of(
        IKeptApiOperationsGateway operations, IKeptMigrationGuideReviewsGateway? reviews = null, IKeptServiceEndsGateway? ends = null, ITeamSpaceNames? teams = null, IGivenSpaceNames? spaces = null) =>
        new PartnerContentSources(operations, reviews ?? new KeptReviews(), ends ?? new NoServiceEnds(), operations as IKeptConsumersGateway ?? new NoConsumers(), teams ?? new TeamsKnown(), spaces ?? new NoSpaces());

    private sealed class NoServiceEnds : IKeptServiceEndsGateway
    {
        public Task<ServiceEndAnnouncements> ReadAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult(ServiceEndAnnouncements.None);
    }

    private sealed class NoSpaces : IGivenSpaceNames
    {
        public Task<IReadOnlyList<string>?> EverGivenAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>?>([]);
    }

    private sealed class NoConsumers : IKeptConsumersGateway
    {
        public Task<IReadOnlyList<string>?> ConsumersAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>?>([]);
    }
}

/// <summary>The team spaces and their services Team context knows by these names; nothing readable once <see cref="Unreadable"/>.</summary>
internal sealed class TeamsKnown(params string[] names) : ITeamSpaceNames
{
    internal bool Unreadable { get; set; }

    /// <summary>How many times they were read.</summary>
    internal int Reads { get; private set; }

    /// <summary>The repositories bound to them.</summary>
    internal IReadOnlyList<RepositoryName> Repositories { get; init; } = [];

    public ValueTask<KnownTeamNames?> KnownAsync(CancellationToken cancellationToken)
    {
        Reads++;
        return ValueTask.FromResult(Unreadable ? null : new KnownTeamNames(names, Repositories));
    }
}
