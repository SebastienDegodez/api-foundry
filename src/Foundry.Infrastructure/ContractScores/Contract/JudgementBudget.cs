using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Infrastructure.Checks;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// What judging the examples of one contract may cost, counted in evaluations of a schema, never in time: the same contract gives the
/// same points on any machine. An example beyond it proves nothing. One pattern that runs out of its time ends the budget: the
/// next ones would each take as long.
/// </summary>
internal sealed class JudgementBudget
{
    /// <summary>The evaluations of one example: hundreds of times those of a long document.</summary>
    internal const long PerExample = 100_000;

    /// <summary>The evaluations of all the examples of a contract.</summary>
    internal const long PerContract = 2_000_000;

    private long left = PerContract;

    internal bool Accepts(ContractSchema schema, JsonNode? example)
    {
        if (left <= 0)
        {
            return false;
        }

        var work = schema.WorkOn(example, PerExample);
        left -= work;
        try
        {
            return work <= PerExample && schema.Accepts(example);
        }
        catch (RegexMatchTimeoutException)
        {
            left = 0;
            return false;
        }
    }
}
