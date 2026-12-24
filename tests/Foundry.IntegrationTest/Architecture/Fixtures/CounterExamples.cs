#pragma warning disable CA1812, CA1822, CA1050, CA5394, CA5351, CA1051, CA1823, CA2201, IDE0051, IDE0052, IDE0060, CS0169, CS0649, CS0414, CA1852, CA1707, CA1716, CA1720 // fixtures: broken on purpose, never run
using System.Resources;
using System.Security.Cryptography;
using System.Text;

namespace Foundry.IntegrationTest.Architecture.Fixtures.Domain
{
    /// <summary>Counter-example: a domain type that reaches an application type.</summary>
    internal sealed class DomainReachingApplication
    {
        public object Use() => new Application.AnApplicationType();
    }

    /// <summary>Counter-example: a domain type that reaches a framework type.</summary>
    internal sealed class DomainReachingFramework
    {
        private readonly Microsoft.AspNetCore.Http.HttpContext? held;

        public object? Use() => held;
    }

    /// <summary>Counter-example: a domain type that reads a file.</summary>
    internal sealed class DomainDoingIo
    {
        public bool Use() => File.Exists("a");
    }

    /// <summary>Counter-example: a domain type that calls the network.</summary>
    internal sealed class DomainCallingTheNetwork
    {
        private readonly HttpClient? client;

        public object? Use() => client;
    }

    /// <summary>Counter-example: a core type that draws with the platform generator.</summary>
    internal sealed class DrawingWithRandom
    {
        public int Draw() => new Random().Next();
    }

    /// <summary>Counter-example: a core type that draws with the cryptographic generator.</summary>
    internal sealed class DrawingWithTheCryptographicGenerator
    {
        public int Draw() => RandomNumberGenerator.GetInt32(10);
    }

    /// <summary>Counter-example: a core type that picks a message in a resource file.</summary>
    internal sealed class PickingAMessage
    {
        private readonly ResourceManager? messages;

        public string? Refusal() => messages?.GetString("ApprovalRefused");
    }

    /// <summary>Counter-example: a core type that formats a user-facing text.</summary>
    internal sealed class FormattingAText
    {
        public string Refusal(int pendingCount) => string.Format("{0} approvals are pending", pendingCount);
    }

    /// <summary>Counter-example: a core type that holds a pre-parsed message format.</summary>
    internal sealed class HoldingACompositeFormat
    {
        private readonly CompositeFormat? format;

        public object? Use() => format;
    }

    /// <summary>Counter-example: a domain class that anyone can extend.</summary>
    internal class UnsealedDomainClass;

    /// <summary>Counter-example: a domain type whose field is abbreviated.</summary>
    internal sealed class AbbreviatedField
    {
        private readonly string prLanguage = "";

        public string Use() => prLanguage;
    }

    /// <summary>Counter-example: a domain type whose method is abbreviated.</summary>
    internal sealed class AbbreviatedMethod
    {
        public int CalcTotal() => 0;
    }

    /// <summary>Counter-example: a domain type whose own name is abbreviated.</summary>
    internal sealed class OrderMgr;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application
{
    internal sealed class AnApplicationType;

    /// <summary>Counter-example: an application type that reaches an adapter.</summary>
    internal sealed class ApplicationReachingInfrastructure
    {
        public object Use() => new Infrastructure.AnInfrastructureType();
    }

    /// <summary>Counter-example: an application type that opens the PostgreSQL database of the state itself (#618).</summary>
    internal sealed class ApplicationOpeningAPostgreSqlConnection
    {
        public object Use() => new Npgsql.NpgsqlConnection();
    }

    /// <summary>Counter-example: an application type that reaches an entry point.</summary>
    internal sealed class ApplicationReachingEntryPoint
    {
        public object Use() => new EntryPoint.AnEntryPointType();
    }

    /// <summary>Counter-example: an application type that reaches ASP.NET Core.</summary>
    internal sealed class ApplicationReachingAspNetCore
    {
        private readonly Microsoft.AspNetCore.Http.HttpContext? held;

        public object? Use() => held;
    }

    /// <summary>Counter-example: an application type that reaches the DI container's abstractions.</summary>
    internal sealed class ApplicationReachingExtensions
    {
        private readonly Microsoft.Extensions.Logging.ILogger? held;

        public object? Use() => held;
    }

