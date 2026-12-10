using System.Text.RegularExpressions;

using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>A name a contract writes (a property, a parameter), as it spells it, and where (E1.9).</summary>
public sealed partial record PropertyName
{
    /// <summary>The reason given when a name is blank.</summary>
    public const string NotBlank = "name-not-blank";

    public PropertyName(string spelling, Location location)
    {
        Spelling = string.IsNullOrWhiteSpace(spelling) ? throw new ArgumentException(NotBlank, nameof(spelling)) : spelling;
        Location = location;
    }

    public string Spelling { get; }

    public Location Location { get; }

    /// <summary>
    /// The words of the name in lower case, separated by one space, whatever its convention: <c>orderId</c>,
    /// <c>order_id</c> and <c>order-id</c> are all <c>order id</c>.
    /// </summary>
    public string Words() =>
        string.Join(' ', WordBoundary().Split(Spelling).Where(word => word.Length > 0).Select(word => word.ToLowerInvariant()));

    [GeneratedRegex("[_\\-\x20\t\n\x0B\f\r.]+|(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordBoundary();
}
