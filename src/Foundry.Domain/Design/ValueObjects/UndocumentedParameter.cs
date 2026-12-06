namespace Foundry.Domain.Design;

/// <summary>
/// A query parameter the calls of an operation carried and the operation does not declare: the calls that carried it,
/// of the calls of the operation (E2.18).
/// </summary>
public sealed record UndocumentedParameter(ParameterKey Key, Presence Presence);
