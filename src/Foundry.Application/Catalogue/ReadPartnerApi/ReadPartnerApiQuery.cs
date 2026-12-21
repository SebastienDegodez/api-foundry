using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the page of an API at the « Portail partenaires » (FR-601, NFR-07), by its name as the address names it.</summary>
public sealed record ReadPartnerApiQuery(string Api);
