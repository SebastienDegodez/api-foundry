using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.TeamContext;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The adapters the proposal routes of the host compose (EP-014-S04): the team bindings an administrator sets, the
/// examples archive, the pull request's words from the message files.
/// </summary>
public sealed class ProposalAdaptersTests
{
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_team_space_reaches_the_repositories_bound_to_it_and_owns_them()
    {
        var bindings = SettingsAlone.Of("payments-team=payments/*, claims-team=claims/claim-api", "payments-team=contoso/Payments/*");

        Assert.True((await bindings.RepositoriesOfAsync(new TeamSpaceId("payments-team"), Token)).Covers(OrderApi));
        Assert.False((await bindings.RepositoriesOfAsync(new TeamSpaceId("claims-team"), Token)).Covers(OrderApi));
        Assert.Equal([new TeamSpaceId("payments-team")], (await bindings.OwnersAsync(Token)).OwnerOf(OrderApi).Teams);
    }

    [Fact]
    public async Task Without_binding_a_team_space_reaches_no_repository()
    {
        var bindings = SettingsAlone.Of(null, " ");

        Assert.False((await bindings.RepositoriesOfAsync(new TeamSpaceId("payments-team"), Token)).Covers(OrderApi));
    }

    [Fact]
    public void A_malformed_binding_stops_the_start_naming_its_setting()
    {
        var refused = Assert.Throws<ArgumentException>(() => ConfiguredTeamBindings.Of("payments/order-api", null));

        Assert.StartsWith("foundry.github.team-bindings: each entry is", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_pull_request_is_worded_from_the_message_files_of_its_language()
    {
        var wording = new MessagesPullRequestWording();

        Assert.Equal(MessageBundle.For(Language.French).Text("pr.title", "Order API 1.3"), wording.Title(Language.French, "Order API 1.3"));
        Assert.Equal(MessageBundle.For(Language.English).Text("pr.group.breaking", 2), wording.GroupHeading(Language.English, Severity.Breaking, 2));
    }
}
