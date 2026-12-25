using System.Collections.Concurrent;
using System.Xml.Linq;
using Mono.Cecil;
using NetArchTest.Rules;
using NetArchTest.Rules.Policies;

namespace Foundry.IntegrationTest.Architecture;

/// <summary>
/// The architecture rules of Foundry, plus the allow-list of clean-architecture-testing. Each rule takes the layer it
/// scans so that a counter-example can run it on fixture types and prove it fails (a rule that cannot fail proves
/// nothing). A rule returns the names of the types that break it: empty when it holds.
/// </summary>
internal static class Rules
{
    /// <summary>Random draws: the core asks a domain interface, never the platform generator.</summary>
    public static readonly string[] Draws = ["System.Random", "System.Security.Cryptography.RandomNumberGenerator"];

    /// <summary>I/O, network and persistence inside <c>System</c>: technical details, never the core's business.</summary>
    public static readonly string[] Technical = ["System.IO", "System.Net", "System.Data"];

    /// <summary>The database access the adapters of the state use, and only they (#617, #618).</summary>
    public static readonly string[] DatabaseAccess = ["Microsoft.Data.Sqlite", "Dapper", "Npgsql"];

    /// <summary>User-facing text: the core returns a reason and its parameters, only an entry point formats it.</summary>
    public static readonly string[] TextFormatting = ["System.Resources", "System.Text.CompositeFormat"];

    /// <summary>Abbreviations a domain name never uses (Object Calisthenics rule 6).</summary>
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

    /// <summary>The layer calls no <c>string.Format</c>: the core formats no text.</summary>
    public static string[] CallsNoStringFormat(Layer layer) =>
        Names(layer.Types().Should().MeetCustomRule(new NoStringFormatCall()).GetResult());

    /// <summary>No type, field, property or method of the layer holds an abbreviation in its name.</summary>
    public static string[] UsesNoAbbreviation(Layer layer) =>
        Names(layer.Types().Should().MeetCustomRule(new NoAbbreviatedName()).GetResult());

    /// <summary>
    /// A feature of the layer (a namespace under <paramref name="root"/>) uses no other feature but the shared one
    /// (<paramref name="shared"/>); a pair of <paramref name="tolerated"/> (<c>feature</c>, <c>other</c>) is a known gap
    /// the rule leaves out, named so that it stays visible.
    /// </summary>
    public static string[] FeaturesAreIndependent(Layer layer, string root, string shared = "Shared", params (string Feature, string Other)[] tolerated)
    {
        var features = Features(layer, root).Where(feature => feature != shared).ToArray();
        return [.. features.SelectMany(feature => Names(
            InFeature(layer, root, feature)
                .Should().NotHaveDependencyOnAny([.. features
                    .Where(other => other != feature && !tolerated.Contains((feature, other)))
                    .Select(other => root + other)])
                .GetResult()))];
    }

    /// <summary>
    /// The types of a feature of the layer that reference a type of another feature (the feature named by the first segment
    /// under <paramref name="root"/>) outside that feature's <c>Published</c> namespace: a feature reads another only through
    /// its published API. The shared feature is out of the scan and may be used by all. References are read from the IL,
    /// nested types included, as the use case rule reads them.
    /// </summary>
    public static string[] FeaturesReachOthersOnlyThroughPublished(Layer layer, string root, string shared = "Shared")
    {
        var features = Features(layer, root).Where(feature => feature != shared).ToHashSet(StringComparer.Ordinal);
        var types = CecilTypes(layer);
        return [
            .. types.Values
                .Where(type => type.DeclaringType is null && !type.Name.StartsWith('<') && ReachesAnotherFeatureUnpublished(type, root, features))
                .Select(type => type.FullName)
                .Order(StringComparer.Ordinal),
        ];
    }

    private static bool ReachesAnotherFeatureUnpublished(TypeDefinition type, string root, ISet<string> features)
    {
        var own = FeatureOf(type.FullName, root);
        return own is not null && features.Contains(own) && Members(type).SelectMany(ReferencedTypes).SelectMany(NamesOf)
            .Select(name => (Name: name, Feature: FeatureOf(name, root)))
            .Any(reference => reference.Feature is { } other && other != own && features.Contains(other)
                && !reference.Name.StartsWith(root + other + ".Published.", StringComparison.Ordinal));
    }

    /// <summary>
    /// The types of a <c>Published</c> namespace (<c>&lt;root&gt;&lt;Feature&gt;.Published</c>) that break the published
    /// contract: they hold a use case, or reference a type that is neither the language core (<c>System</c>), nor the shared
    /// kernel of the domain (<paramref name="domainRoot"/>), nor a type of their own published namespace. A domain entity,
    /// value object or service is therefore never published: a published record carries primitives or shared kernel types.
    /// </summary>
    public static string[] PublishedNamespaceBreaks(Layer layer, string root, string domainRoot, params string[] knownGaps) =>
    [
        .. CecilTypes(layer).Values
            .Where(type => type.DeclaringType is null && !type.Name.StartsWith('<') && PublishedFeature(type.FullName, root) is not null)
            .Where(type => Breaks(type, root, domainRoot, PublishedFeature(type.FullName, root)!))
            .Select(type => type.FullName)
            .Where(name => !knownGaps.Contains(name))
            .Order(StringComparer.Ordinal),
    ];

    private static bool Breaks(TypeDefinition type, string root, string domainRoot, string feature) =>
        Members(type).Any(member => IsUseCase(member.FullName))
        || Members(type).SelectMany(ReferencedTypes).SelectMany(NamesOf)
            .Any(name => !IsPublishable(name, root, domainRoot, feature));

    /// <summary>The only type of the events kernel a published type may name: the event interface, never the publisher.</summary>
    private const string DomainEventInterface = "Foundry.SharedKernel.Events.IDomainEvent";

    private static bool IsPublishable(string name, string root, string domainRoot, string feature) =>
        name.StartsWith("System.", StringComparison.Ordinal)
        || name.StartsWith(root + feature + ".Published.", StringComparison.Ordinal)
        || name.StartsWith(domainRoot + "SharedKernel.", StringComparison.Ordinal)
        || name == DomainEventInterface;

    /// <summary>The feature whose <c>Published</c> namespace a full name lies in (<c>&lt;root&gt;&lt;Feature&gt;.Published.…</c>), or null.</summary>
    private static string? PublishedFeature(string fullName, string root) =>
        fullName.StartsWith(root, StringComparison.Ordinal) && fullName[root.Length..].Split('.') is [var feature, "Published", _, ..]
            ? feature
            : null;

    /// <summary>The feature a full name belongs to: the first segment under the root, or null outside the root.</summary>
    private static string? FeatureOf(string fullName, string root) =>
        fullName.StartsWith(root, StringComparison.Ordinal) ? fullName[root.Length..].Split('.')[0] : null;

