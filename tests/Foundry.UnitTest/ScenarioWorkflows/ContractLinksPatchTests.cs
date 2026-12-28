using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Workflows = Foundry.Application.Proposal.ScenarioWorkflows;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// The addition of links proposed to the contract (E3.7, E1.15): each link deduced from traffic asked of the editor under
/// its response, the links it cannot write refused, the diff and the digest of the patched contract, and the download only
/// as previewed.
/// </summary>
public sealed class ContractLinksPatchTests
{
    private static readonly ContractDocument Contract = new("order-api-1.3.yaml", "openapi: 3.0.3\n");
    private static readonly Workflows.DeducedLinkView Order = new("POST /orders", "201", "GET /orders/{orderId}", "getOrder", [new Workflows.LinkParameterView("orderId", "$response.body#/id")], 18);
    private static readonly Workflows.DeducedLinkView Cart = new("POST /orders", "201", "GET /carts/{cartId}", "getCart", [new Workflows.LinkParameterView("cartId", "$response.body#/cart")], 2);
    private static readonly Workflows.DeducedLinkView Unnamed = new("POST /orders", "201", "GET /items/{itemId}", string.Empty, [new Workflows.LinkParameterView("itemId", "$response.body#/item")], 1);

    private static readonly TeamSpaceId Team = new("payments-team");

    private readonly List<IReadOnlyList<IContractEdit>> asked = [];

