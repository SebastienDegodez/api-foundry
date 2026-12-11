namespace Foundry.Domain.Contract;

/// <summary>
/// Each client error response an operation is expected to declare and does not, one finding per status at the operation
/// (E1.9): <c>404</c> for a resource named in its path, <c>400</c> for a constrained request body, <c>401</c> under a
/// security requirement and <c>403</c> when it names scopes. Its argument is the status.
/// </summary>
public sealed class ExpectedErrorsRule : IAuditRule
{
    public RuleDescriptor Descriptor => new(new RuleIdentity("audit.expected-errors", 1), RuleFamily.ErrorResponses);

    public RuleLevel Level => RuleLevel.Warning;

    public IReadOnlyList<Observation> Observe(ContractOutline contract) =>
        [.. contract.Operations().Values.SelectMany(operation => operation.UndeclaredErrors()
            .Select(status => new Observation(FindingArguments.Of(status), Locations.Of(operation.Location))))];
}
