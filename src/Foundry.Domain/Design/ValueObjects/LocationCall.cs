namespace Foundry.Domain.Design;

/// <summary>
/// An observed <c>2xx</c> call whose response carries a <c>Location</c> header (E3.4): what it called and what it
/// answered.
/// </summary>
public sealed record LocationCall(CallTarget Call, LocatedAnswer Answer);
