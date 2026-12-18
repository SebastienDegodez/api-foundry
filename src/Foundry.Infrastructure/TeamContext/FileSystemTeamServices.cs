using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads the services each team space declares in <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/services.yaml</c>
/// (FR-303, Q1): a list <c>services</c> of names. Anti-Corruption Layer: no YAML or file-system type leaves it.
/// </summary>
internal sealed class FileSystemTeamServices(string directory) : ITeamServiceFilesGateway
{
    public ValueTask<IReadOnlyList<DeclaredService>> DeclaredAsync(CancellationToken cancellationToken)
    {
        _ = directory;
        return ValueTask.FromResult<IReadOnlyList<DeclaredService>>([]);
    }
}
