using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A property of a success body and the values its schema enumerates: <c>status</c> and <c>CREATED</c>, <c>PAID</c>,
/// <c>CANCELLED</c>.
/// </summary>
public sealed record EnumeratedField(string Name, ValueList<string> Values);
