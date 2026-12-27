using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>Port: the client generator at hand: the Kiota the command line carries, or the one found in the PATH (EP-004-S02 Q4).</summary>
public interface IInstalledClientGeneratorGateway
{
    /// <summary>The version of this generator; none when none is found.</summary>
    Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken);
}
