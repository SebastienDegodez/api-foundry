namespace Foundry.Domain.Contract;

/// <summary>Refusal: too many types change, each named by too many others, to tell which operations lead to each of them.</summary>
public sealed class SchemaTooWovenException() : Exception(Code)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Code = "SchemaTooWoven";
}
