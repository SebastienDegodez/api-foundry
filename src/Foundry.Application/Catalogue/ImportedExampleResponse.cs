namespace Foundry.Application.Catalogue;

/// <summary>
/// The response of an example Microcks imported (EP-001-S22, FR-104): its status as Microcks writes it (<c>201</c>) and its
/// body as text (empty when none), the values of the example delivered, never a value of the traffic (NFR-02).
/// </summary>
public sealed record ImportedExampleResponse(string Status, string Body);
