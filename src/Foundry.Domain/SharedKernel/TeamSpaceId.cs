namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The team space everything belongs to (shared kernel): a slug of lower-case letters, digits and hyphens,
/// starting with a letter or a digit, so that it names one team folder and no other.
/// </summary>
public sealed record TeamSpaceId
{
    /// <summary>The reason given when a text is no team space.</summary>
    public const string NotATeamSpace = "not-a-team-space";

    public TeamSpaceId(string value)
    {
        Value = IsTeamSpace(value) ? value : throw new ArgumentException(NotATeamSpace, nameof(value));
    }

    public string Value { get; }

    public static bool IsTeamSpace(string? text) => Slug.IsSlug(text);
}
