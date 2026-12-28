using Foundry.Domain.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The body of a trial with one's own values (P1.5): the values of the path by their names, the whole query string and the body, each absent when
/// it stays as the example writes it.
/// </summary>
internal sealed record TrialChangesRequest(IReadOnlyDictionary<string, string?>? Path, IReadOnlyList<TrialChangesRequest.Parameter?>? Query, string? Body)
{
    /// <summary>The most bytes read: the longest body, whose characters JSON may escape, and the address.</summary>
    public const int Largest = 2 * 1024 * 1024;

    public TrialChanges ToChanges() => new(
        new TrialAddressChanges(
            (Path ?? new Dictionary<string, string?>()).ToDictionary(value => value.Key, value => value.Value ?? string.Empty),
            Query?.Select(parameter => new TrialParameter(parameter?.Name ?? string.Empty, parameter?.Value ?? string.Empty)).ToList()),
        Body);

    internal sealed record Parameter(string? Name, string? Value);
}
