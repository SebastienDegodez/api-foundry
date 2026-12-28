using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the client generator Foundry pins in the configuration of its tools (Kiota and its version, FR-401, FR-410), and the
/// packages its client needs in each language, as <c>kiota info -l &lt;language&gt; --json</c> lists them at that version,
/// run by Foundry without any contract so that no contract can slip its own install command in (EP-004-S02).
/// </summary>
public interface IPinnedClientGenerator
{
    /// <summary>The generator pinned.</summary>
    PinnedGenerator Generator();

    /// <summary>The packages a project adds to build the client of that language, in the order Kiota lists them.</summary>
    IReadOnlyList<ClientPackage> PackagesOf(ClientLanguage language);

    /// <summary>How far the generator says it has brought that language, at the version pinned.</summary>
    ClientMaturity MaturityOf(ClientLanguage language);
}
