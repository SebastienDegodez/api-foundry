namespace Foundry.Domain.Catalogue;

/// <summary>Where in an API a search of the catalogue found a name (FR-106).</summary>
public abstract record HitSpot
{
    /// <summary>The API itself.</summary>
    public static HitSpot TheApi { get; } = new ApiHit();

    /// <summary>The operation found, or that of the field found; none for anything else.</summary>
    public virtual string? Operation => null;

    /// <summary>The field found; none for anything else.</summary>
    public virtual string? Field => null;

    /// <summary>What the agent that serves the API can do, found on its card; none for anything else.</summary>
    public virtual string? Skill => null;

    /// <summary>The name found there; none for the API itself.</summary>
    internal string? Name() => Field ?? Operation ?? Skill;

    /// <summary>The order of its kind among the results (Q2): the APIs, then the skills of their agents, then the operations, then the fields.</summary>
    internal abstract int Rank();

    private sealed record ApiHit : HitSpot
    {
        internal override int Rank() => 0;
    }
}

/// <summary>Something the agent that serves an API can do, by the name its card gives it.</summary>
public sealed record SkillHit(string Called) : HitSpot
{
    public override string? Skill => Called;

    internal override int Rank() => 1;
}

/// <summary>An operation, as its page names it.</summary>
public sealed record OperationHit(string Called) : HitSpot
{
    public override string? Operation => Called;

    internal override int Rank() => 2;
}

/// <summary>A field of the request of an operation.</summary>
public sealed record FieldHit(string Of, string Called) : HitSpot
{
    public override string? Operation => Of;

    public override string? Field => Called;

    internal override int Rank() => 3;
}
