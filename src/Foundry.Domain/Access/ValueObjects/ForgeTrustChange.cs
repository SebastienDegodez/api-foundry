namespace Foundry.Domain.Access;

/// <summary>What a decision does: it declares this organisation, or withdraws it.</summary>
public sealed record ForgeTrustChange(ForgeTrustStep Step, ForgeOrganisation Organisation);
