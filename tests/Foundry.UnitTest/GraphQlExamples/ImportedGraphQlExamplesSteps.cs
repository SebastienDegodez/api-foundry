// Bindings of imported-graphql-examples.feature: the use cases, over the ports the modules of the host compose
// (CatalogueOfTheModules), so that they also fail when the host reads a GraphQL schema with another reader. Microcks and the AI are doubles.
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

namespace Foundry.UnitTest.GraphQlExamples;

[Binding]
[Scope(Tag = "imported-graphql-examples")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ImportedGraphQlExamplesSteps : IDisposable
{
    private const string Repository = "acme/paiements-api";
    private static readonly SignedInUser Ines = SignedInUser.MemberOf("paiements");

    private readonly CatalogueOfTheModules host = new(Ines);
    private readonly CountedGaps gaps = new();
    private IReadOnlyList<ImportedApiOwnership> listed = [];
    private ProposedExamples? proposed;
    private Exception? refusal;

    public void Dispose() => host.Dispose();

    [Given("^« films-graph » 1\\.0\\.0, API GraphQL de paiements, et « api-paiement » 2\\.0\\.0, son API REST, importées dans Microcks$")]
    public Task TheApis()
    {
        var settings = Directory.CreateDirectory(Path.Combine(host.Port<IConfiguration>()["foundry:team-spaces:directory"]!, "paiements", ".foundry"));
        File.WriteAllText(Path.Combine(settings.FullName, "config.yaml"), "seed: 5\n");
        host.Holds("api-paiement", "2.0.0", Repository);
        host.HoldsGraphQl("films-graph", "1.0.0", Repository, FilmsGraph.Schema());
        return host.ReadsMicrocksAsync(1);
    }

    [When("Inès, de paiements, cherche dans Microcks une API dont générer les exemples")]
    public Task SearchesToGenerate() => ListAsync(ImportedApiKinds.Rest | ImportedApiKinds.Events | ImportedApiKinds.GraphQl);

    [When("Inès, de paiements, liste les API REST et d'événements de Microcks")]
    public Task ListsTheOthers() => ListAsync(ImportedApiKinds.Rest | ImportedApiKinds.Events);

    [When("Inès, de paiements, génère les exemples de « films-graph » 1.0.0 depuis Microcks")]
    public async Task InesGenerates() => proposed = await GenerateAsync(Ines);

    [When("Karim, de checkout, génère les exemples de « films-graph » 1.0.0 depuis Microcks")]
    public async Task KarimGenerates() => refusal = await Record.ExceptionAsync(() => GenerateAsync(SignedInUser.MemberOf("checkout")));

    [When("Inès, de paiements, veut faire combler par l'IA les manques de « films-graph » 1.0.0")]
    public async Task InesAsksTheAi() =>
        await new FillExampleGapsUseCase(host.Port<IExampleGenerationSources>(), gaps, gaps, host.Port<IHiddenApis>(), Ines)
            .HandleAsync(new FillExampleGapsCommand(new ProposalId("p-1"), new TeamSpaceId("paiements"), new ExampleGapSource.ImportedApi(ApiIdentity.Of("films-graph", "1.0.0")), [], default), Token);

    [Then("elle voit « films-graph » parmi elles, dite GraphQL")]
    public void SeesIt() => Assert.Equal(
        [("api-paiement", false, false), ("films-graph", false, true)],
        listed.Select(api => (api.Api.Name.Value, api.Events, api.GraphQl)).Order());

    [Then("elle n'y voit pas « films-graph »")]
    public void DoesNotSeeIt() => Assert.Equal(["api-paiement"], listed.Select(api => api.Api.Name.Value));

    [Then("ils sont ceux du même schéma chargé depuis un fichier")]
    public async Task TheSameAsAFile()
    {
        var uploaded = await new ProposeContractExamplesUseCase(host.Port<IExampleGenerationSources>(), new NoGapAnswers(), Ines)
            .HandleAsync(new GenerateExamplesQuery("p-1", new TeamSpaceId("paiements"), FilmsGraph.Schema()), Token);
        Assert.NotNull(proposed);
        Assert.NotEmpty(proposed.Items);
        Assert.Equal(uploaded.Files, proposed.Files);
    }

    [Then("la génération est refusée car « films-graph » appartient à paiements")]
    public void ItIsOwned() => Assert.Equal("paiements", Assert.Single(Assert.IsType<ApiOwnedByAnotherTeamException>(refusal).Owner.Teams).Value);

    [Then("l'IA n'est pas interrogée pour ce schéma")]
    public void TheAiIsNotAsked() => Assert.Equal(0, gaps.Asked);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task ListAsync(ImportedApiKinds kinds) =>
        listed = (await new ListImportedApisUseCase(host.Port<IImportedApiOwnerships>(), host.Port<IUnlistedApis>(), Ines).ListAsync(kinds, Token)).Apis;

    private Task<ProposedExamples> GenerateAsync(SignedInUser user) =>
        new ProposeImportedApiExamplesUseCase(host.Port<IExampleGenerationSources>(), new NoGapAnswers(), host.Port<IHiddenApis>(), user)
            .HandleAsync(new ProposeImportedApiExamplesQuery("p-1", user.TeamSpaces()[0], ApiIdentity.Of("films-graph", "1.0.0"), []), Token).AsTask();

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
