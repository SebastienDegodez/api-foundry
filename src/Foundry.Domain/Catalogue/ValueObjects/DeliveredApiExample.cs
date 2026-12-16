using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// One example of an API a merged pull request delivered (FR-104): which example of which operation, and its trace, how it
/// was made and who endorsed it. Names, codes and dates only (NFR-02).
/// </summary>
public sealed record DeliveredApiExample(ExampleOfOperation Example, ExampleTrace Trace)
{
    /// <summary>Whether a person reviewed it: not when the team's rule accepted it.</summary>
    public bool ByAPerson() => Trace.Endorsement.Reviewer is not null;

    /// <summary>When its pull request merged.</summary>
    public DateTimeOffset DeliveredAt() => Trace.Endorsement.DeliveredAt;

    /// <summary>Whether it is an example of this operation.</summary>
    public bool Of(OperationKey operation) => Example.Operation == operation;

    /// <summary>Whether it is named <paramref name="name"/>.</summary>
    public bool Named(string name) => Example.Name == name;
}
