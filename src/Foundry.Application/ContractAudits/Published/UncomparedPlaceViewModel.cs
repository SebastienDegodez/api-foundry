namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// A place of an Events contract that was not compared: the side of its channel (<c>SEND orders/created</c>), its part and its location as
/// those of a change (<see cref="CompatibilityChangeViewModel"/>), and why: <c>format</c>, with the language of the content
/// (<c>Avro</c>); <c>elsewhere</c>, with the reference the contract does not hold; <c>unsaid</c>, a channel whose direction is not said; <c>undeclared</c>, a type a GraphQL schema
/// names and does not declare.
/// </summary>
public sealed record UncomparedPlaceViewModel(string Operation, string Part, IReadOnlyList<string> Location, string Kind, string Value);
