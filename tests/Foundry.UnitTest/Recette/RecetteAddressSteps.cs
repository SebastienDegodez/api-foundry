using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.PartnerOpenings;
using Reqnroll;

// Bindings of recette-address.feature: the recette address of an API at the use-case level (FR-502). The catalogue is in memory,
// the decisions in the real file journal, in a temporary directory. The journal and the refusals are written with the
// product's French labels (MessageBundle), the dates read in UTC.
namespace Foundry.UnitTest.Recette;

[Binding]
[Scope(Tag = "recette-address")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class RecetteAddressSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string Owner = "payments-team";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly ApiName Payments = new("acme-payments");

    private readonly KeptApis catalogue = new();
    private readonly PassTime clock = new();
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-recette-").FullName;
    private string? refusal;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^acme-payments de payments-team dans la vue interne du catalogue$")]
    public void TheCatalogueHolds() => catalogue.Hold(Payments, Owner);

    [Given(@"^acme-payments est privée à payments-team$")]
    public void TheApiIsPrivate() => catalogue.MakePrivate(Payments, Owner);

    [Given(@"^Inès, de payments-team, déclare « (.+) » le (\S+)$")]
    [When(@"^Inès, de payments-team, déclare « (.+) » le (\S+)$")]
    public Task InesDeclares(string address, string day) => DecideAsync("Inès", Owner, address, day);

    [When(@"^Inès, de payments-team, retire l'adresse le (\S+)$")]
    public Task InesWithdraws(string day) => DecideAsync("Inès", Owner, null, day);

    [When(@"^(Inès|Karim), de (\S+), tente de déclarer « (.+) » le (\S+)$")]
    public async Task SomeoneTriesToDeclare(string person, string team, string address, string day) =>
        refusal = await RefusalOf(() => DecideAsync(person, team, address, day));

    [When(@"^Karim, de (\S+), tente de retirer l'adresse le (\S+)$")]
    public async Task KarimTriesToWithdraw(string team, string day) => refusal = await RefusalOf(() => DecideAsync("Karim", team, null, day));

    [When(@"^Karim, de (\S+), ouvre la recette d'acme-payments$")]
    public async Task KarimOpens(string team) => refusal = await RefusalOf(() => ReadAsync(team));

    [Then(@"^Karim, de (\S+), lit l'adresse de recette « (.+) » sans pouvoir la changer$")]
    public async Task KarimReads(string team, string address)
    {
        var read = await ReadAsync(team);
        Assert.Equal((address, null), (read.Address, read.Team));
    }

    [Then(@"^acme-payments n'a pas d'adresse de recette$")]
    public async Task NoAddress()
    {
        var read = await ReadAsync(Owner);
        Assert.Equal((null, Owner), (read.Address, read.Team));
    }

    [Then(@"^le journal de la recette affiche « (.+) »$")]
    public async Task TheJournalShows(string line)
    {
        var decision = (await ReadAsync(Owner)).Decisions[0];
        Assert.Equal(Owner, decision.Team);
        Assert.Equal(line, French.Text("ui.recette.decision", decision.Person, decision.At.ToString(Day, CultureInfo.InvariantCulture), Shown(decision.From), Shown(decision.To)));
    }

    [Then(@"^le journal de la recette compte (\d+) décisions$")]
    public async Task TheJournalCounts(int count) => Assert.Equal(count, (await ReadAsync(Owner)).Decisions.Count);

    [Then(@"^la (?:déclaration|lecture) est refusée avec « (.+) »$")]
    public void Refused(string reason) => Assert.StartsWith(reason, refusal ?? "acceptée");

    [Then(@"^le refus ne répète pas « (.+) »$")]
    public void TheRefusalNeverRepeats(string address) => Assert.DoesNotContain(address, refusal, StringComparison.OrdinalIgnoreCase);

    [Then(@"^le journal de décisions de payments-team porte la recette d'acme-payments déclarée par Inès le (\S+)$")]
    public async Task TheJournalOfTheTeamHolds(string day) =>
        Assert.Equal(new TeamRecetteDecisionViewModel(Payments, "Inès", At(day), true), Assert.Single(await TeamJournalAsync(Owner)));

    [Then(@"^le journal de décisions de (\S+) ne porte aucune recette$")]
    public async Task TheJournalOfAnotherTeamHoldsNone(string team) => Assert.Empty(await TeamJournalAsync(team));

    private async Task<IReadOnlyList<TeamRecetteDecisionViewModel>> TeamJournalAsync(string team)
    {
        var none = new NoPartnerDecisions();
        return (await new ListTeamPartnerDecisionsUseCase(catalogue, none, none, Journal(), SignedInUser.MemberOf(team))
            .HandleAsync(new ListTeamPartnerDecisionsQuery(new TeamSpaceId(team)), TestContext.Current.CancellationToken)).Recettes;
    }

    private Task DecideAsync(string person, string team, string? address, string day)
    {
        clock.Now = At(day);
        return new DecideApiRecetteUseCase(catalogue, Journal(), clock, SignedInUser.MemberOf(team)).HandleAsync(
            new DecideApiRecetteCommand(new RecetteDecisionId(Guid.NewGuid()), Payments, address, person), TestContext.Current.CancellationToken);
    }

    private Task<ApiRecetteViewModel> ReadAsync(string team) =>
        new ReadApiRecetteUseCase(catalogue, Journal(), SignedInUser.MemberOf(team)).HandleAsync(new ReadApiRecetteQuery(Payments), TestContext.Current.CancellationToken);

    private FileRecetteJournal Journal() => new(directory);

    /// <summary>The message of the refusal, as the page shows it; none when nothing is refused.</summary>
    private static async Task<string?> RefusalOf(Func<Task> tried)
    {
        try
        {
            await tried();
            return null;
        }
        catch (Exception refused) when (refused is RecetteReservedToOwnerTeamException or RecetteAddressRefusedException or ApiNotInCatalogueException)
        {
            return French.Text(refused.Message, Payments.Value);
        }
    }

    private static string Shown(string? address) => address ?? French.Text("ui.recette.none.short");

    private static DateTimeOffset At(string day) => DateTimeOffset.ParseExact(day + " 09:00", Day + " HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
