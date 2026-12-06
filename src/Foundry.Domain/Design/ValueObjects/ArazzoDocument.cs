namespace Foundry.Domain.Design;

/// <summary>
/// An existing Arazzo document as Foundry receives it (E3.8): its name (<c>place-and-pay-an-order.arazzo.yaml</c>) and
/// its text. Untrusted and only read: Foundry never writes it back nor fetches what it references.
/// </summary>
public sealed record ArazzoDocument(string Name, string Content);