    /// <summary>
    /// The shared feature of the layer (<paramref name="root"/> + <paramref name="shared"/>) uses no other feature, except
    /// through that feature's <c>Published</c> namespace when <paramref name="exemptPublished"/> is set: a context's published language
    /// (its queries, records and events) may be used by Shared, the older published language that the Published namespaces
    /// replace over time. Only the Application sets it: the domain does not, so
    /// no domain namespace is exempted. References are read from the IL, nested types included, as the feature rule reads them.
    /// </summary>
    public static string[] SharedUsesNoFeature(Layer layer, string root, string shared = "Shared", bool exemptPublished = false, params string[] knownGaps)
    {
        var features = Features(layer, root).Where(feature => feature != shared).ToHashSet(StringComparer.Ordinal);
        return [
            .. CecilTypes(layer).Values
                .Where(type => type.DeclaringType is null && !type.Name.StartsWith('<') && FeatureOf(type.FullName, root) == shared)
                .Where(type => Members(type).SelectMany(ReferencedTypes).SelectMany(NamesOf)
                    .Any(name => FeatureOf(name, root) is { } other && features.Contains(other)
                        && !(exemptPublished && name.StartsWith(root + other + ".Published.", StringComparison.Ordinal))))
                .Select(type => type.FullName)
                .Where(name => !knownGaps.Any(gap => name.StartsWith(gap, StringComparison.Ordinal)))
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// The use cases of the layer that reference another use case in their IL: a constructor parameter, a field, a method
    /// body that news or calls it (<c>new XUseCase(…)</c> counts), however deep through the concrete types of the layer they
    /// reference (renaming a use case into a service does not hide it). A use case reaches another context through a port,
    /// an interface the adapter of Infrastructure implements. Nested types of a use case count as the use case.
    /// </summary>
    public static string[] UseCasesTakingAUseCase(Layer layer, params string[] knownGaps)
    {
        var types = CecilTypes(layer);
        return [
            .. UseCases(layer)
                .Where(useCase => ReferencesAUseCase(useCase.FullName!, layer, types))
                .Select(useCase => useCase.FullName!)
                .Where(name => !knownGaps.Contains(name)),
        ];
    }

    /// <summary>
    /// The use cases of the layer that live in the shared feature (<paramref name="root"/> + <paramref name="shared"/>): a use case
    /// is an entry point with its own folder in its feature, never shared code (src/AGENTS.md section 10).
    /// </summary>
    public static string[] UseCasesInShared(Layer layer, string root, string shared = "Shared") =>
    [
        .. UseCases(layer)
            .Where(useCase => FeatureOf(useCase.Namespace + ".", root) == shared)
            .Select(useCase => useCase.FullName!)
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>
    /// The top-level types of the layer that reference a use case of <paramref name="useCaseNamespace"/> in their IL (a
    /// constructor, a field, a method body that news or calls it, nested types included), except the composition roots
    /// that are modules (<see cref="IsAModule(TypeDefinition)"/>). An adapter calls the upstream through its published API, never a use
    /// case: a use case is an entry point, another context reaches it through a port.
    /// </summary>
    public static string[] TypesDependingOnAUseCase(Layer layer, string useCaseNamespace, params string[] knownGaps) =>
    [
        .. CecilTypes(layer).Values
            .Where(type => type.DeclaringType is null
                && !type.Name.StartsWith('<')
                && type.FullName.StartsWith(layer.Namespace + ".", StringComparison.Ordinal)
                && !IsAModule(type))
            .Where(type => Members(type).SelectMany(ReferencedTypes).SelectMany(NamesOf)
                .Any(name => name.StartsWith(useCaseNamespace + ".", StringComparison.Ordinal) && IsUseCase(name)))
            .Select(type => type.FullName)
            .Where(name => !knownGaps.Contains(name))
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>
    /// A composition root of an adapter folder registers the types of several contexts: a static class that declares an
    /// <c>IServiceCollection</c> extension method, whatever its name. A class named <c>*Composition</c> that holds state is an
    /// adapter and is checked.
    /// </summary>
    private static bool IsAServiceCollectionExtensionClass(TypeDefinition type) =>
        type.IsAbstract && type.IsSealed
        && type.Methods.Any(method => method.IsStatic && method.Parameters is [{ ParameterType.FullName: "Microsoft.Extensions.DependencyInjection.IServiceCollection" }, ..]
            && method.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.Runtime.CompilerServices.ExtensionAttribute"));

    /// <summary>
    /// The top-level types of an adapter folder of <paramref name="adapters"/> (<c>&lt;adapters&gt;.&lt;Folder&gt;.X</c>) that
    /// reference a type of another context of <paramref name="application"/> outside that context's <c>Published</c>
    /// namespace, except the shared code and the composition roots (<see cref="IsAServiceCollectionExtensionClass"/>). An
    /// adapter of context X reads another context only through its published API (src/AGENTS.md section 5). References are
    /// read from the IL, nested types included.
    /// The rule denies by default: every folder is either mapped to a context by <paramref name="contextOfFolder"/> or listed
    /// in <paramref name="technicalFolders"/>; a folder in neither is reported by its name (a new folder is classified before
    /// it is merged). The context of a type of a technical folder is taken from the ports of <paramref name="application"/> it
    /// implements; a type that implements none is out of the scan.
    /// </summary>
    public static string[] AdaptersReachOtherContextsOnlyThroughPublished(
        Layer adapters, Layer application, string root, IReadOnlyDictionary<string, string> contextOfFolder,
        IReadOnlySet<string> technicalFolders, string shared = "Shared", params string[] knownGaps)
    {
        var contexts = Features(application, root).Where(context => context != shared).ToHashSet(StringComparer.Ordinal);
        var scanned = CecilTypes(adapters).Values
            .Where(type => type.DeclaringType is null && !type.Name.StartsWith('<')
                && type.Namespace.StartsWith(adapters.Namespace + ".", StringComparison.Ordinal)
                && !IsAServiceCollectionExtensionClass(type))
            .Select(type => (Type: type, Folder: type.Namespace[(adapters.Namespace.Length + 1)..].Split('.')[0]))
            .ToList();
        var unclassified = scanned.Select(entry => entry.Folder).Distinct(StringComparer.Ordinal)
            .Where(folder => !contextOfFolder.ContainsKey(folder) && !technicalFolders.Contains(folder))
            .Select(folder => $"{adapters.Namespace}.{folder} (folder mapped to no context and not technical)");
        var reaching = scanned
            .Where(entry => OwnContextsOf(entry.Type, entry.Folder, contextOfFolder, root, contexts) is { Count: > 0 } own
                && Members(entry.Type).SelectMany(ReferencedTypes).SelectMany(NamesOf).Any(name => ReachesUnpublished(name, root, own, contexts)))
            .Select(entry => entry.Type.FullName)
            .Where(name => !knownGaps.Contains(name));
        return [.. unclassified.Concat(reaching).Order(StringComparer.Ordinal)];
    }

    private static HashSet<string> OwnContextsOf(
        TypeDefinition type, string folder, IReadOnlyDictionary<string, string> contextOfFolder, string root, ISet<string> contexts) =>
        contextOfFolder.TryGetValue(folder, out var own)
            ? [own]
            : [.. type.Interfaces.SelectMany(implemented => NamesOf(implemented.InterfaceType))
                .Select(name => FeatureOf(name, root)).OfType<string>().Where(contexts.Contains)];

    private static bool ReachesUnpublished(string name, string root, ISet<string> own, ISet<string> contexts) =>
        FeatureOf(name, root) is { } other && !own.Contains(other) && contexts.Contains(other)
        && !name.StartsWith(root + other + ".Published.", StringComparison.Ordinal);

    /// <summary>
    /// The top-level types of the layer whose exception handlers (a <c>catch</c>, and the type tests of a <c>when</c> filter) name
    /// an exception of another feature of <paramref name="root"/>: a feature catches the exceptions of its own namespace, of
    /// <c>Shared</c>, of the domain (<paramref name="domainRoot"/>) and of <c>System</c> only. The adapter that reads another
    /// feature translates its failure into an exception of the downstream feature (src/AGENTS.md section 5), so Application
    /// never learns how another feature fails. Read from the IL (<c>MethodBody.ExceptionHandlers</c>), nested types
    /// (closures, state machines) included.
    /// </summary>
    public static string[] TypesCatchingAnotherFeaturesException(Layer layer, string root, string domainRoot, string shared = "Shared", params string[] knownGaps) =>
    [
        .. CecilTypes(layer).Values
            .Where(type => type.DeclaringType is null && !type.Name.StartsWith('<')
                && type.FullName.StartsWith(root, StringComparison.Ordinal))
            .Where(type => Members(type).SelectMany(CaughtTypes).SelectMany(NamesOf)
                .Any(name => IsForeignException(name, FeatureOf(type.FullName, root), root, domainRoot, shared)))
            .Select(type => type.FullName)
            .Where(name => !knownGaps.Contains(name))
            .Order(StringComparer.Ordinal),
    ];

    private static bool IsForeignException(string name, string? own, string root, string domainRoot, string shared) =>
        FeatureOf(name, root) is { } feature && feature != own && feature != shared
        && !name.StartsWith(domainRoot, StringComparison.Ordinal);

    private static IEnumerable<TypeReference> CaughtTypes(TypeDefinition type) =>
        type.Methods.Where(method => method.HasBody).SelectMany(method => method.Body.ExceptionHandlers.SelectMany(handler => CaughtBy(method, handler)));

    private static IEnumerable<TypeReference> CaughtBy(MethodDefinition method, Mono.Cecil.Cil.ExceptionHandler handler)
    {
        if (handler.CatchType is { } caught)
        {
            yield return caught;
        }

        if (handler.HandlerType != Mono.Cecil.Cil.ExceptionHandlerType.Filter)
        {
            yield break;
        }

        foreach (var instruction in method.Body.Instructions
                     .SkipWhile(instruction => instruction != handler.FilterStart)
                     .TakeWhile(instruction => instruction != handler.HandlerStart)
                     .Where(instruction => instruction.OpCode.Code is Mono.Cecil.Cil.Code.Isinst or Mono.Cecil.Cil.Code.Castclass))
        {
            yield return (TypeReference)instruction.Operand;
        }
    }

    /// <summary>The outbound ports of the domain: a repository, a recording, a writer or a check the domain calls to reach the outside.</summary>
    public const string PortNames = @"\.I\w*(Repository|Recording|Writer|Checks)$";

    /// <summary>
    /// The top-level types of a domain <c>Services</c> namespace (a domain service decides a business rule that belongs to no
    /// single entity) that reference a port matching <paramref name="ports"/>, directly or nested: a domain service
    /// reaches the outside through no port, its caller (an application use case) does.
    /// </summary>
    public static string[] DomainServicesReferencingAPort(Layer layer, string ports, IReadOnlySet<string> services, params string[] knownGaps) =>
    [
        .. CecilTypes(layer).Values
            .Where(type => type.DeclaringType is null && !type.Name.StartsWith('<')
                && (services.Contains(type.Name) || System.Text.RegularExpressions.Regex.IsMatch(type.FullName, @"\.Services\.")))
            .Where(type => Members(type).SelectMany(member => ReferencedTypes(member).Where(reference => !Implements(member, reference)))
                .SelectMany(NamesOf)
                .Any(name => System.Text.RegularExpressions.Regex.IsMatch(name, ports)))
            .Select(type => type.FullName)
            .Where(name => !knownGaps.Contains(name))
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>
    /// Whether <paramref name="type"/> implements <paramref name="reference"/>: a domain service that implements a callback
    /// the aggregate reports to (a recording) is called by it, it does not reach the outside through it.
    /// </summary>
    private static bool Implements(TypeDefinition type, TypeReference reference) =>
        type.Interfaces.Any(implemented => implemented.InterfaceType.FullName == reference.FullName);

    /// <summary>
    /// The names of the types declared in a <c>Services</c> folder of a context of the domain (<c>&lt;Context&gt;/Services/X.cs</c>):
    /// the domain namespaces are flat, so the folder tells a domain service apart.
    /// </summary>
    public static IReadOnlySet<string> DomainServiceNames(string domainRoot) =>
        SourceFiles(domainRoot, "*.cs").Where(file => file.Split('/') is [_, "Services", _])
            .Select(Path.GetFileNameWithoutExtension).OfType<string>().ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// The use cases of the layer that handle a command (a public method that takes a type named <c>*Command</c>) and
    /// break CQS: the command carries no identifier of what it changes (a property typed <c>*Id</c> other than the team space
    /// that scopes it, or <c>Guid</c>; a command of the <c>TeamSpace</c> context, whose aggregate is the team space, may carry
    /// <c>TeamSpaceId</c> as its identifier), or the handler returns a value. A command returns nothing; a query changes nothing.
    /// </summary>
    public static string[] CommandHandlersBreakingCqs(Layer layer, params string[] knownGaps) =>
    [
        .. UseCases(layer)
            .Where(useCase => HandlesAnInvalidCommand(useCase))
            .Select(useCase => useCase.FullName!)
            .Where(name => !knownGaps.Contains(name))
            .Order(StringComparer.Ordinal),
    ];

    private static bool HandlesAnInvalidCommand(Type useCase) => useCase
        .GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)
        .Where(method => method.DeclaringType == useCase && TakesACommand(method))
        .Any(method => ReturnsAValue(method) || !CarriesAnIdentifier(method.GetParameters()[0].ParameterType));

    /// <summary>The verbs a member of a writing port starts with: the member changes what the port reaches (CQS: a query changes nothing).</summary>
    private static readonly string[] WritingVerbs =
    [
        "Add", "Append", "Commit", "Create", "Delete", "Discard", "Fill", "Forget", "Insert", "Merge", "Open", "Publish", "Put",
        "Record", "Remove", "Replace", "Save", "Send", "Set", "Store", "Submit", "Update", "Write",
    ];

    /// <summary>
    /// The use cases of the layer that handle a query (a public method that takes a type named <c>*Query</c>, alone or then a
    /// cancellation token) and hold a writing port in a field or a constructor parameter. A writing port is an interface of
    /// the layer with a member, declared or inherited, that returns nothing or a kept flag and is named after a write verb
    /// (<see cref="WritingVerbs"/>, as the whole name or followed by an upper-case letter, <c>Async</c> ignored):
    /// <c>UpdateAsync</c>, <c>RecordAsync</c>, <c>SaveOutputs</c>, never <c>Writer()</c>, <c>Settings</c> or a <c>WriteAsync</c> that
    /// returns the text it serialised. A query changes nothing: the command that writes is sent first, the query
    /// reads what it kept. A port a query holds is read through its own members only, not through those of the ports it returns.
    /// </summary>
    public static string[] QueryHandlersHoldingAWritingPort(Layer layer, params string[] knownGaps) =>
    [
        .. UseCases(layer)
            .Where(useCase => HandlesAQuery(useCase))
            .Where(useCase => HeldPortTypes(useCase).Any(port => IsAWritingPort(port, layer)))
            .Select(useCase => useCase.FullName!)
            .Where(name => !knownGaps.Contains(name))
            .Order(StringComparer.Ordinal),
    ];

    private static bool HandlesAQuery(Type useCase) => useCase
        .GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)
        .Any(method => method.DeclaringType == useCase && method.GetParameters() switch
        {
            [{ ParameterType: var query }] => IsAQuery(query),
            [{ ParameterType: var query }, { ParameterType: var token }] => IsAQuery(query) && token == typeof(CancellationToken),
            _ => false,
        });

    private static bool IsAQuery(Type type) => type.Name.EndsWith("Query", StringComparison.Ordinal);

    private static IEnumerable<Type> HeldPortTypes(Type useCase) => useCase
        .GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
        .Select(field => field.FieldType)
        .Concat(Constructors(useCase).SelectMany(parameters => parameters.Select(parameter => parameter.ParameterType)));

    private static bool IsAWritingPort(Type type, Layer layer) =>
        type.IsInterface && type.Namespace is { } name && name.StartsWith(layer.Namespace, StringComparison.Ordinal)
        && type.GetInterfaces().Prepend(type).SelectMany(port => port.GetMethods()).Any(IsAWritingMember);

    private static bool IsAWritingMember(System.Reflection.MethodInfo method)
    {
        var verb = method.Name.EndsWith("Async", StringComparison.Ordinal) ? method.Name[..^"Async".Length] : method.Name;
        return ReturnsNothingOrAKeptFlag(method)
            && WritingVerbs.Any(writing => verb == writing || (verb.StartsWith(writing, StringComparison.Ordinal) && char.IsUpper(verb[writing.Length])));
    }

    /// <summary>A write returns nothing, or whether it was kept: a member that returns the text it serialised (<c>WriteAsync</c> of a writer) writes nothing.</summary>
    private static bool ReturnsNothingOrAKeptFlag(System.Reflection.MethodInfo method) =>
        method.ReturnType == typeof(void) || method.ReturnType == typeof(Task) || method.ReturnType == typeof(ValueTask)
        || method.ReturnType == typeof(Task<bool>) || method.ReturnType == typeof(ValueTask<bool>);

    /// <summary>A handler takes the command alone, or the command then a cancellation token (an async handler).</summary>
    private static bool TakesACommand(System.Reflection.MethodInfo method) => method.GetParameters() switch
    {
        [{ ParameterType: var command }] => IsACommand(command),
        [{ ParameterType: var command }, { ParameterType: var token }] => IsACommand(command) && token == typeof(CancellationToken),
        _ => false,
    };

    private static bool IsACommand(Type type) => type.Name.EndsWith("Command", StringComparison.Ordinal);

    /// <summary>A <c>Task</c> or <c>ValueTask</c> returns nothing; <c>Task&lt;T&gt;</c> or <c>ValueTask&lt;T&gt;</c> returns a value.</summary>
    private static bool ReturnsAValue(System.Reflection.MethodInfo method) =>
        method.ReturnType != typeof(void) && method.ReturnType != typeof(Task) && method.ReturnType != typeof(ValueTask);

    private static bool CarriesAnIdentifier(Type command) => command
        .GetProperties(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)
        .Select(property => Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType)
        .Any(type => type == typeof(Guid) || (type.Name.EndsWith("Id", StringComparison.Ordinal)
            && (type.Name != "TeamSpaceId" || IsOfTheTeamSpaceContext(command))));

    /// <summary>A command of the TeamSpace context (its namespace ends with <c>.Application.TeamSpace</c> or goes below it): the team space is its aggregate.</summary>
    private static bool IsOfTheTeamSpaceContext(Type command) =>
        ((command.Namespace ?? string.Empty) + ".").Contains(".Application.TeamSpace.", StringComparison.Ordinal);

    /// <summary>
    /// The classes of the layer (<paramref name="root"/>) that hold a port in a field or a constructor parameter, except the
    /// use cases, the handlers of domain events (<c>*Handler</c>) and the implementations of a <c>Published</c> interface. A
    /// port is an interface of the layer, or a domain repository (<paramref name="domainRoot"/>, <see cref="PortNames"/>).
    /// A class that is neither an entry point nor a published implementation holds no port: its decision belongs to the domain.
    /// </summary>
    public static string[] ClassesHoldingAPort(Layer layer, string root, string domainRoot, params string[] knownGaps)
    {
        var types = CecilTypes(layer);
        return [
            .. types.Values
                .Where(type => type.DeclaringType is null && !type.IsInterface && type.IsClass && !type.Name.StartsWith('<')
                    && type.FullName.StartsWith(root, StringComparison.Ordinal)
                    && !type.Name.EndsWith(UseCase, StringComparison.Ordinal) && !type.Name.EndsWith("Handler", StringComparison.Ordinal)
                    && !type.Interfaces.Any(implemented => implemented.InterfaceType.FullName.Contains(".Published.", StringComparison.Ordinal)))
                .Where(type => HoldingMembers(type).SelectMany(HeldTypes).SelectMany(NamesOf).Any(name => IsPort(name, types, root, domainRoot)))
                .Select(type => type.FullName)
                .Where(name => !knownGaps.Contains(name))
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// The type and its nested types, except the compiler-generated ones (async state machines, closures) of a static class:
    /// an internal static takes ports as arguments (src/AGENTS.md §10), and the compiler copies them into those types.
    /// </summary>
    private static IEnumerable<TypeDefinition> HoldingMembers(TypeDefinition type) =>
        type.IsAbstract && type.IsSealed
            ? [type, .. type.NestedTypes.Where(nested => !nested.Name.StartsWith('<')).SelectMany(Members)]
            : Members(type);

    private static bool IsPort(string name, IReadOnlyDictionary<string, TypeDefinition> types, string root, string domainRoot) =>
        (name.StartsWith(root, StringComparison.Ordinal) && types.TryGetValue(name, out var definition) && definition.IsInterface)
        || (name.StartsWith(domainRoot, StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.IsMatch(name, PortNames));

    /// <summary>The types a class holds: its fields and the parameters of its constructors.</summary>
    private static IEnumerable<TypeReference> HeldTypes(TypeDefinition type) =>
        type.Fields.Select(field => field.FieldType)
            .Concat(type.Methods.Where(method => method.IsConstructor).SelectMany(method => method.Parameters.Select(parameter => parameter.ParameterType)));

    /// <summary>
    /// The public types of the layer, nested ones included, that are neither a module (<see cref="IsAModule(Type)"/>: a static
    /// class named <c>*Module</c> declaring an <c>IServiceCollection</c> extension method) nor a marker of the layer's root
    /// namespace. No folder is exempt: an adapter is <c>internal</c>, the host reaches it through its module only
    /// (src/AGENTS.md section 7).
    /// </summary>
    public static string[] PublicTypesOutsideModules(Layer layer, params string[] knownGaps) =>
    [
        .. layer.Assembly.GetTypes()
            .Where(type => type.IsVisible
                && !type.Name.StartsWith('<')
                && type.Namespace is { } ns
                && (ns == layer.Namespace || ns.StartsWith(layer.Namespace + ".", StringComparison.Ordinal))
                && !layer.Tools().Contains(ns)
                && !IsARootMarker(type, layer)
                && !IsAModule(type))
            .Select(type => type.FullName!)
            .Where(name => !knownGaps.Contains(name))
            .Order(StringComparer.Ordinal),
    ];

    private static bool IsARootMarker(Type type, Layer layer) => type.Namespace == layer.Namespace && type.Name.EndsWith("Marker", StringComparison.Ordinal);

    private const string ModuleSuffix = "Module";

    private static bool IsAModule(Type type) =>
        type.Name.EndsWith(ModuleSuffix, StringComparison.Ordinal)
        && type.IsAbstract && type.IsSealed
        && type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Any(method => method.IsDefined(typeof(System.Runtime.CompilerServices.ExtensionAttribute), false)
                && method.GetParameters() is [{ ParameterType.FullName: "Microsoft.Extensions.DependencyInjection.IServiceCollection" }, ..]);

    /// <summary>A module of an adapter layer: a static class named <c>*Module</c> with an <c>IServiceCollection</c> extension method; it builds the use cases for its adapters and runs none.</summary>
    private static bool IsAModule(TypeDefinition type) =>
        type.Name.EndsWith(ModuleSuffix, StringComparison.Ordinal) && IsAServiceCollectionExtensionClass(type);

    /// <summary>The known gaps of <paramref name="rule"/> that no longer break it: each must leave its list.</summary>
    public static string[] StaleGaps(Func<string[], string[]> rule, IEnumerable<string> knownGaps)
    {
        var breaking = rule([]);
        return [.. knownGaps.Where(gap => !breaking.Any(name => name.StartsWith(gap, StringComparison.Ordinal)))];
    }

    /// <summary>
    /// Whether the type (a Cecil full name, nested types with <c>/</c>) references a use case of the layer, directly or
    /// through the concrete classes of the layer it references. The types it references are read from the IL: a
    /// constructor, a field, a method body (<c>new</c>, a call), a base type.
    /// </summary>
    private static bool ReferencesAUseCase(string start, Layer layer, IReadOnlyDictionary<string, TypeDefinition> types)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal) { start };
        var pending = new Stack<string>();
        pending.Push(start);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!types.TryGetValue(current, out var definition))
            {
                continue;
            }

            foreach (var taken in Members(definition).SelectMany(ReferencedTypes).SelectMany(NamesOf))
            {
                if (taken == start || taken.StartsWith(start + "/", StringComparison.Ordinal) || !taken.StartsWith(layer.Namespace + ".", StringComparison.Ordinal))
                {
                    continue;
                }

                if (IsUseCase(taken))
                {
                    return true;
                }

                if (types.TryGetValue(taken, out var concrete) && !concrete.IsInterface && seen.Add(taken))
                {
                    pending.Push(taken);
                }
            }
        }

        return false;
    }

    /// <summary>The Cecil types of the layer, nested types included, by full name: read once per assembly.</summary>
    private static IReadOnlyDictionary<string, TypeDefinition> CecilTypes(Layer layer) =>
        CecilCache.GetOrAdd(layer.Assembly, assembly =>
        {
            // The stream stays open: Cecil reads the method bodies lazily, from it.
            var module = AssemblyDefinition.ReadAssembly(new MemoryStream(File.ReadAllBytes(assembly.Location))).MainModule;
            return module.Types.SelectMany(Members).ToDictionary(type => type.FullName, StringComparer.Ordinal);
        });

    private static readonly ConcurrentDictionary<System.Reflection.Assembly, IReadOnlyDictionary<string, TypeDefinition>> CecilCache = new();

    private static IEnumerable<TypeDefinition> Members(TypeDefinition type) =>
        [type, .. type.NestedTypes.SelectMany(Members)];

    /// <summary>
    /// The types a type refers to, as NetArchTest saw them and more: its base and implemented interfaces, the constraints of
    /// its generic parameters, its custom attributes, its fields, properties and method signatures (attributes, constraints
    /// and parameters included), the variables of its method bodies and the operands of its IL (a called member's declaring
    /// type, the generic arguments of a generic method call).
    /// </summary>
    private static IEnumerable<TypeReference> ReferencedTypes(TypeDefinition type)
    {
        if (type.BaseType is { } baseType)
        {
            yield return baseType;
        }

        foreach (var implemented in type.Interfaces)
        {
            yield return implemented.InterfaceType;
        }

        foreach (var reference in Declarations(type.CustomAttributes, type.GenericParameters))
        {
            yield return reference;
        }

        foreach (var field in type.Fields)
        {
            yield return field.FieldType;
            foreach (var reference in Declarations(field.CustomAttributes, []))
            {
                yield return reference;
            }
        }

        foreach (var property in type.Properties)
        {
            yield return property.PropertyType;
            foreach (var reference in Declarations(property.CustomAttributes, []))
            {
                yield return reference;
            }
        }

        foreach (var method in type.Methods)
        {
            yield return method.ReturnType;
            foreach (var reference in Declarations(method.CustomAttributes, method.GenericParameters))
            {
                yield return reference;
            }

            foreach (var parameter in method.Parameters)
            {
                yield return parameter.ParameterType;
                foreach (var reference in Declarations(parameter.CustomAttributes, []))
                {
                    yield return reference;
                }
            }

            if (!method.HasBody)
            {
                continue;
            }

            foreach (var variable in method.Body.Variables)
            {
                yield return variable.VariableType;
            }

            foreach (var instruction in method.Body.Instructions)
            {
                foreach (var operand in OperandTypes(instruction.Operand))
                {
                    yield return operand;
                }
            }
        }
    }

    /// <summary>The types a declaration refers to: its attributes' types and its generic parameters' constraints.</summary>
    private static IEnumerable<TypeReference> Declarations(IEnumerable<CustomAttribute> attributes, IEnumerable<GenericParameter> generics)
    {
        foreach (var attribute in attributes)
        {
            yield return attribute.AttributeType;
        }

        foreach (var constraint in generics.SelectMany(parameter => parameter.Constraints))
        {
            yield return constraint.ConstraintType;
        }
    }

    /// <summary>The types an instruction operand refers to: the declaring type of a member, a type, the generic arguments of a generic method.</summary>
    private static IEnumerable<TypeReference> OperandTypes(object? operand)
    {
        switch (operand)
        {
            case GenericInstanceMethod generic:
                foreach (var argument in generic.GenericArguments)
                {
                    yield return argument;
                }

                if (generic.DeclaringType is { } generics)
                {
                    yield return generics;
                }

                break;
            case MemberReference { DeclaringType: { } member }:
                yield return member;
                break;
            case TypeReference type:
                yield return type;
                break;
        }
    }

    /// <summary>The full names of a referenced type: its element type for an array, a reference or a generic instance, and its arguments.</summary>
    private static IEnumerable<string> NamesOf(TypeReference type)
    {
        if (type is GenericInstanceType generic)
        {
            return [.. NamesOf(generic.ElementType), .. generic.GenericArguments.SelectMany(NamesOf)];
        }

        if (type is TypeSpecification specification)
        {
            return NamesOf(specification.ElementType);
        }

        return type is GenericParameter ? [] : [type.FullName];
    }

    private static bool IsUseCase(string fullName) => fullName[(Math.Max(fullName.LastIndexOf('.'), fullName.LastIndexOf('/')) + 1)..].EndsWith(UseCase, StringComparison.Ordinal);

    /// <summary>The use cases of the layer whose constructor takes more than <paramref name="most"/> parameters: one that needs more does several things.</summary>
    public static string[] UseCasesOverTheParameterBound(Layer layer, int most, params string[] knownGaps) =>
    [
        .. UseCases(layer)
            .Where(useCase => Constructors(useCase).Any(parameters => parameters.Length > most))
            .Select(useCase => useCase.FullName!)
            .Where(name => !knownGaps.Contains(name)),
    ];

    /// <summary>
    /// The services of the layer, written by hand (classes, abstract ones and structs; a <c>file</c> type included), with a
    /// public or internal constructor of more than <paramref name="most"/> parameters: one that needs more does several
    /// things. Services only: records and record structs (detected by the compiler's <c>EqualityContract</c>,
    /// <c>&lt;Clone&gt;$</c> or <c>PrintMembers</c>) and data types with no dependency (no parameter is an interface of the
    /// solution or of Microsoft.Extensions, a delegate, <c>TimeProvider</c> or a class that is not a record) are not counted.
    /// The types the compiler generates (the <c>CompilerGenerated</c> attribute), the tools' namespaces and the protected copy
    /// constructor of a record are out of the scan.
    /// </summary>
    public static string[] ClassesOverTheConstructorBound(Layer layer, int most, params string[] knownGaps) =>
    [
        .. layer.Assembly.GetTypes()
            .Where(type => !type.IsInterface && !IsRecord(type)
                && !type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), inherit: false)
                && type.Namespace is { } name && name.StartsWith(layer.Namespace, StringComparison.Ordinal)
                && !layer.Tools().Any(tool => name.StartsWith(tool, StringComparison.Ordinal)))
            .Where(type => type.GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                .Where(constructor => constructor.IsPublic || constructor.IsAssembly)
                .Any(constructor => constructor.GetParameters().Length > most && constructor.GetParameters().Any(parameter => IsDependency(parameter.ParameterType))))
            .Select(type => type.FullName!)
            .Where(name => !knownGaps.Contains(name)),
    ];

    private static bool IsRecord(Type type) =>
        type.GetProperty("EqualityContract", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public) is not null
        || type.GetMethod("<Clone>$") is not null
        || type.GetMethod("PrintMembers", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public) is not null;

    /// <summary>A constructor parameter that is a service the class works with: an interface of the solution or of Microsoft.Extensions, a delegate, <c>TimeProvider</c>, or a class of the solution that is not a record.</summary>
    private static bool IsDependency(Type type)
    {
        var element = type.IsArray || type.IsByRef ? type.GetElementType()! : type;
        var arguments = element.IsGenericType ? element.GetGenericArguments() : [];
        if (arguments.Any(IsDependency))
        {
            return true;
        }

        var space = element.Namespace ?? string.Empty;
        var ours = space.StartsWith("Foundry.", StringComparison.Ordinal) || space.StartsWith("Microsoft.Extensions", StringComparison.Ordinal);
        return element.IsInterface && ours
            || typeof(Delegate).IsAssignableFrom(element)
            || element == typeof(TimeProvider)
            || element.IsClass && ours && !IsRecord(element);
    }

    /// <summary>
    /// The use cases that act for a team space (a public method takes a <paramref name="teamSpace"/>, or a command or query
    /// that carries one or several) and take no <paramref name="authorization"/> in their constructor: they would trust the
    /// team space the entry point gives them, and the user's right to it would be checked by the entry point alone
    /// (src/AGENTS.md section 11). Types are compared by full name, so that the fixtures can play them.
    /// </summary>
    public static string[] UseCasesOfATeamSpaceNotCheckingTheUser(Layer layer, string teamSpace, string authorization, params string[] knownGaps) =>
    [
        .. UseCases(layer)
            .Where(useCase => useCase.GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly)
                .SelectMany(method => method.GetParameters())
                .Any(parameter => IsOrCarries(parameter.ParameterType, teamSpace)))
            .Where(useCase => !ChecksTheUser(useCase, authorization))
            .Select(useCase => useCase.FullName!)
            .Where(name => !knownGaps.Contains(name))
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>
    /// The use cases of <see cref="UseCasesOfATeamSpaceNotCheckingTheUser"/> that change something: they handle a command, or hold a
    /// port of the layer that writes; and those that handle a command about no team space, unless it carries the
    /// <paramref name="pass"/> of a worker, which acts for the instance. No filter of an entry point refuses the change for them, so
    /// no known gap may name one: only <paramref name="actingForNoUser"/>, that a rule of the team or a worker runs.
    /// Not seen: a query that saves through a repository of the domain, which the queries that only read hold too.
    /// </summary>
    public static string[] ChangingUseCasesNotCheckingTheUser(Layer layer, string teamSpace, string authorization, string pass, params string[] actingForNoUser) =>
    [
        .. UseCasesOfATeamSpaceNotCheckingTheUser(layer, teamSpace, authorization, actingForNoUser)
            .Where(name => layer.Assembly.GetType(name) is { } useCase && HeldPortTypes(useCase).Any(port => IsAWritingPort(port, layer)))
            .Union(UseCases(layer)
                .Where(useCase => HandlesACommandOfAUser(useCase, pass) && !ChecksTheUser(useCase, authorization))
                .Select(useCase => useCase.FullName!)
                .Where(name => !actingForNoUser.Contains(name)))
            .Order(StringComparer.Ordinal),
    ];

    private static bool HandlesACommandOfAUser(Type useCase, string pass) => useCase
        .GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)
        .Any(method => method.DeclaringType == useCase && TakesACommand(method) && !IsOrCarries(method.GetParameters()[0].ParameterType, pass));

