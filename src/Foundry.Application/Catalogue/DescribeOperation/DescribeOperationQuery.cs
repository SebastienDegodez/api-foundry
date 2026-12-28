using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: what an operation takes and gives (P5.3): <c>foundry call &lt;api&gt; &lt;operation&gt; --schema</c>, the operation by its <c>operationId</c>.</summary>
public sealed record DescribeOperationQuery(ApiName Api, OperationId Operation);
