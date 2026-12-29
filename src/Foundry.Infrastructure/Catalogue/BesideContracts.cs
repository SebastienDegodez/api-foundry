using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The file each API served by Microcks takes its contract from, beside which its team writes for it: the first one in a repository on a forge Foundry reads.</summary>
internal static class BesideContracts
{
    internal static IReadOnlyDictionary<ApiIdentity, PublishedContractFile> Of(IReadOnlyList<PublishedOwnedApi> served, Func<Forge, bool> isRead) => served
        .Select(api => (api.Api, File: api.ContractFiles.FirstOrDefault(file => isRead(file.Repository.Forge))))
        .Where(found => found.File is not null)
        .DistinctBy(found => found.Api)
        .ToDictionary(found => found.Api, found => found.File!);
}
