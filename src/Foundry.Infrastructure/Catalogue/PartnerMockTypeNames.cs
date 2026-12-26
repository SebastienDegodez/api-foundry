using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Which schemas of the contract of a mock keep their name (FR-604, FR-602, NFR-07), after which the client of a partner names
/// its types: all of them, unless the name cites what this partner may not read (<see cref="WithheldTypeNames"/>), the name of
/// a schema only an operation, a parameter or a field not shown uses included; is not one a component may bear, which Kiota or Microcks may refuse;
/// or reads, but for its case and its separators, as that of another one the partner receives, for Kiota may write the two in one file. The others are
/// named by their place (<see cref="ClientTypeName"/>).
/// </summary>
internal sealed class PartnerMockTypeNames
{
    private readonly Func<string, bool> tells;
    private readonly HashSet<string> alike;
    private readonly HashSet<string> sharedIds;
    private readonly Dictionary<string, bool> judged = new(StringComparer.Ordinal);

    private PartnerMockTypeNames(Func<string, bool> tells, IEnumerable<string> alike, HashSet<string> sharedIds)
    {
        this.tells = tells;
        this.alike = [.. alike];
        this.sharedIds = sharedIds;
    }

    /// <summary>The names before it is known which schemas this partner receives: every one is kept, and none leaves Foundry.</summary>
    internal static PartnerMockTypeNames Declared() => new(_ => false, [], []);

    /// <summary>The names once it is known, by what was written of these operations.</summary>
    internal static PartnerMockTypeNames Of(ContractNode root, PartnerMockSource source, PartnerMockSchemas received)
    {
        var masked = PartnerMockReach.OfMaskedOperations(root, source.Operations).Concat(PartnerMockReach.Of(root, received.Masked)).Except(received.Received);
        return new(
            source.Types.And(masked, received.Fields).ToldBy,
            SharedBy(received.Received).SelectMany(names => names),
            [.. SharedBy(PartnerMockReach.OperationsOf(root).Select(operation => operation.Declared.Text("operationId")).OfType<string>()).Select(names => names.Key)]);
    }

    /// <summary>Whether a schema of this name is named by its place.</summary>
    internal bool Withholds(string name) => judged.TryGetValue(name, out var withheld) ? withheld : judged[name] = !ClientTypeName.IsOfASchema(name) || alike.Contains(name) || tells(name);

    /// <summary>An operation in words: its <c>operationId</c>, or its verb and path when it has none, or one that reads as another of the contract.</summary>
    internal string OperationIn(string? id, string address) => id is null || sharedIds.Contains(ClientTypeName.AsRead(id)) ? address : id;

    private static IEnumerable<IGrouping<string, string>> SharedBy(IEnumerable<string> names) => names.GroupBy(ClientTypeName.AsRead).Where(names => names.Count() > 1);
}

/// <summary>The names given to the places of one contract, never the same twice as a generator reads them: two schemas may stand at one place, as the members of a <c>oneOf</c>.</summary>
internal sealed class PartnerMockPlaceNames
{
    private readonly HashSet<string> given = [];
    private readonly Dictionary<string, int> places = [];

    internal string Of(string holder, string path)
    {
        var place = ClientTypeName.OfPlace(holder, path);
        string name;
        do
        {
            var rank = places[place] = places.GetValueOrDefault(place) + 1;
            name = rank == 1 ? place : place + "_or" + rank.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        while (!given.Add(ClientTypeName.AsRead(name)));

        return name;
    }
}

/// <summary>The schemas a part of a contract uses, itself or through others, whatever the keyword that refers to them; a mapping of a discriminator refers to none.</summary>
internal static class PartnerMockReach
{
    private static readonly string[] Methods = ["get", "put", "post", "delete", "options", "head", "patch", "trace"];
    private static readonly string[] Kinds = [PartnerMockSchemas.Kind, "responses", "parameters", "requestBodies", "headers", "callbacks"];

    /// <summary>Every operation of the contract, by its verb and path, with the path item that holds it.</summary>
    internal static IEnumerable<(string Key, ContractNode Declared, ContractNode Path)> OperationsOf(ContractNode root) =>
        (root.Child("paths")?.Entries() ?? []).SelectMany(path => path.Value.Entries().Where(entry => Methods.Contains(entry.Key))
            .Select(entry => (entry.Key.ToUpperInvariant() + " " + path.Key, entry.Value, path.Value)));

    /// <summary>The schemas the operations not shown use, their parameters declared for the whole path included.</summary>
    internal static IReadOnlyCollection<string> OfMaskedOperations(ContractNode root, IEnumerable<PartnerMockOperation> shown)
    {
        var keys = shown.Select(operation => operation.Key.Value).ToHashSet(StringComparer.Ordinal);
        var masked = OperationsOf(root).Where(operation => !keys.Contains(operation.Key)).ToList();
        return Of(root, [.. masked.Select(operation => operation.Declared), .. masked.Select(operation => operation.Path.Child("parameters")).OfType<ContractNode>()]);
    }

    /// <summary>The schemas these parts use.</summary>
    internal static IReadOnlyCollection<string> Of(ContractNode root, IEnumerable<ContractNode> parts)
    {
        var reached = new HashSet<(string Kind, string Name)>();
        var awaiting = new Stack<ContractNode>(parts);
        while (awaiting.TryPop(out var part))
        {
            foreach (var (kind, name) in part.Text("$ref") is { } reference ? Kinds.Select(kind => (kind, ContractNode.NameOf(reference, kind))) : [])
            {
                if (name is not null && root.Child("components")?.Child(kind)?.Child(name) is { } target && reached.Add((kind, name)))
                {
                    awaiting.Push(target);
                }
            }

            foreach (var inner in part.Entries().Select(entry => entry.Value).Concat(part.Items()))
            {
                awaiting.Push(inner);
            }
        }

        return [.. reached.Where(component => component.Kind == PartnerMockSchemas.Kind).Select(component => component.Name)];
    }
}
