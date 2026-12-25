using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.IntegrationTest.Containers;

/// <summary>The assignments of an instance whose administrators assigned no API (A4.1).</summary>
internal static class NothingAssigned
{
    internal static TeamSpaceAssignments Read { get; } = new(new AssignmentJournal(new FileAssignmentLines(Path.Combine(Path.GetTempPath(), "foundry-no-decision"))));
}
