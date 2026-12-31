// Bindings of imported-grpc-examples.feature: the use cases, over the ports the modules of the host compose
// (CatalogueOfTheModules), so that they also fail when the host reads a .proto file with another reader. Microcks is a double.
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

namespace Foundry.UnitTest.GrpcExamples;

[Binding]
[Scope(Tag = "imported-grpc-examples")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ImportedGrpcExamplesSteps : IDisposable
{
    private const string Repository = "acme/paiements-api";

    private const string Service = """
        syntax = "proto3";
        package acme.payments.v1;
        import "acme/common/v1/money.proto";
        service RefundService { rpc CreateRefund (RefundRequest) returns (RefundReply); }
        message RefundRequest { acme.common.v1.Money amount = 1; }
        message RefundReply { string refund_id = 1; }
        """;

    private const string Money = """
        syntax = "proto3";
        package acme.common.v1;
        message Money { int64 units = 1; Currency currency = 2; }
        enum Currency { CURRENCY_UNSPECIFIED = 0; CURRENCY_EUR = 1; CURRENCY_USD = 2; }
        """;

    private static readonly SignedInUser Ines = SignedInUser.MemberOf("paiements");

    private readonly CatalogueOfTheModules host = new(Ines);
    private readonly CountedGaps gaps = new();
    private IReadOnlyList<ImportedApiOwnership> listed = [];
    private ProposedExamples? proposed;
    private Exception? refusal;

    public void Dispose() => host.Dispose();

    [Given("^« RefundService » v1, service gRPC de paiements dont le montant vient d'un fichier importé, et « api-paiement » 2\\.0\\.0, son API REST, importés dans Microcks$")]
    public Task TheApis()
    {
        var settings = Directory.CreateDirectory(Path.Combine(host.Port<IConfiguration>()["foundry:team-spaces:directory"]!, "paiements", ".foundry"));
        File.WriteAllText(Path.Combine(settings.FullName, "config.yaml"), "seed: 5\n");
        host.Holds("api-paiement", "2.0.0", Repository);
        host.HoldsGrpc(RefundProto.Service, "v1", Repository, new ContractDocument(RefundProto.FileName, new GrpcContractText(RefundProto.Service, [Service, Money]).Text()));
        return host.ReadsMicrocksAsync(1);
    }

    [When("Inès, de paiements, cherche dans Microcks une API dont générer les exemples")]
    public Task SearchesToGenerate() => ListAsync(ImportedApiKinds.Rest | ImportedApiKinds.Grpc);

    [When("Inès, de paiements, liste les API REST, d'événements et GraphQL de Microcks")]
    public Task ListsTheOthers() => ListAsync(ImportedApiKinds.Rest | ImportedApiKinds.Events | ImportedApiKinds.GraphQl);

    [When("Inès, de paiements, génère les exemples de « RefundService » v1 depuis Microcks")]
    public async Task InesGenerates() => refusal = await Record.ExceptionAsync(async () => proposed = await GenerateAsync(Ines));

    [When("Karim, de checkout, génère les exemples de « RefundService » v1 depuis Microcks")]
    public async Task KarimGenerates() => refusal = await Record.ExceptionAsync(() => GenerateAsync(SignedInUser.MemberOf("checkout")));

    [When("Inès, de paiements, veut faire combler par l'IA les manques de « RefundService » v1")]
    public async Task InesAsksTheAi() =>
        await new FillExampleGapsUseCase(host.Port<IExampleGenerationSources>(), gaps, gaps, host.Port<IHiddenApis>(), Ines)
            .HandleAsync(new FillExampleGapsCommand(new ProposalId("p-1"), new TeamSpaceId("paiements"), new ExampleGapSource.ImportedApi(ApiIdentity.Of(RefundProto.Service, "v1")), [], default), Token);

    [Then("l'IA n'est pas interrogée pour ce service")]
    public void TheAiIsNotAsked() => Assert.Equal(0, gaps.Asked);

    [Then("elle voit « RefundService » parmi elles, dit gRPC")]
    public void SeesIt() => Assert.Equal(
        [(RefundProto.Service, true), ("api-paiement", false)],
        listed.Select(api => (api.Api.Name.Value, api.Grpc)).OrderBy(api => api.Value, StringComparer.Ordinal));

    [Then("elle n'y voit pas « RefundService »")]
    public void DoesNotSeeIt() => Assert.Equal(["api-paiement"], listed.Select(api => api.Api.Name.Value));

    [Then("« CreateRefund » a un exemple par devise du fichier importé, et un nominal")]
    public void OneByCurrency()
    {
        Assert.Null(refusal);
        Assert.NotNull(proposed);
        Assert.Equal(["CreateRefund nominal", "CreateRefund equivalence.partitions amount.currency CURRENCY_UNSPECIFIED", "CreateRefund equivalence.partitions amount.currency CURRENCY_USD"], proposed.Items.Select(item => item.Operation.Value + " " + item.ItemName));
        Assert.Equal(["examples/acme.payments.v1.refundservice-v1.examples.yaml", "examples/acme.payments.v1.refundservice-v1.metadata.yaml"], proposed.Files.Select(file => file.Path));
    }

    [Then("la génération est refusée car « RefundService » appartient à paiements")]
    public void ItIsOwned() => Assert.Equal("paiements", Assert.Single(Assert.IsType<ApiOwnedByAnotherTeamException>(refusal).Owner.Teams).Value);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task ListAsync(ImportedApiKinds kinds) =>
        listed = (await new ListImportedApisUseCase(host.Port<IImportedApiOwnerships>(), host.Port<IUnlistedApis>(), Ines).ListAsync(kinds, Token)).Apis;

    private Task<ProposedExamples> GenerateAsync(SignedInUser user) =>
        new ProposeImportedApiExamplesUseCase(host.Port<IExampleGenerationSources>(), new NoGapAnswers(), host.Port<IHiddenApis>(), user)
            .HandleAsync(new ProposeImportedApiExamplesQuery("p-1", user.TeamSpaces()[0], ApiIdentity.Of(RefundProto.Service, "v1"), []), Token).AsTask();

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
