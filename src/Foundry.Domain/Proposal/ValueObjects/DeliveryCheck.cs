namespace Foundry.Domain.Proposal;

/// <summary>The checks of E1.10, in catalogue order, each with its code.</summary>
public enum DeliveryCheck
{
    OpenapiValid,
    ApiExamplesValid,
    OperationKeysConform,
    BodiesConform,
    ArazzoValid,
    NoSecret,
    AiFileFlagged,
}

/// <summary>The written form of a <see cref="DeliveryCheck"/>.</summary>
public static class DeliveryCheckExtensions
{
    /// <summary>The code of the check, as the report shows it.</summary>
    public static string Code(this DeliveryCheck check) => check switch
    {
        DeliveryCheck.OpenapiValid => "openapi-valid",
        DeliveryCheck.ApiExamplesValid => "api-examples-v1alpha1",
        DeliveryCheck.OperationKeysConform => "operation-keys",
        DeliveryCheck.BodiesConform => "bodies-conform",
        DeliveryCheck.ArazzoValid => "arazzo-1.1",
        DeliveryCheck.NoSecret => "no-secret",
        DeliveryCheck.AiFileFlagged => "ai-file-flagged",
        _ => throw new ArgumentOutOfRangeException(nameof(check)),
    };
}
