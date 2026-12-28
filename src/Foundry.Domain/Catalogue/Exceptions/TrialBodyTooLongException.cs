namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the body changed for a trial is longer than <see cref="TrialChanges.LongestKibibytes"/> kibibytes (P1.5); nothing is sent.</summary>
public sealed class TrialBodyTooLongException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrialBodyTooLong";
}
