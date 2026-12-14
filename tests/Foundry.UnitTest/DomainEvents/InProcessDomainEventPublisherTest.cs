using Foundry.Infrastructure.DomainEvents;
using Foundry.SharedKernel.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Foundry.UnitTest.DomainEvents;

/// <summary>
/// The in-process publisher (AGENTS.md section 6): the handlers of the event's type run in their registration order; a
/// failing handler is logged and the next one still runs; the publisher never throws for it, so the command that published
/// the event is not undone.
/// </summary>
public sealed class InProcessDomainEventPublisherTest
{
    [Fact]
    public async Task It_runs_the_handlers_of_the_event_type_in_their_registration_order()
    {
        var calls = new List<string>();
        await using var container = Container(calls, new RecordingLogger(), services =>
        {
            services.AddScoped<IDomainEventHandler<ItemCorrected>>(_ => new Recording("First", calls));
            services.AddScoped<IDomainEventHandler<ItemCorrected>>(_ => new Recording("Second", calls));
            services.AddScoped<IDomainEventHandler<ItemCorrected>>(_ => new Recording("Third", calls));
        });
        await using var scope = container.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IDomainEventPublisher>()
            .PublishAsync(new ItemCorrected("Key"), CancellationToken.None);

        Assert.Equal(["First", "Second", "Third"], calls);
    }

    [Fact]
    public async Task A_failing_handler_is_logged_and_the_next_handler_still_runs()
    {
        var calls = new List<string>();
        var log = new RecordingLogger();
        await using var container = Container(calls, log, services =>
        {
            services.AddScoped<IDomainEventHandler<ItemCorrected>>(_ => new Recording("First", calls));
            services.AddScoped<IDomainEventHandler<ItemCorrected>>(_ => new Failing());
            services.AddScoped<IDomainEventHandler<ItemCorrected>>(_ => new Recording("Third", calls));
        });
        await using var scope = container.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IDomainEventPublisher>()
            .PublishAsync(new ItemCorrected("Key"), CancellationToken.None);

        Assert.Equal(["First", "Third"], calls);
        var entry = Assert.Single(log.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.IsType<InvalidOperationException>(entry.Exception);
        Assert.Contains("ItemCorrected", entry.Message, StringComparison.Ordinal);
        Assert.Contains("Failing", entry.Message, StringComparison.Ordinal);
    }

    private static ServiceProvider Container(List<string> calls, RecordingLogger log, Action<IServiceCollection> handlers)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILogger<InProcessDomainEventPublisher>>(log);
        services.AddSingleton(calls);
        services.AddFoundryDomainEvents();
        handlers(services);
        return services.BuildServiceProvider();
    }

    private sealed record ItemCorrected(string Key) : IDomainEvent;

    /// <summary>Records its name in the calls, in the order the publisher runs it.</summary>
    private sealed class Recording(string name, List<string> calls) : IDomainEventHandler<ItemCorrected>
    {
        public Task HandleAsync(ItemCorrected domainEvent, CancellationToken cancellationToken)
        {
            calls.Add(name);
            return Task.CompletedTask;
        }
    }

    /// <summary>Refuses the event, as a handler whose dependency is down does.</summary>
    private sealed class Failing : IDomainEventHandler<ItemCorrected>
    {
        public Task HandleAsync(ItemCorrected domainEvent, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("the team memory is unreachable");
    }

    /// <summary>Keeps every entry the publisher logs, with its level, exception and formatted message.</summary>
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
