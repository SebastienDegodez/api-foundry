using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read Model of the algorithm catalogue (E1.12), zone 2 of the Context screen: the eight algorithms Foundry brings, then
/// those a company added, each with its version and its state, and the names of the team's <c>disabledAlgorithms</c> that
/// switch nothing off, with why.
/// </summary>
public sealed record AlgorithmListViewModel(ValueList<AlgorithmListViewModel.AlgorithmRow> Algorithms, ValueList<AlgorithmListViewModel.IgnoredSwitch> Ignored)
{
    /// <summary>The state of an algorithm for the team space.</summary>
    public enum AlgorithmState
    {
        /// <summary>A technique the team keeps on.</summary>
        On,

        /// <summary>A technique the team switched off: it runs no more.</summary>
        Off,

        /// <summary>An algorithm no technique selects: it runs whatever the team writes.</summary>
        AlwaysOn,
    }

    /// <summary>Why a name of <c>disabledAlgorithms</c> changes nothing.</summary>
    public enum IgnoredReason
    {
        /// <summary>No algorithm of the catalogue has that identifier.</summary>
        Unknown,

        /// <summary>The algorithm has no technique to switch off.</summary>
        AlwaysOn,
    }

    /// <summary>One algorithm: <c>boundary.values</c>, its version, and its state.</summary>
    public sealed record AlgorithmRow(string Algorithm, int Version, AlgorithmState State);

    /// <summary>A name of <c>disabledAlgorithms</c> that switches nothing off.</summary>
    public sealed record IgnoredSwitch(string Name, IgnoredReason Reason);
}
