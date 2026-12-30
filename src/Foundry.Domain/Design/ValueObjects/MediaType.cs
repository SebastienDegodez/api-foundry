namespace Foundry.Domain.Design;

/// <summary>A media type, such as <c>application/json</c>.</summary>
public sealed record MediaType(string Value)
{
    /// <summary>The media type of an event stream, a streamed answer.</summary>
    internal static readonly MediaType EventStream = new("text/event-stream");

    /// <summary>The media type of an RFC 9457 Problem Details body.</summary>
    internal static readonly MediaType ProblemJson = new("application/problem+json");

    /// <summary>The media type of an answer of GraphQL.</summary>
    public static readonly MediaType GraphQl = new("application/graphql-response+json");
}
