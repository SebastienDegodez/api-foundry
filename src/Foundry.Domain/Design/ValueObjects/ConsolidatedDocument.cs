namespace Foundry.Domain.Design;

/// <summary>An OpenAPI 3.1 document consolidated from traffic, and its report.</summary>
public sealed record ConsolidatedDocument(DocumentMapping Document, ConsolidationReport Report);
