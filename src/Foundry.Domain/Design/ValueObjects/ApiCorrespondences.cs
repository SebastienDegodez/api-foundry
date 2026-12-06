using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>An API and the names that bind flows to it (E2.4).</summary>
public sealed record ApiCorrespondences(ApiIdentity Api, Correspondences Correspondences);