    private static bool ChecksTheUser(Type useCase, string authorization) =>
        Constructors(useCase).Any(parameters => parameters.Any(parameter => Checks(parameter.ParameterType, authorization)));

    /// <summary>Whether the type is the port of the user's rights, or a port that gives it, with what the right is checked on.</summary>
    private static bool Checks(Type type, string authorization) =>
        type.FullName == authorization || (type.IsInterface && type.GetMethods().Any(method => method.ReturnType.FullName == authorization));

    /// <summary>Whether the type is <paramref name="name"/>, a collection of it, or has a property that is one of them.</summary>
    private static bool IsOrCarries(Type type, string name) =>
        IsOrHolds(type, name) || type.GetProperties().Any(property => IsOrHolds(property.PropertyType, name));

    private static bool IsOrHolds(Type type, string name) =>
        type.FullName == name || (type.IsGenericType && type.GetGenericArguments().Any(argument => argument.FullName == name));

    private const string UseCase = "UseCase";

    private static IEnumerable<Type> UseCases(Layer layer) =>
        layer.Assembly.GetTypes().Where(type => type is { IsAbstract: false, IsNested: false }
            && type.Name.EndsWith(UseCase, StringComparison.Ordinal)
            && type.Namespace is { } name && name.StartsWith(layer.Namespace, StringComparison.Ordinal));

