namespace Foundry.Domain.ContractScores.Contract;

/// <summary>
/// What an operation answers: the responses it declares, and the statuses of the client errors it is expected to declare, by
/// the definition the audit gives them (<c>400</c> for a constrained body, <c>404</c> for a resource its path names…).
/// </summary>
public sealed record OperationAnswers(DeclaredAnswers Declared, IReadOnlyList<string> ExpectedErrors)
{
    /// <summary>Whether it declares each of the errors expected of it.</summary>
    internal bool TellExpectedErrors() => ExpectedErrors.All(Declared.Answer);
}

/// <summary>The responses an operation declares.</summary>
public sealed record DeclaredAnswers(IReadOnlyList<DeclaredAnswer> All)
{
    /// <summary>Whether it declares a response to this status, as is or as its range (<c>4XX</c>).</summary>
    internal bool Answer(string status) => All.Any(answer => answer.Status.Covers(status));

    /// <summary>Its responses to this very status.</summary>
    internal IEnumerable<DeclaredAnswer> To(string status) => All.Where(answer => answer.Status.Written == status);

    /// <summary>Its responses that ask the caller to wait.</summary>
    internal IEnumerable<DeclaredAnswer> Waits() => To("429").Concat(To("503"));

    /// <summary>Whether it declares a success, and the schema of each JSON content of it.</summary>
    internal bool TellSuccess() => Successes().Any() && Successes().All(answer => answer.Body().TellsItsSchemas());

    /// <summary>The errors that say something: one without content tells its status alone.</summary>
    internal IEnumerable<AnswerBody> ErrorBodies() => All.Where(answer => answer.Status.IsError() && !answer.Body().IsEmpty()).Select(answer => answer.Body());

    private IEnumerable<DeclaredAnswer> Successes() => All.Where(answer => answer.Status.IsSuccess());
}
