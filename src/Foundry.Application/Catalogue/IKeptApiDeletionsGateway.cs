using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the deletions of the APIs, as the administrators decided them (A2.9), read again on every call.</summary>
public interface IKeptApiDeletionsGateway
{
    /// <summary>Every decision; fails with <see cref="DeletedApisUnreadableException"/> when one cannot be read, since skipping it could show a deleted API.</summary>
    Task<ApiDeletions> ReadAsync(CancellationToken cancellationToken);
}
