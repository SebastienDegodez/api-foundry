using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.LlmSimulation;

/// <summary>
/// Builds, step by step, the OpenAI-compatible contract a scenario of llm-simulation.feature names, in business words: its
/// operations, the exchanges and error responses they declare, the stream a request offers. The contract declares only
/// what the steps say; every response is <c>application/json</c>, none describes an event stream. The reference contract of
/// the API (<c>openai.yaml</c>) is the full version, read by the real reader in the integration tests. Port of
/// OpenAiCompatibleContract.java.
/// </summary>
internal sealed class OpenAiCompatibleContract(string name)
{
    private static readonly MediaType Json = new("application/json");
    private static readonly Dictionary<string, OperationKey> Operations = new()
    {
        ["la complétion de chat"] = new OperationKey("POST /chat/completions"),
        ["les embeddings"] = new OperationKey("POST /embeddings"),
        ["la liste des modèles"] = new OperationKey("GET /models"),
    };

    private readonly OrderedDictionary<OperationKey, Declared> operations = [];

    internal static OperationKey Operation(string businessName) =>
        Operations.TryGetValue(businessName, out var key)
            ? key
            : throw new ArgumentException("Opération inconnue des scénarios : " + businessName, nameof(businessName));

    internal ContractDocument Document() => new(name + ".yaml", "contrat " + name);

    /// <summary>Adds the operation with a success response and nothing else declared.</summary>
    internal void DeclareOperation(string businessName)
    {
        var key = Operation(businessName);
        if (!operations.ContainsKey(key))
        {
            operations[key] = new Declared(key.Value.StartsWith("POST", StringComparison.Ordinal));
        }
    }

    /// <summary>The request example and the success response example of the operation.</summary>
    internal void DeclareExchange(string businessName, string? request, string response)
    {
        DeclareOperation(businessName);
        var declared = operations[Operation(businessName)];
        declared.Request = request;
        declared.Response = response;
    }

    internal void DeclareError(string businessName, string status, string body)
    {
        DeclareOperation(businessName);
        operations[Operation(businessName)].Errors.Add(new ResponseSpecification(status, Content(body)));
    }

    /// <summary>The request body offers <c>stream</c> (a boolean) and the request example the contract declares is <paramref name="request"/>.</summary>
    internal void OfferStream(string businessName, string request)
    {
        DeclareOperation(businessName);
        var declared = operations[Operation(businessName)];
        declared.OffersStream = true;
        declared.Request = request;
    }

    internal RestContract Build()
    {
        var lastSpace = name.LastIndexOf(' ');
        var declared = operations.Select(operation => new ContractOperation(operation.Key, operation.Value.Specification())).ToList();
        return new RestContract(
            ApiIdentity.Of(name[..lastSpace], name[(lastSpace + 1)..]),
            new ContractPaths(new ContractOperations(declared), new UnresolvedReferences([])));
    }

    private static DeclaredContent Content(string body) =>
        new(
            Json,
            new BodySpecification(
                new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None())),
                new DeclaredExamples(new Dictionary<string, ExampleValue> { ["example"] = new ExampleValue(body) })));

    /// <summary>What one operation declares, as the steps say it.</summary>
    private sealed class Declared(bool hasBody)
    {
        internal string? Request { get; set; }

        internal string Response { get; set; } = "{}";

        internal bool OffersStream { get; set; }

        internal List<ResponseSpecification> Errors { get; } = [];

        internal OperationSpecification Specification()
        {
            var responses = new List<ResponseSpecification> { new("200", Content(Response)) };
            responses.AddRange(Errors);
            return new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification>()), Body()),
                new ResponseSpecifications(responses));
        }

        private SchemaSpecification? Body()
        {
            if (!hasBody)
            {
                return null;
            }
            var properties = new OrderedDictionary<string, SchemaSpecification>();
            if (OffersStream)
            {
                properties["stream"] = new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("boolean"), SchemaMembers.None()));
            }
            return new SchemaSpecification(
                new DeclaredValues(Request is null ? null : new ExampleValue(Request), EnumeratedValues.None()),
                new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, []), null)));
        }
    }
}
