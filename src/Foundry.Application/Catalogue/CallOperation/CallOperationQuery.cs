using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the answer of the mock of an API to an operation called with these arguments (FR-501, FR-502):
/// <c>foundry call &lt;api&gt; &lt;operation&gt; …</c>, the operation by its <c>operationId</c>. It changes nothing in Foundry.
/// </summary>
public sealed record CallOperationQuery(ApiName Api, OperationId Operation, CallArguments Arguments);
