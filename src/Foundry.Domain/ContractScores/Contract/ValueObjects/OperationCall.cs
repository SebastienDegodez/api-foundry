using System.Text.RegularExpressions;

namespace Foundry.Domain.ContractScores.Contract;

/// <summary>How an operation is called: its method on its path, and what the caller gives.</summary>
public sealed record OperationCall(OperationRoute Route, OperationInput Input)
{
    private static readonly string[] WithoutBody = ["GET", "HEAD", "DELETE"];

    /// <summary>The usual names of what asks for a part of a list, without case nor punctuation.</summary>
    private static readonly string[] Pages = ["page", "pagesize", "pagetoken", "pagenumber", "perpage", "limit", "offset", "cursor", "skip", "top"];

    /// <summary>The usual names of what moves in a list: a mark given by the answer before, a number of rows, a number of page.</summary>
    private static readonly string[][] Moves = [["cursor", "pagetoken"], ["offset", "skip"], ["page", "pagenumber"]];

    /// <summary>The usual names of what tries a change without making it.</summary>
    private static readonly string[] DryRuns = ["dryrun", "xdryrun", "validateonly"];

    /// <summary>Whether it uses its method as HTTP defines it: a body on a GET, a HEAD or a DELETE has no meaning (RFC 9110).</summary>
    internal bool KeepsToItsMethod() => !(Input.Body is not null && WithoutBody.Contains(Route.Method));

    /// <summary>Whether the caller may give a key that makes a second try harmless, whatever the exact name of the parameter: the standard one is a draft.</summary>
    internal bool TakesAnIdempotencyKey() => Input.Parameters.Any(parameter => parameter.Name.Contains("idempoten", StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether the caller may ask for a part of what it lists.</summary>
    internal bool TakesAPage() => Input.HasOneOf(Pages);

    /// <summary>The ways it lets the caller move in what it lists; none when it only takes a size, or does not read.</summary>
    internal IEnumerable<string[]> WaysToPage() => Route.Method == "GET" ? Moves.Where(way => Input.HasOneOf(way)) : [];

    /// <summary>Whether a change may be tried without making it.</summary>
    internal bool TakesADryRun() => Route.Changes() && Input.HasOneOf(DryRuns);

    /// <summary>Whether a change is refused when someone else changed the resource first (RFC 9110).</summary>
    internal bool ProtectsFromOverwriting() => Route.Changes() && Input.HasOneOf("ifmatch");
}

/// <summary>What the caller of an operation gives: a body, none when it takes none, and its parameters, those of the path aside.</summary>
public sealed record OperationInput(SentBody? Body, IReadOnlyList<CallParameter> Parameters)
{
    /// <summary>The usual names of the number of rows of a page.</summary>
    private static readonly string[] Sizes = ["pagesize", "maxpagesize", "perpage", "itemsperpage", "limit", "pagelimit", "top", "take", "maxresults"];

    /// <summary>Those that may as well filter: a size of shoe. They tell the one of a page only beside what moves in the list.</summary>
    private static readonly string[] MaybeSizes = ["size", "count", "first"];

    private static readonly string[] Moves = ["page", "pagenumber", "pagetoken", "cursor", "after", "offset", "skip"];

    /// <summary>Whether it has a parameter of one of these names, whatever its case and its punctuation (<c>page_size</c>, <c>$top</c>).</summary>
    internal bool HasOneOf(params IEnumerable<string> names) => Parameters.Select(parameter => parameter.Bare()).Intersect(names).Any();

    /// <summary>How many rows a page of a list holds at most, what holds them having this maximum: the smallest the contract writes, none when it writes none.</summary>
    internal int? MostRows(int? held) => Parameters.Where(TellsTheSize).Select(parameter => parameter.Maximum).Append(held).Min();

    private bool TellsTheSize(CallParameter parameter) => Sizes.Contains(parameter.Bare()) || (MaybeSizes.Contains(parameter.Bare()) && HasOneOf(Moves));
}

/// <summary>A parameter of an operation: its name, and the largest number it takes, none when the contract writes none.</summary>
public sealed record CallParameter(string Name, int? Maximum)
{
    /// <summary>Its name without case nor punctuation.</summary>
    internal string Bare() => new([.. Name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant)]);
}

/// <summary>The method of an operation (<c>POST</c>) and its path (<c>/claims/{claimId}/close</c>).</summary>
public sealed partial record OperationRoute(string Method, string Path)
{
    private static readonly string[] Writes = ["POST", "PUT", "PATCH", "DELETE"];

    /// <summary>The usual names of what takes an action back, in English then in French: the whole segment, never a part of a word.</summary>
    private static readonly string[] Reversals =
    [
        "cancel", "cancellation", "cancellations", "refund", "refunds", "reversal", "reversals", "reverse", "restore", "revoke", "rollback", "undo", "void", "withdraw", "withdrawal",
        "annulation", "annulations", "annuler", "remboursement", "remboursements", "restaurer", "retirer",
    ];

    internal ContractPlace Place() => new(Method + " " + Path);

    internal bool Changes() => Writes.Contains(Method);

    /// <summary>Whether it replaces or modifies a resource that exists already.</summary>
    internal bool Modifies() => Method is "PUT" or "PATCH";

    /// <summary>Whether its path ends with the identifier of a resource: <c>/claims/{claimId}</c>.</summary>
    internal bool LeadsToOne() => Path.TrimEnd('/').EndsWith('}');

    /// <summary>
    /// Whether it takes back what a creation on this route made: it deletes the resource of the creation, or does on it what
    /// undoes it (<c>/orders/{orderId}/cancel</c>).
    /// </summary>
    internal bool Undoes(OperationRoute creation)
    {
        if (!Path.StartsWith(creation.Path.TrimEnd('/') + "/{", StringComparison.Ordinal))
        {
            return false;
        }

        var below = Path[(creation.Path.TrimEnd('/').Length + 1)..].TrimEnd('/').Split('/');
        return below.Length == 1 ? Method == "DELETE" : below.Length == 2 && Changes() && Reversals.Contains(below[1].ToLowerInvariant());
    }

    /// <summary>Whether no segment of its path starts with a verb its method already says: <c>/getClaim</c>, <c>/create-claim</c>, never <c>/updates</c>.</summary>
    internal bool NamesResources() => !Path.Split('/').Any(segment => Verb().IsMatch(segment));

    [GeneratedRegex("^([Gg]et|[Cc]reate|[Uu]pdate|[Dd]elete)(?![a-z])")]
    private static partial Regex Verb();
}
