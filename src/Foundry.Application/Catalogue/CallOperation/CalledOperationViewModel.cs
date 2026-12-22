using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The answer of the mock to a call (FR-501, FR-503): what it is for the contract, the answer as it is, and, for an error the
/// contract declares, its code and its message; none for any other answer.
/// </summary>
public sealed record CalledOperationViewModel(CallOutcome Outcome, MockAnswerViewModel Answer, CallErrorViewModel? Error);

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
