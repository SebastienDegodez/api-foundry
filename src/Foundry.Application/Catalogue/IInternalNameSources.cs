namespace Foundry.Application.Catalogue;

/// <summary>Port: the names of the company that nobody outside may read (FR-607), beside those the catalogue holds: the services seen calling, and those of the teams.</summary>
public interface IInternalNameSources : IKeptConsumersGateway
{
    /// <summary>The names of the team spaces, those the administrators of the instance ever gave them included, of the services they declare and of the repositories bound to them or named in their settings; none when one of them cannot be read, which is not the same as no name.</summary>
    Task<IReadOnlyList<string>?> TeamNamesAsync(CancellationToken cancellationToken);
}
