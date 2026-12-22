using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the instance serves the operations of the API without their fields (FR-501), as it is older than the command line: no argument could be listed.</summary>
public sealed class OperationFieldsNotServedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "OperationFieldsNotServed";

    public ApiName Api { get; } = api;
}
