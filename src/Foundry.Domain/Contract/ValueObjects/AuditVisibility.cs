using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// Which saved audits a team space may see (API ownership rule, §11 Isolation): a git audit while the repository it was read
/// from is still the team's declared one and its owner admits the team; a Microcks audit while the owner of its API admits
/// the team; never another team's nor that of an API no team owns (A4.2). Decides from plain values that the caller has read.
/// </summary>
public sealed class AuditVisibility(TeamSpaceId teamSpaceId)
{
    /// <summary>
    /// The audits among those kept that the team space sees: the git audits only when its repository admits the team, the
    /// Microcks audits only when the owner of their API admits it. Without the owners (Microcks does not answer), every
    /// Microcks audit is kept.
    /// </summary>
    public List<ContractAudited> Shown(
        IReadOnlyList<ContractAudited> kept,
        bool repositoryAdmits,
        IReadOnlyDictionary<ApiIdentity, ApiOwner>? owners)
    {
        var visible = kept.Where(audited => audited.Source() != SourceKind.Git || repositoryAdmits);
        return [.. owners is null ? visible : visible.Where(audited => IsShown(audited, owners))];
    }

    /// <summary>Whether a git audit's repository is read to decide it (the caller reads it only then).</summary>
    public static bool ReadsRepository(ContractAudited audited) => audited.Source() == SourceKind.Git;

    /// <summary>Whether a Microcks audit's API owner is read to decide it (the caller reads it only then).</summary>
    public static bool ReadsOwner(ContractAudited audited) => audited.Source() == SourceKind.Microcks;

    /// <summary>
    /// Whether one saved audit is shown on its own: a git audit by its repository, a Microcks audit by the owner of its API,
    /// any other always. The caller passes a read only when <see cref="ReadsRepository"/> or <see cref="ReadsOwner"/> asks for it.
    /// </summary>
    public static bool Admits(ContractAudited audited, bool repositoryAdmits, bool ownerAdmits) =>
        audited.Source() == SourceKind.Git ? repositoryAdmits : !ReadsOwner(audited) || ownerAdmits;

    /// <summary>Whether the repository a git audit was read from is still the one the team declares.</summary>
    public static bool Declares(RepositoryName? declared, RepositoryName read) => declared == read;

    /// <summary>Whether an API owner admits the team space.</summary>
    public bool OwnerAdmits(ApiOwner owner) => owner.Admits(teamSpaceId);

    private bool IsShown(ContractAudited audited, IReadOnlyDictionary<ApiIdentity, ApiOwner> owners) =>
        audited.Source() != SourceKind.Microcks
        || (owners.TryGetValue(audited.Audit.Contract.Api, out var owner) && owner.Admits(teamSpaceId));
}
