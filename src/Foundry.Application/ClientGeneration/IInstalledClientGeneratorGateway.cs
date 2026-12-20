using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>Port: the client generator installed on the person's machine, Kiota found in the PATH (EP-004-S02 Q4).</summary>
public interface IInstalledClientGeneratorGateway
{
    /// <summary>The version of the generator installed; none when none is found.</summary>
    Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken);
}
