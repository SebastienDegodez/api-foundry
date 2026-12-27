using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>The operations of the Events APIs when a test describes REST contracts alone: Microcks serves none.</summary>
internal sealed class NoEventOperations : IDesignEventOperations
{
    public static NoEventOperations Instance { get; } = new();

    public ValueTask<IReadOnlyList<string>> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<string>>([]);

    public ValueTask<PublishedImportedContractText?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<PublishedImportedContractText?>(null);
}
