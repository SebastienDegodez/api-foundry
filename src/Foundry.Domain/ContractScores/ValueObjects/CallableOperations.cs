namespace Foundry.Domain.ContractScores;

/// <summary>An operation of a contract: on which terms it is called, and what it answers.</summary>
public sealed record CallableOperation(OperationTerms Terms, OperationAnswers Answers)
{
    internal OperationCall Call() => Terms.Call;

    internal OperationStanding Standing() => Terms.Standing;

    internal DeclaredAnswers Declared() => Answers.Declared;

    /// <summary>Whether it tells what it answers when all goes well; a GET that answers <c>200</c> without any content hides what it reads (RFC 9110).</summary>
    internal bool TellsSuccess() =>
        Declared().TellSuccess() && !(Call().Route.Method == "GET" && Declared().To("200").Any(answer => answer.Body().IsEmpty()));

    /// <summary>Whether calling it twice makes two things: a POST that creates (<c>201</c>) or starts a work (<c>202</c>).</summary>
    internal bool Creates() => Call().Route.Method == "POST" && (Declared().To("201").Any() || Declared().To("202").Any());

    /// <summary>Whether it reads a list: a GET whose success is one, or that gives a part of what it finds.</summary>
    internal bool Lists() => Call().Route.Method == "GET" && (Call().TakesAPage() || Declared().To("200").Any(answer => answer.Body().IsList()));

    /// <summary>
    /// How stable its errors are: 2 when each can be read in the standard format, 1 when they all follow the schema the contract
    /// shares, 0 otherwise and for an operation that tells nothing of its errors.
    /// </summary>
    internal int StabilityOfErrors(string? shared)
    {
        var errors = Declared().ErrorBodies().ToList();
        return errors switch
        {
            [] => 0,
            _ when errors.TrueForAll(error => error.IsStandard()) => StableErrors.Standard,
            _ when errors.TrueForAll(error => error.Follows(shared)) => StableErrors.Shared,
            _ => 0,
        };
    }
}

/// <summary>What the errors of an operation are worth, out of <see cref="Standard"/>: the standard format, or half of it for a shared schema.</summary>
internal static class StableErrors
{
    internal const int Shared = 1;

    internal const int Standard = 2;
}

/// <summary>The operations of a contract, as those who call them read them.</summary>
public sealed record CallableOperations(IReadOnlyList<CallableOperation> All)
{
    /// <summary>Those that tell what they answer when all goes well.</summary>
    internal Share TellSuccess() => Share.Of(All, operation => operation.TellsSuccess());

    /// <summary>Those that use their method as HTTP defines it.</summary>
    internal Share KeepToTheirMethod() => Share.Of(All, operation => operation.Call().KeepsToItsMethod());

    /// <summary>Those whose path names resources alone, no action.</summary>
    internal Share NameResources() => Share.Of(All, operation => operation.Call().Route.NamesResources());

    /// <summary>Those an error is expected of, and that declare each.</summary>
    internal Share TellExpectedErrors() =>
        Share.Of([.. All.Where(operation => operation.Answers.ExpectedErrors.Count > 0)], operation => operation.Answers.TellExpectedErrors());

    /// <summary>How stable their errors are: a caller reads them all the same way.</summary>
    internal Share KeepErrorsStable()
    {
        var shared = SharedErrorSchema();
        return new Share(All.Sum(operation => operation.StabilityOfErrors(shared)), All.Count * StableErrors.Standard);
    }

    /// <summary>Those that create, and may be tried again without creating twice.</summary>
    internal Share AllowRetries() => Share.Of([.. All.Where(operation => operation.Creates())], operation => operation.Call().TakesAnIdempotencyKey());

    /// <summary>Those that change something, and tell that the calls are limited.</summary>
    internal Share TellTheirLimit() => Share.Of([.. All.Where(operation => operation.Call().Route.Changes())], operation => operation.Declared().Answer("429"));

    /// <summary>Those that answer before the work is done (<c>202</c>), and tell where to follow it.</summary>
    internal Share LetFollow() => Share.Of([.. All.SelectMany(operation => operation.Declared().To("202"))], accepted => accepted.Content.Signs.LeadOn());

    /// <summary>Those whose access is told.</summary>
    internal Share TellTheirAccess() => Share.Of(All, operation => operation.Standing().Access.Told);

    /// <summary>Those OAuth protects, and that name the right they need: a token then holds no more.</summary>
    internal Share NameTheirRight() => Share.Of([.. All.Select(operation => operation.Standing().Access.Rights).OfType<IReadOnlyList<string>>()], rights => rights.Count > 0);

    /// <summary>The deprecated ones, and that tell when they stop.</summary>
    internal Share AnnounceTheirEnd() => Share.Of(
        [.. All.Where(operation => operation.Standing().Deprecated)],
        operation => operation.Declared().All.Any(answer => answer.Content.Signs.AnnounceTheEnd()));

    /// <summary>Those that read a list, and give it part by part.</summary>
    internal Share PageTheirLists() => Share.Of([.. All.Where(operation => operation.Lists())], operation => operation.Call().TakesAPage());

    /// <summary>Whether one of them tries a change without making it.</summary>
    internal Share AllowADryRun() => Share.Once(All.Any(operation => operation.Call().TakesADryRun()));

    /// <summary>Whether a caller reads the version of a resource, and gives it back with a change.</summary>
    internal Share ProtectFromOverwriting() => Share.Once(OneAnswers(signs => signs.TellTheVersion()) && All.Any(operation => operation.Call().ProtectsFromOverwriting()));

    /// <summary>Whether one of them tells when to try again.</summary>
    internal Share TellWhenToRetry() => Share.Once(OneAnswers(signs => signs.TellWhenToRetry()));

    /// <summary>Whether one of them links to the next one.</summary>
    internal Share LinkToOthers() => Share.Once(OneAnswers(signs => signs.HasLinks));

    /// <summary>Whether one of them tells how many calls are left.</summary>
    internal Share TellThePace() => Share.Once(OneAnswers(signs => signs.TellThePace()));

    private bool OneAnswers(Func<AnswerSigns, bool> tell) => All.SelectMany(operation => operation.Declared().All).Any(answer => tell(answer.Content.Signs));

    /// <summary>The schema most errors follow, none when no error names a shared one.</summary>
    private string? SharedErrorSchema() =>
        All.SelectMany(operation => operation.Declared().ErrorBodies())
            .SelectMany(error => error.SharedSchemas())
            .CountBy(name => name)
            .OrderByDescending(used => used.Value)
            .Select(used => used.Key)
            .FirstOrDefault();
}
