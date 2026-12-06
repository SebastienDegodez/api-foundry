using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the OpenAPI contract reader until its adapter lands (EP-015, PR #388): every contract is refused as
/// unreadable (<c>ContractNotReadable</c>, 422), so that no generation runs on a contract the host cannot read.
/// </summary>
public sealed class PendingContractReader : IContractReaderGateway
{
    public RestContract Read(ContractDocument document) => throw new ContractNotReadableException();
}
