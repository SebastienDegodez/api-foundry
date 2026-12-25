using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the text of the contract of each API the last pass of the catalogue kept beside its operations (FR-604).</summary>
public interface IKeptContractTextsGateway
{
    /// <summary>The text kept for this version of the API; none when none was kept for it, or when its operations were kept before the texts were.</summary>
    Task<string?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
