namespace Foundry.Domain.Design;

/// <summary>The request and response bodies of one observed exchange, as the sender recorded them (E4.7).</summary>
public sealed record ExchangeBodies(string? Request, string? Response)
{
    /// <summary>The values it carries, each once, however many times it carries it.</summary>
    internal IEnumerable<TrafficValue> Values() =>
        new[] { Request, Response }.OfType<string>().SelectMany(BodyScalars.Of).Distinct();
}
