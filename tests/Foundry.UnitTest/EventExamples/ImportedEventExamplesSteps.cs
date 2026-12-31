// Bindings of imported-event-examples.feature: the use cases, over the ports the modules of the host compose
// (CatalogueOfTheModules), so that they also fail when the host reads an AsyncAPI contract with another reader. Microcks and the AI are doubles.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Design;
using Foundry.Application.ImportedApis;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ApiDeletions;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Microsoft.Extensions.Configuration;
using Reqnroll;

namespace Foundry.UnitTest.EventExamples;

[Binding]
[Scope(Tag = "imported-event-examples")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ImportedEventExamplesSteps : IDisposable
{
    private const string Repository = "acme/paiements-api";
    private static readonly SignedInUser Ines = SignedInUser.MemberOf("paiements");

    private readonly CatalogueOfTheModules host = new(Ines);
    private readonly CountedGaps gaps = new();
    private IReadOnlyList<(string Name, bool Events)> listed = [];
    private ProposedExamples? proposed;
    private Exception? refusal;

    public void Dispose() => host.Dispose();

    [Given(@"^« orders-events » 1\.0\.0, API d'événements de paiements, et « api-paiement » 2\.0\.0, son API REST, importées dans Microcks$")]
    public Task TheApis()
    {
        var settings = Directory.CreateDirectory(Path.Combine(host.Port<IConfiguration>()["foundry:team-spaces:directory"]!, "paiements", ".foundry"));
        File.WriteAllText(Path.Combine(settings.FullName, "config.yaml"), "seed: 5\n");
        host.Holds("api-paiement", "2.0.0", Repository);
        host.HoldsEvents("orders-events", "1.0.0", Repository, OrdersEvents.Second());
        return host.ReadsMicrocksAsync(1);
    }

    [When("Inès, de paiements, cherche dans Microcks une API dont générer les exemples")]
    public Task SearchesToGenerate() => ListAsync(ImportedApiKinds.Rest | ImportedApiKinds.Events);

    [When("Inès, de paiements, liste les API REST de Microcks")]
    public Task ListsRest() => ListAsync(ImportedApiKinds.Rest);

    [When("Inès, de paiements, génère les exemples de « orders-events » 1.0.0 depuis Microcks")]
    public async Task InesGenerates() => proposed = await GenerateAsync(Ines);

    [When("Karim, de checkout, génère les exemples de « orders-events » 1.0.0 depuis Microcks")]
    public async Task KarimGenerates() => refusal = await Record.ExceptionAsync(() => GenerateAsync(SignedInUser.MemberOf("checkout")));

    [When("Inès, de paiements, veut faire combler par l'IA les manques de « orders-events » 1.0.0")]
    public async Task InesAsksTheAi() =>
        await new FillExampleGapsUseCase(host.Port<IExampleGenerationSources>(), gaps, gaps, host.Port<IHiddenApis>(), Ines)
            .HandleAsync(new FillExampleGapsCommand(new ProposalId("p-1"), new TeamSpaceId("paiements"), new ExampleGapSource.ImportedApi(ApiIdentity.Of("orders-events", "1.0.0")), [], default), Token);

    [Then("elle voit « api-paiement », décrite par des appels, et « orders-events », décrite par des messages")]
    public void SeesBoth() => Assert.Equal([("api-paiement", false), ("orders-events", true)], listed);

    [Then("elle voit « api-paiement » seule")]
    public void SeesTheRestOne() => Assert.Equal([("api-paiement", false)], listed);

    [Then("ils sont ceux du même contrat chargé depuis un fichier")]
    public async Task TheSameAsAFile()
    {
        var uploaded = await new ProposeContractExamplesUseCase(host.Port<IExampleGenerationSources>(), new NoGapAnswers(), Ines)
            .HandleAsync(new GenerateExamplesQuery("p-1", new TeamSpaceId("paiements"), OrdersEvents.Second()), Token);
        Assert.NotNull(proposed);
        Assert.NotEmpty(proposed.Items);
        Assert.Equal(uploaded.Files, proposed.Files);
    }

    [Then("la génération est refusée car « orders-events » appartient à paiements")]
    public void ItIsOwned() => Assert.Equal("paiements", Assert.Single(Assert.IsType<ApiOwnedByAnotherTeamException>(refusal).Owner.Teams).Value);

    [Then("l'IA n'est pas interrogée")]
    public void TheAiIsNotAsked() => Assert.Equal(0, gaps.Asked);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task ListAsync(ImportedApiKinds kinds) =>
        listed = [.. (await new ListImportedApisUseCase(host.Port<IImportedApiOwnerships>(), host.Port<IUnlistedApis>(), Ines).ListAsync(kinds, Token)).Apis
            .Select(api => (api.Api.Name.Value, api.Events)).Order()];

    private Task<ProposedExamples> GenerateAsync(SignedInUser user) =>
        new ProposeImportedApiExamplesUseCase(host.Port<IExampleGenerationSources>(), new NoGapAnswers(), host.Port<IHiddenApis>(), user)
            .HandleAsync(new ProposeImportedApiExamplesQuery("p-1", user.TeamSpaces()[0], ApiIdentity.Of("orders-events", "1.0.0"), []), Token).AsTask();

    /// <summary>The AI, which only counts what it is asked.</summary>
    private sealed class CountedGaps : IExampleGapFilling, IKeptGapAnswers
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
