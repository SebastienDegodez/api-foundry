using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Languages;

/// <summary>
/// The API's file-name stem: its name and version in lower case, words joined by <c>-</c>; « API Pastry » 2.0 gives
/// <c>api-pastry-2.0</c>.
/// </summary>
public sealed partial record ApiSlug(string Value)
{
    public static ApiSlug Of(ApiIdentity api) =>
        new(string.Join('-', WordSeparators().Split(api.DisplayName().ToLowerInvariant()).Where(word => word.Length > 0)));

    [GeneratedRegex("[^A-Za-z0-9.]+")]
    private static partial Regex WordSeparators();
}
