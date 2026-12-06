using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="LoadAlgorithmCatalogQuery"/>: builds the catalogue of the declared algorithms, refused with
/// <see cref="DuplicateAlgorithmException"/> when two share an identifier and a version (PRD §8).
/// </summary>
public sealed class LoadAlgorithmCatalogUseCase(IAlgorithmDeclarationsGateway declarations)
{
    public AlgorithmCatalog Handle(LoadAlgorithmCatalogQuery query) => AlgorithmCatalog.Of(declarations.Declared());
}
