using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Handles <see cref="RetrieveDisabledAlgorithmsQuery"/> from the team space's own folder, read again on every call
/// (§11 Isolation): the list under its key <c>disabledAlgorithms</c>. A configuration that names none, or that cannot be
/// read, switches nothing off: a team that wrote nothing keeps every algorithm (E1.12).
/// </summary>
public sealed class RetrieveDisabledAlgorithmsUseCase(ITeamFolderGateway teamFolder)
{
    public DisabledAlgorithms Retrieve(RetrieveDisabledAlgorithmsQuery query) => teamFolder.DisabledAlgorithms(query.TeamSpaceId);
}
