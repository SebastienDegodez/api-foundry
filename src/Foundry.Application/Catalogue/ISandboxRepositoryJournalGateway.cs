using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the sandbox repository an administrator declared last (FR-604).</summary>
public interface IKeptSandboxRepositoryGateway
{
    /// <summary>The repository in force; none before the first declaration. Fails with <see cref="InvalidDataException"/> when the journal holds a declaration it cannot read: Foundry never writes to a former repository.</summary>
    Task<SandboxRepository?> CurrentAsync(CancellationToken cancellationToken);
}

/// <summary>Port: the journal of the declarations of the sandbox repository, appended, never rewritten: the last one is in force.</summary>
public interface ISandboxRepositoryJournalGateway : IKeptSandboxRepositoryGateway
{
    Task RecordAsync(SandboxDeclarationId id, SandboxRepository repository, CancellationToken cancellationToken);
}
