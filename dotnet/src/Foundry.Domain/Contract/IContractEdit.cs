namespace Foundry.Domain.Contract;

/// <summary>
/// What one correction changes in a contract (E1.15): after an audit, it names the place the audit saw, a line; to the
/// traffic, the operation and the field the traffic shows (E2.10, E2.13); never a text offset. The
/// <c>IContractEditor</c> gateway finds it in the original text and changes nothing else. One of
/// <see cref="ReferenceReplacement"/>, <see cref="ResponseAddition"/>, <see cref="EnumExtension"/>,
/// <see cref="RequiredRelease"/>, <see cref="StatusDeclaration"/>, <see cref="OperationAddition"/>,
/// <see cref="LinkAddition"/>.
/// </summary>
public interface IContractEdit;
