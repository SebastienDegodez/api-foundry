namespace Foundry.Application.Catalogue;

/// <summary>Failure: the recette of the API gave no answer that can be told (FR-502). It keeps no cause, which could hold what was sent.</summary>
public sealed class RecetteUnreachableException(RecetteFailure failure) : Exception(Reason)
{
    /// <summary>The reason code of the failure; the entry point picks the message.</summary>
    public const string Reason = "RecetteUnreachable";

    public RecetteFailure Failure { get; } = failure;
}

/// <summary>Why a recette gave no answer.</summary>
public enum RecetteFailure
{
    /// <summary>No server answers at the address, or the exchange was cut.</summary>
    NoAnswer,

    /// <summary>The recette did not answer in time.</summary>
    TooSlow,

    /// <summary>No TLS connection this machine trusts: the secret was not sent.</summary>
    Untrusted,

    /// <summary>The answer is longer than the command line reads.</summary>
    TooLarge,
}
