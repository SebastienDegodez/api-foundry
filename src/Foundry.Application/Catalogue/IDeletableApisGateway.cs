namespace Foundry.Application.Catalogue;

/// <summary>Port: what a deletion reads beside its journal (A2.9): the APIs, those deleted included, and the partner companies each is open to. Read-only: the use cases and the domain decide.</summary>
public interface IDeletableApisGateway
{
    /// <summary>The APIs and their partners at this very moment; no API before the first pass.</summary>
    Task<DeletableApis> ReadAsync(CancellationToken cancellationToken);
}
