using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: the owner team accepts the guide proposed for a breaking change of an API, with its explanation as corrected,
/// which publishes it dated by the review (FR-304); the teams of the person read by the use case.
/// </summary>
public sealed record AcceptMigrationGuideCommand(ApiName Api, MigrationGuideId Guide, GuideExplanation Explanation);
