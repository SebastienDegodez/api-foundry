using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCorrection;

namespace Foundry.UnitTest.ContractCorrection;

/// <summary>
/// Ports YamlLinkAdditionTest.java: a link deduced from traffic added to the contract (E3.7, E1.15): under the
/// <c>links</c> of the response, created with its key when the response has none, with the indentation of the siblings
/// and every other line as written; refused when the place is not block YAML, the name is taken or the response is not
/// declared.
/// </summary>
public sealed class YamlLinkAdditionTests
{
    private const string Head = "openapi: 3.0.3\ninfo:\n  title: Order API\n  version: '1.3'\n";

    private const string Created = Head + "paths:\n  /orders:\n    post:\n      responses:\n        \"201\":\n"
        + "          description: Created\n          content:\n            application/json:\n"
        + "              example:\n                id: ORD-1\n        \"400\":\n          description: Bad request\n";

    private const string Example = "                id: ORD-1\n";
    private const string Description = "description: \"Deduced by Foundry from 18 observed Location headers\"\n";

    private readonly YamlContractEditor editor = new();

    [Fact]
    public void AddsTheLinksKeyAndTheLinkAfterTheResponseInSixLines()
    {
        var edited = editor.Edit(Created, [Link("201", "getOrder", "orderId", "$response.body#/id")]);

        Assert.Equal(
            Replace(
                Created,
                Example,
                Example + "          links:\n            getOrder:\n              operationId: getOrder\n"
                + "              parameters:\n                orderId: \"$response.body#/id\"\n              " + Description),
            edited.Revised);
        Assert.Empty(edited.Refused);
    }

    [Fact]
    public void AddsTheLinkAfterTheLinksTheResponseHasWithTheirIndentation()
    {
        var linked = Replace(Created, Example, Example + "          links:\n              payOrder:\n                  operationId: payOrder\n");

        var edited = editor.Edit(linked, [Link("201", "getOrder", "path.orderId", "$response.body#/id")]);

        Assert.Equal(
            Replace(
                linked,
                "operationId: payOrder\n",
                "operationId: payOrder\n              getOrder:\n                  operationId: getOrder\n"
                + "                  parameters:\n                      path.orderId: \"$response.body#/id\"\n"
                + "                  " + Description),
            edited.Revised);
    }

    [Fact]
    public void WritesAWordThatYamlWouldReadOtherwiseQuoted()
    {
        var edited = editor.Edit(Created, [Link("400", "yes", "on", "plain")]);

        Assert.Equal(
            Created + "          links:\n            \"yes\":\n              operationId: \"yes\"\n"
            + "              parameters:\n                \"on\": plain\n              " + Description,
            edited.Revised);
    }

    [Fact]
    public void PutsTheLinksOfOneResponseUnderOneKeyAndThoseOfAnotherUnderItsOwn()
    {
        var edited = editor.Edit(
            Created,
            [
                Link("201", "getOrder", "orderId", "$response.body#/id"),
                Link("400", "getError", "code", "$response.body#/code"),
                Link("201", "payOrder", "orderId", "$response.body#/id"),
            ]);

        Assert.Empty(edited.Refused);
        Assert.Equal(
            Replace(
                Created,
                Example,
                Example + "          links:\n" + Entry("getOrder", "orderId", "$response.body#/id") + Entry("payOrder", "orderId", "$response.body#/id"))
            + "          links:\n" + Entry("getError", "code", "$response.body#/code"),
            edited.Revised);
    }

    [Fact]
    public void PutsTwoLinksAfterTheLinksTheResponseHasInPlanningOrder()
    {
        var linked = Replace(Created, Example, Example + "          links:\n            readOrder:\n              operationId: readOrder\n");

        var edited = editor.Edit(
            linked,
            [Link("201", "getOrder", "orderId", "$response.body#/id"), Link("201", "payOrder", "orderId", "$response.body#/id")]);

        Assert.Equal(
            Replace(
                linked,
                "operationId: readOrder\n",
                "operationId: readOrder\n" + Entry("getOrder", "orderId", "$response.body#/id") + Entry("payOrder", "orderId", "$response.body#/id")),
            edited.Revised);
    }

    [Fact]
    public void RefusesAResponseWrittenAsAReferenceItsLinksWouldBeIgnored()
    {
        var shared = Replace(Created, "          description: Bad request\n", "          $ref: '#/components/responses/BadRequest'\n")
            + "components:\n  responses:\n    BadRequest:\n      description: Bad request\n";
        IContractEdit onReference = Link("400", "getError", "code", "$response.body#/code");

        Assert.Equal(new EditedContract(shared, [onReference]), editor.Edit(shared, [onReference]));
    }

    [Fact]
    public void RefusesATakenNameASecondAdditionAMissingResponseAndLinksNotInBlockYaml()
    {
        var taken = Replace(Created, Example, Example + "          links:\n            getOrder:\n              operationId: getOrder\n");
        var flow = Replace(Created, Example, Example + "          links: {getOrder: {operationId: getOrder}}\n");
        var empty = Replace(Created, "        \"400\":\n          description: Bad request\n", "        \"400\": {}\n");
        var getOrder = Link("201", "getOrder", "orderId", "$response.body#/id");
        IContractEdit twice = Link("201", "getOrder", "orderId", "$response.body#/ref");
        IContractEdit missing = Link("404", "getOrder", "orderId", "$response.body#/id");
        IContractEdit elsewhere = new LinkAddition(new LinkSite(new OperationKey("GET /orders"), "200"), getOrder.Link);
        IContractEdit onEmpty = Link("400", "getOrder", "orderId", "$response.body#/id");

        Assert.Equal(new EditedContract(taken, [getOrder]), editor.Edit(taken, [getOrder]));
        Assert.Equal(new EditedContract(flow, [getOrder]), editor.Edit(flow, [getOrder]));
        Assert.Equal([twice, missing, elsewhere], editor.Edit(Created, [getOrder, twice, missing, elsewhere]).Refused);
        Assert.Equal(new EditedContract(empty, [onEmpty]), editor.Edit(empty, [onEmpty]));
    }

    private static string Replace(string text, string old, string replacement) => text.Replace(old, replacement, StringComparison.Ordinal);

    private static string Entry(string name, string parameter, string expression) =>
        "            " + name + ":\n              operationId: " + name + "\n              parameters:\n"
        + "                " + parameter + ": \"" + expression + "\"\n              " + Description;

    private static LinkAddition Link(string status, string name, string parameter, string expression) =>
        new(
            new LinkSite(new OperationKey("POST /orders"), status),
            new AddedLink(
                new LinkHeading(name, "Deduced by Foundry from 18 observed Location headers"),
                new LinkCall(name, new Dictionary<string, string> { [parameter] = expression })));
}
