namespace Foundry.Domain.ContractScores;

/// <summary>An operation of a contract: how it is called, and what it answers.</summary>
public sealed record CallableOperation(OperationCall Call, OperationAnswers Answers)
{
    internal DeclaredAnswers Declared() => Answers.Declared;

    /// <summary>Whether it tells what it answers when all goes well; a GET that answers <c>200</c> without any content hides what it reads (RFC 9110).</summary>
    internal bool TellsSuccess() =>
        Declared().TellSuccess() && !(Call.Route.Method == "GET" && Declared().To("200").Any(answer => answer.Body().IsEmpty()));

    /// <summary>Whether calling it twice makes two things: a POST that creates (<c>201</c>) or starts a work (<c>202</c>).</summary>
    internal bool Creates() => Call.Route.Method == "POST" && (Declared().To("201").Any() || Declared().To("202").Any());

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
    internal Share KeepToTheirMethod() => Share.Of(All, operation => operation.Call.KeepsToItsMethod());

    /// <summary>Those whose path names resources alone, no action.</summary>
    internal Share NameResources() => Share.Of(All, operation => operation.Call.Route.NamesResources());

    /// <summary>The errors they are expected to declare, all operations together, and those they do.</summary>
    internal Share TellExpectedErrors() => All.Aggregate(Share.None, (total, operation) => total.With(operation.Answers.TellExpectedErrors()));

    /// <summary>How stable their errors are: a caller reads them all the same way.</summary>
    internal Share KeepErrorsStable()
    {
        var shared = SharedErrorSchema();
        return new Share(All.Sum(operation => operation.StabilityOfErrors(shared)), All.Count * StableErrors.Standard);
    }

    /// <summary>Those that create, and may be tried again without creating twice.</summary>
    internal Share AllowRetries() => Share.Of([.. All.Where(operation => operation.Creates())], operation => operation.Call.TakesAnIdempotencyKey());

    /// <summary>Those that change something, and tell that the calls are limited.</summary>
    internal Share TellTheirLimit() => Share.Of([.. All.Where(operation => operation.Call.Route.Changes())], operation => operation.Declared().Answer("429"));

    /// <summary>Those that answer before the work is done (<c>202</c>), and tell where to follow it.</summary>
    internal Share LetFollow() => Share.Of([.. All.SelectMany(operation => operation.Declared().To("202"))], accepted => accepted.Content.LeadsOn);

    /// <summary>The schema most errors follow, none when no error names a shared one.</summary>
    private string? SharedErrorSchema() =>
        All.SelectMany(operation => operation.Declared().ErrorBodies())
            .SelectMany(error => error.Descriptions)
            .Select(body => body.Schema?.Name)
            .OfType<string>()
            .CountBy(name => name)
            .OrderByDescending(used => used.Value)
            .Select(used => used.Key)
            .FirstOrDefault();
}
