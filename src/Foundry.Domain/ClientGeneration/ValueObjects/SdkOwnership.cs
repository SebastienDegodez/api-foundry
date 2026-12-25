namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Who owns a file of an SDK repository (EP-007): Foundry, for what Kiota generated and the contract it read, which only a
/// generation rewrites; the team, for what Foundry created once at the initialisation and never touches again, but for the version
/// of the project and the head entry of the changelog, which each regeneration writes in the team's own files.
/// </summary>
public enum SdkOwnership
{
    Generated,
    CreatedOnce,
    CreatedOnceButVersion,
    CreatedOnceButHeadEntry,
}
