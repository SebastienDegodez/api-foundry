using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What Foundry reads of the lock Kiota writes beside a client, <c>kiota-lock.json</c> (FR-405, EP-004-S04 Q4): where the
/// code comes from, the contract and the Kiota that wrote it, and what it is, its language and the filters of the generation.
/// Foundry never writes it.
/// </summary>
public sealed record ClientLock(LockedOrigin Origin, LockedCode Code)
{
    /// <summary>The filters of the generation: the operations the client holds.</summary>
    public GenerationFilters Filters => Code.Filters;

    /// <summary>
    /// Refuses with <see cref="ClientNotGeneratedException"/> a client in another language: only the .NET migration exists (FR-410).
    /// </summary>
    public void RequireDotNet(ApiName api)
    {
        if (!Code.Language.IsDotNet())
        {
            throw new ClientNotGeneratedException(api, Code.Language);
        }
    }

    /// <summary>
    /// Refuses the lock of another client than this one, which a generation would replace: in another language
    /// (<see cref="ClientOfAnotherLanguageException"/>), or of another API whose name gives the same folder
    /// (<see cref="ClientOfAnotherApiException"/>).
    /// </summary>
    public void RequireHeldBy(ClientName client)
    {
        ArgumentNullException.ThrowIfNull(client);
        if (!Code.Language.Is(client.Language))
        {
            throw new ClientOfAnotherLanguageException(client.Folder, Code.Language);
        }
        if (ContractFile.IsOfAnother(client, Origin.Contract))
        {
            throw new ClientOfAnotherApiException(client.Folder, Origin.Contract);
        }
    }

    /// <summary>Whether this is the lock of that client: neither in another language, nor of another API whose name gives the same folder.</summary>
    public bool IsHeldBy(ClientName client)
    {
        ArgumentNullException.ThrowIfNull(client);
        return Code.Language.Is(client.Language) && !ContractFile.IsOfAnother(client, Origin.Contract);
    }

    /// <summary>
    /// The version of the API the lock of <paramref name="client"/> fixes; refused with
    /// <see cref="ClientLockNotFromFoundryException"/> when its contract is not one Foundry served.
    /// </summary>
    public ApiVersion VersionOf(ClientName client)
    {
        ArgumentNullException.ThrowIfNull(client);
        return ContractFile.VersionIn(client, Origin.Contract) ?? throw new ClientLockNotFromFoundryException(client.LockFile);
    }

    /// <summary>
    /// The version of Kiota that wrote the lock when it is not the one Foundry pins: the pinned one writes the client and the
    /// lock again, which the person is warned of; none when the lock was written by the pinned one or does not say.
    /// </summary>
    public GeneratorVersion? WrittenByOtherThan(PinnedGenerator pinned)
    {
        ArgumentNullException.ThrowIfNull(pinned);
        return Origin.Generator is { } written && written != pinned.Version ? written : null;
    }

    /// <summary>
    /// Refuses with <see cref="ClientLockOfOtherGeneratorException"/> a client another version of the generator wrote. The one
    /// place that decides it: a migration compares two clients, which only the same generator writes alike but for the contract.
    /// </summary>
    public void RequireWrittenBy(PinnedGenerator pinned)
    {
        if (WrittenByOtherThan(pinned) is { } other)
        {
            throw new ClientLockOfOtherGeneratorException(other, pinned.Version);
        }
    }
}
