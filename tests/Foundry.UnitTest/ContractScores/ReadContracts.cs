using Foundry.Domain.ContractScores.Contract;

namespace Foundry.UnitTest.ContractScores;

/// <summary>What was read of a contract, by its sort.</summary>
internal static class ReadContracts
{
    /// <summary>What an OpenAPI contract declares.</summary>
    internal static DeclaredContract Calls(this ContractToScore read) => Assert.IsType<DeclaredContract>(read.Declared);
}
