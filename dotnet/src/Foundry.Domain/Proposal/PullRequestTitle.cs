using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The title of a pull request, within GitHub's limits (E1.10): not blank (<see cref="PullRequestTitleMissing"/>),
/// one line of at most 256 characters (<see cref="PullRequestTitleInvalid"/>).
/// </summary>
public sealed record PullRequestTitle(string Value)
{
    public const int Limit = 256;

    public string Value { get; } = Checked(Value);

    private static string Checked(string? value)
    {
        if (PlainText.IsBlank(value))
        {
            throw new PullRequestTitleMissingException();
        }

        return value.Length > Limit || TextLines.Of(value).Count() > 1
            ? throw new PullRequestTitleInvalidException(Limit)
            : value;
    }
}
