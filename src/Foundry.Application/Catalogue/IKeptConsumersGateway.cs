namespace Foundry.Application.Catalogue;

/// <summary>Port: the services the traffic kept beside the operations of the APIs shows calling them (FR-607), whatever the API and its version.</summary>
public interface IKeptConsumersGateway
{
    /// <summary>Their names; none when the traffic of an API cannot be read, which is not the same as no consumer.</summary>
    Task<IReadOnlyList<string>?> ConsumersAsync(CancellationToken cancellationToken);
}
