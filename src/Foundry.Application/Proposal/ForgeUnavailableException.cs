using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: the forge a pull request is opened on does not answer, answers an error, or none is configured. Carries that
/// forge.
/// </summary>
public sealed class ForgeUnavailableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ForgeUnavailable";

    public ForgeUnavailableException(Forge forge)
        : base(Reason) => Forge = forge;

    public ForgeUnavailableException(Forge forge, Exception cause)
        : base(Reason, cause) => Forge = forge;

    public Forge Forge { get; }
}
