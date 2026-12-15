using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Lists the error responses a contract is expected to declare and does not, operation by operation and in status order,
/// as <c>audit.expected-errors v1</c> finds them (E1.9): what <c>foundry generate</c> reminds of, since it never invents an
/// undeclared error (E1.2). A contract the audit cannot read lists none: the generation reads it on its own.
/// </summary>
public sealed class ListUndeclaredErrorsUseCase(IContractOutlines outlines)
{
    public IReadOnlyList<UndeclaredErrorViewModel> List(string content)
    {
        try
        {
            return Undeclared(outlines.Outline(content));
        }
        catch (ContractNotReadableException)
        {
            return [];
        }
    }

    private static List<UndeclaredErrorViewModel> Undeclared(ContractOutline outline) =>
    [
        .. outline.Operations().Values.SelectMany(operation => operation.UndeclaredErrors()
            .Select(status => new UndeclaredErrorViewModel(operation.Location.Site.Name, status))),
    ];
}
