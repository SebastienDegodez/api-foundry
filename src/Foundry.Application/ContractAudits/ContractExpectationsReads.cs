using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractExpectations"/> (E1.9): what the traits of each operation make expected, as
/// <c>audit.expected-errors</c> reads them, and the references <c>audit.references</c> finds broken. No entry point: the
/// adapter of another context calls it through the interface, the composition root registers it.
/// </summary>
public sealed class ContractExpectationsReads(IContractOutlines outlines) : IContractExpectations
{
    public ContractExpectations? Read(string content)
    {
        try
        {
            var outline = outlines.Outline(content);
            return new ContractExpectations(
                outline.Operations().Values.ToDictionary(operation => operation.Location.Site.Name, Expected),
                outline.References().Unresolved().Count > 0);
        }
        catch (ContractNotReadableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    public ContractNotReadableReason? Flaw(string content)
    {
        try
        {
            outlines.Outline(content);
            return null;
        }
        catch (ContractNotReadableException unreadable)
        {
            return unreadable.Reason;
        }
    }

    private static IReadOnlyList<string> Expected(OperationOutline operation) => [.. operation.Declaration.Traits.ExpectedErrors()];
}
