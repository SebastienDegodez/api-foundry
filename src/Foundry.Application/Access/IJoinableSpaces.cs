using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Port: the team spaces a person may ask to join (A2.10), those a source that does not read would tell left out.</summary>
public interface IJoinableSpaces
{
    Task<JoinableSpaces> ReadAsync(CancellationToken cancellationToken);
}
