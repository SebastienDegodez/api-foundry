using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.ContractAudits;
using Workflows = Foundry.Application.Shared.Design.ScenarioWorkflows;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;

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
        Assert.Equal("openapi: 3.0.3\n# 1\n", patch.AsPreviewed(Contract.Name, preview.Digest));
        Assert.Throws<ContractLinksOutdatedException>(() => patch.AsPreviewed(Contract.Name, new string('0', 64)));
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
        Assert.Equal(Contract.Content, none.Revised);
        var outdated = Assert.Throws<ContractLinksOutdatedException>(() => none.AsPreviewed(Contract.Name, string.Empty));
        Assert.Equal("order-api-1.3.yaml", outdated.Contract);
    }

    // Whatever the editor wrote while refusing every link, the contract stays its own text
    [Fact]
    public async Task AContractWithNoLinkAddedIsItsOwnContentWhateverTheEditorWrote()
    {
        var none = await PatchAsync(new Editor((content, edits) => new EditedContract(content + "# x\n", [.. edits])), [Order]);

        Assert.Equal([Order], none.Preview.Refused);
        Assert.Equal(Contract.Content, none.Revised);
        Assert.Equal(0, none.Preview.AddedLines);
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
        Assert.Equal(Contract.Content, none.Revised);
        Assert.Empty(asked);
    }

    private static async Task<ContractLinksPatch> PatchAsync(IContractEditor editor, IReadOnlyList<Workflows.DeducedLinkView> deduced)
    {
        ValueList<Workflows.DeducedLinkView> links = [.. deduced];
        var proposal = links.Count == 0
            ? null
            : await new GovernedContractLinks(new ContractLinkAnswers(editor)).ProposeAsync(Contract.Content, ContractLinksPatches.Proposable(links), TestContext.Current.CancellationToken);
        return ContractLinksPatches.Of(Contract, links, proposal);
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
}
