using System.Xml.Linq;
using Mono.Cecil;
using NetArchTest.Rules;
using NetArchTest.Rules.Policies;

namespace Foundry.IntegrationTest.Architecture;

/// <summary>
/// The rules of the Java <c>ArchitectureTest</c> that mean something in .NET, plus the allow-list of
/// clean-architecture-testing. Each rule takes the layer it scans so that a counter-example can run it on fixture
/// types and prove it fails (a rule that cannot fail proves nothing). A rule returns the names of the types that break
/// it: empty when it holds.
/// </summary>
internal static class Rules
{
    /// <summary>Random draws: the core asks a domain interface, never the platform generator (Java: the DrawSource port).</summary>
    public static readonly string[] Draws = ["System.Random", "System.Security.Cryptography.RandomNumberGenerator"];

    /// <summary>I/O, network and persistence inside <c>System</c>: technical details, never the core's business.</summary>
    public static readonly string[] Technical = ["System.IO", "System.Net", "System.Data"];

    /// <summary>User-facing text: the core returns a reason and its parameters, only an entry point formats it.</summary>
    public static readonly string[] TextFormatting = ["System.Resources", "System.Text.CompositeFormat"];

    /// <summary>Abbreviations a domain name never uses (Object Calisthenics rule 6), as in the Java rule.</summary>
    public static readonly IReadOnlySet<string> Abbreviations = new HashSet<string>(StringComparer.Ordinal)
    {
        "arr", "attr", "calc", "cfg", "cnt", "conf", "ctx", "curr", "desc", "dst", "err", "idx", "impl", "len", "mgr",
        "msg", "num", "obj", "param", "params", "pr", "prev", "ref", "req", "resp", "spec", "src", "str", "tmp", "util", "val",
    };

    /// <summary>The layer depends on its own namespace, the inner ones it names and the language core, nothing else.</summary>
    public static string[] DependsOnlyOn(Layer layer, params string[] inner)
    {
        var allowed = (string[])[layer.Namespace, .. inner, "System", .. layer.Tools(), .. layer.Generated()];
        return Names(layer.BusinessTypes().Should().OnlyHaveDependenciesOn(allowed).GetResult());
    }

    /// <summary>The layer depends on none of the namespaces.</summary>
    public static string[] DependsOnNone(Layer layer, params string[] forbidden) =>
        Names(layer.BusinessTypes().Should().NotHaveDependencyOnAny(forbidden).GetResult());

    /// <summary>Non-abstract classes of the layer are sealed.</summary>
    public static string[] ClassesAreSealed(Layer layer) =>
        Names(layer.Types().And().AreClasses().And().AreNotAbstract().Should().BeSealed().GetResult());

    /// <summary>The layer calls no <c>string.Format</c>: the Java <c>MessageFormat</c>, the core formats no text.</summary>
    public static string[] CallsNoStringFormat(Layer layer) =>
        Names(layer.Types().Should().MeetCustomRule(new NoStringFormatCall()).GetResult());

    /// <summary>No type, field, property or method of the layer holds an abbreviation in its name.</summary>
    public static string[] UsesNoAbbreviation(Layer layer) =>
        Names(layer.Types().Should().MeetCustomRule(new NoAbbreviatedName()).GetResult());

    /// <summary>A feature of the layer (a namespace under <paramref name="root"/>) uses no other feature but <c>Shared</c>.</summary>
    public static string[] FeaturesAreIndependent(Layer layer, string root)
    {
        var features = layer.Assembly.GetTypes()
            .Select(type => type.Namespace)
            .Where(name => name is not null && name.StartsWith(root, StringComparison.Ordinal))
            .Select(name => name![root.Length..].Split('.')[0])
            .Where(feature => feature != "Shared")
            .Distinct()
            .ToArray();
        return [.. features.SelectMany(feature => Names(
            NetArchTest.Rules.Types.InAssembly(layer.Assembly).That().ResideInNamespaceMatching($"^{System.Text.RegularExpressions.Regex.Escape(root + feature)}(\\.|$)")
                .Should().NotHaveDependencyOnAny([.. features.Where(other => other != feature).Select(other => root + other)])
                .GetResult()))];
    }

    /// <summary>
    /// The project file references exactly the projects named (the dependency rule is the reference graph). A Roslyn
    /// analyzer (<c>OutputItemType="Analyzer"</c>) runs in the compiler and adds no dependency: it is not a reference.
    /// </summary>
    public static string[] ReferenceMismatch(XDocument project, params string[] allowed)
    {
        var references = project.Descendants("ProjectReference")
            .Where(reference => (string?)reference.Attribute("OutputItemType") != "Analyzer")
            .Select(reference => Path.GetFileNameWithoutExtension(((string)reference.Attribute("Include")!).Replace('\\', '/')))
            .ToArray();
        return [.. references.Except(allowed).Concat(allowed.Except(references).Select(missing => "missing " + missing))];
    }

    public static string Violations(string rule, string[] names) => $"{rule}. Violations: {string.Join(", ", names)}";

    private static string[] Names(NetArchTest.Rules.TestResult result) => [.. result.FailingTypeNames ?? []];

    /// <summary>Cecil rule: no method body calls <c>System.String.Format</c>.</summary>
    private sealed class NoStringFormatCall : ICustomRule
    {
        public bool MeetsRule(TypeDefinition type) => !type.Methods
            .Where(method => method.HasBody)
            .SelectMany(method => method.Body.Instructions)
            .Any(instruction => instruction.Operand is MethodReference { Name: "Format", DeclaringType.FullName: "System.String" });
    }

    /// <summary>Cecil rule: no word of the name of the type or one of its members is an abbreviation.</summary>
    private sealed class NoAbbreviatedName : ICustomRule
    {
        public bool MeetsRule(TypeDefinition type) => !Names(type).Any(IsAbbreviated);

        private static IEnumerable<string> Names(TypeDefinition type) => type.Fields.Select(field => field.Name)
            .Concat(type.Properties.Select(property => property.Name))
            .Concat(type.Methods.Where(method => !method.IsSpecialName).Select(method => method.Name))
            .Append(type.Name)
            .Where(name => !name.Contains('<', StringComparison.Ordinal) && !name.Contains('$', StringComparison.Ordinal));

        private static bool IsAbbreviated(string name) => System.Text.RegularExpressions.Regex
            .Split(name, "_|(?<=[a-z0-9])(?=[A-Z])")
            .Any(word => Abbreviations.Contains(word.ToLowerInvariant()));
    }
}
