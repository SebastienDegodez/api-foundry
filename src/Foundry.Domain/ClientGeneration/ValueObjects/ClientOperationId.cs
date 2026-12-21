namespace Foundry.Domain.ClientGeneration;

/// <summary>The <c>operationId</c> that names an operation a client is generated for, as <c>--ops</c> takes it: <c>refunds.create</c> (EP-004-S04 Q3).</summary>
public sealed record ClientOperationId(string Value);
