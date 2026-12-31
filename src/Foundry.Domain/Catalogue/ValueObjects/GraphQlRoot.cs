namespace Foundry.Domain.Catalogue;

/// <summary>One of the types a call starts from: its verb as Microcks writes it (<c>QUERY</c>, <c>MUTATION</c>, <c>SUBSCRIPTION</c>), and its name, whatever the schema calls it.</summary>
public sealed record GraphQlRoot(string Verb, string Type)
{
    public const string Subscription = "SUBSCRIPTION";

    /// <summary>Whether Microcks serves its operations: it simulates no subscription.</summary>
    public bool IsServed() => Verb != Subscription;
}
