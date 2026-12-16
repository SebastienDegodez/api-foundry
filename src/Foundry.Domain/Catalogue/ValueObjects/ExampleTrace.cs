namespace Foundry.Domain.Catalogue;

/// <summary>How an example was made, and what vouches for it: who endorsed it, and its last test in Microcks.</summary>
public sealed record ExampleTrace(ExampleMaking Making, ExampleProof Proof)
{
    /// <summary>An example made and endorsed so, that no test of Microcks replayed.</summary>
    public ExampleTrace(ExampleMaking making, ExampleEndorsement endorsement)
        : this(making, new ExampleProof(endorsement, null))
    {
    }

    /// <summary>Who endorsed it, and when it was delivered.</summary>
    public ExampleEndorsement Endorsement => Proof.Endorsement;

    /// <summary>Its last test in Microcks; none when no test replayed it.</summary>
    public ExampleReplay? Replay => Proof.Replay;
}