    [Fact]
    public async Task EachLinkIsAskedUnderItsResponseWithWhereItIsDeducedFrom()
    {
        var patch = await PatchAsync(AddsOneLine, [Order, Unnamed]);

        var addition = (LinkAddition)asked[0][0];
        Assert.Single(asked[0]);
        Assert.Equal(
            ["POST /orders", "201", "getOrder", "getOrder", "Deduced by Foundry from 18 observed Location headers"],
            [addition.Site.Operation.Value, addition.Site.Status, addition.Link.Heading.Name, addition.Link.Call.Operation, addition.Link.Heading.Description]);
        Assert.Equal(new Dictionary<string, string> { ["orderId"] = "$response.body#/id" }, addition.Link.Call.Parameters.ToDictionary(pair => pair.Key, pair => pair.Value));
        var preview = patch.Preview;
        Assert.Equal([Order], preview.Links);
        Assert.Equal([Unnamed], preview.Refused);
        Assert.Equal(
            ["order-api-1.3.yaml", "1", "0", "2"],
            [preview.File, preview.AddedLines.ToString(System.Globalization.CultureInfo.InvariantCulture), preview.RemovedLines.ToString(System.Globalization.CultureInfo.InvariantCulture), preview.Diff.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
        Assert.Equal(ContentDigest.Of("openapi: 3.0.3\n# 1\n").Value, preview.Digest);
        Assert.Equal("openapi: 3.0.3\n# 1\n", await patch.DownloadAsync(preview.Digest));
        await Assert.ThrowsAsync<ContractLinksOutdatedException>(() => patch.DownloadAsync(new string('0', 64)));
    }

    [Fact]
    public async Task ALinkTheEditorRefusesIsShownRefusedAndNoLinkLeavesTheContractAsItIs()
    {
        var refused = await PatchAsync(new Editor((content, edits) => new EditedContract(content + "# x\n", [edits[1]])), [Order, Cart]);
        var none = await PatchAsync(new Editor((content, edits) => new EditedContract(content, [.. edits])), [Order]);

        Assert.Equal([Order], refused.Preview.Links);
        Assert.Equal([Cart], refused.Preview.Refused);
        Assert.Equal([], none.Preview.Links);
        Assert.Equal([Order], none.Preview.Refused);
        Assert.Equal(string.Empty, none.Preview.Digest);
        Assert.Empty(none.Preview.Diff);
        Assert.Equal(Contract.Content, new LinkCandidates([new LinkCandidate("getOrder", true)]).Revised(Contract.Content, "other"));
        var outdated = await Assert.ThrowsAsync<ContractLinksOutdatedException>(() => none.DownloadAsync(string.Empty));
        Assert.Equal("order-api-1.3.yaml", outdated.Contract);
    }

    // Whatever the editor wrote while refusing every link, the contract stays its own text
    [Fact]
    public async Task AContractWithNoLinkAddedIsItsOwnContentWhateverTheEditorWrote()
    {
        var none = await PatchAsync(new Editor((content, edits) => new EditedContract(content + "# x\n", [.. edits])), [Order]);

        Assert.Equal([Order], none.Preview.Refused);
        Assert.Equal(Contract.Content, new LinkCandidates([new LinkCandidate("getOrder", true)]).Revised(Contract.Content, Contract.Content + "# x\n"));
        Assert.Equal(0, none.Preview.AddedLines);
        Assert.Equal(0, none.Preview.RemovedLines);
        Assert.Empty(none.Preview.Diff);
    }

    [Fact]
    public async Task AContractTheEditorCannotReadRefusesEveryLinkAndNoLinkAsksNothing()
    {
        var unreadable = await PatchAsync(new Editor((content, edits) => throw new ContractNotReadableException()), [Order]);
        var none = await PatchAsync(AddsOneLine, []);

        Assert.Equal([Order], unreadable.Preview.Refused);
        Assert.Equal(string.Empty, none.Preview.File);
        Assert.Equal(0, none.Preview.AddedLines);
        Assert.Equal(0, none.Preview.RemovedLines);
        Assert.Equal(string.Empty, none.Preview.Digest);
        Assert.Empty(none.Preview.Links);
        Assert.Empty(none.Preview.Refused);
        Assert.Empty(none.Preview.Diff);
        await Assert.ThrowsAsync<ContractLinksOutdatedException>(() => none.DownloadAsync(string.Empty));
        Assert.Empty(asked);
    }

    private static async Task<PatchedContract> PatchAsync(IContractEditor editor, IReadOnlyList<Workflows.DeducedLinkView> deduced)
    {
        var composition = new DeducingComposition([.. deduced]);
        var proposals = new GovernedContractLinks(new ContractLinkAnswers(editor));
        var preview = await new PreviewScenarioWorkflowsUseCase(composition, new NoDeliveryChecks(), proposals, Contributor.OfTheTeam)
            .PreviewAsync(new PreviewScenarioWorkflowsQuery(Team, Contract, []), TestContext.Current.CancellationToken);
        return new PatchedContract(preview.Links, new DownloadContractLinksUseCase(composition, proposals, Contributor.OfTheTeam));
    }

    private IContractEditor AddsOneLine => new Editor((content, edits) =>
    {
        asked.Add(edits);
        return new EditedContract(content + "# 1\n", []);
    });

    private sealed class Editor(Func<string, IReadOnlyList<IContractEdit>, EditedContract> edit) : IContractEditor
    {
        public EditedContract Edit(string content, IReadOnlyList<IContractEdit> edits) => edit(content, edits);
    }

    private sealed record PatchedContract(ContractLinksPreview Preview, DownloadContractLinksUseCase Download)
    {
        /// <summary>The contract the download gives for the digest previewed.</summary>
        public async Task<string> DownloadAsync(string previewed) =>
            (await Download.DownloadAsync(new DownloadContractLinksQuery(Team, Contract, [], previewed), TestContext.Current.CancellationToken)).Content;
    }

    private sealed class DeducingComposition(ValueList<Workflows.DeducedLinkView> deduced) : IScenarioWorkflowComposition
    {
        public ValueTask<Workflows> ScenarioAsync(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> features, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new Workflows([], [], deduced));
    }

    private sealed class NoDeliveryChecks : IAsyncDeliveryChecks
    {
        public CheckReport Check(DeliveryCandidate candidate) => throw new NotSupportedException();
    }
}
