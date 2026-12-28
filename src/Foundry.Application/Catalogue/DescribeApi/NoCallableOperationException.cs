using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: no operation of the API can be called from the command line (P5.4), as none has an <c>operationId</c> or each requires what no call sends.</summary>
public sealed class NoCallableOperationException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "NoCallableOperation";

    public ApiName Api { get; } = api;
}
