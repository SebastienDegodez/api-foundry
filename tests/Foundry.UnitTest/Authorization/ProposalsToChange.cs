using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Proposals;

namespace Foundry.UnitTest.Authorization;

/// <summary>The proposals as a contributor of the team changes them, for the scenarios whose subject is not the rights.</summary>
internal static class ProposalsToChange
{
    public static IProposalAccess ToChange(this IProposalRepository proposals) => new ProposalAccess(proposals, Contributor.OfTheTeam);
}
