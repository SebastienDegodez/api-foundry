namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the operation writes, and the command line only reads on a recette (FR-502); nothing is sent.</summary>
public sealed class WriteOnRecetteRefusedException(string operation, string method) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "WriteOnRecetteRefused";

    public string Operation { get; } = operation;

    public string Method { get; } = method;
}
