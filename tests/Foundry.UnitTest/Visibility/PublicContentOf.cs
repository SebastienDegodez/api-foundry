using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.PartnerChanges;

namespace Foundry.UnitTest.Visibility;

/// <summary>What the writing of the « public » view reads: these operations, the names of these teams and these partner companies.</summary>
internal static class PublicContentOf
{
    internal static IPublicContentSources Of(IKeptApiOperationsGateway operations, ITeamSpaceNames? teams = null, params PartnerCompany[] companies) =>
        new PublicContentSources(PartnerContentOf.Of(operations, teams: teams), new PartnersOf(companies));
}
