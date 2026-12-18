using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Where a change sits in its operation, as <c>diff.classifier v1</c> places it: its part (<c>request</c> or the response status) and its location (<c>body</c>, <c>reason</c>).</summary>
public sealed record ChangePlace(MessagePart Part, ValueList<string> Location)
{
    internal bool IsIn(string part) => Part.Text == part;

    internal IEnumerable<string> Fingerprint() => [Part.Text, string.Join('/', Location)];
}
