namespace Foundry.Domain.ContractScores.Contract;

/// <summary>A response an operation declares: its status, and what it holds.</summary>
public sealed record DeclaredAnswer(AnswerStatus Status, AnswerContent Content)
{
    internal AnswerBody Body() => Content.Body;
}

/// <summary>What a response holds: its body, and what it says beside it.</summary>
public sealed record AnswerContent(AnswerBody Body, AnswerSigns Signs);

/// <summary>What a response says beside its body: the names of its headers, and whether it has OpenAPI links.</summary>
public sealed record AnswerSigns(IReadOnlyList<string> Headers, bool HasLinks)
{
    /// <summary>Whether it tells where to go next.</summary>
    internal bool LeadOn() => HasLinks || HaveOneOf("Location");

    /// <summary>Whether it tells when the operation stops: since when it is deprecated (RFC 9745), or until when it answers (RFC 8594).</summary>
    internal bool AnnounceTheEnd() => HaveOneOf("Deprecation", "Sunset");

    /// <summary>Whether it tells when to try again (RFC 6585).</summary>
    internal bool TellWhenToRetry() => HaveOneOf("Retry-After");

    /// <summary>Whether it tells which version of the resource it holds, to protect the next change (RFC 9110).</summary>
    internal bool TellTheVersion() => HaveOneOf("ETag");

    /// <summary>Whether it tells how many calls are left: <c>RateLimit</c>, or the names the earlier drafts gave it (<c>RateLimit-Remaining</c>).</summary>
    internal bool TellThePace() => Headers.Any(header => header.StartsWith("RateLimit", StringComparison.OrdinalIgnoreCase));

    private bool HaveOneOf(params IEnumerable<string> names) => Headers.Intersect(names, StringComparer.OrdinalIgnoreCase).Any();
}

/// <summary>The status of a response as the contract writes it: <c>201</c>, <c>4XX</c> or <c>default</c>.</summary>
public sealed record AnswerStatus(string Written)
{
    internal bool IsSuccess() => Written.StartsWith('2');

    /// <summary>Whether it is an error: <c>default</c> is what an operation answers when nothing goes as planned.</summary>
    internal bool IsError() => Written.StartsWith('4') || Written.StartsWith('5') || Written == "default";

    internal bool Covers(string status) => Written == status || string.Equals(Written, status[0] + "XX", StringComparison.OrdinalIgnoreCase);
}

/// <summary>The body of a response: one description for each media type it may take, none when it has no content.</summary>
public sealed record AnswerBody(IReadOnlyList<DescribedBody> Descriptions)
{
    internal bool IsEmpty() => Descriptions.Count == 0;

    /// <summary>Whether each of its JSON contents gives its schema; a file needs none.</summary>
    internal bool TellsItsSchemas() => Descriptions.All(body => body.Schema is not null || !body.Type.IsJson());

    /// <summary>Whether it has contents, none of them in JSON.</summary>
    internal bool IsAFile() => !IsEmpty() && !Descriptions.Any(body => body.Type.IsJson());

    /// <summary>Whether it is a list.</summary>
    internal bool IsList() => Descriptions.Any(body => body.Schema?.IsList() is true);

    /// <summary>The rows it lists, the heaviest of its media types; none when it lists none.</summary>
    internal ListedRows? Rows() => Descriptions.Select(body => body.Schema?.Rows).MaxBy(rows => rows?.Tokens);

    /// <summary>Whether it can be read in the standard format of the errors.</summary>
    internal bool IsStandard() => Descriptions.Any(body => body.Type.IsProblem());

    /// <summary>The shared schemas it names, each once however many media types it takes.</summary>
    internal IEnumerable<string> SharedSchemas() => Descriptions.Select(body => body.Schema?.Name).OfType<string>().Distinct();

    /// <summary>Whether it has this shared schema, whatever its media type.</summary>
    internal bool Follows(string? schema) => schema is not null && Descriptions.All(body => body.Schema?.Name == schema);
}

/// <summary>A media type of a body, and its schema, none when it declares none or one that says nothing.</summary>
public sealed record DescribedBody(MediaType Type, BodySchema? Schema);

/// <summary>The schema of a body: its name among the schemas the contract shares, none for one written in place, and the rows it lists, none when it lists none.</summary>
public sealed record BodySchema(string? Name, ListedRows? Rows)
{
    /// <summary>Whether the body is itself a list, without an object around it.</summary>
    internal bool IsList() => Rows is { Holder.IsAnObject: false };
}
