using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>The repositories of the team spaces as the application reads them, when only the settings of the instance bind some: no administrator decided anything.</summary>
internal sealed class SettingsAlone : IRepositoryLines
{
    public static RepositoryJournal Of(string? gitHub, string? azureDevOps) => new(new SettingsAlone(), ConfiguredTeamBindings.Of(gitHub, azureDevOps));

    public IAssignmentLines Assignments { get; } = new NoAssignment();

    public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);

    public Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken) => throw new InvalidOperationException("nothing is decided here");

    private sealed class NoAssignment : IAssignmentLines
    {
        public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);

        public Task AppendAsync(string id, Func<IReadOnlyList<string>, CancellationToken, Task<string?>> next, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("nothing is decided here");
    }
}
