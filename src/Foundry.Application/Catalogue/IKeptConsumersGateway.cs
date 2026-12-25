using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the services the traffic kept beside the operations of the APIs shows calling them (FR-607), whatever the version.</summary>
public interface IKeptConsumersGateway
{
    /// <summary>
    /// Their names, for these APIs; none when the traffic kept of one of them cannot be read, which is not the same as no consumer.
    /// What is kept of any other API, one gone from the catalogue, is not read.
    /// </summary>
    Task<IReadOnlyList<string>?> ConsumersAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken);
}
