using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the index of the « public » view for an agent that is not signed in (A5.2, AC-02), written in a language.</summary>
public sealed record WritePublicCatalogueIndexQuery(PublicCatalogueView Catalogue, Language Language);
