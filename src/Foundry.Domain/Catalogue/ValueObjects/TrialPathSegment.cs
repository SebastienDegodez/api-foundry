namespace Foundry.Domain.Catalogue;

/// <summary>A segment of the path of an operation that holds one parameter, <c>v{version}</c>: what stands around it, and its name.</summary>
internal sealed record TrialPathSegment(TrialPathSegment.Around Fixed, string Parameter)
{
    /// <summary>The segment of this template; none when it holds no parameter, or several, whose values nothing tells apart.</summary>
    internal static TrialPathSegment? Of(string template)
    {
        var parts = template.Split("{}".ToCharArray());
        return parts.Length == 3 ? new(new Around(parts[0], parts[2]), parts[1]) : null;
    }

    /// <summary>
    /// The segment with this value, escaped; refused when it is empty, when it holds a separator, which a server may read even escaped, or
    /// when it would climb the path.
    /// </summary>
    internal string With(string value)
    {
        var segment = Fixed.Before + value + Fixed.After;
        return value.Length == 0 || value.Any(IsSeparator) || segment is "." or ".."
            ? throw new TrialValueRefusedException(Parameter)
            : Fixed.Before + Uri.EscapeDataString(value) + Fixed.After;
    }

    private static bool IsSeparator(char character) => character is '/' or '\\' || char.IsControl(character);

    /// <summary>What a segment writes before and after its parameter.</summary>
    internal sealed record Around(string Before, string After);
}
