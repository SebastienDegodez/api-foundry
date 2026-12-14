namespace Foundry.Application.Design;

/// <summary>
/// The one read-only sources port of the example proposals (<c>Propose*</c> use cases): the generation reads and the
/// ownership reads of <see cref="IExampleGenerationReads"/> and <see cref="IExampleOwnershipReads"/>. Served by one
/// forwarding adapter of Infrastructure.
/// </summary>
public interface IExampleGenerationSources : IExampleGenerationReads, IExampleOwnershipReads;
