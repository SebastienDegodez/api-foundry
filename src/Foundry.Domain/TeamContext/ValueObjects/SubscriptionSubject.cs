using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// What a team subscribes to (FR-303): an API, and one of its operations when the subscription covers that one alone,
/// named as the « Changements » page names it (its identifier, else its verb and path); none for the whole API.
/// </summary>
public sealed record SubscriptionSubject(ApiName Api, string? Operation)
{
    /// <summary>The longest name of an API or an operation a subscription holds.</summary>
    public const int Longest = 200;

    /// <summary>
    /// The subject these names give, trimmed, no operation for the whole API; none when the API is blank, or when a name is
    /// longer than <see cref="Longest"/> or holds a control character.
    /// </summary>
    public static SubscriptionSubject? Named(string? api, string? operation)
    {
        var name = api?.Trim();
        var covered = string.IsNullOrWhiteSpace(operation) ? null : operation.Trim();
        return IsName(name) && (covered is null || IsName(covered)) ? new SubscriptionSubject(new ApiName(name!), covered) : null;
    }

    private static bool IsName(string? name) => !string.IsNullOrEmpty(name) && name.Length <= Longest && !name.Any(char.IsControl);
}
