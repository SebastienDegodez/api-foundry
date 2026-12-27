using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractExpectedErrors"/> (E1.9): what the traits of each operation make expected, as
/// <c>audit.expected-errors</c> reads them. No entry point: the adapter of another context calls it through the interface, the
/// composition root registers it.
/// </summary>
public sealed class ContractExpectedErrors(IContractOutlines outlines) : IContractExpectedErrors
{
    public IReadOnlyDictionary<string, IReadOnlyList<string>>? ExpectedErrors(string content)
    {
        try
        {
            return outlines.Outline(content).Operations().Values.ToDictionary(operation => operation.Location.Site.Name, Expected);
        }
        catch (ContractNotReadableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private static IReadOnlyList<string> Expected(OperationOutline operation) => [.. operation.Declaration.Traits.ExpectedErrors()];
}
