using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// <c>traffic.dedup v1</c> on a response that requires its <c>status</c> (E2.16): a body that lacks it, or a body of
/// another root type than the object declared, is outside the contract and its candidate says so; a call without response
/// body is incomplete, never missing a field. Port of RequiredFieldsDeduplicationTest.java.
/// </summary>
public sealed class RequiredFieldsDeduplicationTests
{
    private static readonly MediaType Json = new("application/json");

    [Theory]
    [InlineData("{\"status\":\"PAID\",\"total\":3}", "")]
    [InlineData("{\"total\":3}", "response.body.status")]
    [InlineData("[{\"status\":\"PAID\"}]", "response.body.status")]
    [InlineData("{\"status\":\"PAID\"}", "")]
    [InlineData("", "")]
    public void ABodyThatLacksARequiredFieldIsOutsideTheContract(string body, string noted)
    {
        var call = new ObservedCall(
            new ObservedRequest(new CallTarget("GET", "/orders/1"), new ObservedInput("", null)),
            new ObservedResponse("200", body.Length == 0 ? null : new ObservedBody(body, Json)));

        var candidate = new ObservedCalls([call]).CasesFor(Contract()).Stream().First().Candidate();

        Assert.Equal(noted, string.Join(", ", candidate.Values().Notes
            .Where(note => note.Reason == ValueNote.OutsideContract).Select(note => note.Path.Text)));
    }

    private static RestContract Contract()
    {
        var properties = new OrderedDictionary<string, SchemaSpecification>
        {
            ["status"] = Schemas.Scalar("string"),
            ["total"] = Schemas.Scalar("number"),
        };
        var order = new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(
            SchemaType.Of("object"), new SchemaMembers(new Properties(properties, ["status"]), null)));
        var read = new ContractOperation(
            new OperationKey("GET /orders/{id}"),
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), null),
                new ResponseSpecifications([new ResponseSpecification("200", new DeclaredContent(Json, new BodySpecification(order, DeclaredExamples.None())))])));
        return new RestContract(ApiIdentity.Of("Order API", "1.3"), new ContractPaths(new ContractOperations([read]), new UnresolvedReferences([])));
    }
}
