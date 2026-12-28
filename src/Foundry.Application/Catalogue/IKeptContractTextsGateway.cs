using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the text of the contract of each API the last pass of the catalogue kept beside its operations (FR-604).</summary>
public interface IKeptContractTextsGateway
{
    /// <summary>The text kept for this version of the API; none when none was kept for it, or when its operations were kept before the texts were.</summary>
    Task<string?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The last text of the contract of this version of the API, when its operations could not be described; none otherwise.</summary>
    Task<string?> UndescribedOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>What changes as soon as the operations or the text kept for any API do, read without reading any of them.</summary>
    Task<string> RevisionAsync(CancellationToken cancellationToken);
}
