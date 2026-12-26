using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the mock of a company is written from (FR-604, FR-602): its name, the version and the text of the contract of the API,
/// the operations the owner team shows, each with what it hides of it, and whether a name tells a team, a repository, a service or
/// another company, as the pages of the portal withhold them, and the names no type of its client may cite. An operation not listed does not exist for the mock.
/// </summary>
public sealed record PartnerMockSource(
    PartnerMockName Name, ApiVersion Version, string Contract, IReadOnlyList<PartnerMockOperation> Operations, Func<string, bool> IsInternal, WithheldTypeNames Types);

/// <summary>
/// An operation the owner team shows: its verb and path, the masks about it, whether a text names what the partner may not
/// read, and the requests and responses of its verified examples the partner reads.
/// </summary>
public sealed record PartnerMockOperation(OperationKey Key, PartnerMasks Masks, Func<string, bool> Tells, IReadOnlyList<ImportedExampleRequest> Examples);

/// <summary>Port: writes the files of a mock from the contract of an API.</summary>
public interface IPartnerMockContracts
{
    /// <summary>
    /// The contract of these operations without what their masks hide, and their examples; none when the contract cannot be
    /// read, or would be too large: a mock is never written with a part of the contract that was not looked at.
    /// </summary>
    PartnerMockFiles? Written(PartnerMockSource source);
}
