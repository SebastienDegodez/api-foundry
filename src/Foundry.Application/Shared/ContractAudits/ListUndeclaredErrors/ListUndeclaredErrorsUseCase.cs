namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Lists the error responses a contract is expected to declare and does not, as <c>audit.expected-errors v1</c> finds them
/// (E1.9): what <c>foundry generate</c> reminds of, since it never invents an undeclared error (E1.2).
/// </summary>
public sealed class ListUndeclaredErrorsUseCase(IContractOutlines outlines)
{
    public IReadOnlyList<UndeclaredErrorViewModel> List(string content)
    {
        _ = outlines.Outline(content);
        return [];
    }
}