    private static IEnumerable<System.Reflection.ParameterInfo[]> Constructors(Type type) =>
        type.GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .Select(constructor => constructor.GetParameters());

    private static IEnumerable<string> Features(Layer layer, string root) => layer.Assembly.GetTypes()
        .Select(type => type.Namespace)
        .Where(name => name is not null && name.StartsWith(root, StringComparison.Ordinal))
        .Select(name => name![root.Length..].Split('.')[0])
        .Distinct();

    private static PredicateList InFeature(Layer layer, string root, string feature) =>
        NetArchTest.Rules.Types.InAssembly(layer.Assembly).That()
            .ResideInNamespaceMatching($"^{System.Text.RegularExpressions.Regex.Escape(root + feature)}(\\.|$)");

    /// <summary>
    /// The types of <paramref name="feature"/> (a namespace of the layer) that reach one of <paramref name="ports"/>: by a
    /// dependency of their own, or through a type of the layer that reaches one, however deep (a use case, a service it is
    /// built on). The types that reach a port are gathered until no more are found, then the feature is scanned for them;
    /// a nested type is named as the scan names it (<c>Outer/Nested</c>).
    /// </summary>
    public static string[] FeatureReachesNone(Layer layer, string feature, params string[] ports)
    {
        var reaching = new HashSet<string>(ports, StringComparer.Ordinal);
        int known;
        do
        {
            known = reaching.Count;
            reaching.UnionWith(layer.BusinessTypes().And().HaveDependencyOnAny([.. reaching]).GetTypes()
                .Select(type => type.FullName!.Replace('+', '/')));
        }
        while (reaching.Count > known);

        return [.. Names(layer.BusinessTypes().And().ResideInNamespace(feature).Should().NotHaveDependencyOnAny([.. reaching]).GetResult())
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>The use cases that may run the example generation: the <c>Propose*</c> ones and <c>FillExampleGaps</c>, which check a right first, and the pipeline generation of <c>foundry generate</c>, which runs on the local team folder.</summary>
    public const string GenerationEntries = @"\.(Propose[A-Za-z]*|FillExampleGaps|GeneratePipelineExamples)UseCase$";

    /// <summary>
    /// The types of the layers that use <paramref name="type"/> (a full name) and whose full name does not match
    /// <paramref name="allowedNames"/>; the type and its nested types are left out. A Cecil full name writes a nested type
    /// after <c>/</c>, so a sibling whose name merely starts with the type's name is not left out.
    /// </summary>
    public static string[] UsedOnlyBy(IEnumerable<Layer> layers, string type, string allowedNames) =>
    [
        .. layers.SelectMany(layer => layer.BusinessTypes().And().HaveDependencyOn(type).GetTypes())
            .Where(user => !IsTypeOrNested(user.FullName!, type)
                && !System.Text.RegularExpressions.Regex.IsMatch(user.FullName!, allowedNames))
            .Select(user => user.FullName!)
            .Order(StringComparer.Ordinal),
    ];

    private static bool IsTypeOrNested(string fullName, string type) =>
        fullName == type || fullName.StartsWith(type + "/", StringComparison.Ordinal);

    /// <summary>The shared kernel project of the domain events: the layers that may use its language are named by <see cref="ReferrersOutside"/>.</summary>
    public const string EventsProject = "Foundry.SharedKernel.Events";

    /// <summary>
    /// The project file references exactly the projects named (the dependency rule is the reference graph). A Roslyn
    /// analyzer (<c>OutputItemType="Analyzer"</c>) runs in the compiler and adds no dependency: it is not a reference. The
    /// shared kernel project of the events is left out here: <see cref="ReferrersOutside"/> decides who may reference it.
    /// </summary>
    public static string[] ReferenceMismatch(XDocument project, params string[] allowed)
    {
        var references = ProjectReferences(project).Where(reference => reference != EventsProject).ToArray();
        return [.. references.Except(allowed).Concat(allowed.Except(references).Select(missing => "missing " + missing))];
    }

    /// <summary>The projects a project file references, a Roslyn analyzer left out.</summary>
    public static string[] ProjectReferences(XDocument project) =>
    [
        .. project.Descendants("ProjectReference")
            .Where(reference => (string?)reference.Attribute("OutputItemType") != "Analyzer" && !IsEmbedded(reference))
            .Select(NameOf),
    ];

    /// <summary>
    /// The source generator <c>foundry migrate</c> gives to the compiler of the person's machine: built first, then embedded as a
    /// resource (<c>OutputItemType="MigrationFixes"</c>), never referenced by the code (<c>ReferenceOutputAssembly="false"</c>).
    /// </summary>
    private static bool IsEmbedded(XElement reference) => NameOf(reference) == "Foundry.MigrationFixes"
        && (string?)reference.Attribute("OutputItemType") == "MigrationFixes" && (string?)reference.Attribute("ReferenceOutputAssembly") == "false";

    private static string NameOf(XElement reference) => Path.GetFileNameWithoutExtension(((string)reference.Attribute("Include")!).Replace('\\', '/'));

    /// <summary>
    /// The projects (name and project file) that reference <paramref name="shared"/> outside <paramref name="allowed"/>: the
    /// layers that may use a shared kernel project are named, the entry points and the rest are not. Empty when the rule holds.
    /// </summary>
    public static string[] ReferrersOutside(IEnumerable<(string Project, XDocument Document)> projects, string shared, params string[] allowed) =>
    [
        .. projects
            .Where(project => ProjectReferences(project.Document).Contains(shared))
            .Select(project => project.Project)
            .Except(allowed),
    ];

    /// <summary>
    /// Outside systems an adapter reaches: HTTP, the file system, gRPC. An application interface that such an
    /// adapter implements is a gateway to the outside.
    /// </summary>
    public static readonly string[] Outside = ["System.Net.Http", "System.IO.File", "System.IO.Directory", "System.IO.FileStream", "Grpc"];

    /// <summary>
    /// The application interfaces implemented by an adapter of <paramref name="adapters"/> that reaches the outside
    /// (<see cref="Outside"/>) and whose name does not end with <c>Gateway</c>.
    /// </summary>
    public static string[] OutsidePortsWithoutGatewaySuffix(Layer adapters, string applicationNamespace) =>
    [
        .. adapters.BusinessTypes().And().AreClasses().And().HaveDependencyOnAny(Outside).GetTypes()
            .SelectMany(adapter => adapter.GetInterfaces())
            .Where(port => port.Namespace is not null
                && port.Namespace.StartsWith(applicationNamespace, StringComparison.Ordinal)
                && !port.Name.EndsWith("Gateway", StringComparison.Ordinal))
            .Select(port => port.FullName!)
            .Distinct()
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>
    /// The source files of the domain whose name ends with <c>Exception</c> and that are not in the <c>Exceptions</c>
    /// folder of their context (<c>&lt;Context&gt;/Exceptions/X.cs</c>); the paths are relative to <paramref name="domainRoot"/>.
    /// </summary>
    public static string[] DomainExceptionsOutsideExceptionsFolder(string domainRoot) =>
    [
        .. SourceFiles(domainRoot, "*Exception.cs").Where(file => file.Split('/') is not [_, "Exceptions", _]),
    ];

    /// <summary>
    /// The source files of the application whose name ends with <c>UseCase</c> and that are not in a folder named after
    /// the use case (<c>&lt;Feature&gt;/&lt;UseCase&gt;/&lt;UseCase&gt;UseCase.cs</c>); the paths are relative to <paramref name="applicationRoot"/>.
    /// </summary>
    public static string[] UseCasesOutsideTheirFolder(string applicationRoot) =>
    [
        .. SourceFiles(applicationRoot, "*UseCase.cs").Where(file =>
        {
            var parts = file.Split('/');
            return parts.Length < 3 || parts[^2] + "UseCase.cs" != parts[^1];
        }),
    ];

    private static IEnumerable<string> SourceFiles(string root, string pattern) =>
        Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Where(file => !file.StartsWith("obj/", StringComparison.Ordinal) && !file.StartsWith("bin/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

    /// <summary>
    /// The top-level types of the layer (<paramref name="layer"/>) that wait for a task in their IL: <c>Task.Wait</c>,
    /// <c>Task.WaitAll</c>, <c>Task.WaitAny</c>, the <c>Result</c> of a task, or a <c>GetResult</c> of an awaiter that no
    /// <c>await</c> pays for (see <see cref="WaitsForATask"/>). Read from the IL, a property named <c>Result</c> is no false
    /// positive. Not scanned: the top-level statements of a <c>Program</c> (global namespace, outside the layer) and the
    /// compiler-generated types, whose names start with <c>&lt;</c>. Nor the compiler's entry wrapper of an async <c>Main</c>
    /// (see <see cref="IsEntryPointWrapper"/>).
    /// </summary>
    public static string[] TypesBlockingOnATask(Layer layer, params string[] knownGaps) =>
    [
        .. CecilTypes(layer).Values
            .Where(type => type.DeclaringType is null && !type.Name.StartsWith('<')
                && type.FullName.StartsWith(layer.Namespace + ".", StringComparison.Ordinal))
            .Where(type => Members(type).Any(member => WaitsForATask(member)))
            .Select(type => type.FullName)
            .Where(name => !knownGaps.Contains(name))
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>
    /// Whether a type (its own methods only, not those of its nested types) calls a blocking wait. In an async state machine
    /// each <c>await</c> is one <c>get_IsCompleted</c> and one <c>GetResult</c> of the same awaiter type, so a <c>GetResult</c>
    /// beyond the checks of its awaiter type is a wait: <c>SomethingAsync().GetAwaiter().GetResult()</c> in an async method.
    /// </summary>
    private static bool WaitsForATask(TypeDefinition type)
    {
        var calls = type.Methods.Where(method => method.HasBody && !IsEntryPointWrapper(method))
            .SelectMany(method => method.Body.Instructions)
            .Select(instruction => instruction.Operand)
            .OfType<MethodReference>()
            .ToList();
        if (calls.Any(call => call.Name != "GetResult" && IsBlockingWait(call)))
        {
            return true;
        }

        if (!type.Interfaces.Any(implemented => implemented.InterfaceType.FullName == "System.Runtime.CompilerServices.IAsyncStateMachine"))
        {
            return calls.Any(IsBlockingWait);
        }

        var checks = calls.Where(call => call.Name == "get_IsCompleted")
            .GroupBy(AwaiterOf)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        return calls.Where(call => call.Name == "GetResult" && IsBlockingWait(call))
            .GroupBy(AwaiterOf)
            .Any(group => group.Count() > checks.GetValueOrDefault(group.Key));
    }

    /// <summary>
    /// The entry wrapper the compiler generates for a <c>Main</c> that returns a task: the process waits there for the task
    /// <c>Main</c> returns, which is the one wait it must make. The name <c>&lt;Main&gt;</c> is no identifier of the source, so
    /// no wait written in the source is spared.
    /// </summary>
    private static bool IsEntryPointWrapper(MethodDefinition method) => method.Name == "<Main>" && method.IsStatic;

    /// <summary>The awaiter type a call is made on, without the arity of its generic definition.</summary>
    private static string AwaiterOf(MethodReference call) => Unarity(call.DeclaringType.GetElementType().FullName);

    private static bool IsBlockingWait(MethodReference call)
    {
        var declaring = Unarity(call.DeclaringType.GetElementType().FullName);
        return call.Name switch
        {
            "Wait" or "WaitAll" or "WaitAny" => declaring == "System.Threading.Tasks.Task",
            "get_Result" => declaring is "System.Threading.Tasks.Task" or "System.Threading.Tasks.ValueTask",
            "GetResult" => declaring.StartsWith("System.Runtime.CompilerServices.", StringComparison.Ordinal)
                && declaring.EndsWith("Awaiter", StringComparison.Ordinal),
            _ => false,
        };
    }

    /// <summary>A full name without the arity of its generic definition: <c>System.Threading.Tasks.Task`1</c> gives <c>System.Threading.Tasks.Task</c>.</summary>
    private static string Unarity(string fullName) => System.Text.RegularExpressions.Regex.Replace(fullName, "`\\d+", "");

    /// <summary>
    /// The methods of the interfaces of the layer (<paramref name="layer"/>) that return a task (<c>Task</c>, <c>ValueTask</c>,
    /// their generic forms or <c>IAsyncEnumerable</c>) without taking a <c>CancellationToken</c> as their last parameter,
    /// named <c>Type.Method</c>: a port born asynchronous is cancelled only when its caller's token reaches it.
    /// </summary>
    public static string[] AsyncMethodsWithoutTrailingToken(Layer layer) =>
    [
        .. CecilTypes(layer).Values
            .Where(type => type.IsInterface && type.FullName.StartsWith(layer.Namespace + ".", StringComparison.Ordinal))
            .SelectMany(type => type.Methods
                .Where(method => ReturnsAnAsyncResult(method) && !TakesTrailingToken(method))
                .Select(method => type.FullName + "." + method.Name))
            .Order(StringComparer.Ordinal),
    ];

    private static bool ReturnsAnAsyncResult(MethodDefinition method) =>
        Unarity(method.ReturnType.GetElementType().FullName) is "System.Threading.Tasks.Task" or "System.Threading.Tasks.ValueTask"
            or "System.Collections.Generic.IAsyncEnumerable";

    private static bool TakesTrailingToken(MethodDefinition method) =>
        method.Parameters.Count > 0 && method.Parameters[^1].ParameterType.FullName == "System.Threading.CancellationToken";

    /// <summary>The domain interfaces that persist an aggregate: the one domain type that may depend on a task.</summary>
    public const string DomainRepositories = @"\.I\w*Repository$";

    /// <summary>
    /// The top-level types of the domain (<paramref name="layer"/>) that depend on a task or a cancellation token, in a member,
    /// a base, a field or a parameter, except the <see cref="DomainRepositories"/> interfaces. Entities, value objects and
    /// domain services stay synchronous and pure; the persistence of an aggregate is the one asynchronous domain port.
    /// </summary>
    public static string[] TypesDependingOnAsync(Layer layer) =>
    [
        .. CecilTypes(layer).Values
            .Where(type => type.DeclaringType is null && !type.Name.StartsWith('<')
                && type.FullName.StartsWith(layer.Namespace + ".", StringComparison.Ordinal)
                && !(type.IsInterface && System.Text.RegularExpressions.Regex.IsMatch(type.FullName, DomainRepositories)))
            .Where(type => Members(type).SelectMany(ReferencedTypes).SelectMany(NamesOf).Any(IsAsyncDependency))
            .Select(type => type.FullName)
            .Order(StringComparer.Ordinal),
    ];

    private static bool IsAsyncDependency(string name) =>
        name.StartsWith("System.Threading.Tasks.", StringComparison.Ordinal) || name == "System.Threading.CancellationToken"
        || Unarity(name) is "System.Collections.Generic.IAsyncEnumerable" or "System.Collections.Generic.IAsyncEnumerator";

    /// <summary>
    /// A cancellation token the source defaults: <c>CancellationToken.None</c>, <c>default(CancellationToken)</c>, <c>new CancellationToken(...)</c>,
    /// a parameter or a local defaulted to <c>default</c> or <c>new()</c>, or a named argument <c>cancellationToken: default</c>.
    /// A positional <c>default</c> passed as an argument (<c>Run(input, default)</c>) cannot be told from any other value by a
    /// regular expression: the rule does not see it, and a reviewer must.
    /// </summary>
    public const string DefaultedCancellationToken = @"CancellationToken\.None\b|default\(\s*CancellationToken\s*\)|new\s+CancellationToken\s*\(|CancellationToken\s+\w+\s*=\s*(?:default\b|new\s*\(\s*\))|\w*[Tt]oken\s*:\s*default\b";

    /// <summary>Whether a source text defaults a cancellation token (see <see cref="DefaultedCancellationToken"/>).</summary>
    public static bool DefaultsACancellationToken(string source) =>
        System.Text.RegularExpressions.Regex.IsMatch(source, DefaultedCancellationToken);

    /// <summary>
    /// The source files under <paramref name="sourceRoot"/> that default a cancellation token, as paths relative to it (<c>/</c>
    /// separated, <c>obj</c> and <c>bin</c> left out). A default token cannot be cancelled: the entry point passes its token down.
    /// </summary>
    public static string[] SourceFilesDefaultingACancellationToken(string sourceRoot, params string[] knownGaps) =>
    [
        .. Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(sourceRoot, file).Replace('\\', '/'))
            .Where(file => !file.Split('/').Any(segment => segment is "obj" or "bin"))
            .Where(file => DefaultsACancellationToken(File.ReadAllText(Path.Combine(sourceRoot, file))))
            .Where(file => !knownGaps.Contains(file))
            .Order(StringComparer.Ordinal),
    ];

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
