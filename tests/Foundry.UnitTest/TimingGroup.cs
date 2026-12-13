namespace Foundry.UnitTest;

/// <summary>
/// The tests that hold a time budget run one after the other, after the parallel ones: in CI the code coverage slows the
/// code down, and a busy runner would starve them.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TimingGroup
{
    public const string Name = "Timing";
}
