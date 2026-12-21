using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the index of the « Portail partenaires » of the caller's company for an agent (FR-607, FR-202), in a language.</summary>
public sealed record WritePartnerIndexQuery(Language Language);
