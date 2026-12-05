#pragma warning disable CA1812, CA1822, CA1050 // fixtures: never instantiated on purpose
namespace Foundry.Architecture.Tests.Fixtures.Domain
{
    /// <summary>Counter-example: a domain type that reaches an application type.</summary>
    internal sealed class DomainReachingApplication
    {
        public object Use() => new Application.AnApplicationType();
    }

    /// <summary>Counter-example: a domain type that reaches a framework type.</summary>
    internal sealed class DomainReachingFramework
    {
        private readonly Microsoft.CSharp.RuntimeBinder.RuntimeBinderException held = new();

        public object Use() => held;
    }
}

namespace Foundry.Architecture.Tests.Fixtures.Application
{
    internal sealed class AnApplicationType;

    /// <summary>Counter-example: an application type that reaches an adapter.</summary>
    internal sealed class ApplicationReachingInfrastructure
    {
        public object Use() => new Infrastructure.AnInfrastructureType();
    }

    /// <summary>Counter-example: an application type that reaches an entry point.</summary>
    internal sealed class ApplicationReachingEntryPoint
    {
        public object Use() => new EntryPoint.AnEntryPointType();
    }
}

namespace Foundry.Architecture.Tests.Fixtures.Infrastructure
{
    internal sealed class AnInfrastructureType;

    /// <summary>Counter-example: an adapter that reaches an entry point.</summary>
    internal sealed class InfrastructureReachingEntryPoint
    {
        public object Use() => new EntryPoint.AnEntryPointType();
    }
}

namespace Foundry.Architecture.Tests.Fixtures.EntryPoint
{
    internal sealed class AnEntryPointType;
}
