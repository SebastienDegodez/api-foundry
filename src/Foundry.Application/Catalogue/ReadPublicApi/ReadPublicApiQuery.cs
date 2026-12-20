using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: one API of the « public » view, as anyone reads it without signing in (A5.2, AC-02, AC-04).</summary>
public sealed record ReadPublicApiQuery(ApiName Api);
