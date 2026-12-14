using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: what each step of an existing Arazzo document is given, as <see cref="GenerateArazzoExamplesCommand"/> gives it,
/// and whether that command submits new examples (E3.8). The document is only read; nothing is submitted.
/// </summary>
public sealed record ReadArazzoExamplesQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, ArazzoDocument Arazzo);
