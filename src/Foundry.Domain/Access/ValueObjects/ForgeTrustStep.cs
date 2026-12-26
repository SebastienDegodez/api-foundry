namespace Foundry.Domain.Access;

/// <summary>What an administrator did of an organisation (EP-007).</summary>
public enum ForgeTrustStep
{
    /// <summary>They declared it: Foundry trusts the issuer of its pipelines.</summary>
    Declaration = 1,

    /// <summary>They withdrew it: Foundry trusts it no more.</summary>
    Withdrawal = 2,
}
