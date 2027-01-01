namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: a contract written in YAML or in JSON without what its team wrote for itself, its comments (FR-204, NFR-02), each marked where it
/// was; every other character stays as written. Refused with <see cref="CatalogueContractUnavailableException"/> when it cannot tell them.
/// </summary>
public interface IUncommentedContracts
{
    string WithoutComments(string content);
}
