using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.Shared.Contract;

/// <summary>
/// What a contract text names (FR-301): its API, by its <c>info.title</c> (empty when it gives none), and each operation,
/// by its verb and path and its <c>operationId</c>.
/// </summary>
public sealed record ContractNames(string Title, IReadOnlyList<IdentifiedOperation> Operations);
