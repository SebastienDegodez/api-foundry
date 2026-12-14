using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.DomainEvents;
using Foundry.SharedKernel.Events;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// A correction is committed and journaled, then published (E4.2): the team memory learns it through its handler; a memory
/// journal that cannot be written never refuses the correction, and the publisher logs the failure.
/// </summary>
public sealed class CorrectItemTests
{
    private static readonly ProposalId Pastry = new("api-pastry-2.0-editor");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ReviewItemKey Price = new(new OperationKey("PATCH /pastries/{name}"), new ItemName("Price at minimum"));

    [Fact]
    public async Task AMemoryThatCannotLearnLeavesTheCorrectionSavedAndIsLogged()
    {
        InMemoryProposalRepository proposals = new();
        InMemoryDecisionJournal journal = new();
        RecordingLogger log = new();
        await new SubmitProposalUseCase(proposals).HandleAsync(new SubmitProposalCommand(Pastry.Value, Payments, "API Pastry", "2.0", Pastry.Value,
            [new SubmittedFile("examples/" + Pastry.Value + ".examples.yaml", "")],
            [new ReviewItemDraft(Price.Operation, Price.ItemName.Value, "boundary-values", null, [new ValueDraft("request.body.price", "0.01", "technique")], [])]), TestContext.Current.CancellationToken);
        var services = new ServiceCollection();
        services.AddSingleton<ILogger<InProcessDomainEventPublisher>>(log);
        services.AddFoundryDomainEvents();
        services.AddScoped<IDomainEventHandler<ProposalItemCorrected>>(_ => new RememberProposalCorrectionHandler(new BrokenJournal()));
        await using var container = services.BuildServiceProvider();
        await using var scope = container.CreateAsyncScope();
        CorrectItemUseCase correctItem = new(proposals, proposals, journal,
            new CorrectionSourcesDouble(new FixedDecisionClock(), new ExampleEditing(new Conformance((delivery, key, edit) => ConformanceFindings.None()),
                new Corrector((files, key, correction) => files))),
            scope.ServiceProvider.GetRequiredService<IDomainEventPublisher>());

        await correctItem.HandleAsync(new CorrectItemCommand(Pastry, Payments, Price, new Reviewer("Claire"), new Correction("request.body.price", "0.10")),
            TestContext.Current.CancellationToken);

        Assert.Contains(new ValueProvenance("request.body.price", "0.10", "reviewer"),
            (await new RetrieveProposalUseCase(proposals).HandleAsync(new RetrieveProposalQuery(Pastry, Payments), TestContext.Current.CancellationToken)).Items[0].Values);
        Assert.Single(journal.Decisions(Payments));
        var entry = Assert.Single(log.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.IsType<IOException>(entry.Exception);
        Assert.Contains("ProposalItemCorrected", entry.Message, StringComparison.Ordinal);
    }

    private sealed class BrokenJournal : IMemoryJournalGateway
    {

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, MemoryEntry entry, string author, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, entry, author);
            return ValueTask.CompletedTask;
        }

        public ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Memory(teamSpaceId));
        public void Record(TeamSpaceId teamSpaceId, MemoryEntry entry, string author) => throw new IOException("disk full");

        public TeamMemory Memory(TeamSpaceId teamSpaceId) => new([]);
    }

    private sealed class RecordingLogger : ILogger<InProcessDomainEventPublisher>
    {
        public List<(LogLevel Level, Exception? Exception, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, exception, formatter(state, exception)));
    }
}
