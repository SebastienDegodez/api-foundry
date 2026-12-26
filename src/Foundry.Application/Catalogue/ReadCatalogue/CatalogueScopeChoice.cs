namespace Foundry.Application.Catalogue;

/// <summary>
/// The scope of the catalogue the person chose (FR-101): every API, « Mes API », the APIs of the teams they belong to (their
/// team spaces, read from their rights by the use case, never given by the caller), or those without owner.
/// </summary>
public enum CatalogueScopeChoice
{
    All,
    Mine,
    Common,
}
