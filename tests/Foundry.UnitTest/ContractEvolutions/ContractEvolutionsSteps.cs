using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.Authorization;
using Microsoft.Extensions.Configuration;
using Reqnroll;

// Bindings of contract-evolutions.feature (FR-204, FR-205) at the use-case level (ProposeContractEvolutionUseCase, ListContractEvolutionsUseCase):
// the catalogue tells the contract in force and who owns it now, the contract is read by the real readers, the evolutions are kept in memory.
namespace Foundry.UnitTest.ContractEvolutions;

[Binding]
[Scope(Tag = "contract-evolutions")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ContractEvolutionsSteps : IWrittenContracts, IApisOfTeamSpace, IContractEvolutionRepository, IDecisionClock
{
    private const string Enumeration = "enum: [CUSTOMER_REQUEST, FRAUD]";

    private static readonly ApiName Payments = new("acme-payments");

    private readonly List<ContractEvolution> kept = [];
    private string owner = "payments-team";
    private string contract = "";
    private Exception? missing;
    private DateTimeOffset now = new(2027, 1, 12, 9, 0, 0, TimeSpan.Zero);
    private Exception? refusal;

    [Given(@"^le contrat d'acme-payments 2\.3\.0, de payments-team :$")]
    public void TheContract(string text) => contract = text.ReplaceLineEndings("\n") + "\n";

    [Given(@"^le fichier du contrat commence par une marque d'ordre des octets, puis par le commentaire « (.+) »$")]
    public void WithAByteOrderMark(string comment) => contract = $"\uFEFF# {comment}\n{contract}";

    [Given(@"^le fichier du contrat a les fins de ligne de Windows$")]
    public void WithWindowsLineEnds() => contract = contract.ReplaceLineEndings("\r\n");

    [Given(@"^le contrat d'acme-payments est « (.+) »$")]
    public void AnotherContract(string text) => contract = text;

    [Given(@"^checkout-team a déjà (\d+) propositions en revue pour acme-payments$")]
    public async Task AlreadyProposed(int evolutions)
    {
        foreach (var value in Enumerable.Range(1, evolutions))
        {
            await AddAsync($"V{value}", "Karim", "checkout-team");
            Assert.Null(refusal);
        }
    }

    [Given(@"^le catalogue ne donne à Karim aucun contrat d'acme-payments$")]
    public void NoContract() => missing = new NoContractInForceException(Payments);

    [Given(@"^Microcks ne répond pas$")]
    public void NoMicrocks() => missing = new ContractInForceUnreadableException(Payments);

    [Given(@"^le contrat d'acme-payments n'est pas du YAML$")]
    public void NotYaml() => contract = "openapi: [3.0.3 # oubli\n" + Enumeration;

    [Given(@"^l'agent de Karim a proposé d'ajouter « (\w+) » le 2027-01-12 à (\d+) h$")]
    public async Task ProposedAt(string value, int hour)
    {
        now = new(2027, 1, 12, hour, 0, 0, TimeSpan.Zero);
        await AddAsync(value, "Karim", "checkout-team");
    }

    [When(@"^l'agent claude-code de Karim, de checkout-team, propose le 2027-01-12 à 9 h, parce que « (.+) » :$")]
    public Task HeProposesBecause(string reason, Table edits) => ProposeAsync(edits, reason);

    [When(@"^l'agent de Karim propose :$")]
    public Task HeProposes(Table edits) => ProposeAsync(edits, "besoin de checkout");

    [When(@"^l'agent de Karim propose deux fois d'ajouter « (\w+) »$")]
    public async Task HeProposesTwice(string value)
    {
        await AddAsync(value, "Karim", "checkout-team");
        Assert.Null(refusal);
        now = now.AddMinutes(1);
        await AddAsync(value, "Karim", "checkout-team");
        Assert.Null(refusal);
        Assert.Equal(now.AddMinutes(-1), Assert.Single(kept).File().Filed.At);
    }

    [When(@"^l'agent de Karim propose de nouveau la première$")]
    public Task HeProposesTheFirstAgain() => AddAsync("V1", "Karim", "checkout-team");

    [When(@"^l'agent de Karim propose d'ajouter « (\w+) »$")]
    public Task HeAdds(string value) => AddAsync(value, "Karim", "checkout-team");

    [When(@"^l'agent de (Karim|Lina|Paula), de ([a-z-]+), propose d'ajouter « (\w+) »$")]
    public Task SomeoneAdds(string person, string team, string value) => AddAsync(value, person, team);

    [When(@"^l'agent de Léa, de Lumen Bank propose d'ajouter « (\w+) »$")]
    public Task LeaAdds(string value) => ProposeAsync(Adding(value), "Léa", "checkout-team", PartnerUser.Of("lumen-bank"));

    [When(@"^l'agent de Sophie, sans équipe propose d'ajouter « (\w+) »$")]
    public Task SophieAdds(string value) => ProposeAsync(Adding(value), "Sophie", "checkout-team", SignedInUser.MemberOf());

    [When(@"^l'agent de Omar, lecteur de checkout-team propose d'ajouter « (\w+) »$")]
    public Task OmarAdds(string value) => ProposeAsync(Adding(value), "Omar", "checkout-team", SignedInUser.ReaderOf("checkout-team"));

    [When(@"^acme-payments passe à ([a-z-]+)$")]
    public void AnotherOwner(string team) => owner = team;

    [When(@"^Karim, de checkout-team, demande les propositions de payments-team$")]
    public async Task HeAsksThoseOfAnotherTeam() => refusal = await Record.ExceptionAsync(() => ListAsync("payments-team", SignedInUser.MemberOf("checkout-team")));

    [Then(@"^([a-z-]+) a (\d+) propositions? à relire$")]
    public async Task HasToReview(string team, int evolutions) => Assert.Equal(evolutions, (await ListAsync(team)).Count);

    [Then(@"^elle porte sur acme-payments 2\.3\.0, vient de checkout-team, de Karim et de claude-code, le 2027-01-12 à 9 h$")]
    public async Task ItSaysWho()
    {
        var evolution = Assert.Single(await ListAsync(owner));
        Assert.Equal(ApiIdentity.Of("acme-payments", "2.3.0"), evolution.Subject.Api);
        Assert.Equal(new FiledEvolution(new EvolutionAuthor(new TeamSpaceId("checkout-team"), new ProposingAgent("Karim", "claude-code")), now), evolution.Filed);
    }

    [Then(@"^sa raison est « (.+) »$")]
    public async Task ItSaysWhy(string reason) => Assert.Equal(reason, Assert.Single(await ListAsync(owner)).Subject.Rationale.Reason);

    [Then(@"^son changement (\d+) se lit à partir de la ligne (\d+) :$")]
    public async Task AChangeReads(int number, int line, string lines)
    {
        var passage = Assert.Single(await ListAsync(owner)).Subject.Rationale.Changes[number - 1].Passage;
        Assert.Equal(lines.ReplaceLineEndings("\n"), string.Join('\n', Diff.Of(passage.Lines)));
        Assert.Equal(line, passage.Line);
    }

    [Then(@"^il lit « (\w*) ?»$")]
    public void HeReads(string reason) => Assert.Equal(reason.Length == 0 ? null : reason, refusal?.Message);

    [Then(@"^il lit « (\w+) » pour le changement (\d+)$")]
    public void HeReadsTheEdit(string reason, int edit)
    {
        HeReads(reason);
        Assert.Equal(edit, refusal switch
        {
            EvolutionPassageNotFoundException absent => absent.Edit,
            EvolutionPassageAmbiguousException ambiguous => ambiguous.Edit,
            EvolutionChangesNothingException same => same.Edit,
            _ => 0,
        });
    }

    [Then(@"^il lit « EvolutionEditsOverlap » pour le changement (\d+) et (\d+)$")]
    public void HeReadsTheEdits(int former, int next) => Assert.Equal((former, next), Assert.IsType<EvolutionEditsOverlapException>(refusal).Edits);

    [Then(@"^([a-z-]+) lit les ajouts ([A-Z, ]+)$")]
    public async Task ReadsInThisOrder(string team, string values) =>
        Assert.Equal(values.Split(", "), (await ListAsync(team)).Select(evolution => evolution.Subject.Rationale.Changes[0].Edit.After.Split(", ")[^1].TrimEnd(']')));

    [Then(@"^payments-team les lit dans le même ordre, même rangées autrement$")]
    public async Task ReadsInTheSameOrder()
    {
        var read = (await ListAsync(owner)).Select(evolution => evolution.Id).ToArray();
        kept.Reverse();
        Assert.Equal(5, read.Length);
        Assert.Equal(read, (await ListAsync(owner)).Select(evolution => evolution.Id));
    }

    Task<WrittenContract> IWrittenContracts.InForceAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        missing is null ? Task.FromResult(new WrittenContract(ApiIdentity.Of(api.Value, "2.3.0"), contract)) : Task.FromException<WrittenContract>(missing);

    Task<IReadOnlyList<ApiName>> IApisOfTeamSpace.OwnedByAsync(TeamSpaceId space, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ApiName>>(space.Value == owner ? [Payments] : []);

    Task IContractEvolutionRepository.AddAsync(ContractEvolution evolution, CancellationToken cancellationToken)
    {
        kept.Add(evolution);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<ContractEvolution>> IContractEvolutionRepository.AboutAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ContractEvolution>>([.. kept.Where(evolution => apis.Contains(evolution.File().Subject.Api.Name))]);

    // The decision of the owner team has its own scenarios (contract-evolution-review.feature).
    Task<IReadOnlyList<ContractEvolution>> IContractEvolutionRepository.ProposedByAsync(TeamSpaceId space, CancellationToken cancellationToken) => throw new NotSupportedException();

    Task IContractEvolutionRepository.SaveAsync(ContractEvolution evolution, CancellationToken cancellationToken) => throw new NotSupportedException();

    DateTimeOffset IDecisionClock.Now() => now;

    private static ValueList<ContractEdit> Adding(string value) => [new ContractEdit(Enumeration, $"enum: [CUSTOMER_REQUEST, FRAUD, {value}]")];

    private Task AddAsync(string value, string person, string team) => ProposeAsync(Adding(value), person, team, SignedInUser.MemberOf(team));

    private Task ProposeAsync(Table edits, string reason) => ProposeAsync(
        [.. edits.Rows.Select(row => new ContractEdit(Written(row["avant"]), Written(row["après"])))], "Karim", "checkout-team", SignedInUser.MemberOf("checkout-team"), reason);

    private static string Written(string cell) => cell.Replace("\\n", "\n", StringComparison.Ordinal);

    private async Task ProposeAsync(ValueList<ContractEdit> edits, string person, string team, IUserAuthorization user, string reason = "besoin de checkout")
    {
        var contracts = new CatalogueEvolvedContracts(this, new ContractIdentities(ContractShapesByKind.From(new ConfigurationBuilder().Build())));
        var command = new ProposeContractEvolutionCommand(new EvolutionAuthor(new TeamSpaceId(team), new ProposingAgent(person, "claude-code")), Payments, new EvolutionRequest(reason, edits));
        refusal = await Record.ExceptionAsync(() => new ProposeContractEvolutionUseCase(contracts, this, this, user).HandleAsync(command, TestContext.Current.CancellationToken));
    }

    private Task<ValueList<ContractEvolutionViewModel>> ListAsync(string team) => ListAsync(team, SignedInUser.ReaderOf(team));

    private async Task<ValueList<ContractEvolutionViewModel>> ListAsync(string team, IUserAuthorization user) =>
        (await new ListContractEvolutionsUseCase(this, this, user).HandleAsync(new ListContractEvolutionsQuery(new TeamSpaceId(team)), TestContext.Current.CancellationToken)).Evolutions;
}
