using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The business header that correlates the calls of a journey (§14 H9), its name lower-cased as the traffic keeps
/// header names: 1 to 64 letters, digits, <c>-</c>, <c>_</c> or <c>.</c> (<see cref="CorrelationHeaderInvalidException"/>).
/// </summary>
public sealed partial record CorrelationHeader
{
    /// <summary>The header a team correlates by when it names none.</summary>
    public const string Standard = "x-correlation-id";

    public CorrelationHeader(string name)
    {
        Name = name is null || !Named().IsMatch(name) ? throw new CorrelationHeaderInvalidException() : name;
    }

    public string Name { get; }

    /// <summary>The header as written, lower-cased; <see cref="Standard"/> when blank.</summary>
    public static CorrelationHeader Of(string? written)
    {
        var name = written is null ? "" : PlainText.LowerCaseRoot(PlainText.Strip(written));
        return new CorrelationHeader(name.Length == 0 ? Standard : name);
    }

    [GeneratedRegex("^[a-z0-9._\\-]{1,64}\\z")]
    private static partial Regex Named();
}
