using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>What the <see cref="IContractEditor"/> made of a contract (E1.15): the revised text and the edits it could not apply.</summary>
public sealed record EditedContract(string Revised, ValueList<IContractEdit> Refused);
