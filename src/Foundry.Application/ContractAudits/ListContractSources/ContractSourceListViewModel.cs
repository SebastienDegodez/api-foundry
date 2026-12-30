using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Read Model of the Sources screen (zone 2, primary and secondary) and of the tab « Traffic coverage » of Quality (zone 4,
/// secondary sources), E2.4: each API the team space owns or shares, by its name, with its primary source, its secondary
/// source when both Microcks and the repository hold it, and how the secondary compares with the primary; the sources that
/// did not answer.
/// </summary>
public sealed record ContractSourceListViewModel(
    ValueList<ContractSourceListViewModel.ContractSourcesView> Apis, ValueList<string> Unreached)
{
    /// <summary>The secondary has the shape of its primary.</summary>
    public const string InSync = "in-sync";

    /// <summary>The secondary differs from its primary on some operations.</summary>
    public const string Differs = "differs";

    /// <summary>No secondary, or a text that could not be compared.</summary>
    public const string NotCompared = "not-compared";

    /// <summary>
    /// One API: its name, the version of its primary copy, its primary and secondary source, the comparison
    /// (<see cref="InSync"/>, <see cref="Differs"/> or <see cref="NotCompared"/>) and the operations its changes name.
    /// </summary>
    public sealed record ContractSourcesView(
        string ApiName, string ApiVersion, SourceView Primary, SourceView? Secondary, string Comparison, int Operations);

    /// <summary>One copy of a contract: its source, its artifact and its key (<c>git:openapi.yaml</c>).</summary>
    public sealed record SourceView(string Source, string Artifact, string Key);
}
