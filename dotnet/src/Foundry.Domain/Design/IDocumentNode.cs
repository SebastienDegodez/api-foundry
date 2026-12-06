namespace Foundry.Domain.Design;

/// <summary>
/// A node of a document Foundry generates, such as an OpenAPI consolidated from traffic (E2.4): an ordered mapping, a
/// sequence, a text, a number or a flag. A gateway writes it as text; the domain never sees a parser type.
/// </summary>
public interface IDocumentNode;
