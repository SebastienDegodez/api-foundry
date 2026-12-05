namespace Foundry.Domain.Design;

/// <summary>
/// What tells two observed responses apart before their fields (E2.16): the status, and the media type of the body, none
/// (null) for a response without body.
/// </summary>
internal sealed record ResponseShape(string Status, MediaType? MediaType);
