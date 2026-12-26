using Foundry.Application.Catalogue.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;

namespace Foundry.UnitTest.Authorization;

/// <summary>The proposals as a contributor of the team changes them, for the scenarios whose subject is not the rights.</summary>
internal static class ProposalsToChange
{
    public static IProposalAccess ToChange(this IProposalRepository proposals) => new ProposalAccess(proposals, Contributor.OfTheTeam, new Unowned());
}

/// <summary>The APIs no team owns: those a scenario names, none otherwise.</summary>
internal sealed class Unowned : IUnownedApis
{
    public HashSet<ApiName> Names { get; } = [];

    public Task<IReadOnlySet<ApiName>> UnownedAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlySet<ApiName>>(Names);
}
