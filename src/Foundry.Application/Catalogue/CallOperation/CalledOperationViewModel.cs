using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The answer of the mock, or of the recette (FR-502), to a call (FR-501, FR-503): what it is for the contract, the answer as it is, and, for an error the
/// contract declares, its code and its message; none for any other answer.
/// </summary>
public sealed record CalledOperationViewModel(CallOutcome Outcome, MockAnswerViewModel Answer, CallErrorViewModel? Error)
{
    /// <summary>What is to be told beside the answer of a recette, in this order; none for an answer of the mock.</summary>
    public IReadOnlyList<CallNotice> Notices { get; init; } = [];
}

/// <summary>What is told beside the answer of a recette (FR-502).</summary>
public enum CallNotice
{
    /// <summary>The recette refused the access (401, 403): the secret is to be checked.</summary>
    AccessRefused,

    /// <summary>The media type repeats a part of the secret: <see cref="RecetteSecret.Mark"/> stands for it (NFR-04).</summary>
    MediaTypeWithheld,

    /// <summary>Some values or names of the body repeat a part of the secret: <see cref="RecetteSecret.Mark"/> stands for each (NFR-04).</summary>
    ValuesWithheld,

    /// <summary>The answer repeats a part of the secret and cannot be brought back without it: its body is not (NFR-04).</summary>
    AnswerWithheld,

    /// <summary>The answer holds escaped text that cannot be decoded, where the secret could hide: its body is not brought back (NFR-04).</summary>
    AnswerUnchecked,
}

/// <summary>
/// The code and the message of a declared error, as the body of the answer gives them under <see cref="CodeMember"/> and
/// <see cref="MessageMember"/>; each none when the body gives none: nothing is guessed from another member.
/// </summary>
public sealed record CallErrorViewModel(string? Code, string? Message)
{
    /// <summary>The member of the body that holds the code.</summary>
    public const string CodeMember = "code";

    /// <summary>The member of the body that holds the message.</summary>
    public const string MessageMember = "message";
}
