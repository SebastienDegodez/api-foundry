using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Where to listen over one protocol, named as Microcks writes it (<c>KAFKA</c>): the destinations of the messages.</summary>
public sealed record EventMockTarget(string Protocol, ValueList<MockDestination> Destinations);
