using System.Text.RegularExpressions;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The Go module of the person's project, as its <c>go.mod</c> names it: the path every package of the project is imported by
/// (<c>github.com/acme/checkout</c>). Only a path Go accepts: letters, digits and <c>-._~+</c>, no element starting with a dash
/// nor empty, so that Kiota never reads it as one of its options.
/// </summary>
public sealed partial record GoModule
{
    public GoModule(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        Path = Written().IsMatch(path) ? path : throw new ArgumentException("not the path of a Go module", nameof(path));
    }

    public string Path { get; }

    [GeneratedRegex(@"\A[A-Za-z0-9._~+][A-Za-z0-9._~+-]*(/[A-Za-z0-9._~+][A-Za-z0-9._~+-]*)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Written();
}
