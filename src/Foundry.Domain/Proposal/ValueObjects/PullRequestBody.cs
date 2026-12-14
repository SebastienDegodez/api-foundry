namespace Foundry.Domain.Proposal;

/// <summary>
/// The body of a pull request, empty when none is given, at most 65,536 characters as GitHub accepts (<see
/// cref="PullRequestBodyTooLongException"/>).
/// </summary>
public sealed record PullRequestBody(string Value)
{
    public const int Limit = 65_536;

    public string Value { get; } = Checked(Value);

    private static string Checked(string? value)
    {
        string body = value ?? "";
        return body.Length > Limit ? throw new PullRequestBodyTooLongException(Limit) : body;
    }
}
