namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The version the team wrote on the pull request still open (EP-007), and whether that pull request already holds the contract
/// being generated from: the team then read what this contract changes before it chose.
/// </summary>
public sealed record SdkChosenVersion(SdkVersion Version, bool ForThisContract)
{
    /// <summary>This version, unless it is below the one deduced: a choice never hides a change that breaks. Chosen for this very contract, it stands unless it is below the one of the main branch.</summary>
    public SdkVersion Over(SdkVersion current, SdkVersion deduced) => Version.IsBelow(ForThisContract ? current : deduced) ? deduced : Version;
}
