using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The statuses of the responses an operation declares, as the contract writes them (FR-503): a code (<c>422</c>), a range
/// (<c>4XX</c>), or <c>default</c>, which declares every status the others do not.
/// </summary>
public sealed record DeclaredStatuses(ValueList<string> Written)
{
    private const int FirstError = 400;
    private const string Default = "default";
    private const string Range = "XX";

    /// <summary>What an answer of this status is for the contract.</summary>
    public CallOutcome OutcomeOf(int status)
    {
        if (!Declares(status.ToString(CultureInfo.InvariantCulture)))
        {
            return CallOutcome.Undeclared;
        }
        return status < FirstError ? CallOutcome.Success : CallOutcome.DeclaredError;
    }

    private bool Declares(string status) =>
        Written.Any(written => written == status || written == Default || string.Equals(written, status[..1] + Range, StringComparison.OrdinalIgnoreCase));
}
