using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>The contracts Foundry imported for the SDK repositories, first-class collection, in the order it saw them in force (EP-007).</summary>
public sealed class SdkContractImports
{
    private readonly IReadOnlyList<SdkContractImported> imports;

    public SdkContractImports(IEnumerable<SdkContractImported> imports)
    {
        this.imports = [.. imports];
    }

    /// <summary>The last version imported for this SDK; none before the first one.</summary>
    public ContractRevision? LastOf(SdkTarget target) => Of(target).LastOrDefault();

    /// <summary>The version imported for this SDK whose text is this one; none for any other repository or commit.</summary>
    public ContractRevision? At(SdkTarget target, ContractReference reference) => Of(target).LastOrDefault(revision => revision.Origin.Reference == reference);

    /// <summary>Whether this version, now in force, is one to import: it is not the last one imported, so that a version is told once.</summary>
    public bool ShouldImport(SdkTarget target, ApiVersion inForce) => LastOf(target)?.Version != inForce;

    /// <summary>
    /// Whether the repository that now holds the name is the one the first contract of this SDK was imported for, by the
    /// identifier learnt then; true before that first import, when there is nothing to read yet.
    /// </summary>
    public bool Recognises(SdkTarget target, SdkRepositoryIdentity now)
    {
        ArgumentNullException.ThrowIfNull(now);
        return imports.Where(imported => imported.Target == target).Take(1).All(first => first.Sdk.RepositoryId == now.Id);
    }

    private IEnumerable<ContractRevision> Of(SdkTarget target) => imports.Where(imported => imported.Target == target).Select(imported => imported.Revision);
}
