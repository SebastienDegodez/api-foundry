using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>Refusal: ImportedApiNotFound.</summary>
public sealed class ImportedApiNotFoundException(ApiIdentity api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ImportedApiNotFound";

    public ApiIdentity Api { get; } = api;
}
