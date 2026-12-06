using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// The part each source of an API plays in a team space (E1.9): when Microcks and the repository both hold it, the
/// source the team designated is the primary one and the other is its secondary copy.
/// </summary>
internal sealed class SourceRoles
{
    internal const string Primary = "primary";
    internal const string Secondary = "secondary";
    internal const string NoMicrocksCopy = "no-microcks-copy";
    internal const string None = "";

    private readonly Dictionary<SourceKind, HashSet<ApiIdentity>> apisBySource;
    private readonly PrimarySource primary;

    private SourceRoles(Dictionary<SourceKind, HashSet<ApiIdentity>> apisBySource, PrimarySource primary)
    {
        this.apisBySource = apisBySource;
        this.primary = primary;
    }

    internal static SourceRoles Of(IEnumerable<ContractAudited> audits, PrimarySource primary) =>
        new(audits.GroupBy(audited => audited.Source()).ToDictionary(group => group.Key, group => group.Select(Api).ToHashSet()), primary);

    /// <summary>The key of the primary copy of a secondary one; empty when there is none.</summary>
    internal static string PrimaryKeyOf(ContractAudited secondary, IEnumerable<ContractAudited> audits) =>
        audits.FirstOrDefault(other => other.Source() != secondary.Source() && other.Source() != SourceKind.File && Api(other) == Api(secondary))?.Key()
            ?? None;

    /// <summary>The part this audit's source plays.</summary>
    internal string Of(ContractAudited audited)
    {
        if (audited.Source() == SourceKind.Microcks)
        {
            return Holds(SourceKind.Git, audited) && primary == PrimarySource.Git ? Secondary : Primary;
        }
        return audited.Source() == SourceKind.Git ? RepositoryRole(audited) : None;
    }

    private string RepositoryRole(ContractAudited audited)
    {
        if (!Holds(SourceKind.Microcks, audited))
        {
            return NoMicrocksCopy;
        }
        return primary == PrimarySource.Microcks ? Secondary : Primary;
    }

    private bool Holds(SourceKind source, ContractAudited audited) =>
        apisBySource.TryGetValue(source, out var apis) && apis.Contains(Api(audited));

    private static ApiIdentity Api(ContractAudited audited) => audited.Audit.Contract.Api;
}