    /// <summary>Counter-example: an application type that calls an HTTP client.</summary>
    internal sealed class ApplicationCallingHttp
    {
        private readonly HttpClient? client;

        public object? Use() => client;
    }

    /// <summary>Counter-example: an application type that reads a stream.</summary>
    internal sealed class ApplicationReadingAStream
    {
        public object Use() => new MemoryStream();
    }

    /// <summary>A use case that checks no right itself: only its guarding <c>Propose*</c> use case may run it.</summary>
    internal sealed class GuardedUseCase;

    internal sealed class ProposeGuardedUseCase
    {
        public object Use() => new GuardedUseCase();
    }

    /// <summary>The pipeline generation use case, the one other entry the rule allows.</summary>
    internal sealed class GeneratePipelineExamplesUseCase
    {
        public object Use() => new GuardedUseCase();
    }

    /// <summary>The use case the next counter-example takes.</summary>
    internal sealed class ChainedUseCase;

    /// <summary>Counter-example: a use case that takes another use case.</summary>
    internal sealed class ChainingUseCase(ChainedUseCase other)
    {
        public object Use() => other;
    }

    /// <summary>A use case renamed into a service, still taking a use case.</summary>
    internal sealed class ChainedService(ChainedUseCase other)
    {
        public object Use() => other;
    }

    /// <summary>Counter-example: a use case that takes a use case through a service of its layer.</summary>
    internal sealed class HidingUseCase(ChainedService service)
    {
        public object Use() => service;
    }

    /// <summary>Counter-example: a use case that news another use case in a method body, where no constructor shows it.</summary>
    internal sealed class NewingInAMethodUseCase
    {
        public object Use() => new ChainedUseCase();
    }

    /// <summary>A command that carries the identifier of the order it changes.</summary>
    internal sealed record AdjustCommand(Guid OrderId);

    /// <summary>A command that carries no identifier.</summary>
    internal sealed record NamelessCommand(string Label);

    /// <summary>A command handler that returns nothing and carries an identifier: allowed.</summary>
    internal sealed class AdjustingUseCase
    {
        public void Handle(AdjustCommand command) { }
    }

    /// <summary>Counter-example: a command handler that returns a value.</summary>
    internal sealed class ReturningUseCase
    {
        public object Handle(AdjustCommand command) => command;
    }

    /// <summary>Counter-example: a command handler whose command carries no identifier.</summary>
    internal sealed class NamelessUseCase
    {
        public void Handle(NamelessCommand command) { }
    }

