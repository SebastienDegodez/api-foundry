using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Port: the team spaces the administrators created and named (A2.2), only read.</summary>
public interface IKeptSpacesGateway
{
    /// <summary>The spaces the decisions give, in the order they were recorded; none of those born elsewhere.</summary>
    Task<SpaceRegister> ReadAsync(CancellationToken cancellationToken);
}
