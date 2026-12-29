using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>A folder the contract of an API was last imported from, in the documents of what its team writes there.</summary>
internal sealed record StoredFolder(string Repository, string Path)
{
    internal static StoredFolder Of(KnownFolder folder) => new(folder.Repository.Value, folder.Path);

    internal KnownFolder Folder() => new(RepositoryName.Written(Repository), Path);
}
