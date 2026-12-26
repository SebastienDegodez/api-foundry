using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// What Foundry asks of Kiota for a plan, written once for its binary and its library: the language, the contract file and the
/// folder of the client, by their paths in the repository, the class, the namespace and the filters.
/// The CI of an SDK repository (<c>Resources/sdk/dotnet/ci.yml</c>) gives the same settings, without a filter: they change together.
/// </summary>
public sealed record ClientGeneratorSettings(string Language, string Contract, string Folder, string ClassName, string Namespace)
{
    /// <summary>Kiota writes again even when its lock says nothing changed: the code may have been removed.</summary>
    public const bool CleanOutput = true;

    /// <summary>No code Kiota marks obsolete is written.</summary>
    public const bool ExcludeBackwardCompatible = true;

    /// <summary>How long a generation may take.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

    /// <summary>The version of Kiota the plan expects.</summary>
    public required GeneratorVersion Version { get; init; }

    public IReadOnlyList<string> IncludePaths { get; private init; } = [];

    public IReadOnlyList<string> ExcludePaths { get; private init; } = [];

    public static ClientGeneratorSettings Of(ApiClientPlanViewModel plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return new ClientGeneratorSettings(plan.Language, plan.ContractFile, plan.Folder, plan.ClassName, plan.Namespace)
        {
            Version = GeneratorVersion.Of(plan.GeneratorVersion),
            IncludePaths = plan.IncludePaths,
            ExcludePaths = plan.ExcludePaths,
        };
    }
}
