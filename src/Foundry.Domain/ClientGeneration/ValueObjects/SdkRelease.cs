namespace Foundry.Domain.ClientGeneration;

/// <summary>What a regeneration releases of an SDK (EP-007): the versions it starts from, and the changes of its contract.</summary>
public sealed record SdkRelease(SdkVersions Versions, SdkChanges Changes)
{
    public SdkBump Bump => Changes.Bump();

    /// <summary>The version of the main branch; none when the team manages it.</summary>
    public SdkVersion? Previous => Versions.Current;

    /// <summary>The version its changes call for; none when the team manages it.</summary>
    public SdkVersion? Deduced => Versions.Deduced(Bump);

    /// <summary>The version of the pull request: the one deduced, or the one the team chose on it.</summary>
    public SdkVersion? Next => Versions.Next(Bump);
}
