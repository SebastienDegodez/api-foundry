using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// How a written step names its operation (E3.8): its <c>operationId</c> (<c>createOrder</c>, or
/// <c>$sourceDescriptions.order-api.createOrder</c>), or its <c>operationPath</c>
/// (<c>{$sourceDescriptions.order-api.url}#/paths/~1orders/post</c>); none for a step that calls a workflow. The source
/// description it names is never fetched: the contract given is the only one read, and a step qualified by another
/// source description names none of its operations (<see cref="ArazzoSources"/>).
/// </summary>
public sealed partial record WrittenOperation(string? Identifier, string? Path)
{
    private const string Qualified = "$sourceDescriptions.";
    private const string Paths = "#/paths/";

    private static readonly HashSet<string> Methods = new(StringComparer.Ordinal)
    {
        "get", "put", "post", "delete", "options", "head", "patch", "trace",
    };

    /// <summary>The operation of the contract it names, if the contract holds it.</summary>
    internal WorkflowOperation? In(WorkflowOperations operations)
    {
        var named = Identifier is { } written ? Unqualified(written) : null;
        var byIdentifier = named is null ? null : operations.Operations.FirstOrDefault(operation => operation.Identifier() == named);
        return byIdentifier ?? (Path is { } path && Key(path) is { } key ? operations.Find(key) : null);
    }

    /// <summary>
    /// The source description it is qualified by: <c>order-api</c> of <c>$sourceDescriptions.order-api.createOrder</c>
    /// or of <c>{$sourceDescriptions.order-api.url}#/paths/~1orders/post</c>.
    /// </summary>
    internal string? Source() =>
        new[] { Identifier, Path }.OfType<string>().Select(text => SourceName().Match(text)).Where(found => found.Success)
            .Select(found => found.Groups[1].Value).FirstOrDefault();

    /// <summary>
    /// What a flag names: its <c>operationId</c> when it is a plain name, else nothing; prefixed by its source
    /// description when it is not the contract's (<c>payments-api.payOrder</c>).
    /// </summary>
    internal string Detail(string? contract)
    {
        var operation = Identifier is { } written && StepGrounding.Plain(Unqualified(written)) ? Unqualified(written) : string.Empty;
        return Source() is { } named && StepGrounding.Plain(named) && named != contract ? Prefixed(named, operation) : operation;
    }

    private static string Prefixed(string source, string operation) => operation.Length == 0 ? source : source + "." + operation;

    private static string Unqualified(string identifier) =>
        identifier.StartsWith(Qualified, StringComparison.Ordinal) ? identifier[(identifier.LastIndexOf('.') + 1)..] : identifier;

    /// <summary>
    /// The key of the JSON pointer after <c>#/paths/</c>: <c>~1orders/post</c> is <c>POST /orders</c>; none when the
    /// path holds no <c>#/paths/</c>.
    /// </summary>
    private static OperationKey? Key(string written)
    {
        var paths = written.IndexOf(Paths, StringComparison.Ordinal);
        if (paths < 0)
        {
            return null;
        }

        var pointer = written[(paths + Paths.Length)..];
        var method = pointer.LastIndexOf('/');
        var verb = pointer[(method + 1)..];
        var template = pointer[..Math.Max(method, 0)].Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
        return template.StartsWith('/') && Methods.Contains(verb)
            ? new OperationKey(PlainText.UpperCaseRoot(verb) + " " + template)
            : null;
    }

    [GeneratedRegex(@"\A\{?\$sourceDescriptions\.([^.}]+)\.")]
    private static partial Regex SourceName();
}
