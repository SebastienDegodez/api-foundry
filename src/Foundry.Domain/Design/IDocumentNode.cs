namespace Foundry.Domain.Design;

/// <summary>
/// A node of a document Foundry generates, such as an OpenAPI consolidated from traffic (E2.4): an ordered mapping, a
/// sequence or a scalar. A gateway writes it as text; the domain never sees a parser type. Java seals it to
/// <c>DocumentMapping</c>, <c>DocumentSequence</c>, <c>DocumentText</c>, <c>DocumentNumber</c> and <c>DocumentFlag</c>.
/// </summary>
public interface IDocumentNode;
