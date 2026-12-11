using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// acme-payments 2.3.0 as the contract reader gives it to Test design: <c>refunds.create</c>, which Foundry knows by its
/// method and path <c>POST /refunds</c>, receives <c>paymentId</c>, <c>reason</c>, <c>iban</c> and <c>amount</c>, bounded
/// by the most a refund may take, and answers 201; <c>payments.capture</c>, <c>POST /payments/{paymentId}/capture</c>,
/// answers 200. The OpenAPI reader is proven by the infrastructure tests.
/// </summary>
internal static class AcmePayments
{
    public static readonly ApiIdentity Identity = ApiIdentity.Of("acme-payments", "2.3.0");

    /// <summary>The operation each name of the story stands for, as Foundry keys it.</summary>
    private static readonly Dictionary<string, OperationKey> Operations = new(StringComparer.Ordinal)
    {
        ["refunds.create"] = new OperationKey("POST /refunds"),
        ["payments.capture"] = new OperationKey("POST /payments/{paymentId}/capture"),
    };

    /// <summary>The key Foundry gives the operation the story names.</summary>
    public static OperationKey Operation(string name) => Operations[name];

    /// <summary>The method and path of an operation the story names.</summary>
    public static (string Method, string Path) Route(string name)
    {
        var key = Operation(name).Value;
        var space = key.IndexOf(' ', StringComparison.Ordinal);
        return (key[..space], key[(space + 1)..]);
    }

    /// <summary>The names the contract gives: the API, its version, its operations and the fields they declare.</summary>
    public static IReadOnlySet<string> Names() =>
        new HashSet<string>(StringComparer.Ordinal)
        {
            Identity.Name.Value, Identity.Version.Value, "paymentId", "reason", "iban", "amount",
        }.Union(Operations.Values.Select(operation => operation.Value)).ToHashSet(StringComparer.Ordinal);

    /// <summary>The contract, its <c>amount</c> bounded at <paramref name="most"/> cents.</summary>
    public static RestContract Contract(decimal most)
    {
        var amount = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("integer"), SchemaMembers.None()),
            new SchemaConstraints(new NumericRange(NumericBound.Inclusive(0m), NumericBound.Inclusive(most)), (string?)null));
        var refund = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(
                [new("paymentId", Text()), new("reason", Text()), new("iban", Text()), new("amount", amount)],
                ["paymentId", "amount"]), null)));
        var create = new ContractOperation(
            Operation("refunds.create"),
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), refund),
                new ResponseSpecifications([new ResponseSpecification("201", (DeclaredContent?)null)])));
        var capture = new ContractOperation(
            Operation("payments.capture"),
            new OperationSpecification(
                new RequestSpecification(
                    new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification> { ["paymentId"] = Text() }),
                    (SchemaSpecification?)null),
                new ResponseSpecifications([new ResponseSpecification("200", (DeclaredContent?)null)])));
        return new RestContract(Identity, new ContractPaths(new ContractOperations([create, capture]), new UnresolvedReferences([])));
    }

    private static SchemaSpecification Text() =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));
}
