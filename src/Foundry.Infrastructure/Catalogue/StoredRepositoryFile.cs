using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>A file a team wrote beside its contract, in a kept document: its name, its identity in git and its size, when the forge told one.</summary>
internal sealed record StoredRepositoryFile(string Name, string Blob, long? Size)
{
    internal static StoredRepositoryFile Of(RepositoryFile file) => new(file.Name, file.Content.Id.Value, file.Content.Size);

    internal RepositoryFile File() => new(Name, new RepositoryContent(new BlobId(Blob), Size));
}
