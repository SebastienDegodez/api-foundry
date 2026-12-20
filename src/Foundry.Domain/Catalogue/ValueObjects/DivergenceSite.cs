namespace Foundry.Domain.Catalogue;

/// <summary>
/// Where a divergence sits in a call (EP-001-S21): the part, <c>request</c> or the status that answered it (<c>200</c>), and
/// its field written with <c>.</c> between names (<c>customer.email</c>), empty for a status.
/// </summary>
public sealed record DivergenceSite(string Part, string Field);
