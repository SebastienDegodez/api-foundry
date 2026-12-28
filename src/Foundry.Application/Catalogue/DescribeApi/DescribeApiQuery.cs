using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: what each operation of an API takes and gives, by group, for the sheets of an agent (P5.4): <c>foundry agent-doc &lt;api&gt;</c>.</summary>
public sealed record DescribeApiQuery(ApiName Api);
