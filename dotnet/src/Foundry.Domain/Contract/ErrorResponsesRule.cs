namespace Foundry.Domain.Contract;

/// <summary>An operation that declares no client error response (E1.9).</summary>
public sealed class ErrorResponsesRule : IAuditRule
{
    private static readonly RuleDescriptor Identified = new(new RuleIdentity("audit.error-responses", 1), RuleFamily.ErrorResponses);

    public RuleDescriptor Descriptor => Identified;

    public RuleLevel Level => RuleLevel.Error;

    public IReadOnlyList<Observation> Observe(ContractOutline contract) =>
        [.. contract.Operations().Values.Where(operation => !operation.Responses().DeclareClientError())
            .Select(operation => new Observation(FindingArguments.None(), Locations.Of(operation.Location)))];
}
