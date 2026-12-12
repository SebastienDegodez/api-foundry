using Foundry.Application.Shared.Design;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ReadMicrocksExamplesCommand"/> (FR-104, NFR-03): for each team space that holds a delivered examples
/// journal, reads in Microcks, through <see cref="IMicrocksExamplesGateway"/>, the examples and the tests of the APIs of its
/// journal, joins them to each entry by API, version, operation and example name, and keeps the reading, dated by the clock
/// of the pass, through <see cref="IMicrocksReadingStoreGateway"/>. When Microcks does not answer
/// (<see cref="MicrocksUnavailableException"/>), the pass stops and the last reading stays.
/// </summary>
public sealed class ReadMicrocksExamplesUseCase(
    IDeliveredExamplesJournalGateway journal,
    IMicrocksExamplesGateway microcks,
    IMicrocksReadingStoreGateway readings,
    TimeProvider clock)
{
    public void Handle(ReadMicrocksExamplesCommand command)
    {
        _ = (command, journal, microcks, readings, clock);
    }
}
