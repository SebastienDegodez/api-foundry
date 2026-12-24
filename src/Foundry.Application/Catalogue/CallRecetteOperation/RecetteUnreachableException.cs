namespace Foundry.Application.Catalogue;

/// <summary>Failure: the recette of the API gave no answer that can be told (FR-502). It keeps no cause, which could hold what was sent.</summary>
public sealed class RecetteUnreachableException(RecetteFailure failure) : Exception(Reason)
{
    /// <summary>The reason code of the failure; the entry point picks the message.</summary>
    public const string Reason = "RecetteUnreachable";

    public RecetteFailure Failure { get; } = failure;

    /// <summary>Whether the recette may have received the request, and done what it asks.</summary>
    public bool MayHaveArrived => Failure is RecetteFailure.Interrupted or RecetteFailure.TooSlow or RecetteFailure.TooLarge;
}

/// <summary>Why a recette gave no answer.</summary>
public enum RecetteFailure
{
    /// <summary>No connection to a server at the address: nothing was sent.</summary>
    NoAnswer,

    /// <summary>The recette was reached, and the exchange was cut, or gave no HTTP answer, before the end of the answer.</summary>
    Interrupted,

    /// <summary>No whole answer in time, even when the time went by before the connection was made.</summary>
    TooSlow,

    /// <summary>No TLS connection this machine trusts: nothing was sent, the secret neither.</summary>
    Untrusted,

    /// <summary>The answer is longer than the command line reads.</summary>
    TooLarge,

    /// <summary>The person, or their pipeline, stopped the command before the end of the answer: told of a write alone (<see cref="RecetteWriteUnconfirmedException"/>).</summary>
    Stopped,
}
