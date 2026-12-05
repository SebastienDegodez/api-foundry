namespace Foundry.Domain.Design;

/// <summary>
/// The first success response an operation declares (<c>2xx</c>), none when it declares no success, and what that
/// response holds.
/// </summary>
public sealed record OperationAnswer(SuccessStatus? Success, AnswerTerms Terms);
