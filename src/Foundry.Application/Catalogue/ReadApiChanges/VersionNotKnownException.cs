using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: Foundry never saw this version of the API in force, so it cannot say what changed since (FR-301). It names the
/// versions it knows, so that an agent asks again without another reading (FR-203): only an API the person sees is refused so.
/// </summary>
public sealed class VersionNotKnownException(ApiName api, string asked, IReadOnlyList<string> known) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "VersionNotKnown";

    public ApiName Api { get; } = api;

    /// <summary>The version asked, without the spaces around it.</summary>
    public string Asked { get; } = asked;

    /// <summary>The versions of the API that were in force, the oldest first, the one in force last.</summary>
    public IReadOnlyList<string> Known { get; } = known;
}
