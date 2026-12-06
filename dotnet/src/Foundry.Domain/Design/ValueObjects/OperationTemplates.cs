using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The operations of a contract as templates, in contract order. A call belongs to the matching operation with the
/// fewest path parameters, an exact path before a template (<c>/pastry/history</c> before <c>/pastry/{name}</c>), the
/// first in contract order on a tie (E2.3).
/// </summary>
public sealed class OperationTemplates
{
    private readonly IReadOnlyList<OperationTemplate> templates;

    public OperationTemplates(IEnumerable<OperationKey> operations)
    {
        templates = [.. operations.Select(operation => new OperationTemplate(operation))];
    }

    /// <summary>The match of the call; a path a person kept fixed matches only a template without parameter (E2.12).</summary>
    internal OperationMatch? Match(CallTarget call, PathDecisions decisions)
    {
        bool fixedPath = decisions.KeepsFixed(new ObservedPath(call.Path));
        return templates.Where(template => !fixedPath || template.Exact())
            .Select(template => template.Match(call)).OfType<OperationMatch>()
            .MinBy(match => match.Values.Count());
    }
}
