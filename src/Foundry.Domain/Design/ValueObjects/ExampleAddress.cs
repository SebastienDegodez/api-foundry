using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Where the request of an example Microcks imported is sent (FR-105, EP-001-S08): its path, the path of its operation with
/// each of its path parameters (<c>{paymentId}</c>) replaced by the value the example gives it, escaped as a segment, and its
/// query string, its other parameters in their order (<c>notify=true</c>), empty when none. Microcks gives the parameters of
/// the path and of the query of an example in one list.
/// </summary>
public sealed record ExampleAddress(string Path, string Query)
{
    /// <summary>The address of the example of <paramref name="operation"/> (<c>POST /payments/{paymentId}/capture</c>) with these parameters.</summary>
    public static ExampleAddress Of(OperationKey operation, IReadOnlyList<KeyValuePair<string, string>> parameters)
    {
        ArgumentNullException.ThrowIfNull(operation);
        var template = TemplateOf(operation);
        var inPath = parameters.Where(parameter => template.Contains(Placeholder(parameter.Key), StringComparison.Ordinal)).ToList();
        var path = inPath.Aggregate(template, (resolved, parameter) =>
            resolved.Replace(Placeholder(parameter.Key), Uri.EscapeDataString(parameter.Value), StringComparison.Ordinal));
        return new(path, string.Join('&', parameters.Except(inPath).Select(Pair)));
    }

    /// <summary>The verb of <paramref name="operation"/> (<c>POST</c>).</summary>
    public static string MethodOf(OperationKey operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        return operation.Value.Split(' ', 2)[0];
    }

    private static string TemplateOf(OperationKey operation) => operation.Value.Split(' ', 2) is [_, var path] ? path : string.Empty;

    private static string Placeholder(string name) => "{" + name + "}";

    private static string Pair(KeyValuePair<string, string> parameter) =>
        Uri.EscapeDataString(parameter.Key) + "=" + Uri.EscapeDataString(parameter.Value);
}
