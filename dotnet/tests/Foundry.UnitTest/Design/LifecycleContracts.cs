using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>Contracts as <c>state.transitions v1</c> reads them (E3.5): operations with their enumerated fields, named examples and links. Port of LifecycleContracts.java.</summary>
internal static partial class LifecycleContracts
{
    internal static readonly EnumeratedField Status = new("status", ["PENDING", "PAID", "SHIPPED", "CANCELLED"]);
    internal static readonly WorkflowSource Source = new("order-api", "../order-api-2.0.yaml");

    /// <summary>Create, pay and ship one order: PENDING → PAID → SHIPPED, read PENDING.</summary>
    internal static WorkflowContract Orders() =>
        Contract(
            Operation(
                "POST /orders",
                "createOrder",
                [Status],
                [Example("creee", new Dictionary<string, string>(), new Dictionary<string, string> { ["/id"] = "ORD-1", ["/status"] = "PENDING" })],
                Link("payOrder", "orderId", "$response.body#/id")),
            Operation(
                "POST /orders/{orderId}/payments",
                "payOrder",
                [Status],
                [Example("payee", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/id"] = "ORD-1", ["/status"] = "PAID" })],
                Link("shipOrder", "orderId", "$response.body#/id")),
            Operation(
                "POST /orders/{orderId}/shipment",
                "shipOrder",
                [Status],
                [Example("expediee", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/id"] = "ORD-1", ["/status"] = "SHIPPED" })]),
            Operation(
                "GET /orders/{orderId}",
                "getOrder",
                [Status],
                [Example("lue", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/id"] = "ORD-1", ["/status"] = "PENDING" })]));

    internal static WorkflowContract Contract(params WorkflowOperation[] operations) => new(Source, new WorkflowOperations([.. operations]));

    internal static LinkedContract Linked(WorkflowContract contract) => new(contract, ProducerLinks.None());

    internal static WorkflowOperation Operation(
        string key,
        string identifier,
        IReadOnlyList<EnumeratedField> fields,
        IReadOnlyList<NamedExample> examples,
        params ContractLink[] links) =>
        new(
            new OperationKey(key),
            new OperationFacts(
                new OperationAddress(
                    identifier,
                    new DeclaredParameters([.. PathParameter().Matches(key).Select(match => new DeclaredParameter(match.Groups[1].Value, ParameterPlace.Path))])),
                new OperationBehaviour(
                    new OperationAnswer(
                        new SuccessStatus(key.StartsWith("POST /orders ", StringComparison.Ordinal) ? 201 : 200),
                        new AnswerTerms(new EnumeratedFields([.. fields]), new ContractLinks([.. links]))),
                    new NamedExamples([.. examples]))));

    internal static NamedExample Example(string name, IReadOnlyDictionary<string, string> parameters, IReadOnlyDictionary<string, string> body) =>
        new(name, new ExampleScalars(Sorted(parameters), Sorted(body)));

    internal static ContractLink Link(string target, string parameter, string expression) =>
        new(new LinkTarget(target, null), [new LinkParameter(parameter, expression)]);

    internal static StateTransition Transition(string from, string to) => new(from, to);

    private static Dictionary<string, string> Sorted(IReadOnlyDictionary<string, string> values) =>
        values.Keys.Order(StringComparer.Ordinal).ToDictionary(key => key, key => values[key]);

    [GeneratedRegex("\\{([^}]+)}")]
    private static partial Regex PathParameter();
}
