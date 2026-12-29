using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The card of the agent of an API as the last pass of the catalogue left it: the last valid one, published, and the file refused since, if
/// any. A card that breaks never takes the published one away; a file withdrawn takes both.
/// </summary>
public sealed record KeptAgentCard(PublishedAgentCard? Published, RefusedAgentCard? Refused)
{
    public static readonly KeptAgentCard None = new(null, null);

    /// <summary>What is known of this file without reading it: its size alone may refuse it; none when it must be read.</summary>
    public KeptAgentCard? Known(RepositoryFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return (file == Published?.File, file == Refused?.File, file.Content.IsTooLong()) switch
        {
            (true, _, _) => new KeptAgentCard(Published, null),
            (_, true, _) => this,
            (_, _, true) => TooLong(file),
            _ => null,
        };
    }

    /// <summary>What is still the card of the API under this name: a file read before the folder was shared may be that of another one.</summary>
    public KeptAgentCard Under(AgentCardName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return new(name.LeavesAside(Published?.File) ? null : Published, name.LeavesAside(Refused?.File) ? null : Refused);
    }

    /// <summary>What follows from this file, just read: published without fault, else refused beside the card published before.</summary>
    public KeptAgentCard Following(RepositoryFile file, RepositoryText text, AgentCard card)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(card);
        return text.IsTooLong() ? TooLong(file) : Checked(file, text, card.Faults());
    }

    private KeptAgentCard Checked(RepositoryFile file, RepositoryText text, ValueList<CardFault> faults) =>
        faults.Count == 0 ? new KeptAgentCard(new PublishedAgentCard(file, text), null) : this with { Refused = new RefusedAgentCard(file, faults) };

    private KeptAgentCard TooLong(RepositoryFile file) =>
        this with { Refused = new RefusedAgentCard(file, [new CardFault(string.Empty, CardExpectation.ShorterFile)]) };
}

/// <summary>The card published for an API: its file, and its text as the team wrote it, with the date of its last change.</summary>
public sealed record PublishedAgentCard(RepositoryFile File, RepositoryText Text);

/// <summary>A card that is not published: its file, and what its team must correct.</summary>
public sealed record RefusedAgentCard(RepositoryFile File, ValueList<CardFault> Faults);
