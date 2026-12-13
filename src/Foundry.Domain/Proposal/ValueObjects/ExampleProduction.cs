namespace Foundry.Domain.Proposal;

/// <summary>
/// How an example was made: its design, its technique, as text (<c>boundary-values</c>), and the status of the response it
/// answers when known, and the kinds of origin of its values.
/// </summary>
public sealed record ExampleProduction(ExampleDesign Design, ValueOrigins Origins)
{
    /// <summary>An example of this technique whose status is not known.</summary>
    public ExampleProduction(string technique, ValueOrigins origins)
        : this(new ExampleDesign(technique, null), origins)
    {
    }

    /// <summary>The technique that produced it, as text.</summary>
    public string Technique => Design.Technique;

    /// <summary>The status of the response it answers (<c>422</c>); none when not known.</summary>
    public string? Status => Design.Status;

    /// <summary>The same production answering this status.</summary>
    internal ExampleProduction Answering(string? status)
    {
        return this with { Design = Design with { Status = status } };
    }
}
