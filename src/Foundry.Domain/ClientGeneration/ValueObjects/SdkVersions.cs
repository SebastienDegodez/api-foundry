namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The versions a regeneration starts from (EP-007): <see cref="Current"/>, the one of the main branch, none when the team
/// manages it elsewhere than in the line Foundry writes; and <see cref="Chosen"/>, the one the team wrote on the pull request still
/// open, none when it left the one Foundry deduced. The next one always starts from the main branch, so that a pull request
/// computed again is never raised twice.
/// </summary>
public sealed record SdkVersions(SdkVersion? Current, SdkVersion? Chosen = null)
{
    /// <summary>The version deduced from the main branch; none when the team manages it.</summary>
    public SdkVersion? Deduced(SdkBump bump) => Current?.Raised(bump);

    /// <summary>The version deduced, or the one the team chose unless it is below: a choice never hides a change that breaks.</summary>
    public SdkVersion? Next(SdkBump bump) =>
        Deduced(bump) is { } deduced && Chosen is not null && !Chosen.IsBelow(deduced) ? Chosen : Deduced(bump);
}
