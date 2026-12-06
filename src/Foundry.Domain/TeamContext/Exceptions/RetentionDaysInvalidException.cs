namespace Foundry.Domain.TeamContext;

/// <summary>A retention of a team space's traffic refused (§11 Données, H3): the text as typed and the bound it breaks.</summary>
public sealed class RetentionDaysInvalidException(string text, RetentionBound bound) : ArgumentException(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "RetentionDaysInvalid";

    /// <summary>The retention as typed.</summary>
    public string Text { get; } = text;

    /// <summary>The bound it breaks.</summary>
    public RetentionBound Bound { get; } = bound;
}
