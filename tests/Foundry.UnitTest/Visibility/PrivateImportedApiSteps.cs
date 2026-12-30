using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.ImportedApis;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ApiDeletions;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Microsoft.Extensions.Configuration;
using Reqnroll;

// Bindings of private-imported-api.feature: a private API hidden from the other teams where a person starts from an API of Microcks
// (A5.3, NFR-A02), at the use-case level, over the ports the modules of the host compose (CatalogueOfTheModules): the catalogue of a real
// pass and the real journal of the visibility. Microcks is a double, and so is the AI, which only counts what it is asked.
namespace Foundry.UnitTest.Visibility;

[Binding]
[Scope(Tag = "private-imported-api")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PrivateImportedApiSteps : IDisposable
{
    private const string Repository = "acme/paiements-api";
    private const string RepositoryOfNoTeam = "acme/sans-equipe";

    private readonly CatalogueOfTheModules host = new(SignedInUser.MemberOf("paiements"));
    private readonly AskedGaps gaps = new();
    private readonly List<Exception?> answers = [];
    private IReadOnlyList<string> listed = [];

    public void Dispose() => host.Dispose();

    [Given(@"^(\S+) (\S+) et (\S+) (\S+), API de paiements, importées dans Microcks$")]
    public Task TwoApisOfPaiements(string first, string firstVersion, string second, string secondVersion)
    {
        // The seed of the team, without which nothing is generated.
        var settings = Directory.CreateDirectory(Path.Combine(host.Port<IConfiguration>()["foundry:team-spaces:directory"]!, "paiements", ".foundry"));
        File.WriteAllText(Path.Combine(settings.FullName, "config.yaml"), "seed: 5\n");
        host.Holds(first, firstVersion, Repository);
        host.Holds(second, secondVersion, Repository);
        return host.ReadsMicrocksAsync(1);
    }

    [Given(@"^paiements a rendu (\S+) (privée|interne)$")]
    public Task PaiementsChooses(string api, string visibility) =>
        new ChooseApiVisibilityUseCase(host.Port<IKeptCatalogueGateway>(), host.Port<IApiVisibilityJournalGateway>(), host.Clock, SignedInUser.ManagerOf("paiements")).HandleAsync(
            new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(api), visibility == "privée" ? ApiVisibility.Private : ApiVisibility.Internal, "Inès"), Token);

    [Given(@"^(\S+) a quitté Microcks, ce que le catalogue sait$")]
    public Task LeftMicrocks(string api)
    {
        host.Loses(api);
        return host.ReadsMicrocksAsync(1);
    }

    [Given(@"^(\S+) (\S+) n'a plus d'équipe, ce que le catalogue sait$")]
    public Task HasNoOwner(string api, string version)
    {
        host.Holds(api, version, RepositoryOfNoTeam);
        return host.ReadsMicrocksAsync(1);
    }

    [Given(@"^(\S+) (\S+) est importée à nouveau du dépôt de paiements, ce que le catalogue ne sait pas encore$")]
    public void ImportedAgain(string api, string version) => host.Holds(api, version, Repository);

    [When(@"^(?:Karim|Inès|Nadia|Lina), (de \S+(?: et de \S+)?|qui administre l'instance), liste les API de Microcks$")]
    public async Task Lists(string person) =>
        listed = [.. (await new ListImportedApisUseCase(host.Port<IImportedApiOwnerships>(), host.Port<IUnlistedApis>(), Described(person)).ListAsync(ImportedApiKinds.Rest, Token)).Apis.Select(api => api.Api.Name.Value).Order(StringComparer.Ordinal)];

    [When(@"^(?:Karim|Inès|Lina), (de \S+(?: et de \S+)?), veut ([^,]+) d'(\S+) (\S+)$")]
    public Task Asks(string person, string action, string api, string version) => AskAsync(person, action, ApiIdentity.Of(api, version));

    [When(@"^(?:Karim|Inès|Nadia), (de \S+|qui administre l'instance), veut (.+) d'(\S+) (\S+), puis d'(\S+) (\S+)$")]
    public async Task AsksTwice(string person, string action, string first, string firstVersion, string second, string secondVersion)
    {
        await AskAsync(person, action, ApiIdentity.Of(first, firstVersion));
        await AskAsync(person, action, ApiIdentity.Of(second, secondVersion));
    }

    [Then(@"^la liste montre (\S+) seule$")]
    public void ShowsOnly(string api) => Assert.Equal([api], listed);

    [Then(@"^la liste montre (\S+) et (\S+)$")]
    public void ShowsBoth(string first, string second) => Assert.Equal([first, second], listed);

    [Then(@"^les deux demandes sont refusées : Microcks n'a pas cette API$")]
    public void BothAreUnknown() => Assert.Equal(["api-grand-livre", "api-inexistante"], answers.Select(answer => Assert.IsType<ImportedApiNotFoundException>(answer).Api.Name.Value));

    [Then(@"^aucun manque n'est demandé à l'IA$")]
    public void NoGapIsAsked() => Assert.Equal(0, gaps.Asked);

    [Then(@"^la demande aboutit$")]
    public void ItIsAnswered() => Assert.Null(answers[^1]);

    [Then(@"^la demande est refusée : (\S+) appartient à (\S+)$")]
    public void ItIsOwnedBy(string api, string team)
    {
        var refusal = Assert.IsType<ApiOwnedByAnotherTeamException>(answers[^1]);
        Assert.Equal((api, team), (refusal.Api.Name.Value, Assert.Single(refusal.Owner.Teams).Value));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static SignedInUser Described(string person) =>
        person.StartsWith("de ", StringComparison.Ordinal) ? SignedInUser.MemberOf(person[3..].Split(" et de ")) : SignedInUser.Administrator();

    private async Task AskAsync(string person, string action, ApiIdentity api)
    {
        var user = Described(person);
        answers.Add(await Record.ExceptionAsync(() => action switch
        {
            "lire le contrat" => new RetrieveOwnedImportedContractUseCase(host.Port<IOwnedApis>(), host.Port<IMicrocksContractsGateway>(), host.Port<IHiddenApis>(), user).RetrieveAsync(api, Token).AsTask(),
            "proposer les exemples" => new ProposeImportedApiExamplesUseCase(host.Port<IExampleGenerationSources>(), new NoGapAnswers(), host.Port<IHiddenApis>(), user)
                .HandleAsync(new ProposeImportedApiExamplesQuery("p-1", SpaceOf(user), api, []), Token).AsTask(),
            "prendre le contrat pour ses scénarios" => new RetrieveChangeableImportedContractUseCase(host.Port<IOwnedApis>(), host.Port<IMicrocksContractsGateway>(), host.Port<IHiddenApis>(), user)
                .RetrieveAsync(SpaceOf(user), api, Token).AsTask(),
            "faire combler par l'IA les manques" => new FillExampleGapsUseCase(host.Port<IExampleGenerationSources>(), gaps, gaps, host.Port<IHiddenApis>(), user)
                .HandleAsync(new FillExampleGapsCommand(new ProposalId("p-1"), SpaceOf(user), new ExampleGapSource.ImportedApi(api), [], default), Token).AsTask(),
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, null),
        }));
    }

    private static TeamSpaceId SpaceOf(SignedInUser user) => user.TeamSpaces()[0];

    /// <summary>The AI, which finds nothing to answer.</summary>
    private sealed class AskedGaps : IExampleGapFilling, IKeptGapAnswers
    {
        public int Asked { get; private set; }

        public ValueTask<IReadOnlyList<AnsweredGap>> FillAsync(TeamSpaceId teamSpaceId, ExampleDesigner designer, IExampleContract contract,
            ValueResolution resolution, AiRegeneration regeneration, CancellationToken cancellationToken)
        {
            Asked++;
            return ValueTask.FromResult<IReadOnlyList<AnsweredGap>>([]);
        }

        public ValueTask KeepAsync(ProposalId proposalId, IReadOnlyList<AnsweredGap> answers, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }
}
