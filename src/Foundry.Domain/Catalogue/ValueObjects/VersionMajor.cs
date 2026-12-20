using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The major of a version (Q4): the digits that start a version (<c>3.0.0</c>, <c>v3</c>), or those of the version prefix of
/// the path of an operation (<c>POST /v3/refunds</c>).
/// </summary>
public sealed partial record VersionMajor(string Digits)
{
    /// <summary>The major the path of this operation names by its version prefix; none for a path that starts with none.</summary>
    public static VersionMajor? OfPath(OperationKey operation) => Of(PathPrefix().Match(operation.Value));

    /// <summary>The major of this version; none for a version that starts with no digit.</summary>
    public static VersionMajor? OfVersion(ApiVersion version) => Of(VersionStart().Match(version.Value));

    /// <summary>Whether this version has this major.</summary>
    public bool Names(ApiVersion version) => OfVersion(version) == this;

    private static VersionMajor? Of(Match match) => match.Success ? new VersionMajor(match.Groups[1].Value) : null;

    [GeneratedRegex(@"\A\S+ /v(\d+)(?:/|\z)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex PathPrefix();

    [GeneratedRegex(@"\Av?(\d+)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex VersionStart();
}
