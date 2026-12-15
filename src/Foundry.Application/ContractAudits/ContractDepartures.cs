using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// What one API's contract departs from in its traffic, as Contract governance reads it (E2.10, E2.13): the contract, by
/// its source and artifact, each divergence that departs with the values it names, and, in the <c>add-new</c> mode, each
/// operation its traffic uses and it does not document, and those left out because their path pattern is only proposed.
/// </summary>
public sealed record ContractDepartures(
    string Source,
    string Artifact,
    ValueList<ContractDepartures.Departure> Departures,
    ValueList<ContractDepartures.Addition> Added,
    ValueList<ContractDepartures.Addition> AwaitingPattern)
{
    /// <summary>One divergence that departs from the contract: its operation, part, location, field and rule, and the values it names.</summary>
    public sealed record Departure(string Operation, string Part, string Location, string Field, string Rule, ValueList<string> Values);

    /// <summary>One operation the traffic uses and the contract does not document: its method, the pattern of its path, its path parameters and the status most of its calls got.</summary>
    public sealed record Addition(string Method, string Pattern, ValueList<string> Parameters, string Response);
}
