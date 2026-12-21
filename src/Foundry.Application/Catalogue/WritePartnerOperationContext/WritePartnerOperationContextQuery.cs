using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the page of an operation at the « Portail partenaires » written in Markdown for an agent (FR-607, FR-201), in a language.</summary>
public sealed record WritePartnerOperationContextQuery(PartnerOperationViewModel Page, Language Language);
