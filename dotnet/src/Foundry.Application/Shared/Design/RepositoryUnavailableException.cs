using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>Refusal: the forge does not answer.</summary>
public sealed class RepositoryUnavailableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "RepositoryUnavailable";

    public RepositoryUnavailableException(Forge forge)
        : base(Reason)
    {
        Forge = forge;
    }

    public RepositoryUnavailableException(Forge forge, Exception cause)
        : base(Reason, cause)
    {
        Forge = forge;
    }

    public Forge Forge { get; }
}
