using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published language: what one API's contract departs from in its traffic (E2.10, E2.13): the contract, by its source
/// and artifact, the team's update mode, each divergence that departs with the values it names, and, in the
/// <c>add-new</c> mode, each operation its traffic uses and it does not document, and those left out because their path
/// pattern is only proposed.
/// </summary>
public sealed record PublishedContractDepartures(
    string Source,
    string Artifact,
    string Update,
    ValueList<PublishedContractDepartures.DepartureView> Departures,
    PublishedContractDepartures.Additions Added)
{
    /// <summary>
    /// The operations an <c>add-new</c> update adds, and those it leaves out until a person confirms or corrects their path
    /// pattern (E2.12).
    /// </summary>
    public sealed record Additions(ValueList<AdditionView> Added, ValueList<AdditionView> AwaitingPattern)
    {
        public static Additions None() => new([], []);
    }

    /// <summary>One divergence that departs from the contract: its operation, part, location, field and rule, and the values it names, as JSON.</summary>
    public sealed record DepartureView(string Operation, string Part, string Location, string Field, string Rule, ValueList<string> Values);

    /// <summary>
    /// One operation the traffic uses and the contract does not document: its method, the pattern of its path, its path
    /// parameters and the status most of its calls got.
    /// </summary>
    public sealed record AdditionView(string Method, string Pattern, ValueList<string> Parameters, string Response);
}