    /// <summary>An async command handler that returns nothing and carries an identifier: allowed.</summary>
    internal sealed class AdjustingAsyncUseCase
    {
        public Task HandleAsync(AdjustCommand command, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    /// <summary>Counter-example: an async command handler that returns a value.</summary>
    internal sealed class ReturningAsyncUseCase
    {
        public Task<object> HandleAsync(AdjustCommand command, CancellationToken cancellationToken) => Task.FromResult<object>(command);
    }

    /// <summary>Counter-example: an async command handler whose command carries no identifier.</summary>
    internal sealed class NamelessAsyncUseCase
    {
        public ValueTask HandleAsync(NamelessCommand command, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    /// <summary>A query that asks for the total of an order.</summary>
    internal sealed record TotalQuery(Guid OrderId);

    /// <summary>A read-only port: its members only read.</summary>
    internal interface IOrderReads
    {
        Task<object> TotalOfAsync(Guid orderId, CancellationToken cancellationToken);

        object Writer();
    }

    /// <summary>A port whose members read and write: a journal.</summary>
    internal interface IOrderJournal
    {
        Task<object> TotalOfAsync(Guid orderId, CancellationToken cancellationToken);

        Task RecordAsync(Guid orderId, CancellationToken cancellationToken);
    }

    /// <summary>A port that writes through an inherited member.</summary>
    internal interface IInheritingJournal : IOrderJournal;

    /// <summary>A query handler that holds a read-only port: allowed.</summary>
    internal sealed class ReadingQueryUseCase(IOrderReads reads)
    {
        public Task<object> HandleAsync(TotalQuery query, CancellationToken cancellationToken) => reads.TotalOfAsync(query.OrderId, cancellationToken);
    }

    /// <summary>Counter-example: a query handler that holds a port with a write member.</summary>
    internal sealed class WritingQueryUseCase(IOrderJournal journal)
    {
        public Task<object> HandleAsync(TotalQuery query, CancellationToken cancellationToken) => journal.TotalOfAsync(query.OrderId, cancellationToken);
    }

    /// <summary>Counter-example: a query handler that holds a port which inherits a write member.</summary>
    internal sealed class InheritingWritingQueryUseCase(IInheritingJournal journal)
    {
        public Task<object> HandleAsync(TotalQuery query, CancellationToken cancellationToken) => journal.TotalOfAsync(query.OrderId, cancellationToken);
    }

    /// <summary>A command handler that holds a port with a write member: allowed, a command writes.</summary>
    internal sealed class WritingCommandUseCase(IOrderJournal journal)
    {
        public Task HandleAsync(AdjustCommand command, CancellationToken cancellationToken) => journal.RecordAsync(command.OrderId, cancellationToken);
    }

    /// <summary>Counter-example: a use case that takes six parameters.</summary>
    internal sealed class CrowdedUseCase(object a, object b, object c, object d, object e, object f)
    {
        public object Use() => new[] { a, b, c, d, e, f };
    }

    /// <summary>Counter-example: a service that is not a use case and takes seven interface parameters.</summary>
    internal sealed class CrowdedService(Infrastructure.ICrowdingPart a, Infrastructure.ICrowdingPart b, Infrastructure.ICrowdingPart c, Infrastructure.ICrowdingPart d, Infrastructure.ICrowdingPart e, Infrastructure.ICrowdingPart f, Infrastructure.ICrowdingPart g)
    {
        public object Use() => new[] { a, b, c, d, e, f, g };
    }

    /// <summary>Spared: a positional record, whose public constructor takes seven parameters (data, not a service).</summary>
    internal sealed record CrowdedRecord(object A, object B, object C, object D, object E, object F, object G);

    /// <summary>Spared: a data class, whose seven-parameter constructor takes no dependency.</summary>
    internal sealed class CrowdedData(string a, string b, string c, string d, string e, string f, string g)
    {
        public string Joined() => a + b + c + d + e + f + g;
    }

    /// <summary>Spared: a class whose seven-parameter constructor is private, so nothing outside builds it with them.</summary>
    internal sealed class PrivatelyCrowdedService
    {
        private PrivatelyCrowdedService(Infrastructure.ICrowdingPart a, Infrastructure.ICrowdingPart b, Infrastructure.ICrowdingPart c, Infrastructure.ICrowdingPart d, Infrastructure.ICrowdingPart e, Infrastructure.ICrowdingPart f, Infrastructure.ICrowdingPart g)
        {
            Parts = [a, b, c, d, e, f, g];
        }

        public Infrastructure.ICrowdingPart[] Parts { get; }

        public static PrivatelyCrowdedService Of(Infrastructure.ICrowdingPart part) => new(part, part, part, part, part, part, part);
    }

    /// <summary>Counter-example: another class, named as the pipeline's old composition class, that runs the guarded use case.</summary>
    internal sealed class GenerationPipeline
    {
        public object Use() => new GuardedUseCase();
    }

    /// <summary>Counter-example: a sibling whose name starts with the guarded use case's name, and that runs it.</summary>
    internal sealed class GuardedUseCaseHelper
    {
        public object Use() => new GuardedUseCase();
    }

    /// <summary>Counter-example: a type that runs the guarded use case around its guard.</summary>
    internal sealed class UnguardedCaller
    {
        public object Use() => new GuardedUseCase();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Infrastructure
{
    /// <summary>A dependency of the crowded fixtures of Application, held from outside the Application root.</summary>
    internal interface ICrowdingPart;

    internal sealed class AnInfrastructureType;

    /// <summary>Counter-example: an adapter that reaches an entry point.</summary>
    internal sealed class InfrastructureReachingEntryPoint
    {
        public object Use() => new EntryPoint.AnEntryPointType();
    }

    /// <summary>Counter-example: an adapter that calls a use case through its constructor.</summary>
    internal sealed class AdapterCallingUseCase(Application.ChainedUseCase useCase)
    {
        public object Use() => useCase;
    }

    /// <summary>A module builds a use case for its adapters: allowed, it runs none.</summary>
    internal static class CompositionRootModule
    {
        public static Microsoft.Extensions.DependencyInjection.IServiceCollection AddCompositionRootModule(this Microsoft.Extensions.DependencyInjection.IServiceCollection services)
        {
            _ = new Application.ChainedUseCase();
            return services;
        }
    }

    /// <summary>Counter-example: a static class of <c>IServiceCollection</c> extension methods not named <c>*Module</c> is no module.</summary>
    internal static class CompositionRootServices
    {
        public static Microsoft.Extensions.DependencyInjection.IServiceCollection AddCompositionRootServices(this Microsoft.Extensions.DependencyInjection.IServiceCollection services)
        {
            _ = new Application.ChainedUseCase();
            return services;
        }
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Cli
{
    internal sealed class ACommandLineType;

    /// <summary>Counter-example: the command line reaches another entry point.</summary>
    internal sealed class CommandLineReachingAnotherEntryPoint
    {
        public object Use() => new EntryPoint.AnEntryPointType();
    }

    /// <summary>Counter-example: the command line opens the SQLite database of the state itself.</summary>
    internal sealed class CommandLineOpeningADatabase
    {
        public object Use() => new Microsoft.Data.Sqlite.SqliteConnection("Data Source=foundry.db");
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application
{
    /// <summary>Counter-example: a port an adapter implements by reading a file, named without <c>Gateway</c>.</summary>
    public interface IFileReading
    {
        string Read();
    }

    /// <summary>A port an adapter implements by reading a file, named with <c>Gateway</c>.</summary>
    public interface IFileReadingGateway
    {
        string Read();
    }

    /// <summary>A port an adapter implements in process.</summary>
    public interface IInProcessPort
    {
        string Read();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Infrastructure
{
    /// <summary>Counter-example: reads a file for a port that does not end with <c>Gateway</c>.</summary>
    internal sealed class FileReadingAdapter : Application.IFileReading
    {
        public string Read() => File.ReadAllText("a");
    }

    /// <summary>Reads a file for a port that ends with <c>Gateway</c>.</summary>
    internal sealed class FileReadingGatewayAdapter : Application.IFileReadingGateway
    {
        public string Read() => File.ReadAllText("a");
    }

    /// <summary>Touches no outside system.</summary>
    internal sealed class InProcessAdapter : Application.IInProcessPort
    {
        public string Read() => "a";
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.EntryPoint
{
    internal sealed class AnEntryPointType;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Domain.Ordering.ValueObjects
{
    internal sealed class Amount;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Domain.SharedKernel
{
    /// <summary>A shared kernel type of the domain: published types may hold it.</summary>
    internal sealed class Money;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Domain.Ordering.Entities
{
    internal sealed class Order;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Domain.Ordering
{
    /// <summary>An outbound port of the domain: a repository of orders.</summary>
    internal interface IOrderRepository
    {
        object? Find();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Domain.Ordering.Services
{
    /// <summary>Counter-example: a domain service that reads through a repository port.</summary>
    internal sealed class PricingService(IOrderRepository orders)
    {
        public object? Use() => orders.Find();
    }

    /// <summary>A domain service that decides with its value objects only: allowed.</summary>
    internal sealed class DiscountService
    {
        public object Use() => new ValueObjects.Amount();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application.Ordering
{
    /// <summary>A port of the ordering feature: the gateway of the orders.</summary>
    internal interface IOrderGateway
    {
        object? Find();
    }

    /// <summary>Counter-example: a service of the application that holds a port and is neither a use case nor a handler.</summary>
    internal sealed class PriceCalculator(IOrderGateway orders)
    {
        public object? Price() => orders.Find();
    }

    /// <summary>
    /// An internal static that takes a port as an argument is allowed, even when its async method and its lambda make the
    /// compiler generate a state machine and a closure that hold the port in fields.
    /// </summary>
    internal static class PriceFromPort
    {
        public static async Task<int> PriceAsync(IOrderGateway orders, IReadOnlyList<int> lines)
        {
            await Task.Yield();
            return lines.Count(line => orders.Find() is null && line > 0);
        }
    }

    /// <summary>A use case may hold its ports: allowed.</summary>
    internal sealed class PlaceOrderUseCase(IOrderGateway orders)
    {
        public object? Use() => orders.Find();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application.Ordering.Published
{
    /// <summary>A published record that carries primitives: allowed.</summary>
    internal sealed class OrderView
    {
        public string Use() => "EUR";
    }

    /// <summary>Counter-example: a published type that exposes a domain entity.</summary>
    internal sealed class EntityHolder
    {
        public Domain.Ordering.Entities.Order? Use() => null;
    }

    /// <summary>Counter-example: a published type that exposes a domain value object (published records carry primitives).</summary>
    internal sealed class ValueObjectHolder
    {
        public Domain.Ordering.ValueObjects.Amount? Use() => null;
    }

    /// <summary>Counter-example: a use case in a published namespace.</summary>
    internal sealed class ListOrdersUseCase;

    /// <summary>Counter-example: a published type that reads another feature (its shipping type, not its published one).</summary>
    internal sealed class ShippingHolder
    {
        public Application.Shipping.Shipment? Use() => null;
    }

    /// <summary>A published event: it implements the domain event of the shared kernel, allowed.</summary>
    internal sealed class OrderPlaced : global::Foundry.SharedKernel.Events.IDomainEvent
    {
        public global::Foundry.SharedKernel.Events.IDomainEvent? Event() => this;
    }

    /// <summary>A published type that holds a shared kernel type and a sibling published type: allowed.</summary>
    internal sealed class PricedOrderView
    {
        public Domain.SharedKernel.Money? Total { get; set; }

        public OrderView? Order { get; set; }
    }

    /// <summary>Counter-example: a published type that holds the event publisher of the kernel, not the event interface.</summary>
    internal sealed class PublisherHolder
    {
        public global::Foundry.SharedKernel.Events.IDomainEventPublisher? Publisher() => null;
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application.Shipping
{
    internal sealed class Shipment;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application.Shipping.Published
{
    /// <summary>A published record of Shipping: an adapter of another context may use it.</summary>
    internal sealed class ShipmentView;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Infrastructure.Ordering
{
    /// <summary>Counter-example: an adapter of the Ordering folder that uses a type of Shipping outside its published namespace.</summary>
    internal sealed class AdapterReadingShippingDirectly
    {
        public object Use() => new Application.Shipping.Shipment();
    }

    /// <summary>Spared: an adapter that reads Shipping through its published namespace.</summary>
    internal sealed class AdapterReadingShippingPublished
    {
        public object Use() => new Application.Shipping.Published.ShipmentView();
    }

    /// <summary>Spared: a composition root (a static class of <c>IServiceCollection</c> extension methods) registers the types of several contexts.</summary>
    internal static class OrderingServices
    {
        public static Microsoft.Extensions.DependencyInjection.IServiceCollection AddOrdering(this Microsoft.Extensions.DependencyInjection.IServiceCollection services)
        {
            _ = new Application.Shipping.Shipment();
            return services;
        }
    }

    /// <summary>Counter-example: a class named <c>*Composition</c> is no composition root without the <c>IServiceCollection</c> extension methods of a static class.</summary>
    internal sealed class OrderingComposition
    {
        public object Build() => new Application.Shipping.Shipment();
    }

    /// <summary>Spared: an adapter that uses a type of its own context.</summary>
    internal sealed class AdapterReadingItsOwnContext
    {
        public object? Use(Application.Ordering.IOrderGateway orders) => orders.Find();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Infrastructure.Technical
{
    /// <summary>Spared: a type of a technical folder that implements no port of a context.</summary>
    internal sealed class AdapterOfNoContext
    {
        public object Use() => new Application.Shipping.Shipment();
    }

    /// <summary>Counter-example: a type of a technical folder takes the context of the port it implements (Ordering) and reads Shipping outside its published namespace.</summary>
    internal sealed class AdapterOfOrdersReadingShippingDirectly : Application.Ordering.IOrderGateway
    {
        public object? Find() => new Application.Shipping.Shipment();
    }

    /// <summary>Spared: a type of a technical folder that implements a port of Ordering and reads Shipping through its published namespace.</summary>
    internal sealed class AdapterOfOrdersReadingShippingPublished : Application.Ordering.IOrderGateway
    {
        public object? Find() => new Application.Shipping.Published.ShipmentView();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Infrastructure.Unlisted
{
    /// <summary>Counter-example: a folder that is neither mapped to a context nor listed as technical.</summary>
    internal sealed class AdapterInANewFolder;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Features.Alpha
{
    /// <summary>Counter-example: a feature that uses another feature.</summary>
    internal sealed class UsesBeta
    {
        public object Use() => new Beta.BetaType();
    }

    /// <summary>A feature that reads another through its published namespace: allowed.</summary>
    internal sealed class UsesBetaThroughPublished
    {
        public object Use() => new Beta.Published.BetaRecord();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Features.Beta
{
    internal sealed class BetaType;

    /// <summary>A contract of Beta, not published: a feature that implements it depends on Beta.</summary>
    internal interface IBetaContract
    {
        void Run();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Features.Beta.Published
{
    internal sealed class BetaRecord;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Features.Shared
{
    internal sealed class SharedType;

    /// <summary>A shared type that uses another feature through its Published namespace: allowed.</summary>
    internal sealed class SharedUsingBetaPublished
    {
        public object Use() => new Beta.Published.BetaRecord();
    }

    /// <summary>Counter-example: the shared feature that uses a feature.</summary>
    internal sealed class SharedUsingAlpha
    {
        public object Use() => new Alpha.UsesBeta();
    }

    /// <summary>Counter-example: a use case placed in the shared feature.</summary>
    internal sealed class SharedUseCase;

    /// <summary>Counter-example: the shared feature whose only dependency on a feature is the interface it implements.</summary>
    internal sealed class SharedImplementingBetaInterface : Beta.IBetaContract
    {
        public void Run() { }
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Reaching
{
    /// <summary>A port to the private records of a team.</summary>
    public interface IPrivateRecordsGateway
    {
        string Read();
    }

    /// <summary>A use case that reads the private records.</summary>
    internal sealed class ReadPrivateRecords(IPrivateRecordsGateway records)
    {
        public string Read() => records.Read();
    }

    /// <summary>A use case that reads nothing private.</summary>
    internal sealed class ReadPublicRecords
    {
        public string Read() => "a";
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Reaching.Feature
{
    /// <summary>Counter-example: a type of the feature that reads the port itself.</summary>
    internal sealed class UsingThePort(IPrivateRecordsGateway records)
    {
        public string Use() => records.Read();
    }

    /// <summary>Counter-example: a type of the feature that reaches the port through another use case.</summary>
    internal sealed class UsingAReader(ReadPrivateRecords reader)
    {
        public string Use() => reader.Read();
    }

    /// <summary>A type of the feature that reaches nothing private.</summary>
    internal sealed class UsingAPublicReader(ReadPublicRecords reader)
    {
        public string Use() => reader.Read();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application.Waiting
{
    /// <summary>Counter-example: an application class that waits for a task with GetAwaiter().GetResult().</summary>
    internal sealed class BlockingReader
    {
        public object? Read() => System.Threading.Tasks.Task.FromResult<object?>(null).GetAwaiter().GetResult();
    }

    /// <summary>An await is no wait: allowed.</summary>
    internal sealed class AwaitingReader
    {
        public async System.Threading.Tasks.Task<object?> ReadAsync() => await System.Threading.Tasks.Task.FromResult<object?>(null);
    }

    /// <summary>Counter-example: an async method that waits for a task with GetAwaiter().GetResult() before it awaits another one.</summary>
    internal sealed class BlockingInsideAnAsyncMethod
    {
        public async System.Threading.Tasks.Task ReadAsync()
        {
            SomethingAsync().GetAwaiter().GetResult();
            await SomethingAsync();
        }

        private static System.Threading.Tasks.Task SomethingAsync() => System.Threading.Tasks.Task.CompletedTask;
    }

    /// <summary>Counter-example: a class that waits for a task with the Result of a Task&lt;T&gt;.</summary>
    internal sealed class ResultReader
    {
        public int Read() => System.Threading.Tasks.Task.FromResult(1).Result;
    }

    /// <summary>Counter-example: a class that waits for a task with Task.Wait().</summary>
    internal sealed class WaitingReader
    {
        public void Read() => System.Threading.Tasks.Task.CompletedTask.Wait();
    }

    /// <summary>Counter-example: a static method that waits in its source; only the compiler's <c>&lt;Main&gt;</c> wrapper is exempt.</summary>
    internal sealed class WaitingEntry
    {
        public static int Run(string[] arguments) => System.Threading.Tasks.Task.FromResult(arguments.Length).GetAwaiter().GetResult();
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application.Reading
{
    /// <summary>Counter-example: an asynchronous port that takes no cancellation token, so that its caller cannot cancel it.</summary>
    internal interface IReader
    {
        System.Threading.Tasks.Task<string> ReadAsync(string key);
    }

    /// <summary>An asynchronous port that takes its cancellation token last: allowed.</summary>
    internal interface ITokenReader
    {
        System.Threading.Tasks.Task<string> ReadAsync(string key, System.Threading.CancellationToken cancellationToken);
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Domain.Pricing
{
    /// <summary>Counter-example: a domain value object that returns a task: the domain stays synchronous.</summary>
    internal sealed class AsyncPrice
    {
        public System.Threading.Tasks.Task<decimal> Amount() => System.Threading.Tasks.Task.FromResult(1m);
    }

    /// <summary>Counter-example: a domain value object that streams its prices: an async enumerable is asynchronous too.</summary>
    internal sealed class StreamingPrice
    {
        public System.Collections.Generic.IAsyncEnumerable<int> Amounts() => throw new System.NotSupportedException();
    }

    /// <summary>A domain repository persists an aggregate asynchronously: allowed.</summary>
    internal interface IPriceRepository
    {
        System.Threading.Tasks.Task<AsyncPrice?> FindAsync(System.Threading.CancellationToken cancellationToken);
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application
{
    /// <summary>A team space identifier, as the commands of the TeamSpace context carry it.</summary>
    internal sealed record TeamSpaceId(Guid Value);

    /// <summary>A command outside the TeamSpace context that carries only the team space that scopes it.</summary>
    internal sealed record ScopedOnlyCommand(TeamSpaceId TeamSpaceId);

    /// <summary>Counter-example: a command handler outside the TeamSpace context whose command carries only a team space.</summary>
    internal sealed class ScopedOnlyUseCase
    {
        public void Handle(ScopedOnlyCommand command) { }
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application.TeamSpace
{
    /// <summary>A command of the TeamSpace context: the team space is its aggregate, so its identifier counts.</summary>
    internal sealed record ChangeMemoryCommand(TeamSpaceId TeamSpaceId);

    /// <summary>A command handler of the TeamSpace context whose command carries the team space: allowed.</summary>
    internal sealed class ChangingMemoryUseCase
    {
        public void Handle(ChangeMemoryCommand command) { }
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application.Shipping
{
    /// <summary>An exception of Shipping: another feature does not catch it.</summary>
    internal sealed class ShipmentRefusedException : Exception;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application.Shared
{
    /// <summary>An exception of the shared code: every feature may catch it.</summary>
    internal sealed class SharedRefusalException : Exception;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Domain.Refusals
{
    /// <summary>An exception of the domain: every feature may catch it.</summary>
    internal sealed class DomainRefusalException : Exception;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application.Billing
{
    internal sealed class BillingRefusedException : Exception;

    /// <summary>Counter-example: a feature that catches an exception of another feature.</summary>
    internal sealed class CatchingAnotherFeature
    {
        public bool Run(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Shipping.ShipmentRefusedException)
            {
                return false;
            }
        }
    }

    /// <summary>Counter-example: a feature that tests another feature's exception in the filter of a general catch.</summary>
    internal sealed class FilteringAnotherFeature
    {
        public bool Run(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception failed) when (failed is Shipping.ShipmentRefusedException)
            {
                return false;
            }
        }
    }

    /// <summary>Spared: a feature catches its own, the shared code's, the domain's and System's exceptions.</summary>
    internal sealed class CatchingItsOwnAndTheCommonOnes
    {
        public bool Run(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (BillingRefusedException)
            {
                return false;
            }
            catch (Shared.SharedRefusalException)
            {
                return false;
            }
            catch (Domain.Refusals.DomainRefusalException)
            {
                return false;
            }
            catch (Exception failed) when (failed is InvalidOperationException or OperationCanceledException)
            {
                return false;
            }
        }
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.PublicSurface.Orders
{
    /// <summary>Counter-example: a public adapter outside any module.</summary>
    public sealed class PublicAdapter;

    /// <summary>Spared: an internal adapter.</summary>
    internal sealed class InternalAdapter;

    /// <summary>Spared: a module, a static class named <c>*Module</c> with an <c>IServiceCollection</c> extension method.</summary>
    public static class OrdersModule
    {
        public static Microsoft.Extensions.DependencyInjection.IServiceCollection AddOrdersModule(this Microsoft.Extensions.DependencyInjection.IServiceCollection services) => services;
    }

    /// <summary>Counter-example: a public static class with no <c>IServiceCollection</c> extension method.</summary>
    public static class NoExtensionStatics
    {
        public static int Answer() => 42;
    }

    /// <summary>Counter-example: a static class with the extension method but a name that is not <c>*Module</c>.</summary>
    public static class OrdersServices
    {
        public static Microsoft.Extensions.DependencyInjection.IServiceCollection AddOrders(this Microsoft.Extensions.DependencyInjection.IServiceCollection services) => services;
    }

    /// <summary>Spared itself (a module); its nested public type is the counter-example.</summary>
    public static class NestedHolderModule
    {
        public static Microsoft.Extensions.DependencyInjection.IServiceCollection AddNestedHolderModule(this Microsoft.Extensions.DependencyInjection.IServiceCollection services) => services;

        /// <summary>Counter-example: a public nested type.</summary>
        public sealed class Options;
    }

    /// <summary>Spared: a public nested type of an internal class is not visible outside the assembly.</summary>
    internal sealed class InternalHolder
    {
        public sealed class HiddenNested;
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.PublicSurface.Technical
{
    /// <summary>Counter-example: a technical folder is not exempt.</summary>
    public sealed class ExposedByATechnicalFolder;
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.Application
{
    /// <summary>A team space, as the shared kernel names one.</summary>
    public sealed record SpaceId(string Value);

    /// <summary>The user's rights, as the shared port reads them.</summary>
    public interface IUserRights
    {
        void RequireMember(SpaceId space);
    }

    /// <summary>A query that carries a team space.</summary>
    public sealed record SpaceQuery(SpaceId Space);

    /// <summary>Counter-example: a use case that acts for the team space its query carries and trusts it.</summary>
    internal sealed class TrustingUseCase
    {
        public string Handle(SpaceQuery query) => query.Space.Value;
    }

    /// <summary>Counter-example: a use case that takes the team spaces of the user and trusts them.</summary>
    internal sealed class TrustingListUseCase
    {
        public int Handle(IReadOnlyList<SpaceId> spaces) => spaces.Count;
    }

    /// <summary>A use case that acts for a team space and checks the user's right to it.</summary>
    internal sealed class CheckingUseCase(IUserRights rights)
    {
        public string Handle(SpaceQuery query)
        {
            rights.RequireMember(query.Space);
            return query.Space.Value;
        }
    }
}

namespace Foundry.IntegrationTest.Architecture.Fixtures.UserRights
{
    using Foundry.IntegrationTest.Architecture.Fixtures.Application;

    /// <summary>The pass of a worker, which acts for the instance.</summary>
    public sealed record WorkerPass(Guid Value);

    /// <summary>A port that writes what a team space holds.</summary>
    public interface ISpaceNotes
    {
        void Save(SpaceId space, string note);
    }

    internal sealed record RenameSpaceCommand(Guid Id, SpaceId Space);

    internal sealed record PublishApiCommand(Guid Id, string Api);

    internal sealed record ProjectApisCommand(WorkerPass Id);

    /// <summary>Counter-example: a command on a team space, handled for whoever sends it.</summary>
    internal sealed class RenamingUseCase
    {
        public void Handle(RenameSpaceCommand command) { }
    }

    /// <summary>Counter-example: a command that names no team space, handled for whoever sends it.</summary>
    internal sealed class PublishingUseCase
    {
        public void Handle(PublishApiCommand command) { }
    }

    /// <summary>Counter-example: a use case that takes no command and writes for a team space, whoever asks.</summary>
    internal sealed class NotingUseCase(ISpaceNotes notes)
    {
        public void Note(SpaceId space) => notes.Save(space, "read");
    }

    /// <summary>A command on a team space that checks the user's right.</summary>
    internal sealed class CheckedRenamingUseCase(IUserRights rights)
    {
        public void Handle(RenameSpaceCommand command) => rights.RequireMember(command.Space);
    }

    /// <summary>A worker's command: it acts for the instance, not for a user.</summary>
    internal sealed class ProjectingUseCase
    {
        public void Handle(ProjectApisCommand command) { }
    }

    /// <summary>A query on a team space, that changes nothing: another rule names it.</summary>
    internal sealed class ReadingUseCase
    {
        public string Handle(SpaceQuery query) => query.Space.Value;
    }
}
