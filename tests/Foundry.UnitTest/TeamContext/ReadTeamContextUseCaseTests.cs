using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.TeamContext;
using static Foundry.Application.TeamSpace.TeamContextViewModel;

using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The whole answer of <c>get_team_context</c> for checkout-team (tests/Resources/team-context): each dictionary and memory
/// file with its field, values and credentials flag (a credential dictionary's values left out, NFR-04), the rules with their version, sets and levels, each skill with its
/// kind and origin; loyalty, without skill, and a space without rules.
/// </summary>
public sealed class ReadTeamContextUseCaseTests
{
    private static readonly string TeamSpaces = Path.Combine(AppContext.BaseDirectory, "AgentTeamContext", "team-spaces");
    private static readonly TeamSpaceId Checkout = new("checkout-team");

    private static ReadTeamContextUseCase Read(TeamSpaceId consented) => new(
        new FileSystemTeamFolder(TeamSpaces), new FileSystemTeamAuditRules(TeamSpaces), new FileSystemTeamSkills(TeamSpaces), SignedInUser.AgentOf(consented, [consented]));

    [Fact]
    public async Task It_answers_the_whole_context_of_the_consented_team_space()
    {
        var answer = await Read(Checkout).HandleAsync(new ReadTeamContextQuery(null), TestContext.Current.CancellationToken);

        Assert.Equal(
            new TeamContextViewModel(
                ["checkout-team"],
                new Context(
                    "checkout-team",
                    [new Values("devises.yaml", "currency", ["EUR", "GBP", "CHF"], false), new Values("test-logins.yaml", "password", [], true)],
                    [new Values("panier.yaml", "cart.expiry", ["le panier expire après 30 minutes"], false)],
                    new Rules(1, [], [new RuleLevel("montants en centimes", "error")]),
                    [new Skill("payment-test", "skill", "team", "écrire un test de paiement", "Un test de paiement envoie un montant en centimes, dans une devise du dictionnaire « devises ».")])),
            answer);
    }

    [Fact]
    public async Task It_never_answers_a_value_of_a_credential_dictionary()
    {
        var answer = await Read(Checkout).HandleAsync(new ReadTeamContextQuery(null), TestContext.Current.CancellationToken);

        Assert.DoesNotContain(answer.Asked!.Dictionaries.SelectMany(dictionary => dictionary.Items), value => value == "essai-checkout-1");
    }

    [Fact]
    public async Task A_team_space_without_skill_nor_memory_answers_them_empty()
    {
        var loyalty = new TeamSpaceId("loyalty");

        var answer = await Read(loyalty).HandleAsync(new ReadTeamContextQuery("loyalty"), TestContext.Current.CancellationToken);

        Assert.Empty(answer.Asked!.Skills);
        Assert.Empty(answer.Asked.Memory);
        Assert.Equal([new RuleLevel("points arrondis à l'entier", "warning")], answer.Asked.Rules!.Levels);
    }

    [Fact]
    public async Task A_team_space_without_audit_rules_answers_none()
    {
        var empty = new TeamSpaceId("no-folder-team");

        var answer = await Read(empty).HandleAsync(new ReadTeamContextQuery(null), TestContext.Current.CancellationToken);

        Assert.Equal(new Context("no-folder-team", [], [], null, []), answer.Asked);
    }
}
