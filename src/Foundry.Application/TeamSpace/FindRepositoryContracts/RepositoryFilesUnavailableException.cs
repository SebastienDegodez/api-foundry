using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Stands in, in the team space, for Test design's RepositoryUnavailableException. Refusal: the forge does not answer. The
/// adapter that reads the files through Test design translates its refusal into this one, so that the team space catches
/// only its own. Its message is the reason code.
/// </summary>
public sealed class RepositoryFilesUnavailableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "RepositoryUnavailable";

    public RepositoryFilesUnavailableException(Forge forge, Exception cause)
        : base(Reason, cause) => Forge = forge;

    /// <summary>The forge that does not answer.</summary>
    public Forge Forge { get; }
}
