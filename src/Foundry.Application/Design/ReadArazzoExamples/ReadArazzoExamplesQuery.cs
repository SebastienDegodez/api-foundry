using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: a preview of what each step of an existing Arazzo document is given, as <see cref="GenerateArazzoExamplesCommand"/>
/// gives it (E3.8): a preview: changes nothing, reads only the caller's inputs.
/// </summary>
public sealed record ReadArazzoExamplesQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, ArazzoDocument Arazzo);
