using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Which source description of an existing Arazzo the contract given stands for (E3.8): the document's only one, else
/// the one whose qualified steps (<c>$sourceDescriptions.orders.createOrder</c>, or an <c>operationPath</c> on
/// <c>{$sourceDescriptions.orders.url}</c>) the contract resolves most, ties to the one whose <c>url</c> names the
/// contract's file, then the first declared; none when no step of any resolves and no <c>url</c> names the file. A step
/// qualified by any other names none of the contract's operations.
/// </summary>
internal static class ArazzoSources
{
    private static readonly char[] Query = ['?', '#'];

    internal static string? ContractOf(WrittenWorkflows written, WorkflowContract contract)
    {
        var sources = written.Sources;
        if (sources.Count == 1)
        {
            return sources[0].Name;
        }

        var resolved = written.Workflows.SelectMany(workflow => workflow.Steps).Select(step => step.Call.Operation)
            .Where(operation => operation.In(contract.Operations) is not null)
            .Select(operation => operation.Source()).OfType<string>()
            .GroupBy(source => source, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.LongCount(), StringComparer.Ordinal);
        var file = File(contract.Source.Location);
        return sources.Where(source => resolved.ContainsKey(source.Name) || File(source.Url) == file)
            .OrderByDescending(source => resolved.GetValueOrDefault(source.Name, 0L))
            .ThenBy(source => File(source.Url) != file)
            .Select(source => source.Name).FirstOrDefault();
    }

    /// <summary>The file a location names: <c>order-api-1.3.yaml</c> of <c>../order-api-1.3.yaml?raw</c>.</summary>
    private static string File(string location)
    {
        var path = location.Split(Query, 2)[0];
        return path[(path.LastIndexOf('/') + 1)..];
    }
}
