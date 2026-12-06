namespace Foundry.UnitTest.AiAdapters;

/// <summary>The tests that start processes and watch the clock run one after the other, so that a slow runner does not starve them.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class AiTimingGroup
{
    public const string Name = "AI timing";
}
