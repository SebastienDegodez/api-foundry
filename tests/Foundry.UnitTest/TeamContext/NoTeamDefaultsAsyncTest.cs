using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The defaults of an instance that keeps no memory, reads no AI choice and no skill file answer the asynchronous members
/// as the synchronous ones do: nothing is remembered, nothing is chosen, nothing is read.
/// </summary>
public sealed class NoTeamDefaultsAsyncTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public async Task An_instance_without_memory_remembers_nothing_asynchronously()
    {
        var journal = IMemoryJournalGateway.None();
        var entry = MemoryEntry.Confirmed(LearnedValue.Named("customer.id", "CUS-1")!, "p1");

        await journal.RecordAsync(Payments, entry, "claire", TestContext.Current.CancellationToken);

        Assert.Empty((await journal.MemoryAsync(Payments, TestContext.Current.CancellationToken)).Entries);
    }

    [Fact]
    public async Task An_instance_without_AI_or_skill_choices_answers_none_asynchronously()
    {
        Assert.Null(await ITeamAiChoicesGateway.None().AiProviderOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await ITeamSkillFilesGateway.None().SkillsOfAsync(Payments, TestContext.Current.CancellationToken));
    }
}
