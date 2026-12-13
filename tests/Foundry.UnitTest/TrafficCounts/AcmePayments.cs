using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// acme-payments 2.3.0 as the contract reader gives it to Test design, the operations keyed by the method and path the
/// scenario gives them: <c>refunds.create</c> receives <c>paymentId</c>, <c>reason</c>, <c>iban</c> and <c>amount</c>,
/// bounded by the most a refund may take, and answers its status; <c>payments.capture</c>, its <c>paymentId</c> in its
/// path, answers its own. The OpenAPI reader is proven by the infrastructure tests.
/// </summary>
internal static class AcmePayments
{
    public static readonly ApiIdentity Identity = ApiIdentity.Of("acme-payments", "2.3.0");

    /// <summary>The names the contract gives: the API, its version, its operations and the fields they declare.</summary>
    public static IReadOnlySet<string> Names(IEnumerable<OperationKey> operations) =>
        new HashSet<string>(StringComparer.Ordinal)
        {
            Identity.Name.Value, Identity.Version.Value, "paymentId", "reason", "iban", "amount",
        }.Union(operations.Select(operation => operation.Value)).ToHashSet(StringComparer.Ordinal);

    /// <summary>The contract, its <c>amount</c> bounded at <paramref name="most"/> cents, each operation answering its status.</summary>
    public static RestContract Contract(OperationKey refunds, decimal most, string created, OperationKey captures, string captured) =>
        Contract(Identity, refunds, most, created, captures, captured);

    /// <summary>The same contract under another version of the API, the response of refunds.create declaring these headers.</summary>
    public static RestContract Contract(
        ApiIdentity api, OperationKey refunds, decimal most, string created, OperationKey captures, string captured, DeclaredHeaders? headers = null)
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
            refunds,
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), refund),
                new ResponseSpecifications([ContentResponse.Of(created, null)], headers ?? DeclaredHeaders.None())));
        var capture = new ContractOperation(
            captures,
            new OperationSpecification(
                new RequestSpecification(
                    new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification> { ["paymentId"] = Text() }),
                    (SchemaSpecification?)null),
                new ResponseSpecifications([ContentResponse.Of(captured, null)])));
        return new RestContract(api, new ContractPaths(new ContractOperations([create, capture]), new UnresolvedReferences([])));
    }

    /// <summary>A contract whose only operation is keyed without method nor path, so that comparing any call with it fails.</summary>
    public static RestContract Unmatchable(ApiIdentity api, string key) =>
        new(api, new ContractPaths(
            new ContractOperations([new ContractOperation(
                new OperationKey(key),
                new OperationSpecification(
                    new RequestSpecification(ParameterSpecifications.None(), (SchemaSpecification?)null),
                    new ResponseSpecifications([ContentResponse.Of("200", null)])))]),
            new UnresolvedReferences([])));

    private static SchemaSpecification Text() =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));
}
