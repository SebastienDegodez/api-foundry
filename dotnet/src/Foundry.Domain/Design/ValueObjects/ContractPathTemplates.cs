namespace Foundry.Domain.Design;

/// <summary>
/// The path templates of a team space's contracts, in contract order, each named after its contract (E2.8). A template that
/// is not a valid path pattern is left out.
/// </summary>
public sealed class ContractPathTemplates
{
    private readonly IReadOnlyList<PathPattern> templates;

    private ContractPathTemplates(IEnumerable<PathPattern> templates)
    {
        this.templates = [.. templates];
    }

    /// <summary>The path templates of these contracts, the first contract's first.</summary>
    public static ContractPathTemplates Of(IEnumerable<RestContract> contracts) => new(contracts.SelectMany(TemplatesOf));

    private static IEnumerable<PathPattern> TemplatesOf(RestContract contract) =>
        contract.OperationKeys()
            .Select(key => key.Value[(key.Value.IndexOf(' ', StringComparison.Ordinal) + 1)..])
            .Distinct()
            .Select(path => Parsed(path, NamingOrigin.Contract(contract.Api)))
            .OfType<PathPattern>();

    private static PathPattern? Parsed(string path, NamingOrigin origin)
    {
        try
        {
            return PathPattern.Parse(path, origin);
        }
        catch (PathPatternInvalidException)
        {
            return null;
        }
    }

    /// <summary>The template that fits the path: an exact one first, then the one with the fewest parameters, then the first; null when none does.</summary>
    internal PathPattern? Fitting(ObservedPath path) =>
        templates.Where(template => template.Fits(path)).MinBy(template => template.NamedCount());
}
