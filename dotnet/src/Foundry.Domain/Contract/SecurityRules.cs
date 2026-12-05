namespace Foundry.Domain.Contract;

/// <summary>The ten security rules, in the order of the OWASP API Security Top 10 (E1.18).</summary>
public static class SecurityRules
{
    /// <summary>API1: a path parameter that is an integer identifier, easy to guess.</summary>
    public static SecurityRule ObjectIdentifiers { get; } = new ObjectIdentifiersRule();

    /// <summary>API2: an operation no security requirement applies to, unless it declares itself public with its own <c>security: []</c>.</summary>
    public static SecurityRule Authentication { get; } = new AuthenticationRule();

    /// <summary>API3: a schema that accepts any extra property.</summary>
    public static SecurityRule OpenSchemas { get; } = new OpenSchemasRule();

    /// <summary>API4: strings and arrays a request takes without bound, as one finding.</summary>
    public static SecurityRule UnboundedInputs { get; } = new UnboundedInputsRule();

    /// <summary>API5: a secured operation that declares no <c>403</c> response.</summary>
    public static SecurityRule ForbiddenResponses { get; } = new ForbiddenResponsesRule();

    /// <summary>API6: an operation that changes state and declares no <c>429</c> response, so nothing says how its flow is throttled.</summary>
    public static SecurityRule RateLimits { get; } = new RateLimitsRule();

    /// <summary>API7: a name a request takes whose value is a URL the server may fetch, at its first use as an input.</summary>
    public static SecurityRule UrlInputs { get; } = new UrlInputsRule();

    /// <summary>API8: a server reached over plain <c>http://</c>.</summary>
    public static SecurityRule Transport { get; } = new TransportRule();

    /// <summary>API9: a server that does not say which environment it is.</summary>
    public static SecurityRule ServerInventory { get; } = new ServerInventoryRule();

    /// <summary>API10: a <c>$ref</c> to a document fetched over plain <c>http://</c>.</summary>
    public static SecurityRule RemoteReferences { get; } = new RemoteReferencesRule();

    public static IReadOnlyList<IAuditRule> All { get; } =
        [ObjectIdentifiers, Authentication, OpenSchemas, UnboundedInputs, ForbiddenResponses, RateLimits, UrlInputs, Transport, ServerInventory, RemoteReferences];

    private sealed class ObjectIdentifiersRule() : SecurityRule("object-identifiers", OwaspCategory.Api1, RuleLevel.Warning)
    {
        public override IReadOnlyList<Observation> Observe(ContractOutline contract) =>
            Each(Having(contract, OperationTrait.NumericIdentifier));
    }

    private sealed class AuthenticationRule() : SecurityRule("authentication", OwaspCategory.Api2, RuleLevel.Error)
    {
        public override IReadOnlyList<Observation> Observe(ContractOutline contract) =>
            Each(contract.Operations().Values
                .Where(operation => operation.Has(OperationTrait.Unsecured) && !operation.Has(OperationTrait.Public))
                .Select(operation => operation.Location));
    }

    private sealed class OpenSchemasRule() : SecurityRule("open-schemas", OwaspCategory.Api3, RuleLevel.Warning)
    {
        public override IReadOnlyList<Observation> Observe(ContractOutline contract) => Each(contract.Marked(MarkKind.OpenSchema));
    }

    private sealed class UnboundedInputsRule() : SecurityRule("unbounded-inputs", OwaspCategory.Api4, RuleLevel.Warning)
    {
        public override IReadOnlyList<Observation> Observe(ContractOutline contract) => Together(contract.Marked(MarkKind.UnboundedSchema));
    }

    private sealed class ForbiddenResponsesRule() : SecurityRule("forbidden-responses", OwaspCategory.Api5, RuleLevel.Warning)
    {
        public override IReadOnlyList<Observation> Observe(ContractOutline contract) =>
            Each(contract.Operations().Values
                .Where(operation => !operation.Has(OperationTrait.Unsecured) && !operation.Responses().Declare("403"))
                .Select(operation => operation.Location));
    }

    private sealed class RateLimitsRule() : SecurityRule("rate-limits", OwaspCategory.Api6, RuleLevel.Warning)
    {
        public override IReadOnlyList<Observation> Observe(ContractOutline contract) =>
            Each(contract.Operations().Values
                .Where(operation => operation.Has(OperationTrait.ChangesState) && !operation.Responses().Declare("429"))
                .Select(operation => operation.Location));
    }

    private sealed class UrlInputsRule() : SecurityRule("url-inputs", OwaspCategory.Api7, RuleLevel.Warning)
    {
        private static readonly string[] UrlWords = ["url", "uri", "callback", "webhook", "redirect"];

        public override IReadOnlyList<Observation> Observe(ContractOutline contract)
        {
            var inputs = contract.Marked(MarkKind.InputName).ToHashSet();
            var names = new PropertyNames(new([.. contract.Names().Values.Where(name => inputs.Contains(name.Location))]));
            return [.. names.FirstUses().Where(TakesUrl).Select(name => Observed([name.Spelling], [name.Location]))];
        }

        /// <summary><c>callbackUrl</c>, <c>redirect_uri</c>: its last word names a URL.</summary>
        private static bool TakesUrl(PropertyName name) => UrlWords.Contains(name.Words().Split(' ')[^1]);
    }

    private sealed class TransportRule() : SecurityRule("transport", OwaspCategory.Api8, RuleLevel.Error)
    {
        public override IReadOnlyList<Observation> Observe(ContractOutline contract) => Each(contract.Marked(MarkKind.PlainHttpServer));
    }

    private sealed class ServerInventoryRule() : SecurityRule("server-inventory", OwaspCategory.Api9, RuleLevel.Warning)
    {
        public override IReadOnlyList<Observation> Observe(ContractOutline contract) => Each(contract.Marked(MarkKind.UndescribedServer));
    }

    private sealed class RemoteReferencesRule() : SecurityRule("remote-references", OwaspCategory.Api10, RuleLevel.Warning)
    {
        private const string PlainHttp = "http://";

        public override IReadOnlyList<Observation> Observe(ContractOutline contract) =>
            [.. contract.References().Written
                .Where(reference => reference.Target.StartsWith(PlainHttp, StringComparison.OrdinalIgnoreCase))
                .Select(reference => Observed([reference.Target], [reference.Location]))];
    }
}
