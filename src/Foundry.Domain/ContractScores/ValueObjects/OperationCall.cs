using System.Text.RegularExpressions;

namespace Foundry.Domain.ContractScores;

/// <summary>How an operation is called: its method on its path, and what the caller gives.</summary>
public sealed record OperationCall(OperationRoute Route, OperationInput Input)
{
    private static readonly string[] WithoutBody = ["GET", "HEAD", "DELETE"];

    /// <summary>Whether it uses its method as HTTP defines it: a body on a GET, a HEAD or a DELETE has no meaning (RFC 9110).</summary>
    internal bool KeepsToItsMethod() => !(Input.HasBody && WithoutBody.Contains(Route.Method));

    /// <summary>Whether the caller may give a key that makes a second try harmless, whatever the exact name of the parameter: the standard one is a draft.</summary>
    internal bool TakesAnIdempotencyKey() => Input.Parameters.Any(name => name.Contains("idempoten", StringComparison.OrdinalIgnoreCase));
}

/// <summary>What the caller of an operation gives: a body or not, and the names of its parameters.</summary>
public sealed record OperationInput(bool HasBody, IReadOnlyList<string> Parameters);

/// <summary>The method of an operation (<c>POST</c>) and its path (<c>/claims/{claimId}/close</c>).</summary>
public sealed partial record OperationRoute(string Method, string Path)
{
    private static readonly string[] Writes = ["POST", "PUT", "PATCH", "DELETE"];

    internal bool Changes() => Writes.Contains(Method);

    /// <summary>Whether no segment of its path starts with a verb its method already says: <c>/getClaim</c>, <c>/create-claim</c>, never <c>/updates</c>.</summary>
    internal bool NamesResources() => !Path.Split('/').Any(segment => Verb().IsMatch(segment));

    [GeneratedRegex("^([Gg]et|[Cc]reate|[Uu]pdate|[Dd]elete)(?![a-z])")]
    private static partial Regex Verb();
}
