namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: Kiota, wherever it runs, its official binary beside the server or its library inside the command line. The same
/// version with the same settings writes the same code.
/// </summary>
public interface IClientGeneratorGateway : IInstalledClientGeneratorGateway
{
    /// <summary>Has Kiota write a client from the root of the repository at <paramref name="repository"/>, bounded in time.</summary>
    Task<ClientGeneratorRun> RunAsync(ClientGeneratorSettings settings, string repository, CancellationToken cancellationToken);
}
