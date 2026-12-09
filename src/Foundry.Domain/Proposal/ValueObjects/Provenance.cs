using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What produced a review item: its producer, the technique, as text (<c>nominal</c>), and the versioned algorithm
/// it ran when it has one (E1.12), and its trace, its values with their origins and the notes on them (E1.8), and
/// the scenario it comes from, if any (E1.3).
/// </summary>
public sealed record Provenance(Producer Producer, ItemTrace Trace)
{
    public Provenance(string technique, AlgorithmReference? algorithm, ItemValues traced, TraceSource source)
        : this(new Producer(technique, algorithm), new ItemTrace(traced, source))
    {
    }

    public Provenance(string technique, AlgorithmReference? algorithm, ItemValues traced,
        ScenarioProvenance? scenario)
        : this(technique, algorithm, traced, TraceSource.Of(scenario))
    {
    }

    public Provenance(string technique, AlgorithmReference? algorithm, ItemValues traced)
        : this(technique, algorithm, traced, TraceSource.Of(null))
    {
    }

    public Provenance(string technique)
        : this(technique, null)
    {
    }

    public Provenance(string technique, AlgorithmReference? algorithm)
        : this(technique, algorithm, ItemValues.None())
    {
    }

    internal Provenance Corrected(Correction correction)
    {
        return new Provenance(Producer, Trace.Corrected(correction));
    }

    public string Technique()
    {
        return Producer.Technique;
    }

    public AlgorithmReference? Algorithm()
    {
        return Producer.Algorithm;
    }

    public ItemValues Traced()
    {
        return Trace.Traced;
    }

    public ScenarioProvenance? Scenario()
    {
        return Trace.Scenario();
    }

    public RepresentedCalls? RepresentedCalls()
    {
        return Trace.Calls();
    }

    internal ExampleProduction Production()
    {
        return new ExampleProduction(Technique(), ValueOrigins.Of(Traced()));
    }

    public ConfidenceScore Confidence()
    {
        return ConfidenceScore.Of(Traced());
    }

    public ValueList<ValueProvenance> Values()
    {
        return Trace.Values();
    }

    public ValueList<ItemNote> Notes()
    {
        return Trace.Notes();
    }
}
