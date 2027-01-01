namespace Foundry.Infrastructure.Microcks;

/// <summary>The documents of the last reading of Microcks, each known by its identifier, in the files or in the database of the instance.</summary>
internal interface IMicrocksDocuments
{
    Task<string?> ReadAsync(string id, CancellationToken cancellationToken);

    /// <summary>Writes this document in place of the one of the same identifier: a reader sees the former or the next one whole.</summary>
    Task WriteAsync(string id, string document, CancellationToken cancellationToken);

    /// <summary>Removes every document but those of these identifiers.</summary>
    Task KeepOnlyAsync(IReadOnlySet<string> ids, CancellationToken cancellationToken);
}
