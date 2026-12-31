// Bindings of agent-team-context.feature: what the tool get_team_context of API Foundry MCP answers the agent of Karim, at
// the use-case level (EP-002-S05, FR-203, FR-205, NFR-02). The tool calls GET /api/portal/agents/team-context on Karim's
// behalf; ReadTeamContextUseCase reads from his rights (SignedInUser here, the claims foundry_space and groups of his token
// in the instance) the team space he consented the agent for and the team spaces he belongs to now. The
// team folders are those of tests/Resources/team-context (checkout-team, loyalty, payments-team), read by the adapters of
// the instance: the dictionaries and the memory files, the rules of .foundry/rules/audit.yaml and the skills. The token,
// the gateway and the pages of the portal are the integration tests of API Foundry MCP and of the page « Connecter un agent ».
using System.Diagnostics.CodeAnalysis;
using System.Text.Encodings.Web;
using System.Text.Json;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.AgentTeamContext;

[Binding]
[Scope(Tag = "agent-team-context")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class AgentTeamContextSteps
{
    private static readonly string TeamSpaces = Path.Combine(AppContext.BaseDirectory, "AgentTeamContext", "team-spaces");

    private static readonly JsonSerializerOptions Written = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };


    private readonly List<TeamContextViewModel> answers = [];
    private TeamSpaceId? consented;
    private IReadOnlyList<TeamSpaceId> memberOf = [];

    [Given(@"^checkout-team a le dictionnaire « devises » \(EUR, GBP, CHF\), la règle « montants en centimes », l'entrée de mémoire « le panier expire après 30 minutes » et le skill « écrire un test de paiement »$")]
    public void CheckoutTeamHoldsItsContext() =>
        Assert.True(File.Exists(Path.Combine(TeamSpaces, "checkout-team", ".foundry", "dictionaries", "devises.yaml")), "the team folder of checkout-team is missing");

    [Given(@"^la règle « remboursement plafonné à 5 000 € » est dans le contexte de payments-team$")]
    public void PaymentsTeamHoldsTheWitness() =>
        Assert.Contains("remboursement plafonné à 5 000 €", File.ReadAllText(Path.Combine(TeamSpaces, "payments-team", ".foundry", "rules", "audit.yaml")), StringComparison.Ordinal);

    [Given(@"^l'agent de Karim, membre de ([a-z-]+), connecté par Karim pour ([a-z-]+)$")]
    public void TheAgentOfKarim(string member, string space)
    {
        memberOf = [new TeamSpaceId(member)];
        consented = new TeamSpaceId(space);
    }

    // The administration of the platform is a group of the identity that is no team space: the entry point never passes it.
    [Given(@"^l'agent de Karim, membre de ([a-z-]+) et de ([a-z-]+), administrateur de la plateforme, connecté par Karim pour ([a-z-]+)$")]
    public void TheAgentOfKarimOfTwoTeamsAndAdministrator(string first, string second, string space)
    {
        memberOf = [new TeamSpaceId(first), new TeamSpaceId(second)];
        consented = new TeamSpaceId(space);
    }

    [When(@"^l'agent demande le contexte de ([a-z-]+)$")]
    public Task TheAgentAsksTheContextOf(string team) => AskAsync(team);

    [When(@"^l'agent demande la liste des contextes d'équipe qu'il peut lire$")]
    public Task TheAgentAsksWhatItMayRead() => AskAsync(null);

    [When(@"^l'agent demande le contexte de ([a-z-]+), puis celui de « ([a-z-]+) »$")]
    public async Task TheAgentAsksTwoContexts(string first, string second)
    {
        await AskAsync(first);
        await AskAsync(second);
    }

    [When(@"^l'agent demande son contexte, puis celui de ([a-z-]+), puis la liste des contextes qu'il peut lire$")]
    public async Task TheAgentAsksEverything(string other)
    {
        await AskAsync(null);
        await AskAsync(other);
        await AskAsync(null);
    }

    [Then(@"^il reçoit le dictionnaire « ([^»]+) » \(([^)]+)\) de ([a-z-]+)$")]
    public void ItReceivesTheDictionary(string name, string values, string team)
    {
        var context = Context(team);
        var dictionary = Assert.Single(context.Dictionaries, found => Path.GetFileNameWithoutExtension(found.Name) == name);
        Assert.Equal(values.Split(", "), dictionary.Items);
    }

    [Then(@"^il reçoit la règle « ([^»]+) » de ([a-z-]+)$")]
    public void ItReceivesTheRule(string rule, string team)
    {
        var rules = Context(team).Rules ?? throw new Xunit.Sdk.XunitException($"no rule of {team} was received");
        Assert.Contains(rules.Levels, level => level.Rule == rule);
    }

    [Then(@"^il reçoit l'entrée de mémoire « ([^»]+) » de ([a-z-]+)$")]
    public void ItReceivesTheMemoryEntry(string entry, string team) =>
        Assert.Contains(Context(team).Memory, file => file.Items.Contains(entry));

    [Then(@"^il reçoit le skill « ([^»]+) » de ([a-z-]+)$")]
    public void ItReceivesTheSkill(string description, string team) =>
        Assert.Contains(Context(team).Skills, skill => skill.Description == description);

    [Then(@"^la liste contient ([a-z-]+) seul$")]
    public void TheListHoldsOnly(string team) => Assert.Equal([team], Answer().Readable);

    [Then(@"^l'agent ne reçoit le contexte ni de ([a-z-]+) ni d'aucune autre équipe$")]
    public void NoOtherContextIsReceived(string other)
    {
        var answer = Answer();
        Assert.DoesNotContain(other, answer.Readable);
        Assert.Equal(consented!.Value, answer.Asked?.Team);
    }

    [Then(@"^les deux réponses sont identiques$")]
    public void BothAnswersAreIdentical()
    {
        Assert.Equal(2, answers.Count);
        Assert.Equal(answers[0], answers[1]);
        Assert.Equal(Json(answers[0]), Json(answers[1]));
    }

    [Then(@"^aucun dictionnaire, mémoire, règle ni skill de ([a-z-]+) n'est renvoyé$")]
    public void NothingOfTheTeamIsReturned(string team)
    {
        Assert.All(answers, answer => Assert.Null(answer.Asked));
        Assert.All(answers, answer => Assert.DoesNotContain(team, Json(answer), StringComparison.Ordinal));
        Assert.All(answers, answer => Assert.DoesNotContain("moyens-de-paiement", Json(answer), StringComparison.Ordinal));
    }

    [Then(@"^le texte « ([^»]+) » n'apparaît dans aucune réponse$")]
    public void TheTextIsInNoAnswer(string text)
    {
        Assert.Equal(3, answers.Count);
        Assert.Equal("checkout-team", answers[0].Asked?.Team);
        Assert.All(answers, answer => Assert.DoesNotContain(text, Json(answer), StringComparison.Ordinal));
    }

    private async Task AskAsync(string? team) =>
        answers.Add(await new ReadTeamContextUseCase(
            new FileSystemTeamFolder(TeamSpaces), new FileSystemTeamAuditRules(TeamSpaces), new FileSystemTeamSkills(TeamSpaces), SignedInUser.AgentOf(consented, memberOf))
            .HandleAsync(new ReadTeamContextQuery(team), TestContext.Current.CancellationToken));

    private TeamContextViewModel Answer() => Assert.Single(answers);

    private TeamContextViewModel.Context Context(string team)
    {
        var context = Answer().Asked ?? throw new Xunit.Sdk.XunitException($"no context was received, {team} was asked");
        Assert.Equal(team, context.Team);
        return context;
    }

    private static string Json(TeamContextViewModel answer) => JsonSerializer.Serialize(answer, Written);
}
